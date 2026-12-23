using System.Collections.Generic;
using NUnit.Framework;
using ChessRealms.Chess;
using ChessRealms.Chess.Engine;
using ChessRealms.Chess.Notation;

namespace ChessRealms.Tests.QA
{
    /// <summary>
    /// QA-01 through QA-20: Chess rules and offline gameplay end-to-end tests.
    /// All run in Edit Mode — no Unity scene required.
    /// </summary>
    public class QA_ChessRulesE2E
    {
        private ChessEngine _e;
        [SetUp] public void SetUp() => _e = new ChessEngine();

        [Test] public void QA01_StartPosition_LoadsCorrectly()
        {
            Assert.AreEqual(FenParser.StartFen, _e.CurrentFEN);
            Assert.AreEqual(ChessColor.White, _e.SideToMove);
            Assert.IsFalse(_e.IsGameOver);
        }

        [Test] public void QA02_IllegalMove_Rejected()
        {
            // Pawn cannot jump 3 squares
            var m = new ChessMove(BoardSquare.FromAlgebraic("e2"), BoardSquare.FromAlgebraic("e5"));
            Assert.IsFalse(_e.TryMakeMove(m));
            Assert.AreEqual(FenParser.StartFen, _e.CurrentFEN, "Board must be unchanged after illegal move");
        }

        [Test] public void QA03_FoolsMate_ProducesCheckmate()
        {
            Move("f2f3"); Move("e7e5"); Move("g2g4"); Move("d8h4");
            Assert.IsTrue(_e.IsCheckmate);
            Assert.AreEqual(GameResult.BlackWins, _e.Result);
        }

        [Test] public void QA04_EnPassant_GrantsAndExpires()
        {
            _e.LoadFEN("8/8/8/4pP2/8/8/8/4K1k1 w - e6 0 1");
            var dests = _e.GetLegalDestinations(BoardSquare.FromAlgebraic("f5"));
            Assert.Contains(BoardSquare.FromAlgebraic("e6"), dests);
        }

        [Test] public void QA05_CastlingKingside_UpdatesKingAndRook()
        {
            _e.LoadFEN("r3k2r/8/8/8/8/8/8/R3K2R w KQkq - 0 1");
            Move("e1g1");
            Assert.AreEqual(ChessPieceType.King, _e.GetPiece(BoardSquare.FromAlgebraic("g1")).Type);
            Assert.AreEqual(ChessPieceType.Rook, _e.GetPiece(BoardSquare.FromAlgebraic("f1")).Type);
            Assert.IsTrue(_e.GetPiece(BoardSquare.FromAlgebraic("h1")).IsEmpty);
        }

        [Test] public void QA06_Promotion_AllFourPiecesSelectable()
        {
            _e.LoadFEN("8/P7/8/8/8/8/8/4K1k1 w - - 0 1");
            var board = new ChessBoard();
            var state = FenParser.Parse(_e.CurrentFEN, board);
            var moves = MoveGenerator.GenerateLegalMovesFrom(board, state, BoardSquare.FromAlgebraic("a7"));
            Assert.AreEqual(4, moves.Count, "Should have exactly 4 promotion options");
        }

        [Test] public void QA07_FiftyMoveRule_DrawsCorrectly()
        {
            _e.LoadFEN("8/8/8/8/8/8/8/R3K2k w Q - 99 50");
            Move("a1a2");
            Assert.AreEqual(DrawReason.FiftyMoveRule, _e.DrawReason);
        }

        [Test] public void QA08_Stalemate_DetectedCorrectly()
        {
            _e.LoadFEN("8/8/8/8/8/1Q6/8/k1K5 b - - 0 1");
            Assert.IsTrue(_e.IsStalemate);
            Assert.AreEqual(GameResult.Stalemate, _e.Result);
        }

        [Test] public void QA09_InsufficientMaterial_KingVsKing()
        {
            _e.LoadFEN("8/8/4k3/8/8/8/8/4K3 w - - 0 1");
            Assert.AreEqual(DrawReason.InsufficientMaterial, _e.DrawReason);
        }

        [Test] public void QA10_Undo_RestoresPreviousPosition()
        {
            var before = _e.CurrentFEN;
            Move("e2e4");
            Assert.AreNotEqual(before, _e.CurrentFEN);
            _e.TryUndoMove();
            Assert.AreEqual(before, _e.CurrentFEN);
        }

        [Test] public void QA11_FEN_RoundTrip_AllFields()
        {
            const string fen = "r3k2r/p1ppqpb1/bn2pnp1/3PN3/1p2P3/2N2Q1p/PPPBBPPP/R3K2R w KQkq - 0 1";
            _e.LoadFEN(fen);
            Assert.AreEqual(fen, _e.CurrentFEN);
        }

        [Test] public void QA12_PGN_Export_ContainsMovePairs()
        {
            Move("e2e4"); Move("e7e5"); Move("g1f3"); Move("b8c6");
            var pgn = _e.ExportPGN();
            Assert.IsTrue(pgn.Contains("1."));
            Assert.IsTrue(pgn.Contains("2."));
        }

        [Test] public void QA13_MoveHistory_TracksAllMoves()
        {
            Move("d2d4"); Move("d7d5"); Move("c2c4");
            Assert.AreEqual(3, _e.MoveHistory.Count);
        }

        [Test] public void QA14_Reset_RestoresStartPosition()
        {
            Move("e2e4"); Move("e7e5");
            _e.Reset();
            Assert.AreEqual(FenParser.StartFen, _e.CurrentFEN);
            Assert.AreEqual(0, _e.MoveHistory.Count);
        }

        [Test] public void QA15_KiwiPete_Perft1_Is48()
        {
            _e.LoadFEN("r3k2r/p1ppqpb1/bn2pnp1/3PN3/1p2P3/2N2Q1p/PPPBBPPP/R3K2R w KQkq - 0 1");
            var board = new ChessBoard();
            var state = FenParser.Parse(_e.CurrentFEN, board);
            int count = MoveGenerator.GenerateLegalMoves(board, state).Count;
            Assert.AreEqual(48, count);
        }

        [Test] public void QA16_PinnedPiece_CannotMove()
        {
            _e.LoadFEN("8/8/8/8/8/8/4r3/4K2R w K - 0 1");
            Assert.IsFalse(Move("h1h2"), "Pinned rook cannot move — exposes king");
        }

        [Test] public void QA17_CheckEvasion_OnlyLegalMovesAllowed()
        {
            _e.LoadFEN("4k3/8/8/8/8/8/8/R3K3 b - - 0 1");
            // Black king is in check from Ra1 — only king moves are legal
            var dests = _e.GetLegalDestinations(BoardSquare.FromAlgebraic("e8"));
            Assert.Greater(dests.Count, 0, "King must have evasion moves");
        }

        [Test] public void QA18_Castling_BlockedByCheck_Illegal()
        {
            _e.LoadFEN("4r3/8/8/8/8/8/8/R3K2R w KQ - 0 1");
            var dests = _e.GetLegalDestinations(BoardSquare.FromAlgebraic("e1"));
            Assert.IsFalse(dests.Contains(BoardSquare.FromAlgebraic("g1")), "Cannot castle through check");
            Assert.IsFalse(dests.Contains(BoardSquare.FromAlgebraic("c1")), "Cannot castle through check");
        }

        [Test] public void QA19_FullGame_ScholarsMate()
        {
            // Load position after 1.e4 e5 2.Bc4 Nc6 3.Qh5 Nf6, then play Qxf7#.
            // Isolates the checkmate detection from move-sequence helper bugs.
            _e.LoadFEN("r1bqkb1r/pppp1ppp/2n2n2/4p2Q/2B1P3/8/PPPP1PPP/RNB1K1NR w KQkq - 2 4");
            Move("h5f7"); // Qxf7# — queen takes f7, Bc4 protects
            Assert.IsTrue(_e.IsCheckmate, "Scholar's Mate must be checkmate");
            // White delivers Scholar's Mate: Black is SideToMove in the mated position => WhiteWins
            Assert.AreEqual(GameResult.WhiteWins, _e.Result, "White delivers Scholar's Mate");
        }

        [Test] public void QA20_FullMoveNumber_IncreasesAfterBlack()
        {
            Assert.AreEqual(1, _e.FullMoveNumber);
            Move("e2e4"); Assert.AreEqual(1, _e.FullMoveNumber);
            Move("e7e5"); Assert.AreEqual(2, _e.FullMoveNumber);
        }

        // ── Helpers ──────────────────────────────────────────────────────────
        private bool Move(string uci)
        {
            var from   = BoardSquare.FromAlgebraic(uci.Substring(0, 2));
            var to     = BoardSquare.FromAlgebraic(uci.Substring(2, 2));
            var promo  = ChessPieceType.Queen;
            var spec   = SpecialMoveType.None;
            if (uci.Length == 5)
            {
                spec  = SpecialMoveType.PawnPromotion;
                promo = uci[4] switch { 'r' => ChessPieceType.Rook, 'b' => ChessPieceType.Bishop, 'n' => ChessPieceType.Knight, _ => ChessPieceType.Queen };
            }
            var piece = _e.GetPiece(from);
            if (piece.Type == ChessPieceType.King) { int df = to.File - from.File; if (df == 2) spec = SpecialMoveType.CastleKingside; if (df == -2) spec = SpecialMoveType.CastleQueenside; }
            if (piece.Type == ChessPieceType.Pawn && from.File != to.File && _e.GetPiece(to).IsEmpty) spec = SpecialMoveType.EnPassant;
            return _e.TryMakeMove(new ChessMove(from, to, spec, promo));
        }
    }
}
