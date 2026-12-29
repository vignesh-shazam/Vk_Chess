# VKing Chess — Code Audit Fix Roadmap

**Based on:** 113 catalogued issues (**17 Critical, 38 High, 39 Medium, 19 Low**) across [VKING_COMPLETE_CODEBASE_AUDIT.md](file:///e:/User%20V/Projects/Vk_Chess/Docs/CodeAudit/VKING_COMPLETE_CODEBASE_AUDIT.md) and companion reports.  
**Rule:** Do **not** start implementation of Stage 3–5 release work until Stage 0 security blockers and the Portrait-vs-Landscape architecture decision are locked.

---

## Dependency Sequence

```mermaid
flowchart LR
    S0["Stage 0: Security Hotfixes & Duplicates"] --> S1["Stage 1: Orientation, Build Settings & Core Lifecycle"]
    S1 --> S2["Stage 2: Chess Rules, Controllers & AI"]
    S1 --> S3["Stage 3: UI Wiring, Safe Area & Gameplay Scenes"]
    S2 --> S4["Stage 4: Real Auth, WS Multiplayer & Server Economy"]
    S3 --> S4
    S4 --> S5["Stage 5: Ads, Billing, Assets, Signing & Device QA"]
```

---

## Stage 0 — Immediate Security & Integrity Hotfixes (Block All Deployments)

**Goal:** Eliminate live privilege-escalation, cheating, and unlimited-coin vulnerabilities before any staging/prod exposure.

| Priority | Issue IDs | Work Item | Exit Criteria |
|---|---|---|---|
| P0 | `SEC-C01` | Add `requireAdminPage()` calling `getAdminUser(token)` in `dashboard/layout.tsx` and all 7 `/dashboard/*` Server Components. | Non-admin JWT receives 403/redirect on every `/dashboard/*` URL. |
| P0 | `SEC-H01`, `SEC-H05`, `SEC-M04` | Add `POST /api/admin/login` (`/logout`) with `HttpOnly; Secure; SameSite=Strict`; convert `/ban` & `/action` to `POST` + CSRF check; block HTTP 500 login redirect; allowlist `POST /api/admin/config`; remove diagnostic key-fingerprint logs. | `npm run test:staging:admin` passes; `document.cookie` cannot read token; GET requests return 405. |
| P0 | `SEC-C02`, `SEC-C03`, `SEC-H04` | Pin & install `chess.js` and `googleapis` in `Backend/MatchService/package.json`; fail fast on missing deps in prod; remove `stub-`/`mock-` token bypass; verify `product_id` in pre-check; add error checks on Supabase calls. | Server rejects illegal moves (e.g. `e1e8`); `stub-*` rejected everywhere; prod never serves 503. |
| P0 | `SEC-H02`, `SEC-H03`, `SEC-M01`, `SEC-M02`, `SEC-M03`, `ARCH-C01` | Fix `ad_counts_today` (`WITH (security_invoker = true)`); block `TrialActive→Owned` in C# (`InventoryService`) & SQL (`012`); reject `revoked` in `fulfill_coin_purchase`; capture missing `profiles` column grants; fix RLS transition guards in `004`/`008`/`009`; keep `014` off prod. | Staging `pgTAP` + `test:staging:rls` + `test:staging:billing` pass; trial-equip test stays `TrialActive`. |
| P0 | `ARCH-C02`, `TST-H01` | Delete duplicate `Assets/_Project/Config/Boards/BoardCatalog.cs` (+ `.meta`). Fix `verifyPurchase.test.js` for Jest (`npm test` exit 0). | Zero `CS0436` ambiguity; `MatchService` `npm test` exits 0. |

---

## Stage 1 — Orientation Decision, Scene Foundation & Runtime Stability

**Goal:** Resolve the Landscape vs Portrait contradiction, stabilize singletons/animations/board, and fix Unity build metadata.

| Priority | Issue IDs | Work Item | Exit Criteria |
|---|---|---|---|
| P1 | `AND-H01`, `UI-H01`, `UI-H02`, `UI-H03`, `AND-L01` | **Decision gate:** Lock **Portrait `1080×1920`** or **Landscape `1920×1080`**; align `ProjectSettings.asset:11`, `AndroidManifest.xml:29`, `BootstrapLoader.cs`, `Splash_Backdrop.png`, `SplashScreenAnimator`, and add `SafeAreaFitter`. | Consistent orientation across settings, manifest, runtime, and Device Simulator (incl. 20:9/21:9 cutouts). |
| P1 | `AND-C04`, `ARCH-L01`, `ARCH-M11` | Regenerate `EditorBuildSettings.asset` with real `.unity.meta` GUIDs; create missing SO configs (`FeatureFlags`, `AnimationSettings`, `PieceRegistry`, `BoardCatalog`) in correct paths; wire `Bootstrap.unity` hosts; fix `SceneController.HideLoadingScreen()`. | All 5 build scenes match real GUIDs; zero startup missing-config warnings. |
| P1 | `ARCH-H01`–`ARCH-H07`, `ARCH-H10`–`ARCH-H11`, `ARCH-M01`, `ARCH-M04`–`ARCH-M07`, `ARCH-M13` | Fix `PieceSpawner`↔`AnimationSystem` order + promotion swap; move `PieceMoveAnimator` coroutines onto `this`; initialize `UnityMainThreadDispatcher` on main thread; guard `BoardController`, `MarketplaceManager`, `RewardCenterController`; stop preview theme overwrite; fix `DrawCallOptimizer` & `GraphicsSettingsController`; add `OnDestroy` singleton clears & atomic saves. | Zero NRE/`MissingReferenceException`/material leaks during repeated play/reset/theme-swap cycles. |

---

## Stage 2 — Core Chess Gameplay, Rules Engine & AI

**Goal:** Make offline and core chess logic 100% FIDE-accurate and thoroughly unit-tested.

| Priority | Issue IDs | Work Item | Exit Criteria |
|---|---|---|---|
| P1 | `GAME-C02`, `GAME-C03`, `GAME-C04`, `GAME-H03`, `GAME-M02`, `GAME-M04`, `GAME-M05`, `GAME-H08`, `GAME-M06`, `GAME-L01`–`L03` | Infer special moves + promotion picker in `GameStateManager`; unlock Black in Pass-and-Play; fix threefold repetition (3 bugs); add `ResumeGame` + replay `MoveHistoryUCI`; fix `Resign()` color & `OnDestroy` save; fix mate/draw precedence & `PgnWriter`/`LoadPGN`; tighten `FenParser` & `a1` square parity. | All offline rules work end-to-end; **perft depth 3–4** matches published counts on startpos/Kiwipete/pos3-5. |
| P1 | `GAME-C01`, `GAME-H04`, `GAME-H05`, `GAME-M01` | Upgrade `FallbackChessAI` (isolated negamax/alpha-beta + quiescence + PSTs + `Difficulty` + EP + mate scoring) AND/OR integrate compliant Stockfish ARM64 (`lib*.so`/JNI + GPL-3.0) and rewrite `StockfishBridge` reader/cancel lifecycle. | AI plays distinct strengths by difficulty, handles checkmate/EP/underpromotion, never stalls on pause or cancel. |
| P1 | `TST-M01` | Fix misleading assertions in `Phase05`/`QA_ChessRulesE2E`; add unit tests for threefold, K+B vs K+B, horizontal pinned EP, castling edge cases, `LoadPGN`/`PgnWriter`, `FallbackChessAI`, `GameStateManager`, `OfflineGameController`. | All EditMode tests pass inside Unity Test Runner. |

---

## Stage 3 — UI/UX Wiring, Gameplay Scenes & Component Polish

**Goal:** Turn the visual prototype in `MainMenu.unity` into a working, responsive, accessible UI connected to real services.

| Priority | Issue IDs | Work Item | Exit Criteria |
|---|---|---|---|
| P1 | `UI-C01`, `UI-C02`, `UI-C03`, `UI-H04`, `UI-H06`, `UI-H07`, `UI-H08`, `UI-H09` | Wire all `[SerializeField]` refs & persistent/runtime listeners across all screens (incl. `HomeModeCarousel` & `Header.BackButton`); guard list parents against NRE; fix `ModalBlocker`/`ConfirmModal` sorting + `VKingButton`; fix `GameResultScreen` event delivery & Black win display; fix `PauseMenuScreen` & `ConnectionError`/`UpdatePrompt` navigation; fix mojibake & regenerate `MainMenu.unity`. | Zero dead buttons, zero NREs on opening all 27+ screens, modals clickable, clean UTF-8 text. |
| P2 | `UI-H05`, `UI-M01`–`UI-M08`, `AND-C04` (scenes) | Wrap list/policy screens in `ScrollRect`; align `Settings`/`Support`/`DeleteAccount` control types; build out `GameplayOffline`, `GameplayOnline`, `BoardPreview` scenes; fix carousel `scaleFactor` drag; add `RectMask2D`, fix toast wrapping/raycast, bump touch targets/fonts; decide `Onboarding1/2/3`; upgrade `VKChessUIValidator` to fail on unwired refs/listeners/aspect bugs. | `VKChessUIValidator` reports 0 errors; smooth scrolling & gameplay HUD transitions on device. |

---

## Stage 4 — Real Auth, Online Multiplayer & Server-Authoritative Economy

**Goal:** Replace client stubs with authenticated, server-authoritative flows.

| Priority | Issue IDs | Work Item | Exit Criteria |
|---|---|---|---|
| P1 | `SEC-H06` (Auth), `AND-C01` | Integrate real Google Sign-In SDK + Supabase Auth client (`AuthService.cs`), Android encrypted token storage, build-time `GameConfig` injection, and remove release guest session restore. | Real sign-in, token refresh, logout, and expired-session recovery work on Android staging build. |
| P1 | `GAME-C05`, `GAME-H01`, `GAME-H02`, `GAME-H06`, `GAME-H07`, `GAME-M03`, `SEC-M05`, `SEC-M06` | Remove double `SquareSelectedEvent`/`TryMakeMove` in online modes; wire `RoomManager` (+ fix `../utils`), `RoomNetworkClient`, `RoomMoveRequestedEvent`, `ScheduledLobby`; fix `MatchSession` end reasons/increment/`clock_update`/disconnect pause/ELO/`sessions.endSession()`/`_reconnectTimers`; add WS rate limit & proxy-aware IP limiter; add `WebSocketClient` send lock & `wss://` check. | 2-device staging online & private-room matches complete with authoritative server validation, reconnect, and ELO updates. |
| P1 | `SEC-H06` (Economy), `ARCH-H08`, `ARCH-M03`, `ARCH-M08`, `ARCH-M09`, `ARCH-M10`, `ARCH-M14`, `SEC-L02` | Move `CoinWallet`, `DailyRewardService`, `PostMatchRewardController`, and `InventoryService` to server RPCs; fix `LeaderboardService` UTC TTL; fix `RemoteConfigService` maintenance polling; complete real queries on remaining 5 AdminDashboard pages + add logout button & security headers (`SEC-L01`). | Tampering `PlayerPrefs` grants zero coins/items; AdminDashboard shows real DB metrics with zero mock fallbacks. |

---

## Stage 5 — Monetization, Assets, Signing, Release Hardening & QA

**Goal:** Complete store-compliant monetization, art, signing, CI, and physical Android Closed Testing readiness.

| Priority | Issue IDs | Work Item | Exit Criteria |
|---|---|---|---|
| P1 | `AND-C02`, `SEC-H06` (Ads), `ARCH-H09`, `ARCH-M15` | Install Google Mobile Ads SDK + EDM4U (`ADMOB_ENABLED`); configure real App/Unit IDs; fix `AdManager` per-reward unit routing; implement AdMob **SSV** backend callback; enable **UMP** consent (`DELAY_APP_MEASUREMENT_INIT=true`); wire `NotificationService` deterministic IDs & `Unity.Notifications.*`. | Test-ad reward only credits after SSV callback; duplicate SSV callbacks ignored; EEA consent tested. |
| P1 | `SEC-H04`, `SEC-H06` (IAP), `SEC-M06` | Implement `GooglePlayBillingProvider` using `com.unity.purchasing` 4.15.1 (or defer IAP & hide shop UI cleanly); add atomic non-consumable RPC, server `acknowledge`/`consume`, `consumptionState` check, RTDN/voided-purchases revocation. | Google Play Console license test passes purchase, retry, duplicate, pending, and refund revocation flows. |
| P2 | `AND-C04` (Art), `AND-H02`, `AND-H03`, `AND-C03`, `AND-M01`–`AND-M03` | Populate 3D pieces/boards/audio/shaders/VFX/fonts; unify `VKing` branding; generate square Adaptive + Round + density mipmap icons; provision external release keystore; consolidate build scripts with non-zero CI exit & R8/ProGuard; add Crashlytics; update stale `Docs/`. | Signed Release AAB builds reproducibly via CI and passes Play Console Pre-Launch Report. |
| P2 | `TST-H01`, `TST-M01` | Add PlayMode smoke tests, AdminDashboard authz tests, MatchService WS integration tests, and run full physical Android QA matrix (cutouts, 20:9/21:9, predictive back, background/resume, offline). | Zero P0/P1 bugs on physical Android devices (API 29–35). |

---

## Release Gates

| Gate | Must Pass Before |
|---|---|
| **Staging Gate** | All Stage 0 items + `AND-C01` staging config + live `test:staging` (incl. WS & admin 401/403/200) |
| **Internal Alpha Gate** | Stages 0–3 + `FallbackChessAI`/offline QA + basic gameplay scenes playable on 1 Android device |
| **Closed Testing (Google Play) Gate** | Stages 0–5 (or explicitly defer IAP/Stockfish/PrivateRooms with flags off and UI hidden) + signed AAB + real AdMob SSV/UMP + Play Console Pre-Launch Report |
| **Production Gate** | Zero Critical/High open issues, 0 mock/placeholder fallbacks, full RTDN revocation verified, privacy/account-deletion URLs live, `014` trigger removed/verified absent |
