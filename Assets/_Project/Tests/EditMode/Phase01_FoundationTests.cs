using NUnit.Framework;
using ChessRealms.Chess;
using ChessRealms.Core;

namespace ChessRealms.Tests
{
    /// <summary>
    /// Phase 01 — Foundation acceptance tests.
    /// These run in the Unity Test Runner (Edit Mode).
    /// All tests must pass before Phase 01 is marked complete.
    /// </summary>
    public class Phase01_FoundationTests
    {
        // ------------------------------------------------------------------ //
        //  BoardSquare
        // ------------------------------------------------------------------ //

        [Test]
        public void BoardSquare_ValidSquare_IsValid()
        {
            var sq = new BoardSquare(0, 0);
            Assert.IsTrue(sq.IsValid);
        }

        [Test]
        public void BoardSquare_OutOfRange_IsInvalid()
        {
            var sq = new BoardSquare(-1, 0);
            Assert.IsFalse(sq.IsValid);

            var sq2 = new BoardSquare(8, 0);
            Assert.IsFalse(sq2.IsValid);
        }

        [Test]
        public void BoardSquare_AlgebraicConversion_RoundTrip()
        {
            var sq = new BoardSquare(4, 3); // e4
            Assert.AreEqual("e4", sq.Algebraic);

            var parsed = BoardSquare.FromAlgebraic("e4");
            Assert.AreEqual(sq, parsed);
        }

        [Test]
        public void BoardSquare_AllSquares_ValidAlgebraic()
        {
            for (int f = 0; f < 8; f++)
            {
                for (int r = 0; r < 8; r++)
                {
                    var sq = new BoardSquare(f, r);
                    var rt = BoardSquare.FromAlgebraic(sq.Algebraic);
                    Assert.AreEqual(sq, rt, $"Round-trip failed for file={f} rank={r}");
                }
            }
        }

        [Test]
        public void BoardSquare_Equality_Works()
        {
            var a = new BoardSquare(3, 5);
            var b = new BoardSquare(3, 5);
            var c = new BoardSquare(4, 5);
            Assert.AreEqual(a, b);
            Assert.AreNotEqual(a, c);
            Assert.IsTrue(a == b);
            Assert.IsTrue(a != c);
        }

        // ------------------------------------------------------------------ //
        //  ChessMove
        // ------------------------------------------------------------------ //

        [Test]
        public void ChessMove_NormalMove_ToStringUCI()
        {
            var move = new ChessMove(new BoardSquare(4, 1), new BoardSquare(4, 3)); // e2e4
            Assert.AreEqual("e2e4", move.ToString());
        }

        [Test]
        public void ChessMove_Promotion_ToStringIncludesPiece()
        {
            var move = new ChessMove(
                new BoardSquare(4, 6),
                new BoardSquare(4, 7),
                SpecialMoveType.PawnPromotion,
                ChessPieceType.Queen);
            Assert.IsTrue(move.ToString().EndsWith("q"), $"Expected promotion suffix 'q', got: {move}");
        }

        // ------------------------------------------------------------------ //
        //  ChessPiece
        // ------------------------------------------------------------------ //

        [Test]
        public void ChessPiece_Empty_IsEmpty()
        {
            Assert.IsTrue(ChessPiece.Empty.IsEmpty);
        }

        [Test]
        public void ChessPiece_WhiteKing_IsNotEmpty()
        {
            var piece = new ChessPiece(ChessPieceType.King, ChessColor.White);
            Assert.IsFalse(piece.IsEmpty);
            Assert.AreEqual(ChessPieceType.King, piece.Type);
            Assert.AreEqual(ChessColor.White, piece.Color);
        }

        // ------------------------------------------------------------------ //
        //  EventBus
        // ------------------------------------------------------------------ //

        [Test]
        public void EventBus_PublishSubscribe_HandlerReceivesEvent()
        {
            bool received = false;
            EventBus.Subscribe<StalemateEvent>(_ => received = true);
            EventBus.Publish(new StalemateEvent());
            EventBus.Unsubscribe<StalemateEvent>(_ => received = true);

            Assert.IsTrue(received);
        }

        [Test]
        public void EventBus_UnsubscribeBeforePublish_HandlerNotCalled()
        {
            int count = 0;
            void Handler(GamePausedEvent _) => count++;

            EventBus.Subscribe<GamePausedEvent>(Handler);
            EventBus.Unsubscribe<GamePausedEvent>(Handler);
            EventBus.Publish(new GamePausedEvent());

            Assert.AreEqual(0, count);
        }

        [Test]
        public void EventBus_ClearAll_RemovesAllHandlers()
        {
            int count = 0;
            EventBus.Subscribe<GameResumedEvent>(_ => count++);
            EventBus.ClearAll();
            EventBus.Publish(new GameResumedEvent());
            Assert.AreEqual(0, count);
        }
    }
}
