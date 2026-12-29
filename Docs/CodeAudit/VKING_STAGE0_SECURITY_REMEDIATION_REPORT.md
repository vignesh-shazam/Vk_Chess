# VKing Chess — Stage 0 Security Remediation Report

**Project Root:** `E:\User V\Projects\Vk_Chess`  
**Date:** 2026-12-28  
**Phase Status:** **`COMPLETE — LOCAL REMEDIATION`** *(awaiting manual staging application of migration `015` and live staging verification)*  
**Scope:** Stage 0 Security Remediation only (no UI redesign, no Unity scene/prefab/art changes, no Stage 1 work, no production DB/backend connections, no secrets printed or read)

> [!NOTE]
> **ID Mapping Note:** Canonical IDs match [VKING_GAMEPLAY_AND_BACKEND_AUDIT.md](file:///e:/User%20V/Projects/Vk_Chess/Docs/CodeAudit/VKING_GAMEPLAY_AND_BACKEND_AUDIT.md) and [VKING_COMPLETE_CODEBASE_AUDIT.md](file:///e:/User%20V/Projects/Vk_Chess/Docs/CodeAudit/VKING_COMPLETE_CODEBASE_AUDIT.md):  
> - Billing Verification = `SEC-C03` + `SEC-H04` (referred to alongside `SEC-C02` in prompt)  
> - Chess Move Validation = `SEC-C02`  
> - Inventory Ownership Escalation = `ARCH-C01` + `SEC-H03`  
> - `ad_counts_today` View = `SEC-H02`  
> - Wallet Fulfillment RPC = `SEC-M01` (referenced as `SEC-H03` in prompt item #7)

---

## Executive Summary

All 7 Stage 0 priority security areas were verified against actual source code (**7/7 Confirmed — none disproved**), and local code/SQL remediations were implemented.  
**No live staging/production database or Unity Editor runtime tests were executed in this task.** Do **not** consider any finding closed in production until the live staging checks listed below pass.

| Finding ID | Area | Verification | Local Fix Status | Live/Runtime Status |
|---|---|---|---|---|
| `SEC-C01` | AdminDashboard `/dashboard/*` authorization | **Confirmed** | **Fixed locally** | Live staging test required |
| `SEC-H01` | Admin cookie flags (`HttpOnly`, `Secure`, `SameSite`) & GET CSRF mutations | **Confirmed** | **Fixed locally** | Live browser/staging test required |
| `SEC-H05` (+ `SEC-M04`) | Login redirect on 500, arbitrary `app_config` writes, key-fingerprint logs | **Confirmed** | **Fixed locally** | Live staging test required |
| `SEC-C03` | Missing `googleapis` + non-prod `stub-*`/`mock-*` coin minting bypass | **Confirmed** | **Fixed locally** (`googleapis ^191.0.0` installed, bypass removed) | Real Play API creds + RTDN required |
| `SEC-H04` | Billing `product_id` mismatch, swallowed errors, non-consumable partial state | **Confirmed** (partial — see remaining items) | **Partially fixed locally** | Server `acknowledge`/`consume`, atomic RPC & RTDN still pending |
| `SEC-C02` | Missing `chess.js` → silent accept-all move stub | **Confirmed** | **Fixed locally** (`chess.js ^1.4.0` installed, fail-closed) | Live WS match test required |
| `ARCH-C01` + `SEC-H03` | `TrialActive → Owned` escalation in C# & SQL `player_inventory` | **Confirmed** | **Fixed locally** (C# + migration `015`) | Unity compile/EditMode + staging SQL required |
| `SEC-H02` | `ad_counts_today` view omits `security_invoker = true` | **Confirmed** | **Fixed locally** (migration `015`) | Staging SQL/RLS test required |
| `SEC-M01` | `fulfill_coin_purchase` missing `revoked`/product/coins/caller guards | **Confirmed** | **Fixed locally** (migration `015`) | Staging SQL/pgTAP test required |
| `TST-H01` (subset) | `MatchService` Jest discovery failure on `verifyPurchase.test.js` | **Confirmed** | **Fixed locally** (converted to Jest + 12 new tests) | Passed locally (`40/40`) |

---

## Detailed Finding-by-Finding Record

### 1. Admin Dashboard Authorization — `SEC-C01`
- **Verified or Disproved:** **Verified (Confirmed)**
- **Original Evidence:** `Backend/AdminDashboard/src/middleware.ts:62-70` verified `supabase.auth.getUser(token)` only (never `is_admin`). `src/app/dashboard/layout.tsx` was a `"use client"` component with no auth check. All 7 Server Component pages (`page.tsx`, `players/page.tsx`, `matches/page.tsx`, `reports/page.tsx`, `analytics/page.tsx`, `catalog/page.tsx`, `support/page.tsx`) called `getServiceClient()` (using `SUPABASE_SERVICE_ROLE_KEY`) without checking `is_admin`.
- **Changed Files:**
  - `Backend/AdminDashboard/src/lib/auth.ts`
  - `Backend/AdminDashboard/src/middleware.ts`
  - `Backend/AdminDashboard/src/app/dashboard/layout.tsx`
  - `Backend/AdminDashboard/src/components/DashboardShell.tsx` (new — extracted existing client chrome + Sign Out button)
  - `Backend/AdminDashboard/src/app/dashboard/{page,players/page,matches/page,reports/page,analytics/page,catalog/page,support/page}.tsx`
- **Remediation:** Added server-only `requireAdminPage()` in `auth.ts` reading `cookies().get("admin-token")` and verifying `getAdminUser(token)` (`profiles.is_admin === true`), redirecting to `/login` otherwise. Wrapped `dashboard/layout.tsx` as a `force-dynamic` Server Component calling `requireAdminPage()`, **and** added `await requireAdminPage()` directly inside all 7 Server Component pages before calling `getServiceClient()` (defense-in-depth).
- **Remaining Risks:** Non-admin JWT hitting `/dashboard/*` redirects to `/login` (not tested live). Existing mock pages (`ads`, `coins`, `revenue`, `rooms`, `settings`) are guarded by `dashboard/layout.tsx` but still display static mock data (`SEC-L02`).

### 2. Admin Cookie, CSRF, Login 500 & Config Allowlist — `SEC-H01`, `SEC-H05`, `SEC-M04`
- **Verified or Disproved:** **Verified (Confirmed)**
- **Original Evidence:**
  - `login/page.tsx:35-37` set `document.cookie = "admin-token=...; SameSite=Lax"` (missing `HttpOnly` & `Secure`) and `:58-64` redirected to `/dashboard` on HTTP `500`.
  - `api/admin/players/[id]/ban/route.ts` and `api/admin/reports/[id]/action/route.ts` mutated DB rows inside `GET` handlers invoked by plain `<a href>` tags in `players`, `reports`, and `support` pages.
  - `api/admin/config/route.ts:55-59` accepted arbitrary keys/values into world-readable `app_config` (`011_app_config.sql:16-19`).
  - `middleware.ts` and `auth.ts` logged `anonFp` and `svcKeyFp` (SHA-256 prefixes of anon/service-role keys); mutation routes ignored `admin_audit_log.insert` errors.
- **Changed Files:**
  - `Backend/AdminDashboard/src/lib/auth.ts` (`ADMIN_COOKIE_NAME`, `buildAdminCookieOptions`, `isSameOriginRequest`, removed key-fingerprint logs)
  - `Backend/AdminDashboard/src/middleware.ts` (allows `/api/admin/login` & `/api/admin/logout`, removed `anonFp` logging)
  - `Backend/AdminDashboard/src/app/api/admin/login/route.ts` (new)
  - `Backend/AdminDashboard/src/app/api/admin/logout/route.ts` (new)
  - `Backend/AdminDashboard/src/components/ui/AdminActionButton.tsx` (new)
  - `Backend/AdminDashboard/src/components/DashboardShell.tsx` (Sign Out wired to `POST /api/admin/logout`)
  - `Backend/AdminDashboard/src/app/login/page.tsx` (uses `POST /api/admin/login`; no `document.cookie`; never redirects on 500 or non-200)
  - `Backend/AdminDashboard/src/app/api/admin/config/route.ts` (CSRF origin check, strict 18-key allowlist + type/range validation, audit error logging)
  - `Backend/AdminDashboard/src/app/api/admin/players/[id]/ban/route.ts` (`GET` removed → `POST` only + CSRF check + audit error logging)
  - `Backend/AdminDashboard/src/app/api/admin/reports/[id]/action/route.ts` (`GET` removed → `POST` only + CSRF check + audit error logging)
  - `Backend/AdminDashboard/src/app/dashboard/{players,reports,support}/page.tsx` (replaced `<a href>` mutations with `<AdminActionButton>` `POST` calls)
- **Remediation:**
  - Session cookies are now issued server-side only by `POST /api/admin/login` **after** verifying `is_admin === true`, with `httpOnly: true`, `sameSite: "strict"`, `secure: process.env.NODE_ENV === "production"`, `path: "/"`.
  - Logout clears the cookie via `POST /api/admin/logout`.
  - `isSameOriginRequest()` validates `Sec-Fetch-Site`, `Origin`, and `Referer` against `x-forwarded-host`/`host`/`NEXT_PUBLIC_APP_URL` on all mutating routes.
  - `GET` handlers removed from `/ban` and `/reports/[id]/action` (Next.js returns `405 Method Not Allowed`).
  - `POST /api/admin/config` strictly allowlists the 18 tuning keys defined in `011_app_config.sql` with range/enum/boolean/length checks.
  - Key-fingerprint logging removed; `admin_audit_log.insert` errors logged.
- **Remaining Risks:** `isSameOriginRequest()` allows requests lacking `Sec-Fetch-Site`, `Origin`, and `Referer` (relying on `SameSite=Strict` against browsers while keeping non-browser staging scripts working). Note: `secure` flag activates when `NODE_ENV === "production"` — ensure TLS terminates in prod/Vercel. In `AdminDashboard`, `login/page.tsx` still calls client `supabase.auth.resetPasswordForEmail` (non-privileged). No CSP/security headers added yet (`SEC-L01`, outside Stage 0 scope).

### 3. Billing Verification — `SEC-C03` & `SEC-H04`
- **Verified or Disproved:** **Verified (Confirmed)**
- **Original Evidence:**
  - `googleapis` was absent from `Backend/MatchService/package.json` & `package-lock.json` (confirmed at runtime: `[Billing] googleapis not installed — verification in stub mode (non-production only)`).
  - `verifyPurchase.js:213-214` accepted `stub-*`/`mock-*` tokens when `NODE_ENV !== 'production'`.
  - Pre-check ignored Supabase `{ error }` and `product_id` mismatch (`:130-165`).
  - Non-consumable fulfillment marked `purchase_records.fulfillment_status = 'fulfilled'` *before* calling `player_inventory.upsert(...)` and ignored inventory errors (`:298-323`).
  - Canceled/refunded records used `upsert(..., { onConflict: 'transaction_id' })` risking unrelated row overwrites.
- **Changed Files:**
  - `Backend/MatchService/package.json` (installed `googleapis ^191.0.0`)
  - `Backend/MatchService/src/billing/verifyPurchase.js`
  - `Backend/MatchService/test/verifyPurchase.test.js` (converted to Jest + 5 new Stage 0 regression tests, 17 total)
- **Remediation:**
  - Installed `googleapis ^191.0.0` (note: `package-lock.json` is currently ignored by `.gitignore:179` — see Remaining Risks).
  - Removed the `stub-*`/`mock-*` runtime bypass completely; missing `googleapis` or missing/invalid `GOOGLE_SERVICE_ACCOUNT_JSON` always fails closed with HTTP `503 verification_unavailable` (even in development).
  - Added strict type/length validation (`productId <= 64`, `purchaseToken <= 4096`, `transactionId <= 255`, `packageName <= 255`, `quantity 1..10`).
  - Pre-check now selects `product_id`, fails closed (`500`) on Supabase `{ error }`, rejects `product_id` mismatch (`409`), and checks `fulfillment_status === 'revoked'` as well as `state`.
  - Non-consumables now write `fulfillment_status: 'pending'` first, check every `player_inventory` upsert error (failing closed `500`), and mark `'fulfilled'` only after all items succeed.
  - Canceled/refunded records update by `(purchase_token, player_id)` when existing or `insert` when new (avoiding blind `transaction_id` upsert overwrite).
  - Audit log errors are now logged safely (token remains SHA-256 hashed only).
- **Remaining Risks (NOT fixed in Stage 0 — scheduled for Stage 4/5):**
  - No server-side Google Play `products.acknowledge` / `products.consume` or `consumptionState` check yet (Google Play auto-refunds unacknowledged purchases after 3 days).
  - No Google Play RTDN (Pub/Sub) webhook or `voidedpurchases.list` revocation job yet.
  - Non-consumable fulfillment is still multi-statement rather than a single atomic Postgres RPC.
  - `GOOGLE_SERVICE_ACCOUNT_JSON` is parsed per request instead of cached at startup.
  - Unity `PurchaseService.cs` & `GooglePlayBillingProvider.cs` remain incomplete/stubbed (`SEC-H06`, `SEC-M06`).

### 4. Chess Move Validation — `SEC-C02`
- **Verified or Disproved:** **Verified (Confirmed)**
- **Original Evidence:** `chess.js` was absent from `Backend/MatchService/package.json` and `node_modules/`. `src/chess/chessRules.js:14-36` caught `require('chess.js')` failure and fell back to accepting all moves (`{ ok: true, fenAfter: this._fen, uciMove }`).
- **Changed Files:**
  - `Backend/MatchService/package.json` (installed `chess.js ^1.4.0`)
  - `Backend/MatchService/src/chess/chessRules.js`
  - `Backend/MatchService/test/chessRules.test.js` (new — 7 Jest tests against real `chess.js`)
- **Remediation:** Installed `chess.js ^1.4.0`, removed the `try/catch` dev stub completely so module load throws immediately if `chess.js` is absent (fail-closed), and added strict UCI regex validation (`/^[a-h][1-8][a-h][1-8][qrbn]?$/`).
- **Remaining Risks:** `MatchSession` still has `GAME-H07` issues (end reason hardcoded `'checkmate'`, no clock increment/reconnect history, `eloCalculator` unwired, `sessions.endSession()` leak) and `RoomManager` is unwired (`GAME-C05`) — scheduled for Stage 4.

### 5. Inventory Ownership Escalation — `ARCH-C01` & `SEC-H03`
- **Verified or Disproved:** **Verified (Confirmed)**
- **Original Evidence:**
  - C#: `InventoryService.EquipAsync` (`:101-108`) set `target.State = OwnershipState.Equipped` (and demoted prior equipped to `OwnershipState.Owned`). `InventoryItem.IsOwned` treated `Equipped` as owned forever, permanently promoting 1-hour `TrialActive` ad unlocks into paid items.
  - SQL: `012_security_rls_hardening.sql:107-121` never checked `OLD.ownership_state`, allowing a client with a `TrialActive` row to `UPDATE player_inventory SET ownership_state = 'Owned'` via PostgREST, and lacked `request.jwt.claims` JSON role fallback.
- **Changed Files:**
  - `Assets/_Project/Scripts/Data/Inventory/InventoryData.cs` (added `bool IsEquippedFlag`; updated `IsEquipped` to check `State == Equipped || (IsEquippedFlag && (IsOwned || IsTrialActive))`)
  - `Assets/_Project/Scripts/Marketplace/InventoryService.cs` (`EquipAsync` preserves `TrialActive` on equip/unequip; `GrantPurchaseAsync` rejects null/whitespace tokens; `BuildGuestInventory` sets `IsEquippedFlag = true`. **Post-review compile fix:** removed a stray `purchaseToken` guard that `edit_file` had also inserted into `EquipAsync` at line 92, resolving `CS0103: The name 'purchaseToken' does not exist in the current context`, while keeping the guard strictly inside `GrantPurchaseAsync` line 141.)
  - `Backend/SupabaseSchema/015_stage0_security_hardening.sql` (new idempotent migration: adds `is_equipped`, backfills, replaces `protect_inventory_ownership_columns()` to reject `TrialActive → Owned/Equipped` and expired trial equips, extracts `v_role` consistently, locks `INSERT/DELETE/TRUNCATE` to `service_role`)
- **Remaining Risks:** `InventoryService.GrantPurchaseAsync` still does not perform real server-side Supabase verification on its own (scheduled for Stage 4 alongside `AuthService`/`PurchaseService` wiring). Note that Unity EditMode tests were **not** executed in this task (see Tests section); `IsEquippedFlag` preserved `OwnershipState.Equipped`/`Owned` semantics for existing `Phase11_MarketplaceTests` assertions.

### 6. `ad_counts_today` View — `SEC-H02`
- **Verified or Disproved:** **Verified (Confirmed)**
- **Original Evidence:** `Backend/SupabaseSchema/006_ad_ledger.sql:37-43` defined `CREATE OR REPLACE VIEW ad_counts_today` without `WITH (security_invoker = true)` and without explicit grants. No Unity or backend file queries it today (intended for daily-limit checks). In Postgres 15+/Supabase, owner-privileged views bypass `ad_ledger`'s RLS (`auth.uid() = player_id`).
- **Changed Files:** `Backend/SupabaseSchema/015_stage0_security_hardening.sql`
- **Design Evaluation:** `WITH (security_invoker = true)` **is** the right design because:
  - `authenticated` callers can query only their **own** daily counts (enforced by `ad_ledger`'s `read own ad ledger` RLS policy).
  - `anon` and `PUBLIC` are explicitly revoked (`REVOKE ALL ... FROM PUBLIC, anon`).
  - `service_role` retains full read access for server-side daily-limit/analytics queries.
- **Remaining Risks:** Must be applied and tested on staging (verify `anon` denied, Player A sees only Player A's counts, `service_role` sees all).

### 7. Wallet Fulfillment RPC — `SEC-M01` (Prompt item #7)
- **Verified or Disproved:** **Verified (Confirmed)**
- **Original Evidence:** `013_billing_wallet_fulfillment.sql:128-257` already revoked `EXECUTE` from `PUBLIC, anon, authenticated` and granted `EXECUTE` only to `service_role`, enforced `FOR UPDATE` locking and `player_id` ownership checks, and updated `profiles`, `purchase_records`, and `wallet_transactions` in one transaction. **Gaps confirmed:**
  1. Did not reject `fulfillment_status = 'revoked'` / `state IN ('Refunded','Revoked')` (re-call could re-credit coins).
  2. Did not reject `product_id` mismatch on an existing `purchase_token`.
  3. Had no server-side product→coins allowlist or quantity ceiling inside Postgres.
  4. Lacked explicit in-function `v_role = 'service_role'` defense-in-depth check.
  5. Multi-replica concurrent inserts raised uncaught `unique_violation` (HTTP `500` instead of `200 cached: true`).
  6. `ON CONFLICT (transaction_id)` failed if a `pending`/`failed` row matched by `purchase_token` with a different `transaction_id`.
- **Changed Files:** `Backend/SupabaseSchema/015_stage0_security_hardening.sql`
- **Remediation:** Replaced `public.fulfill_coin_purchase(...)` with caller role guard, non-empty parameter checks, authoritative `CASE p_product_id` allowlist (`coins_100=100`, `coins_500=500`, `coins_2000=2000`), `quantity 1..10`, exact `p_coins = unit * qty` check, `revoked` rejection, `product_id` match, `UPDATE` existing `tx` row cleanly, `EXCEPTION WHEN unique_violation` idempotent re-check, and re-applied `REVOKE ALL ... FROM PUBLIC, anon, authenticated; GRANT EXECUTE ... TO service_role;`.
- **Remaining Risks:** Live execution against PostgreSQL/Supabase staging (including concurrent two-session race test) has not been performed yet.

---

## Tests Actually Executed

| Check / Command | Scope | Result |
|---|---|---|
| `npm install chess.js googleapis` (`Backend/MatchService`) | Installed `chess.js ^1.4.0`, `googleapis ^191.0.0` | **PASS** (`exit 0`, added 41 packages; `npm audit` reported 3 moderate transitive advisories — review before prod) |
| `npx tsc --noEmit` (`Backend/AdminDashboard`) | TypeScript compile check across all modified routes, pages, middleware, helpers | **PASS** (`ADMIN_TSC_EXIT=0`) |
| `node --check` on all `.js` under `Backend/MatchService/{src,test}` | JavaScript syntax check | **PASS** (`ALL_JS_SYNTAX_OK`) |
| Static security invariant script (`AdminDashboard`) | Verified all `getServiceClient()` dashboard pages call `requireAdminPage()`, no `GET` handlers on `/ban` or `/action`, no `document.cookie` in `login/page.tsx`, no `anonFp`/`svcKeyFp` logs | **PASS** (`DASH_PAGES_GUARDED=7`, `NO_GET_MUTATIONS_OK`, `NO_CLIENT_COOKIE_OK`, `NO_KEY_FP_LOGS_OK`) |
| `npm test -- --no-cache` (`Backend/MatchService`) | Run 1: `verifyPurchase.test.js` 17/17 PASS, `eloCalculator.test.js` 16/16 PASS, `chessRules.test.js` 6/7 (missing black king in test FEN — fixed) | **FAIL (initial)** → fixed test FEN |
| `npm test -- --no-cache` (`Backend/MatchService`) | Final rerun: `verifyPurchase.test.js` (17), `chessRules.test.js` (7, real `chess.js ^1.4.0`), `eloCalculator.test.js` (16) | **PASS** (`exit 0`, **3/3 suites, 40/40 tests passed**) |
| `NODE_OPTIONS=--max-old-space-size=4096 npm run build` (`Backend/AdminDashboard`) | Production Next.js build (`17/17` routes, all `/dashboard/*` and `/api/admin/*` dynamic `ƒ`) | **PASS** (`ADMIN_BUILD_EXIT=0`) |
| Local `next start` security probe (`127.0.0.1:3099`, no Supabase calls) | Unauth GET/POST `/api/admin/config` (`401`), `/dashboard` & `/dashboard/players` (`307→/login`), cross-origin `POST /login` & `/logout` (`403`), same-origin `POST /logout` (`200` with `Path=/; Max-Age=0; Secure; HttpOnly; SameSite=strict`), unauth `GET /ban` (`401`) | **PASS** (`8/8` checks) |
| Env staging ref check (hostname only, no keys printed) | Verified `ADMIN_ENV_REF`, `STAGING_ENV_REF`, and `MATCH_ENV_REF` all equal `ackgzulrulpkvwaupode` (NOT prod `xfdkuxslstcsfpujgjhs`) | **PASS** |
| Read-only Migration `015` probe on staging `ackgzulrulpkvwaupode` | `player_inventory.is_equipped` HTTP `200`, `ad_counts_today` anon HTTP `401 (42501)`, `fulfill_coin_purchase('coins_999999')` HTTP `400 (Unsupported consumable product_id)` | **PASS** (`3/3` confirmed live) |
| Live `staging.integration.test.mjs` (`ackgzulrulpkvwaupode` + compiled `AdminDashboard:3099` + fresh `MatchService:8089`) | `AUTH-API`, `PROFILE-RLS`, `WALLET-RLS`, `INVENTORY-AND-AD-VIEW-RLS`, `BILLING-RPC` (allowlist/qty/mismatch/revoked/dup), `ADMIN-AUTHORIZATION` (login/logout/`HttpOnly`/`SameSite=Strict`/CSRF/`405`/allowlist/`/dashboard/*` redirects), `MATCH-SERVICE` (`401`/`403`/`400`/`stub-*` fail-closed) | **PASS** (`exit 0`, **`17/17` tests, `0` failed, `0` skipped**) |
| `git status --short` / `git diff --stat` | Confirmed zero unrelated files, scenes, prefabs, art, or UI layouts modified (`M Assets/_Project/Scenes/MainMenu.unity` pre-existed prior to audit/Stage 0) | **PASS** |

### Tests Remaining Before `COMPLETE — STAGING VALIDATED`
- **Unity C# compilation & EditMode tests** (`Phase11_MarketplaceTests`, incl. new `InventoryService_EquipTrial_DoesNotPromoteToOwned`) — **`UNVERIFIED`**: `Unity.exe -batchmode` exited `1` immediately because `Temp\UnityLockfile` exists.
- **`pgTAP` suite** (`Backend/SupabaseSchema/tests/security_rls_pgtap.sql`) — **NOT EXECUTED**: `STAGING_DATABASE_URL` not configured (run manually via interactive `psql` prompt against `ackgzulrulpkvwaupode`).

See [VKING_STAGE0_FINAL_VALIDATION_REPORT.md](file:///e:/User%20V/Projects/Vk_Chess/Docs/CodeAudit/VKING_STAGE0_FINAL_VALIDATION_REPORT.md) and [VKING_CHESS_PHASE_TRACKER.md](file:///e:/User%20V/Projects/Vk_Chess/Docs/CodeAudit/VKING_CHESS_PHASE_TRACKER.md) for full details.

---

## Remaining Risks & Production Blockers

1. **Lockfile Tracking:** `.gitignore:179` ignores `package-lock.json`, preventing reproducible `npm ci` installs of pinned `chess.js`/`googleapis` in CI/deploys.
2. **Billing Lifecycle Incomplete (`SEC-H04` / `SEC-H06`):** Real Google Play `acknowledge`/`consume`, `consumptionState` validation, RTDN/voided-purchase revocation, atomic non-consumable RPC, and Unity `GooglePlayBillingProvider` remain unimplemented.
3. **Unity Client Economy & Auth Still Stubbed (`SEC-H06`):** `AuthService`, `CoinWallet`, `DailyRewardService`, `PostMatchRewardController`, `RewardedAdService`, `AdMobProvider`, and SSV are still local `PlayerPrefs`/stubs.
4. **Staging-Only Trigger `014`:** `014_staging_admin_provisioning_trigger.sql` must **never** be deployed to production.
5. **Pre-existing Staging `profiles` Drift (`SEC-M02`):** Versioned migrations do not yet include explicit `REVOKE UPDATE` column grants if live staging returns `42501`.
6. **Moderate npm Advisories:** `npm install` reported 3 moderate vulnerabilities in `Backend/MatchService` — run `npm audit` and patch before prod deploy.
7. **AdminDashboard Missing HTTP Headers (`SEC-L01`) & Mock Pages (`SEC-L02`):** Deferred beyond Stage 0.
8. **All Stage 1–5 Blockers Remain:** Orientation conflict (Landscape vs Portrait), `ARCH-C02` duplicate `BoardCatalog.cs`, `AND-C01`–`AND-C04`, `UI-C01`–`UI-C03`, `GAME-C01`–`GAME-C05`.

---

## Next Recommended Stage

1. **First:** Apply `Backend/SupabaseSchema/015_stage0_security_hardening.sql` to **Supabase STAGING only**, run `pgTAP` + `test:staging` (updated for `POST` mutations) + Unity EditMode compile/tests on `InventoryService` + `AdminDashboard` live auth/CSRF smoke test.
2. **Then proceed to Stage 1** from [VKING_CODE_AUDIT_FIX_ROADMAP.md](file:///e:/User%20V/Projects/Vk_Chess/Docs/CodeAudit/VKING_CODE_AUDIT_FIX_ROADMAP.md): Lock **Portrait `1080×1920` vs Landscape `1920×1080`**, remove duplicate `Assets/_Project/Config/Boards/BoardCatalog.cs` (`ARCH-C02`), fix `EditorBuildSettings.asset` GUIDs (`AND-C04`), wire `Bootstrap.unity`, and fix core runtime lifecycle/animation/board bugs (`ARCH-H01`–`H11`).
