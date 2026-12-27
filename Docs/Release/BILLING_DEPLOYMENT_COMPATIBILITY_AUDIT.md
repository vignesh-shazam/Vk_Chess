# VKing Chess — Billing Deployment & Database Compatibility Audit

**Project:** VKing Chess (`com.vigmate.chess`)  
**Audit Date:** 2026-12-27  
**Final Recommendation:** **READY FOR CONTROLLED DEPLOYMENT & LIVE LICENSE TESTING** once `012` + `013` SQL migrations are applied, `googleapis` is installed in `Backend/MatchService`, and `GOOGLE_SERVICE_ACCOUNT_JSON` + Play Console products are configured. (**Not yet live-tested** against Google Play or live Supabase.)

---

## 1. Critical & High-Risk Findings

1. **`googleapis` Missing from `Backend/MatchService/package.json` (Deployment Blocker)**:
   - `package.json` currently lists `ws`, `uuid`, `dotenv`, and `@supabase/supabase-js`, but **does not list `googleapis`**.
   - In `NODE_ENV=production`, `verifyPurchase.js` intentionally returns `503 verification_unavailable` when `googleapis` is absent. Run `npm install googleapis` in `Backend/MatchService` before deploying.
2. **Database Migrations `012` & `013` Not Yet Applied to Live Supabase**:
   - `profiles.coin_balance`, `wallet_transactions`, `billing_audit_log`, `uq_purchase_records_purchase_token`, and `public.fulfill_coin_purchase(...)` exist in SQL migration files only until executed in Supabase SQL Editor.
3. **Unity `GOOGLE_PLAY_BILLING` & `AuthService` Still Required for End-to-End Live Purchase**:
   - Unity `PurchaseService.VerifyServerSideAsync()` requires a real Supabase JWT (`_auth.CurrentSession.AccessToken`) and `GOOGLE_PLAY_BILLING` plugin (`GooglePlayBillingProvider.cs`).

---

## 2. Supabase Migration Compatibility (`007` → `012` → `013`)

Reviewed [007_purchase_records.sql](file:///E:/User%20V/Projects/Vk_Chess/Backend/SupabaseSchema/007_purchase_records.sql), [012_security_rls_hardening.sql](file:///E:/User%20V/Projects/Vk_Chess/Backend/SupabaseSchema/012_security_rls_hardening.sql), and [013_billing_wallet_fulfillment.sql](file:///E:/User%20V/Projects/Vk_Chess/Backend/SupabaseSchema/013_billing_wallet_fulfillment.sql):
- **Ordering & Idempotency**: `013` uses `ADD COLUMN IF NOT EXISTS`, `CREATE TABLE IF NOT EXISTS`, `DROP POLICY IF EXISTS` / `CREATE POLICY`, and `CREATE UNIQUE INDEX IF NOT EXISTS`, preserving all existing `007` rows.
- **Pre-Migration Check**: Before creating `uq_purchase_records_purchase_token`, verify there are no existing duplicate non-null `purchase_token` values in `purchase_records`.
- **RLS & Client Tampering Prevention**:
  - `wallet_transactions` allows `SELECT` only for `auth.uid() = player_id` and `INSERT` only for `service_role` (no `UPDATE`/`DELETE` policies → immutable ledger).
  - `billing_audit_log` is restricted strictly `TO service_role`.
  - `fulfill_coin_purchase(...)` is `SECURITY DEFINER` with `REVOKE ALL FROM PUBLIC` and `GRANT EXECUTE TO service_role`.
- **Safe Defects Fixed in `013`**:
  1. Added idempotent `DROP TRIGGER IF EXISTS trg_protect_profile_privileged_columns` + `CREATE TRIGGER` inside `013` so `coin_balance` update protection is enforced even if `013` is applied independently of `012`.
  2. Added `protect_profile_insert_defaults()` (`BEFORE INSERT` trigger on `profiles`) forcing `coin_balance := 0`, `is_admin := false`, `is_banned := false` for non-`service_role` inserts.

---

## 3. MatchService Server Architecture (`index.js` & `verifyPurchase.js`)

- **Shared HTTP + WebSocket Listener**: `http.createServer` handles `GET /health` and `POST /billing/verify` (plus `/verify-purchase`), and `WebSocketServer({ server, maxPayload: 64 * 1024 })` attaches to the same `http.Server` without interfering with matchmaking.
- **Input, Size, & Rate Controls**: 64 KB JSON body limit (`413` on overflow, `400` on invalid JSON), 20 req/min per-IP rate limit (`429`), and `try/catch` wrapping around `verifyPurchase` so handler errors return `500` without crashing the Node process.
- **CORS & Secrets**: Native Unity `UnityWebRequest` does not require browser CORS headers; no secrets or raw `purchaseToken` values are logged (`purchaseToken` is SHA-256 hashed in logs and `billing_audit_log`).
- **Safe Defect Fixed in `index.js`**: Added periodic pruning of expired entries in `billingRateMap` when `size > 1000` to prevent unbounded memory growth.

---

## 4. Google Play Purchase Lifecycle & Unity Wallet Sync

- **States Handled**:
  - `purchaseState === 0` (Purchased) → atomic `fulfill_coin_purchase` RPC (or non-consumable `player_inventory` grant).
  - `purchaseState === 2` (Pending) → `202 { valid: false, pending: true }`; Unity stores in `_pendingRecords` and publishes `PurchasePendingEvent`.
  - `purchaseState === 1` (Canceled/Refunded) → logged as `Refunded`/`revoked`, returns `{ valid: false }`.
- **Consumable Flow**: Unity calls `ConsumePurchaseAsync` **only after** `POST /billing/verify` returns `valid: true`.
- **Lost HTTP Response / Retry Sync (Safe Defect Fixed)**:
  - Updated `verifyPurchase.js` so `cached: true` (duplicate/retry) responses also query and return `newBalance` from `profiles.coin_balance`. Unity's `PurchaseService.cs` calls `wallet.SetFromServer(resp.newBalance)` so a dropped response followed by a retry/restore still synchronizes the client wallet without double-crediting.

---

## 5. Validation Results (Mocked vs. Live)

| Check | Scope | Result |
|---|---|---|
| **MatchService Syntax** | `node -c` on `index.js` & `verifyPurchase.js` | **PASS** (`INDEX_SYNTAX:0`, `VERIFY_SYNTAX:0`). |
| **Billing Security Suite (Mocked)** | `node Backend/MatchService/test/verifyPurchase.test.js` (mocked Supabase & Google Play API) | **PASS** (`BILLING_SECURITY_SUITE:ALL_12_CASES_PASS`, `BILLING_TEST_EXIT:0`). |
| **Live Supabase RPC & Live Google Play API** | Real Supabase `012`+`013` + Play Console License Testing | **Not Run** (requires live deployment & credentials). |

---

## 6. Deployment & Live License-Testing Procedure

1. **Supabase**:
   - Check `SELECT purchase_token, COUNT(*) FROM purchase_records WHERE purchase_token IS NOT NULL GROUP BY 1 HAVING COUNT(*) > 1;` (expect 0 rows).
   - Run `012_security_rls_hardening.sql`, then `013_billing_wallet_fulfillment.sql` in Supabase SQL Editor.
2. **MatchService**:
   - `cd Backend/MatchService && npm install && npm install googleapis`
   - Set env vars: `NODE_ENV=production`, `PORT=8080`, `SUPABASE_URL`, `SUPABASE_SERVICE_ROLE_KEY`, `GOOGLE_PACKAGE_NAME=com.vigmate.chess`, `GOOGLE_SERVICE_ACCOUNT_JSON`.
   - Start with `npm start` and verify `GET /health` returns `{"ok":true}`.
3. **Play Console License Testing Checklist**:
   - [ ] Add tester Gmail accounts under **Play Console > Setup > License testing**.
   - [ ] Create `coins_100`, `coins_500`, `coins_2000` in-app products.
   - [ ] Build Android APK/AAB with `GOOGLE_PLAY_BILLING`, real `GameConfig.asset`, and Google Sign-In enabled.
   - [ ] Complete a test purchase on device → verify `profiles.coin_balance`, `purchase_records`, `wallet_transactions`, and `billing_audit_log` in Supabase.
   - [ ] Verify retry/duplicate token returns `cached: true` with no extra coins, and test a Play Console **cancel/refund** to confirm `purchase_revoked` handling.
