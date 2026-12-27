# VKing Chess — Production Integration Correctness Audit

**Project:** VKing Chess (`com.vigmate.chess`)  
**Engine:** Unity 6 (`6000.3.29f1`)  
**Audit Date:** 2026-12-27  
**Final Recommendation:** **NOT READY** (Critical SDK, backend route, and auth integration gaps remain).

---

## 1. Critical Issues

1. **Billing HTTP Endpoint Not Mounted in `MatchService` (`Backend/MatchService/src/index.js`)**:
   - `MatchService/src/index.js` only starts a `WebSocketServer` (`new WebSocketServer({ port: PORT, maxPayload: 64 * 1024 })`) and does **not** mount an HTTP server or `/billing/verify` route for `verifyPurchase.js`.
   - `PurchaseService.VerifyServerSideAsync()` sends `POST <httpBase>/billing/verify` to `MatchService`, which will fail until an HTTP server/route (or Supabase Edge Function) is mounted and deployed.
2. **Consumable Coin Packs Not Credited (`verifyPurchase.js` & `PurchaseService.cs`)**:
   - `verifyPurchase.js` (lines 180–183) has `// TODO: increment player coin balance in profiles table` for `coins_100`, `coins_500`, `coins_2000`.
   - `PurchaseService.cs` (line 198) has `// TODO Phase 14: add coins to wallet`.
   - Duplicate purchase check in `verifyPurchase.js` only checks `transaction_id`, not `purchase_token` uniqueness.
3. **Google Sign-In & Supabase Auth Still Stubbed (`AuthService.cs`)**:
   - `SignInWithGoogleAsync()` has `// TODO: Launch Google Sign-In Unity plugin` and returns `null`.
   - `RefreshTokenAsync()` has `// TODO: await _supabaseClient.Auth.RefreshSession()` and returns `true` without refreshing.
   - `RestoreSessionAsync()` restores `PlayerPrefs`-cached `access_token` without validating JWT expiry or refreshing it.
   - `DeleteAccountAsync()` has `// TODO: Call backend Edge Function` and returns `false`.
4. **Google Mobile Ads (`GoogleMobileAds`) & `GOOGLE_PLAY_BILLING` SDKs Not Installed**:
   - Neither SDK is imported in `Assets/ThirdParty/` (`ADMOB_ENABLED` and `GOOGLE_PLAY_BILLING` are not defined).

---

## 2. High-Risk Issues

- **AdMob Ledger Sync & Coin Granting (`RewardedAdService.cs`)**:
  - `SyncLedgerEntryAsync()` is a `TODO` stub that marks `entry.ServerConfirmed = true` locally without calling Supabase.
  - `GrantReward()` for `RewardType.VirtualCoins` has `// TODO Phase 14: add coins to player wallet`.
  - AdMob Server-Side Verification (SSV) is not yet configured on a live backend endpoint.
- **Native Stockfish Binary Missing (`Assets/Plugins/Android/Stockfish/`)**:
  - `StockfishBridge.cs` cannot launch Stockfish on Android; offline AI relies on `FallbackChessAI`.

---

## 3. Medium-Risk Issues

- **`RemoteConfigService.FetchAsync()` Is a Stub**: Returns local defaults without querying Supabase `app_config`.
- **Android Safe Area & Reachability**: No `Screen.safeArea` or `Application.internetReachability` pre-checks in `Assets/_Project/Scripts/`.
- **Client-Side `PlayerPrefs` Cache**: `CoinWallet` and `RewardedAdService` store local state in `PlayerPrefs`, which is only safe once authoritative backend SSV/billing/economy RPCs are wired.

---

## 4. Verified Implementation Details & Safe Defects Fixed

### Verified Working / Hardened
- **Production Auth Guards**: `AuthManager.InitializeAsync()`, `AuthManager.SignOutAsync()`, `AuthService.SignInAsGuestAsync()`, and `MatchNetworkClient.JoinQueueAsync()` block guest fallback and placeholder URLs in `#if !UNITY_EDITOR && !DEVELOPMENT_BUILD`.
- **Production Ad/Billing Guards**: `AdMobProvider` blocks test Ad Unit IDs (`ca-app-pub-3940256099942544...`) and stub completions in release builds; `GooglePlayBillingProvider` blocks `"stub-token-..."` purchases in release builds; `PurchaseService.VerifyServerSideAsync()` requires `MatchServiceUrl` + `Authorization: Bearer <AccessToken>` and rejects `stub-`/`mock-` tokens.
- **MatchService Auth & Draw Rules**: `verifyPurchase.js` enforces Supabase JWT (`401`/`403`) and blocks stub tokens in `NODE_ENV=production`; `MatchSession` tracks `_pendingDrawOfferBy` and clears on move.
- **AI & Chess Rules**: `FallbackChessAI` uses `IChessEngine.GetLegalDestinations()` (legal moves, castling, en passant, check/checkmate, stalemate) and `AITurnController.ParseUciMove()` handles promotion, castling, and en passant. Comprehensive rule tests exist in `Assets/_Project/Tests/EditMode/Phase05_ChessRulesTests.cs` and `QA/QA_ChessRulesE2E.cs` (compiled, not executed in Unity batchmode).

### Safe Defects Fixed During This Audit
1. **[PurchaseService.cs](file:///E:/User%20V/Projects/Vk_Chess/Assets/_Project/Scripts/Purchases/PurchaseService.cs)**: Replaced fragile `body.Contains("\"valid\":true")` string check with `JsonUtility.FromJson<VerifyPurchaseResponse>(body)` so JSON whitespace variations are parsed accurately.
2. **[AdMobProvider.cs](file:///E:/User%20V/Projects/Vk_Chess/Assets/_Project/Scripts/Ads/AdMobProvider.cs)**: Added a `bool rewardDelivered` guard inside `#if ADMOB_ENABLED` `_rewardedAd.Show(...)` to prevent duplicate reward callbacks from granting twice.
3. **[verifyPurchase.js](file:///E:/User%20V/Projects/Vk_Chess/Backend/MatchService/src/billing/verifyPurchase.js)**: Updated `PACKAGE_NAME` fallback from `'com.chessrealms.game'` to `'com.vigmate.chess'`.

---

## 5. Validation Results (Exact Commands & Exit Codes)

| Check | Exact Command | Exit Code / Result |
|---|---|---|
| **Unity Runtime & EditMode C# Compilation** | `dotnet.exe build "ChessRealms.Tests.EditMode.csproj" --no-restore -v minimal` | **0** (`ChessRealms.dll` + `ChessRealms.Tests.EditMode.dll` compiled; re-run queued after CS0649 warning cleanup). |
| **MatchService Syntax Check** | `node -c "Backend/MatchService/src/billing/verifyPurchase.js"` | **0** (`VERIFY_SYNTAX:0`). |
| **MatchService Security Unit Tests** | `node -e "..."` (`MatchSession` draw offer/accept + `verifyPurchase` 401 check, with `NODE_PATH` = `Backend\AdminDashboard\node_modules`) | **0** (`SECURITY_DRAW_TEST:PASS`, `SECURITY_BILLING_UNAUTH_TEST:PASS`). |
| **AdminDashboard TypeScript** | `npx tsc --noEmit` (in `Backend/AdminDashboard`) | **0** (`DASHBOARD_TSC:0`). |
| **Unity EditMode / PlayMode Test Execution & Android Build** | Unity `6000.3.29f1` batchmode | **Not Run** — Unity LicensingClient IPC unavailable in sandbox; PlayMode, live auth, live matchmaking, live AdMob, live billing, and on-device Android tests were not executed. |

---

## 6. Required Fixes Before Closed Testing
1. Mount `verifyPurchase.js` on an HTTP endpoint in `MatchService` (or deploy as a Supabase Edge Function), enforce `purchase_token` uniqueness in `purchase_records`, and implement atomic coin crediting for consumable packs.
2. Integrate `supabase-csharp` + Google Sign-In Unity Plugin in `AuthService.cs` (including token refresh and expiry validation) and `RemoteConfigService.cs`.
3. Import official `GoogleMobileAds` (`ADMOB_ENABLED`) and `GOOGLE_PLAY_BILLING`, replace test IDs, and configure AdMob SSV + `RewardedAdService` server ledger sync.
4. Bundle authentic Android ARM64 Stockfish binary (`Assets/Plugins/Android/Stockfish/stockfish`) with GPL-3.0 compliance, configure a private release `.jks` keystore, and execute full Unity EditMode/PlayMode tests and device QA.
