# VKing Chess — Release Blocker Resolution Report

**Project:** VKing Chess (`com.vigmate.chess`)  
**Engine:** Unity 6 (`6000.3.29f1`)  
**Date:** 2026-12-27  
**Reference:** [RELEASE_READINESS_REPORT.md](file:///E:/User%20V/Projects/Vk_Chess/Docs/Release/RELEASE_READINESS_REPORT.md)

---

## 1. Blocker-by-Blocker Resolution Summary

| Blocker | Root Cause | Fix Implemented | Status |
|---|---|---|---|
| **1. Missing `GameConfig.asset` & unsafe guest fallback** | `Assets/_Project/Resources/GameConfig.asset` and `Assets/_Project/Config/AdConfig.asset` did not exist; `AuthManager` fell back to guest mode even in release builds. | Created [GameConfig.asset](file:///E:/User%20V/Projects/Vk_Chess/Assets/_Project/Resources/GameConfig.asset) and [AdConfig.asset](file:///E:/User%20V/Projects/Vk_Chess/Assets/_Project/Config/AdConfig.asset) with safe dev defaults (`PLACEHOLDER` URLs/keys). Hardened [AuthManager.cs](file:///E:/User%20V/Projects/Vk_Chess/Assets/_Project/Scripts/Auth/AuthManager.cs) to disable guest fallback in release builds when `GameConfig` is missing or contains `PLACEHOLDER` values. | **Partially Resolved** (manual production URLs/keys required in `GameConfig.asset`). |
| **2. AdMob SDK & Test App ID** | `GoogleMobileAds` is not installed in `Assets/ThirdParty/` or `Packages/manifest.json`; `AndroidManifest.xml` uses test App ID `ca-app-pub-3940256099942544~3347511713`. | Verified no duplicate SDKs exist; preserved `AdMobProvider` release-build guard (`AdResult.Failed` when `ADMOB_ENABLED` is unset). Documented official SDK install, real IDs, and SSV setup in [CONFIGURATION_SETUP_GUIDE.md](file:///E:/User%20V/Projects/Vk_Chess/Docs/Release/CONFIGURATION_SETUP_GUIDE.md). | **Manual Setup Required** (external SDK download & production AdMob IDs cannot be fetched/invented offline). |
| **3. Google Play Billing SDK** | `com.unity.purchasing: 4.15.1` is in `Packages/manifest.json`, while `GooglePlayBillingProvider.cs` is wired for `#if GOOGLE_PLAY_BILLING`. | Preserved `GooglePlayBillingProvider` release-build guard (`PurchaseState.Failed` when `GOOGLE_PLAY_BILLING` is unset) and `verifyPurchase.js` server-side JWT + production check. Documented Play Console & SDK setup. | **Manual Setup Required** (Play Billing SDK import / Play Console product IDs). |
| **4. Android Target SDK < 35** | `ProjectSettings.asset`, `BuildScript.cs`, and `ReleasePipeline.cs` targeted API `34`. | Verified `android-35` platform is installed in Unity `6000.3.29f1` SDK; upgraded `AndroidTargetSdkVersion` to `35` across [ProjectSettings.asset](file:///E:/User%20V/Projects/Vk_Chess/ProjectSettings/ProjectSettings.asset), [BuildScript.cs](file:///E:/User%20V/Projects/Vk_Chess/Assets/Editor/Tools/BuildScript.cs), and [ReleasePipeline.cs](file:///E:/User%20V/Projects/Vk_Chess/Assets/Editor/Tools/ReleasePipeline.cs). Preserved `AndroidMinSdkVersion: 23`. | **Resolved**. |
| **5. Missing Android Stockfish Binary** | `Assets/Plugins/Android/Stockfish/` is empty; `AITurnController` previously froze if `StockfishBridge.IsReady` was false. | Implemented [FallbackChessAI.cs](file:///E:/User%20V/Projects/Vk_Chess/Assets/_Project/Scripts/AI/FallbackChessAI.cs) (`IChessAI`) and wired it in [OfflineGameController.cs](file:///E:/User%20V/Projects/Vk_Chess/Assets/_Project/Scripts/GameModes/Offline/OfflineGameController.cs) when `!_stockfish.IsReady`. Documented authentic ARM64 Stockfish binary + GPL-3.0 compliance steps. | **Mitigated with Fallback** (authentic ARM64 Stockfish binary must be downloaded/verified manually). |
| **6. Missing Release Keystore** | `androidUseCustomKeystore: 0` in `ProjectSettings.asset`. | Preserved fail-safe keystore checks in `BuildScript.cs` and `ReleasePipeline.cs`; documented keystore creation outside Git in [CONFIGURATION_SETUP_GUIDE.md](file:///E:/User%20V/Projects/Vk_Chess/Docs/Release/CONFIGURATION_SETUP_GUIDE.md). | **Manual Setup Required** (owner must create/link private `.jks` keystore). |

---

## 2. Files Changed & Created

### Created
- [GameConfig.asset](file:///E:/User%20V/Projects/Vk_Chess/Assets/_Project/Resources/GameConfig.asset) (+ `.meta`)
- [AdConfig.asset](file:///E:/User%20V/Projects/Vk_Chess/Assets/_Project/Config/AdConfig.asset) (+ `.meta`)
- [FallbackChessAI.cs](file:///E:/User%20V/Projects/Vk_Chess/Assets/_Project/Scripts/AI/FallbackChessAI.cs) (+ `.meta`)
- [CONFIGURATION_SETUP_GUIDE.md](file:///E:/User%20V/Projects/Vk_Chess/Docs/Release/CONFIGURATION_SETUP_GUIDE.md)
- [RELEASE_BLOCKER_RESOLUTION_REPORT.md](file:///E:/User%20V/Projects/Vk_Chess/Docs/Release/RELEASE_BLOCKER_RESOLUTION_REPORT.md)

### Modified
- [AuthManager.cs](file:///E:/User%20V/Projects/Vk_Chess/Assets/_Project/Scripts/Auth/AuthManager.cs) — Added `GameConfig` placeholder check; disabled guest fallback in non-development release builds.
- [OfflineGameController.cs](file:///E:/User%20V/Projects/Vk_Chess/Assets/_Project/Scripts/GameModes/Offline/OfflineGameController.cs) — Wired `FallbackChessAI` when Stockfish is unavailable.
- [ProjectSettings.asset](file:///E:/User%20V/Projects/Vk_Chess/ProjectSettings/ProjectSettings.asset) — Set `AndroidTargetSdkVersion: 35`.
- [BuildScript.cs](file:///E:/User%20V/Projects/Vk_Chess/Assets/Editor/Tools/BuildScript.cs) — Updated `targetSdkVersion` to `(AndroidSdkVersions)35`.
- [ReleasePipeline.cs](file:///E:/User%20V/Projects/Vk_Chess/Assets/Editor/Tools/ReleasePipeline.cs) — Updated `targetSdkVersion` to `(AndroidSdkVersions)35` and added `PLACEHOLDER` check on `GameConfig.asset`.
- [ChessRealms.csproj](file:///E:/User%20V/Projects/Vk_Chess/ChessRealms.csproj) — Registered `FallbackChessAI.cs` for CLI compilation.
- [RELEASE_READINESS_REPORT.md](file:///E:/User%20V/Projects/Vk_Chess/Docs/Release/RELEASE_READINESS_REPORT.md) — Updated blocker statuses.

---

## 3. Installed Packages & Dependencies
- **Unity Packages (`Packages/manifest.json`)**: `com.unity.purchasing: 4.15.1`, `com.unity.addressables: 2.10.3`, `com.unity.mobile.notifications: 2.5.0`, `com.unity.render-pipelines.universal: 17.3.0`, `com.unity.test-framework: 1.6.0`, `com.unity.ugui: 2.0.0`.
- **Android SDK Platforms (`Unity 6000.3.29f1`)**: `android-34`, `android-35`, `android-36`, `android-37.0` present locally.
- **External SDKs Pending Manual Import**: Google Mobile Ads Unity Plugin (`ADMOB_ENABLED`), Google Play Billing Unity Plugin (`GOOGLE_PLAY_BILLING`), Android ARM64 Stockfish binary (`Assets/Plugins/Android/Stockfish/stockfish`).

---

## 4. Validation Results

| Check | Result |
|---|---|
| **Unity Runtime & EditMode Tests C# Compile (`ChessRealms.Tests.EditMode.csproj`)** | **PASS** (`0 Warning(s), 0 Error(s)`, `EDITMODE_BUILD:0`). |
| **MatchService Security Unit Tests** | **PASS** (`SECURITY_DRAW_TEST:PASS`, `SECURITY_BILLING_UNAUTH_TEST:PASS`). |
| **AdminDashboard TypeScript & Production Build** | **PASS** (`DASHBOARD_TSC:0`, `DASHBOARD_BUILD:0` on latest dashboard build). |
| **Unity Batchmode / EditMode Test Runner / Android APK & AAB Build** | **Not Run** — Unity batchmode cannot run in this sandbox (LicensingClient IPC unavailable), and release signing keystore + external SDKs/credentials are pending manual setup. |

---

## 5. Signing & Production Configuration Status
- **Signing Status**: **Pending Manual Setup** — No release `.jks`/`.keystore` is configured (`androidUseCustomKeystore: 0`). Non-debug Release APK and Play Store AAB builds are intentionally blocked by `BuildScript.cs` and `ReleasePipeline.cs` until a keystore is configured.
- **Production Config Status**: **Pending Manual Setup** — `GameConfig.asset` and `AdConfig.asset` contain `PLACEHOLDER` / test IDs. Release builds will not fall back to guest auth or connect to placeholder URLs.

---

## 6. Rollback Instructions
- Revert modified files via `git checkout -- <file>` and delete newly added `.asset`/`.cs`/`.md` files if needed (no commits were made).
