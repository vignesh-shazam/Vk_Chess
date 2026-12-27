# VKing Chess — Security Audit Report

## 1. Executive Summary
This audit covers the four main security boundaries of VKing Chess:
1. **Supabase Database & RLS** (`Backend/SupabaseSchema/*.sql`)
2. **Authoritative MatchService & Billing Verification** (`Backend/MatchService/src/`)
3. **Next.js Admin Dashboard** (`Backend/AdminDashboard/src/`)
4. **Unity 6 Android Client** (`Assets/_Project/Scripts/`)

No hardcoded `service_role` keys or private credentials were found in Unity client scripts. However, **multiple Critical and High-severity vulnerabilities** were identified in Supabase RLS policies, `verifyPurchase.js`, `MatchService` WebSocket draw/auth handling, and `AdminDashboard` API authorization.

---

## 2. Findings by Severity

### Critical Severity

| ID | Component | File | Issue Details | Exploitability & Impact | Recommended Remediation |
|---|---|---|---|---|---|
| **SEC-01** | Supabase RLS (`profiles`) | `Backend/SupabaseSchema/SETUP_RUN_THIS_IN_SUPABASE.sql:29-35` | `CREATE POLICY "own profile" ON profiles USING (auth.uid() = id) WITH CHECK (auth.uid() = id)` applies to `FOR ALL` without restricting `is_admin`, `is_banned`, or rating columns. | **High**: Any authenticated player can call Supabase REST API with the anon key and set `is_admin = true` or `is_banned = false` on their own profile, gaining full admin privileges. | Split into `SELECT` (own profile), `INSERT` (prevent `is_admin = true`), and `UPDATE` (`WITH CHECK` + `BEFORE UPDATE` trigger blocking non-`service_role` changes to `is_admin`, `is_banned`, `rating`, `rating_peak`, `games_*`). |
| **SEC-02** | Supabase RLS (Service-Only Tables) | `003_match_records.sql:34`, `005_inventory.sql:27`, `006_ad_ledger.sql:27`, `007_purchase_records.sql:27,31`, `008_competitive.sql:41,71,114`, `010_admin_dashboard.sql:30`, `SETUP_RUN_THIS_IN_SUPABASE.sql:68` | Policies named `"service insert ..."` / `"service update ..."` use `WITH CHECK (true)` / `USING (true)` **without `TO service_role`**, which grants insert/update access to `PUBLIC` (including `anon` and `authenticated`). | **High**: Any authenticated user can insert fake `ad_ledger`, `purchase_records`, `player_inventory`, `match_records`, `player_achievements`, or `admin_audit_log` rows directly via Supabase client. | Create a safe migration (`012_security_rls_hardening.sql`) dropping those unscoped policies and recreating them with `TO service_role`. |
| **SEC-03** | Billing Verification | `Backend/MatchService/src/billing/verifyPurchase.js:56-119` | `verifyPurchase` does not verify a Supabase JWT (`Authorization: Bearer <token>`) and trusts `req.body.playerId` directly. Also allows `stub-`/`mock-` token bypass whenever `googleapis` is missing, even in production. | **High**: Unauthenticated callers can forge purchases for any `playerId` (IDOR) or bypass Google Play verification if `googleapis` is not installed. | Require `verifyToken` from `Authorization: Bearer` header, derive `playerId` from `verified.userId`, and gate stub mode strictly to `NODE_ENV !== 'production'`. |
| **SEC-04** | Admin Dashboard API | `Backend/AdminDashboard/src/app/api/admin/config/route.ts:16-24` | `GET /api/admin/config` has **no authentication or admin check**, using `getServiceClient()` to return all `app_config` rows to any unauthenticated caller. | **High**: Unauthenticated internet users can read internal/admin configuration values directly. | Require `admin-token` cookie + `getAdminUser(token)` on `GET` just like `POST`. |

### High Severity

| ID | Component | File | Issue Details | Exploitability & Impact | Recommended Remediation |
|---|---|---|---|---|---|
| **SEC-05** | MatchService Draw Logic | `Backend/MatchService/src/session/messageHandler.js:74-78`, `matchSession.js:179-191` | `handleDrawOffer` does not track which side offered a draw, and `handleDrawAccept` takes no `userId` and ends the match immediately. | **High**: Either player (even without a draw offer, or the offering player themselves) can send `{ type: "accept_draw" }` to force a Draw in any active match. | Track `_pendingDrawOfferBy` in `MatchSession`, pass `userId` to `handleDrawAccept(userId)`, require `side !== _pendingDrawOfferBy`, and clear on move. |
| **SEC-06** | MatchService Auth & DoS Guards | `Backend/MatchService/src/session/messageHandler.js:51-78`, `index.js:17` | `make_move`, `resign`, `offer_draw`, `accept_draw` do not reject unauthenticated sockets (`!userId`) upfront; `WebSocketServer` has no `maxPayload` limit. | **Medium–High**: Large JSON frames can exhaust memory; unauthenticated sockets can probe match IDs. | Set `maxPayload: 64 * 1024` on `WebSocketServer` and reject missing `userId` on gameplay messages. |
| **SEC-07** | Admin Dashboard Ban / Report Actions | `Backend/AdminDashboard/src/app/api/admin/players/[id]/ban/route.ts`, `reports/[id]/action/route.ts` | No UUID validation on `params.id`, no self-ban guard, and no `admin_audit_log` entry recorded when banning/unbanning or resolving reports. | **Medium**: Missing audit trail and potential accidental self-ban. | Validate UUID format, block self-ban (`params.id === admin.userId`), and insert an `admin_audit_log` record. |

### Medium Severity

| ID | Component | File | Issue Details | Exploitability & Impact | Recommended Remediation |
|---|---|---|---|---|---|
| **SEC-08** | Client-Side Coin & Ad State | `Assets/_Project/Scripts/Economy/CoinWallet.cs`, `Ads/RewardedAdService.cs` | Coin balance and ad ledger are persisted in local `PlayerPrefs` (`coin_wallet_balance`, `ad_ledger_json`) alongside server sync. | **Medium**: Rooted Android devices can edit `PlayerPrefs` XML locally. | Keep `PlayerPrefs` strictly as an offline UI cache; enforce authoritative balances and AdMob SSV / server-side validation on Supabase/MatchService (documented for SSV setup). |
| **SEC-09** | Client Token Logging | `Assets/_Project/Scripts/Purchases/GooglePlayBillingProvider.cs:85,111,124` | Logs `purchaseToken` in stub debug messages. | **Low–Medium**: Purchase tokens visible in device `logcat` in dev builds. | Gate or redact token logs in non-development builds. |

---

## 3. Summary of Verified Secure Areas
- **Admin Dashboard Middleware & `getAdminUser`**: `middleware.ts` verifies `admin-token` via `supabase.auth.getUser(token)`, and `getAdminUser()` checks `profiles.is_admin` server-side using `getServiceClient()` (never exposed to browser).
- **Unity Client**: No Supabase `service_role` keys or private API secrets exist in `Assets/_Project/Scripts/`.
- **MatchService Move Authority**: `ServerChessEngine` validates all chess moves and clocks server-side, with 2-moves/sec per-player rate limiting.
