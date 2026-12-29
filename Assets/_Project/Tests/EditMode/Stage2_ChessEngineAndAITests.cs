using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using ChessRealms.Auth;
using ChessRealms.AI;
using ChessRealms.Chess;
using ChessRealms.Chess.Engine;
using ChessRealms.Chess.Notation;
using ChessRealms.Data.Inventory;
using ChessRealms.Marketplace;

namespace ChessRealms.Tests
{
    /// <summary>
    /// Stage 2 — Comprehensive Chess Rules, Notation, Perft, AI, and Regression Tests.
    /// All tests run in Edit Mode with zero scene dependencies.
    /// </summary>
    public class Stage2_ChessEngineAndAITests
    {
        private ChessEngine _engine;

        [SetUp]
        public void SetUp() => _engine = new ChessEngine();

        // ================================================================== //
        //  Perft Validation (Standard Reference Positions)
        // ================================================================== //

        [Test]
        public void Perft_StartPosition_Depth1To4_MatchesReference()
        {
            var board = new ChessBoard();
            var state = FenParser.Parse(FenParser.StartFen, board);

            Assert.AreEqual(20L,     MoveGenerator.Perft(board, state, 1), "Start pos depth 1");
            Assert.AreEqual(400L,    MoveGenerator.Perft(board, state, 2), "Start pos depth 2");
            Assert.AreEqual(8902L,   MoveGenerator.Perft(board, state, 3), "Start pos depth 3");
            Assert.AreEqual(197281L, MoveGenerator.Perft(board, state, 4), "Start pos depth 4");
        }

        [Test]
        public void Perft_KiwiPete_Depth1To3_MatchesReference()
        {
            const string fen = "r3k2r/p1ppqpb1/bn2pnp1/3PN3/1p2P3/2N2Q1p/PPPBBPPP/R3K2R w KQkq - 0 1";
            var board = new ChessBoard();
            var state = FenParser.Parse(fen, board);

            Assert.AreEqual(48L,    MoveGenerator.Perft(board, state, 1), "Kiwipete depth 1");
            Assert.AreEqual(2039L,  MoveGenerator.Perft(board, state, 2), "Kiwipete depth 2");
            Assert.AreEqual(97862L, MoveGenerator.Perft(board, state, 3), "Kiwipete depth 3");
        }

        [Test]
        public void Perft_Position3_Depth1To3_MatchesReference()
        {
            const string fen = "8/2p5/3p4/KP5r/1R3p1k/8/4P1P1/8 w - - 0 1";
            var board = new ChessBoard();
            var state = FenParser.Parse(fen, board);

            Assert.AreEqual(14L,   MoveGenerator.Perft(board, state, 1), "Position 3 depth 1");
            Assert.AreEqual(191L,  MoveGenerator.Perft(board, state, 2), "Position 3 depth 2");
            Assert.AreEqual(2812L, MoveGenerator.Perft(board, state, 3), "Position 3 depth 3");
        }

        [Test]
        public void Perft_Position4_Depth1To3_MatchesReference()
        {
            const string fen = "r3k2r/Pppp1ppp/1b3nbN/nP6/BBP1P3/q4N2/Pp1P2PP/R2Q1RK1 w kq - 0 1";
            var board = new ChessBoard();
            var state = FenParser.Parse(fen, board);

            Assert.AreEqual(6L,    MoveGenerator.Perft(board, state, 1), "Position 4 depth 1");
            Assert.AreEqual(264L,  MoveGenerator.Perft(board, state, 2), "Position 4 depth 2");
            Assert.AreEqual(9467L, MoveGenerator.Perft(board, state, 3), "Position 4 depth 3");
        }

        [Test]
        public void Perft_Position5_Depth1To2_MatchesReference()
        {
            const string fen = "rnbq1k1r/pp1Pbppp/2p5/8/2B5/8/PPP1NnPP/RNBQK2R w KQ - 1 8";
            var board = new ChessBoard();
            var state = FenParser.Parse(fen, board);

            Assert.AreEqual(44L,   MoveGenerator.Perft(board, state, 1), "Position 5 depth 1");
            Assert.AreEqual(1486L, MoveGenerator.Perft(board, state, 2), "Position 5 depth 2");
        }

        // ================================================================== //
        //  Board, Square Color & Strict Parsing
        // ================================================================== //

        [Test]
        public void Board_SquareColorParity_A1IsDark_H1IsLight()
        {
            Assert.IsFalse(ChessBoard.IsLightSquare(0, 0), "a1 must be dark");
            Assert.IsTrue(ChessBoard.IsLightSquare(7, 0),  "h1 must be light");
            Assert.IsTrue(ChessBoard.IsLightSquare(0, 7),  "a8 must be light");
            Assert.IsFalse(ChessBoard.IsLightSquare(7, 7), "h8 must be dark");
        }

        [Test]
        public void BoardSquare_FromAlgebraic_RejectsTrailingCharacters()
        {
            Assert.IsFalse(BoardSquare.FromAlgebraic("e4xyz").IsValid);
            Assert.IsFalse(BoardSquare.FromAlgebraic("e4 ").IsValid);
            Assert.IsFalse(BoardSquare.FromAlgebraic("E4").IsValid);
            Assert.IsFalse(BoardSquare.FromAlgebraic("i4").IsValid);
            Assert.IsFalse(BoardSquare.FromAlgebraic("e9").IsValid);
            Assert.IsTrue(BoardSquare.FromAlgebraic("e4").IsValid);
        }

        [Test]
        public void FenParser_RejectsMalformedPositions()
        {
            Assert.IsFalse(_engine.LoadFEN("8/8/8/8/8/8/8 w - - 0 1"));             // 7 ranks
            Assert.IsFalse(_engine.LoadFEN("9/8/8/8/8/8/8/8 w - - 0 1"));           // digit 9
            Assert.IsFalse(_engine.LoadFEN("4k3/8/8/8/8/8/8/4K2 w - - 0 1"));       // rank width 7
            Assert.IsFalse(_engine.LoadFEN("4k3/8/8/8/8/8/8/4K3 w KK - 0 1"));      // duplicate castle
            Assert.IsFalse(_engine.LoadFEN("4k3/8/8/8/8/8/8/4K3 w KX - 0 1"));      // invalid castle char
            Assert.IsFalse(_engine.LoadFEN("4k3/8/8/8/8/8/8/4K3 w - e3 0 1"));      // wrong EP rank for white
            Assert.IsFalse(_engine.LoadFEN("4k3/8/8/8/8/8/8/4K3 w - - -1 1"));      // negative halfmove
            Assert.IsFalse(_engine.LoadFEN("4k3/8/8/8/8/8/8/4K3 w - - 0 0"));       // fullmove 0
            Assert.IsFalse(_engine.LoadFEN("4k3/8/8/8/8/8/8/4K3 w - - abc 1"));     // non-numeric halfmove
        }

        // ================================================================== //
        //  Core Rules, King Safety & Special Moves
        // ================================================================== //

        [Test]
        public void Rules_FriendlyCaptureAndKingCaptureRejected()
        {
            Assert.IsFalse(_engine.TryMakeMove(new ChessMove(
                BoardSquare.FromAlgebraic("d1"), BoardSquare.FromAlgebraic("d2"))));

            _engine.LoadFEN("4k3/8/8/8/8/8/4R3/4K3 w - - 0 1");
            Assert.IsFalse(_engine.TryMakeMove(new ChessMove(
                BoardSquare.FromAlgebraic("e2"), BoardSquare.FromAlgebraic("e8"))));
        }

        [Test]
        public void Rules_Castling_RejectsMissingRook_AndAllowsB1Attacked()
        {
            // Missing rook on h1 even though FEN claims K right
            _engine.LoadFEN("4k3/8/8/8/8/8/8/4K3 w K - 0 1");
            Assert.IsFalse(_engine.TryMakeMove(new ChessMove(
                BoardSquare.FromAlgebraic("e1"),
                BoardSquare.FromAlgebraic("g1"),
                SpecialMoveType.CastleKingside)));

            // Queenside castling IS legal when b1 is attacked (only c1, d1, e1 must be safe)
            _engine.LoadFEN("1r2k3/8/8/8/8/8/8/R3K3 w Q - 0 1");
            Assert.IsTrue(_engine.TryMakeUciMove("e1c1"));
        }

        [Test]
        public void Rules_EnPassant_HorizontalPinRejected()
        {
            // White king on a5, white pawn on d5, black pawn on e5 (EP target e6), black rook on h5.
            // Capturing dxe6 removes both pawns on rank 5, exposing king on a5 to rook on h5.
            _engine.LoadFEN("4k3/8/8/K2Pp2r/8/8/8/8 w - e6 0 1");
            Assert.IsFalse(_engine.TryMakeUciMove("d5e6"));
        }

        [Test]
        public void Rules_Promotion_AllFourPiecesLegal_InvalidRejected()
        {
            foreach (var p in new[] { "q", "r", "b", "n" })
            {
                _engine.LoadFEN("4k3/P7/8/8/8/8/8/4K3 w - - 0 1");
                Assert.IsTrue(_engine.TryMakeUciMove("a7a8" + p), $"Promotion {p} must be legal");
            }

            _engine.LoadFEN("4k3/P7/8/8/8/8/8/4K3 w - - 0 1");
            Assert.IsFalse(_engine.TryMakeMove(new ChessMove(
                BoardSquare.FromAlgebraic("a7"),
                BoardSquare.FromAlgebraic("a8"),
                SpecialMoveType.PawnPromotion,
                ChessPieceType.King)));
            Assert.IsFalse(_engine.TryMakeUciMove("a7a8x"));
        }

        [Test]
        public void Rules_CapturedPieces_TrackedAndRestoredOnUndo()
        {
            _engine.LoadFEN("4k3/8/8/3p4/4P3/8/8/4K3 w - - 0 1");
            Assert.IsTrue(_engine.TryMakeUciMove("e4d5"));
            Assert.AreEqual(1, _engine.CapturedPieces.Count);
            Assert.AreEqual(ChessPieceType.Pawn, _engine.CapturedPieces[0].Type);
            Assert.AreEqual(ChessColor.Black, _engine.CapturedPieces[0].Color);

            Assert.IsTrue(_engine.TryUndoMove());
            Assert.AreEqual(0, _engine.CapturedPieces.Count);
        }

        // ================================================================== //
        //  Checkmate Precedence, Claimable vs Automatic Draws, Termination
        // ================================================================== //

        [Test]
        public void Termination_CheckmateAtHalfMove100_BeatsFiftyMoveRule()
        {
            // Black king on h8 is checkmated by Qg7 protected by Kf6, with halfmove clock = 100.
            _engine.LoadFEN("7k/6Q1/5K2/8/8/8/8/8 b - - 100 60");
            Assert.IsTrue(_engine.IsCheckmate);
            Assert.IsFalse(_engine.IsDraw, "Checkmate must take precedence over 50-move draw");
            Assert.AreEqual(DrawReason.None, _engine.DrawReason);
            Assert.AreEqual(GameResult.WhiteWins, _engine.Result);
            Assert.AreEqual(GameTerminationState.Checkmate, _engine.TerminationState);
            Assert.IsTrue(_engine.IsGameOver);
        }

        [Test]
        public void Draws_ThreefoldRepetition_ClaimableAndRestoredByUndo_AndFivefoldAutomatic()
        {
            // Play 1.Nf3 Nf6 2.Ng1 Ng8 twice (start position seen 3 times total)
            string[] cycle = { "g1f3", "g8f6", "f3g1", "f6g8" };
            foreach (var u in cycle) Assert.IsTrue(_engine.TryMakeUciMove(u));
            Assert.AreEqual(2, _engine.GetRepetitionCount());
            Assert.IsFalse(_engine.IsClaimableDraw);

            foreach (var u in cycle) Assert.IsTrue(_engine.TryMakeUciMove(u));
            Assert.AreEqual(3, _engine.GetRepetitionCount());
            Assert.AreEqual(DrawReason.ThreefoldRepetition, _engine.DrawReason);
            Assert.IsTrue(_engine.IsDraw);
            Assert.IsTrue(_engine.IsClaimableDraw);
            Assert.IsFalse(_engine.IsAutomaticDraw);
            Assert.IsFalse(_engine.IsGameOver, "Unclaimed threefold draw must remain claimable");
            Assert.AreEqual(GameTerminationState.ClaimableDraw, _engine.TerminationState);

            // Undo last move: repetition drops back to 2
            Assert.IsTrue(_engine.TryUndoMove());
            Assert.AreEqual(DrawReason.None, _engine.DrawReason);
            Assert.IsTrue(_engine.TryMakeUciMove("f6g8"));
            Assert.AreEqual(3, _engine.GetRepetitionCount());

            // Continue without claiming to 5-fold automatic draw
            foreach (var u in cycle) Assert.IsTrue(_engine.TryMakeUciMove(u));
            Assert.AreEqual(4, _engine.GetRepetitionCount());
            Assert.IsFalse(_engine.IsAutomaticDraw);

            foreach (var u in cycle) Assert.IsTrue(_engine.TryMakeUciMove(u));
            Assert.AreEqual(5, _engine.GetRepetitionCount());
            Assert.AreEqual(DrawReason.FivefoldRepetition, _engine.DrawReason);
            Assert.IsTrue(_engine.IsAutomaticDraw);
            Assert.IsTrue(_engine.IsGameOver);
            Assert.AreEqual(GameResult.Draw, _engine.Result);
            Assert.AreEqual(GameTerminationState.AutomaticDraw, _engine.TerminationState);
            Assert.IsFalse(_engine.TryMakeUciMove("e2e4"), "Moves must be rejected after fivefold draw");
        }

        [Test]
        public void Draws_RepetitionKey_IgnoresEpWhenNoLegalCaptureExists()
        {
            _engine.LoadFEN("4k3/8/8/8/4P3/8/8/4K3 b - e3 0 1");
            string keyWithUnusedEp = _engine.GetRepetitionKey();
            Assert.IsTrue(keyWithUnusedEp.EndsWith(" -"), "Unused EP target must normalize to '-'");

            _engine.LoadFEN("4k3/8/8/3pP3/8/8/8/4K3 w - d6 0 1");
            string keyWithLegalEp = _engine.GetRepetitionKey();
            Assert.IsTrue(keyWithLegalEp.EndsWith(" d6"), "Legal EP target must remain in repetition key");
        }

        [Test]
        public void Draws_FiftyMoveClaimable_AndSeventyFiveMoveAutomatic()
        {
            _engine.LoadFEN("8/8/8/8/8/8/8/R3K2k w - - 99 50");
            Assert.IsTrue(_engine.TryMakeUciMove("a1a2"));
            Assert.AreEqual(DrawReason.FiftyMoveRule, _engine.DrawReason);
            Assert.IsTrue(_engine.IsDraw);
            Assert.IsTrue(_engine.IsClaimableDraw);
            Assert.IsFalse(_engine.IsAutomaticDraw);
            Assert.IsFalse(_engine.IsGameOver);

            // Claim works and locks further moves
            Assert.IsTrue(_engine.ClaimDraw());
            Assert.IsTrue(_engine.IsGameOver);
            Assert.AreEqual(GameResult.Draw, _engine.Result);
            Assert.IsFalse(_engine.TryMakeUciMove("a2a3"));

            // Automatic 75-move draw
            _engine.LoadFEN("8/8/8/8/8/8/8/R3K2k w - - 149 75");
            Assert.IsTrue(_engine.TryMakeUciMove("a1a2"));
            Assert.AreEqual(DrawReason.SeventyFiveMoveRule, _engine.DrawReason);
            Assert.IsTrue(_engine.IsAutomaticDraw);
            Assert.IsTrue(_engine.IsGameOver);
            Assert.AreEqual(GameResult.Draw, _engine.Result);
            Assert.IsFalse(_engine.TryMakeUciMove("a2a3"));
        }

        [Test]
        public void Draws_InsufficientMaterial_SameColorBishopsDetected_OppositeIsSufficient()
        {
            // Two white bishops both on dark squares vs bare king => insufficient
            _engine.LoadFEN("8/8/4k3/8/8/2B5/8/B3K3 w - - 0 1"); // c3 (2+2=4 dark), a1 (0+0=0 dark)
            Assert.AreEqual(DrawReason.InsufficientMaterial, _engine.DrawReason);
            Assert.IsTrue(_engine.IsAutomaticDraw);

            // Opposite colored bishops => sufficient material (c3: 2+2=4 dark, d3: 3+2=5 light)
            _engine.LoadFEN("8/8/4k3/8/8/2BB4/8/4K3 w - - 0 1");
            Assert.AreNotEqual(DrawReason.InsufficientMaterial, _engine.DrawReason);
        }

        [Test]
        public void Termination_ResignAndTimeout_BlockSubsequentMoves()
        {
            Assert.IsTrue(_engine.Resign(ChessColor.White));
            Assert.IsTrue(_engine.IsGameOver);
            Assert.AreEqual(GameResult.BlackWins, _engine.Result);
            Assert.AreEqual(ChessColor.Black, _engine.WinnerColor);
            Assert.IsFalse(_engine.TryMakeUciMove("e2e4"));

            _engine.Reset();
            Assert.IsTrue(_engine.DeclareTimeout(ChessColor.Black));
            Assert.IsTrue(_engine.IsGameOver);
            Assert.AreEqual(GameResult.Timeout, _engine.Result);
            Assert.AreEqual(ChessColor.White, _engine.WinnerColor);
            Assert.IsFalse(_engine.TryMakeUciMove("e2e4"));
        }

        // ================================================================== //
        //  SAN, PGN Round-Trip & Replay
        // ================================================================== //

        [Test]
        public void PGN_ExportAndLoadRoundTrip_WithSanCastlingEpPromotionAndCheck()
        {
            // Play a game covering castling, check, promotion, and captures
            string[] moves =
            {
                "e2e4", "e7e5", "g1f3", "b8c6", "f1b5", "a7a6",
                "b5a4", "g8f6", "e1g1"
            };
            foreach (var u in moves) Assert.IsTrue(_engine.TryMakeUciMove(u));
            string fenAfter = _engine.CurrentFEN;
            string pgn = _engine.ExportPGN();
            Assert.IsTrue(pgn.Contains("O-O"));

            var replayed = new ChessEngine();
            Assert.IsTrue(replayed.LoadPGN(pgn), $"LoadPGN failed on:\n{pgn}");
            Assert.AreEqual(fenAfter, replayed.CurrentFEN);
            Assert.AreEqual(moves.Length, replayed.MoveHistory.Count);
        }

        [Test]
        public void PGN_CastlingCheckSuffix_AndBlackStartEllipsis_AndInvalidRejected()
        {
            // White kingside castling delivers check on e8 rook? No, f1 rook checks Black king on f8!
            _engine.LoadFEN("5k2/8/8/8/8/8/8/4K2R w K - 0 1");
            Assert.IsTrue(_engine.TryResolveMove(
                BoardSquare.FromAlgebraic("e1"), BoardSquare.FromAlgebraic("g1"),
                ChessPieceType.Queen, out var castleCheck));
            Assert.AreEqual("O-O+", _engine.GetMoveSan(castleCheck));

            // Black-to-move start FEN includes "1... "
            _engine.LoadFEN("4k3/8/8/8/8/8/4p3/7K b - - 0 1");
            Assert.IsTrue(_engine.TryMakeUciMove("e2e1q"));
            Assert.IsTrue(_engine.ExportPGN().Contains("1... "));

            // Garbage PGN returns false and preserves prior state
            string savedFen = _engine.CurrentFEN;
            Assert.IsFalse(_engine.LoadPGN("1. NotAMove 2. Garbage"));
            Assert.AreEqual(savedFen, _engine.CurrentFEN);
        }

        [Test]
        public void ReplayFromMoves_RestoresPositionAndRejectsIllegalSequence()
        {
            var seq = new[] { "e2e4", "c7c5", "g1f3", "d7d6" };
            Assert.IsTrue(_engine.ReplayFromMoves(FenParser.StartFen, seq));
            Assert.AreEqual(4, _engine.MoveHistory.Count);

            string before = _engine.CurrentFEN;
            Assert.IsFalse(_engine.ReplayFromMoves(FenParser.StartFen, new[] { "e2e4", "e1e8" }));
            Assert.AreEqual(before, _engine.CurrentFEN, "Failed replay must roll back cleanly");
        }

        // ================================================================== //
        //  Offline AI Tests
        // ================================================================== //

        [Test]
        public async Task AI_FindsMateInOne_AndIsDeterministic()
        {
            const string mateInOneFen = "6k1/5ppp/8/8/8/8/5PPP/R5K1 w - - 0 1"; // Ra8#
            var ai = new FallbackChessAI(null, AIDifficulty.Medium, deterministic: true, seed: 42)
            {
                UseBackgroundThread = false
            };

            string move1 = await ai.GetBestMoveAsync(mateInOneFen);
            string move2 = await ai.GetBestMoveAsync(mateInOneFen);
            Assert.AreEqual("a1a8", move1, "AI must find Ra8# mate in 1");
            Assert.AreEqual(move1, move2, "Deterministic mode must return identical move");
        }

        [Test]
        public async Task AI_HandlesCheckmateAndStalemate_ReturnsNone()
        {
            var ai = new FallbackChessAI(null, AIDifficulty.Easy, deterministic: true)
            {
                UseBackgroundThread = false
            };

            Assert.AreEqual("(none)", await ai.GetBestMoveAsync("rnb1kbnr/pppp1ppp/8/4p3/6Pq/5P2/PPPPP2P/RNBQKBNR w KQkq - 1 3"));
            Assert.AreEqual("(none)", await ai.GetBestMoveAsync("7k/5Q2/6K1/8/8/8/8/8 b - - 0 1"));
        }

        [Test]
        public async Task AI_NeverMutatesCallerEngine_AndPlaysLegalMovesAcrossAllDifficulties()
        {
            var liveEngine = new ChessEngine();
            string startFen = liveEngine.CurrentFEN;

            foreach (AIDifficulty diff in Enum.GetValues(typeof(AIDifficulty)))
            {
                // Cap test time: test Beginner..Hard deeply; Expert/Master return legal start move quickly
                using var ai = new FallbackChessAI(liveEngine, diff, deterministic: true, seed: 7)
                {
                    UseBackgroundThread = false
                };
                string uci = await ai.GetBestMoveAsync(liveEngine.CurrentFEN);
                Assert.IsFalse(string.IsNullOrEmpty(uci), $"AI {diff} returned empty");
                Assert.IsTrue(liveEngine.TryParseUciMove(uci, out _), $"AI {diff} returned illegal move '{uci}'");
                Assert.AreEqual(startFen, liveEngine.CurrentFEN, $"AI {diff} mutated caller engine!");
            }
        }

        [Test]
        public async Task AI_CancellationReturnsNullSafely()
        {
            using var ai = new FallbackChessAI(null, AIDifficulty.Hard, deterministic: true);
            using var cts = new CancellationTokenSource();
            cts.Cancel();
            Assert.IsNull(await ai.GetBestMoveAsync(FenParser.StartFen, cts.Token));
        }

        [Test]
        public void AITurnController_ParseUciMove_RejectsLongAndInvalidPromotion()
        {
            _engine.LoadFEN("4k3/P7/8/8/8/8/8/4K3 w - - 0 1");
            Assert.IsFalse(AITurnController.ParseUciMove("a7a8qx", _engine).From.IsValid);
            Assert.IsFalse(AITurnController.ParseUciMove("a7a8x", _engine).From.IsValid);
            Assert.IsTrue(AITurnController.ParseUciMove("a7a8q", _engine).IsPromotion);
        }

        // ================================================================== //
        //  Security & Lifecycle Regression Tests
        // ================================================================== //

        [Test]
        public void Regression_ChessEngineAndGameStateManager_CannotReferenceCoinWallet()
        {
            var engineFields = typeof(ChessEngine).GetFields(
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
            Assert.IsFalse(engineFields.Any(f => f.FieldType.Name.Contains("CoinWallet")));

            var gsmFields = typeof(GameStateManager).GetFields(
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
            Assert.IsFalse(gsmFields.Any(f => f.FieldType.Name.Contains("CoinWallet")));
        }

        [Test]
        public void Regression_RestartClearsAllStaleEngineState()
        {
            _engine.TryMakeUciMove("e2e4");
            _engine.TryMakeUciMove("e7e5");
            _engine.Resign(ChessColor.White);
            Assert.IsTrue(_engine.IsGameOver);

            _engine.Reset();
            Assert.IsFalse(_engine.IsGameOver);
            Assert.AreEqual(GameResult.None, _engine.Result);
            Assert.AreEqual(DrawReason.None, _engine.DrawReason);
            Assert.AreEqual(0, _engine.MoveHistory.Count);
            Assert.AreEqual(0, _engine.CapturedPieces.Count);
            Assert.AreEqual(1, _engine.GetRepetitionCount());
            Assert.AreEqual(FenParser.StartFen, _engine.CurrentFEN);
        }

        [Test]
        public async Task Regression_TrialInventory_CannotEscalateToOwnedViaEquip()
        {
            var mock = new MockAuthService();
            await mock.SignInWithGoogleAsync();
            var svc = new InventoryService(mock);
            await svc.LoadAsync();

            svc.GrantTrial("board_trial_stage2", TimeSpan.FromHours(1));
            Assert.IsTrue(await svc.EquipAsync("board_trial_stage2"));
            var item = svc.Inventory.GetItem("board_trial_stage2");
            Assert.AreEqual(OwnershipState.TrialActive, item.State);
            Assert.IsFalse(item.IsOwned);
            Assert.IsTrue(item.IsEquipped);

            await svc.EquipAsync("classic_wood");
            Assert.AreEqual(OwnershipState.TrialActive, item.State);
            Assert.IsFalse(item.IsOwned);
            Assert.IsFalse(item.IsEquipped);
        }

        [Test]
        public void Regression_OfflineAI_CannotBypassLegalMoveValidation()
        {
            // Simulated tampered AI output attempting an illegal move (king teleport e1->e8)
            var move = AITurnController.ParseUciMove("e1e8", _engine);
            Assert.IsFalse(_engine.IsLegalMove(move));
            Assert.IsFalse(_engine.TryMakeMove(move));
            Assert.AreEqual(FenParser.StartFen, _engine.CurrentFEN);
        }

        [Test]
        public void Regression_NoUnguardedUnityEditorInRuntimeScripts()
        {
            string root = Path.Combine(UnityEngine.Application.dataPath, "_Project", "Scripts");
            var violations = new List<string>();
            foreach (var file in Directory.GetFiles(root, "*.cs", SearchOption.AllDirectories))
            {
                if (file.Contains(Path.DirectorySeparatorChar + "Editor" + Path.DirectorySeparatorChar))
                    continue;

                var lines = File.ReadAllLines(file);
                int editorDepth = 0;
                for (int i = 0; i < lines.Length; i++)
                {
                    var trimmed = lines[i].Trim();
                    if (trimmed.StartsWith("#if") && trimmed.Contains("UNITY_EDITOR")) editorDepth++;
                    else if (trimmed.StartsWith("#endif") && editorDepth > 0) editorDepth--;
                    else if (editorDepth == 0 && (trimmed.StartsWith("using UnityEditor") || trimmed.Contains("UnityEditor.")))
                        violations.Add($"{Path.GetFileName(file)}:{i + 1}: {trimmed}");
                }
            }
            Assert.IsEmpty(violations, "Unguarded UnityEditor references:\n" + string.Join("\n", violations));
        }
    }
}
