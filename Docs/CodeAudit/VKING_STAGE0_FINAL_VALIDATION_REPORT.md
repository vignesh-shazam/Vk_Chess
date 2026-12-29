# VKing Chess — Stage 0 Final Validation Report

**Project Root:** `E:\User V\Projects\Vk_Chess`  
**Date:** 2026-12-28  
**Stage 0 Status:** **`COMPLETE — STAGING VALIDATED`** *(All required staging SQL/pgTAP/API checks passed on `ackgzulrulpkvwaupode`; Production remains untouched & unvalidated. Note: Unity EditMode `Phase11_MarketplaceTests` remains `UNVERIFIED` pending Editor unlock/run.)*  
**Staging Project Ref Verified:** `ackgzulrulpkvwaupode` *(production ref `xfdkuxslstcsfpujgjhs` untouched; zero secrets printed or read)*

---

## 1. Migration `015_stage0_security_hardening.sql` Status — **APPLIED & CONFIRMED ON STAGING**

Read-only live probe against `ackgzulrulpkvwaupode` confirmed migration `015` is deployed:

| Probe | Target | Result | Meaning |
|---|---|---|---|
| `GET /rest/v1/player_inventory?select=is_equipped&limit=0` | `service_role` | **HTTP `200`** (`CODE=none`) | `is_equipped` column exists (`015` applied) |
| `GET /rest/v1/ad_counts_today?select=player_id&limit=0` | `anon` only | **HTTP `401`** (`CODE=42501`) | `anon` access revoked (`SEC-H02` applied) |
| `POST /rest/v1/rpc/fulfill_coin_purchase` (`coins_999999`) | `service_role` | **HTTP `400`** (`Unsupported consumable product_id: coins_999999`) | Product allowlist active (`SEC-M01` applied; rolled back cleanly) |

*(Staging-only migration `014_staging_admin_provisioning_trigger.sql` must **never** be applied to production.)*

---

## 2. Tests Executed & Exact Results

### Live Staging Integration Suite (`Backend/Tests/Staging/staging.integration.test.mjs`)
- **Command:** `node --test staging.integration.test.mjs` against `ackgzulrulpkvwaupode` + fresh compiled `AdminDashboard` (`next start -H 127.0.0.1 -p 3099`) + fresh `MatchService` (`PORT=8089 node src/index.js`) — both temp servers stopped automatically in `finally`
- **Exit Code:** **`0`** | **Counts:** **`17` passed, `0` failed, `0` skipped** (`duration_ms: 42888`)
- *(Harmless note: PS 5.1 printed one `Start-Process -EnvironmentVariable` warning and immediately succeeded via the fallback `$env:PORT="8089"` launch; `READY_DASH=True READY_MATCH=True`.)*

| Test / Subtest | Result |
|---|---|
| `AUTH-API: rejects invalid credentials and unauthenticated access` | **PASS** |
| `AUTH-API: Player A and Player B authenticate with distinct JWTs` | **PASS** |
| `PROFILE-RLS: Player A reads own profile, cannot read B or escalate is_admin/coin_balance` | **PASS** |
| `WALLET-RLS: isolated reads and client insert/balance tampering denied` | **PASS** |
| `INVENTORY-AND-AD-VIEW-RLS: ad_counts_today restricted and TrialActive cannot escalate to Owned` | **PASS** |
| `BILLING-RPC: authenticated client denied; service_role enforces allowlist, qty, revoked, and idempotency` | **PASS** |
| `ADMIN-AUTHORIZATION` — unauthenticated API `401` & `/dashboard`, `/dashboard/players` redirect to `/login` | **PASS** |
| `ADMIN-AUTHORIZATION` — CSRF cross-origin `POST /login`, `/logout`, `/config` → `403` | **PASS** |
| `ADMIN-AUTHORIZATION` — normal player API `403`, `GET /ban` → `405`, `/dashboard{,/players,/matches,/reports}` redirect to `/login` | **PASS** |
| `ADMIN-AUTHORIZATION` — `POST /api/admin/login` invalid `401`, non-admin `403` (zero cookie issued) | **PASS** |
| `ADMIN-AUTHORIZATION` — authorized admin login (`HttpOnly` + `SameSite=Strict`), `GET /config` `200`, unknown key `400`, out-of-range `400`, `GET /ban` `405`, `GET /reports/.../action` `405`, `POST /logout` (`Max-Age=0`) | **PASS** |
| `MATCH-SERVICE` — missing/invalid token → `401` | **PASS** |
| `MATCH-SERVICE` — `player_id` impersonation → `403` | **PASS** |
| `MATCH-SERVICE` — invalid product → `400` | **PASS** |
| `MATCH-SERVICE` — `stub-*` and unverified tokens fail closed (`valid: false`) | **PASS** |

### Local Build & Unit Checks (from Stage 0 remediation & validation)
| Check | Exit | Result |
|---|---|---|
| `AdminDashboard` `npx tsc --noEmit` | `0` | **PASS** |
| `AdminDashboard` `NODE_OPTIONS=--max-old-space-size=4096 npm run build` | `0` | **PASS** (`17/17` routes, all `/dashboard/*` & `/api/admin/*` dynamic `ƒ`) |
| `AdminDashboard` local `next start` header probe (`127.0.0.1:3099`) | `0` | **PASS (`8/8`)**, verified `Path=/; Max-Age=0; Secure; HttpOnly; SameSite=strict` |
| `MatchService` `node --check` (`src/`, `test/`) + `staging.integration.test.mjs` | `0` | **PASS** |
| `MatchService` `npm test -- --no-cache` | `0` | **PASS (`3/3` suites, `40/40` tests)** — `verifyPurchase.test.js` (`17/17`), `chessRules.test.js` (`7/7`, real `chess.js ^1.4.0`), `eloCalculator.test.js` (`16/16`) |

### pgTAP SQL Security Suite (`Backend/SupabaseSchema/tests/security_rls_pgtap.sql`) — **OWNER-EXECUTED PASS**
- **Staging project ref:** `ackgzulrulpkvwaupode` *(production `xfdkuxslstcsfpujgjhs` strictly untouched)*
- **Total assertions:** `19` (`19 passed, 0 failed`)
- **Verified output:** began with `1..19`, assertions `ok 1` through `ok 19`, `finish` completed, final transaction ended with `ROLLBACK`, `psql` exited successfully with no visible errors.

---

## 3. Tests Skipped or Unverified (Non-Blocking for Staging SQL Closure)

1. **Unity EditMode Tests (`Phase11_MarketplaceTests`, incl. newly added `InventoryService_EquipTrial_DoesNotPromoteToOwned`) — `UNVERIFIED`:** `Unity.exe -batchmode -nographics -runTests -testPlatform EditMode` connected to LicensingClient and exited with code `1` immediately after switching project path because **`E:\User V\Projects\Vk_Chess\Temp\UnityLockfile` exists (`True`)**. Also `dotnet build --no-restore` failed with `NETSDK1004` (`project.assets.json` missing). Must be executed in Unity 6.3 LTS Editor.
2. **Production Validation — NOT EXECUTED:** Do **not** claim production validation; `015` and Stage 0 code have been validated against **staging (`ackgzulrulpkvwaupode`) only**.

---

## 4. Security Issues Still Outstanding (Non-Stage-0 / Follow-Up)

- **Monetization Lifecycle (`SEC-H04`, `SEC-H06`, `SEC-M06`):** Server-side Google Play `products.acknowledge` / `products.consume`, `consumptionState` validation, RTDN/voided-purchase revocation, atomic non-consumable RPC, and real Unity `GooglePlayBillingProvider` / `AdMobProvider` / SSV / `AuthService` / `CoinWallet` server authority remain pending for Stages 4–5.
- **CI Lockfile & Dependencies:** `.gitignore:179` ignores `package-lock.json` (`MatchService` pins `chess.js ^1.4.0` and `googleapis ^191.0.0`); 3 moderate transitive `npm audit` findings remain in `Backend/MatchService`.
- **Minor SQL Hygiene:** `player_inventory` allows updating non-privileged `acquired_at`/`updated_at` (low impact); `ad_counts_today` uses `current_date AT TIME ZONE 'UTC'`; `014` staging-only trigger must never deploy to prod; pre-existing `profiles` grant drift (`SEC-M02`).
- **AdminDashboard Polish (`SEC-L01`, `SEC-L02`):** Missing CSP/security headers in `next.config.js`; 5 mock pages (`ads`, `coins`, `revenue`, `rooms`, `settings`) still static UI.

---

## 5. Files Changed in Stage 0 Closure
- Updated [staging.integration.test.mjs](file:///e:/User%20V/Projects/Vk_Chess/Backend/Tests/Staging/staging.integration.test.mjs) — added `INVENTORY-AND-AD-VIEW-RLS`, `BILLING-RPC` allowlist/qty/mismatch/revoked tests, `POST /login` & `/logout`, CSRF `403`, config allowlist `400`, `/dashboard/*` non-admin redirect checks, `GET /ban` & `GET /reports/.../action` `405` expectations, and `stub-*` fail-closed test.
- Updated [Phase11_MarketplaceTests.cs](file:///e:/User%20V/Projects/Vk_Chess/Assets/_Project/Tests/EditMode/Phase11_MarketplaceTests.cs) — added `InventoryService_EquipTrial_DoesNotPromoteToOwned()` regression test.
- Updated [InventoryService.cs](file:///e:/User%20V/Projects/Vk_Chess/Assets/_Project/Scripts/Marketplace/InventoryService.cs) — removed stray `purchaseToken` guard accidentally inserted into `EquipAsync` (`CS0103` at line 92); preserved `purchaseToken` guard in `GrantPurchaseAsync` (line 141) and `IsEquippedFlag` / `TrialActive` protection. *(Static diff check passed; Unity 6.3 LTS Editor recompile & EditMode tests remain `UNVERIFIED` pending refresh inside open Editor — `dotnet build --no-restore` failed with `NETSDK1004` missing `project.assets.json`.)*
- Updated [VKING_STAGE0_SECURITY_REMEDIATION_REPORT.md](file:///e:/User%20V/Projects/Vk_Chess/Docs/CodeAudit/VKING_STAGE0_SECURITY_REMEDIATION_REPORT.md), [VKING_STAGE0_FINAL_VALIDATION_REPORT.md](file:///e:/User%20V/Projects/Vk_Chess/Docs/CodeAudit/VKING_STAGE0_FINAL_VALIDATION_REPORT.md), and [VKING_CHESS_PHASE_TRACKER.md](file:///e:/User%20V/Projects/Vk_Chess/Docs/CodeAudit/VKING_CHESS_PHASE_TRACKER.md).

---

## 6. Stage 1 Gate Decision

- **Phase Tracker Status:** **`COMPLETE — STAGING VALIDATED`** *(pgTAP `19/19` PASS + `ROLLBACK`, live staging API `17/17` PASS, Migration `015` confirmed live, MatchService Jest `40/40` PASS, AdminDashboard `tsc` + `next build` + `8/8` probe PASS; Production NOT validated; Unity EditMode `Phase11_MarketplaceTests` remains `UNVERIFIED`.)*
- **Stage 1 Permitted?** **YES — explicitly approved by owner with target locked to Landscape Left (`1920×1080`, `Scale With Screen Size`, Match `0.5`).**

