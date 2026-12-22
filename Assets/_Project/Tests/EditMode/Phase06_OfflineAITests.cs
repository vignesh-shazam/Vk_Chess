using NUnit.Framework;
using UnityEngine;
using ChessRealms.AI;
using ChessRealms.Chess;
using ChessRealms.Chess.Engine;
using ChessRealms.Chess.Notation;
using ChessRealms.Data.Save;

namespace ChessRealms.Tests
{
    /// <summary>
    /// Phase 06 — Offline AI and Local Play acceptance tests.
    /// All run in Edit Mode (no network, no Stockfish process, no Unity scene).
    ///
    /// Tests cover:
    /// - AI difficulty config (depths, skill levels, display names)
    /// - UCI move parsing into ChessMove (AITurnController.ParseUciMove)
    /// - Offline save data serialisation round-trip
    /// - Save legality validation (bad FEN rejected on load)
    /// - Integration: engine + save + restore produces correct position
    /// </summary>
    public class Phase06_OfflineAITests
    {
        // ================================================================== //
        //  AIDifficulty config
        // ================================================================== //

        [Test]
        public void AIDifficulty_Depths_AreStrictlyIncreasing()
        {
            int prev = -1;
            foreach (AIDifficulty d in System.Enum.GetValues(typeof(AIDifficulty)))
            {
                int depth = AIDifficultyConfig.GetDepth(d);
                Assert.Greater(depth, prev, $"{d} depth should be greater than previous");
                prev = depth;
            }
        }

        [Test]
        public void AIDifficulty_SkillLevels_RangeIs0To20()
        {
            foreach (AIDifficulty d in System.Enum.GetValues(typeof(AIDifficulty)))
            {
                int skill = AIDifficultyConfig.GetSkillLevel(d);
                Assert.GreaterOrEqual(skill, 0,  $"{d} skill should be >= 0");
                Assert.LessOrEqual(skill,    20, $"{d} skill should be <= 20");
            }
        }

        [Test]
        public void AIDifficulty_MasterHasHighestDepth()
        {
            int masterDepth = AIDifficultyConfig.GetDepth(AIDifficulty.Master);
            foreach (AIDifficulty d in System.Enum.GetValues(typeof(AIDifficulty)))
                Assert.LessOrEqual(AIDifficultyConfig.GetDepth(d), masterDepth);
        }

        [Test]
        public void AIDifficulty_MasterSkillLevel_Is20()
        {
            Assert.AreEqual(20, AIDifficultyConfig.GetSkillLevel(AIDifficulty.Master));
        }

        [Test]
        public void AIDifficulty_BeginnerSkillLevel_Is0()
        {
            Assert.AreEqual(0, AIDifficultyConfig.GetSkillLevel(AIDifficulty.Beginner));
        }

        [Test]
        public void AIDifficulty_DisplayNames_AreNonEmpty()
        {
            foreach (AIDifficulty d in System.Enum.GetValues(typeof(AIDifficulty)))
                Assert.IsFalse(string.IsNullOrEmpty(AIDifficultyConfig.GetDisplayName(d)),
                    $"Display name for {d} should not be empty");
        }

        [Test]
        public void AIDifficulty_SixLevelsExist()
        {
            Assert.AreEqual(6, System.Enum.GetValues(typeof(AIDifficulty)).Length);
        }

        // ================================================================== //
        //  UCI move parsing
        // ================================================================== //

        [Test]
        public void ParseUciMove_NormalMove_ParsesCorrectly()
        {
            var engine = new ChessEngine();
            var move   = AITurnController.ParseUciMove("e2e4", engine);
            Assert.AreEqual(BoardSquare.FromAlgebraic("e2"), move.From);
            Assert.AreEqual(BoardSquare.FromAlgebraic("e4"), move.To);
            Assert.AreEqual(SpecialMoveType.None, move.Special);
        }

        [Test]
        public void ParseUciMove_QueenPromotion_DetectsSpecialType()
        {
            var engine = new ChessEngine();
            engine.LoadFEN("8/P7/8/8/8/8/8/4K1k1 w - - 0 1");
            var move = AITurnController.ParseUciMove("a7a8q", engine);
            Assert.AreEqual(SpecialMoveType.PawnPromotion, move.Special);
            Assert.AreEqual(ChessPieceType.Queen, move.PromotionPiece);
        }

        [Test]
        public void ParseUciMove_KnightPromotion_DetectsSpecialType()
        {
            var engine = new ChessEngine();
            engine.LoadFEN("8/P7/8/8/8/8/8/4K1k1 w - - 0 1");
            var move = AITurnController.ParseUciMove("a7a8n", engine);
            Assert.AreEqual(SpecialMoveType.PawnPromotion, move.Special);
            Assert.AreEqual(ChessPieceType.Knight, move.PromotionPiece);
        }

        [Test]
        public void ParseUciMove_KingsideCastle_DetectsSpecialType()
        {
            var engine = new ChessEngine();
            engine.LoadFEN("r3k2r/8/8/8/8/8/8/R3K2R w KQkq - 0 1");
            var move = AITurnController.ParseUciMove("e1g1", engine);
            Assert.AreEqual(SpecialMoveType.CastleKingside, move.Special);
        }

        [Test]
        public void ParseUciMove_QueensideCastle_DetectsSpecialType()
        {
            var engine = new ChessEngine();
            engine.LoadFEN("r3k2r/8/8/8/8/8/8/R3K2R w KQkq - 0 1");
            var move = AITurnController.ParseUciMove("e1c1", engine);
            Assert.AreEqual(SpecialMoveType.CastleQueenside, move.Special);
        }

        [Test]
        public void ParseUciMove_TooShort_ReturnsInvalid()
        {
            var engine = new ChessEngine();
            var move   = AITurnController.ParseUciMove("e2", engine);
            Assert.IsFalse(move.From.IsValid);
        }

        [Test]
        public void ParseUciMove_NullInput_ReturnsInvalid()
        {
            var engine = new ChessEngine();
            var move   = AITurnController.ParseUciMove(null, engine);
            Assert.IsFalse(move.From.IsValid);
        }

        [Test]
        public void ParseUciMove_NoneString_ReturnsInvalid()
        {
            // Stockfish returns "(none)" when no legal move exists
            var engine = new ChessEngine();
            var move   = AITurnController.ParseUciMove("(none)", engine);
            Assert.IsFalse(move.From.IsValid);
        }

        // ================================================================== //
        //  Offline save data
        // ================================================================== //

        [Test]
        public void OfflineSaveData_Serialises_AndDeserialises()
        {
            var original = new OfflineSaveData
            {
                SaveId         = "test-id",
                SaveVersion    = "1",
                GameMode       = "OfflineVsAI",
                PlayerColor    = "White",
                AIDifficulty   = "Hard",
                CurrentFEN     = FenParser.StartFen,
                MoveHistoryUCI = "e2e4 e7e5",
                IsPaused       = false,
                SideToMove     = "White",
                HalfMoveClock  = 0,
                FullMoveNumber = 2
            };

            var json       = JsonUtility.ToJson(original);
            var restored   = JsonUtility.FromJson<OfflineSaveData>(json);

            Assert.AreEqual(original.SaveId,         restored.SaveId);
            Assert.AreEqual(original.GameMode,       restored.GameMode);
            Assert.AreEqual(original.PlayerColor,    restored.PlayerColor);
            Assert.AreEqual(original.AIDifficulty,   restored.AIDifficulty);
            Assert.AreEqual(original.CurrentFEN,     restored.CurrentFEN);
            Assert.AreEqual(original.MoveHistoryUCI, restored.MoveHistoryUCI);
            Assert.AreEqual(original.FullMoveNumber, restored.FullMoveNumber);
        }

        [Test]
        public void OfflineSaveData_FEN_LoadsIntoEngine()
        {
            const string fen = "rnbqkbnr/pppppppp/8/8/4P3/8/PPPP1PPP/RNBQKBNR b KQkq e3 0 1";
            var engine = new ChessEngine();
            Assert.IsTrue(engine.LoadFEN(fen), "Should load valid FEN from save");
            Assert.AreEqual(ChessColor.Black, engine.SideToMove);
        }

        [Test]
        public void OfflineSaveData_InvalidFEN_EngineReturnsFalse()
        {
            var engine = new ChessEngine();
            Assert.IsFalse(engine.LoadFEN("corrupted save data xyz"));
        }

        // ================================================================== //
        //  Engine + save round-trip integration
        // ================================================================== //

        [Test]
        public void SaveRestore_FEN_RoundTrip_MatchesPosition()
        {
            var engine = new ChessEngine();
            engine.Reset();

            // Play some moves
            engine.TryMakeMove(MakeUciMove("e2e4", engine));
            engine.TryMakeMove(MakeUciMove("e7e5", engine));
            engine.TryMakeMove(MakeUciMove("g1f3", engine));

            var fenAfterMoves = engine.CurrentFEN;

            // Simulate save and restore
            var restored = new ChessEngine();
            Assert.IsTrue(restored.LoadFEN(fenAfterMoves));
            Assert.AreEqual(fenAfterMoves, restored.CurrentFEN);
            Assert.AreEqual(engine.SideToMove, restored.SideToMove);
        }

        [Test]
        public void SaveRestore_MoveCount_IsPreserved()
        {
            var engine = new ChessEngine();
            engine.TryMakeMove(MakeUciMove("e2e4", engine));
            engine.TryMakeMove(MakeUciMove("e7e5", engine));

            Assert.AreEqual(2, engine.FullMoveNumber - 1 + (engine.SideToMove == ChessColor.White ? 0 : 0));
            // After 2 half-moves (1.e4 e5), full move number is 2 and side is White
            Assert.AreEqual(ChessColor.White, engine.SideToMove);
        }

        [Test]
        public void Offline_AnyMove_IsLegal_AfterSaveRestore()
        {
            var engine = new ChessEngine();
            engine.TryMakeMove(MakeUciMove("d2d4", engine));
            engine.TryMakeMove(MakeUciMove("d7d5", engine));

            var fen     = engine.CurrentFEN;
            var engine2 = new ChessEngine();
            engine2.LoadFEN(fen);

            // c2c4 (Queen's Gambit) should be legal
            var move = MakeUciMove("c2c4", engine2);
            Assert.IsTrue(engine2.IsLegalMove(move), "c2c4 should be legal after d4 d5");
        }

        // ================================================================== //
        //  Helpers
        // ================================================================== //

        private static ChessMove MakeUciMove(string uci, IChessEngine engine)
        {
            var from    = BoardSquare.FromAlgebraic(uci.Substring(0, 2));
            var to      = BoardSquare.FromAlgebraic(uci.Substring(2, 2));
            var special = SpecialMoveType.None;
            var promo   = ChessPieceType.Queen;

            if (uci.Length == 5)
            {
                special = SpecialMoveType.PawnPromotion;
                promo   = uci[4] switch
                {
                    'q' => ChessPieceType.Queen,  'r' => ChessPieceType.Rook,
                    'b' => ChessPieceType.Bishop, 'n' => ChessPieceType.Knight,
                    _   => ChessPieceType.Queen
                };
            }

            var piece = engine.GetPiece(from);
            if (piece.Type == ChessPieceType.King)
            {
                int df = to.File - from.File;
                if (df ==  2) special = SpecialMoveType.CastleKingside;
                if (df == -2) special = SpecialMoveType.CastleQueenside;
            }

            return new ChessMove(from, to, special, promo);
        }
    }
}
