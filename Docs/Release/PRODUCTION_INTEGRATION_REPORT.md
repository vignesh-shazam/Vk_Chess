# VKing Chess — Production Integration & Release Validation Report

**Project:** VKing Chess (`com.vigmate.chess`)  
**Engine:** Unity 6 (`6000.3.29f1`)  
**Date:** 2026-12-27  
**Overall Status:** **NOT READY FOR CLOSED TESTING** — Production hardening and server-side purchase verification are implemented, but external SDK imports, native Stockfish binary, production credentials, and release keystore setup require manual completion.

---

## 1. Implemented Integrations & Production Hardening

### Phase 1 — Authentication & Backend
- **[AuthManager.cs](file:///E:/User%20V/Projects/Vk_Chess/Assets/_Project/Scripts/Auth/AuthManager.cs)**:
  - `InitializeAsync()` validates `GameConfig.asset` (`SupabaseUrl` and `SupabaseAnonKey` non-empty and not `PLACEHOLDER`). In `#if !UNITY_EDITOR && !DEVELOPMENT_BUILD`, guest fallback is disabled and the app enters a safe `SignedOut` state.
  - `SignOutAsync()` no longer auto-signs in as guest in production builds (`#if UNITY_EDITOR || DEVELOPMENT_BUILD` only).
- **[AuthService.cs](file:///E:/User%20V/Projects/Vk_Chess/Assets/_Project/Scripts/Auth/AuthService.cs)**:
  - `SignInAsGuestAsync()` is blocked in production builds (`#if !UNITY_EDITOR && !DEVELOPMENT_BUILD`), returning `null` in `SignedOut` state.
  - *Remaining TODOs in `AuthService.cs` & `RemoteConfigService.cs`*: `SignInWithGoogleAsync()`, `RefreshTokenAsync()`, `SignOutAsync()`, `DeleteAccountAsync()`, and `RemoteConfigService.FetchAsync()` contain `TODO` integration points for `supabase-csharp` / Google Sign-In Unity plugin.
- **[MatchNetworkClient.cs](file:///E:/User%20V/Projects/Vk_Chess/Assets/_Project/Scripts/Networking/MatchNetworkClient.cs)**:
  - `ConnectAsync()` and `ReconnectAsync()` validate `MatchServiceUrl` via `TryGetValidServiceUrl()`, rejecting missing or `PLACEHOLDER` URLs with `MatchServiceErrorEvent("config_missing", ...)`.
  - `JoinQueueAsync()` blocks guest or unauthenticated sessions in production builds with `MatchServiceErrorEvent("auth_required", ...)`.

### Phase 2 — AdMob
- **Installed Status**: Official **Google Mobile Ads Unity Plugin (`GoogleMobileAds`)** is **not installed** (`Assets/ThirdParty/` contains only `.gitkeep`; `Packages/manifest.json` has no `com.google.ads.mobile`).
- **[AdMobProvider.cs](file:///E:/User%20V/Projects/Vk_Chess/Assets/_Project/Scripts/Ads/AdMobProvider.cs)**:
  - Blocks stub ad loading and stub reward completion in non-development release builds (`AdResult.Failed`).
  - Blocks Google test Ad Unit IDs (`ca-app-pub-3940256099942544...`) in production builds.
- **[RewardedAdService.cs](file:///E:/User%20V/Projects/Vk_Chess/Assets/_Project/Scripts/Ads/RewardedAdService.cs)**:
  - Enforces cooldowns, daily caps, `IsShowing` guard, and UUID `EntryId` idempotency; rewards are granted only on `AdResult.Completed`.

### Phase 3 — Google Play Billing
- **Installed SDK**: `com.unity.purchasing: 4.15.1` is present in `Packages/manifest.json`; `GooglePlayBillingProvider.cs` is structured for `#if GOOGLE_PLAY_BILLING` (plugin not yet imported in `Assets/ThirdParty/`).
- **[GooglePlayBillingProvider.cs](file:///E:/User%20V/Projects/Vk_Chess/Assets/_Project/Scripts/Purchases/GooglePlayBillingProvider.cs)**:
  - Blocks stub initialization and `"stub-token-..."` purchases in production builds (`PurchaseState.Failed`).
- **[PurchaseService.cs](file:///E:/User%20V/Projects/Vk_Chess/Assets/_Project/Scripts/Purchases/PurchaseService.cs)**:
  - Replaced unconditional stub verification in `VerifyServerSideAsync()` with real `UnityWebRequest` `POST /billing/verify` (with `Authorization: Bearer <AccessToken>`) against `MatchService` in production builds, rejecting `stub-`/`mock-` tokens and missing auth/URLs (`#if UNITY_EDITOR || DEVELOPMENT_BUILD` retains dev stub).
- **[verifyPurchase.js](file:///E:/User%20V/Projects/Vk_Chess/Backend/MatchService/src/billing/verifyPurchase.js)**:
  - Verifies Supabase JWT via `verifyToken`, enforces `authoritativePlayerId`, and returns `503` in `NODE_ENV=production` if `googleapis` is missing.

### Phase 4 — Stockfish & Offline AI
- **Binary Status**: Authentic Android ARM64 Stockfish binary is **not installed** (`Assets/Plugins/Android/Stockfish/` is empty).
- **[FallbackChessAI.cs](file:///E:/User%20V/Projects/Vk_Chess/Assets/_Project/Scripts/AI/FallbackChessAI.cs)** & **[OfflineGameController.cs](file:///E:/User%20V/Projects/Vk_Chess/Assets/_Project/Scripts/GameModes/Offline/OfflineGameController.cs)**:
  - When `StockfishBridge.IsReady` is false, `OfflineGameController` falls back to `FallbackChessAI`, which queries `IChessEngine.GetLegalDestinations()` (covering castling, en passant, check/checkmate, stalemate) and `AITurnController.ParseUciMove()` (handling promotion, castling, and en passant).
  - *Note*: Only `FallbackChessAI` is active until an authentic ARM64 Stockfish binary is placed and GPL-3.0 compliance notice is included.

### Phase 5 — Configuration & Signing
- [GameConfig.asset](file:///E:/User%20V/Projects/Vk_Chess/Assets/_Project/Resources/GameConfig.asset) and [AdConfig.asset](file:///E:/User%20V/Projects/Vk_Chess/Assets/_Project/Config/AdConfig.asset) contain `PLACEHOLDER`/test values (no `service_role` keys in Unity).
- `AndroidTargetSdkVersion` is set to `35` (`android-35` verified installed).
- No release `.jks` keystore is configured (`androidUseCustomKeystore: 0`); `BuildScript.cs` and `ReleasePipeline.cs` block non-debug Release APK / Play Store AAB builds without a custom keystore.

---

## 2. Validation Results (Exact Commands & Exit Codes)

| Check | Command | Exit Code / Result |
|---|---|---|
| **Unity Runtime & EditMode C# Compile** | `dotnet.exe build "ChessRealms.Tests.EditMode.csproj" --no-restore -v minimal` | **0** (`ChessRealms.dll` + `ChessRealms.Tests.EditMode.dll`: `0 Warning(s), 0 Error(s)`). |
| **MatchService Security Unit Tests** | `node -e "..."` (`MatchSession` draw offer/accept + `verifyPurchase` 401 unauthorized) | **0** (`SECURITY_DRAW_TEST:PASS`, `SECURITY_BILLING_UNAUTH_TEST:PASS`). |
| **AdminDashboard TypeScript** | `npx tsc --noEmit` (in `Backend/AdminDashboard`) | **0** (`DASHBOARD_TSC:0` — latest run `task-924`). |
| **AdminDashboard Production Build** | `npm run build` (prior run `task-806`, no AdminDashboard files changed since) | **0** (`DASHBOARD_BUILD:0`, 17/17 static pages). |
| **Unity Editor Batchmode / EditMode & PlayMode Runners / Android ARM64 Build** | Unity `6000.3.29f1` batchmode | **Not Run** — Unity LicensingClient IPC is unavailable in this sandbox; PlayMode, live auth, live matchmaking, live AdMob, live billing, and on-device Android tests were not executed. |

---

## 3. Remaining Manual Dashboard, Credential, & SDK Setup
1. **Google Sign-In & Supabase C# SDK**: Import `supabase-csharp` and Google Sign-In Unity Plugin; complete `TODO`s in `AuthService.cs` and `RemoteConfigService.cs`; enter real `SupabaseUrl`, `SupabaseAnonKey`, and `MatchServiceUrl` in `GameConfig.asset`.
2. **AdMob**: Import official Google Mobile Ads Unity Plugin (`v9.x+`), add `ADMOB_ENABLED` define, replace test App ID (`ca-app-pub-3940256099942544~3347511713`) in `AndroidManifest.xml` and `AdConfig.asset`, and configure AdMob SSV in AdMob Console.
3. **Google Play Billing**: Import Google Play Billing Unity Plugin (`GOOGLE_PLAY_BILLING`) or adapt `GooglePlayBillingProvider.cs` to `com.unity.purchasing` (`4.15.1`), create products in Play Console, and deploy `MatchService` with `NODE_ENV=production` + `GOOGLE_PLAY_SERVICE_ACCOUNT_JSON`.
4. **Stockfish ARM64**: Place authentic Android ARM64 Stockfish binary at `Assets/Plugins/Android/Stockfish/stockfish` (or `libstockfish.so` in `jniLibs/arm64-v8a/`) and verify GPL-3.0 notice in About/Legal UI.
5. **Supabase Migration**: Run `Backend/SupabaseSchema/012_security_rls_hardening.sql` in Supabase SQL Editor.

---

## 4. Exact Next Steps to Produce a Signed AAB
1. Complete items 1–5 above and configure a private release `.jks` keystore in `Project Settings > Player > Publishing Settings`.
2. Open Unity `6000.3.29f1` and run **`Build VKing > 📋 Validate Release Settings`** (must report 0 issues).
3. Run **`Build VKing > 🚀 Release Candidate AAB (Play Store)`** to generate the signed `.aab` in `Builds/Release/`.
4. Upload to Google Play Console **Closed Testing** track and test auth, matchmaking, AI, rewarded ads, and Play Billing on physical Android devices.
