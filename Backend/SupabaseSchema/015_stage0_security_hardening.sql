-- Migration 015: Stage 0 Security Hardening
-- Safe, idempotent migration designed to run after SETUP + 003..013 (and optional staging 014).
-- Does NOT drop tables or delete user data.
-- Fixes:
--   1. SEC-H02: Recreate public.ad_counts_today with security_invoker = true and revoke anon/PUBLIC.
--   2. SEC-H03 / ARCH-C01: Prevent TrialActive -> Owned/Equipped escalation on public.player_inventory,
--      add is_equipped column for active trial tracking without mutating ownership_state, and lock
--      INSERT/DELETE/TRUNCATE grants to service_role only.
--   3. SEC-M01: Harden public.fulfill_coin_purchase(...) to enforce service_role caller check,
--      server-side product->coins allowlist, quantity bounds, revoked rejection, product_id match,
--      clean pending/failed row updates, and concurrent unique_violation handling.

-- ------------------------------------------------------------------ --
-- 1. SEC-H02: ad_counts_today view (RLS-safe via security_invoker)
-- ------------------------------------------------------------------ --
CREATE OR REPLACE VIEW public.ad_counts_today
WITH (security_invoker = true) AS
SELECT
  player_id,
  reward_type,
  count(*) AS count_today
FROM public.ad_ledger
WHERE granted_at >= current_date AT TIME ZONE 'UTC'
GROUP BY player_id, reward_type;

REVOKE ALL ON public.ad_counts_today FROM PUBLIC, anon;
GRANT SELECT ON public.ad_counts_today TO authenticated, service_role;

-- ------------------------------------------------------------------ --
-- 2. SEC-H03 / ARCH-C01: player_inventory ownership transition guard
-- ------------------------------------------------------------------ --
ALTER TABLE public.player_inventory
  ADD COLUMN IF NOT EXISTS is_equipped boolean NOT NULL DEFAULT false;

-- Backfill is_equipped for already-equipped rows (idempotent)
UPDATE public.player_inventory
   SET is_equipped = true
 WHERE ownership_state = 'Equipped'
   AND is_equipped = false;

CREATE OR REPLACE FUNCTION public.protect_inventory_ownership_columns()
RETURNS TRIGGER
LANGUAGE plpgsql
SECURITY DEFINER
SET search_path = public
AS $$
DECLARE
  v_role text := COALESCE(
    NULLIF(current_setting('request.jwt.claim.role', true), ''),
    NULLIF(current_setting('request.jwt.claims', true), '')::jsonb ->> 'role',
    NULLIF(current_setting('role', true), '')
  );
BEGIN
  IF v_role IS DISTINCT FROM 'service_role' THEN
    -- Clients can never alter identity, token, or expiry fields
    IF NEW.item_id          IS DISTINCT FROM OLD.item_id
    OR NEW.player_id        IS DISTINCT FROM OLD.player_id
    OR NEW.purchase_token   IS DISTINCT FROM OLD.purchase_token
    OR NEW.trial_expires_at IS DISTINCT FROM OLD.trial_expires_at THEN
      RAISE EXCEPTION 'Unauthorized modification of inventory ownership';
    END IF;

    -- TrialActive items can NEVER be promoted to Owned or Equipped
    IF OLD.ownership_state = 'TrialActive' THEN
      IF NEW.ownership_state IS DISTINCT FROM 'TrialActive' THEN
        RAISE EXCEPTION 'Unauthorized promotion of TrialActive inventory item';
      END IF;
      IF NEW.is_equipped = true AND (OLD.trial_expires_at IS NULL OR OLD.trial_expires_at <= now()) THEN
        RAISE EXCEPTION 'Cannot equip expired trial item';
      END IF;
    -- Permanently owned items may only toggle between Owned and Equipped
    ELSIF OLD.ownership_state IN ('Owned', 'Equipped') THEN
      IF NEW.ownership_state NOT IN ('Owned', 'Equipped') THEN
        RAISE EXCEPTION 'Unauthorized modification of inventory ownership state';
      END IF;
    ELSE
      RAISE EXCEPTION 'Unauthorized modification of inventory ownership state';
    END IF;
  END IF;

  RETURN NEW;
END;
$$;

DROP TRIGGER IF EXISTS trg_protect_inventory_ownership_columns ON public.player_inventory;
CREATE TRIGGER trg_protect_inventory_ownership_columns
  BEFORE UPDATE ON public.player_inventory
  FOR EACH ROW EXECUTE FUNCTION public.protect_inventory_ownership_columns();

REVOKE ALL ON TABLE public.player_inventory FROM PUBLIC, anon, authenticated;
GRANT SELECT, UPDATE ON TABLE public.player_inventory TO authenticated;
GRANT ALL ON TABLE public.player_inventory TO service_role;

-- ------------------------------------------------------------------ --
-- 3. SEC-M01: Harden public.fulfill_coin_purchase(...)
-- ------------------------------------------------------------------ --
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
  v_role             text := COALESCE(
    NULLIF(current_setting('request.jwt.claim.role', true), ''),
    NULLIF(current_setting('request.jwt.claims', true), '')::jsonb ->> 'role',
    NULLIF(current_setting('role', true), '')
  );
  v_unit_coins       int;
  v_qty              int;
  v_expected_coins   int;
  v_existing_tx      text;
  v_existing_product text;
  v_existing_state   text;
  v_existing_status  text;
  v_existing_player  uuid;
  v_current_balance  int;
  v_updated_balance  int;
BEGIN
  -- Defense-in-depth caller role check (in addition to EXECUTE GRANT restriction)
  IF v_role IS DISTINCT FROM 'service_role' THEN
    RAISE EXCEPTION 'Unauthorized caller for fulfill_coin_purchase';
  END IF;

  IF p_player_id IS NULL
  OR p_transaction_id IS NULL OR btrim(p_transaction_id) = ''
  OR p_product_id IS NULL OR btrim(p_product_id) = ''
  OR p_purchase_token IS NULL OR btrim(p_purchase_token) = ''
  OR p_package_name IS NULL OR btrim(p_package_name) = '' THEN
    RAISE EXCEPTION 'Missing required purchase fulfillment parameter';
  END IF;

  -- Server-side authoritative product -> coins allowlist
  v_unit_coins := CASE p_product_id
    WHEN 'coins_100'  THEN 100
    WHEN 'coins_500'  THEN 500
    WHEN 'coins_2000' THEN 2000
    ELSE NULL
  END;

  IF v_unit_coins IS NULL THEN
    RAISE EXCEPTION 'Unsupported consumable product_id: %', p_product_id;
  END IF;

  v_qty := COALESCE(p_quantity, 1);
  IF v_qty < 1 OR v_qty > 10 THEN
    RAISE EXCEPTION 'Invalid purchase quantity: %', v_qty;
  END IF;

  v_expected_coins := v_unit_coins * v_qty;
  IF p_coins IS NULL OR p_coins <> v_expected_coins THEN
    RAISE EXCEPTION 'Coin grant mismatch for % (expected %, got %)', p_product_id, v_expected_coins, p_coins;
  END IF;

  -- Lock matching purchase_records row if one exists by transaction_id or purchase_token
  SELECT pr.transaction_id, pr.product_id, pr.state, pr.fulfillment_status, pr.player_id
    INTO v_existing_tx, v_existing_product, v_existing_state, v_existing_status, v_existing_player
    FROM purchase_records pr
   WHERE pr.transaction_id = p_transaction_id
      OR pr.purchase_token = p_purchase_token
   LIMIT 1
   FOR UPDATE;

  IF FOUND THEN
    IF v_existing_player IS DISTINCT FROM p_player_id THEN
      RAISE EXCEPTION 'Purchase token already claimed by another player';
    END IF;

    IF v_existing_product IS DISTINCT FROM p_product_id THEN
      RAISE EXCEPTION 'Purchase token product mismatch';
    END IF;

    IF v_existing_status = 'revoked' OR v_existing_state IN ('Refunded', 'Revoked') THEN
      RAISE EXCEPTION 'Purchase token has been revoked';
    END IF;

    IF v_existing_status = 'fulfilled' THEN
      SELECT coin_balance INTO v_current_balance
        FROM profiles WHERE id = p_player_id;
      RETURN QUERY SELECT true, COALESCE(v_current_balance, 0);
      RETURN;
    END IF;
  END IF;

  -- Atomically credit the player's wallet and persist purchase + ledger entry
  BEGIN
    UPDATE profiles
       SET coin_balance = coin_balance + v_expected_coins
     WHERE id = p_player_id
     RETURNING coin_balance INTO v_updated_balance;

    IF NOT FOUND THEN
      RAISE EXCEPTION 'Player profile not found: %', p_player_id;
    END IF;

    IF v_existing_tx IS NOT NULL THEN
      UPDATE purchase_records
         SET state              = 'Purchased',
             server_verified    = true,
             fulfillment_status = 'fulfilled',
             package_name       = p_package_name,
             quantity           = v_qty,
             coins_granted      = v_expected_coins,
             fulfilled_at       = now(),
             error_reason       = NULL
       WHERE transaction_id = v_existing_tx;
    ELSE
      INSERT INTO purchase_records (
        transaction_id, product_id, player_id, state, purchase_token,
        server_verified, fulfillment_status, package_name, quantity,
        coins_granted, fulfilled_at, purchased_at
      )
      VALUES (
        p_transaction_id, p_product_id, p_player_id, 'Purchased', p_purchase_token,
        true, 'fulfilled', p_package_name, v_qty,
        v_expected_coins, now(), now()
      );
    END IF;

    INSERT INTO wallet_transactions (
      player_id, amount, balance_after, tx_type, reference_id, metadata
    )
    VALUES (
      p_player_id, v_expected_coins, v_updated_balance, 'iap_purchase',
      'iap:' || COALESCE(v_existing_tx, p_transaction_id),
      jsonb_build_object(
        'product_id', p_product_id,
        'transaction_id', COALESCE(v_existing_tx, p_transaction_id),
        'package_name', p_package_name,
        'quantity', v_qty
      )
    );

    RETURN QUERY SELECT false, v_updated_balance;
  EXCEPTION WHEN unique_violation THEN
    -- Concurrent request won the race; subtransaction above rolled back coin credit & ledger row.
    SELECT pr.player_id, pr.product_id, pr.fulfillment_status, pr.state
      INTO v_existing_player, v_existing_product, v_existing_status, v_existing_state
      FROM purchase_records pr
     WHERE pr.transaction_id = p_transaction_id
        OR pr.purchase_token = p_purchase_token
     LIMIT 1;

    IF FOUND
       AND v_existing_player = p_player_id
       AND v_existing_product = p_product_id
       AND v_existing_status = 'fulfilled' THEN
      SELECT coin_balance INTO v_current_balance
        FROM profiles WHERE id = p_player_id;
      RETURN QUERY SELECT true, COALESCE(v_current_balance, 0);
      RETURN;
    END IF;

    RAISE;
  END;
END;
$$;

REVOKE ALL ON FUNCTION public.fulfill_coin_purchase(uuid, text, text, text, text, int, int) FROM PUBLIC, anon, authenticated;
GRANT EXECUTE ON FUNCTION public.fulfill_coin_purchase(uuid, text, text, text, text, int, int) TO service_role;
