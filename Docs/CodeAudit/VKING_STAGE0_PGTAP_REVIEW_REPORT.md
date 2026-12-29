# VKing Chess — Stage 0 pgTAP Security Suite Review Report

**File Reviewed & Updated:** [security_rls_pgtap.sql](file:///e:/User%20V/Projects/Vk_Chess/Backend/SupabaseSchema/tests/security_rls_pgtap.sql)  
**Target Environment:** Supabase **STAGING** only (`ackgzulrulpkvwaupode`) — **NOT executed against any database**  
**Date:** 2026-12-28  
**Compatibility Target:** `pgTAP 1.3.3+`, PostgreSQL `15+`, schema `SETUP + 003..013 + 015_stage0_security_hardening.sql` (compatible with staging `014`)

---

## 1. Assertion Count Audit

- **Original file:** `SELECT plan(10);` with **10** assertions (matching count, but missing all Migration `015` checks and using weak `NULL` errcodes on 4 `throws_ok` calls).
- **Updated file:** `SELECT plan(19);` with **19** explicitly numbered assertions (`[1]`–`[19]`):
  - `[1]–[2]` (`authenticated`): `profiles.is_admin` and `profiles.coin_balance` UPDATE denied (`42501`)
  - `[3]–[5]` (`authenticated`): `purchase_records`, `wallet_transactions`, `ad_ledger` INSERT denied (`42501`)
  - `[6]` (`authenticated`): `fulfill_coin_purchase` EXECUTE denied (`42501`)
  - `[7]` (`anon`): `ad_counts_today` SELECT denied (`42501`) — `SEC-H02`
  - `[8]–[9]` (`service_role`): `fulfill_coin_purchase` happy path `(false, 500)` & duplicate idempotency `(true, 500)`
  - `[10]–[13]` (`service_role`): `fulfill_coin_purchase` rejects unsupported `product_id`, `quantity = 11`, coin mismatch `50000`, and revoked token (`P0001` exact message) — `SEC-M01`
  - `[14]–[15]` (`authenticated`): `wallet_transactions` own read (`1`) & cross-player isolation (`0`)
  - `[16]–[17]` (`authenticated`): `ad_counts_today` own row (`1`) & cross-player isolation (`0`) — `SEC-H02`
  - `[18]–[19]` (`authenticated`): `player_inventory` rejects `TrialActive → Owned` & expired trial equip (`P0001` exact message) — `SEC-H03` / `ARCH-C01`

---

## 2. Issues Found & Fixed

| # | Severity | Issue in Original `security_rls_pgtap.sql` | Fix Applied |
|---|---|---|---|
| 1 | **High** | **Weak `throws_ok` 3-arg calls with `NULL` errcode** (lines 47–69): could falsely pass on *any* error (e.g., typo/syntax/`42703`) instead of verifying privilege denial. | Switched all `throws_ok` calls to unambiguous **4-argument** `throws_ok(sql, errcode, errmsg, description)` asserting explicit `'42501'` (`[1]–[7]`) or exact `'P0001'` message strings (`[10]–[13]`, `[18]–[19]`). |
| 2 | **High** | **Collision & dirty-state risk** from hardcoded UUIDs (`11111111-...`, `22222222-...`), emails (`player_a@test.local`), tx ID (`GPA.1001`), and token (`tok_1001`). Also `handle_new_user()` derives `username` from email prefix (`player_a`), risking `profiles_username_key` unique violation against existing staging accounts, and ignoring conflicts leaves dirty `coin_balance`/`wallet_transactions` causing false failures. | Replaced with per-run `gen_random_uuid()` UUIDs + `pgtap.run_tag` stored in transaction-local GUCs (`is_local = true`), RFC 2606 `@test.invalid` emails, unique `raw_user_meta_data` (`username`/`full_name`), and `PGTAP_*`/`pgtap_tok_*` IDs/tokens. |
| 3 | **Medium** | **Stale JWT claims on role switch**: `service_role` block (lines 71–73) updated `request.jwt.claim.role` without clearing `request.jwt.claim.sub` or updating `request.jwt.claims` (which still carried `authenticated` + Player A UUID). | Explicitly set all three GUCs (`request.jwt.claim.sub`, `request.jwt.claim.role`, `request.jwt.claims`) on every switch (`authenticated`, `anon`, `service_role`). |
| 4 | **Medium** | **Zero coverage for Migration `015` controls** (`ad_counts_today`, `player_inventory` `TrialActive` trigger, `fulfill_coin_purchase` allowlist/quantity/mismatch/revoked). | Added assertions `[7]`, `[10]–[13]`, `[16]–[19]` without weakening any existing assertion. |

---

## 3. Compatibility & Rollback Safety Review

- **Schema & Trigger Compatibility:**
  - `auth.users` insert uses `(id, email, raw_user_meta_data)` matching Supabase GoTrue schema and `SETUP_RUN_THIS_IN_SUPABASE.sql:139-151` (`handle_new_user()`). Fallback `INSERT INTO public.profiles` uses the identical unique `username` and `ON CONFLICT (id) DO NOTHING`.
  - Runs as connected DB owner (`RESET ROLE;`) for `auth.users`/`profiles` seeding (does NOT grant `auth.users` access to `service_role`).
  - Compatible with `014_staging_admin_provisioning_trigger.sql` and `015_stage0_security_hardening.sql` (all `RAISE EXCEPTION` strings verified character-for-character against `015`).
  - `ad_ledger` seed provides `entry_id`, `player_id`, `ad_unit_id`, `reward_type`, `amount`, `granted_at = now()` (`006_ad_ledger.sql`).
  - `player_inventory` seed provides `is_equipped` and `trial_expires_at` (`005` + `015`).
  - `purchase_records` revoked seed provides all `NOT NULL` columns (`007` + `013`).
- **Rollback & Side Effects:**
  - Wrapped in `BEGIN; ... ROLLBACK;`.
  - **Zero DDL**, zero `CREATE EXTENSION`, zero `TRUNCATE`, zero sequence increments (`gen_random_uuid()` is UUIDv4), zero external network/webhook calls.
  - All `set_config(..., true)` calls use `is_local = true` and vanish automatically on rollback.
  - Run with `psql -v ON_ERROR_STOP=1` so any mid-script failure aborts the connection and auto-rolls back the open transaction.

---

## 4. Safe Manual Staging Execution Command (Do NOT Run Automatically)

Run interactively from PowerShell against **STAGING (`ackgzulrulpkvwaupode`)** only — prompts securely for password without echoing or storing it:

```powershell
$dbHost = "db.ackgzulrulpkvwaupode.supabase.co"  # verify exact staging host (or pooler host) from Supabase Settings > Database
$securePw = Read-Host -Prompt "Enter STAGING Postgres password" -AsSecureString
$env:PGPASSWORD = [System.Net.NetworkCredential]::new("", $securePw).Password
try {
  psql "host=$dbHost port=5432 dbname=postgres user=postgres sslmode=require" `
    -v ON_ERROR_STOP=1 `
    -f "E:\User V\Projects\Vk_Chess\Backend\SupabaseSchema\tests\security_rls_pgtap.sql"
} finally {
  Remove-Item Env:PGPASSWORD -ErrorAction SilentlyContinue
  Remove-Variable securePw -ErrorAction SilentlyContinue
}
```
*(Expected output: `1..19`, `ok 1` through `ok 19`, `ROLLBACK`, exit code `0`.)*

---

## 5. Remaining Risks

1. **Not executed yet:** Syntax and runtime assertions have been verified statically against `005`/`006`/`007`/`012`/`013`/`014`/`015` — live PostgreSQL execution against `ackgzulrulpkvwaupode` is still required.
2. **UTC day-boundary edge case:** `ad_counts_today` uses `current_date AT TIME ZONE 'UTC'`, assuming UTC server timezone (Supabase default).
3. **`profiles` tests `[1]–[2]`:** Assert `42501` (table privilege layer), which intentionally stops the statement before `trg_protect_profile_privileged_columns` executes; if column-level `UPDATE` grants are ever opened on `profiles` later, tests `[1]–[2]` will need updating to assert `P0001`.
4. **`auth.users` column assumptions:** Verified `(id, email)` previously succeeded on staging; `raw_user_meta_data` (`jsonb`) is standard in Supabase GoTrue — verify on first run.
5. **No direct `supabase_admin` / PostgREST HTTP context:** `psql` simulates roles via `SET LOCAL ROLE` + JWT GUCs, which complements (does not replace) the already-passing `17/17` HTTP `staging.integration.test.mjs` suite.
6. **Non-executed check:** Exact `psql` error-message formatting for `[10]–[13]` and `[18]–[19]` depends on `015` strings matching verbatim; confirmed statically against `015_stage0_security_hardening.sql`.
