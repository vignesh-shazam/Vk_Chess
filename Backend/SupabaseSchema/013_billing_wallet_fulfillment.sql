-- Migration 013: Authoritative Billing & Coin Wallet Fulfillment
-- Safe, idempotent migration: preserves all existing tables and user data.
-- Adds:
--   1. profiles.coin_balance (protected from client-side tampering)
--   2. Unique purchase_token & fulfillment tracking on purchase_records
--   3. Immutable wallet_transactions ledger
--   4. billing_audit_log table (service_role only)
--   5. Atomic public.fulfill_coin_purchase(...) RPC (service_role only)

-- 1. Add authoritative coin_balance to profiles
ALTER TABLE profiles
  ADD COLUMN IF NOT EXISTS coin_balance int NOT NULL DEFAULT 0 CHECK (coin_balance >= 0);

-- Update privileged profile column trigger to also protect coin_balance
CREATE OR REPLACE FUNCTION public.protect_profile_privileged_columns()
RETURNS TRIGGER LANGUAGE plpgsql SECURITY DEFINER SET search_path = public AS $$
DECLARE
  v_role text := COALESCE(
    NULLIF(current_setting('request.jwt.claim.role', true), ''),
    NULLIF(current_setting('request.jwt.claims', true), '')::jsonb ->> 'role',
    NULLIF(current_setting('role', true), '')
  );
BEGIN
  IF v_role IS DISTINCT FROM 'service_role' THEN
    IF NEW.is_admin     IS DISTINCT FROM OLD.is_admin
    OR NEW.is_banned    IS DISTINCT FROM OLD.is_banned
    OR NEW.rating       IS DISTINCT FROM OLD.rating
    OR NEW.rating_peak  IS DISTINCT FROM OLD.rating_peak
    OR NEW.games_played IS DISTINCT FROM OLD.games_played
    OR NEW.games_won    IS DISTINCT FROM OLD.games_won
    OR NEW.games_lost   IS DISTINCT FROM OLD.games_lost
    OR NEW.games_drawn  IS DISTINCT FROM OLD.games_drawn
    OR NEW.coin_balance IS DISTINCT FROM OLD.coin_balance THEN
      RAISE EXCEPTION 'Unauthorized modification of privileged profile columns';
    END IF;
  END IF;
  RETURN NEW;
END;
$$;

DROP TRIGGER IF EXISTS trg_protect_profile_privileged_columns ON profiles;
CREATE TRIGGER trg_protect_profile_privileged_columns
  BEFORE UPDATE ON profiles
  FOR EACH ROW EXECUTE FUNCTION public.protect_profile_privileged_columns();

-- Prevent non-service_role inserts from seeding non-zero coin_balance or privileged flags
CREATE OR REPLACE FUNCTION public.protect_profile_insert_defaults()
RETURNS TRIGGER LANGUAGE plpgsql SECURITY DEFINER SET search_path = public AS $$
DECLARE
  v_role text := COALESCE(
    NULLIF(current_setting('request.jwt.claim.role', true), ''),
    NULLIF(current_setting('request.jwt.claims', true), '')::jsonb ->> 'role',
    NULLIF(current_setting('role', true), '')
  );
BEGIN
  IF v_role IS DISTINCT FROM 'service_role' THEN
    NEW.is_admin     := false;
    NEW.is_banned    := false;
    NEW.coin_balance := 0;
  END IF;
  RETURN NEW;
END;
$$;

DROP TRIGGER IF EXISTS trg_protect_profile_insert_defaults ON profiles;
CREATE TRIGGER trg_protect_profile_insert_defaults
  BEFORE INSERT ON profiles
  FOR EACH ROW EXECUTE FUNCTION public.protect_profile_insert_defaults();

-- 2. Extend purchase_records with fulfillment tracking & unique purchase_token
ALTER TABLE purchase_records
  ADD COLUMN IF NOT EXISTS fulfillment_status text NOT NULL DEFAULT 'pending'
    CHECK (fulfillment_status IN ('pending', 'fulfilled', 'failed', 'revoked')),
  ADD COLUMN IF NOT EXISTS package_name text,
  ADD COLUMN IF NOT EXISTS quantity int NOT NULL DEFAULT 1,
  ADD COLUMN IF NOT EXISTS coins_granted int NOT NULL DEFAULT 0,
  ADD COLUMN IF NOT EXISTS fulfilled_at timestamptz,
  ADD COLUMN IF NOT EXISTS error_reason text;

CREATE UNIQUE INDEX IF NOT EXISTS uq_purchase_records_purchase_token
  ON purchase_records(purchase_token)
  WHERE purchase_token IS NOT NULL;

-- 3. Immutable wallet_transactions ledger
CREATE TABLE IF NOT EXISTS wallet_transactions (
  id            uuid PRIMARY KEY DEFAULT gen_random_uuid(),
  player_id     uuid NOT NULL REFERENCES profiles(id) ON DELETE CASCADE,
  amount        int NOT NULL CHECK (amount <> 0),
  balance_after int NOT NULL CHECK (balance_after >= 0),
  tx_type       text NOT NULL CHECK (tx_type IN (
                  'iap_purchase', 'ad_reward', 'daily_bonus',
                  'match_reward', 'room_entry', 'shop_spend',
                  'admin_adjustment', 'refund_revoke'
                )),
  reference_id  text UNIQUE NOT NULL,
  metadata      jsonb NOT NULL DEFAULT '{}'::jsonb,
  created_at    timestamptz NOT NULL DEFAULT now()
);

ALTER TABLE wallet_transactions ENABLE ROW LEVEL SECURITY;

DROP POLICY IF EXISTS "read own wallet transactions" ON wallet_transactions;
CREATE POLICY "read own wallet transactions" ON wallet_transactions
  FOR SELECT USING (auth.uid() = player_id);

DROP POLICY IF EXISTS "service insert wallet transactions" ON wallet_transactions;
CREATE POLICY "service insert wallet transactions" ON wallet_transactions
  FOR INSERT TO service_role WITH CHECK (true);

CREATE INDEX IF NOT EXISTS idx_wallet_tx_player
  ON wallet_transactions(player_id, created_at DESC);

-- 4. Billing verification & fulfillment audit log (service_role only)
CREATE TABLE IF NOT EXISTS billing_audit_log (
  id                  uuid PRIMARY KEY DEFAULT gen_random_uuid(),
  player_id           uuid REFERENCES profiles(id) ON DELETE SET NULL,
  product_id          text,
  transaction_id      text,
  purchase_token_hash text,
  outcome             text NOT NULL,
  details             jsonb NOT NULL DEFAULT '{}'::jsonb,
  created_at          timestamptz NOT NULL DEFAULT now()
);

ALTER TABLE billing_audit_log ENABLE ROW LEVEL SECURITY;

DROP POLICY IF EXISTS "service manage billing audit" ON billing_audit_log;
CREATE POLICY "service manage billing audit" ON billing_audit_log
  FOR ALL TO service_role USING (true) WITH CHECK (true);

-- 5. Atomic coin purchase fulfillment RPC (service_role only)
CREATE OR REPLACE FUNCTION public.fulfill_coin_purchase(
  p_player_id      uuid,
  p_transaction_id text,
  p_product_id     text,
  p_purchase_token text,
  p_package_name   text,
  p_coins          int,
  p_quantity       int DEFAULT 1
)
RETURNS TABLE (
  already_fulfilled boolean,
  new_balance       int
)
LANGUAGE plpgsql
SECURITY DEFINER
SET search_path = public
AS $$
DECLARE
  v_existing_status text;
  v_existing_player uuid;
  v_current_balance int;
  v_updated_balance int;
BEGIN
  IF p_coins IS NULL OR p_coins <= 0 THEN
    RAISE EXCEPTION 'Invalid coin grant amount: %', p_coins;
  END IF;

  -- Lock matching purchase_records row if one exists by transaction_id or purchase_token
  SELECT pr.fulfillment_status, pr.player_id
    INTO v_existing_status, v_existing_player
    FROM purchase_records pr
   WHERE pr.transaction_id = p_transaction_id
      OR (p_purchase_token IS NOT NULL AND pr.purchase_token = p_purchase_token)
   LIMIT 1
   FOR UPDATE;

  IF FOUND THEN
    IF v_existing_player IS DISTINCT FROM p_player_id THEN
      RAISE EXCEPTION 'Purchase token already claimed by another player';
    END IF;

    IF v_existing_status = 'fulfilled' THEN
      SELECT coin_balance INTO v_current_balance
        FROM profiles WHERE id = p_player_id;
      RETURN QUERY SELECT true, COALESCE(v_current_balance, 0);
      RETURN;
    END IF;
  END IF;

  -- Atomically credit the player's wallet first; fails & rolls back if profile missing
  UPDATE profiles
     SET coin_balance = coin_balance + p_coins
   WHERE id = p_player_id
   RETURNING coin_balance INTO v_updated_balance;

  IF NOT FOUND THEN
    RAISE EXCEPTION 'Player profile not found: %', p_player_id;
  END IF;

  -- Record verified & fulfilled purchase
  INSERT INTO purchase_records (
    transaction_id, product_id, player_id, state, purchase_token,
    server_verified, fulfillment_status, package_name, quantity,
    coins_granted, fulfilled_at, purchased_at
  )
  VALUES (
    p_transaction_id, p_product_id, p_player_id, 'Purchased', p_purchase_token,
    true, 'fulfilled', p_package_name, GREATEST(COALESCE(p_quantity, 1), 1),
    p_coins, now(), now()
  )
  ON CONFLICT (transaction_id) DO UPDATE
    SET state              = 'Purchased',
        server_verified    = true,
        fulfillment_status = 'fulfilled',
        package_name       = EXCLUDED.package_name,
        quantity           = EXCLUDED.quantity,
        coins_granted      = EXCLUDED.coins_granted,
        fulfilled_at       = now(),
        error_reason       = NULL;

  -- Append immutable wallet ledger entry
  INSERT INTO wallet_transactions (
    player_id, amount, balance_after, tx_type, reference_id, metadata
  )
  VALUES (
    p_player_id, p_coins, v_updated_balance, 'iap_purchase',
    'iap:' || p_transaction_id,
    jsonb_build_object(
      'product_id', p_product_id,
      'transaction_id', p_transaction_id,
      'package_name', p_package_name,
      'quantity', GREATEST(COALESCE(p_quantity, 1), 1)
    )
  );

  RETURN QUERY SELECT false, v_updated_balance;
END;
$$;

-- Defense-in-depth table privileges (strip TRUNCATE/write grants from anon/authenticated on service-only/ledger tables)
REVOKE ALL ON TABLE public.billing_audit_log FROM PUBLIC, anon, authenticated;
GRANT ALL ON TABLE public.billing_audit_log TO service_role;

REVOKE ALL ON TABLE public.wallet_transactions FROM PUBLIC, anon, authenticated;
GRANT SELECT ON TABLE public.wallet_transactions TO authenticated;
GRANT ALL ON TABLE public.wallet_transactions TO service_role;

REVOKE ALL ON TABLE public.purchase_records FROM PUBLIC, anon, authenticated;
GRANT SELECT ON TABLE public.purchase_records TO authenticated;
GRANT ALL ON TABLE public.purchase_records TO service_role;

REVOKE ALL ON TABLE public.ad_ledger FROM PUBLIC, anon, authenticated;
GRANT SELECT ON TABLE public.ad_ledger TO authenticated;
GRANT ALL ON TABLE public.ad_ledger TO service_role;

REVOKE ALL ON TABLE public.match_records FROM PUBLIC, anon, authenticated;
GRANT SELECT ON TABLE public.match_records TO authenticated;
GRANT ALL ON TABLE public.match_records TO service_role;

REVOKE ALL ON TABLE public.admin_audit_log FROM PUBLIC, anon, authenticated;
GRANT SELECT ON TABLE public.admin_audit_log TO authenticated;
GRANT ALL ON TABLE public.admin_audit_log TO service_role;

-- Revoke Supabase default EXECUTE grants from PUBLIC, anon, and authenticated
REVOKE ALL ON FUNCTION public.fulfill_coin_purchase(uuid, text, text, text, text, int, int) FROM PUBLIC, anon, authenticated;
GRANT EXECUTE ON FUNCTION public.fulfill_coin_purchase(uuid, text, text, text, text, int, int) TO service_role;
