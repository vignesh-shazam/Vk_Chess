# VKing Chess — Android Build Readiness, Config & Testing Audit (Phases 7–8)

**Workspace:** `E:\User V\Projects\Vk_Chess`  
**Unity Version:** `6000.3.29f1 (96d2fe17529c)` (`ProjectSettings/ProjectVersion.txt`)  
**Audit Mode:** Strictly read-only (no `.env`/keystore/passwords read; no Unity/Gradle build executed)  
**Totals in this report:** **4 Critical, 4 High, 4 Medium, 2 Low = 14 Confirmed issues**

---

## 1. Android Settings Matrix (`ProjectSettings.asset` + `AndroidManifest.xml`)

| Setting | Value | Source | Status |
|---|---|---|---|
| Package ID | `com.vigmate.chess` | `ProjectSettings:173`, `AndroidManifest:4` | Consistent (`VigMate` vs `VKing` brand conflict) |
| Product / Company | `VKing` / `VKing` | `ProjectSettings:15-16` | Overwritten to `"VigMate"` by `VigMateBrandingSetup.cs` (`AND-H02`) |
| Version / Code | `0.3.0` / `12` | `ProjectSettings:150,182` | Pre-release (footer hardcodes `"v1.0.0"`) |
| Min / Target SDK | `23` / `35` | `ProjectSettings:183-184` | OK |
| Scripting Backend | `1` (IL2CPP) | `ProjectSettings:697` | OK |
| Architectures | `2` (ARM64) | `ProjectSettings:274` | OK |
| Managed Stripping | `1` (Low, `stripEngineCode: 1`) | `ProjectSettings:702` | OK |
| API Compat Level | `6` (.NET Standard 2.1) | `ProjectSettings:805` | OK |
| App Entry | `1` (`Activity`) | `ProjectSettings:86`, `AndroidManifest:26` | OK (comment wrongly says `UnityPlayerGameActivity`) |
| Orientation | `defaultScreenOrientation: 1` (**PortraitUpsideDown**) | `ProjectSettings:11` vs `AndroidManifest:29` (`portrait`) | **Mismatch** (`AND-H01`) |
| Permissions | `INTERNET`, `ACCESS_NETWORK_STATE` | `AndroidManifest:7-8` | OK via custom manifest |
| `allowBackup` / `exported` / `isGame` | `false` / `true` / `true` | `AndroidManifest:16-17,28` | OK |
| Custom Keystore | `0` (empty path & alias) | `ProjectSettings:278-279,291` | **Blocker** (`AND-C03`) |
| R8 / ProGuard / Custom Gradle | All `0` (`useCustomMainManifest: 1`) | `ProjectSettings:266-273,297-298` | Missing shrinking/obfuscation (`AND-H03`) |
| Scripting Define Symbols | `{}` (empty) | `ProjectSettings:693` | Missing `ADMOB_ENABLED`, `GOOGLE_PLAY_BILLING`, `FIREBASE_ENABLED` (`AND-C02`) |
| `androidRenderOutsideSafeArea` | `1` (enabled) | `ProjectSettings:74` | No `Screen.safeArea` code (`UI-H01`) |
| `androidMaxAspectRatio` | `2.1` | `ProjectSettings:170` | May letterbox 20:9 (`2.22`) / 21:9 (`2.33`) (`AND-M01`) |
| `activeInputHandler` | `2` (Both) | `ProjectSettings:807` | Legacy input still enabled |
| `runInBackground` | `0` | `ProjectSettings:89` | Pause/resume edge cases (`AND-M01`) |
| Insecure HTTP | `0` (Not allowed) | `ProjectSettings:819` | OK |
| Adaptive / Round Icons | ALL EMPTY (`m_Textures: []`) | `ProjectSettings:310-405` | Legacy only, unresized `675×685` (`AND-H02`) |
| `GraphicsSettings` URP | `m_CustomRenderPipeline: {fileID: 0}` | `GraphicsSettings.asset:35` | Verify inside Unity Editor (`AND-M02`) |
| `UnityConnectSettings` | `m_InitializeOnStartup: 1` (Analytics/Ads disabled) | `UnityConnectSettings.asset:7,26-34` | Unneeded init; no crash reporting (`AND-M02`) |

---

## 2. Itemized Issues (`AND-*` & `TST-*`)

### Critical Issues

#### `AND-C01` — Placeholder backend URLs & anon key in `GameConfig.asset`
- **Severity:** Critical | **Status:** Confirmed | **Module:** Configuration
- **File path:** `Assets/_Project/Resources/GameConfig.asset:27,38-39`
- **Relevant class/method:** `GameConfig`
- **Description:** Contains `MatchServiceUrl: wss://PLACEHOLDER.yourdomain.com/match`, `SupabaseUrl: https://PLACEHOLDER.supabase.co`, `SupabaseAnonKey: PLACEHOLDER_ANON_KEY`.
- **Actual evidence:** Direct inspection of non-secret placeholder fields.
- **Impact:** Production/staging startup cannot reach Supabase or MatchService.
- **Reproduction/validation:** Boot app with release build flags.
- **Recommended fix:** Inject real environment-specific config at build time (staging vs prod) without committing secrets.
- **Dependencies/risks:** Coordinate with `SEC-H06`.
- **Runtime validation required:** Yes.

#### `AND-C02` — Test AdMob IDs, missing AdMob SDK & undefined scripting symbols
- **Severity:** Critical | **Status:** Confirmed | **Module:** Ads / SDKs
- **File path:** `Assets/Plugins/Android/AndroidManifest.xml:47-56`; `Assets/_Project/Config/AdConfig.asset:15-19`; `ProjectSettings/ProjectSettings.asset:693`; `Assets/_Project/Scripts/Ads/AdManager.cs:71-74`
- **Relevant class/method:** `AdManager`, `AdMobProvider`
- **Description:** Both manifest and `AdConfig.asset` hold Google test App ID (`ca-app-pub-3940256099942544~3347511713`) and test rewarded unit ID (`.../5224354917`); `DELAY_APP_MEASUREMENT_INIT` is `"false"` (no EEA UMP gate); no Google Mobile Ads plugin or EDM4U (`AndroidResolverDependencies.xml`) exists; `scriptingDefineSymbols` is `{}`; `AdManager` passes only `RewardedAdUnitId_Coins` (ignoring `BoardTrial`, `DailyBonus`, `PostMatch`).
- **Actual evidence:** Inspected files listed above; `Assets/ThirdParty/` contains only `.gitkeep`.
- **Impact:** Release builds fail all ads (`AdMobProvider` rejects test IDs outside dev builds) and violate EEA consent requirements.
- **Reproduction/validation:** Build non-development APK and attempt to show rewarded ad.
- **Recommended fix:** Install official Google Mobile Ads Unity plugin + EDM4U, define `ADMOB_ENABLED`, pass per-reward ad unit IDs, configure real IDs via CI/build config, and enable UMP (`DELAY_APP_MEASUREMENT_INIT=true`).
- **Dependencies/risks:** Requires AdMob console setup + Gradle merge test.
- **Runtime validation required:** Yes (physical Android device).

#### `AND-C03` — No release signing keystore configured
- **Severity:** Critical | **Status:** Confirmed | **Module:** Release Signing
- **File path:** `ProjectSettings/ProjectSettings.asset:278-279,291`; `Assets/Editor/Tools/BuildScript.cs:72-81`; `ReleasePipeline.cs:117-123`
- **Relevant class/method:** `BuildScript`, `ReleasePipeline`
- **Description:** `AndroidKeystoreName` and `AndroidKeyaliasName` are empty, `androidUseCustomKeystore: 0`, and no `.keystore`/`.jks`/`.p12`/`.pfx` exists in repo. Both build scripts abort release builds without a keystore.
- **Actual evidence:** Verified `ProjectSettings` (no secrets accessed).
- **Impact:** Cannot build a signed Google Play AAB.
- **Reproduction/validation:** Invoke Release AAB build menu.
- **Recommended fix:** Provision upload keystore outside Git (CI secret / local vault) and inject paths/passwords via env vars at build time; enroll in Play App Signing.
- **Dependencies/risks:** Never commit keystore or passwords.
- **Runtime validation required:** Yes (AAB signature check).

#### `AND-C04` — Empty gameplay scenes, unwired `Bootstrap.unity`, fake `EditorBuildSettings` GUIDs & missing 3D/audio/config assets
- **Severity:** Critical | **Status:** Confirmed | **Module:** Scenes / Assets
- **File path:** `Assets/_Project/Scenes/{GameplayOffline,GameplayOnline,BoardPreview,Bootstrap}.unity`; `ProjectSettings/EditorBuildSettings.asset:8-27`; `Assets/_Project/Art/**`
- **Relevant class/method:** Build scene list & `Resources`/`Art` assets
- **Description:** (1) `GameplayOffline.unity`, `GameplayOnline.unity`, `BoardPreview.unity` are ~550 B (22-line) empty stubs; (2) `Bootstrap.unity` has empty `Transform`-only `[ServiceLocator]`, `[SceneController]`, `[MainThreadDispatcher]` and no `[AdManager]`/`[AdAnalytics]`; (3) `EditorBuildSettings.asset` holds fake placeholder GUIDs (`...0001`–`...0005`) not matching real `.unity.meta` GUIDs; (4) every `Assets/_Project/Art/` subfolder except `Branding/` is `.gitkeep`-only or empty; (5) missing `FeatureFlags.asset`, `AnimationSettings.asset`, `PieceRegistry.asset`, `BoardCatalog.asset`.
- **Actual evidence:** File sizes/GUIDs verified directly.
- **Impact:** Gameplay scenes cannot render or run; CI/Build Settings scene GUID resolution breaks; zero 3D chess art, audio, shaders, or VFX exist.
- **Reproduction/validation:** Load `GameplayOffline.unity` or check Build Settings in Unity Editor.
- **Recommended fix:** Regenerate `EditorBuildSettings.asset` with real GUIDs; build gameplay/preview scenes; wire `Bootstrap.unity`; author 3D/audio/shader/VFX assets and ScriptableObject configs.
- **Dependencies/risks:** Blocks release; highest content-production effort.
- **Runtime validation required:** Yes.

### High Issues (`AND-H01` – `AND-H03`, `TST-H01`)

| ID | Status | File & Method | Summary | Recommended Fix | Runtime Val |
|---|---|---|---|---|---|
| `AND-H01` | Confirmed | `ProjectSettings.asset:11,62-65`; `AndroidManifest.xml:29`; `BootstrapLoader.cs:37` | `defaultScreenOrientation: 1` = `PortraitUpsideDown` (should be `0` Portrait, or `2`/`3` Landscape to match the audit brief). Repo conflicts with prompt's **landscape** target. | Explicitly lock target orientation (Portrait vs Landscape) and align `ProjectSettings`, `AndroidManifest`, `BootstrapLoader`, and UI. | Yes (device) |
| `AND-H02` | Confirmed | `VigMateBrandingSetup.cs:39-40`; `ProjectSettings.asset:310-405`; `Assets/_Project/Art/Branding/` | `VigMateBrandingSetup.cs` overwrites `VKing` to `"VigMate"`. Adaptive & Round icon slots are empty. `VigMate_APK_Icon.png` and all 5 `ic_launcher.png` mipmaps are identical unresized non-square `675×685` PNGs (`textureType: 0`). | Unify `VKing` branding; generate square Adaptive (foreground/background 432px) & Round/Legacy icons resized per mipmap density. | Yes (launcher check) |
| `AND-H03` | Confirmed | `BuildScript.cs:26-27,72-81,190`; `ReleasePipeline.cs:22-23,148`; `ProjectSettings.asset:268-273,297-298` | Overlapping build scripts output to different paths (`Builds/Android` vs `Builds/Release`); AAB uses `BumpMajor` (`0.3.0→1.0.0`); `BuildCI()` returns silently (exit 0) on missing keystore; `AndroidMinifyRelease: 0` (no R8/ProGuard) and legacy `"AndroidNdkRootR23b"` `EditorPrefs`. | Consolidate into one CI/release script, fix semver bump, return non-zero exit code on failure, enable R8 with ProGuard keep rules. | Yes (CI + APK) |
| `TST-H01` | Confirmed | `Backend/MatchService/package.json`; `test/verifyPurchase.test.js`; `Assets/_Project/Tests/PlayMode/`; `Backend/AdminDashboard/package.json`; `Assets/_Project/Tests/EditMode/QA/QA_SecurityMonetization.cs` | Executed `npm test` in `MatchService` → **EXIT 1** (`eloCalculator.test.js` 16/16 PASS, `verifyPurchase.test.js` fails Jest discovery because it runs top-level `runTests()` with no Jest blocks; mocked assertions pass 12/12 via `node`). **0 PlayMode tests**; **0 AdminDashboard tests**; Unity EditMode tests use 100% mocks & include self-referential assertions (`QA43`, `QA45`, `QA46`, `QA12`/`QA33` only watch 1 ad, `QA09_10` never pauses, `QA28` not idempotent, `Phase01:121` leaks lambda). | Convert `verifyPurchase.test.js` to Jest (or rename `.mjs`/separate script); add real PlayMode, AdminDashboard authz, WS matchmaking, and non-mocked service tests. | Yes (CI) |

### Medium & Low Issues (`AND-M01` – `AND-M03`, `TST-M01`, `AND-L01` – `AND-L02`)

- **`AND-M01`** (Confirmed) `ProjectSettings.asset:89,169-170,807`: `androidMaxAspectRatio: 2.1` may letterbox 20:9/21:9 devices; `runInBackground: 0`; zero `Application.internetReachability` pre-checks; `activeInputHandler: 2`.
- **`AND-M02`** (Confirmed / URP binding Unverified) `UnityConnectSettings.asset:7,26-34`; `GraphicsSettings.asset:35`: `m_InitializeOnStartup: 1` for disabled Analytics/Ads; no Crashlytics/cloud crash reporting active; `m_CustomRenderPipeline: {fileID: 0}` needs Unity Editor check.
- **`TST-M01`** (Confirmed) `Phase05_ChessRulesTests.cs:163,222,354`, `QA_ChessRulesE2E.cs:132`, `Phase06_OfflineAITests.cs`: Misleading pin/check tests (`e1` already in check; `IsInCheck` only asserts `false`); zero tests for threefold repetition, K+B vs K+B, pinned EP, castling edge cases, `LoadPGN`/`PgnWriter`, `FenParser` errors, `FallbackChessAI`, `GameStateManager`, controllers, or `MatchClock`; perft runs depth 1 only.
- **`AND-M03`** (Confirmed) `Docs/` & `AndroidManifest.xml:21,26`: 10+ stale/contradictory docs (`PRE-RELEASE-CHECKLIST`, `BUILD-AND-TEST-GUIDE`, `QUICK-BUILD-GUIDE`, `PRODUCTION_INTEGRATION_CORRECTNESS_AUDIT`, `RELEASE_READINESS_REPORT`, `QA-TestPlan-Phase18` claiming `BlackWins` for Scholar's Mate, `05-Branding-Guide`, `Phase01`, `03-Asset-Licensing-Log`, plus `UnityPlayerGameActivity` comment vs `UnityPlayerActivity`).
- **`AND-L01`** (Confirmed) `BootstrapLoader.cs:14,34-41`: Method named `EnforceLandscapeOrientation()` sets `ScreenOrientation.Portrait`; repo mixes `VKing` and `VigMate`.
- **`AND-L02`** (Confirmed) `Docs/Phases/Phase17-Completion-Report.md` (75 B stub); pre-existing dirty working tree file `M Assets/_Project/Scenes/MainMenu.unity`.

---

## 3. Android Release Readiness Checklist

- [ ] Lock target orientation (**Portrait `1080×1920` vs Landscape `1920×1080`**) and align `ProjectSettings`, `AndroidManifest`, `BootstrapLoader`, `Splash_Backdrop`, particles, UI builders.
- [ ] Replace `PLACEHOLDER` values in `GameConfig.asset` via build-time config injection.
- [ ] Fix `EditorBuildSettings.asset` GUIDs; build `GameplayOffline`, `GameplayOnline`, `BoardPreview`; wire `Bootstrap.unity`.
- [ ] Populate 3D piece models, animations, materials, boards, environments, audio, fonts, shaders, VFX, and missing ScriptableObjects.
- [ ] Resolve `VKing` vs `VigMate` branding; create square Adaptive + Round + density-resized Legacy icons.
- [ ] Install Google Mobile Ads SDK + EDM4U (`ADMOB_ENABLED`), replace test IDs, fix `AdManager` unit ID routing, enable UMP consent (`DELAY_APP_MEASUREMENT_INIT=true`).
- [ ] Decide IAP scope: install `googleapis`, implement `GooglePlayBillingProvider`, align `FeatureFlags.GooglePlayPurchases`, enable Play RTDN + server acknowledge/consume.
- [ ] Bundle Stockfish ARM64 via `lib*.so`/JNI + GPL-3.0 compliance (or ship upgraded `FallbackChessAI`).
- [ ] Configure release upload keystore outside Git; consolidate build scripts; enable R8/ProGuard; add crash reporting (Crashlytics/Sentry).
- [ ] Fix `verifyPurchase.test.js` Jest run; execute EditMode + PlayMode + live staging + physical Android QA (cutouts, 20:9/21:9, predictive back, pause/resume, offline, real auth/ads/IAP/WS).
- [ ] Update stale documentation listed in `AND-M03`.
