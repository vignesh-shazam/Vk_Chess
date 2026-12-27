-- Migration 012: Security & RLS Hardening
-- Safe, idempotent migration: preserves all tables and existing user data.
-- Fixes:
--   SEC-01: Prevent players from escalating privileges (is_admin, is_banned, rating) on profiles.
--   SEC-02: Scope all service-only insert/update policies strictly TO service_role.
--   SEC-03: Prevent players from tampering with owned items / purchase_token on player_inventory.

-- 1. Scope service-only policies TO service_role
DO $$
BEGIN
  -- match_records
  DROP POLICY IF EXISTS "service insert" ON match_records;
  CREATE POLICY "service insert" ON match_records
    FOR INSERT TO service_role WITH CHECK (true);

  -- player_inventory
  DROP POLICY IF EXISTS "service insert" ON player_inventory;
  CREATE POLICY "service insert" ON player_inventory
    FOR INSERT TO service_role WITH CHECK (true);

  -- ad_ledger
  DROP POLICY IF EXISTS "service insert ad ledger" ON ad_ledger;
  CREATE POLICY "service insert ad ledger" ON ad_ledger
    FOR INSERT TO service_role WITH CHECK (true);

  -- purchase_records
  DROP POLICY IF EXISTS "service insert purchases" ON purchase_records;
  CREATE POLICY "service insert purchases" ON purchase_records
    FOR INSERT TO service_role WITH CHECK (true);

  DROP POLICY IF EXISTS "service update purchases" ON purchase_records;
  CREATE POLICY "service update purchases" ON purchase_records
    FOR UPDATE TO service_role USING (true) WITH CHECK (true);

  -- player_achievements
  DROP POLICY IF EXISTS "service upsert achievements" ON player_achievements;
  CREATE POLICY "service upsert achievements" ON player_achievements
    FOR ALL TO service_role USING (true) WITH CHECK (true);

  -- tournaments & tournament_standings
  DROP POLICY IF EXISTS "service manage tournaments" ON tournaments;
  CREATE POLICY "service manage tournaments" ON tournaments
    FOR ALL TO service_role USING (true) WITH CHECK (true);

  DROP POLICY IF EXISTS "service update standings" ON tournament_standings;
  CREATE POLICY "service update standings" ON tournament_standings
    FOR ALL TO service_role USING (true) WITH CHECK (true);

  -- admin_audit_log
  DROP POLICY IF EXISTS "service insert audit log" ON admin_audit_log;
  CREATE POLICY "service insert audit log" ON admin_audit_log
    FOR INSERT TO service_role WITH CHECK (true);
END $$;

-- 2. Harden profiles RLS: split FOR ALL and block privileged column tampering
DROP POLICY IF EXISTS "own profile" ON profiles;

DROP POLICY IF EXISTS "read own profile" ON profiles;
CREATE POLICY "read own profile" ON profiles
  FOR SELECT USING (auth.uid() = id);

DROP POLICY IF EXISTS "insert own profile" ON profiles;
CREATE POLICY "insert own profile" ON profiles
  FOR INSERT WITH CHECK (
    auth.uid() = id
    AND COALESCE(is_admin, false) = false
    AND COALESCE(is_banned, false) = false
  );

DROP POLICY IF EXISTS "update own profile" ON profiles;
CREATE POLICY "update own profile" ON profiles
  FOR UPDATE USING (auth.uid() = id)
  WITH CHECK (auth.uid() = id);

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
    OR NEW.games_drawn  IS DISTINCT FROM OLD.games_drawn THEN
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

-- 3. Protect player_inventory ownership columns from client tampering
CREATE OR REPLACE FUNCTION public.protect_inventory_ownership_columns()
RETURNS TRIGGER LANGUAGE plpgsql SECURITY DEFINER SET search_path = public AS $$
BEGIN
  IF current_setting('request.jwt.claim.role', true) IS DISTINCT FROM 'service_role' THEN
    IF NEW.item_id          IS DISTINCT FROM OLD.item_id
    OR NEW.player_id        IS DISTINCT FROM OLD.player_id
    OR NEW.purchase_token   IS DISTINCT FROM OLD.purchase_token
    OR NEW.trial_expires_at IS DISTINCT FROM OLD.trial_expires_at
    OR NEW.ownership_state NOT IN ('Owned', 'Equipped') THEN
      RAISE EXCEPTION 'Unauthorized modification of inventory ownership';
    END IF;
  END IF;
  RETURN NEW;
END;
$$;

DROP TRIGGER IF EXISTS trg_protect_inventory_ownership_columns ON player_inventory;
CREATE TRIGGER trg_protect_inventory_ownership_columns
  BEFORE UPDATE ON player_inventory
  FOR EACH ROW EXECUTE FUNCTION public.protect_inventory_ownership_columns();
