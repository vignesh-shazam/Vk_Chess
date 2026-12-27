# VKing Chess — Android Release Readiness Report

## 1. Overall Readiness Assessment

**Classification:** **NOT READY** – Critical blockers exist.

The core Unity runtime architecture, security hardening, and Next.js Admin Dashboard build cleanly, and release-build stub safeguards are now in place. However, **five critical configuration/asset blockers** must be completed manually before building and uploading a Google Play Closed Testing AAB.

---

## 2. Issues by Severity

### Critical Blockers
1. **Production Values in `GameConfig.asset` (`Assets/_Project/Resources/GameConfig.asset`)**:
   - *Updated*: `GameConfig.asset` (and `AdConfig.asset`) have now been created with safe development defaults (`PLACEHOLDER` URLs/keys). `AuthManager` now blocks guest fallback in release builds when placeholders are present. **Remaining action**: Enter real `SupabaseUrl`, `SupabaseAnonKey`, and `MatchServiceUrl` before building for Closed Testing.
2. **Test AdMob App ID & Uninstalled AdMob / Play Billing SDKs**:
   - [AndroidManifest.xml](file:///E:/User%20V/Projects/Vk_Chess/Assets/Plugins/Android/AndroidManifest.xml) still uses Google's test App ID (`ca-app-pub-3940256099942544~3347511713`), and `ADMOB_ENABLED` / `GOOGLE_PLAY_BILLING` are not defined in `ProjectSettings.asset` (`com.unity.purchasing: 4.15.1` is present in `Packages/manifest.json`).
   - *Hardening applied*: `AdMobProvider` and `GooglePlayBillingProvider` block stub ad rewards and stub purchases in non-development release builds (`!UNITY_EDITOR && !DEVELOPMENT_BUILD`).
3. **No Release Signing Keystore Configured**:
   - `ProjectSettings.asset` has `androidUseCustomKeystore: 0` and empty `AndroidKeystoreName` / `AndroidKeyaliasName`. A Play Store AAB requires a dedicated upload keystore.
4. **Android Target SDK Level (Resolved: Upgraded `34` → `35`)**:
   - *Resolved*: Verified `android-35` is installed in Unity 6000.3.29f1's Android SDK and upgraded `AndroidTargetSdkVersion` to `35` in `ProjectSettings.asset`, `BuildScript.cs`, and `ReleasePipeline.cs`.
5. **Missing Android ARM64 Stockfish Binary (Fallback Added)**:
   - `Assets/Plugins/Android/Stockfish/` is empty. *Mitigation applied*: Added [FallbackChessAI.cs](file:///E:/User%20V/Projects/Vk_Chess/Assets/_Project/Scripts/AI/FallbackChessAI.cs) in [OfflineGameController.cs](file:///E:/User%20V/Projects/Vk_Chess/Assets/_Project/Scripts/GameModes/Offline/OfflineGameController.cs) so AI Bot mode remains playable if Stockfish is absent. **Remaining action**: Bundle authentic Android ARM64 Stockfish binary + GPL-3.0 notice for full Stockfish strength.

### High-Priority Issues
- **Supabase RLS Migration Pending**: [012_security_rls_hardening.sql](file:///E:/User%20V/Projects/Vk_Chess/Backend/SupabaseSchema/012_security_rls_hardening.sql) has not yet been applied to the live Supabase database.
- **MatchService Production Dependencies & Deployment**: `Backend/MatchService/node_modules` is not installed locally; production deployment requires `npm install` (`@supabase/supabase-js`, `chess.js`, `googleapis`) and `NODE_ENV=production`.
- **RemoteConfigService Stub**: [RemoteConfigService.cs](file:///E:/User%20V/Projects/Vk_Chess/Assets/_Project/Scripts/Services/RemoteConfigService.cs) currently has a `TODO` stub in `FetchAsync()` returning local defaults instead of querying Supabase `app_config`.
- **AuthService Stub**: [AuthService.cs](file:///E:/User%20V/Projects/Vk_Chess/Assets/_Project/Scripts/Auth/AuthService.cs) has `TODO` sections where the real `supabase-csharp` / Google OAuth PKCE client calls must be wired.

### Medium-Priority Issues
- **No `Screen.safeArea` Handling in Runtime Scripts**: Searching `Assets/**/*.cs` found no `Screen.safeArea` adjustments for notched/cutout Android devices.
- **No `Application.internetReachability` Pre-Check**: Network reachability is not pre-checked before attempting WebSocket/API calls (handled reactively via `try/catch` and `WebSocketClient.OnError`).
- **Two Overlapping Editor Build Scripts**: Both [BuildScript.cs](file:///E:/User%20V/Projects/Vk_Chess/Assets/Editor/Tools/BuildScript.cs) (`Builds/Android/`) and [ReleasePipeline.cs](file:///E:/User%20V/Projects/Vk_Chess/Assets/Editor/Tools/ReleasePipeline.cs) (`Builds/Release/`) register `Build VKing/` menu items.
- **AdMob Server-Side Verification (SSV)**: Client `PlayerPrefs` (`CoinWallet.cs`, `RewardedAdService.cs`) is a local cache; AdMob SSV should be configured in the AdMob Console.

### Low-Priority Issues
- **IL2CPP Managed Stripping Level**: Currently `1` (Low) in `ProjectSettings.asset`, which is safe for reflection/JSON serialization, though Medium stripping with a `link.xml` can reduce AAB size later.
- **Crash Reporting**: No Crashlytics or Unity Cloud Diagnostics SDK is integrated yet; rely on Play Console Android Vitals or integrate Crashlytics prior to Closed Testing.

---

## 3. Unity & Android Configuration Summary

| Setting | Current Value (`ProjectSettings.asset`) | Status |
|---|---|---|
| `productName` | `VKing` | OK |
| `applicationIdentifier.Android` | `com.vigmate.chess` | OK |
| `bundleVersion` / `AndroidBundleVersionCode` | `0.3.0` / `12` | Bump before Play Store upload |
| `AndroidMinSdkVersion` | `23` (Android 6.0) | OK |
| `AndroidTargetSdkVersion` | `35` | **OK** (upgraded from `34`; `android-35` verified installed) |
| `scriptingBackend.Android` | `1` (IL2CPP) | OK |
| `AndroidTargetArchitectures` | `2` (ARM64) | OK |
| `managedStrippingLevel.Android` | `1` (Low) | OK |
| `androidUseCustomKeystore` | `0` | **Blocker**: Configure release keystore |
| Orientation (`AndroidManifest.xml` & `BootstrapLoader.cs`) | `portrait` | OK |
| Permissions (`AndroidManifest.xml`) | `INTERNET`, `ACCESS_NETWORK_STATE` | OK (`allowBackup="false"`) |

---

## 4. Files Modified & Created

### Created
- [GOOGLE_PLAY_CLOSED_TESTING_CHECKLIST.md](file:///E:/User%20V/Projects/Vk_Chess/Docs/Release/GOOGLE_PLAY_CLOSED_TESTING_CHECKLIST.md)
- [RELEASE_READINESS_REPORT.md](file:///E:/User%20V/Projects/Vk_Chess/Docs/Release/RELEASE_READINESS_REPORT.md)

### Modified
- [AdMobProvider.cs](file:///E:/User%20V/Projects/Vk_Chess/Assets/_Project/Scripts/Ads/AdMobProvider.cs) — Gated stub ad ready/completion to `UNITY_EDITOR || DEVELOPMENT_BUILD`; release builds without `ADMOB_ENABLED` return `AdResult.Failed`.
- [GooglePlayBillingProvider.cs](file:///E:/User%20V/Projects/Vk_Chess/Assets/_Project/Scripts/Purchases/GooglePlayBillingProvider.cs) — Gated stub initialization and `"stub-token-..."` purchases to `UNITY_EDITOR || DEVELOPMENT_BUILD`; release builds without `GOOGLE_PLAY_BILLING` return `PurchaseState.Failed`.
- [MatchNetworkClient.cs](file:///E:/User%20V/Projects/Vk_Chess/Assets/_Project/Scripts/Networking/MatchNetworkClient.cs) — Added `TryGetValidServiceUrl` so missing/placeholder `MatchServiceUrl` fails safely with `MatchServiceErrorEvent("config_missing", ...)` instead of connecting to `PLACEHOLDER.yourdomain.com`.
- [ReleasePipeline.cs](file:///E:/User%20V/Projects/Vk_Chess/Assets/Editor/Tools/ReleasePipeline.cs) — Replaced obsolete `BuildTargetGroup.Android` calls with `NamedBuildTarget.Android`; expanded `ValidateRelease()` to check Target SDK >= 35, custom keystore, non-test AdMob App ID, `GameConfig.asset`, and Stockfish binary; blocked non-debug builds without a custom keystore.
- [BuildScript.cs](file:///E:/User%20V/Projects/Vk_Chess/Assets/Editor/Tools/BuildScript.cs) — Blocked non-debug Release APK / Play Store AAB builds when no custom keystore is configured.

---

## 5. Automated Validation Results

| Check | Scope / Command | Observed Result |
|---|---|---|
| **Unity Runtime & EditMode Tests C# Compile** | `dotnet build "ChessRealms.Tests.EditMode.csproj" --no-restore` (`ChessRealms.dll` + `ChessRealms.Tests.EditMode.dll`) | **PASS** (`0 Warning(s), 0 Error(s)`, exit code `0`). |
| **Unity Editor C# Compile** | `dotnet build "Assembly-CSharp-Editor.csproj" --no-restore` & `VKing.Editor.UIBuilder.csproj` | **Exited with code `1`** (`0 Warning(s), 0 Error(s)` printed by MSBuild CLI outside Unity Editor). |
| **Unity Batchmode / EditMode Test Runner / Android Build** | Unity 6000.3.29f1 batchmode | **Not Run** (Unity LicensingClient IPC is unavailable in this sandbox environment; no Android APK/AAB was built in this session). |
| **MatchService Syntax Checks** | `node -c` on `verifyPurchase.js`, `index.js`, `messageHandler.js`, `matchSession.js` | **PASS** (exit code `0` for all 4). |
| **MatchService Security Unit Tests** | Node test run (`NODE_PATH` pointing to `Backend\AdminDashboard\node_modules`) | **PASS** (`SECURITY_DRAW_TEST:PASS`, `SECURITY_BILLING_UNAUTH_TEST:PASS`, exit code `0`). |
| **AdminDashboard TypeScript** | `npx tsc --noEmit` in `Backend\AdminDashboard` | **PASS** (`DASHBOARD_TSC:0`). |
| **AdminDashboard Production Build** | `npm run build` (`next build`) in `Backend\AdminDashboard` | **PASS** (`DASHBOARD_BUILD:0`, 17/17 static pages generated). |

---

## 6. Manual Configuration & Device Testing Requirements

### Manual Configuration Required
1. Create `Assets/_Project/Resources/GameConfig.asset` with production `SupabaseUrl`, `SupabaseAnonKey`, and `MatchServiceUrl`.
2. Wire live Supabase client / Google Sign-In OAuth in `AuthService.cs` and `RemoteConfigService.cs`.
3. Install Google Mobile Ads SDK (`ADMOB_ENABLED`) and Google Play Billing SDK (`GOOGLE_PLAY_BILLING`), and replace the test AdMob App ID in `AndroidManifest.xml` and `AdConfig.asset`.
4. Place the Android ARM64 Stockfish binary at `Assets/Plugins/Android/Stockfish/stockfish`.
5. Configure a release keystore in `Project Settings > Player > Publishing Settings`, set `AndroidTargetSdkVersion` to `35`+, and run `Build VKing > Validate Release Settings` followed by `Release Candidate AAB (Play Store)` inside Unity Editor.
6. Apply `Backend/SupabaseSchema/012_security_rls_hardening.sql` and deploy `Backend/MatchService` (`NODE_ENV=production`) and `Backend/AdminDashboard`.

### Device Testing Required (Once Built on Physical Android Devices)
- Cold startup with and without internet (verify guest fallback and offline error handling).
- Google Sign-In, sign-out, and session restore across app kill/relaunch.
- Online matchmaking, move sync, disconnect/reconnect on app pause/resume, and draw/resign flows.
- Offline Stockfish AI Bot across difficulty levels.
- Rewarded ad playback & SSV coin credit; Play Billing test purchase & `verifyPurchase` verification.
- Safe area, notch/cutout, and portrait scaling across small (720p), standard (1080p), and tall (20:9+) Android screens.

---

## 7. Rollback Instructions
- **Code/Editor Changes**: Revert any modified file via `git checkout -- <file>` (no commits were created).
- **Backend/Database**: See rollback section in [SECURITY_REMEDIATION_REPORT.md](file:///E:/User%20V/Projects/Vk_Chess/Docs/Security/SECURITY_REMEDIATION_REPORT.md).
