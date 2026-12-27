
-- ============================================================
-- Migration 014 (Staging-Only)
-- VKing Chess: Trusted DB-Owner Admin Provisioning
-- ============================================================
--
-- Purpose:
-- Allow trusted PostgreSQL database-owner sessions, such as
-- the Supabase SQL Editor, to provision privileged profile
-- columns (e.g. is_admin) without weakening PostgREST API
-- or role-simulated (pgTAP) protections.
--
-- Security:
-- - Authenticated / anon PostgREST requests remain blocked.
-- - service_role retains existing privileged access.
-- - Trusted direct DB-owner sessions can provision profiles.
-- - Existing RLS policies and table grants are unchanged.
-- - Existing trigger is preserved.
--
-- IMPORTANT:
-- Apply to VKing Chess STAGING only.
-- Review and test before considering production use.
--
-- Idempotent: safe to re-run.
-- ============================================================

CREATE OR REPLACE FUNCTION public.protect_profile_privileged_columns()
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

  v_is_trusted_db_owner boolean :=
    session_user IN ('postgres', 'supabase_admin')
    AND COALESCE(v_role, 'none') IN (
      'none',
      'postgres',
      'supabase_admin'
    );

BEGIN
  -- Allow existing service_role operations and trusted
  -- direct database-owner provisioning sessions.
  --
  -- All other roles remain subject to privileged-column
  -- protection.

  IF v_role IS DISTINCT FROM 'service_role'
     AND NOT v_is_trusted_db_owner
  THEN

    IF NEW.is_admin     IS DISTINCT FROM OLD.is_admin
    OR NEW.is_banned    IS DISTINCT FROM OLD.is_banned
    OR NEW.rating       IS DISTINCT FROM OLD.rating
    OR NEW.rating_peak  IS DISTINCT FROM OLD.rating_peak
    OR NEW.games_played IS DISTINCT FROM OLD.games_played
    OR NEW.games_won    IS DISTINCT FROM OLD.games_won
    OR NEW.games_lost   IS DISTINCT FROM OLD.games_lost
    OR NEW.games_drawn  IS DISTINCT FROM OLD.games_drawn
    OR NEW.coin_balance IS DISTINCT FROM OLD.coin_balance
    THEN

      RAISE EXCEPTION
        'Unauthorized modification of privileged profile columns';

    END IF;

  END IF;

  RETURN NEW;
END;
$$;

-- Existing trigger is intentionally preserved.
-- CREATE OR REPLACE FUNCTION updates the function body
-- used by the existing trigger automatically.

-- ============================================================
-- END MIGRATION 014
-- ============================================================
