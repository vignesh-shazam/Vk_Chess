# VKing Chess — Complete Existing Codebase Audit

**Project Root:** `E:\User V\Projects\Vk_Chess`  
**Unity Version:** `6000.3.29f1` (`ProjectSettings/ProjectVersion.txt`)  
**Audit Date:** 2026-12-28  
**Audit Mode:** Strictly **READ-ONLY** (no source, scene, prefab, SQL, or config files modified; no `.env`, `.env.local`, or keystore secrets read; no live/production systems contacted)

---

## Companion Audit Reports

1. [VKING_COMPLETE_CODEBASE_AUDIT.md](file:///e:/User%20V/Projects/Vk_Chess/Docs/CodeAudit/VKING_COMPLETE_CODEBASE_AUDIT.md) — Master summary, Phase 1 (Structure), Phase 2 (Unity Architecture & C# Runtime: `ARCH-*`), Final Summary
2. [VKING_UI_UX_TECHNICAL_AUDIT.md](file:///e:/User%20V/Projects/Vk_Chess/Docs/CodeAudit/VKING_UI_UX_TECHNICAL_AUDIT.md) — Phase 3 (UI/UX Technical Audit, 30-screen inventory, `UI-*`)
3. [VKING_GAMEPLAY_AND_BACKEND_AUDIT.md](file:///e:/User%20V/Projects/Vk_Chess/Docs/CodeAudit/VKING_GAMEPLAY_AND_BACKEND_AUDIT.md) — Phase 4 (Chess Gameplay & AI: `GAME-*`), Phase 5 (Auth, Backend & Security: `SEC-*`), Phase 6 (Ads, Billing & Monetization)
4. [VKING_ANDROID_RELEASE_READINESS_AUDIT.md](file:///e:/User%20V/Projects/Vk_Chess/Docs/CodeAudit/VKING_ANDROID_RELEASE_READINESS_AUDIT.md) — Phase 7 (Android & Build Readiness: `AND-*`), Phase 8 (Testing & Quality: `TST-*`)
5. [VKING_CODE_AUDIT_FIX_ROADMAP.md](file:///e:/User%20V/Projects/Vk_Chess/Docs/CodeAudit/VKING_CODE_AUDIT_FIX_ROADMAP.md) — Prioritized remediation roadmap, dependency graph, release gates

---

## Executive Rollup & Final Summary

> [!CAUTION]
> **Critical Architectural Contradiction — Landscape vs. Portrait:**  
> This audit brief specifies an **Android landscape** target. However, the current codebase is configured for **Portrait `1080×1920`** (`VKingDesignSystem.cs`, `VKChessTheme.cs`, `MainMenu.unity`, `AndroidManifest.xml:29`, `BootstrapLoader.cs:37`), while `ProjectSettings.asset:11` holds `defaultScreenOrientation: 1` (`PortraitUpsideDown`), `Splash_Backdrop.png` is `1920×1080` landscape, `SplashScreenAnimator.ParticleDrift()` uses landscape bounds, and multiple comments/method names still say landscape. Lock the target orientation explicitly before executing UI or scene fixes.

### Overall Status Dashboard

| Dimension | Status | Evidence Summary |
|---|---|---|
| **Overall Project Health** | **Red — Prototype / Pre-Alpha** | Well-organized architecture and strong intent in chess engine & SQL hardening, but end-to-end flows are blocked by missing SDKs/binaries, unwired UI/scenes, placeholder configs, and critical security gaps. |
| **Unity Build Status** | **Not Executed (Blocked in Audit)** | Unity batchmode/Editor not invoked (audit is read-only). Release builds are confirmed blocked by empty keystore (`AND-C03`), placeholder `GameConfig.asset` (`AND-C01`), fake `EditorBuildSettings` GUIDs (`AND-C04`), and duplicate `BoardCatalog.cs` (`ARCH-C02`). |
| **Android Runtime Status** | **Unverified / Not Ready** | No APK/AAB build or physical device run executed. Confirmed blockers: empty gameplay scenes, 0 persistent UI button listeners, 4 NRE crashes on screen open, missing safe-area handling, non-square unresized launcher icons. |
| **Backend Integration Status** | **Partially Integrated / Non-Production** | Real Supabase Auth/DB exists in `MatchService` and `AdminDashboard`, but Unity client auth/profile/remote-config/inventory are 100% stubbed; `chess.js` & `googleapis` are missing from `MatchService` `package.json`/lockfile; `RoomManager` & `eloCalculator` are dead/unwired. |
| **Security Status** | **Critical Risks Confirmed** | `/dashboard/*` pages bypass `is_admin` while using `SUPABASE_SERVICE_ROLE_KEY` (`SEC-C01`); non-prod billing accepts `stub-*`/`mock-*` tokens for real coin credits (`SEC-C03`); `chess.js` missing → accept-all moves (`SEC-C02`); non-HttpOnly cookie + GET CSRF routes (`SEC-H01`); RLS bypass on `ad_counts_today` (`SEC-H02`); `TrialActive→Owned` escalation in both C# (`ARCH-C01`) and SQL (`SEC-H03`). |
| **UI/UX Readiness** | **Visual Prototype Only** | 48 PNGs & 27 built screens in `MainMenu.unity`, but **0 persistent button listeners** across 112 Buttons, 24/27 screens have `{fileID: 0}` field refs, 4 screens crash on open, 0 `ScrollRect`s, 0 `Screen.safeArea` handling, and `Onboarding1/2/3` are missing. |
| **Monetization Readiness** | **Not Ready (Stubbed / Unsafe)** | No AdMob SDK, no SSV endpoint, test IDs hardcoded, `GooglePlayBillingProvider` is 100% `TODO` stubs, `googleapis` missing, `CoinWallet`/`DailyRewardService` are plaintext `PlayerPrefs`, `RewardedAdService` never credits `VirtualCoins`. |
| **Release Readiness** | **NO-GO** | Must NOT ship to Google Play Closed Testing or Production until P0/P1 security, core gameplay, UI wiring, SDK, asset, and signing blockers are resolved and verified on device. |

### Issue Counts by Severity (Deduplicated Across All 5 Reports)

| Domain | Critical | High | Medium | Low | Total | Confirmed | Potential |
|---|---:|---:|---:|---:|---:|---:|---:|
| Architecture & C# Runtime (`ARCH-*`) | 2 | 11 | 15 | 8 | **36** | 35 | 1 (`ARCH-M02`) |
| UI/UX Technical (`UI-*`) | 3 | 9 | 8 | 3 | **23** | 21 | 2 (`UI-L02`, `UI-L03`) |
| Chess Gameplay & AI (`GAME-*`) | 5 | 8 | 6 | 3 | **22** | 22 | 0 |
| Auth, Backend, Security & Monetization (`SEC-*`) | 3 | 6 | 6 | 3 | **18** | 18 | 0 |
| Android Build & Testing (`AND-*`, `TST-*`) | 4 | 4 | 4 | 2 | **14** | 14 | 0 |
| **TOTAL** | **17** | **38** | **39** | **19** | **113** | **110** | **3** |

*(Note: Zero double-counting across reports. Where issues span boundaries — e.g. missing `chess.js` in `MatchService` or `GameResultScreen` event timing — each issue is assigned one canonical ID.)*

### Unverified Areas (9)

1. **Unity Editor / batchmode compilation & EditMode test execution** (19 EditMode `.cs` test files exist; not executed in this read-only audit).
2. **PlayMode & Android device runtime behavior** (0 PlayMode test files; no APK/AAB built or installed).
3. **Live Supabase staging/production DB schema, grants & RLS state** (no DB connection made; drift suspected between `003`–`013` and `security_rls_pgtap.sql` expecting `42501`).
4. **Live `MatchService` & `AdminDashboard` deployments** (unknown `NODE_ENV`, runtime-installed packages outside lockfile, reverse-proxy headers, CORS).
5. **Unity Editor `GraphicsSettings` URP asset assignment** (`m_CustomRenderPipeline: {fileID: 0}` in YAML; verify inside Unity Editor).
6. **Merged Android manifest / Gradle output** (no Gradle build executed; verify once AdMob & Billing SDKs are integrated).
7. **`MainMenu.unity` exhaustive missing-script GUID scan** (2.23 MB / 80,348 lines; inspected Canvas/Scaler/Button/SerializeField wiring, not every internal transform).
8. **`StockfishBridge` runtime behavior against a real binary** (no Stockfish binaries present in repository).
9. **Next.js `14.2.29` & npm dependency CVE status** (offline audit — run `npm audit` / check advisories before release).

### Top 10 Prioritized Fixes

1. **`SEC-C01` + `SEC-H01` + `SEC-H05`** — Enforce `is_admin` on all `/dashboard/*` Server Components, move `admin-token` to `HttpOnly; Secure; SameSite=Strict`, convert `GET` mutation routes to `POST` with CSRF checks, block HTTP 500 login redirect, allowlist `app_config` keys.
2. **`SEC-C02` + `SEC-C03` + `SEC-H04`** — Install & lock `chess.js` and `googleapis` in `Backend/MatchService`; fail fast in production; remove silent accept-all moves and `stub-*`/`mock-*` coin minting bypass; fix `product_id` mismatch & atomic non-consumable fulfillment + server acknowledge/consume + RTDN.
3. **`ARCH-C01` + `SEC-H02` + `SEC-H03`** — Block `TrialActive → Owned` escalation in both `InventoryService.cs` and SQL trigger `012`; add `WITH (security_invoker = true)` to `ad_counts_today` view; fix `fulfill_coin_purchase` revocation/conflict handling.
4. **Orientation Lock + `AND-H01` + `UI-H01` + `UI-H02` + `UI-H03`** — Decide definitively between Portrait (`1080×1920`) vs Landscape (`1920×1080`); align `ProjectSettings`, `AndroidManifest.xml`, `BootstrapLoader`, `Splash_Backdrop.png`, `SplashScreenAnimator`, and add `Screen.safeArea` + responsive aspect-ratio scaling.
5. **`UI-C01` + `UI-C02` + `UI-C03` + `UI-H06`** — Wire all persistent screen buttons/fields (incl. `HomeModeCarousel` & `Header.BackButton`), fix 4 NRE crashes on screen open, fix `ModalBlocker`/`ConfirmModal` sorting & `VKingButton` type mismatch.
6. **`GAME-C02` + `GAME-C03` + `GAME-C04` + `GAME-C05`** — Fix offline special moves (castling/EP/promotion), Pass-and-Play Black lockout, threefold repetition (3 bugs), double `SquareSelectedEvent` listener in Online/PrivateRoom, and wire/clean `RoomManager` & `ScheduledLobby`.
7. **`AND-C04` + `ARCH-C02`** — Delete duplicate `Assets/_Project/Config/Boards/BoardCatalog.cs`; fix `EditorBuildSettings.asset` GUIDs; build out `GameplayOffline`, `GameplayOnline`, `BoardPreview`, and wire `Bootstrap.unity` + missing `.asset` SOs & 3D/audio art.
8. **`SEC-H06` + `AND-C01` + `AND-C02`** — Replace `PLACEHOLDER` `GameConfig.asset` values; integrate real Google Sign-In + Supabase Auth (`AuthService.cs`), Google Play Billing (`UnityEngine.Purchasing`), AdMob SDK + SSV + UMP consent; move economy/daily/ad rewards to server authority.
9. **`GAME-C01` + `GAME-H04` + `GAME-H05`** — Bundle compliant Stockfish ARM64 (`lib*.so`/JNI for Android API 29+ W^X) or upgrade `FallbackChessAI` to a genuine difficulty-scaled alpha-beta engine operating on isolated state.
10. **`AND-C03` + `AND-H02` + `TST-H01`** — Configure release keystore, fix launcher icons (square + Adaptive + Round), unify `VKing` vs `VigMate` branding, fix `verifyPurchase.test.js` Jest compatibility, and replace mocked/self-referential QA tests with real EditMode/PlayMode/staging tests.

### Recommended Development Sequence

1. **Stage 0 (Security Hotfix — Now):** Fix `SEC-C01`, `SEC-C02`, `SEC-C03`, `SEC-H01`–`H05`, `ARCH-C01`, `ARCH-C02`.
2. **Stage 1 (Orientation & Architecture Foundation):** Lock Portrait vs Landscape; fix `EditorBuildSettings`, `Bootstrap.unity`, singletons, `PieceSpawner`/`AnimationSystem`, `PieceMoveAnimator`, `UnityMainThreadDispatcher`, `BoardController`.
3. **Stage 2 (Core Chess Gameplay & AI):** Fix `GAME-C02`–`C04`, `GAME-H03`, `GAME-H05`, `GAME-M01`–`M05`, `GAME-H08`; write perft depth 3–4 + threefold + controller unit tests.
4. **Stage 3 (UI Wiring & Responsive Shell):** Wire all screens/modals/ScrollRects/safe area; build gameplay scenes; fix mojibake & dummy data.
5. **Stage 4 (Real Auth, Multiplayer & Server Economy):** Real Google Sign-In/Supabase client, `MatchSession` fixes, Private Room wiring, server-authoritative wallet/rewards.
6. **Stage 5 (Monetization, Art Assets, Android Release & QA):** Real AdMob + SSV + UMP, real Play Billing + RTDN, 3D/audio/icon assets, keystore, R8, PlayMode + staging + physical device QA.

### Features Safe to Continue Developing vs. Hold From Release

- **Safe to continue locally (after Stage 0 security fixes):** Pure chess engine logic & perft/rule tests (`Assets/_Project/Scripts/Chess/`), `FallbackChessAI` search improvements, 3D board/piece art pipeline, audio/VFX assets, AdminDashboard read-only UI replacements (once `SEC-C01` is fixed), UI layout/mockups (once orientation is locked), documentation cleanup.
- **Do NOT release to users/testers until fixed:** Online matchmaking (`SEC-C02`, `GAME-C05`, `GAME-H07`), Private Rooms & Scheduled Matches (`GAME-C05`), AdminDashboard (`SEC-C01`, `SEC-H01`, `SEC-H05`), In-App Purchases / Coin Shop (`SEC-C03`, `SEC-H04`, `SEC-H06`), Rewarded Ads & Daily/Post-Match Coin Rewards (`SEC-H06`, `AND-C02`, `ARCH-C01`), Offline Gameplay APK (`GAME-C02`, `GAME-C03`, `AND-C04`, `UI-C01`), Google Sign-In / Accounts (`SEC-H06`, `AND-C01`).

---

## Safe Non-Mutating Checks Executed During This Audit

| Command / Check | Scope | Result |
|---|---|---|
| `node --check` on all `.js` in `Backend/MatchService/{src,test}` and `Backend/Tests/Staging/staging.integration.test.mjs` | Syntax check | **PASS** (`CHECK_DONE=0`) |
| `npx tsc --noEmit` in `Backend/AdminDashboard` | TypeScript check | **PASS** (`ADMIN_TSC_EXIT=0`) |
| `node Backend/MatchService/test/verifyPurchase.test.js` | Mocked billing unit script | **PASS** (12/12 mock assertions; logged `googleapis not installed — verification in stub mode (non-production only)`) |
| `npm test -- --no-cache` in `Backend/MatchService` | Jest suite | **FAIL (exit 1)** — `eloCalculator.test.js` 16/16 PASS; `verifyPurchase.test.js` failed Jest discovery (`Your test suite must contain at least one test` + post-teardown log errors) |
| `git status --short` | Working tree cleanliness | Pre-existing uncommitted modification: `M Assets/_Project/Scenes/MainMenu.unity` (not modified by audit) |

---

## Phase 1 — Project Structure & Architecture Overview

### Repository Inventory (Generated folders excluded)

| Area | Count / Contents | Notes |
|---|---|---|
| `Assets/_Project/Scripts/` | **115** `.cs` files (`ChessRealms.asmdef`) | Core gameplay, services, networking, ads, purchases, auth, economy, social, performance |
| `Assets/VKing/Scripts/` | **38** `.cs` files (`VKing.UI.asmdef`) | 25 screen scripts, 6 components, 3 navigation, 1 design system (references `ChessRealms`) |
| `Assets/Editor/` | **17** `.cs` files (`VKChessUIBuilder.asmdef` + `Assembly-CSharp-Editor`) | UI builder/generator/validator, `BuildScript`, `ReleasePipeline`, `VigMateBrandingSetup`, `VKChessGameViewSetup`, `PieceImportValidator` |
| `Assets/_Project/Tests/` | **19** `.cs` files (19 EditMode, **0** PlayMode) | `Phase01`–`Phase16` (two `Phase12` files) + `QA_ChessRulesE2E` + `QA_SecurityMonetization` |
| `Assets/_Project/Config/` | 1 `.cs` (`BoardCatalog.cs` — duplicate!), `AdConfig.asset` | **Duplicate script outside `.asmdef`** (`ARCH-C02`) |
| `Assets/_Project/Resources/` | `GameConfig.asset` | Contains `PLACEHOLDER` URLs/key (`AND-C01`) |
| `Assets/_Project/Scenes/` | 5 `.unity` files | `Bootstrap`, `MainMenu` (2.23 MB), plus 3 empty 22-line stubs (`GameplayOffline`, `GameplayOnline`, `BoardPreview`) |
| `Assets/VKing/Art/` | 48 PNGs | 47 generated UI PNGs + `Splash_Backdrop.png` (`1920×1080`, 2.62 MB) |
| `Assets/_Project/Art/` | Branding only (`VigMate_*` + 5 unresized `ic_launcher.png`) | All 3D/audio/shader/VFX/font/sprite folders are `.gitkeep`-only or empty |
| `Assets/Plugins/` | `AndroidManifest.xml`, empty `Stockfish/` folders | No native SDKs (`GoogleMobileAds`, Google Sign-In, Stockfish `.so`, EDM4U absent) |
| `Backend/MatchService/` | Node.js `ws` + HTTP server (`src/`, `test/`) | Missing `chess.js` & `googleapis`; dead `roomManager`/`roomSession`/`eloCalculator` |
| `Backend/AdminDashboard/` | Next.js `14.2.29` app (`src/app/`, `src/lib/`, `src/middleware.ts`) | 3 API routes, 12 dashboard pages (5 pure mock UI) |
| `Backend/SupabaseSchema/` | `SETUP_RUN_THIS_IN_SUPABASE.sql`, `003`–`014`, `tests/security_rls_pgtap.sql` | Staging-only `014` trigger present |
| `Backend/Tests/Staging/` | `staging.integration.test.mjs` | 7 live HTTP integration scenarios (not run in this audit) |
| `Tools/Scripts/` | 5 PowerShell build/install/monitor scripts | — |
| `Docs/` | Architecture, Build, Phases `01`–`17`, QA, Release, Security | Multiple stale/contradictory docs (see Android audit) |

### Assembly Definitions (5)

| `.asmdef` | Assembly | Platform | References / Notes |
|---|---|---|---|
| `Assets/_Project/Scripts/ChessRealms.asmdef` | `ChessRealms` | All | References TMP, InputSystem, Addressables, ResourceManager, Cinemachine, URP, Core. **Missing** `Unity.Notifications.Android`/`iOS`. Contains `MockAdProvider`, `MockAuthService`, `MockPurchaseProvider` in shipping assembly (`ARCH-L08`). |
| `Assets/VKing/VKing.UI.asmdef` | `VKing.UI` | All | References `ChessRealms`, TMP. Clean one-way dependency. |
| `Assets/Editor/VKChessUIBuilder/VKChessUIBuilder.asmdef` | `VKing.Editor.UIBuilder` | Editor | References `VKing.UI`, TMP. Clean Editor isolation. |
| `Assets/_Project/Tests/EditMode/ChessRealms.Tests.EditMode.asmdef` | `ChessRealms.Tests.EditMode` | Editor | References `ChessRealms` only (cannot test `VKing.UI`). |
| `Assets/_Project/Tests/PlayMode/ChessRealms.Tests.PlayMode.asmdef` | `ChessRealms.Tests.PlayMode` | All | **0 test `.cs` files.** |

**Editor-only API scan:** No unguarded `using UnityEditor` or `UnityEditor.*` calls exist in runtime code (`ProxyPieceBuilder.cs:33-34,68` and `GameManager.cs:66` are properly wrapped in `#if UNITY_EDITOR`).

### High-Level Dependency Graph

```mermaid
flowchart LR
    VKingUI["VKing.UI (Assets/VKing)"] --> ChessRealms["ChessRealms (Assets/_Project/Scripts)"]
    UIBuilder["VKing.Editor.UIBuilder (Editor)"] --> VKingUI
    EditTests["ChessRealms.Tests.EditMode"] --> ChessRealms
    ChessRealms -->|"HTTP/WS (stubbed/partial)"| MatchSvc["Backend/MatchService (Node ws+http)"]
    ChessRealms -->|"Supabase Auth/DB (stubbed)"| Supabase["Supabase Postgres + RLS"]
    MatchSvc --> Supabase
    Admin["Backend/AdminDashboard (Next.js 14)"] --> Supabase
```

### Main Entry Points
- **Unity Startup:** `Bootstrap.unity` → `BootstrapLoader.cs` → loads `MainMenu.unity` (`0.1s` delay).
- **UI Shell:** `MainMenu.unity` → `ScreenNavigator` → `SplashScreen` → `HomeScreen`.
- **MatchService:** `Backend/MatchService/src/index.js` (HTTP `GET /health`, `POST /billing/verify`, `POST /verify-purchase` + WebSocket matchmaking).
- **AdminDashboard:** `Backend/AdminDashboard/src/middleware.ts` → `/login` → `/dashboard/*` and `/api/admin/*`.

---

## Phase 2 — Unity Architecture & C# Runtime Issues (`ARCH-*`)

### Critical Issues

#### `ARCH-C01` — Equipping a 1-hour ad trial permanently converts it to paid ownership
- **Severity:** Critical | **Status:** Confirmed
- **Module:** Marketplace / Inventory
- **File path:** `Assets/_Project/Scripts/Marketplace/InventoryService.cs:101-108`; `Assets/_Project/Scripts/Data/Inventory/InventoryData.cs:43`
- **Relevant class/method:** `InventoryService.EquipAsync`, `InventoryItem.IsOwned`
- **Description:** `EquipAsync` overwrites `State = OwnershipState.Equipped` (and demotes the previous equipped item to `OwnershipState.Owned`). `InventoryItem.IsOwned` evaluates `State == Owned || State == Equipped`, permanently erasing trial state and expiry.
- **Actual evidence:** `if (current != null && current.State == OwnershipState.Equipped) current.State = OwnershipState.Owned;` and `target.State = OwnershipState.Equipped;` (`InventoryService.cs:101-108`); `public bool IsOwned => State == OwnershipState.Owned || State == OwnershipState.Equipped;` (`InventoryData.cs:43`).
- **Impact:** Any player can unlock paid boards permanently via a single 1-hour ad trial.
- **Reproduction/validation:** Grant 1s trial on `"board_royal_gold"` → `EquipAsync("board_royal_gold")` → `EquipAsync("classic_wood")` → `IsOwned` returns `true` forever.
- **Recommended fix:** Separate `bool IsEquipped` (or `EquippedItemId`) from `OwnershipState` (`Locked`, `TrialActive`, `Owned`). Never promote `TrialActive` to `Owned`.
- **Dependencies/risks:** Update UI/serialization migration for cached `InventoryData`; pair with SQL fix `SEC-H03`.
- **Runtime validation required:** Yes (EditMode + PlayMode).

#### `ARCH-C02` — Duplicate `BoardCatalog.cs` compiled into two different assemblies
- **Severity:** Critical | **Status:** Confirmed
- **Module:** Board / Assembly Structure
- **File path:** `Assets/_Project/Config/Boards/BoardCatalog.cs` (GUID `59d7c72384a7fc244abec3b4afb753d6`, `Assembly-CSharp`) and `Assets/_Project/Scripts/Board/BoardCatalog.cs` (GUID `3ebbeefb5cfcb674f99f06d0f2d56c7e`, `ChessRealms`)
- **Relevant class/method:** `ChessRealms.Board.BoardCatalog`
- **Description:** Byte-identical copies (SHA-256 `BDDDB5FCE147D4A57392EA8A76137DCFA2C4E6E47BB85BCA2435220FC3CA9E3A`) exist in two assemblies.
- **Actual evidence:** Neither GUID is currently referenced by any `.asset`/`.prefab`/`.unity` file; `ChessRealms.asmdef` has `autoReferenced: true`.
- **Impact:** `CS0436` ambiguity warnings/errors, duplicate `CreateAssetMenu` entries, and risk of binding `BoardCatalog.asset` to the wrong script GUID.
- **Reproduction/validation:** Reference `ChessRealms.Board.BoardCatalog` from any Editor script or open Create menu in Unity.
- **Recommended fix:** Delete `Assets/_Project/Config/Boards/BoardCatalog.cs` and its `.meta`; keep only `Assets/_Project/Scripts/Board/BoardCatalog.cs`.
- **Dependencies/risks:** Low (zero current references).
- **Runtime validation required:** No (Unity compile check).

### High Issues

#### `ARCH-H01` — `PieceSpawner` ↔ `AnimationSystem` `EventBus` ordering race & missing promotion swap
- **Severity:** High | **Status:** Confirmed | **Module:** Animation / Characters
- **File path:** `Assets/_Project/Scripts/Animation/AnimationSystem.cs:130-145,197-201,225-228`; `Assets/_Project/Scripts/Characters/PieceSpawner.cs:127-166`; `Assets/_Project/Scripts/Animation/PromotionAnimationHandler.cs:37-76`
- **Relevant class/method:** `AnimationSystem.OnPieceMove`, `OnPromotionRequested`; `PieceSpawner.OnPieceMove`
- **Description:** Both subscribe to `PieceMoveEvent` in `OnEnable()` with undefined order. If `PieceSpawner` runs first, `isCaptureMove` evaluates `true` for quiet moves; if `AnimationSystem` runs first, `KnightArcMultiplier` reads the captured piece's type. `PieceSpawner` also never swaps pawn prefabs on promotion, and `PromotionStart` fires twice.
- **Actual evidence:** `isCaptureMove: !move.IsEnPassant && _spawner?.GetPieceObject(move.To) != null` (`AnimationSystem.cs:131`); `var go = _spawner?.GetPieceObject(to);` (`:225`); duplicate `PromotionRequestedEvent` handlers (`AnimationSystem.cs:197`, `PromotionAnimationHandler.cs:37`).
- **Impact:** Wrong capture/knight animations, promoted pawns visually stay pawns forever, double promotion trigger.
- **Reproduction/validation:** Execute quiet knight move, capture, and pawn promotion in PlayMode.
- **Recommended fix:** Coordinate spawner→animator in deterministic order; carry `PieceType`/`IsCapture` in `PieceMoveEvent`; swap promoted prefab in `PieceSpawner`; consolidate `PromotionStart`.
- **Dependencies/risks:** Low–Medium (touches `AppEvents`).
- **Runtime validation required:** Yes (PlayMode).

#### `ARCH-H02` — `PieceMoveAnimator` runs coroutines on `DontDestroyOnLoad` `CoroutineRunner` without cleanup
- **Severity:** High | **Status:** Confirmed | **Module:** Animation
- **File path:** `Assets/_Project/Scripts/Animation/PieceMoveAnimator.cs:75-76,101-102,127-135,156,177,191`
- **Relevant class/method:** `PieceMoveAnimator.PlayMove`, `PlayCapture`, `StopActive`
- **Description:** Starts coroutines on persistent `CoroutineRunner` with no `OnDestroy()` calling `StopActive()`. Destroyed pieces throw `MissingReferenceException` every frame until animation ends.
- **Actual evidence:** `CoroutineRunner.Run(...)` calls; no `OnDestroy()`; `StopActive()` omits resetting `AnimParam.IsMoving = false`; `_animator != null` omits `.isActiveAndEnabled`.
- **Impact:** Per-frame `MissingReferenceException` on capture/reset/scene unload; stuck `IsMoving` animator state.
- **Reproduction/validation:** Destroy piece mid-move or unload gameplay scene during move animation.
- **Recommended fix:** Use `this.StartCoroutine(...)`, add `OnDestroy()` calling `StopActive()`, reset `IsMoving`, check `isActiveAndEnabled`.
- **Dependencies/risks:** Low.
- **Runtime validation required:** Yes (PlayMode).

#### `ARCH-H03` — `UnityMainThreadDispatcher` calls `new GameObject()` on background thread & wrong namespace
- **Severity:** High | **Status:** Confirmed | **Module:** Utils / Threading
- **File path:** `Assets/_Project/Scripts/Utils/UnityMainThreadDispatcher.cs:6,40-57`
- **Relevant class/method:** `UnityMainThreadDispatcher.RunAsync`, `EnsureExists`
- **Description:** Located in `Scripts/Utils/` but declared in `namespace ChessRealms.AI`. Calls `new GameObject("[MainThreadDispatcher]")` lazily when first invoked — crashes if called from a Stockfish/network background thread. `_instance` lacks lock/volatile and `OnDestroy()` clear.
- **Actual evidence:** Lines 42 and 55 (`EnsureExists` → `new GameObject`).
- **Impact:** `UnityException: ECall methods must be called from a single thread` on first background dispatch.
- **Reproduction/validation:** Call `RunAsync` from `Task.Run` in a fresh scene without the dispatcher GO.
- **Recommended fix:** Pre-create via `[RuntimeInitializeOnLoadMethod(BeforeSceneLoad)]`, make `_queue` static, clear `_instance` in `OnDestroy()`, move namespace to `ChessRealms.Utils`.
- **Dependencies/risks:** Update `using` directives in callers.
- **Runtime validation required:** Yes (PlayMode).

#### `ARCH-H04` — `RewardCenterController` has unguarded `async void` handlers & premature `Invoke`
- **Severity:** High | **Status:** Confirmed | **Module:** UI / Economy
- **File path:** `Assets/_Project/Scripts/UI/Screens/Rewards/RewardCenterController.cs:72-104,141,158`
- **Relevant class/method:** `OnClaimAdBonusPressed`, `OnWatchAdForCoinsPressed`, `ShowResult`
- **Description:** `async void` without `try/catch`, re-entrancy guard, or post-await `this == null` / `AdManager.Instance?.Daily` null checks; `Invoke(nameof(HideResult), 2.5f)` never cancelled; L141 hardcodes `"50 coins"`.
- **Actual evidence:** Lines 72–104 and 158.
- **Impact:** Double-taps start concurrent ads; closing panel mid-ad throws `MissingReferenceException`; unhandled async exceptions.
- **Reproduction/validation:** Rapidly double-tap reward button or disable panel while awaiting ad.
- **Recommended fix:** Wrap in `try/catch`, guard `_isBusy` and `this == null`, cancel prior `Invoke` in `ShowResult`/`OnDisable`, read reward amount from config.
- **Dependencies/risks:** Low.
- **Runtime validation required:** Yes (PlayMode).

#### `ARCH-H05` — `MarketplaceManager` holds destroyed scene refs, NREs, double apply & expired trial bypass
- **Severity:** High | **Status:** Confirmed | **Module:** Marketplace
- **File path:** `Assets/_Project/Scripts/Marketplace/MarketplaceManager.cs:31-32,53,76,110-124,130-142,164-178`
- **Relevant class/method:** `Awake`, `OnAuthReady`, `EquipBoardAsync`, `GrantAdTrial`, `GetOwnershipState`
- **Description:** `DontDestroyOnLoad` retains serialized scene `BoardThemeController`; `OnAuthReady` (`async void`) passes potentially null `Auth`; `EquipBoardAsync`/`GrantAdTrial` skip null checks and apply theme twice; `GetOwnershipState` ignores `item.IsTrialActive`.
- **Actual evidence:** Lines 32, 53, 110–124, 132–133, 140, 164, 176.
- **Impact:** Destroyed ref after scene change, NREs, expired trials reported usable (`CanUse == true`).
- **Reproduction/validation:** Switch scenes after `Awake`; expire a trial and call `GetOwnershipState`.
- **Recommended fix:** Rebind `BoardThemeController` per scene; add null guards; remove duplicate `ApplyEquippedTheme()`; return `Locked` when trial expired.
- **Dependencies/risks:** Low.
- **Runtime validation required:** Yes (PlayMode).

#### `ARCH-H06` — Previewing locked boards overwrites saved active theme & conflicting prefs keys
- **Severity:** High | **Status:** Confirmed | **Module:** Board / Marketplace
- **File path:** `Assets/_Project/Scripts/Board/BoardThemeController.cs:31,74-75,101`; `Assets/_Project/Scripts/Board/BoardPreviewController.cs:53-71`; `Assets/_Project/Scripts/Marketplace/MarketplacePreviewController.cs:119-192,223`
- **Relevant class/method:** `ApplyTheme`, `SwapEnvironment`, `ShowNext`, `ShowPrevious`, `ShowCurrent`, `OnPurchaseCompleted`
- **Description:** Preview calls invoke `ApplyTheme`, which always persists `"board_active_theme_id"` (conflicting with `InventoryService`'s `"equipped_board_id"`). `ShowNext`/`ShowPrevious` divide by `_catalog.Count` unguarded (`DivideByZeroException` if empty). `SwapEnvironment` ignores `anchor` parent/rotation.
- **Actual evidence:** `BoardThemeController.cs:74-75,101`; `BoardPreviewController.cs:53,59,70`; `MarketplacePreviewController.cs:170,223`.
- **Impact:** Previewing a locked board saves it as active; empty catalog crashes.
- **Reproduction/validation:** Open preview, scroll to locked theme, reload game.
- **Recommended fix:** Add `bool persist = true` to `ApplyTheme` (pass `false` for preview), unify prefs key, guard empty catalog, parent spawned environment under `anchor`.
- **Dependencies/risks:** Low.
- **Runtime validation required:** Yes (PlayMode).

#### `ARCH-H07` — `BoardController` missing null/bounds guards & `.material` instance leak
- **Severity:** High | **Status:** Confirmed | **Module:** Board
- **File path:** `Assets/_Project/Scripts/Board/BoardController.cs:140,160,167,185-213,225-241,254,269-282,308`
- **Relevant class/method:** `BuildBoard`, `SetFlipped`, `ApplyTheme`, `OnSquareSelected`, highlight helpers
- **Description:** `_squareViews[f,r]` dereferenced without null checks before `Initialize()`; `BuildBoard` destroys children before verifying `_squareViewPrefab != null`; `br.material = theme.BorderMaterial` leaks material instances; `destinations` unguarded.
- **Actual evidence:** Lines 140–308.
- **Impact:** NREs if events arrive early; GPU/material memory leak on theme swaps.
- **Reproduction/validation:** Swap board themes repeatedly or trigger `BoardThemeController` before `Initialize`.
- **Recommended fix:** Guard `_initialized` and `_squareViews[f,r] != null`, validate prefab before destroy, use `br.sharedMaterial`, guard `destinations`.
- **Dependencies/risks:** Low.
- **Runtime validation required:** Yes (PlayMode).

#### `ARCH-H08` — `LeaderboardService.LoadCache` UTC/local timezone TTL skew & dead `SaveCache`
- **Severity:** High | **Status:** Confirmed | **Module:** Competitive
- **File path:** `Assets/_Project/Scripts/Competitive/LeaderboardService.cs:47,59,94-114`
- **Relevant class/method:** `LoadCache`, `SaveCache`
- **Description:** `DateTime.TryParse` without `RoundtripKind` converts ISO UTC timestamps to Local time before subtracting from `DateTime.UtcNow`. In UTC+5:30, cache stays "fresh" ~5.5 hours extra. Cache hits never update `CurrentPage` or publish `LeaderboardFetchedEvent`; `SaveCache` call is commented out.
- **Actual evidence:** `if ((DateTime.UtcNow - fetched).TotalSeconds > CacheTtlSecs)` (`:103`); `SaveCache` commented at `:59`.
- **Impact:** Stale leaderboards skewed by device timezone; UI never notified on cache hit.
- **Reproduction/validation:** Run with device timezone UTC+5:30 and parse UTC ISO timestamp.
- **Recommended fix:** Use `CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind` + `.ToUniversalTime()`, update `CurrentPage`, publish event, re-enable/remove `SaveCache`.
- **Dependencies/risks:** Low.
- **Runtime validation required:** Yes (EditMode).

#### `ARCH-H09` — `NotificationService.HashInviteId` integer overflow & non-deterministic IDs
- **Severity:** High | **Status:** Confirmed | **Module:** Notifications
- **File path:** `Assets/_Project/Scripts/Notifications/NotificationService.cs:65,79,87,110,120,191-192`
- **Relevant class/method:** `HashInviteId`, `ScheduleMatchReminders`, `CancelMatchReminders`
- **Description:** `Math.Abs(inviteId.GetHashCode()) * 10 + slot` overflows `int` for ~90% of inputs, throws on `int.MinValue`, and uses non-deterministic `string.GetHashCode()`. Missing null guards; titles still say `"Chess Realms"`; platform APIs are stubs.
- **Actual evidence:** Lines 191–192.
- **Impact:** Broken notification cancellation across app restarts, collisions, potential `OverflowException`.
- **Reproduction/validation:** Pass string hashing negative/large values or restart app and cancel reminder.
- **Recommended fix:** Use deterministic FNV-1a masked `& 0x0FFFFFFF` before `* 10 + slot`; null-guard inputs; add `Unity.Notifications.*` asmdef refs; update branding to `VKing`.
- **Dependencies/risks:** Requires asmdef update when wiring real SDK.
- **Runtime validation required:** Yes (EditMode + Android).

#### `ARCH-H10` — `DrawCallOptimizer` static batching breaks board flip & cumulative LOD mutation
- **Severity:** High | **Status:** Confirmed | **Module:** Performance
- **File path:** `Assets/_Project/Scripts/Performance/DrawCallOptimizer.cs:48,74-76,114-115`
- **Relevant class/method:** `MarkBoardSquaresStatic`, `EnableGPUInstancingOnMaterials`, `ApplyLODDistances`
- **Description:** `StaticBatchingUtility.Combine(boardRoot.gameObject)` freezes squares, breaking `BoardController.SetFlipped()`. `mat.enableInstancing = true` mutates project material assets. `lods[i].screenRelativeTransitionHeight /= multiplier` compounds on every call.
- **Actual evidence:** Lines 48, 76, 114–115.
- **Impact:** Broken Black-perspective flip, dirty git material assets, corrupted LOD transitions after repeated quality changes.
- **Reproduction/validation:** Apply `Low` preset twice and flip board.
- **Recommended fix:** Do not static-batch movable squares (rotate board parent instead); author instancing in material assets; store original LOD heights before scaling.
- **Dependencies/risks:** Low.
- **Runtime validation required:** Yes (PlayMode).

#### `ARCH-H11` — `GraphicsSettingsController` mutates URP asset & conflicts `vSyncCount` vs `targetFrameRate`
- **Severity:** High | **Status:** Confirmed | **Module:** Performance
- **File path:** `Assets/_Project/Scripts/Performance/GraphicsSettingsController.cs:105-165`; `Assets/_Project/Scripts/Performance/WebGLCompatibilityManager.cs:78-85`
- **Relevant class/method:** `ApplyLow`, `ApplyMedium`, `ApplyHigh`, `SetURPRenderScale`
- **Description:** Sets `vSyncCount = 1` AND `targetFrameRate = 60` (Unity ignores `targetFrameRate` when `vSyncCount > 0`, draining battery at 90/120 Hz). Mutates `GraphicsSettings.defaultRenderPipeline.renderScale` directly on disk in Editor. `WebGLCompatibilityManager.Start()` races `GraphicsSettingsController.Start()`.
- **Actual evidence:** Lines 107, 125/133, 143/150, 158–165.
- **Impact:** Uncapped high-refresh frame rates, mutated URP asset in repo, WebGL race.
- **Reproduction/validation:** Toggle Low/Medium/High presets in Editor and check git diff on URP asset.
- **Recommended fix:** Set `vSyncCount = 0` when capping fps; swap dedicated per-tier URP assets instead of mutating default asset; sequence WebGL preset.
- **Dependencies/risks:** Requires creating per-tier URP assets.
- **Runtime validation required:** Yes (Android device profiling).

### Medium Issues (`ARCH-M01` – `ARCH-M15`)

| ID | Status | File & Method | Summary | Recommended Fix | Runtime Val |
|---|---|---|---|---|---|
| `ARCH-M01` | Confirmed | 10 singletons (`GameManager`, `SceneController`, `ServiceLocator`, `MarketplaceManager`, `GraphicsSettingsController`, `PerformanceDebugOverlay`, `PerformanceMonitor`, `RemoteConfigService`, `Singleton<T>`, `UnityMainThreadDispatcher`) | No `OnDestroy()` clearing `Instance` (only `LoadingOptimizer.cs:42-48` clears); `Singleton<T>` lacks `isQuitting` guard. | Clear `if (Instance == this) Instance = null;` in `OnDestroy()` and add `isQuitting` + `SubsystemRegistration` resets. | Yes |
| `ARCH-M02` | **Potential** | `BoardSquareView.cs:141`, `GameplayCamera.cs:163-211`, `PerformanceDebugOverlay.cs:41-48` | Legacy `OnMouseDown`/`Input.*` mixed with `Unity.InputSystem`; `OnMouseDown` ignores `IsPointerOverGameObject()`. Works while `activeInputHandler: 2`, breaks on `1`. | Migrate to `Unity.InputSystem` / `IPointerDownHandler` + `PhysicsRaycaster`. | Yes |
| `ARCH-M03` | Confirmed | `RemoteConfigService.cs:93-98,128-158` | `PollForUpdates()` returns early during `MaintenanceMode` (never recovers); `async void Start()` lacks `this == null` check & `CancelInvoke`; `ApplyConfig()` dead + locale-sensitive `float.TryParse`; cache drops 5 fields; `AdCoinsPerView=25` vs `AdConfig=50`. | Poll with backoff during maintenance, `InvariantCulture`, cache all fields, cancel invoke in `OnDestroy()`. | Yes |
| `ARCH-M04` | Confirmed | `AnimationSystem.cs:43-44,99-106,141-145,235-265` | `_animatingCount` never decrements on `StopActive()`/`SnapTo()` (`IsAnimating` stuck `true`); `PlaySelectHover` stacks coroutines & captures stale `basePos`; dead `rookDuration`/`logicalFrom`. | Decrement in cancellation-safe callback; track/stop active hover per piece; remove dead vars. | Yes |
| `ARCH-M05` | Confirmed | `PieceMaterialController.cs:27,52-55,89-93` | `_renderer.materials` leaks instances; `new MaterialPropertyBlock()` per call; `_EmissionColor` lacks `_EMISSION` keyword; unused HDRP property. | Use `.sharedMaterials`, cached MPB, enable `_EMISSION`, null-guard `_renderer`. | Yes |
| `ARCH-M06` | Confirmed | `GameplayCamera.cs:82,147-154,163-216` | `Start()` overwrites `BoardPreviewController`'s `Orbit` mode; frame-rate-dependent lerp; touch omits `Canceled` and jumps on 2→1 finger release. | Add serialized `_initialMode`, exponential smoothing, handle `TouchPhase.Canceled` & touch-count change. | Yes |
| `ARCH-M07` | Confirmed | `EnvironmentController.cs:60-124`, `BoardThemeController.cs:54-71` | Both mutate `RenderSettings` lighting/skybox/ambient; `EnvironmentController` skips volume weight when `_directionalLight == null`. | Single owner for lighting/ambient; remove premature return. | Yes |
| `ARCH-M08` | Confirmed | `PostMatchRewardController.cs:66-109` | Uses `RewardType.VirtualCoins` instead of post-match type; no match-ID idempotency; `WatchAdForBonusAsync` lacks `this == null`/`try/catch` and disables choice on ad fail. | Add match-ID guard, dedicated `RewardType`, `try/catch`, preserve retry on fail. | Yes |
| `ARCH-M09` | Confirmed | `ChatService.cs:54-141,164-177`, `FriendService.cs:65-100,176-237` | `ChatService` skips `InputSanitizer` & null checks; `FriendService` allows self/duplicate requests & unsanitized reports; client `UtcNow` rate limits; all backend calls stubbed. | Invoke `InputSanitizer`, validate self/empty/dup IDs, use monotonic clock. | Yes |
| `ARCH-M10` | Confirmed | `InputSanitizer.cs:43-56,65,87-132` | Recompiles ~18 regexes per `Sanitize()` call; denylist mangles legitimate chat text; `RateLimiter._buckets` grows unboundedly (`UtcNow`). | Static compiled `Regex`, parameterized server queries, bucket eviction, monotonic clock. | Yes |
| `ARCH-M11` | Confirmed | `SceneController.cs:44-53,68,73-81` | `HideLoadingScreen()` runs **before** `allowSceneActivation = true`; `ReloadCurrentScene()`/`UnloadScene()` unguarded. | Hide after `op.isDone`; guard `_isLoading`. | Yes |
| `ARCH-M12` | Confirmed | `AdaptiveQualityController.cs:26-127` | Ignores `AppSettings.AdaptiveGraphics`, online state, `PerformanceConfig`; overwrites saved manual preset. | Respect user lock & `AppState.OnlineGame`; keep adaptive tier transient. | Yes |
| `ARCH-M13` | Confirmed | `OfflineSaveManager.cs:44-45,102,113-116` | Non-atomic `File.Delete` + `File.Move`; `Delete()` unguarded; unknown `gameMode` silently maps to pass-and-play save file. | Clean `.tmp` on catch, `.bak` / `File.Replace`, wrap `Delete()`, validate `gameMode`. | Yes |
| `ARCH-M14` | Confirmed | `InventoryService.cs:48,51,212,229,269-284` | Retains prior user's `Inventory` on account switch; leaves `IsLoaded = false` when `session == null`; unawaited `EquipAsync` calls & duplicate saves. | Clear `Inventory` on user change; handle null session; await default equip. | Yes |
| `ARCH-M15` | Confirmed | `AdAnalytics.cs:53,57-58,67-81` | Unchecked payload derefs (`e.Reward.Type`, `e.Result.IsAdBonus`, `e.State.AdAvailable`); allocates `StringBuilder`/`params[]` and logs in release builds without `FIREBASE_ENABLED`. | Add null guards; wrap console fallback in `#if UNITY_EDITOR \|\| DEVELOPMENT_BUILD`. | Yes |

### Low Issues (`ARCH-L01` – `ARCH-L08`)

- **`ARCH-L01`** (Confirmed) `FeatureFlags.cs:10,102` — Doc cites `Config/FeatureFlags.asset`, code loads `Resources/FeatureFlags`; asset missing (logs warning & creates defaults).
- **`ARCH-L02`** (Confirmed) `GameConfig.cs:14,18,34,47-50` — Defaults `0.1.0`/build `1` vs `ProjectSettings` `0.3.0`/build `12`; mojibake `â€”` in tooltips.
- **`ARCH-L03`** (Confirmed) `CoinWallet.cs:56`, `DailyRewardService.cs:57,80-104` — Unchecked `int` overflow on `Balance + amount`; client UTC clock double-save.
- **`ARCH-L04`** (Confirmed) `PerformanceDebugOverlay.cs:41-48,67` — `OnGUI()` allocates snapshot + strings per GUI pass; empty stubs in release builds.
- **`ARCH-L05`** (Confirmed) `GameManager.cs:20,46,52`, `AppSettings.cs` — Unused `_serviceLocator`; `SetState` emits no event; `PlayerPrefs.Save()` per slider tick.
- **`ARCH-L06`** (Confirmed) `CharacterPreviewController.cs`, `ProxyPieceBuilder.cs:112` — Missing `OnDestroy()` cleanup for `_currentInstance`; unsaved runtime `Material` objects break prefab saves.
- **`ARCH-L07`** (Confirmed) `ProfileService.cs`, `RatingService.cs`, `AchievementService.cs`, `TournamentService.cs` — Stubbed Supabase calls; `ProfileUpdatedEvent(null)` when profile missing; missing null check in `ApplyRatingChange`; duplicate unlocks in `ApplyUnlock`; `ActiveTournament` never set; mutable `List`/`Dictionary` exposed.
- **`ARCH-L08`** (Confirmed) `AppEvents.cs`, `EventBus.cs`, `PerformanceConfig.cs`, `ToastNotification.cs:49-53`, `Mock*` in `ChessRealms.asmdef` — 8 unused `AppEvents` structs; unused `PerformanceConfig` (and no `.asset` instances for `AnimationSettings`/`PieceRegistry`/`PerformanceConfig`/`BoardCatalog`/`FeatureFlags`); `EventBus` not thread-safe/deduped; redundant `using`s (`CoroutineRunner.cs:3`, `DailyRewardService.cs:5`); `MockAdProvider`/`MockAuthService`/`MockPurchaseProvider` compiled into shipping runtime assembly.

*(Note: `BootstrapLoader.cs:34` `EnforceLandscapeOrientation()` is tracked under `AND-L01`; `HomeScreen`/`CoinBalanceDisplay`/`ScreenNavigator`/`HomeModeCarousel`/`GameplayHUDScreen`/`GameResultScreen`/`MatchmakingScreen` are tracked under `UI-*`.)*
