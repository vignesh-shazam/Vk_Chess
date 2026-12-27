# VKing Chess — Backend Billing & Coin Wallet Implementation Report

**Project:** VKing Chess (`com.vigmate.chess`)  
**Date:** 2026-12-27  

---

## 1. Architecture Overview
`MatchService` now runs a combined Node.js `http.Server` + `ws.WebSocketServer` on `PORT` (default `8080`), allowing HTTP billing verification and WebSocket matchmaking to share one service without interfering with each other.

- **HTTP Endpoints ([index.js](file:///E:/User%20V/Projects/Vk_Chess/Backend/MatchService/src/index.js))**:
  - `GET /health` → `200 { ok: true }`
  - `POST /billing/verify` (and `/verify-purchase` alias) → JSON body parser (64 KB max), per-IP rate limiting (20 req/min), Supabase JWT auth, Google Play Developer API verification, and atomic Supabase RPC fulfillment.
- **WebSocket Matchmaking**: Attached to the same `http.Server` with `maxPayload: 64 * 1024`.

---

## 2. Google Play Verification Status
- **Implementation ([verifyPurchase.js](file:///E:/User%20V/Projects/Vk_Chess/Backend/MatchService/src/billing/verifyPurchase.js))**:
  - Validates Bearer JWT via `verifyToken()` (`401`/`403` on invalid or mismatched `playerId`).
  - Validates `productId` against server-side `COIN_AMOUNTS` (`coins_100: 100`, `coins_500: 500`, `coins_2000: 2000`) and `NON_CONSUMABLE_PRODUCTS`.
  - Validates `packageName` against `GOOGLE_PACKAGE_NAME` (default `com.vigmate.chess`).
  - Calls `google.androidpublisher('v3').purchases.products.get` (`purchaseState`: `0` = Purchased, `1` = Canceled/Refunded, `2` = Pending), extracting `orderId` and `quantity`.
  - In `NODE_ENV=production`, returns `503` if `googleapis` is not installed (stub mode is strictly restricted to `NODE_ENV !== 'production'`).
- **Live Google Play Verification Status**: **Not yet validated against live Google Play** — requires `npm install googleapis` in `Backend/MatchService`, `GOOGLE_SERVICE_ACCOUNT_JSON`, and a live Play Console product + test purchase.

---

## 3. Database Migration & Atomic Fulfillment
Created [013_billing_wallet_fulfillment.sql](file:///E:/User%20V/Projects/Vk_Chess/Backend/SupabaseSchema/013_billing_wallet_fulfillment.sql):
1. **`profiles.coin_balance`**: Added `int NOT NULL DEFAULT 0 CHECK (coin_balance >= 0)` and updated `protect_profile_privileged_columns()` trigger to block non-`service_role` modifications to `coin_balance`.
2. **`purchase_records` Hardening**: Added `fulfillment_status` (`pending`/`fulfilled`/`failed`/`revoked`), `package_name`, `quantity`, `coins_granted`, `fulfilled_at`, `error_reason`, and unique index `uq_purchase_records_purchase_token` on `purchase_token`.
3. **`wallet_transactions` Ledger**: Immutable credit/debit ledger (`reference_id` unique, e.g. `iap:<transaction_id>`); players can `SELECT` their own rows; only `service_role` can `INSERT`.
4. **`billing_audit_log`**: `service_role`-only table storing verification/fulfillment outcomes with `purchase_token_hash` (SHA-256 prefix, never raw tokens).
5. **`public.fulfill_coin_purchase(...)` RPC**: `SECURITY DEFINER` function (`service_role` only) that locks `purchase_records` (`FOR UPDATE`), atomically credits `profiles.coin_balance`, upserts `purchase_records`, and appends `wallet_transactions` in one transaction — rolling back everything if the wallet update fails.

---

## 4. Idempotency & Unity Integration
- **Backend Idempotency**: In-process `inFlightTokens` map coalesces concurrent requests for the same `purchaseToken`, backed by `purchase_records` pre-check and `fulfill_coin_purchase` `FOR UPDATE` row lock + unique `purchase_token` and `reference_id` constraints.
- **Unity Client ([PurchaseService.cs](file:///E:/User%20V/Projects/Vk_Chess/Assets/_Project/Scripts/Purchases/PurchaseService.cs))**:
  - Deduplicates concurrent callbacks via `_inFlightTokens`.
  - Sends `Authorization: Bearer <AccessToken>` and `Application.identifier` to `POST /billing/verify`.
  - Syncs `AdManager.Instance.Wallet` (`SetFromServer(resp.newBalance)` / `Earn(resp.coinsGranted)`) **only after** server verification succeeds.
  - Handles `pending` (`PurchasePendingEvent`), `cancelled`, and `failed` states.

---

## 5. Test Results (Exact Commands & Exit Codes)

| Check | Command | Exit Code / Result |
|---|---|---|
| **MatchService Syntax** | `node -c "Backend/MatchService/src/index.js"` & `node -c "Backend/MatchService/src/billing/verifyPurchase.js"` | **0** (`INDEX_SYNTAX:0`, `VERIFY_SYNTAX:0`). |
| **Billing & Wallet Security Suite** | `node "Backend/MatchService/test/verifyPurchase.test.js"` (with `NODE_PATH` = `Backend\AdminDashboard\node_modules`, mocked Supabase & Google Play API) | **0** (`BILLING_SECURITY_SUITE:ALL_12_CASES_PASS`, `BILLING_TEST_EXIT:0` — covers 401 auth, 403 mismatch, invalid product, wrong package, canceled token, Google API error, `coins_500` + ignored client `coins: 999999`, duplicate token, concurrent fulfillment, DB failure, RPC failure, and refunded/revoked purchase). |
| **Unity Runtime & EditMode C# Compile** | `dotnet.exe build "ChessRealms.Tests.EditMode.csproj" --no-restore -v minimal` | **0** (`ChessRealms.dll` + `ChessRealms.Tests.EditMode.dll`: `0 Warning(s), 0 Error(s)`, `EDITMODE_BUILD:0`). |
| **Live Supabase RPC & Live Google Play API** | — | **Not Run** (requires applying `012` & `013` SQL migrations and deploying with live Google service account credentials). |

---

## 6. External Credentials & Deployment Steps Required
1. Apply [012_security_rls_hardening.sql](file:///E:/User%20V/Projects/Vk_Chess/Backend/SupabaseSchema/012_security_rls_hardening.sql) and [013_billing_wallet_fulfillment.sql](file:///E:/User%20V/Projects/Vk_Chess/Backend/SupabaseSchema/013_billing_wallet_fulfillment.sql) in Supabase SQL Editor.
2. In `Backend/MatchService/`, run `npm install` and install `googleapis` (`npm install googleapis`).
3. Set environment variables in deployment: `NODE_ENV=production`, `PORT=8080`, `SUPABASE_URL`, `SUPABASE_SERVICE_ROLE_KEY`, `GOOGLE_PACKAGE_NAME=com.vigmate.chess`, and `GOOGLE_SERVICE_ACCOUNT_JSON` (Google Cloud service account with **Android Publisher** permission linked in Google Play Console).
4. In Unity, import Google Play Billing SDK (`GOOGLE_PLAY_BILLING`), configure Play Console products (`coins_100`, `coins_500`, `coins_2000`, etc.), and set `MatchServiceUrl` in `GameConfig.asset`.
