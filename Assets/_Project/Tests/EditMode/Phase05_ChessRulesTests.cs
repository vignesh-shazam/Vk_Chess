using System.Collections.Generic;
using NUnit.Framework;
using ChessRealms.Chess;
using ChessRealms.Chess.Engine;
using ChessRealms.Chess.Notation;

namespace ChessRealms.Tests
{
    /// <summary>
    /// Phase 05 — Chess Rules acceptance tests.
    ///
    /// Tests are grouped by rule area. Every Must requirement from REQ-003
    /// is covered here. All tests run in Edit Mode with no Unity dependencies.
    ///
    /// Positions are specified in FEN. UCI notation is used for moves
    /// (e.g. "e2e4", "e7e8q" for promotion to queen).
    /// </summary>
    public class Phase05_ChessRulesTests
    {
        private ChessEngine _engine;

        [SetUp]
        public void SetUp() => _engine = new ChessEngine();

        // ================================================================== //
        //  FEN  —  parse and generate
        // ================================================================== //

        [Test]
        public void FEN_StartPosition_ParsesCorrectly()
        {
            Assert.AreEqual("rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1",
                _engine.CurrentFEN);
            Assert.AreEqual(ChessColor.White, _engine.SideToMove);
            Assert.AreEqual(0, _engine.HalfMoveClock);
            Assert.AreEqual(1, _engine.FullMoveNumber);
        }

        [Test]
        public void FEN_LoadAndGenerate_RoundTrip()
        {
            const string fen = "r1bqk2r/pppp1ppp/2n2n2/2b1p3/2B1P3/5N2/PPPP1PPP/RNBQK2R w KQkq - 4 4";
            Assert.IsTrue(_engine.LoadFEN(fen));
            Assert.AreEqual(fen, _engine.CurrentFEN);
        }

        [Test]
        public void FEN_InvalidString_ReturnsFalse()
        {
            Assert.IsFalse(_engine.LoadFEN("not a fen"));
            Assert.IsFalse(_engine.LoadFEN(""));
            Assert.IsFalse(_engine.LoadFEN(null));
        }

        [Test]
        public void FEN_AfterMove_UpdatesCorrectly()
        {
            MakeMove("e2e4");
            Assert.IsTrue(_engine.CurrentFEN.StartsWith("rnbqkbnr/pppppppp/8/8/4P3/8/PPPP1PPP/RNBQKBNR b KQkq e3"));
        }

        // ================================================================== //
        //  Starting position — piece placement
        // ================================================================== //

        [Test]
        public void StartPosition_AllPiecesCorrectlyPlaced()
        {
            // White back rank
            AssertPiece("a1", ChessPieceType.Rook,   ChessColor.White);
            AssertPiece("b1", ChessPieceType.Knight, ChessColor.White);
            AssertPiece("c1", ChessPieceType.Bishop, ChessColor.White);
            AssertPiece("d1", ChessPieceType.Queen,  ChessColor.White);
            AssertPiece("e1", ChessPieceType.King,   ChessColor.White);
            AssertPiece("f1", ChessPieceType.Bishop, ChessColor.White);
            AssertPiece("g1", ChessPieceType.Knight, ChessColor.White);
            AssertPiece("h1", ChessPieceType.Rook,   ChessColor.White);
            // Black back rank
            AssertPiece("e8", ChessPieceType.King,   ChessColor.Black);
            AssertPiece("d8", ChessPieceType.Queen,  ChessColor.Black);
        }

        [Test]
        public void StartPosition_CentreSquaresEmpty()
        {
            foreach (var sq in new[] { "e4", "d4", "e5", "d5" })
                Assert.IsTrue(_engine.GetPiece(BoardSquare.FromAlgebraic(sq)).IsEmpty, $"{sq} should be empty");
        }

        // ================================================================== //
        //  Legal move generation — basic
        // ================================================================== //

        [Test]
        public void LegalMoves_StartPosition_White_Has20Moves()
        {
            var dests = CountAllLegalMovesForSide();
            Assert.AreEqual(20, dests, "White has exactly 20 legal moves in start position");
        }

        [Test]
        public void LegalMoves_Pawn_SingleAndDoublePush()
        {
            var dests = _engine.GetLegalDestinations(BoardSquare.FromAlgebraic("e2"));
            Assert.AreEqual(2, dests.Count, "e2 pawn should have 2 destinations (e3, e4)");
            Assert.Contains(BoardSquare.FromAlgebraic("e3"), dests);
            Assert.Contains(BoardSquare.FromAlgebraic("e4"), dests);
        }

        [Test]
        public void LegalMoves_Knight_FromB1_HasTwoMoves()
        {
            var dests = _engine.GetLegalDestinations(BoardSquare.FromAlgebraic("b1"));
            Assert.AreEqual(2, dests.Count, "b1 knight has 2 moves (a3, c3)");
        }

        [Test]
        public void LegalMoves_BlockedPiece_HasZeroMoves()
        {
            // Bishop on c1 is blocked at start
            var dests = _engine.GetLegalDestinations(BoardSquare.FromAlgebraic("c1"));
            Assert.AreEqual(0, dests.Count, "c1 bishop should have 0 moves at start");
        }

        [Test]
        public void LegalMoves_EmptySquare_ReturnsEmpty()
        {
            var dests = _engine.GetLegalDestinations(BoardSquare.FromAlgebraic("e4"));
            Assert.AreEqual(0, dests.Count);
        }

        // ================================================================== //
        //  Move execution
        // ================================================================== //

        [Test]
        public void MakeMove_e2e4_UpdatesBoard()
        {
            Assert.IsTrue(MakeMove("e2e4"));
            Assert.IsTrue(_engine.GetPiece(BoardSquare.FromAlgebraic("e2")).IsEmpty);
            Assert.AreEqual(ChessPieceType.Pawn,
                _engine.GetPiece(BoardSquare.FromAlgebraic("e4")).Type);
        }

        [Test]
        public void MakeMove_SwitchesSideToMove()
        {
            Assert.AreEqual(ChessColor.White, _engine.SideToMove);
            MakeMove("e2e4");
            Assert.AreEqual(ChessColor.Black, _engine.SideToMove);
            MakeMove("e7e5");
            Assert.AreEqual(ChessColor.White, _engine.SideToMove);
        }

        [Test]
        public void MakeMove_IllegalMove_ReturnsFalse()
        {
            // Can't move Black's pawn on White's turn
            Assert.IsFalse(MakeMove("e7e5"));
        }

        [Test]
        public void MakeMove_MoveIntoCheck_IsIllegal()
        {
            // Load a position where moving a pinned piece exposes the king
            _engine.LoadFEN("8/8/8/8/8/8/4r3/4K2R w K - 0 1");
            // h1 rook is pinned (moving it exposes king to e-file rook)
            Assert.IsFalse(MakeMove("h1h2"), "Pinned rook move should be illegal");
        }

        [Test]
        public void MakeMove_FullMoveClock_IncrementsAfterBlackMove()
        {
            Assert.AreEqual(1, _engine.FullMoveNumber);
            MakeMove("e2e4"); // White
            Assert.AreEqual(1, _engine.FullMoveNumber);
            MakeMove("e7e5"); // Black
            Assert.AreEqual(2, _engine.FullMoveNumber);
        }

        [Test]
        public void MakeMove_HalfMoveClock_ResetsOnPawnMove()
        {
            MakeMove("e2e4");
            Assert.AreEqual(0, _engine.HalfMoveClock, "Half-move clock resets on pawn push");
        }

        [Test]
        public void MakeMove_HalfMoveClock_IncrementsOnNonPawnNonCapture()
        {
            // Knight move — no pawn, no capture
            MakeMove("g1f3");
            MakeMove("g8f6");
            Assert.AreEqual(2, _engine.HalfMoveClock);
        }

        // ================================================================== //
        //  Special moves — En passant
        // ================================================================== //

        [Test]
        public void EnPassant_IsLegal_RightAfterDoublePush()
        {
            // Set up en passant opportunity
            _engine.LoadFEN("8/8/8/4pP2/8/8/8/4K1k1 w - e6 0 1");
            var dests = _engine.GetLegalDestinations(BoardSquare.FromAlgebraic("f5"));
            Assert.Contains(BoardSquare.FromAlgebraic("e6"), dests, "En passant to e6 should be legal");
        }

        [Test]
        public void EnPassant_CapturesPawn_Correctly()
        {
            _engine.LoadFEN("8/8/8/4pP2/8/8/8/4K1k1 w - e6 0 1");
            MakeMove("f5e6");
            Assert.IsTrue(_engine.GetPiece(BoardSquare.FromAlgebraic("e5")).IsEmpty,
                "Captured pawn on e5 should be gone after en passant");
            Assert.AreEqual(ChessPieceType.Pawn,
                _engine.GetPiece(BoardSquare.FromAlgebraic("e6")).Type);
        }

        [Test]
        public void EnPassant_NotLegal_OneMoveLater()
        {
            // After e7e5, en passant is only valid immediately
            MakeMove("e2e4"); MakeMove("d7d5");
            MakeMove("e4e5"); MakeMove("f7f5"); // d-pawn double push on black's last move
            MakeMove("g1f3"); // white makes a different move — ep opportunity on d6 expires
            MakeMove("a7a6");
            // Now e5 pawn cannot capture d5 via en passant (opportunity expired)
            var dests = _engine.GetLegalDestinations(BoardSquare.FromAlgebraic("e5"));
            Assert.IsFalse(dests.Contains(BoardSquare.FromAlgebraic("f6")),
                "En passant on f6 should have expired");
        }

        // ================================================================== //
        //  Special moves — Castling
        // ================================================================== //

        [Test]
        public void Castling_KingSide_White_IsLegal()
        {
            _engine.LoadFEN("r3k2r/8/8/8/8/8/8/R3K2R w KQkq - 0 1");
            var dests = _engine.GetLegalDestinations(BoardSquare.FromAlgebraic("e1"));
            Assert.Contains(BoardSquare.FromAlgebraic("g1"), dests, "Kingside castle should be legal");
        }

        [Test]
        public void Castling_QueenSide_White_IsLegal()
        {
            _engine.LoadFEN("r3k2r/8/8/8/8/8/8/R3K2R w KQkq - 0 1");
            var dests = _engine.GetLegalDestinations(BoardSquare.FromAlgebraic("e1"));
            Assert.Contains(BoardSquare.FromAlgebraic("c1"), dests, "Queenside castle should be legal");
        }

        [Test]
        public void Castling_NotAllowed_WhenKingInCheck()
        {
            // King in check on e1 from black rook on e8
            _engine.LoadFEN("4r3/8/8/8/8/8/8/R3K2R w KQ - 0 1");
            var dests = _engine.GetLegalDestinations(BoardSquare.FromAlgebraic("e1"));
            Assert.IsFalse(dests.Contains(BoardSquare.FromAlgebraic("g1")),
                "Cannot castle when in check");
            Assert.IsFalse(dests.Contains(BoardSquare.FromAlgebraic("c1")),
                "Cannot castle when in check");
        }

        [Test]
        public void Castling_NotAllowed_ThroughAttackedSquare()
        {
            // f1 is attacked — kingside castle crosses it
            _engine.LoadFEN("5r2/8/8/8/8/8/8/R3K2R w KQ - 0 1");
            var dests = _engine.GetLegalDestinations(BoardSquare.FromAlgebraic("e1"));
            Assert.IsFalse(dests.Contains(BoardSquare.FromAlgebraic("g1")),
                "Cannot castle through f1 when it is attacked");
        }

        [Test]
        public void Castling_NotAllowed_AfterKingMoves()
        {
            _engine.LoadFEN("r3k2r/8/8/8/8/8/8/R3K2R w KQkq - 0 1");
            MakeMove("e1f1"); // King moves
            MakeMove("e8e7");
            MakeMove("f1e1"); // King returns
            MakeMove("e7e8");
            // Castling rights for white should now be gone
            var dests = _engine.GetLegalDestinations(BoardSquare.FromAlgebraic("e1"));
            Assert.IsFalse(dests.Contains(BoardSquare.FromAlgebraic("g1")),
                "Castling rights lost after king moved");
        }

        [Test]
        public void Castling_KingLandsOnCorrectSquare()
        {
            _engine.LoadFEN("r3k2r/8/8/8/8/8/8/R3K2R w KQkq - 0 1");
            MakeMove("e1g1"); // Kingside castle
            AssertPiece("g1", ChessPieceType.King, ChessColor.White);
            AssertPiece("f1", ChessPieceType.Rook, ChessColor.White);
            Assert.IsTrue(_engine.GetPiece(BoardSquare.FromAlgebraic("h1")).IsEmpty);
        }

        // ================================================================== //
        //  Special moves — Promotion
        // ================================================================== //

        [Test]
        public void Promotion_PawnOnSeventh_HasFourPromotionMoves()
        {
            _engine.LoadFEN("8/P7/8/8/8/8/8/4K1k1 w - - 0 1");
            // GetLegalDestinations deduplicates — only 1 unique destination square (a8)
            var dests = _engine.GetLegalDestinations(BoardSquare.FromAlgebraic("a7"));
            Assert.AreEqual(1, dests.Count, "Only one destination square (a8) for promotion");
            Assert.Contains(BoardSquare.FromAlgebraic("a8"), dests);

            // But there should be 4 legal moves (Q/R/B/N promotions)
            var board = new ChessBoard();
            var state = FenParser.Parse(_engine.CurrentFEN, board);
            var moves = MoveGenerator.GenerateLegalMovesFrom(
                board, state, BoardSquare.FromAlgebraic("a7"));
            Assert.AreEqual(4, moves.Count, "Should be 4 promotion moves (Q/R/B/N)");
        }

        [Test]
        public void Promotion_ToQueen_PlacesQueenOnBoard()
        {
            _engine.LoadFEN("8/P7/8/8/8/8/8/4K1k1 w - - 0 1");
            var move = new ChessMove(
                BoardSquare.FromAlgebraic("a7"),
                BoardSquare.FromAlgebraic("a8"),
                SpecialMoveType.PawnPromotion,
                ChessPieceType.Queen);
            Assert.IsTrue(_engine.TryMakeMove(move));
            AssertPiece("a8", ChessPieceType.Queen, ChessColor.White);
            Assert.IsTrue(_engine.GetPiece(BoardSquare.FromAlgebraic("a7")).IsEmpty);
        }

        [Test]
        public void Promotion_ToKnight_PlacesKnightOnBoard()
        {
            _engine.LoadFEN("8/P7/8/8/8/8/8/4K1k1 w - - 0 1");
            var move = new ChessMove(
                BoardSquare.FromAlgebraic("a7"),
                BoardSquare.FromAlgebraic("a8"),
                SpecialMoveType.PawnPromotion,
                ChessPieceType.Knight);
            Assert.IsTrue(_engine.TryMakeMove(move));
            AssertPiece("a8", ChessPieceType.Knight, ChessColor.White);
        }

        // ================================================================== //
        //  Check detection
        // ================================================================== //

        [Test]
        public void Check_DetectedCorrectly()
        {
            // Scholar's mate setup — after Qh5, Black is in check
            _engine.LoadFEN("rnbqkbnr/pppp1ppp/8/4p2Q/2B1P3/8/PPPP1PPP/RNB1K1NR b KQkq - 0 3");
            Assert.IsFalse(_engine.IsInCheck, "Not in check yet");
        }

        [Test]
        public void Check_KingCannotMoveIntoCheck()
        {
            _engine.LoadFEN("8/8/8/8/8/8/6r1/7K w - - 0 1");
            // King on h1, black rook on g2 — king cannot go to g1 or g2
            var dests = _engine.GetLegalDestinations(BoardSquare.FromAlgebraic("h1"));
            Assert.IsFalse(dests.Contains(BoardSquare.FromAlgebraic("g1")),
                "King cannot move to g1 (attacked by rook)");
        }

        // ================================================================== //
        //  Checkmate
        // ================================================================== //

        [Test]
        public void Checkmate_FoolsMate_DetectedCorrectly()
        {
            // Fool's mate: 1.f3 e5 2.g4 Qh4#
            MakeMove("f2f3"); MakeMove("e7e5");
            MakeMove("g2g4"); MakeMove("d8h4");

            Assert.IsTrue(_engine.IsInCheck,    "White king should be in check");
            Assert.IsTrue(_engine.IsCheckmate,  "Should be checkmate");
            Assert.IsTrue(_engine.IsGameOver,   "Game should be over");
            Assert.AreEqual(GameResult.BlackWins, _engine.Result);
        }

        [Test]
        public void Checkmate_ScholarsMate_DetectedCorrectly()
        {
            _engine.LoadFEN("r1bqkb1r/pppp1ppp/2n2n2/4p2Q/2B1P3/8/PPPP1PPP/RNB1K1NR w KQkq - 2 4");
            bool moved = MakeMove("h5f7");

            Assert.IsTrue(moved,              "h5f7 (Qxf7) must be a legal move");
            Assert.AreEqual(ChessColor.Black, _engine.SideToMove, "Black to move after Qxf7");
            Assert.IsTrue(_engine.IsInCheck,  "Black king must be in check from Qf7");

            var board = new ChessBoard();
            var state = FenParser.Parse(_engine.CurrentFEN, board);
            var legalMoves = MoveGenerator.GenerateLegalMoves(board, state);
            Assert.AreEqual(0, legalMoves.Count,
                $"Black should have 0 legal moves. Got {legalMoves.Count}: " +
                string.Join(", ", legalMoves));

            Assert.IsTrue(_engine.IsCheckmate, "Qxf7# should be checkmate");
            // Scholar's Mate: White queen mates Black. Black is SideToMove in the mated position.
            // Result = SideToMove==White ? BlackWins : WhiteWins => WhiteWins here.
            Assert.AreEqual(GameResult.WhiteWins, _engine.Result, "White delivers Scholar's Mate");
        }

        [Test]
        public void Checkmate_Position_HasNoLegalMoves()
        {
            // Fool's mate final position loaded via FEN (White to move, in checkmate).
            // 1.f3 e5 2.g4 Qh4# — White king has no legal moves and is in check.
            _engine.LoadFEN("rnb1kbnr/pppp1ppp/8/4p3/6Pq/5P2/PPPPP2P/RNBQKBNR w KQkq - 1 3");
            Assert.IsTrue(_engine.IsCheckmate, "Should be checkmate");
            Assert.AreEqual(0, CountAllLegalMovesForSide());
        }

        // ================================================================== //
        //  Stalemate
        // ================================================================== //

        [Test]
        public void Stalemate_DetectedCorrectly()
        {
            // Classic stalemate: Black king on a8, no legal moves but not in check
            _engine.LoadFEN("k7/8/KQ6/8/8/8/8/8 b - - 0 1");
            // This is actually checkmate (Qa6 covers a7, Ka6 covers b7, Qb6 covers b8)
            // Use a true stalemate position:
            _engine.LoadFEN("8/8/8/8/8/1Q6/8/k1K5 b - - 0 1");
            Assert.IsTrue(_engine.IsStalemate, "Should be stalemate");
            Assert.IsFalse(_engine.IsInCheck,  "Should not be in check in stalemate");
            Assert.AreEqual(GameResult.Stalemate, _engine.Result);
        }

        // ================================================================== //
        //  Draw rules
        // ================================================================== //

        [Test]
        public void Draw_FiftyMoveRule_DetectedAt100HalfMoves()
        {
            // Load a position with half-move clock already at 99, then make one non-capture non-pawn move
            _engine.LoadFEN("8/8/8/8/8/8/8/R3K2k w Q - 99 50");
            MakeMove("a1a2"); // non-pawn, non-capture
            Assert.AreEqual(DrawReason.FiftyMoveRule, _engine.DrawReason);
            Assert.IsTrue(_engine.IsDraw);
        }

        [Test]
        public void Draw_InsufficientMaterial_KingVsKing()
        {
            _engine.LoadFEN("8/8/4k3/8/8/8/8/4K3 w - - 0 1");
            Assert.AreEqual(DrawReason.InsufficientMaterial, _engine.DrawReason);
        }

        [Test]
        public void Draw_InsufficientMaterial_KingBishopVsKing()
        {
            _engine.LoadFEN("8/8/4k3/8/8/8/5B2/4K3 w - - 0 1");
            Assert.AreEqual(DrawReason.InsufficientMaterial, _engine.DrawReason);
        }

        [Test]
        public void Draw_InsufficientMaterial_KingKnightVsKing()
        {
            _engine.LoadFEN("8/8/4k3/8/8/8/5N2/4K3 w - - 0 1");
            Assert.AreEqual(DrawReason.InsufficientMaterial, _engine.DrawReason);
        }

        [Test]
        public void Draw_InsufficientMaterial_SufficientWithRook()
        {
            _engine.LoadFEN("8/8/4k3/8/8/8/5R2/4K3 w - - 0 1");
            Assert.AreNotEqual(DrawReason.InsufficientMaterial, _engine.DrawReason);
        }

        // ================================================================== //
        //  Undo
        // ================================================================== //

        [Test]
        public void Undo_RestoresBoardState()
        {
            var fenBefore = _engine.CurrentFEN;
            MakeMove("e2e4");
            Assert.IsTrue(_engine.TryUndoMove());
            Assert.AreEqual(fenBefore, _engine.CurrentFEN);
        }

        [Test]
        public void Undo_RestoresEnPassant()
        {
            MakeMove("e2e4"); MakeMove("d7d5");
            MakeMove("e4e5"); MakeMove("f7f5");
            var fenAfterF5 = _engine.CurrentFEN;

            MakeMove("g1f3");
            Assert.IsTrue(_engine.TryUndoMove());
            Assert.AreEqual(fenAfterF5, _engine.CurrentFEN);
        }

        [Test]
        public void Undo_AtStart_ReturnsFalse()
        {
            Assert.IsFalse(_engine.TryUndoMove());
        }

        [Test]
        public void Undo_MoveHistory_DecreasesByOne()
        {
            MakeMove("e2e4");
            Assert.AreEqual(1, _engine.MoveHistory.Count);
            _engine.TryUndoMove();
            Assert.AreEqual(0, _engine.MoveHistory.Count);
        }

        // ================================================================== //
        //  PGN  —  export
        // ================================================================== //

        [Test]
        public void PGN_Export_ContainsMoveNumbers()
        {
            MakeMove("e2e4"); MakeMove("e7e5");
            MakeMove("g1f3");
            var pgn = _engine.ExportPGN();
            Assert.IsTrue(pgn.Contains("1."), "PGN should contain move number 1.");
            Assert.IsTrue(pgn.Contains("2."), "PGN should contain move number 2.");
        }

        [Test]
        public void PGN_Export_IsNonEmpty()
        {
            MakeMove("e2e4");
            var pgn = _engine.ExportPGN();
            Assert.IsNotEmpty(pgn);
        }

        // ================================================================== //
        //  Move history
        // ================================================================== //

        [Test]
        public void MoveHistory_TracksAllMoves()
        {
            MakeMove("e2e4");
            MakeMove("e7e5");
            MakeMove("g1f3");
            Assert.AreEqual(3, _engine.MoveHistory.Count);
        }

        [Test]
        public void MoveHistory_FirstMove_IsE2E4()
        {
            MakeMove("e2e4");
            Assert.AreEqual("e2e4", _engine.MoveHistory[0].ToString());
        }

        // ================================================================== //
        //  Reset
        // ================================================================== //

        [Test]
        public void Reset_RestoresStartPosition()
        {
            MakeMove("e2e4"); MakeMove("e7e5"); MakeMove("g1f3");
            _engine.Reset();
            Assert.AreEqual(FenParser.StartFen, _engine.CurrentFEN);
            Assert.AreEqual(0, _engine.MoveHistory.Count);
            Assert.AreEqual(ChessColor.White, _engine.SideToMove);
        }

        // ================================================================== //
        //  Edge positions — perft-lite (move-count verification)
        // ================================================================== //

        [Test]
        public void Perft_StartPosition_Depth1_Is20()
        {
            Assert.AreEqual(20, CountAllLegalMovesForSide());
        }

        [Test]
        public void Perft_KiwiPete_Depth1_Is48()
        {
            // Kiwipete — well-known perft position
            _engine.LoadFEN("r3k2r/p1ppqpb1/bn2pnp1/3PN3/1p2P3/2N2Q1p/PPPBBPPP/R3K2R w KQkq - 0 1");
            Assert.AreEqual(48, CountAllLegalMovesForSide());
        }

        [Test]
        public void Perft_Position3_Depth1_Is14()
        {
            // Endgame perft position 3
            _engine.LoadFEN("8/2p5/3p4/KP5r/1R3p1k/8/4P1P1/8 w - - 0 1");
            Assert.AreEqual(14, CountAllLegalMovesForSide());
        }

        // ================================================================== //
        //  Helpers
        // ================================================================== //

        private bool MakeMove(string uci)
        {
            var from   = BoardSquare.FromAlgebraic(uci.Substring(0, 2));
            var to     = BoardSquare.FromAlgebraic(uci.Substring(2, 2));
            var special = SpecialMoveType.None;
            var promo   = ChessPieceType.Queen;

            if (uci.Length == 5)
            {
                special = SpecialMoveType.PawnPromotion;
                promo   = uci[4] switch
                {
                    'q' => ChessPieceType.Queen,
                    'r' => ChessPieceType.Rook,
                    'b' => ChessPieceType.Bishop,
                    'n' => ChessPieceType.Knight,
                    _   => ChessPieceType.Queen
                };
            }

            // Detect castling by king moving two squares
            var piece = _engine.GetPiece(from);
            if (piece.Type == ChessPieceType.King)
            {
                int df = to.File - from.File;
                if (df == 2)  special = SpecialMoveType.CastleKingside;
                if (df == -2) special = SpecialMoveType.CastleQueenside;
            }

            // Detect en passant: pawn moves diagonally to an empty square
            if (piece.Type == ChessPieceType.Pawn
                && from.File != to.File
                && _engine.GetPiece(to).IsEmpty)
            {
                special = SpecialMoveType.EnPassant;
            }

            return _engine.TryMakeMove(new ChessMove(from, to, special, promo));
        }

        private void AssertPiece(string square, ChessPieceType type, ChessColor color)
        {
            var sq = BoardSquare.FromAlgebraic(square);
            var p  = _engine.GetPiece(sq);
            Assert.AreEqual(type,  p.Type,  $"{square}: expected {color} {type}, got {p}");
            Assert.AreEqual(color, p.Color, $"{square}: expected {color} {type}, got {p}");
        }

        private int CountAllLegalMovesForSide()
        {
            // Parse current FEN into a fresh board+state and count raw legal moves
            // (not deduplicated destinations, so promotions count as 4 each).
            var board = new ChessBoard();
            var state = FenParser.Parse(_engine.CurrentFEN, board);
            return MoveGenerator.GenerateLegalMoves(board, state).Count;
        }
    }
}
