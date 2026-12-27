-- pgTAP Security & Billing Verification Test Suite for VKing Chess
-- Run on a staging/dev Supabase instance AFTER applying SETUP + 003..013.
-- Wrapped in BEGIN ... ROLLBACK so no test data persists.

BEGIN;

SET LOCAL search_path TO public, extensions;
SELECT plan(10);

-- Seed two test auth users & profiles as the connected db owner role (postgres)
-- Note: service_role intentionally lacks write access to auth.users in Supabase.
RESET ROLE;
INSERT INTO auth.users (id, email) VALUES
  ('11111111-1111-1111-1111-111111111111', 'player_a@test.local'),
  ('22222222-2222-2222-2222-222222222222', 'player_b@test.local')
ON CONFLICT (id) DO NOTHING;

INSERT INTO public.profiles (id, username, display_name) VALUES
  ('11111111-1111-1111-1111-111111111111', 'player_a_test', 'Player A'),
  ('22222222-2222-2222-2222-222222222222', 'player_b_test', 'Player B')
ON CONFLICT (id) DO NOTHING;

-- 1 & 2. Authenticated user CANNOT escalate is_admin or coin_balance on profiles
-- (Denied at table-privilege layer with SQLSTATE 42501; trg_protect_profile_privileged_columns provides defense-in-depth)
RESET ROLE;
SET LOCAL ROLE authenticated;
SELECT set_config('request.jwt.claim.sub', '11111111-1111-1111-1111-111111111111', true);
SELECT set_config('request.jwt.claim.role', 'authenticated', true);
SELECT set_config('request.jwt.claims', '{"sub":"11111111-1111-1111-1111-111111111111","role":"authenticated"}', true);

SELECT throws_ok(
  $$UPDATE public.profiles SET is_admin = true WHERE id = '11111111-1111-1111-1111-111111111111'$$,
  '42501',
  NULL,
  'Player cannot set is_admin = true'
);

SELECT throws_ok(
  $$UPDATE public.profiles SET coin_balance = 999999 WHERE id = '11111111-1111-1111-1111-111111111111'$$,
  '42501',
  NULL,
  'Player cannot modify coin_balance directly'
);

-- 2. Authenticated user CANNOT insert into service-only tables
SELECT throws_ok(
  $$INSERT INTO public.purchase_records (transaction_id, product_id, player_id) VALUES ('tx_fake', 'coins_500', '11111111-1111-1111-1111-111111111111')$$,
  NULL,
  'Player cannot insert into purchase_records'
);

SELECT throws_ok(
  $$INSERT INTO public.wallet_transactions (player_id, amount, balance_after, tx_type, reference_id) VALUES ('11111111-1111-1111-1111-111111111111', 500, 500, 'iap_purchase', 'iap:fake')$$,
  NULL,
  'Player cannot insert into wallet_transactions'
);

SELECT throws_ok(
  $$INSERT INTO public.ad_ledger (entry_id, player_id, ad_unit_id, reward_type, amount) VALUES (gen_random_uuid(), '11111111-1111-1111-1111-111111111111', 'unit', 'VirtualCoins', 50)$$,
  NULL,
  'Player cannot insert into ad_ledger'
);

-- 3. Authenticated user CANNOT execute fulfill_coin_purchase RPC
SELECT throws_ok(
  $$SELECT * FROM public.fulfill_coin_purchase('11111111-1111-1111-1111-111111111111', 'tx_rpc_hack', 'coins_500', 'tok_hack', 'com.vigmate.chess', 500, 1)$$,
  NULL,
  'Authenticated user cannot execute fulfill_coin_purchase'
);

-- 4. service_role CAN fulfill purchase atomically and duplicate token is idempotent
RESET ROLE;
SET LOCAL ROLE service_role;
SELECT set_config('request.jwt.claim.role', 'service_role', true);

SELECT results_eq(
  $$SELECT already_fulfilled, new_balance FROM public.fulfill_coin_purchase('11111111-1111-1111-1111-111111111111', 'GPA.1001', 'coins_500', 'tok_1001', 'com.vigmate.chess', 500, 1)$$,
  $$VALUES (false, 500)$$,
  'service_role fulfills coins_500 atomically'
);

SELECT results_eq(
  $$SELECT already_fulfilled, new_balance FROM public.fulfill_coin_purchase('11111111-1111-1111-1111-111111111111', 'GPA.1001', 'coins_500', 'tok_1001', 'com.vigmate.chess', 500, 1)$$,
  $$VALUES (true, 500)$$,
  'Duplicate purchase_token returns already_fulfilled = true without double credit'
);

-- 5. Player A can read own wallet_transactions, cannot read Player B
RESET ROLE;
SET LOCAL ROLE authenticated;
SELECT set_config('request.jwt.claim.sub', '11111111-1111-1111-1111-111111111111', true);
SELECT set_config('request.jwt.claim.role', 'authenticated', true);
SELECT set_config('request.jwt.claims', '{"sub":"11111111-1111-1111-1111-111111111111","role":"authenticated"}', true);

SELECT is(
  (SELECT count(*)::int FROM public.wallet_transactions WHERE player_id = '11111111-1111-1111-1111-111111111111'),
  1,
  'Player A can read own wallet_transactions'
);

SELECT is(
  (SELECT count(*)::int FROM public.wallet_transactions WHERE player_id = '22222222-2222-2222-2222-222222222222'),
  0,
  'Player A cannot read Player B wallet_transactions'
);

SELECT * FROM finish();
RESET ROLE;
ROLLBACK;
