# VKing Chess — Stage 2 Core Chess Gameplay, Rules Engine & AI Report

**Project Root:** `E:\User V\Projects\Vk_Chess`  
**Unity Version:** `6000.3.29f1 (96d2fe17529c)` *(verified installed & running as PID `19248`)*  
**Date:** 2026-12-29  
**Stage 2 Status:** **`COMPLETE — LOCAL IMPLEMENTATION, UNITY VERIFICATION PENDING`**  
**Stage 3 Status:** **`NOT STARTED`** *(awaiting Unity refresh/test run and explicit approval)*

---

## 1. Initial Audit Findings

Before editing any file, we audited all runtime files in `Assets/_Project/Scripts/{Chess,AI,Board,GameModes}/`, existing EditMode tests (`Phase05_ChessRulesTests.cs`, `Phase06_OfflineAITests.cs`, `QA_ChessRulesE2E.cs`, `Phase11_MarketplaceTests.cs`), and `Backend/MatchService/src/chess/chessRules.js` (`chess.js ^1.4.0`).

Verified defects matched the Stage 0/codebase audit (`Docs/CodeAudit/VKING_GAMEPLAY_AND_BACKEND_AUDIT.md`):

- **`GAME-C02`:** `GameStateManager.OnSquareSelected` constructed `new ChessMove(from, to)` with `SpecialMoveType.None`, blocking castling, en passant, and promotion in offline play.
- **`GAME-C03`:** `OfflineGameController.StartPassAndPlay()` called `BeginGame(ChessColor.White)`, permanently locking Black out in Local Pass-and-Play.
- **`GAME-C04`:** Threefold repetition was completely broken: stored full 6-field FEN (including move counters), recorded *before*-move instead of initial + *post*-move, and removed the unrecorded *after*-move key on undo.
- **`GAME-C05`:** `GameStateManager.OnSquareSelected` remained active during server-authoritative online modes (double-input race).
- **`GAME-H02`:** `OnlineGameController` (lines 243–244, 265–266) and `PrivateRoomController` (lines 303–304, 318–319) called `_engine.TryMakeMove` a second time after `GameStateManager.ForceApplyMove`, which previously ignored the `bool` return value.
- **`GAME-H03`:** `OfflineGameController.TryResume` loaded FEN without activating `GameStateManager` and ignored `MoveHistoryUCI`.
- **`GAME-H04`:** `StockfishBridge` busy-spun on EOF (`line == null continue`), did not guard `_process.HasExited`, and leaked linked/timeout `CancellationTokenSource` instances.
- **`GAME-H05`:** `FallbackChessAI` was a 1-ply greedy stub ignoring `Difficulty`, the `fen` parameter (read shared `_engine`), checkmates, en passant, and underpromotions.
- **`GAME-H08`:** `ChessEngine.LoadPGN` only parsed UCI strings, missed castling/EP, ignored `[FEN]`, ignored illegal moves, and returned `true` on garbage.
- **`GAME-M01`:** `AITurnController` had unhandled `OperationCanceledException` on fire-and-forget `_ = RunAIMoveAsync`, never cancelled `FallbackChessAI` on pause, and `ParseUciMove` accepted length > 5 and mapped invalid promotion chars to Queen.
- **`GAME-M02`:** `OfflineGameController.Resign()` resigned `SideToMove` instead of `_playerColor` in Vs AI; `OnDestroy()` re-saved finished games; `TriggerAIIfNeeded` re-published `GameStartedEvent`.
- **`GAME-M04`:** Mate delivered at halfmove clock `100` returned `DrawReason.FiftyMoveRule` / `IsDraw = true`; moves were still accepted after draws; no distinction existed between claimable draws (50-move, threefold) and automatic draws (75-move, fivefold, insufficient material, stalemate).
- **`GAME-M05`:** `PgnWriter` omitted `+`/`#` on castling, omitted `1... ` for Black-to-move start FENs, and hardcoded `[Result "*"]`.
- **`GAME-M06`:** `FenParser` lacked strict rank-width, castling-flag, EP-rank/emptiness, and clock validation; `MoveGenerator` did not verify king/rook home squares on castling or explicitly reject king-capture targets; `ChessBoard.Attacks`/`IsAttackedBy` lacked `!IsValid` guards.
- **`GAME-L01`:** `BoardController` marked `a1` (`(0+0) % 2 == 0`) as light instead of dark.
- **`GAME-L02`:** `BoardSquare.FromAlgebraic` accepted strings longer than 2 chars (e.g., `"e4xyz"`).
- **`GAME-L03`:** `CheckmateEvent` and `StalemateEvent` were never published by `GameStateManager`.

---

## 2. Existing Implementation Retained

The existing pure-C# engine (`Assets/_Project/Scripts/Chess/`) was **retained and hardened** rather than rewritten, because it is already cleanly decoupled from Unity UI/animations, matched `IChessEngine`, and passed all 445/445 Stage 1 EditMode tests.

- Retained classes/APIs: `IChessEngine`, `ChessEngine`, `ChessBoard`, `GameState`, `MoveGenerator`, `MoveExecutor`, `PositionHistory`, `FenParser`, `PgnWriter`, `BoardSquare`, `ChessPiece`, `ChessMove`, `AIDifficulty`, `AIDifficultyConfig`, `IChessAI`, `FallbackChessAI`, `StockfishBridge`, `AITurnController`, `GameStateManager`, `OfflineGameController`.
- Legacy compatibility preserved: `FenParser.Parse` still permits kingless test FENs (e.g., `Phase05_ChessRulesTests` line 256/267 `4r3/8/8/8/8/8/8/R3K2R w KQ - 0 1`), while exposing `FenParser.HasValidKings(board)` for strict callers and AI search.

---

## 3. Architecture Changes

Clear separation of responsibilities is maintained:

- **Pure-C# Rules & Board Engine (`Chess/`, zero Unity dependencies):** authoritative board state, Zobrist hashing, FIDE 4-field repetition key, reversible zero-alloc `ApplyMoveInPlace`/`UnmakeMoveInPlace`, fast `Perft`, strict FEN/SAN/UCI/PGN serialization, claimable vs automatic draws, captured-piece tracking, resignation, timeout, and atomic rollback on failed `LoadPGN`/`ReplayFromMoves`.
- **Offline AI (`AI/FallbackChessAI.cs`, zero Unity dependencies):** operates strictly on an isolated board parsed from `fen`, runs off-thread via `Task.Run` (with synchronous option for deterministic tests), never mutates caller state, supports cancellation and all 6 difficulty tiers.
- **Session Controller (`Chess/GameStateManager.cs`):** delegates special-move resolution to `ChessEngine`, supports Local Pass-and-Play both-sides play, ignores taps in server-authoritative modes, pauses cleanly, publishes `CheckmateEvent`/`StalemateEvent`/`PromotionRequestedEvent`, and validates `ForceApplyMove`.
- **Mode Controllers (`OfflineGameController`, `OnlineGameController`, `PrivateRoomController`):** clean AI teardown/cancellation, atomic resume with UCI replay, accurate resignation color, no duplicate `TryMakeMove` calls after `ForceApplyMove`.
- **Presentation (`BoardController`):** official square color parity (`a1` dark, `h1` light) via `ChessBoard.IsLightSquare`.

---

## 4. Files Created

- [Stage2_ChessEngineAndAITests.cs](file:///e:/User%20V/Projects/Vk_Chess/Assets/_Project/Tests/EditMode/Stage2_ChessEngineAndAITests.cs) — Perft (StartPos D1–D4, Kiwipete D1–D3, Pos 3–5), strict parsing, rules, draws, repetition, SAN/PGN round-trip, replay, AI tests, and Stage 0/2 regression tests. *(Unity will auto-generate `.meta` on refresh.)*
- [VKING_STAGE2_GAMEPLAY_REPORT.md](file:///e:/User%20V/Projects/Vk_Chess/Docs/CodeAudit/VKING_STAGE2_GAMEPLAY_REPORT.md) — this report.

---

## 5. Files Modified

- [ChessTypes.cs](file:///e:/User%20V/Projects/Vk_Chess/Assets/_Project/Scripts/Chess/ChessTypes.cs) — `SeventyFiveMoveRule`, `FivefoldRepetition`, `GameTerminationState`, strict 2-char `FromAlgebraic`, `ToUci`, `TryParsePromotionChar`, value equality.
- [ChessBoard.cs](file:///e:/User%20V/Projects/Vk_Chess/Assets/_Project/Scripts/Chess/Engine/ChessBoard.cs) — `CopyFrom`, bounds-safe indexer, `IsLightSquare`, invalid-square guards on `Attacks`/`IsAttackedBy`, deterministic 64-bit Zobrist hashing, `BuildPlacementKey`.
- [PositionHistory.cs](file:///e:/User%20V/Projects/Vk_Chess/Assets/_Project/Scripts/Chess/Engine/PositionHistory.cs) — FIDE 4-field canonical `BuildRepetitionKey` (EP included only if legally capturable), `UndoEntry` storing captured piece + pushed key, `IsFivefoldRepetition`.
- [MoveExecutor.cs](file:///e:/User%20V/Projects/Vk_Chess/Assets/_Project/Scripts/Chess/Engine/MoveExecutor.cs) — reversible `MoveUndo`, `ApplyMoveInPlace`, `UnmakeMoveInPlace`.
- [MoveGenerator.cs](file:///e:/User%20V/Projects/Vk_Chess/Assets/_Project/Scripts/Chess/Engine/MoveGenerator.cs) — king-capture prevention, castling king/rook home-square checks, EP target & opposing-pawn checks, valid promotion check, zero-alloc pawn loop & `GenerateLegalMovesInto`, `HasLegalEnPassantCapture`, `Perft`.
- [FenParser.cs](file:///e:/User%20V/Projects/Vk_Chess/Assets/_Project/Scripts/Chess/Notation/FenParser.cs) — strict validation (4–6 fields, 8 ranks × 8 squares, digits `1–8`, unique `KQkq`, EP rank/emptiness, `halfMove >= 0`, `fullMove >= 1`), `HasValidKings`.
- [PgnWriter.cs](file:///e:/User%20V/Projects/Vk_Chess/Assets/_Project/Scripts/Chess/Notation/PgnWriter.cs) — castling `+`/`#`, Black-to-move `1... `, auto-derived `[Result]`, `ExportSanMoves`, full `TryParseSan` parser.
- [ChessEngine.cs](file:///e:/User%20V/Projects/Vk_Chess/Assets/_Project/Scripts/Chess/Engine/ChessEngine.cs) — initial + post-move repetition tracking, captured pieces list, mate precedence, claimable vs automatic draws (`IsClaimableDraw`, `IsAutomaticDraw`, `ClaimDraw`), `Resign`, `DeclareTimeout`, `TerminationState`, `TryResolveMove`, `TryParseUciMove`, `TryMakeUciMove`, `ReplayFromMoves`, fixed `K+B+B` same-color insufficient material, full SAN+UCI `LoadPGN` with comments/variations/rollback, clean convenience API (`ExportFen`, `ImportFen`, `ExportMoveHistory`, `ExportSanHistory`, `GetMoveSan`, `GetLegalMoves`, `GetLegalMovesFromSquare`, `GetGameResult`, `IsColorInCheck`, `GetRepetitionKey`, `GetRepetitionCount`, `GetZobristHash`).
- [FallbackChessAI.cs](file:///e:/User%20V/Projects/Vk_Chess/Assets/_Project/Scripts/AI/FallbackChessAI.cs) — upgraded to isolated Negamax + Alpha-Beta + Quiescence + Iterative Deepening + fixed-size Zobrist TT + killer moves + MVV-LVA + PST/positional eval + deterministic mode + cancellation + `IDisposable`.
- [AITurnController.cs](file:///e:/User%20V/Projects/Vk_Chess/Assets/_Project/Scripts/AI/AITurnController.cs) — safe async try/catch/finally, CTS disposal, `CancelPendingMove`, `TriggerAIMoveIfAITurn`, pause/resume hooks, `AIThinkingStartedEvent`/`EndedEvent`, strict `ParseUciMove` (length 4–5, valid promo only), legality check before `ForceApplyMove`.
- [StockfishBridge.cs](file:///e:/User%20V/Projects/Vk_Chess/Assets/_Project/Scripts/AI/StockfishBridge.cs) — EOF & `HasExited` guards, `using` disposal for timeout/linked CTSs, `_thinkingCts` disposed in `Dispose()`.
- [GameStateManager.cs](file:///e:/User%20V/Projects/Vk_Chess/Assets/_Project/Scripts/Chess/GameStateManager.cs) — `ResolveMove`/`SelectPromotion`, `ResumeGame`, `IsPaused`, Pass-and-Play both colors, server-authoritative tap exclusion, `bool ForceApplyMove`, `CheckmateEvent`/`StalemateEvent`/`PromotionRequestedEvent`, clean selection reset.
- [OfflineGameController.cs](file:///e:/User%20V/Projects/Vk_Chess/Assets/_Project/Scripts/GameModes/Offline/OfflineGameController.cs) — synchronous engine init, `TryResume` with `MoveHistoryUCI` replay + `ResumeGame`, cancels active AI on pause/restart/end/destroy, resigns `_playerColor` in Vs AI, prevents saving ended games on `OnDestroy`.
- [BoardController.cs](file:///e:/User%20V/Projects/Vk_Chess/Assets/_Project/Scripts/Board/BoardController.cs) — fixed square color parity using `ChessBoard.IsLightSquare` (`a1` dark).
- [OnlineGameController.cs](file:///e:/User%20V/Projects/Vk_Chess/Assets/_Project/Scripts/GameModes/Online/OnlineGameController.cs) — removed duplicate `_engine.TryMakeMove` after `ForceApplyMove`.
- [PrivateRoomController.cs](file:///e:/User%20V/Projects/Vk_Chess/Assets/_Project/Scripts/GameModes/PrivateRoom/PrivateRoomController.cs) — removed duplicate `_engine.TryMakeMove` after `ForceApplyMove`.
- [VKING_CHESS_PHASE_TRACKER.md](file:///e:/User%20V/Projects/Vk_Chess/Docs/CodeAudit/VKING_CHESS_PHASE_TRACKER.md) — updated Stage 2 status and evidence.

---

## 6. Chess Rules Implemented & Verified

- All 6 piece movements, ray blocking, captures, friendly capture rejection, explicit king-capture prevention.
- Pins (orthogonal, diagonal, horizontal en passant rank pin), check, double check, checkmate (takes precedence over 50-move/draw counters), stalemate.
- Castling (kingside/queenside, king on `e1`/`e8`, rook on corner, empty path, not in check, transit/landing squares safe, `b1`/`b8` attack allowed, rights lost on king/rook move or rook capture).
- En passant (creation, immediate capture, expiration, legality only when exposed EP capture exists for repetition key).
- Promotion (`Q`, `R`, `B`, `N`; invalid pieces rejected).
- **Draws clearly distinguished:**
  - *Automatic (`IsAutomaticDraw = true`, `IsGameOver = true`, blocks moves):* Stalemate, Insufficient Material (`K vs K`, `K+N vs K`, same-color bishops including `K+B vs K`, `K+B vs K+B`, `K+B+B` same-color vs `K`), 75-move rule (`halfMove >= 150`), 5-fold repetition (`count >= 5`).
  - *Claimable (`IsClaimableDraw = true`, `IsDraw = true`, game continues unless `ClaimDraw()` called):* 50-move rule (`100 <= halfMove < 150`), 3-fold repetition (`3 <= count < 5`).
  - *Manual termination:* `Resign(color)`, `DeclareTimeout(color)`.
- Full undo (board, captures, promotion, castling, EP, castling rights, half/full move clocks, repetition counts, termination state).
- Full FEN import/export, UCI, SAN (captures, check `+`, mate `#`, castling `+`/`#`, promotion, disambiguation), PGN export/import (SAN & UCI, `[FEN]`, comments, variations, rollback on invalid input), and `ReplayFromMoves`.

---

## 7. AI Implementation Details

`FallbackChessAI` (`Assets/_Project/Scripts/AI/FallbackChessAI.cs`) is a pure-C#, self-contained search engine using:
- **Search:** Negamax + Alpha-Beta pruning + Iterative Deepening + Quiescence search (captures & promotions)
- **Ordering:** TT best move → MVV-LVA captures → promotions → 2 killer moves per ply → castling
- **Transposition Table:** fixed `32,768`-entry struct array (`~768 KB`), deterministic SplitMix64 Zobrist keys, mate-score ply normalization
- **Evaluation (centipawns):** Material (`P=100, N=320, B=330, R=500, Q=900`), tapered midgame/endgame PSTs (center control, knight/bishop development, pawn advancement, king safety), bishop pair (`+30`), doubled (`-12`) & isolated (`-10`) pawn penalties, castling-rights retention incentive in opening
- **Safety & Threading:** isolated board parsed from FEN, zero Unity API calls in search loops, `Task.Run` off-thread execution, node/time cutoffs checked every node/256 nodes, clean `CancellationToken` + `Stop()` + `IDisposable`, deterministic mode (`Deterministic = true` + seed).
- **Strength disclaimer:** Practical mobile fallback AI — **not** grandmaster strength. Native Stockfish binaries remain absent (`GAME-C01`), pending licensing/bundling decision in Stage 5.

---

## 8. Difficulty Levels & Standalone Desktop Benchmarks

| Difficulty | Max Depth | Max Nodes | Time Limit | Noise (non-det.) | Quiescence | Positional Eval | StartPos Move (det.) | Nodes | Desktop Time |
|---|---:|---:|---:|---:|---|---|---|---:|---:|
| Beginner | 1 | 2,000 | 200 ms | 120 cp | No | No | `a2a3` | 20 | 1 ms |
| Easy | 2 | 12,000 | 400 ms | 45 cp | No | Yes | `b1c3` | 83 | 1 ms |
| Medium | 3 | 40,000 | 800 ms | 15 cp | Yes | Yes | `b1c3` | 1,227 | 11 ms |
| Hard | 4 | 100,000 | 1,500 ms | 0 cp | Yes | Yes | `b1c3` | 3,772 | 56 ms |
| Expert | 5 | 160,000 | 2,000 ms | 0 cp | Yes | Yes | `b1c3` | 23,336 | 233 ms |
| Master | 6 | 250,000 | 3,000 ms | 0 cp | Yes | Yes | `b1c3` | 89,864 | 1,067 ms |

*Expected mid-range Android phone performance:* ~2×–4× desktop times, safely capped by per-level `TimeLimitMs` and `MaxNodes` off the main thread. (`AIDifficultyConfig` depths/skill levels remain unchanged for Stockfish compatibility and `Phase06_OfflineAITests`.)

---

## 9. Perft Results (Executed via Real Repo Sources, C# 9.0, Release)

Total Perft execution time: **`549 ms`**.

| Position | Depth | Expected | Actual | Time | Result |
|---|---:|---:|---:|---:|---|
| Starting Position | 1 | 20 | **20** | 19 ms | **PASS** |
| Starting Position | 2 | 400 | **400** | 6 ms | **PASS** |
| Starting Position | 3 | 8,902 | **8,902** | 72 ms | **PASS** |
| Starting Position | 4 | 197,281 | **197,281** | 303 ms | **PASS** |
| Kiwipete | 1 | 48 | **48** | 0 ms | **PASS** |
| Kiwipete | 2 | 2,039 | **2,039** | 1 ms | **PASS** |
| Kiwipete | 3 | 97,862 | **97,862** | 67 ms | **PASS** |
| Position 3 | 1 | 14 | **14** | 0 ms | **PASS** |
| Position 3 | 2 | 191 | **191** | 0 ms | **PASS** |
| Position 3 | 3 | 2,812 | **2,812** | 1 ms | **PASS** |
| Position 4 | 1 | 6 | **6** | 0 ms | **PASS** |
| Position 4 | 2 | 264 | **264** | 0 ms | **PASS** |
| Position 4 | 3 | 9,467 | **9,467** | 7 ms | **PASS** |
| Position 5 | 1 | 44 | **44** | 0 ms | **PASS** |
| Position 5 | 2 | 1,486 | **1,486** | 0 ms | **PASS** |

---

## 10. Standalone C# Unit & AI Test Results

Executed via temporary harness outside the repo (`scratch/Stage2Harness`, `.NET 11` SDK compiling with `<LangVersion>9.0</LangVersion>` directly against the 13 pure-C# repository source files):

- **Total:** **`89 PASSED, 0 FAILED`** (exit code `0`)
  - 15/15 Perft reference checks
  - Square color parity, strict algebraic parsing, strict FEN validation
  - Friendly capture / king capture / missing rook / queenside `b1`-attacked castling / EP horizontal pin / 4 promotions / invalid promotion rejection
  - Captured pieces tracking & undo
  - Mate@100 precedence, threefold claimable + undo + fivefold automatic, EP-legality repetition key, 50-move claimable + `ClaimDraw()`, 75-move automatic, `K+B+B` same-color vs opposite-color bishops, resignation & timeout
  - Ruy Lopez PGN export/load round-trip, `O-O+` check suffix, Black-start `1... `, bad PGN rejection/rollback, `ReplayFromMoves` rollback
  - Legacy `Phase05`/`QA` regression positions
  - AI mate-in-1 (`Ra8#`), determinism, `(none)` on checkmate/stalemate, cancellation, all 6 difficulty benchmarks, 16-ply AI self-play legality

*(Note: Unity-dependent `Stage2_ChessEngineAndAITests.cs` methods referencing `AITurnController`, `GameStateManager`, `InventoryService`, and `UnityEngine.Application` could not be executed in the standalone harness; see Section 11.)*

---

## 11. Unity Compilation & EditMode Results

### Post-Implementation Unity Compilation Errors Fixed (2026-12-29)
When Unity `6000.3.29f1` (PID `19248`) compiled Stage 2 (`Editor.log` lines 6648–6670), exactly **3 namespace-resolution errors** were reported (and no other `CS` errors):

1. `Assets/_Project/Scripts/AI/FallbackChessAI.cs(109,68)` — `CS0234`: `Environment.TickCount` resolved to sibling namespace `ChessRealms.Environment` instead of `System.Environment`. **Fixed:** changed to `System.Environment.TickCount`.
2. `Assets/_Project/Scripts/AI/FallbackChessAI.cs(329,69)` — `CS0234`: same `ChessRealms.Environment` shadowing. **Fixed:** changed to `System.Environment.TickCount`.
3. `Assets/_Project/Scripts/GameModes/Offline/OfflineGameController.cs(148,52)` — `CS0103`: `Notation.FenParser.StartFen` failed because `using ChessRealms.Chess;` does not import child namespace `ChessRealms.Chess.Notation`. **Fixed:** added `using ChessRealms.Chess.Notation;` and used `FenParser.StartFen`.

- *(Why the standalone harness missed these earlier: `EnvironmentController.cs` was not included in the pure-C# harness, so `ChessRealms.Environment` did not shadow `System.Environment` there.)*
- **Re-scan for sibling namespace shadowing:** `0` remaining unqualified `Environment.` / `Notation.` references across `Chess/`, `AI/`, `GameModes/`, `Board/`, and `Stage2_ChessEngineAndAITests.cs`.
- **Unity `6000.3.29f1` Recompilation after fix:** **`PENDING`** — PID `19248` still holds `E:\User V\Projects\Vk_Chess\Temp\UnityLockfile`; `Editor.log` last updated at `2026-12-29T12:10:32+05:30` (before these 2 edits).
- **Unity EditMode Test Runner (`445` existing + `Stage2_ChessEngineAndAITests`):** **`PENDING`** — must be run inside the open Unity `6000.3.29f1` Editor after recompiling.
- **Static checks executed on Unity-dependent modified files:**
  - Runtime `UnityEditor.*` unguarded references: **`0`**
  - `CoinWallet` / `RewardedAdService` / `PurchaseService` references inside `Chess/` and `AI/`: **`0`**
  - Duplicate `ForceApplyMove` + `TryMakeMove` calls across `GameModes/`: **`0`**
  - Balanced braces `{`/`}` across all 8 modified/created Unity-dependent `.cs` files: **`8/8 match=True`**
  - `Phase03_BoardEnvironmentTests.cs` check: no test asserts inverted `a1` light parity.

---

## 12. Backend `chess.js 1.4.0` Compatibility Results

1. **`Backend/MatchService` Jest suite (`npm test -- --no-cache`):** **`3/3 suites, 40/40 tests PASS`** (`verifyPurchase.test.js`, `chessRules.test.js`, `eloCalculator.test.js`).
2. **Cross-engine comparison (`scratch/check_compat.js` comparing real C# engine dump vs `chess.js 1.4.0`):**
   - **Legal move sets:** **`10/10` EXACT match** (StartPos `20`, Kiwipete `48`, Pos 3 `14`, Pos 4 `6`, Pos 5 `44`, EP horizontal pin `6`, `b1`-attacked queenside castle `16`, Mate@100 `0`, `K+B+B` same-color `15`, `K+B+B` opposite-color `26`).
   - **State flags (`isCheckmate`, `isStalemate`, `isDraw`):** **`9/10` exact, `1` documented discrepancy:**
     - `7k/6Q1/5K2/8/8/8/8/8 b - - 100 60` (checkmate at halfmove clock `100`):
       - **C# engine:** `{ mate: true, stale: false, draw: false }` *(FIDE-correct)*
       - **`chess.js 1.4.0`:** `{ mate: true, stale: false, draw: true }` *(`chess.js` `isDraw()` does not suppress draw when `isCheckmate()` is true; however `ServerChessEngine.getResult()` checks `isCheckmate()` first and still returns `'WhiteWins'`.)*

---

## 13. Security Regression Results

- Stage 0 backend remediation untouched (`MatchService` Jest `40/40` PASS, `AdminDashboard` untouched, `015_stage0_security_hardening.sql` untouched, production Supabase untouched).
- `Chess/` and `AI/` contain **0** references to `CoinWallet`, `RewardedAdService`, or `PurchaseService`.
- Offline AI output is validated via `AITurnController.ParseUciMove` (strict 4–5 chars, valid promo char) and `IChessEngine.IsLegalMove` before `ForceApplyMove`.
- Runtime `UnityEditor.*` scan: **0** unguarded hits.
- Restart/reset clears move history, captured pieces, repetition counts, draw claim, and terminal state (`89/89` harness).
- Trial inventory non-escalation test added in `Stage2_ChessEngineAndAITests` (plus existing `Phase11_MarketplaceTests`).

---

## 14. Performance Findings

- **Perft speed:** Zero-allocation in-place apply/unmake (`MoveExecutor.ApplyMoveInPlace` / `UnmakeMoveInPlace`) + reusable move/scratch buffers cut `Perft(4)` (197,281 nodes) to **`303 ms`** and all 15 Perft checks combined to **`549 ms`**.
- **AI search:** `32,768`-entry fixed struct TT (~768 KB), insertion-sort move ordering, and killer moves cut StartPos depth 6 from ~119M Perft nodes down to **`89,864` nodes (`1,067 ms` desktop)**. Zero `UnityEngine` calls in search loops; runs off-thread via `Task.Run`.
- **Remaining allocation opportunity (non-blocking):** `GameState` is still an immutable reference class allocated per `ApplyMoveInPlace` call; converting `GameState` to a `readonly struct` in a future optimization pass would eliminate remaining GC pressure inside deep AI searches.

---

## 15. Remaining Bugs (Deferred Out of Stage 2 Scope)

- **`GAME-C01`:** Native Stockfish binaries are still absent from `Assets/Plugins/Android/Stockfish/` and `StreamingAssets/` (Stage 5, subject to GPL-3.0 compliance).
- **`GAME-C05` (server/room wiring), `GAME-H01`, `GAME-H06`, `GAME-H07`:** Private room/scheduled lobby networking, pending-move timeout, server `clock_update`/disconnect pause/strict timeout/draw reason strings (Stages 4–5).
- **`GAME-M03`:** `MatchClock` sync/resync with server `StateSyncEvent` (Stage 4).
- **`UI-*`:** `MainMenu.unity` child layouts remain portrait-based until Stage 3; gameplay scenes (`GameplayOffline`, `GameplayOnline`, `BoardPreview`) are still empty ~550 B stubs.

---

## 16. Risks and Limitations

1. **Unity compile/Test Runner verification pending** until the user refreshes PID `19248` and runs `EditMode → Run All`.
2. **Quiescence stand-pat when in check:** If depth 0 lands in check, quiescence uses stand-pat rather than generating all evasions (bounded depth keeps search fast and prevents illegal moves, minor tactical strength tradeoff).
3. **`FallbackChessAI` opening book:** No opening book; starts from PST evaluation (`b1c3` / `a2a3`). Plays legal, sensible tactical chess, not master-level openings.
4. **Mid-search repetition blindness:** AI checks 50-move and insufficient material inside `Negamax`, not full game-history repetition across root plies (could repeat when ahead in rare positions).
5. **Android on-device timing:** AI benchmarks are desktop measurements; measure actual Android frame stability and thermal load once gameplay scenes exist in Stage 3+.
6. **`GameState` GC churn:** Acceptable at current node caps (`<= 250k` nodes), worth making a `readonly struct` if deeper mobile search is needed later.

---

## 17. Unverified Behavior

- Unity `6000.3.29f1` Editor compilation of Unity-dependent Stage 2 files (`GameStateManager.cs`, `OfflineGameController.cs`, `AITurnController.cs`, `StockfishBridge.cs`, `BoardController.cs`, `OnlineGameController.cs`, `PrivateRoomController.cs`, `Stage2_ChessEngineAndAITests.cs`).
- Full Unity EditMode Test Runner execution (`445` existing + `Stage2_ChessEngineAndAITests`).
- PlayMode piece spawning, drag/tap promotion picker UI, animation sequencing, `UnityMainThreadDispatcher` marshalling under load, and on-device Android performance.
- Live WebSocket online multiplayer match testing with the updated `OnlineGameController` / `PrivateRoomController` double-call fix.

---

## 18. Recommended Next Phase

1. **First (close Stage 2 in Unity):** Focus your open **Unity `6000.3.29f1`** Editor (PID `19248`), wait for script compilation to finish (`0` red Console errors), run **Window → General → Test Runner → EditMode → Run All**, and share the exact totals (`445` existing + new `Stage2_ChessEngineAndAITests`).
2. **Then (awaiting explicit approval):** Proceed to **Stage 3 — Landscape `1920×1080` UI Foundation, Navigation & Wiring** (`UI-C01..C03`, `UI-H01..H09`, re-layout `MainMenu.unity` child transforms, populate `GameplayOffline`/`GameplayOnline`/`BoardPreview`, wire promotion picker UI & `PieceSpawner` promotion swap, assign URP Pipeline Asset `AND-M02`).
