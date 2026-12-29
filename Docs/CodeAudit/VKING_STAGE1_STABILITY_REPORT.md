# VKing Chess — Stage 1 Core Project Stability & Configuration Report

**Project Root:** `E:\User V\Projects\Vk_Chess`  
**Unity Version:** `6000.3.29f1` (`ProjectSettings/ProjectVersion.txt`)  
**Date:** 2026-12-28  
**Stage 1 Status:** **`COMPLETE — LOCAL REMEDIATION`** *(static validation `16/16 PASS`; Unity Editor compile, EditMode tests, and Android build remain `UNVERIFIED` because `Temp\UnityLockfile` is present)*  
**Locked Orientation Target:** **Landscape Left (`1920 × 1080`)**, `CanvasScaler: ScaleWithScreenSize`, `Match: 0.5`

---

## 1. Stage 0 Closure Evidence Recorded

Stage 0 is officially closed as **`COMPLETE — STAGING VALIDATED`** in [VKING_STAGE0_FINAL_VALIDATION_REPORT.md](file:///e:/User%20V/Projects/Vk_Chess/Docs/CodeAudit/VKING_STAGE0_FINAL_VALIDATION_REPORT.md) and [VKING_CHESS_PHASE_TRACKER.md](file:///e:/User%20V/Projects/Vk_Chess/Docs/CodeAudit/VKING_CHESS_PHASE_TRACKER.md):
- Staging project ref: `ackgzulrulpkvwaupode` *(production `xfdkuxslstcsfpujgjhs` untouched & unvalidated)*
- Migration `015_stage0_security_hardening.sql`: confirmed live (`3/3` read-only probes PASS)
- Live `staging.integration.test.mjs`: **`17/17` PASS, `0` failed, `0` skipped** (`exit 0`)
- Owner-executed `pgTAP` suite (`security_rls_pgtap.sql`): **`19` assertions, `19` passed, `0` failed** (`1..19`, `ok 1`–`ok 19`, `finish`, `ROLLBACK`, `psql` exited cleanly)
- Local `AdminDashboard`: `tsc --noEmit` (`0`), `next build` (`0`, `17/17`), local `next start` probe (`8/8`)
- Local `MatchService`: `node --check` (`0`), Jest (`3/3` suites, `40/40` tests)
- *(Note: Unity EditMode `Phase11_MarketplaceTests` remains `UNVERIFIED` until run inside Unity Editor.)*

---

## 2. Stage 1 Findings & Fixes Applied

| Area / Audit ID | Finding | Fix Applied | Files Changed |
|---|---|---|---|
| **Orientation (`AND-H01`)** | `ProjectSettings.asset:11` was `defaultScreenOrientation: 1` (`PortraitUpsideDown`), `defaultScreenWidth/Height` & `androidDefaultWindowWidth/Height` were `1080×1920`, Portrait autorotate only. | Set `defaultScreenOrientation: 3` (`LandscapeLeft`), `1920×1080`, `allowedAutorotateToLandscapeLeft: 1` only, `androidDefaultWindowWidth/Height: 1920×1080`. | `ProjectSettings/ProjectSettings.asset` |
| **Android Manifest (`AND-H01`, `AND-M03`)** | `android:screenOrientation="portrait"` locked Android portrait; stale comment claimed `UnityPlayerGameActivity` while `androidApplicationEntry: 1` is `UnityPlayerActivity`. | Set `android:screenOrientation="landscape"`; corrected activity comment to `UnityPlayerActivity`. | `Assets/Plugins/Android/AndroidManifest.xml` |
| **Runtime Orientation & Duplicate Bootstrap (`AND-L01`)** | `BootstrapLoader.EnforceLandscapeOrientation()` set `ScreenOrientation.Portrait`; no `_instance`/`_transitionStarted` guard prevented duplicate `BootstrapLoader` launches or empty scene-name loads. | Enforced `ScreenOrientation.LandscapeLeft` (`autorotateToLandscapeLeft = true` only); added `_instance` singleton guard, `_transitionStarted` guard, `SubsystemRegistration` static reset, and empty `_mainMenuScene` check. | `Assets/_Project/Scripts/Core/BootstrapLoader.cs` |
| **Design Constants & Editor Tooling (`UI-L01`)** | `VKingDesignSystem`, `VKChessTheme`, `VKChessUIBuilder`, `VKChessGameViewSetup`, and `VKChessUIValidator` were set to Portrait `1080×1920` (and `MainMenu.unity` CanvasScaler had `{x: 1080, y: 1920}`). | Updated all reference resolutions to **`1920×1080` Landscape** (`ScaleWithScreenSize`, `Match: 0.5`); updated `VKChessGameViewSetup` menu/constants to `Landscape 1920×1080`; updated `VKChessUIValidator` to assert landscape geometry and flag hardcoded `(1080, 1920)` panels. *(Only CanvasScaler `m_ReferenceResolution` was edited in `MainMenu.unity`; child UI layouts were NOT redesigned — deferred to Stage 3.)* | `VKingDesignSystem.cs`, `VKChessTheme.cs`, `VKChessUIBuilder.cs`, `VKChessGameViewSetup.cs`, `VKChessUIValidator.cs`, `MainMenu.unity` (1 line) |
| **Duplicate `BoardCatalog.cs` (`ARCH-C02`)** | Identical `ChessRealms.Board.BoardCatalog` existed in both `Assets/_Project/Config/Boards/` (`Assembly-CSharp`) and `Assets/_Project/Scripts/Board/` (`ChessRealms`). Zero asset GUID references found for either. | Deleted `Assets/_Project/Config/Boards/BoardCatalog.cs` and its `.meta`. Kept `Assets/_Project/Scripts/Board/BoardCatalog.cs`. | Deleted `Config/Boards/BoardCatalog.cs` (+ `.meta`) |
| **Scene GUIDs (`AND-C04` partial)** | `EditorBuildSettings.asset` held placeholder GUIDs `...0001`–`...0005` instead of actual `.unity.meta` GUIDs. | Replaced all 5 GUIDs with exact `.unity.meta` values (`Bootstrap`: `71405a94...`, `MainMenu`: `f73ad104...`, `GameplayOffline`: `4409ea60...`, `GameplayOnline`: `15116240...`, `BoardPreview`: `dfd96052...`). | `ProjectSettings/EditorBuildSettings.asset` |
| **Lifecycle & Singleton Stability (`ARCH-M01`, `ARCH-H03`, `ARCH-M11`)** | `GameManager`, `SceneController`, `ServiceLocator`, `Singleton<T>`, `FeatureFlags`, and `UnityMainThreadDispatcher` lacked `OnDestroy()` clears, `isQuitting` guards, and/or `SubsystemRegistration` resets. `UnityMainThreadDispatcher` could call `new GameObject()` on a background thread. `SceneController` hid loading screen *before* `allowSceneActivation = true` and lacked `_isLoading` guards on reload/unload. | Added `OnDestroy()` + `SubsystemRegistration` resets; added `_isQuitting` guard to `Singleton<T>`; switched `UnityMainThreadDispatcher` to `[RuntimeInitializeOnLoadMethod(BeforeSceneLoad)]` main-thread creation with static `_queue`; moved `HideLoadingScreen()` after `op.isDone` and guarded `ReloadCurrentScene`/`UnloadScene`; removed redundant `using ChessRealms.Utils;` in `CoroutineRunner.cs`. | `GameManager.cs`, `SceneController.cs`, `ServiceLocator.cs`, `Singleton.cs`, `UnityMainThreadDispatcher.cs`, `CoroutineRunner.cs`, `FeatureFlags.cs` |
| **Config Defaults & Mojibake (`ARCH-L01`, `ARCH-L02`)** | `GameConfig.cs` defaulted to `0.1.0` / build `1` (vs `ProjectSettings` `0.3.0` / `12`) with mojibake tooltips; `FeatureFlags.cs` doc cited wrong folder (`Config/` instead of `Resources/`). | Aligned `GameConfig.cs` defaults (`0.3.0` / `12`) and fixed UTF-8 dashes; updated `FeatureFlags.cs` doc path to `Assets/_Project/Resources/FeatureFlags.asset`. | `GameConfig.cs`, `FeatureFlags.cs` |

### Audited & Intentionally Left Unchanged (Out of Stage 1 Scope / Risky to Alter Without Editor)
- **Assembly definitions (`5/5` valid JSON):** `ChessRealms`, `VKing.UI`, `VKing.Editor.UIBuilder`, `ChessRealms.Tests.EditMode`, `ChessRealms.Tests.PlayMode`. No unguarded `UnityEditor.*` references exist in runtime scripts (`ProxyPieceBuilder.cs` and `GameManager.cs` properly use `#if UNITY_EDITOR`). `NotificationService.cs` does not yet call `Unity.Notifications.*` APIs, so no unused asmdef refs were added.
- **`SceneName` enum (`Marketplace`, `Profile`, `Settings`):** Retained to avoid breaking external references; those 3 `.unity` scenes do not exist yet (address when building scenes in Stage 3).
- **`UnityMainThreadDispatcher` namespace (`ChessRealms.AI`):** Retained to avoid breaking callers in Stage 1.
- **`GameConfig.asset` placeholder backend URLs/key (`AND-C01`), `AdConfig.asset` test IDs (`AND-C02`), empty keystore (`AND-C03`), empty gameplay scenes (`AND-C04`), missing 3D/audio/config `.asset` files:** Explicitly preserved for Stages 3–5 (never invent production credentials).
- **UI child transforms inside `MainMenu.unity`:** Not redesigned in Stage 1 (only CanvasScaler `m_ReferenceResolution` updated to `1920×1080`). Note: `Splash_Backdrop.png` (`1920×1080`) and `SplashScreenAnimator.ParticleDrift()` now match the landscape target cleanly again!
- **Pre-existing dirty file:** `M Assets/_Project/Scenes/MainMenu.unity` already had uncommitted modifications before our session; only line 19176 (`m_ReferenceResolution`) was edited.

---

## 3. Exact Validation Executed & Results

### Static Checks — **16/16 PASS, 0 FAIL**
Command: PowerShell consistency validator verifying `ProjectSettings.asset`, `AndroidManifest.xml`, `BootstrapLoader.cs`, `VKingDesignSystem.cs`, `VKChessTheme.cs`, `VKChessGameViewSetup.cs`, `MainMenu.unity`, `EditorBuildSettings.asset`, `BoardCatalog.cs`, all 5 `.asmdef` files, and runtime `UnityEditor.*` guards.
- `PS defaultScreenOrientation=3 (LandscapeLeft)`: **PASS**
- `PS defaultScreenWidth=1920 Height=1080`: **PASS**
- `PS autorotate LandscapeLeft only`: **PASS**
- `PS androidDefaultWindow=1920x1080`: **PASS**
- `AndroidManifest screenOrientation=landscape`: **PASS**
- `AndroidManifest comment UnityPlayerActivity`: **PASS**
- `BootstrapLoader ScreenOrientation.LandscapeLeft`: **PASS**
- `VKingDesignSystem Ref=1920x1080`: **PASS**
- `VKChessTheme Ref=1920x1080`: **PASS**
- `VKChessGameViewSetup 1920x1080 Landscape`: **PASS**
- `MainMenu CanvasScaler ScaleWithScreenSize 1920x1080 0.5`: **PASS**
- `EditorBuildSettings 5/5 real scene GUIDs match`: **PASS**
- `Single BoardCatalog.cs only (count=1)`: **PASS**
- `Duplicate BoardCatalog.cs.meta removed`: **PASS**
- `All asmdef files valid JSON (count=5)`: **PASS**
- `No unguarded UnityEditor.* in runtime scripts (hits=)`: **PASS**
- **Duplicate C# top-level type scan:** Only remaining match is local/nested enum `Tab` inside `BoardShopScreen.cs` & `LeaderboardScreen.cs` (no collision). `BoardCatalog` duplicate eliminated.

### Unity Compilation, EditMode Tests & Android Build Status
- **Unity Compilation & EditMode Tests:** **`UNVERIFIED`** (`UNITY_LOCKFILE=True` — `E:\User V\Projects\Vk_Chess\Temp\UnityLockfile` exists because the project is open/locked in Unity Editor; batchmode exits `1` immediately, and `dotnet build --no-restore` fails with `NETSDK1004` on un-restored Unity `.csproj`).
- **Android Build:** **Not executed** (blocked on Stage 3–5 empty gameplay scenes, missing SDKs/assets, placeholder `GameConfig.asset`, and empty keystore).

---

## 4. Remaining Risks & Manual Editor / Android Checks

1. **Landscape UI Layout Re-generation (Stage 3):** Because existing screen child positions in `MainMenu.unity` were previously generated for `1080×1920` Portrait while the CanvasScaler is now `1920×1080` Landscape, screens will appear misaligned until Stage 3 re-lays out / regenerates all screens for `1920×1080` Landscape (`VKChessUIValidator` will correctly flag portrait dimensions until then).
2. **Manual Unity Editor Verification Required:**
   - Focus/refresh Unity 6.3 LTS Editor to confirm **zero compile errors** across `ChessRealms`, `VKing.UI`, `VKing.Editor.UIBuilder`, and `ChessRealms.Tests.EditMode` (including the `InventoryService.cs` fix and all Stage 1 files).
   - Run **Unity Test Runner → EditMode → `Phase11_MarketplaceTests`** (incl. `InventoryService_EquipTrial_DoesNotPromoteToOwned`).
   - Open **File → Build Profiles / Build Settings** and confirm all 5 scenes load with valid references and GUIDs.
   - Verify **GraphicsSettings** URP Pipeline Asset assignment inside Editor (`AND-M02`).
   - Check Game View auto-switches to **Landscape `1920×1080`** (`Tools → VK Chess → Set Game View Landscape 1920×1080`).
3. **Android Device Check (once scenes are playable):** Confirm app launches locked in Landscape Left on Android API 29–35, including notched cutouts and predictive back behavior.
4. **Still Pending (Stages 2–5):** Missing `FeatureFlags.asset` / `AnimationSettings.asset` / `PieceRegistry.asset` / `BoardCatalog.asset`; empty `GameplayOffline`/`GameplayOnline`/`BoardPreview` scenes; `VigMateBrandingSetup.cs` naming conflict; `GameConfig.asset` placeholders; chess rules (`GAME-C01..C05`), UI wiring (`UI-C01..C03`), real Auth/AdMob/Play Billing/Stockfish/keystore.

---

## 5. Next Stage (Awaiting Approval)

**Do NOT begin Stage 2 automatically.** Once Unity Editor confirms clean compilation and `Phase11_MarketplaceTests` passes, approve **Stage 2 — Core Chess Gameplay, Rules Engine & AI** (`GAME-C02`, `GAME-C03`, `GAME-C04`, `GAME-H03`, `GAME-H05`, `GAME-H08`, `GAME-M01`–`M05`, `TST-M01` perft depth 3–4).
