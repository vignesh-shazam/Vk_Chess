# VKing Chess — Staging API Integration Test Report

**Suite Location:** [Backend/Tests/Staging/staging.integration.test.mjs](file:///E:/User%20V/Projects/Vk_Chess/Backend/Tests/Staging/staging.integration.test.mjs)  
**Date:** 2026-12-27  
**Execution Command:** `npm run test:staging` (in `Backend/Tests/Staging`)

---

## 1. Setup & Execution Instructions

1. Copy [Backend/Tests/Staging/.env.example](file:///E:/User%20V/Projects/Vk_Chess/Backend/Tests/Staging/.env.example) to `Backend/Tests/Staging/.env` (gitignored).
2. Fill in **Staging-only** values:
   - `STAGING_SUPABASE_URL` & `STAGING_SUPABASE_ANON_KEY` (hard guard aborts if URL contains production ref)
   - `STAGING_PLAYER_A_EMAIL` / `STAGING_PLAYER_A_PASSWORD` & `STAGING_PLAYER_B_EMAIL` / `STAGING_PLAYER_B_PASSWORD`
   - Optional: `STAGING_SUPABASE_SERVICE_ROLE_KEY` (for `fulfill_coin_purchase` idempotency + automatic `STAGING_TEST_*` cleanup), `STAGING_ADMIN_EMAIL` / `STAGING_ADMIN_PASSWORD`, `STAGING_MATCH_SERVICE_URL`, `STAGING_ADMIN_DASHBOARD_URL`.
3. Run:
   ```powershell
   cd Backend\Tests\Staging
   npm run test:staging
   ```
   Targeted scripts: `npm run test:staging:auth`, `npm run test:staging:rls`, `npm run test:staging:billing`, `npm run test:staging:admin`, `npm run test:staging:match`.

---

## 2. Observed Test Results (Current Environment)

**Summary:** `tests 7 | pass 0 | fail 0 | skipped (BLOCKED) 7 | exit code 0`

| Scenario | Status | Details |
|---|---|---|
| `AUTH-API` (invalid creds & unauth denial) | **BLOCKED** | `STAGING_SUPABASE_URL` / `STAGING_SUPABASE_ANON_KEY` not set |
| `AUTH-API` (Player A & B distinct JWTs) | **BLOCKED** | Staging player credentials not configured |
| `PROFILE-RLS` (own read, cross-read, `is_admin`/`coin_balance` escalation, impersonation) | **BLOCKED** | Authenticated staging players unavailable |
| `WALLET-RLS` (own read, cross-read, client insert denial) | **BLOCKED** | Authenticated staging players unavailable |
| `BILLING-RPC` (client RPC denial + `service_role` idempotency) | **BLOCKED** | Authenticated staging player unavailable |
| `ADMIN-AUTHORIZATION` (normal player denied `/api/admin/*`) | **BLOCKED** | `STAGING_ADMIN_DASHBOARD_URL` / Player A unavailable |
| `MATCH-SERVICE` (`/health`, `401` unauth, `403` impersonation, `400` invalid product) | **BLOCKED** | `STAGING_MATCH_SERVICE_URL` / staging players unavailable |
| WebSocket Matchmaking E2E (live server) | **NOT RUN** | Requires live staging MatchService + WebSocket client run |

---

## 3. Security Gaps & Recommendations (Separate from Test Suite)
1. **Live Google Play Store Verification**: Not tested by this suite (`googleapis` + `GOOGLE_SERVICE_ACCOUNT_JSON` + Play Console license test required).
2. **AdMob Server-Side Verification (SSV)**: `ad_ledger` still lacks a live AdMob SSV callback endpoint in MatchService/Supabase Edge Functions.
3. **Admin Dashboard `GET` Action Links**: `ban` and `reports/[id]/action` still accept `GET` for `<a href=...>` links; migrating to `POST` with CSRF protection is recommended.
