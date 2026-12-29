-- pgTAP Security & Billing Verification Test Suite for VKing Chess
-- Target: Supabase STAGING ONLY (ackgzulrulpkvwaupode). NEVER run on production.
-- Requires: SETUP + 003..013 + 015_stage0_security_hardening.sql (pgTAP 1.3.3+).
-- Run via psql with: sslmode=require, -v ON_ERROR_STOP=1
-- Wrapped in BEGIN ... ROLLBACK so no test data persists.
-- Zero DDL, zero sequences created, zero external side effects.

BEGIN;

SET LOCAL search_path TO public, extensions;
SELECT plan(19);

-- ------------------------------------------------------------------ --
-- Setup: fresh run-unique UUIDs, emails, usernames, tx IDs & tokens
-- (eliminates collisions with existing staging data & handle_new_user())
-- ------------------------------------------------------------------ --
RESET ROLE;
SELECT set_config('pgtap.run_tag', replace(gen_random_uuid()::text, '-', ''), true);
SELECT set_config('pgtap.player_a_id', gen_random_uuid()::text, true);
SELECT set_config('pgtap.player_b_id', gen_random_uuid()::text, true);

DO $$
DECLARE
  v_tag text := current_setting('pgtap.run_tag');
  v_a   uuid := current_setting('pgtap.player_a_id')::uuid;
  v_b   uuid := current_setting('pgtap.player_b_id')::uuid;
BEGIN
  -- Seed auth.users as connected DB owner role (postgres).
  -- Pass unique username/full_name metadata so handle_new_user() trigger cannot collide on profiles.username.
  INSERT INTO auth.users (id, email, raw_user_meta_data) VALUES
    (v_a, 'pgtap_a_' || v_tag || '@test.invalid', jsonb_build_object('username', 'pgtap_a_' || v_tag, 'full_name', 'pgTAP Player A')),
    (v_b, 'pgtap_b_' || v_tag || '@test.invalid', jsonb_build_object('username', 'pgtap_b_' || v_tag, 'full_name', 'pgTAP Player B'))
  ON CONFLICT (id) DO NOTHING;

  -- Fallback profile seed only if on_auth_user_created trigger is absent
  INSERT INTO public.profiles (id, username, display_name) VALUES
    (v_a, 'pgtap_a_' || v_tag, 'pgTAP Player A'),
    (v_b, 'pgtap_b_' || v_tag, 'pgTAP Player B')
  ON CONFLICT (id) DO NOTHING;
END $$;

-- ------------------------------------------------------------------ --
-- 1–6. authenticated (Player A) denied privileged writes & RPC
-- Note: tests 1–2 assert SQLSTATE 42501 (table privilege layer);
--       trg_protect_profile_privileged_columns provides defense-in-depth.
-- ------------------------------------------------------------------ --
RESET ROLE;
SET LOCAL ROLE authenticated;
SELECT set_config('request.jwt.claim.sub',  current_setting('pgtap.player_a_id'), true);
SELECT set_config('request.jwt.claim.role', 'authenticated', true);
SELECT set_config('request.jwt.claims',
  jsonb_build_object('sub', current_setting('pgtap.player_a_id'), 'role', 'authenticated')::text, true);

-- [1]
SELECT throws_ok(
  format($$UPDATE public.profiles SET is_admin = true WHERE id = %L::uuid$$, current_setting('pgtap.player_a_id')),
  '42501',
  NULL,
  'Player A cannot set is_admin = true'
);

-- [2]
SELECT throws_ok(
  format($$UPDATE public.profiles SET coin_balance = 999999 WHERE id = %L::uuid$$, current_setting('pgtap.player_a_id')),
  '42501',
  NULL,
  'Player A cannot modify coin_balance directly'
);

-- [3]
SELECT throws_ok(
  format(
    $$INSERT INTO public.purchase_records (transaction_id, product_id, player_id) VALUES (%L, 'coins_500', %L::uuid)$$,
    'PGTAP_FAKE_' || current_setting('pgtap.run_tag'),
    current_setting('pgtap.player_a_id')
  ),
  '42501',
  NULL,
  'Player A cannot insert into purchase_records'
);

-- [4]
SELECT throws_ok(
  format(
    $$INSERT INTO public.wallet_transactions (player_id, amount, balance_after, tx_type, reference_id) VALUES (%L::uuid, 500, 500, 'iap_purchase', %L)$$,
    current_setting('pgtap.player_a_id'),
    'iap:pgtap_fake_' || current_setting('pgtap.run_tag')
  ),
  '42501',
  NULL,
  'Player A cannot insert into wallet_transactions'
);

-- [5]
SELECT throws_ok(
  format(
    $$INSERT INTO public.ad_ledger (entry_id, player_id, ad_unit_id, reward_type, amount) VALUES (gen_random_uuid(), %L::uuid, 'pgtap_unit', 'VirtualCoins', 50)$$,
    current_setting('pgtap.player_a_id')
  ),
  '42501',
  NULL,
  'Player A cannot insert into ad_ledger'
);

-- [6]
SELECT throws_ok(
  format(
    $$SELECT * FROM public.fulfill_coin_purchase(%L::uuid, %L, 'coins_500', %L, 'com.vigmate.chess', 500, 1)$$,
    current_setting('pgtap.player_a_id'),
    'PGTAP_RPC_HACK_' || current_setting('pgtap.run_tag'),
    'pgtap_tok_hack_' || current_setting('pgtap.run_tag')
  ),
  '42501',
  NULL,
  'Authenticated user cannot execute fulfill_coin_purchase'
);

-- ------------------------------------------------------------------ --
-- 7. anon denied SELECT on public.ad_counts_today (SEC-H02)
-- ------------------------------------------------------------------ --
RESET ROLE;
SET LOCAL ROLE anon;
SELECT set_config('request.jwt.claim.sub',  '', true);
SELECT set_config('request.jwt.claim.role', 'anon', true);
SELECT set_config('request.jwt.claims', '{"role":"anon"}', true);

-- [7]
SELECT throws_ok(
  $$SELECT * FROM public.ad_counts_today LIMIT 1$$,
  '42501',
  NULL,
  'anon cannot query public.ad_counts_today'
);

-- ------------------------------------------------------------------ --
-- 8–13. service_role billing RPC & seed fixtures for RLS tests
-- (explicitly clear request.jwt.claim.sub and overwrite request.jwt.claims)
-- ------------------------------------------------------------------ --
RESET ROLE;
SET LOCAL ROLE service_role;
SELECT set_config('request.jwt.claim.sub',  '', true);
SELECT set_config('request.jwt.claim.role', 'service_role', true);
SELECT set_config('request.jwt.claims', '{"role":"service_role"}', true);

-- Seed ad_ledger rows (for tests 16–17), TrialActive inventory rows (for tests 18–19),
-- and one revoked purchase row (for test 13)
DO $$
DECLARE
  v_tag text := current_setting('pgtap.run_tag');
  v_a   uuid := current_setting('pgtap.player_a_id')::uuid;
  v_b   uuid := current_setting('pgtap.player_b_id')::uuid;
BEGIN
  INSERT INTO public.ad_ledger (entry_id, player_id, ad_unit_id, reward_type, amount, granted_at) VALUES
    (gen_random_uuid(), v_a, 'pgtap_unit', 'VirtualCoins', 25, now()),
    (gen_random_uuid(), v_b, 'pgtap_unit', 'VirtualCoins', 25, now());

  INSERT INTO public.player_inventory (player_id, item_id, ownership_state, trial_expires_at, is_equipped) VALUES
    (v_a, 'pgtap_trial_active_'  || v_tag, 'TrialActive', now() + interval '1 hour',  false),
    (v_a, 'pgtap_trial_expired_' || v_tag, 'TrialActive', now() - interval '1 hour',  false);

  INSERT INTO public.purchase_records (transaction_id, product_id, player_id, state, fulfillment_status, purchase_token, server_verified) VALUES
    ('PGTAP_REV_' || v_tag, 'coins_100', v_a, 'Refunded', 'revoked', 'pgtap_tok_rev_' || v_tag, true);
END $$;

-- [8]
SELECT results_eq(
  format(
    $$SELECT already_fulfilled, new_balance FROM public.fulfill_coin_purchase(%L::uuid, %L, 'coins_500', %L, 'com.vigmate.chess', 500, 1)$$,
    current_setting('pgtap.player_a_id'),
    'PGTAP_GPA_' || current_setting('pgtap.run_tag'),
    'pgtap_tok_' || current_setting('pgtap.run_tag')
  ),
  $$VALUES (false, 500)$$,
  'service_role fulfills coins_500 atomically'
);

-- [9]
SELECT results_eq(
  format(
    $$SELECT already_fulfilled, new_balance FROM public.fulfill_coin_purchase(%L::uuid, %L, 'coins_500', %L, 'com.vigmate.chess', 500, 1)$$,
    current_setting('pgtap.player_a_id'),
    'PGTAP_GPA_' || current_setting('pgtap.run_tag'),
    'pgtap_tok_' || current_setting('pgtap.run_tag')
  ),
  $$VALUES (true, 500)$$,
  'Duplicate purchase_token returns already_fulfilled = true without double credit'
);

-- [10]
SELECT throws_ok(
  format(
    $$SELECT * FROM public.fulfill_coin_purchase(%L::uuid, %L, 'coins_999999', %L, 'com.vigmate.chess', 999999, 1)$$,
    current_setting('pgtap.player_a_id'),
    'PGTAP_BADPROD_' || current_setting('pgtap.run_tag'),
    'pgtap_tok_badprod_' || current_setting('pgtap.run_tag')
  ),
  'P0001',
  'Unsupported consumable product_id: coins_999999',
  'service_role fulfill_coin_purchase rejects unsupported product_id'
);

-- [11]
SELECT throws_ok(
  format(
    $$SELECT * FROM public.fulfill_coin_purchase(%L::uuid, %L, 'coins_100', %L, 'com.vigmate.chess', 1100, 11)$$,
    current_setting('pgtap.player_a_id'),
    'PGTAP_BADQTY_' || current_setting('pgtap.run_tag'),
    'pgtap_tok_badqty_' || current_setting('pgtap.run_tag')
  ),
  'P0001',
  'Invalid purchase quantity: 11',
  'service_role fulfill_coin_purchase rejects quantity > 10'
);

-- [12]
SELECT throws_ok(
  format(
    $$SELECT * FROM public.fulfill_coin_purchase(%L::uuid, %L, 'coins_100', %L, 'com.vigmate.chess', 50000, 1)$$,
    current_setting('pgtap.player_a_id'),
    'PGTAP_BADCOINS_' || current_setting('pgtap.run_tag'),
    'pgtap_tok_badcoins_' || current_setting('pgtap.run_tag')
  ),
  'P0001',
  'Coin grant mismatch for coins_100 (expected 100, got 50000)',
  'service_role fulfill_coin_purchase rejects coin grant mismatch'
);

-- [13]
SELECT throws_ok(
  format(
    $$SELECT * FROM public.fulfill_coin_purchase(%L::uuid, %L, 'coins_100', %L, 'com.vigmate.chess', 100, 1)$$,
    current_setting('pgtap.player_a_id'),
    'PGTAP_REV_' || current_setting('pgtap.run_tag'),
    'pgtap_tok_rev_' || current_setting('pgtap.run_tag')
  ),
  'P0001',
  'Purchase token has been revoked',
  'service_role fulfill_coin_purchase rejects revoked purchase token'
);

-- ------------------------------------------------------------------ --
-- 14–19. authenticated (Player A) RLS isolation & TrialActive guards
-- ------------------------------------------------------------------ --
RESET ROLE;
SET LOCAL ROLE authenticated;
SELECT set_config('request.jwt.claim.sub',  current_setting('pgtap.player_a_id'), true);
SELECT set_config('request.jwt.claim.role', 'authenticated', true);
SELECT set_config('request.jwt.claims',
  jsonb_build_object('sub', current_setting('pgtap.player_a_id'), 'role', 'authenticated')::text, true);

-- [14]
SELECT is(
  (SELECT count(*)::int FROM public.wallet_transactions WHERE player_id = current_setting('pgtap.player_a_id')::uuid),
  1,
  'Player A can read own wallet_transactions'
);

-- [15]
SELECT is(
  (SELECT count(*)::int FROM public.wallet_transactions WHERE player_id = current_setting('pgtap.player_b_id')::uuid),
  0,
  'Player A cannot read Player B wallet_transactions'
);

-- [16]
SELECT is(
  (SELECT count(*)::int FROM public.ad_counts_today WHERE player_id = current_setting('pgtap.player_a_id')::uuid),
  1,
  'Player A can read own ad_counts_today row'
);

-- [17]
SELECT is(
  (SELECT count(*)::int FROM public.ad_counts_today WHERE player_id = current_setting('pgtap.player_b_id')::uuid),
  0,
  'Player A cannot read Player B ad_counts_today row'
);

-- [18]
SELECT throws_ok(
  format(
    $$UPDATE public.player_inventory SET ownership_state = 'Owned' WHERE player_id = %L::uuid AND item_id = %L$$,
    current_setting('pgtap.player_a_id'),
    'pgtap_trial_active_' || current_setting('pgtap.run_tag')
  ),
  'P0001',
  'Unauthorized promotion of TrialActive inventory item',
  'Player A cannot promote TrialActive inventory item to Owned'
);

-- [19]
SELECT throws_ok(
  format(
    $$UPDATE public.player_inventory SET is_equipped = true WHERE player_id = %L::uuid AND item_id = %L$$,
    current_setting('pgtap.player_a_id'),
    'pgtap_trial_expired_' || current_setting('pgtap.run_tag')
  ),
  'P0001',
  'Cannot equip expired trial item',
  'Player A cannot equip expired TrialActive inventory item'
);

SELECT * FROM finish();
RESET ROLE;
ROLLBACK;
