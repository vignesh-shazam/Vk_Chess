# VKing Chess — Security & Backend Reliability Remediation Report

## 1. Executive Summary
A security and backend reliability audit was conducted across the VKing Chess stack:
- **Supabase Database & RLS** (`Backend/SupabaseSchema/*.sql`)
- **Authoritative MatchService & Billing Verification** (`Backend/MatchService/src/`)
- **Next.js Admin Dashboard** (`Backend/AdminDashboard/src/`)
- **Unity 6 Android Client** (`Assets/_Project/Scripts/`)

All **9 verified findings** (`SEC-01` through `SEC-09`) are documented in [SECURITY_AUDIT_REPORT.md](file:///E:/User%20V/Projects/Vk_Chess/Docs/Security/SECURITY_AUDIT_REPORT.md). High-confidence remediations were implemented across SQL migrations, MatchService, AdminDashboard, and the Unity client without altering gameplay rules, matchmaking behavior, UI design, or database schemas.

---

## 2. Findings & Remediation Status

| ID | Severity | Area | Status | Summary |
|---|---|---|---|---|
| **SEC-01** | Critical | Supabase RLS (`profiles`) | **Migration Created** | Split `profiles` `"own profile"` `FOR ALL` policy into explicit `SELECT`, `INSERT`, `UPDATE` policies and added `protect_profile_privileged_columns()` trigger blocking non-`service_role` modifications to `is_admin`, `is_banned`, `rating`, `rating_peak`, `games_played`, `games_won`, `games_lost`, `games_drawn`. |
| **SEC-02** | Critical | Supabase RLS (Service-Only Tables) | **Migration Created** | Scoped `"service insert"` / `"service update"` / `"service upsert"` / `"service manage"` policies strictly `TO service_role` on `match_records`, `player_inventory`, `ad_ledger`, `purchase_records`, `player_achievements`, `tournaments`, `tournament_standings`, and `admin_audit_log`. |
| **SEC-03** | Critical | MatchService Billing (`verifyPurchase.js`) | **Fixed & Verified** | Enforced Supabase JWT verification (`verifyToken` from `Authorization: Bearer` header), bound purchase attribution to `verifiedUser.userId` (returning `401` on missing/invalid token, `403` on `playerId` mismatch), and restricted `stub-`/`mock-` token fallback to `NODE_ENV !== 'production'` (`503` in production if `googleapis` is missing). |
| **SEC-04** | Critical | Admin Dashboard API (`/api/admin/config`) | **Fixed & Verified** | Added `admin-token` cookie + `getAdminUser(token)` check on `GET`, validated JSON body and keys on `POST`, sanitized error responses, and logged `update_app_config` to `admin_audit_log`. |
| **SEC-05** | High | MatchService Draw Logic (`matchSession.js`, `messageHandler.js`) | **Fixed & Verified** | Tracked `_pendingDrawOfferBy` in `MatchSession`, cleared pending offers on move, required authenticated `userId` in `handleDrawAccept(userId)`, and verified `side !== _pendingDrawOfferBy` so a player cannot accept their own draw or force a draw without an active offer. |
| **SEC-06** | High | MatchService Auth & DoS Guards (`index.js`, `messageHandler.js`) | **Fixed & Verified** | Added `maxPayload: 64 * 1024` to `WebSocketServer` and rejected unauthenticated sockets (`!userId`) upfront on `make_move`, `resign`, `offer_draw`, and `accept_draw`. |
| **SEC-07** | High | Admin Dashboard Actions (`ban/route.ts`, `reports/[id]/action/route.ts`) | **Fixed & Verified** | Added UUID format validation, self-ban prevention (`params.id === admin.userId`), database error checks, and `admin_audit_log` entries while preserving `GET` redirect behavior used by dashboard `<a href=...>` links. |
| **SEC-08** | Medium | Client-Side Coin & Ad State (`CoinWallet.cs`, `RewardedAdService.cs`) | **Documented (Deferred Server SSV)** | Local `PlayerPrefs` remains a UI/offline cache; authoritative balance and AdMob Server-Side Verification (SSV) must be configured in the AdMob console and edge/backend endpoints. |
| **SEC-09** | Medium | Client Token Logging (`GooglePlayBillingProvider.cs`) | **Fixed & Verified** | Removed `purchaseToken` from `Debug.Log` statements at lines 85, 111, and 124. |

---

## 3. Files Changed & Created

### Created
- [SECURITY_AUDIT_REPORT.md](file:///E:/User%20V/Projects/Vk_Chess/Docs/Security/SECURITY_AUDIT_REPORT.md) — Complete Phase 1–7 audit findings (`SEC-01`–`SEC-09`).
- [012_security_rls_hardening.sql](file:///E:/User%20V/Projects/Vk_Chess/Backend/SupabaseSchema/012_security_rls_hardening.sql) — Idempotent Supabase RLS and trigger hardening migration.
- [SECURITY_REMEDIATION_REPORT.md](file:///E:/User%20V/Projects/Vk_Chess/Docs/Security/SECURITY_REMEDIATION_REPORT.md) — This report.

### Modified
- [verifyPurchase.js](file:///E:/User%20V/Projects/Vk_Chess/Backend/MatchService/src/billing/verifyPurchase.js) — JWT auth enforcement, `authoritativePlayerId` binding, production stub guard.
- [index.js](file:///E:/User%20V/Projects/Vk_Chess/Backend/MatchService/src/index.js) — `maxPayload: 64 * 1024` on `WebSocketServer`.
- [messageHandler.js](file:///E:/User%20V/Projects/Vk_Chess/Backend/MatchService/src/session/messageHandler.js) — Authenticated `userId` checks on gameplay/draw messages and `userId` forwarding to `handleDrawAccept`.
- [matchSession.js](file:///E:/User%20V/Projects/Vk_Chess/Backend/MatchService/src/session/matchSession.js) — `_pendingDrawOfferBy` state tracking and validation.
- [route.ts](file:///E:/User%20V/Projects/Vk_Chess/Backend/AdminDashboard/src/app/api/admin/config/route.ts) — `GET` admin auth, `POST` validation, sanitized errors, `admin_audit_log` logging.
- [route.ts](file:///E:/User%20V/Projects/Vk_Chess/Backend/AdminDashboard/src/app/api/admin/players/[id]/ban/route.ts) — UUID validation, self-ban check, error checks, `admin_audit_log` logging.
- [route.ts](file:///E:/User%20V/Projects/Vk_Chess/Backend/AdminDashboard/src/app/api/admin/reports/[id]/action/route.ts) — UUID validation, error checks, `admin_audit_log` logging.
- [GooglePlayBillingProvider.cs](file:///E:/User%20V/Projects/Vk_Chess/Assets/_Project/Scripts/Purchases/GooglePlayBillingProvider.cs) — Removed `purchaseToken` from `Debug.Log` calls.

---

## 4. Database Policies Reviewed & Migration Details
Reviewed `SETUP_RUN_THIS_IN_SUPABASE.sql`, `003_match_records.sql`, `005_inventory.sql`, `006_ad_ledger.sql`, `007_purchase_records.sql`, `008_competitive.sql`, and `010_admin_dashboard.sql`.

`Backend/SupabaseSchema/012_security_rls_hardening.sql` performs the following non-destructive changes:
1. Drops and recreates `"service insert"`, `"service insert ad ledger"`, `"service insert purchases"`, `"service update purchases"`, `"service upsert achievements"`, `"service manage tournaments"`, `"service update standings"`, and `"service insert audit log"` with explicit `TO service_role`.
2. Replaces `"own profile"` (`FOR ALL`) on `profiles` with `"read own profile"` (`FOR SELECT`), `"insert own profile"` (`FOR INSERT` enforcing `COALESCE(is_admin, false) = false AND COALESCE(is_banned, false) = false`), and `"update own profile"` (`FOR UPDATE`).
3. Adds `public.protect_profile_privileged_columns()` (`BEFORE UPDATE` trigger `trg_protect_profile_privileged_columns` on `profiles`) to reject non-`service_role` updates to `is_admin`, `is_banned`, `rating`, `rating_peak`, `games_played`, `games_won`, `games_lost`, and `games_drawn`.
4. Adds `public.protect_inventory_ownership_columns()` (`BEFORE UPDATE` trigger on `player_inventory`) to prevent client tampering with ownership/purchase columns.

---

## 5. Verification & Test Results

| Check | Command / Scope | Observed Result |
|---|---|---|
| **MatchService Syntax** | `node -c` on `verifyPurchase.js`, `index.js`, `messageHandler.js`, `matchSession.js` | **PASS** (exit code 0). |
| **MatchService Security Tests** | Node test run (with `NODE_PATH` pointing to `Backend\AdminDashboard\node_modules` because `Backend\MatchService\node_modules` is not installed) testing `MatchSession` draw offer/accept rules and `verifyPurchase` `401` unauthorized rejection | **PASS** (`SECURITY_DRAW_TEST:PASS`, `SECURITY_BILLING_UNAUTH_TEST:PASS`, exit code 0). Note: `[ChessRules] chess.js not installed` and `[Billing] googleapis not installed` dev warnings appeared in the test environment. |
| **AdminDashboard TypeScript** | `npx tsc --noEmit` in `Backend\AdminDashboard` | **PASS** (`DASHBOARD_TSC:0`). |
| **AdminDashboard Production Build** | `npm run build` (`next build`) in `Backend\AdminDashboard` | **PASS** (`DASHBOARD_BUILD:0`, exit code 0; 17/17 static pages generated, all API routes compiled). |
| **Unity C# Compilation** | `dotnet build` on `ChessRealms.Tests.EditMode.csproj` (building `ChessRealms.dll` and `ChessRealms.Tests.EditMode.dll`) | **PASS** (`Build succeeded. 0 Warning(s), 0 Error(s)`, exit code 0). |
| **Live Supabase Migration & E2E Tests** | Live execution of `012_security_rls_hardening.sql` and live HTTP/WS integration tests against Supabase | **Not Run** (requires live Supabase project credentials/SQL Editor execution; no live DB mutations were performed). |

---

## 6. Remaining Risks & Manual Configuration Required
1. **Apply Migration `012_security_rls_hardening.sql`**: Must be executed in the Supabase SQL Editor (or via Supabase CLI migration push) for `SEC-01` and `SEC-02` to take effect on the live database.
2. **Install `MatchService` Production Dependencies**: Ensure `Backend/MatchService` has `npm install` run (`@supabase/supabase-js`, `chess.js`, `googleapis`) and `NODE_ENV=production` set in deployment so `verifyPurchase.js` uses real Google Play Developer API verification and `ServerChessEngine` enforces `chess.js` rules.
3. **AdMob Server-Side Verification (SSV)**: Client `PlayerPrefs` (`CoinWallet.cs`, `RewardedAdService.cs`) is a local cache. To fully prevent rooted-device ad reward replay, configure an AdMob SSV callback URL in the AdMob console pointing to a verified backend endpoint/Edge Function that validates AdMob ECDSA signatures before crediting `ad_ledger` and coins.
4. **Admin Dashboard `GET` Action Links**: `ban` and `reports/[id]/action` still accept `GET` because `players/page.tsx` and `reports/page.tsx` trigger them via `<a href=...>`. While now protected by `admin-token`, `getAdminUser`, UUID validation, and audit logging, migrating those UI links to `POST` forms with CSRF protection is recommended in a future UI pass.

---

## 7. Deployment Checklist
- [ ] Run `Backend/SupabaseSchema/012_security_rls_hardening.sql` in Supabase SQL Editor and verify triggers/policies in `pg_policies` and `pg_trigger`.
- [ ] Deploy updated `Backend/MatchService` with `NODE_ENV=production`, `SUPABASE_URL`, `SUPABASE_SERVICE_ROLE_KEY`, and `GOOGLE_PLAY_SERVICE_ACCOUNT_JSON` (or `googleapis` credentials).
- [ ] Deploy updated `Backend/AdminDashboard` (verified clean `next build`).
- [ ] Build Android APK from Unity 6 with updated `GooglePlayBillingProvider.cs`.

---

## 8. Rollback Instructions
- **MatchService / AdminDashboard / Unity Client**: Revert the modified files via `git checkout -- <file>` (no commits were created).
- **Supabase Migration (`012_security_rls_hardening.sql`)**: If rollback is required after applying to Supabase, drop the triggers (`DROP TRIGGER IF EXISTS trg_protect_profile_privileged_columns ON profiles;` and the `player_inventory` trigger) and restore the prior policies from `SETUP_RUN_THIS_IN_SUPABASE.sql` and `003`/`005`/`006`/`007`/`008`/`010`. (Prefer fixing forward rather than re-exposing `PUBLIC` write policies.)
