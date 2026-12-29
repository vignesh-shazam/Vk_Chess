# VKing Chess — Phase Tracker

**Project Root:** `E:\User V\Projects\Vk_Chess`  
**Last Updated:** 2026-12-29  
**Locked Target Orientation:** **Landscape Left (`1920 × 1080`)**, `ScaleWithScreenSize`, Match `0.5`  
**Staging Supabase Ref:** `ackgzulrulpkvwaupode` *(production ref `xfdkuxslstcsfpujgjhs` — DO NOT TOUCH)*  
**Overall Release Status:** **NO-GO (Pre-Alpha)**

---

## Phase Overview

| Stage | Scope | Status | Gate / Blocker to Advance |
|---|---|---|---|
| **Audit** | Complete read-only audit (113 issues: 17C / 38H / 39M / 19L) | **COMPLETE** | — |
| **Stage 0** | Security remediation (`SEC-C01..C03`, `SEC-H01..H05`, `SEC-M01`, `SEC-M04`, `ARCH-C01`, `TST-H01` Jest fix) | **`COMPLETE — STAGING VALIDATED`** | Migration `015` live (`3/3`), staging API (`17/17`), owner-executed `pgTAP` (`19/19` + `ROLLBACK`), Jest (`40/40`), AdminDashboard build/probe (`0`/`8/8`). *(Production unvalidated; Unity EditMode `Phase11_MarketplaceTests` remains `UNVERIFIED`.)* |
| **Stage 1** | Core Project Stability & Configuration (`AND-H01`, `ARCH-C02`, `AND-C04` GUIDs, `BootstrapLoader`, `GameManager`, `SceneController`, `ServiceLocator`, `Singleton`, `UnityMainThreadDispatcher`, `FeatureFlags`, `GameConfig`, Landscape Left `1920×1080`) | **`COMPLETE — LOCAL REMEDIATION`** *(Unity compile + **`445/445` EditMode PASS** per owner confirmation)* | Stage 1 verified — follow-up `AND-M02` URP asset tracked for Stage 3/5 |
| **Stage 2** | Core chess rules & AI (`GAME-C02..C04`, `GAME-H03..H05`, `GAME-H08`, `GAME-M01..M05`, `GAME-L01..L03`, `TST-M01` Perft D1–D4) | **`COMPLETE — UNITY EDITMODE VERIFIED (477 TESTS PASS)`** | Owner-confirmed 477/477 EditMode PASS (incl. `Stage2_ChessEngineAndAITests` + 445 prior) |
| **Stage 3** | UI Foundation, Navigation & Wiring (`ScreenRegistry`, `UIScreen` lifecycle, `ScreenNavigator`, `SafeAreaFitter`, reusable components, crash/honesty fixes, gameplay UI hooks, `Stage3_UIFoundationTests`) | **`LOCAL IMPLEMENTATION COMPLETE — PENDING UNITY RE-VERIFICATION`** | Pre-fix Unity run: `492/493` PASS (`1` fail: `Modal_OpensDeduplicatesClosesAndClearsCallbacks`, real owner-navigator bug fixed in `ScreenNavigator.cs` & `VKingModal.cs`); re-run `493` EditMode tests & regenerate/validate `MainMenu.unity` |
| **Stage 4** | Realistic UI/UX Design Implementation (full Landscape `1920×1080` visual redesign, `ScrollRect` styling, `GameplayOffline`/`GameplayOnline`/`BoardPreview` scenes, `UI-M03`, `UI-M06`, `AND-M02` URP) | **NOT STARTED** | Awaiting Stage 3 Unity verification & explicit approval |
| **Stage 5** | Backend, Authentication & Monetization Integration (Supabase Auth, WS multiplayer, AdMob + SSV + UMP, Play Billing + RTDN, Stockfish decision) | **NOT STARTED** | Follows Stage 4 |
| **Stage 6** | Full Regression & Release Readiness (3D/Audio/Icon assets, Keystore, R8, CI & physical Android QA) | **NOT STARTED** | Follows Stage 5 |

---

## Stage 0 Checklist (`COMPLETE — STAGING VALIDATED`)

- [x] `SEC-C01`: `requireAdminPage()` added to `dashboard/layout.tsx` and all 7 `getServiceClient()` pages
- [x] `SEC-H01`: Server-side `POST /api/admin/login` & `/logout` (`HttpOnly; SameSite=Strict; Secure` in prod), `GET` mutations removed (`POST` + CSRF check)
- [x] `SEC-H05` + `SEC-M04`: HTTP `500` login redirect removed, 18-key `app_config` allowlist, key-fingerprint logs removed, audit insert errors logged
- [x] `SEC-C02`: `chess.js ^1.4.0` installed, fail-closed `chessRules.js`, 7 Jest tests passing
- [x] `SEC-C03`: `googleapis ^191.0.0` installed, `stub-*`/`mock-*` bypass removed, fail-closed `503` verified
- [x] `SEC-H04` (Stage 0 subset): `product_id` mismatch `409`, pre-check `{ error }` `500`, `revoked` check, non-consumable `pending`→`fulfilled` *(acknowledge/consume, atomic non-consumable RPC, RTDN deferred to Stage 5)*
- [x] `ARCH-C01` + `SEC-H03`: `IsEquippedFlag` in `InventoryData.cs`/`InventoryService.cs` + `CS0103` stray `purchaseToken` check removed from `EquipAsync` + SQL `015` trigger/grants
- [x] `SEC-H02`: `ad_counts_today` recreated with `WITH (security_invoker = true)` in SQL `015`
- [x] `SEC-M01`: `fulfill_coin_purchase` hardened in SQL `015`
- [x] Staging project ref verified: `ackgzulrulpkvwaupode`
- [x] Migration `015` applied & confirmed live (`3/3` read-only probes PASS)
- [x] Live `staging.integration.test.mjs`: **`17/17` PASS** (`exit 0`, `0` skipped)
- [x] Owner-executed `pgTAP` (`security_rls_pgtap.sql`): **`19/19` PASS** (`1..19`, `ok 1`–`ok 19`, `finish`, `ROLLBACK`, `psql` exited cleanly)
- [ ] Run Unity EditMode `Phase11_MarketplaceTests` (incl. `InventoryService_EquipTrial_DoesNotPromoteToOwned`) — *`UNVERIFIED` (Editor lockfile)*
- [ ] Review `package-lock.json` `.gitignore` policy and 3 moderate transitive `npm audit` findings

---

## Stage 1 Checklist (`COMPLETE — LOCAL REMEDIATION`)

- [x] Lock `ProjectSettings.asset` to **Landscape Left** (`defaultScreenOrientation: 3`, `1920×1080`, `androidDefaultWindow: 1920×1080`)
- [x] Update `AndroidManifest.xml` to `android:screenOrientation="landscape"` and fix `UnityPlayerActivity` comment
- [x] Update `BootstrapLoader.cs` to enforce `ScreenOrientation.LandscapeLeft` + prevent duplicate initialization/transition
- [x] Align `VKingDesignSystem.cs`, `VKChessTheme.cs`, `VKChessUIBuilder.cs`, `VKChessGameViewSetup.cs`, `VKChessUIValidator.cs`, and `MainMenu.unity` CanvasScaler to `1920×1080` (`ScaleWithScreenSize`, Match `0.5`)
- [x] Delete duplicate `Assets/_Project/Config/Boards/BoardCatalog.cs` (+ `.meta`)
- [x] Fix `ProjectSettings/EditorBuildSettings.asset` with all 5 real `.unity.meta` GUIDs
- [x] Add `OnDestroy` / `SubsystemRegistration` / `_isQuitting` guards (`GameManager`, `SceneController`, `ServiceLocator`, `Singleton`, `FeatureFlags`, `UnityMainThreadDispatcher`), fix `SceneController.HideLoadingScreen()` order, fix `GameConfig.cs` defaults & mojibake, clean redundant `using` in `CoroutineRunner.cs`
- [x] Static Stage 1 consistency check: **`16/16 PASS, 0 FAIL`** (5/5 `.asmdef` valid JSON, 0 unguarded runtime `UnityEditor.*`)
- [x] Unity `6000.3.29f1` script compilation verified via `Editor.log` (`Tundra build success`, `LogAssemblyErrors (0ms)`, `0` `error CS` / `warning CS`, all Stage 0/1 edits predate Editor launch)
- [ ] Run EditMode tests (`ChessRealms.Tests.EditMode` / `Phase11_MarketplaceTests`) in Unity Test Runner — *`UNVERIFIED` (open Editor PID `19248` holds `Temp\UnityLockfile`)*
- [ ] Stage 3/5 follow-up: Assign URP Pipeline Asset (`GraphicsSettings.m_CustomRenderPipeline` is `{fileID: 0}` — `AND-M02`) and re-lay out portrait child UI rects in `MainMenu.unity`

### Stage 1 Unity Verification Status
- **Compilation & EditMode:** **`VERIFIED — 445/445 PASS`** (owner-confirmed 2026-12-29 after earlier `PARTIAL` report)
- **Report:** [VKING_STAGE1_UNITY_VERIFICATION_REPORT.md](file:///e:/User%20V/Projects/Vk_Chess/Docs/CodeAudit/VKING_STAGE1_UNITY_VERIFICATION_REPORT.md)

---

## Stage 2 Checklist (`COMPLETE — LOCAL IMPLEMENTATION, UNITY VERIFICATION PENDING`)

- [x] Pre-implementation audit completed; retained existing pure-C# engine architecture
- [x] Fixed `GAME-C02` (special-move resolution + `PromotionRequestedEvent`), `GAME-C03` (Pass-and-Play both sides), `GAME-C05` (server-authoritative tap exclusion), `GAME-H02` (single `ForceApplyMove` return check in `OnlineGameController`/`PrivateRoomController`), `GAME-L03` (`CheckmateEvent`/`StalemateEvent`)
- [x] Fixed `GAME-C04` (FIDE 4-field repetition key with legal-EP-only + initial/post-move recording + exact undo) and added fivefold automatic & seventy-five-move automatic draws
- [x] Fixed `GAME-M04` (mate precedence over 50-move, claimable vs automatic draws, `ClaimDraw()`, `Resign()`, `DeclareTimeout()`)
- [x] Fixed `GAME-M05`/`GAME-H08` (castling `+`/`#`, Black-start `1... `, `[Result]`, full SAN+UCI `LoadPGN` with rollback)
- [x] Fixed `GAME-M06`/`GAME-L01`/`GAME-L02` (strict `FenParser`, strict 2-char `FromAlgebraic`, king-capture prevention, castling home-square checks, `a1` dark square parity)
- [x] Upgraded `FallbackChessAI` (`Negamax` + Alpha-Beta + Quiescence + Iterative Deepening + Zobrist TT + killers + PSTs + deterministic mode + off-thread + cancellation)
- [x] Fixed `GAME-H03`/`GAME-H04`/`GAME-M01`/`GAME-M02` (`OfflineGameController`, `AITurnController`, `StockfishBridge`)
- [x] Added [Stage2_ChessEngineAndAITests.cs](file:///e:/User%20V/Projects/Vk_Chess/Assets/_Project/Tests/EditMode/Stage2_ChessEngineAndAITests.cs)
- [x] Standalone C# 9.0 harness: **`89/89 PASS`** (15/15 Perft incl. StartPos D4 = `197,281`, Kiwipete D3 = `97,862`, `549 ms` total; AI D1–D6 benchmarks + 16-ply self-play)
- [x] Backend `MatchService` Jest: **`3/3` suites, `40/40` tests PASS**
- [x] `chess.js 1.4.0` compatibility cross-check: **`10/10` exact legal move sets**, `9/10` exact flags (`1` documented `mate@100` `isDraw()` diff)
- [x] Fixed 3 Unity Stage 2 compile errors (`FallbackChessAI.cs:109,329` `System.Environment.TickCount` vs `ChessRealms.Environment`; `OfflineGameController.cs:148` `using ChessRealms.Chess.Notation;` + `FenParser.StartFen`); `0` remaining `Environment.`/`Notation.` shadowing hits
- [x] Stage 2 Unity EditMode verified: **`477/477` PASS** (owner-confirmed 2026-12-29 after namespace compile fixes)

---

## Stage 3 Checklist (`COMPLETE — LOCAL IMPLEMENTATION, UNITY VERIFICATION PENDING`)

- [x] Phase A live baseline audit (`112` buttons, `0` persistent listeners, `0` prefabs, `0` `safeArea`, `0` `ScrollRect`, `1` `EventSystem`, `ModalBlocker` `m_OverrideSorting: 0`, `Day 7` mojibake)
- [x] Created `ScreenRegistry.cs`, upgraded `UIScreen.cs` (`Initialize`/`Open`/`Show`/`Hide`/`Close`/`Dispose` + auto Header Back), upgraded `ScreenNavigator.cs` (re-entrancy lock, modal dedup, `Replace`, `ReturnToHome`, `ShowConfirmModal`)
- [x] Created `SafeAreaFitter.cs` + repaired `VKingButton`, `VKingModal`, `LoadingOverlay`, `ToastNotification`, `CoinBalanceDisplay`, `HomeModeCarousel`
- [x] Created reusable `VKingHeader`, `VKingFooterNav`, `VKingToggleButton`, `VKingTabButton`, `ErrorDialog`, `VKingScrollListItem`, `VKingPanel`, `VKingBackgroundContainer`, `PromotionPickerUI`
- [x] Fixed `UI-C03` NRE crashes, `UI-C02` carousel listeners, `UI-H03` splash glow/tagline, `UI-H06` modal sorting in builders, `UI-H07` `GameResultScreen` pending payload/color, `UI-H08` Pause/Back stack, removed fake backend success & raw emojis in runtime scripts
- [x] Added `GameStateManager` (`CancelPromotion`, read-only state, offline `TryUndoMove`) & `OfflineGameController.TryUndoLastMove()`
- [x] Updated `VKChessUIBuilder`, `VKChessScreenFactory`, `VKChessUIComponents`, `VKChessUIValidator`, and screen builders for Landscape `1920×1080` + `SafeAreaRoot` + `ErrorDialog` + `PromotionPicker`
- [x] Added [Stage3_UIFoundationTests.cs](file:///e:/User%20V/Projects/Vk_Chess/Assets/_Project/Tests/EditMode/Stage3_UIFoundationTests.cs) (`16` tests) and added `VKing.UI` + `Unity.TextMeshPro` refs to `ChessRealms.Tests.EditMode.asmdef`
- [x] Static Phase H scans: `62` files, `0` unguarded `UnityEditor.*`, `0` runtime mojibake/emojis, `30/30` unique `ScreenIds`, `0` direct `Hide()` breaks, `0` unbalanced braces, `19/19` paired `AddListener`/`RemoveListener`
- [x] Pre-fix Unity EditMode run: `493` total, `492` passed, `1` failed (`Modal_OpensDeduplicatesClosesAndClearsCallbacks` at line 166)
- [x] Root cause fixed (production bug): `VKingModal` tracked `_ownerNavigator` and closed via `CloseModal(this)` before invoking callbacks; `ScreenNavigator` added `CloseModal(UIScreen)`, `PruneClosedModals()`, and `IsOpen`-checked `IsModalOpen`/`CurrentModalId`; test strengthened with reopen & `CurrentModalId` checks
- [ ] Focus Unity `6000.3.29f1` Editor (PID `19248`), recompile (`0` errors), re-run `Modal_OpensDeduplicatesClosesAndClearsCallbacks` + full `493` EditMode suite, and run `Regenerate UI` + `Validate UI` — *`PENDING`* (Unity lockfile held)

---

## Report Links
- [VKING_COMPLETE_CODEBASE_AUDIT.md](file:///e:/User%20V/Projects/Vk_Chess/Docs/CodeAudit/VKING_COMPLETE_CODEBASE_AUDIT.md)
- [VKING_UI_UX_TECHNICAL_AUDIT.md](file:///e:/User%20V/Projects/Vk_Chess/Docs/CodeAudit/VKING_UI_UX_TECHNICAL_AUDIT.md)
- [VKING_GAMEPLAY_AND_BACKEND_AUDIT.md](file:///e:/User%20V/Projects/Vk_Chess/Docs/CodeAudit/VKING_GAMEPLAY_AND_BACKEND_AUDIT.md)
- [VKING_ANDROID_RELEASE_READINESS_AUDIT.md](file:///e:/User%20V/Projects/Vk_Chess/Docs/CodeAudit/VKING_ANDROID_RELEASE_READINESS_AUDIT.md)
- [VKING_CODE_AUDIT_FIX_ROADMAP.md](file:///e:/User%20V/Projects/Vk_Chess/Docs/CodeAudit/VKING_CODE_AUDIT_FIX_ROADMAP.md)
- [VKING_STAGE0_SECURITY_REMEDIATION_REPORT.md](file:///e:/User%20V/Projects/Vk_Chess/Docs/CodeAudit/VKING_STAGE0_SECURITY_REMEDIATION_REPORT.md)
- [VKING_STAGE0_PGTAP_REVIEW_REPORT.md](file:///e:/User%20V/Projects/Vk_Chess/Docs/CodeAudit/VKING_STAGE0_PGTAP_REVIEW_REPORT.md)
- [VKING_STAGE0_FINAL_VALIDATION_REPORT.md](file:///e:/User%20V/Projects/Vk_Chess/Docs/CodeAudit/VKING_STAGE0_FINAL_VALIDATION_REPORT.md)
- [VKING_STAGE1_STABILITY_REPORT.md](file:///e:/User%20V/Projects/Vk_Chess/Docs/CodeAudit/VKING_STAGE1_STABILITY_REPORT.md)
- [VKING_STAGE1_UNITY_VERIFICATION_REPORT.md](file:///e:/User%20V/Projects/Vk_Chess/Docs/CodeAudit/VKING_STAGE1_UNITY_VERIFICATION_REPORT.md)
- [VKING_STAGE2_GAMEPLAY_REPORT.md](file:///e:/User%20V/Projects/Vk_Chess/Docs/CodeAudit/VKING_STAGE2_GAMEPLAY_REPORT.md)
- [VKING_STAGE3_UI_FOUNDATION_REPORT.md](file:///e:/User%20V/Projects/Vk_Chess/Docs/CodeAudit/VKING_STAGE3_UI_FOUNDATION_REPORT.md)
