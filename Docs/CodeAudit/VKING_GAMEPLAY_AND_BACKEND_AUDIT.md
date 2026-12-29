# VKing Chess — Chess Gameplay, AI, Auth, Backend, Security & Monetization Audit (Phases 4–6)

**Scope:** `Assets/_Project/Scripts/{Chess,AI,GameModes,Auth,Networking,Ads,Purchases,Economy,Profile,Services,Security}/`, `Backend/MatchService/`, `Backend/AdminDashboard/`, `Backend/SupabaseSchema/`, `Assets/Plugins/*/Stockfish/`  
**Audit Mode:** Strictly read-only (no `.env`/`.env.local`/keystore files read; no secrets printed; no live backend contacted)  
**Totals in this report:**  
- **Phase 4 Gameplay & AI (`GAME-*`):** **5 Critical, 8 High, 6 Medium, 3 Low = 22 Confirmed issues**  
- **Phases 5–6 Auth, Backend, Security & Monetization (`SEC-*`):** **3 Critical, 6 High, 6 Medium, 3 Low = 18 Confirmed issues**

---

## Part A — Phase 4: Chess Rules & Gameplay Verification Matrix

| # | Rule / System | Status | Evidence Summary |
|---|---|---|---|
| 1 | Board generation, coordinates & initial FEN | **Partial** | `ChessBoard` (`file + rank*8`) & `FenParser.StartFen` accurate. Bugs: `BoardController` marks `a1` light (`GAME-L01`); `FenParser` lacks strict validation (`GAME-M06`); `FromAlgebraic` accepts >2 chars (`GAME-L02`). |
| 2 | Piece movement (P/N/B/R/Q/K), ray blocking, captures | **Pass (engine)** | `MoveGenerator` offsets/rays/blocking/captures verified accurate. Minor: `ChessBoard.Attacks` lacks `to.IsValid` guard (`GAME-M06`). |
| 3 | Legal move validation (pins, check, double check) | **Partial** | `MoveGenerator.IsLegal` copies board, applies move, checks king attack accurately. Bugs: `GameStateManager` strips `SpecialMoveType` (`GAME-C02`); moves not blocked after draws (`GAME-M04`). |
| 4 | Check, checkmate, stalemate | **Partial** | Accurate with valid kings. Bugs: `DrawReason`/`IsDraw` return `FiftyMoveRule`/`true` on mate at half-move 100 (`GAME-M04`); `CheckmateEvent` never published (`GAME-L03`). |
| 5 | Castling | **Partial** | Rights tracking (king/rook move/capture), empty path, not-in-check/through-attack/landing-in-check accurate (`b1/b8` attack allowed). Bugs: offline UI blocks castling (`GAME-C02`); malformed FEN lacks king/rook home check (`GAME-M06`); PGN omits `+`/`#` (`GAME-M05`); `LoadPGN` misses castling (`GAME-H08`). |
| 6 | En passant | **Partial** | Target set/clear, capture removal, **horizontal rank pin legality accurate** (removes both pawns before attack check). Bugs: offline UI blocks EP (`GAME-C02`); `LoadPGN` rejects EP (`GAME-H08`); `FallbackChessAI` scores EP `0` (`GAME-H05`). |
| 7 | Promotion | **Broken (UI) / Pass (engine)** | Engine generates Q/R/B/N promotions + SAN accurately. Bugs: offline UI blocks all promotions (`GAME-C02`); online/private hardcode Queen (`GAME-M06`); `PieceSpawner` never swaps pawn GO (`ARCH-H01`); `FallbackChessAI` always promotes Queen (`GAME-H05`). |
| 8 | Draw handling (50-move, threefold, insufficient) | **Broken** | 50-move accurate (except mate precedence). Insufficient handles K/KB/KN/same-color KB vs KB (misses rare K+B+B same-color vs K). **Threefold repetition 100% broken** (`GAME-C04`). |
| 9 | Undo, move history, PGN/FEN | **Broken** | Undo corrupts `_repetitions` (`GAME-C04`); `LoadPGN` cannot parse `ExportPGN` (`GAME-H08`); `PgnWriter` bugs (`GAME-M05`). |
| 10 | Game clock | **Broken / Partial** | No offline clock; `MatchClock` drifts/ignores `StateSyncEvent` (`GAME-M03`); server `MatchSession` lacks increment, `clock_update`, disconnect pause, strict timeout (`GAME-H07`). |
| 11 | AI opponent | **Broken / Weak** | Zero Stockfish binaries (`GAME-C01`); `StockfishBridge` hangs/races (`GAME-H04`); `FallbackChessAI` 1-ply greedy (`GAME-H05`). |
| 12 | Offline/Online/Private/Scheduled flows | **Broken** | Pass-and-play locks out Black (`GAME-C03`); `TryResume` dead (`GAME-H03`); double `SquareSelectedEvent` (`GAME-C05`); PrivateRoom & ScheduledLobby disconnected (`GAME-C05`, `GAME-H01`). |

---

## Part B — Phase 4 Itemized Issues (`GAME-*`)

### Critical Issues

#### `GAME-C01` — No Stockfish binaries exist anywhere & broken extraction/Editor path (Android API 29+ W^X)
- **Severity:** Critical | **Status:** Confirmed | **Module:** AI / Stockfish
- **File path:** `Assets/Plugins/Android/Stockfish/` (empty), `Assets/Plugins/WebGL/Stockfish/` (empty), `Assets/_Project/Scripts/AI/StockfishBridge.cs:229-247`
- **Relevant class/method:** `StockfishBridge.GetBinaryPath`
- **Description:** No Stockfish binary exists anywhere; `Assets/StreamingAssets/` does not exist; no Android extractor exists; Editor looks for Android ARM64 binary without `.exe`; executing from `persistentDataPath` is blocked by Android 10+ (API 29+) W^X rules (target SDK is 35).
- **Actual evidence:** Empty plugin folders verified; `GetBinaryPath()` lines 229–247.
- **Impact:** `StockfishBridge.IsReady` is always `false`; Vs AI silently degrades to weak 1-ply `FallbackChessAI`.
- **Reproduction/validation:** Start Offline Vs AI on Editor or Android.
- **Recommended fix:** Bundle native `lib*.so` (JNI) for Android ARM64 + GPL-3.0 notice/source offer, Windows x64 `.exe` for Editor/tests, and WASM worker for WebGL — OR replace with a strong cross-platform managed engine.
- **Dependencies/risks:** GPL-3.0 licensing compliance (`Docs/Architecture/03-Asset-Licensing-Log.md:72-82`).
- **Runtime validation required:** Yes (Android API 29–35).

#### `GAME-C02` — Offline players cannot castle, capture en passant, or promote
- **Severity:** Critical | **Status:** Confirmed | **Module:** Offline Gameplay
- **File path:** `Assets/_Project/Scripts/Chess/GameStateManager.cs:133`; `Assets/_Project/Scripts/Chess/Engine/ChessEngine.cs:117-129`
- **Relevant class/method:** `GameStateManager.OnSquareSelected`, `ChessEngine.IsLegalMove`
- **Description:** Constructs `new ChessMove(_selectedSquare, sq)` with `SpecialMoveType.None`. `IsLegalMove` requires `legal.Special == move.Special`, rejecting every castle, EP, and promotion tap.
- **Actual evidence:** Line 133 (`GameStateManager.cs`).
- **Impact:** Core chess rules are completely unusable in OfflineVsAI and LocalPassAndPlay.
- **Reproduction/validation:** Tap `e1→g1`, `f5→e6` (EP), or `a7→a8` in offline play.
- **Recommended fix:** Infer special move flags via `IChessEngine` helper and raise `PromotionRequestedEvent` for piece selection.
- **Dependencies/risks:** Requires promotion picker UI + `ARCH-H01`.
- **Runtime validation required:** Yes.

#### `GAME-C03` — Local Pass-and-Play locks out Black permanently
- **Severity:** Critical | **Status:** Confirmed | **Module:** Offline Gameplay
- **File path:** `Assets/_Project/Scripts/GameModes/Offline/OfflineGameController.cs:92-98`; `GameStateManager.cs:71,119`
- **Relevant class/method:** `OfflineGameController.StartPassAndPlay`, `GameStateManager.RequestMove`
- **Description:** Calls `BeginGame(ChessColor.White)`; `GameStateManager` rejects moves where `_engine.SideToMove != LocalPlayerColor`.
- **Actual evidence:** Lines cited.
- **Impact:** After White plays move 1, Black can never move.
- **Reproduction/validation:** Start Pass-and-Play, play `e2e4`, try any Black move.
- **Recommended fix:** Allow both colors when `ActiveMode == GameModeType.LocalPassAndPlay`.
- **Dependencies/risks:** Low.
- **Runtime validation required:** Yes.

#### `GAME-C04` — Threefold repetition is 100% broken (3 compounding bugs)
- **Severity:** Critical | **Status:** Confirmed | **Module:** Chess Engine
- **File path:** `Assets/_Project/Scripts/Chess/Engine/ChessEngine.cs:75-76,142,163`; `Assets/_Project/Scripts/Chess/Engine/PositionHistory.cs:46-66`
- **Relevant class/method:** `DrawReason`, `TryMakeMove`, `TryUndoMove`
- **Description:** (1) Stores full `CurrentFEN` including half-move & full-move counters (positions never match); (2) records *before*-move not *after*-move (would require 4 occurrences); (3) `TryUndoMove` removes unrecorded *after*-move FEN.
- **Actual evidence:** Lines cited.
- **Impact:** Threefold repetition draws never trigger and undo inflates counts.
- **Reproduction/validation:** Play `1. Nf3 Nf6 2. Ng1 Ng8 3. Nf3 Nf6 4. Ng1 Ng8` → `IsDraw == false`.
- **Recommended fix:** Hash 4-field FEN (placement, side, castling, legal-EP-only), record initial + post-move positions, decrement leaving position on undo.
- **Dependencies/risks:** Low.
- **Runtime validation required:** No (EditMode unit test).

#### `GAME-C05` — Online double-input race & Private Room / Scheduled Lobby disconnected client+server
- **Severity:** Critical | **Status:** Confirmed | **Module:** Online / Private Room / Scheduled
- **File path:** `GameStateManager.cs:29-33,115-143`; `OnlineGameController.cs:65,129-167`; `PrivateRoomController.cs:73,269-297`; `MatchNetworkClient.cs`; `ScheduledMatchLobbyController.cs:79-95`; `ScheduleService.cs:56-249`; `Backend/MatchService/src/index.js:116-130`; `messageHandler.js:13-114`; `roomManager.js:33`; `roomSession.js:183-204`
- **Relevant class/method:** `OnSquareSelected`, `HandleRoomMessage`, `RoomManager`, `ScheduleService`
- **Description:** (1) `GameStateManager.OnSquareSelected` stays active during server-authoritative modes, applying moves locally before server confirmation; (2) `MatchNetworkClient` never forwards room messages to `RoomNetworkClient`; (3) `RoomMoveRequestedEvent` has 0 subscribers; (4) server never instantiates `RoomManager` (all room messages return `unknown_type`), `roomManager.js:33` crashes on missing `../utils`, `_createMatch` never registers a `MatchSession`; (5) `ScheduleService` Supabase calls are all TODO stubs.
- **Actual evidence:** Verified across all listed files.
- **Impact:** Online board desyncs locally on tap; Private Room and Scheduled Match features are completely non-functional.
- **Reproduction/validation:** Tap move in Online mode (both handlers fire); send `create_room` to MatchService (`unknown_type`).
- **Recommended fix:** Disable `GameStateManager.OnSquareSelected` in server-authoritative modes; wire `RoomNetworkClient`, `RoomMoveRequestedEvent`, `RoomManager` (fix `../utils`), `MatchSession`, and scheduled lobby protocol + persistence.
- **Dependencies/risks:** Coordinate with `SEC-C02`.
- **Runtime validation required:** Yes (WS integration + PlayMode).

### High Issues (`GAME-H01` – `GAME-H08`)

| ID | Status | File & Method | Summary | Recommended Fix | Runtime Val |
|---|---|---|---|---|---|
| `GAME-H01` | Confirmed | `PrivateRoomController.cs:235,365-366` | `GetWhitePlayerId()` always returns `HostPlayerId`, locking out both players when host plays Black or Random. | Store `_whitePlayerId = evt.Message.whitePlayerId` on `OnMatchStarted`. | Yes |
| `GAME-H02` | Confirmed | `OnlineGameController.cs:243-244,266-267`, `PrivateRoomController.cs:303-304,319-320`, `GameStateManager.cs:79-84` | Calls `ForceApplyMove(move)` AND `_engine.TryMakeMove(move)` twice; `ForceApplyMove` ignores `bool` return and emits `PieceMoveEvent` even if rejected. | Remove duplicate call; abort and trigger `StateSync` when `TryMakeMove` fails. | Yes |
| `GAME-H03` | Confirmed | `OfflineGameController.cs:104-135` | `TryResume` loads FEN without activating `GameStateManager` (and `StartGame` wipes FEN via `Reset()`); ignores `MoveHistoryUCI`. | Add `ResumeGame(...)` preserving FEN and replay `MoveHistoryUCI`. | Yes |
| `GAME-H04` | Confirmed | `StockfishBridge.cs:90,132-145,186-214,222-227` | EOF busy-spin loop; stale `bestmove` race without `stop`; unread stderr pipe deadlock; undisposed CTSs; unsynchronized `setoption`; 30s deep-depth timeouts. | Dedicated stdout/stderr reader thread, `stop`+await `bestmove`, `_process.HasExited`, dispose CTSs, `movetime`. | Yes |
| `GAME-H05` | Confirmed | `FallbackChessAI.cs:21,29-86,91-99` | 1-ply greedy; ignores `Difficulty`, `fen` param (reads shared `_engine`), EP, checkmate, checks, hangs; always promotes Queen. | Isolated-state negamax/alpha-beta + quiescence + PSTs scaled by `Difficulty`. | No (EditMode) |
| `GAME-H06` | Confirmed | `OnlineGameController.cs:132,158-163,270-277`, `GameStateManager.cs:104-108` | `_hasPendingMove` locks input forever if packet drops or server sends `error`; `PostMoveChecks` ends game with `winnerPlayerId = null`, making authoritative `OnlineGameOverEvent` a no-op. | Pending-move timeout/clear on error; keep server `OnlineGameOverEvent` authoritative. | Yes |
| `GAME-H07` | Confirmed | `Backend/MatchService/src/session/matchSession.js:140,169,245,279,320-335`, `messageHandler.js:77-86` | Always reports `reason: 'checkmate'` for draws; no increment, `clock_update`, or disconnect pause; accepts moves at `remaining <= 0`; `moveHistoryUCI: ''` on reconnect; hardcoded `1200` ELO; `decline_draw` unhandled. | Derive end reason from engine, enforce strict flag-fall, emit `clock_update`, handle `decline_draw`, send history & real ELO. | Yes (WS) |
| `GAME-H08` | Confirmed | `ChessEngine.cs:189-243` | `LoadPGN` parses UCI only (fails on `ExportPGN` SAN), misses castling/EP, ignores `[FEN]`, skips `1.e2e4`, ignores `TryMakeMove` failure, returns `true` on garbage. | Implement SAN parser honoring `[FEN]`, return `false` on any invalid token/move. | No (EditMode) |

### Medium & Low Issues (`GAME-M01` – `GAME-M06`, `GAME-L01` – `GAME-L03`)

- **`GAME-M01`** (Confirmed) `AITurnController.cs:96-123`, `OfflineGameController.cs:138-145`: Unhandled `OperationCanceledException` on fire-and-forget `_ = RunAIMoveAsync`; `Pause()` never cancels `FallbackChessAI`; `null` move stalls AI turn; `ParseUciMove` accepts `Length > 5` & maps invalid promos to Queen.
- **`GAME-M02`** (Confirmed) `OfflineGameController.cs:67-71,157-163`: `Resign()` uses `SideToMove` instead of `_playerColor` (resigns AI on AI turn); `OnDestroy()` unconditionally re-saves finished/deleted games; `TriggerAIIfNeeded` re-fires `GameStartedEvent`.
- **`GAME-M03`** (Confirmed) `MatchClock.cs:94-121`: Hardcodes White on start, blindly toggles side, ignores `StateSyncEvent`/`GameEndedEvent`, unconditionally resumes on `GameResumedEvent`.
- **`GAME-M04`** (Confirmed) `ChessEngine.cs:66-96,117-150`: Mate on half-move 100 returns `DrawReason = FiftyMoveRule`/`IsDraw = true`; moves still accepted after draw (`IsGameOver == true`).
- **`GAME-M05`** (Confirmed) `PgnWriter.cs:41,67,80,94-95`, `ChessEngine.cs:245-246`: Castling omits `+`/`#`; `[Result "*"]` hardcoded; Black-to-move FEN omits `1... `.
- **`GAME-M06`** (Confirmed) `OnlineGameController.cs:169-289`, `PrivateRoomController.cs:250-363`, `FenParser.cs:24-127`, `ChessBoard.cs:81-152`, `MoveGenerator.cs:133,255-275`, `ScheduleService.cs:92-315`, `roomSession.js:44,145,214-219`: Hardcoded Queen promo, missing `fenAfter` validation, lax `FenParser` & malformed-FEN edge cases (missing king false check, castling without rook/king on home square, occupied EP target), `ScheduleService` `"UTC±HH:MM"` timezone bug, `RoomSession` uncleared `_expiryTimer`/rematch validation.
- **`GAME-L01`** (Confirmed) `BoardController.cs:159,195`: Square color parity inverted (`a1` marked light instead of dark); misleading `wLight`/`bLight` names in `ChessEngine.cs:280-317`.
- **`GAME-L02`** (Confirmed) `ChessTypes.cs:87-93`: `BoardSquare.FromAlgebraic` accepts trailing chars (`"e4xyz"`).
- **`GAME-L03`** (Confirmed) `MatchClock.cs:82-88`, `AnimationSystem.cs:54,166`, `ChessEngine.cs`, `OfflineSaveManager.cs:111`: `(int)secs` truncates `0.9s` to `0:00`; `CheckmateEvent` never published; K+B+B same-color vs K not detected.

---

## Part C — Phases 5 & 6: Integration Classification Matrix

| Integration | Status | Evidence |
|---|---|---|
| Google Sign-In (Unity) | **Stubbed** | `AuthService.cs:154-174` (`Task.Delay(500)` returning `null`); no SDK |
| Supabase Auth (Unity Client) | **Stubbed** | `AuthService.cs:60-272` (all TODO / `PlayerPrefs`); `GameConfig.asset` placeholder |
| Supabase Auth (Backend / Admin) | **Real** | `MatchService/src/middleware/auth.js:24-38`, `AdminDashboard/src/lib/auth.ts:29`, `middleware.ts:62`, `login/page.tsx:26` |
| Supabase DB / RLS | **Partially Integrated** | Migrations `003`–`013` real, with gaps (`SEC-H02`, `SEC-H03`, `SEC-M01`–`M03`); live DB Unverified |
| MatchService WebSocket | **Partially Integrated (Broken Rules)** | Real `ws` + JWT, missing `chess.js` (`SEC-C02`), dead `RoomManager`/`eloCalculator` |
| MatchService Billing (`/billing/verify`) | **Partially Integrated (Broken/Unsafe)** | Missing `googleapis` (`SEC-C03`), `product_id` & atomicity bugs (`SEC-H04`) |
| Google Play Billing (Unity) | **Stubbed** | `com.unity.purchasing: 4.15.1` installed, **0 references**; `GooglePlayBillingProvider.cs` all `TODO` behind undefined `GOOGLE_PLAY_BILLING` |
| AdMob Rewarded Ads (Unity) | **Stubbed** | No plugin; `AdMobProvider.cs` behind undefined `ADMOB_ENABLED`; test IDs |
| AdMob SSV | **Absent / Stubbed** | Zero `ServerSideVerificationOptions`; no callback route; `SyncLedgerEntryAsync` fakes `ServerConfirmed = true` |
| Firebase Analytics (`AdAnalytics.cs`) | **Stubbed** | Behind undefined `FIREBASE_ENABLED`; logs to console only |
| Profile / RemoteConfig / Inventory (Unity) | **Stubbed** | Local `PlayerPrefs` / `TODO` stubs |
| AdminDashboard (Next.js 14) | **Partially Integrated (Critical Authz Flaw)** | Live DB on 7 pages (**missing `is_admin`!**), 5 static mock pages (`ads`/`coins`/`revenue`/`rooms`/`settings`) |

---

## Part D — Phases 5 & 6 Itemized Issues (`SEC-*`)

### Critical Issues

#### `SEC-C01` — `AdminDashboard` `/dashboard/*` pages bypass `is_admin` while using `SUPABASE_SERVICE_ROLE_KEY`
- **Severity:** Critical | **Status:** Confirmed | **Module:** AdminDashboard Authorization
- **File path:** `Backend/AdminDashboard/src/middleware.ts:62-70`; `src/app/dashboard/{page,players/page,matches/page,reports/page,analytics/page,catalog/page,support/page}.tsx`
- **Relevant class/method:** `middleware`, dashboard Server Components
- **Description:** `middleware.ts` checks `supabase.auth.getUser(token)` only — **never `profiles.is_admin`**. All 7 Server Component pages call `getServiceClient()` (bypassing RLS) without verifying `is_admin`.
- **Actual evidence:** Confirmed lines (note `/api/admin/*` routes *do* call `getAdminUser(token)`).
- **Impact:** Any regular signed-in player can set cookie `admin-token=<own_jwt>` and read all players, matches, reports, ad stats, and inventory counts.
- **Reproduction/validation:** Authenticate non-admin staging player, load `/dashboard/players` with `admin-token` cookie → renders full table.
- **Recommended fix:** Add shared `requireAdminPage()` calling `getAdminUser(token)` and invoke it in `dashboard/layout.tsx` AND every `/dashboard/*` Server Component before calling `getServiceClient()`.
- **Dependencies/risks:** Low.
- **Runtime validation required:** Yes (staging test with normal player vs admin).

#### `SEC-C02` — `chess.js` missing from `MatchService` dependencies → silently accepts ALL moves
- **Severity:** Critical | **Status:** Confirmed (absent from `package.json` & lockfile; live deploy Unverified) | **Module:** MatchService Rules Authority
- **File path:** `Backend/MatchService/package.json:13-18`; `Backend/MatchService/src/chess/chessRules.js:14-36,56-68`
- **Relevant class/method:** `ServerChessEngine.applyMove`
- **Description:** `require('chess.js')` fails and falls back silently to an accept-all dev stub returning `{ ok: true, fenAfter: this._fen, uciMove }` with `isGameOver = false`, `turn = 'w'`.
- **Actual evidence:** `chess.js` absent from `package.json`, `package-lock.json`, and `node_modules/`.
- **Impact:** Complete bypass of server-side chess validation, turn order, and match completion.
- **Reproduction/validation:** Call `applyMove('e1e8')` → `{ ok: true }`.
- **Recommended fix:** Add pinned `chess.js` to `dependencies`, commit lockfile, and throw on startup in production if missing.
- **Dependencies/risks:** Verify API compatibility (`chess.js` v1.x vs v0.13).
- **Runtime validation required:** Yes (unit + WS test).

#### `SEC-C03` — `googleapis` missing from `MatchService` + non-prod stub mints unlimited coins
- **Severity:** Critical | **Status:** Confirmed (`googleapis` absent from `package.json`/lockfile; live `NODE_ENV` Unverified) | **Module:** Billing Security
- **File path:** `Backend/MatchService/package.json:13-18`; `Backend/MatchService/src/billing/verifyPurchase.js:19-24,213-217`
- **Relevant class/method:** `createVerifyPurchaseHandler`
- **Description:** `googleapis` is absent (confirmed by `node test/verifyPurchase.test.js` logging `googleapis not installed — verification in stub mode (non-production only)`). In `NODE_ENV=production` every purchase returns `503`. When `NODE_ENV !== 'production'`, any authenticated user can POST `purchaseToken: "stub-anything"` to mint unlimited real coins via `fulfill_coin_purchase`.
- **Actual evidence:** Runtime log from unit test + lines 19–24, 213–217.
- **Impact:** Total billing outage in prod; unlimited coin minting vulnerability in staging/misconfigured deploys.
- **Reproduction/validation:** POST `/billing/verify` with `{ productId: 'coins_2000', purchaseToken: 'stub-1' }` when `NODE_ENV !== 'production'`.
- **Recommended fix:** Add `googleapis` to `dependencies` and remove runtime `stub-`/`mock-` bypass (use DI in tests only).
- **Dependencies/risks:** Requires Google Cloud service account + Play Developer API setup.
- **Runtime validation required:** Yes (Play Console license test).

### High Issues (`SEC-H01` – `SEC-H06`)

| ID | Status | File & Method | Summary | Recommended Fix | Runtime Val |
|---|---|---|---|---|---|
| `SEC-H01` | Confirmed | `login/page.tsx:15-17,35-37`; `api/admin/players/[id]/ban/route.ts:8-30`; `api/admin/reports/[id]/action/route.ts:8-31`; `api/admin/config/route.ts:40-84`; `dashboard/{players,reports,support}/page.tsx` | `admin-token` cookie lacks `HttpOnly` & `Secure` (XSS/MITM exposure); `GET` routes mutate DB state via `<a href>` (CSRF/prefetch); `POST /config` lacks Origin/CSRF check. | Server-side `POST /api/admin/login` setting `HttpOnly; Secure; SameSite=Strict` cookie; convert `ban`/`action` to `POST` with Origin/CSRF check. | Yes |
| `SEC-H02` | Confirmed | `Backend/SupabaseSchema/006_ad_ledger.sql:38-44` | `ad_counts_today` view omits `WITH (security_invoker = true)` → bypasses RLS on `ad_ledger`, exposing every player's `player_id` and ad counts to `anon`/`authenticated`. | Recreate with `WITH (security_invoker = true)` and `REVOKE ALL FROM PUBLIC, anon`. | Yes (staging SQL) |
| `SEC-H03` | Confirmed | `Backend/SupabaseSchema/012_security_rls_hardening.sql:107-121` | `protect_inventory_ownership_columns()` never checks `OLD.ownership_state` → lets `TrialActive` row be updated directly to permanent `Owned` via PostgREST. Also lacks `request.jwt.claims` JSON role fallback. | Reject `OLD.ownership_state = 'TrialActive' AND NEW.ownership_state = 'Owned'`; extract `v_role` consistently with `013`. | Yes (pgTAP + staging) |
| `SEC-H04` | Confirmed | `Backend/MatchService/src/billing/verifyPurchase.js:130-165,225-242,298-323` | Pre-check ignores `product_id` mismatch (replay cheap token for bundle) and Supabase `{ error }`; non-consumable upsert ignores inventory errors; canceled upsert conflicts only on `transaction_id`; **no `acknowledge`/`consume` or `consumptionState` check** (Google auto-refunds after 3 days!); **no RTDN/voided-purchases revocation**. | Verify `existingByToken.product_id === productId`; atomic non-consumable RPC; check `{ error }`; server acknowledge/consume; RTDN + voided-purchases job. | Yes (Play test) |
| `SEC-H05` | Confirmed | `login/page.tsx:58-64`; `api/admin/config/route.ts:55-59`; `011_app_config.sql:16-19` | `login/page.tsx` redirects to `/dashboard` on HTTP 500 and skips `signOut()` on 401/403; `POST /api/admin/config` writes arbitrary keys/values into world-readable (`USING (true)`) `app_config` (risking secret leaks if SMTP etc. added). | Reject HTTP 500, call `signOut()`, allowlist+validate config keys, never store secrets in `app_config`. | Yes |
| `SEC-H06` | Confirmed | `AuthService.cs:60-272,290-296`; `AuthManager.cs:88-96`; `CoinWallet.cs`; `DailyRewardService.cs`; `PostMatchRewardController.cs`; `RewardedAdService.cs:85-237`; `InventoryService.cs:130-156`; `GooglePlayBillingProvider.cs`; `AdMobProvider.cs` | Google Sign-In, Supabase client Auth, Play Billing, AdMob SDK, and AdMob SSV are **all stubbed/absent**; `AuthService.RestoreSessionAsync` restores `KEY_GUEST_ID` in release builds; tokens/coins/rewards/inventory live in plaintext `PlayerPrefs`; `RewardedAdService` never credits `VirtualCoins` (0 coins awarded) and fakes `ServerConfirmed = true`. | Integrate real SDKs + encrypted token storage; remove release guest restore; move wallet/daily/post-match/ad-SSV authority to Supabase RPCs. | Yes (device + staging) |

### Medium & Low Issues (`SEC-M01` – `SEC-M06`, `SEC-L01` – `SEC-L03`)

- **`SEC-M01`** (Confirmed) `013_billing_wallet_fulfillment.sql:128-221`: `fulfill_coin_purchase` does not reject `revoked` rows (could re-credit coins); multi-replica unique conflict returns HTTP `500` instead of `200 cached: true`; no Postgres product→coins table or ceiling.
- **`SEC-M02`** (Confirmed) `SETUP_RUN_THIS_IN_SUPABASE.sql:44-67,139-145`; `013:48-63`; `014_staging_admin_provisioning_trigger.sql`: Re-running `SETUP` removes `coin_balance` protection; `handle_new_user()` username collision blocks signups; `013` insert trigger omits rating/games resets; migration drift vs `security_rls_pgtap.sql` (`42501` vs `P0001`); `014` staging-only trigger must NOT hit prod; unused write grants not revoked on several tables.
- **`SEC-M03`** (Confirmed) `004_scheduled_invites.sql:47-53`, `008_competitive.sql:90-91`, `009_social.sql:29-31,65`: Missing `WITH CHECK`/transition guards (sender can self-accept friend requests; parties can rewrite invite fields; tournament registration bypasses status/cap; no length cap on `player_reports.details`).
- **`SEC-M04`** (Confirmed) `AdminDashboard/src/{middleware.ts:38-74, lib/auth.ts:31-54, app/api/admin/config/route.ts:26-72}`: Temporary diagnostic logs print `projectRef`, `anonFp`, `svcKeyFp` (SHA-256 prefix of **`SUPABASE_SERVICE_ROLE_KEY`**), and raw Supabase error fields; all 3 routes ignore `admin_audit_log.insert` `{ error }`.
- **`SEC-M05`** (Confirmed) `Backend/MatchService/src/{index.js:19-39,107-146, messageHandler.js:14-41, matchSession.js:223-305, billing/verifyPurchase.js:89,102-121}`: Proxy-unaware IP rate limit; no WS rate limit/origin check (Supabase Auth DoS); unbounded `timeControl` buckets; `_endGame()` never calls `sessions.endSession()` or clears `_reconnectTimers` (memory leak); no server entry-fee/payout logic; missing type/length validation on billing inputs; `_persistResult` creates new Supabase client per match & ignores `{ error }`.
- **`SEC-M06`** (Confirmed) `PurchaseService.cs:152-261,329`; `WebSocketClient.cs:87-102`; `MatchNetworkClient.cs:168-259`: `ProcessPendingAsync` ignores `Pending` state & duplicates records; ack/consume returns ignored; `HandleRevocation` dead; dev bypass skips verification; `WebSocketClient` lacks send lock/`wss://` enforcement/receive cap; `MatchNetworkClient` drops room msgs.
- **`SEC-L01`** (Confirmed) `AdminDashboard/next.config.js`, `MatchService/src/index.js`: No CSP, `X-Frame-Options`, `X-Content-Type-Options`, `Referrer-Policy`, HSTS, or OPTIONS handler.
- **`SEC-L02`** (Confirmed) `AdminDashboard/src/app/dashboard/`: 5 pages pure mock UI (`ads`, `coins`, `revenue`, `rooms`, `settings`); `dashboard/page.tsx` returns fake metrics on catch; `players/page.tsx:78` shows `p.rating` under `"Coins"`; `matches/page.tsx` uses `Math.random()`; `support/page.tsx` hardcodes `"player@gmail.com"`; no logout button.
- **`SEC-L03`** (Confirmed) `roomManager.js:32` (broken `require('../utils')`), unused `eloCalculator.js:102-125` (non-atomic, ignores errors), `004_scheduled_invites.sql:61` (`update_updated_at` missing `SET search_path = public`), `013:237` (exposes `purchase_token` in own SELECT), `PurchaseService.cs:329` (`EscapeJson` incomplete), `SETUP` comment mentions project ref; Next.js `14.2.29` CVE status **Unverified** offline.
