# VKing Chess — Supabase Schema & Migration Dependency Audit

**Date:** 2026-12-27  
**Scope:** `Backend/SupabaseSchema/*.sql`, `Backend/MatchService/src/`, `Backend/AdminDashboard/src/`  
**Live Database Action:** **None executed** (read-only audit of repository files).

---

## 1. Root Cause of Missing Tables & `012` Failure

1. **Base VKing Chess migrations were never applied to the live Supabase instance.**
   - The live `public` schema currently contains only `admin_audit_logs` (plural) and `wallpapers`, neither of which is created by any SQL file in `Backend/SupabaseSchema/`. (VKing's migrations create `admin_audit_log` — singular — and do not define `wallpapers`; those two tables appear to be from an earlier/separate setup or manual table creation.)
2. **Why `012_security_rls_hardening.sql` failed with `ERROR: 42P01: relation "match_records" does not exist`:**
   - `012_security_rls_hardening.sql` is a hardening migration that drops/recreates RLS policies on existing tables (`match_records`, `player_inventory`, `ad_ledger`, `purchase_records`, `player_achievements`, `tournaments`, `tournament_standings`, `admin_audit_log`, `profiles`).
   - Because `SETUP_RUN_THIS_IN_SUPABASE.sql` and `003`–`011` had not been run yet, `match_records` (and `profiles`, `purchase_records`, etc.) did not exist.
3. **Why `matches` was listed as missing:**
   - There is **no** `matches` table in the VKing Chess schema or backend code; the authoritative table name is `match_records` (`003_match_records.sql`, queried by `matchSession.js` and `eloCalculator.js`).
4. **Missing `001`/`002` files & `009_social.sql` syntax defect:**
   - `001_profiles.sql` and `002_*.sql` do not exist as separate files; their role is fulfilled by `SETUP_RUN_THIS_IN_SUPABASE.sql` (which creates `profiles`, `admin_audit_log`, and `handle_new_user()`).
   - `009_social.sql` contained doubled single-quotes (`''Pending''`, `''Offline''`) outside dollar-quoted blocks, which would cause a PostgreSQL syntax error (`42601`). This was fixed to standard single-quotes (`'Pending'`, `'Offline'`).

---

## 2. Database Schema Inventory

| Domain | Table / Function | Source File | Referenced By |
|---|---|---|---|
| **Profiles & Auth** | `profiles`, `handle_new_user()` | `SETUP_RUN_THIS_IN_SUPABASE.sql` (+ `008`, `010`, `012`, `013`) | `AuthService`, `AdminDashboard/lib/auth.ts`, `eloCalculator.js`, `verifyPurchase.js` |
| **Admin Audit** | `admin_audit_log` | `SETUP_RUN_THIS_IN_SUPABASE.sql`, `010_admin_dashboard.sql` | `AdminDashboard/src/app/api/admin/*` |
| **Matches** | `match_records` | `003_match_records.sql` | `MatchService/src/session/matchSession.js`, `eloCalculator.js` |
| **Scheduled Play** | `scheduled_invites`, `update_updated_at()` | `004_scheduled_invites.sql` | Unity `ScheduleService` |
| **Inventory / Shop** | `player_inventory` | `005_inventory.sql` | `verifyPurchase.js`, Unity `InventoryService` |
| **Rewarded Ads** | `ad_ledger`, `ad_counts_today` | `006_ad_ledger.sql` | Unity `RewardedAdService` |
| **Billing & Wallet** | `purchase_records`, `wallet_transactions`, `billing_audit_log`, `fulfill_coin_purchase()` | `007_purchase_records.sql`, `013_billing_wallet_fulfillment.sql` | `MatchService/src/billing/verifyPurchase.js`, Unity `PurchaseService` |
| **Competitive** | `player_achievements`, `tournaments`, `tournament_registrations`, `tournament_standings` | `008_competitive.sql` | Unity `Competitive/*` |
| **Social** | `friend_requests`, `player_blocks`, `player_reports`, `player_presence` | `009_social.sql` | Unity `Social/*`, `AdminDashboard` reports |
| **Remote Config** | `app_config` | `011_app_config.sql` | `AdminDashboard/api/admin/config`, Unity `RemoteConfigService` |

---

## 3. Migration Dependency & Safe Execution Order

Run the SQL files in the **Supabase SQL Editor** in this exact order (do **not** skip `SETUP_RUN_THIS_IN_SUPABASE.sql` or `003`–`011`):

1. `Backend/SupabaseSchema/SETUP_RUN_THIS_IN_SUPABASE.sql` — Creates `profiles`, `admin_audit_log`, and `on_auth_user_created` trigger.
2. `Backend/SupabaseSchema/003_match_records.sql` — Creates `match_records` (depends on `profiles`).
3. `Backend/SupabaseSchema/004_scheduled_invites.sql` — Creates `scheduled_invites` and `update_updated_at()` function (required by `005` and `011`).
4. `Backend/SupabaseSchema/005_inventory.sql` — Creates `player_inventory` (depends on `profiles` and `update_updated_at()`).
5. `Backend/SupabaseSchema/006_ad_ledger.sql` — Creates `ad_ledger` and `ad_counts_today` (depends on `profiles`).
6. `Backend/SupabaseSchema/007_purchase_records.sql` — Creates `purchase_records` (depends on `profiles`).
7. `Backend/SupabaseSchema/008_competitive.sql` — Adds rating/stats columns to `profiles`, creates `player_achievements`, `tournaments`, `tournament_registrations`, `tournament_standings`.
8. `Backend/SupabaseSchema/009_social.sql` — Creates `friend_requests`, `player_blocks`, `player_reports`, `player_presence`.
9. `Backend/SupabaseSchema/010_admin_dashboard.sql` — Ensures `is_admin`, `is_banned`, and `admin_audit_log` exist (idempotent with `SETUP_RUN_THIS_IN_SUPABASE.sql`).
10. `Backend/SupabaseSchema/011_app_config.sql` — Creates and seeds `app_config` (depends on `profiles` and `update_updated_at()`).
11. `Backend/SupabaseSchema/012_security_rls_hardening.sql` — Scopes all `"service ..."` policies `TO service_role`, splits `profiles` RLS, and adds `protect_profile_privileged_columns()` + `protect_inventory_ownership_columns()`.
12. `Backend/SupabaseSchema/013_billing_wallet_fulfillment.sql` — Adds `profiles.coin_balance`, `protect_profile_insert_defaults()`, `purchase_records` fulfillment columns + unique `purchase_token` index, `wallet_transactions`, `billing_audit_log`, and `fulfill_coin_purchase()`.

> **Note on `012` and `013`:** Neither `012` nor `013` was weakened to skip missing tables — both correctly require the base schema (`SETUP` + `003`–`011`) to be present first.

---

## 4. Post-Deployment Validation Queries

Run these read-only queries in Supabase SQL Editor after executing steps 1–12:

```sql
-- 1. Verify all expected tables exist in public schema
SELECT tablename
FROM pg_tables
WHERE schemaname = 'public'
ORDER BY tablename;

-- 2. Verify RLS is enabled on all core tables
SELECT relname AS table_name, relrowsecurity AS rls_enabled
FROM pg_class c
JOIN pg_namespace n ON n.oid = c.relnamespace
WHERE n.nspname = 'public' AND c.relkind = 'r'
ORDER BY relname;

-- 3. Verify service-only policies are scoped to service_role (not public)
SELECT tablename, policyname, roles, cmd
FROM pg_policies
WHERE schemaname = 'public'
  AND policyname LIKE 'service%'
ORDER BY tablename, policyname;

-- 4. Verify profile & inventory protection triggers exist
SELECT event_object_table, trigger_name, event_manipulation
FROM information_schema.triggers
WHERE trigger_schema = 'public'
ORDER BY event_object_table, trigger_name;

-- 5. Verify fulfill_coin_purchase RPC exists and is restricted to service_role
SELECT routine_name, security_type
FROM information_schema.routines
WHERE routine_schema = 'public' AND routine_name = 'fulfill_coin_purchase';
```

---

## 5. Manual Configuration Still Required
1. **Review Legacy Tables (`admin_audit_logs`, `wallpapers`)**: Decide whether `admin_audit_logs` (plural) and `wallpapers` in the live DB are from another project or safe to archive/leave untouched (none of the VKing migrations drop them).
2. **Create First Admin User**: After signing up in Supabase Auth, run STEP 7 of `SETUP_RUN_THIS_IN_SUPABASE.sql` (`UPDATE profiles SET is_admin = true WHERE id = '<UUID>';`) via the SQL Editor (`service_role`).
3. **Configure Google OAuth & Production Env Vars**: Enable Google provider in Supabase Auth, set `SUPABASE_URL` / `SUPABASE_SERVICE_ROLE_KEY` / `GOOGLE_SERVICE_ACCOUNT_JSON` on `MatchService` and `AdminDashboard`, and enter `SupabaseUrl` / `SupabaseAnonKey` in `GameConfig.asset`.
