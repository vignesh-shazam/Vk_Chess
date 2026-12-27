# VKing Chess — Supabase Staging Deployment & Integration Testing Checklist

**Purpose:** Prepare an isolated **Supabase Staging** project for end-to-end integration testing without touching production databases, production keys, or production billing.

---

## 1. Staging Isolation & Hardcoded Configuration Audit

Verified across `Backend/` and `Assets/_Project/`:
- **No hardcoded production Supabase URLs or keys** exist in runtime or backend code (`GameConfig.cs`, `GameConfig.asset`, and `AdminDashboard/.env.example` use `PLACEHOLDER` values; `SETUP_RUN_THIS_IN_SUPABASE.sql:3` contains only a dashboard comment).
- **Package ID**: `com.vigmate.chess` (`GameConfig.cs`, `GameConfig.asset`, `AndroidManifest.xml`, `ProjectSettings.asset`, and `verifyPurchase.js` fallback). Override `GOOGLE_PACKAGE_NAME` in staging if testing a separate staging application ID.
- **Switching Staging Independently from Production**:
  - **MatchService**: Reads `SUPABASE_URL`, `SUPABASE_SERVICE_ROLE_KEY`, `PORT`, `NODE_ENV`, `GOOGLE_PACKAGE_NAME`, `GOOGLE_SERVICE_ACCOUNT_JSON` from environment variables (`.env` / host secrets).
  - **AdminDashboard**: Reads `NEXT_PUBLIC_SUPABASE_URL`, `NEXT_PUBLIC_SUPABASE_ANON_KEY`, `SUPABASE_SERVICE_ROLE_KEY`, `ADMIN_JWT_SECRET`, `MATCH_SERVICE_URL` from `.env.local` or deployment environment.
  - **Unity Client**: Reads `Assets/_Project/Resources/GameConfig.asset`. Point a staging build's `GameConfig.asset` to your **staging** `SupabaseUrl`, **staging** `SupabaseAnonKey`, and **staging** `MatchServiceUrl` (never commit real keys).

---

## 2. Required Staging Environment Variables & Secrets

### MatchService (`Backend/MatchService`)
| Variable | Purpose | Staging Rule |
|---|---|---|
| `PORT` | HTTP + WS listener port | `8080` (or platform port) |
| `NODE_ENV` | Controls stub vs strict verification | `development` for stub/mock tests, `production` for Google Play API tests |
| `SUPABASE_URL` | Staging Supabase project URL | **Must be Staging URL** |
| `SUPABASE_SERVICE_ROLE_KEY` | Staging `service_role` key (server-only) | **Never expose to Unity or browser** |
| `GOOGLE_PACKAGE_NAME` | Expected Android package | `com.vigmate.chess` (or staging ID) |
| `GOOGLE_SERVICE_ACCOUNT_JSON` | Google Play Android Publisher JSON | Optional in `NODE_ENV=development`; required for live Play Console license tests |

### AdminDashboard (`Backend/AdminDashboard`)
- `NEXT_PUBLIC_SUPABASE_URL` (Staging URL)
- `NEXT_PUBLIC_SUPABASE_ANON_KEY` (Staging anon key)
- `SUPABASE_SERVICE_ROLE_KEY` (Staging `service_role` key — server-only)
- `ADMIN_JWT_SECRET` (Unique random secret for staging)
- `MATCH_SERVICE_URL` (Staging MatchService URL)

---

## 3. Staging Migration Execution Order & Partial-Migration Recovery

All 12 migration files (`SETUP` + `003`–`013`) now include `IF NOT EXISTS` + `DROP POLICY IF EXISTS` + `DROP TRIGGER IF EXISTS` so they are safe to re-run on a partially migrated staging database without dropping existing tables or data (`admin_audit_logs` and `wallpapers` are untouched).

### Before Re-Running on Partially Migrated Staging
1. Inspect existing tables in Staging SQL Editor:
   ```sql
   SELECT tablename FROM pg_tables WHERE schemaname = 'public' ORDER BY tablename;
   ```
2. Run **each entire file** from line 1 to the end (do not paste partial snippets — `006_ad_ledger.sql` previously failed with `ERROR 42601: syntax error near "amount", line 2` when only a partial fragment was executed).

### Execution Order
1. `Backend/SupabaseSchema/SETUP_RUN_THIS_IN_SUPABASE.sql` (already succeeded — safe to skip or re-run)
2. `Backend/SupabaseSchema/003_match_records.sql` (re-run)
3. `Backend/SupabaseSchema/004_scheduled_invites.sql` (re-run)
4. `Backend/SupabaseSchema/005_inventory.sql` (re-run)
5. `Backend/SupabaseSchema/006_ad_ledger.sql` (**must run full file** — creates missing `ad_ledger` required by `012` & `013`)
6. `Backend/SupabaseSchema/007_purchase_records.sql` (re-run)
7. `Backend/SupabaseSchema/008_competitive.sql` (re-run)
8. `Backend/SupabaseSchema/009_social.sql` (re-run)
9. `Backend/SupabaseSchema/010_admin_dashboard.sql` (already succeeded — safe to skip or re-run)
10. `Backend/SupabaseSchema/011_app_config.sql` (re-run)
11. `Backend/SupabaseSchema/012_security_rls_hardening.sql` (re-run after `006` succeeds)
12. `Backend/SupabaseSchema/013_billing_wallet_fulfillment.sql` (re-run after `006` and `012` succeed)

### Post-Migration Verification
- Run [security_rls_pgtap.sql](file:///E:/User%20V/Projects/Vk_Chess/Backend/SupabaseSchema/tests/security_rls_pgtap.sql) in Staging SQL Editor (`10/10` assertions must pass; wrapped in `BEGIN ... ROLLBACK`).
- Verify `pg_tables`, `pg_policies`, `information_schema.triggers`, and `fulfill_coin_purchase` routine grants using the validation queries in [SUPABASE_SCHEMA_AND_MIGRATION_AUDIT.md](file:///E:/User%20V/Projects/Vk_Chess/Docs/Release/SUPABASE_SCHEMA_AND_MIGRATION_AUDIT.md).

---

## 4. API-Level Staging Tests (by Role)

Run against your **Staging** Supabase REST/RPC + Staging MatchService (replacing `<STAGING_URL>`, `<ANON_KEY>`, `<PLAYER_JWT>`, `<ADMIN_JWT>`, `<SERVICE_KEY>`):

1. **Anonymous (`anon`)**:
   - `GET <STAGING_URL>/rest/v1/tournaments` with `apikey: <ANON_KEY>` → **200** (public read).
   - `POST <STAGING_URL>/rest/v1/purchase_records` with `apikey: <ANON_KEY>` → **401/403** (blocked).
   - `POST <STAGING_URL>/rest/v1/rpc/fulfill_coin_purchase` with `apikey: <ANON_KEY>` → **401/403** (`permission denied`).
2. **Authenticated Player (`authenticated`)**:
   - `GET <STAGING_URL>/rest/v1/profiles?id=eq.<PLAYER_UUID>` with `Authorization: Bearer <PLAYER_JWT>` → **200** (own row).
   - `PATCH <STAGING_URL>/rest/v1/profiles?id=eq.<PLAYER_UUID>` body `{"is_admin":true}` or `{"coin_balance":99999}` → **400/500** (`Unauthorized modification of privileged profile columns`).
   - `POST <STAGING_URL>/rest/v1/wallet_transactions` → **401/403** (blocked).
   - `POST <STAGING_MATCHSERVICE>/billing/verify` without `Authorization` → **401**; with `<PLAYER_JWT>` and `coins_100` stub token (when staging `NODE_ENV=development`) → **200**, `coinsGranted: 100`.
3. **Admin (`is_admin = true` on `profiles`)**:
   - `GET <STAGING_DASHBOARD>/api/admin/config` without cookie → **401**; with `admin-token` cookie → **200**.
4. **`service_role`**:
   - `POST <STAGING_URL>/rest/v1/rpc/fulfill_coin_purchase` with `Authorization: Bearer <SERVICE_KEY>` → **200** (`already_fulfilled: false`), repeat with same `purchase_token` → **200** (`already_fulfilled: true`, unchanged balance).

---

## 5. Staging Test Report Template

```markdown
# Staging Integration Test Report
- **Date:** YYYY-MM-DD
- **Staging Supabase Ref:** <staging-ref>
- **MatchService URL:** <staging-ws-http-url>
- **Tester:** <name>

| Test Area | Expected | Observed | Pass/Fail |
|---|---|---|---|
| Migrations `SETUP` + `003`–`013` | Zero SQL errors | | |
| `security_rls_pgtap.sql` | 10/10 assertions pass | | |
| `anon` write denial | Blocked (401/403) | | |
| `authenticated` escalation denial | Blocked by trigger | | |
| `authenticated` own-data read | 200 own rows only | | |
| `admin` dashboard config/ban API | 401 unauth, 200 admin | | |
| `service_role` atomic fulfillment + dedup | Credited once, cached on retry | | |
| MatchService WebSocket matchmaking | Match starts & persists to `match_records` | | |

**Sign-off:** [ ] Approved for Production Migration
```
