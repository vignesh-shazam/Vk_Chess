using NUnit.Framework;
using UnityEngine;
using ChessRealms.Networking;
using ChessRealms.Data.Match;
using ChessRealms.Chess;

namespace ChessRealms.Tests
{
    /// <summary>
    /// Phase 08 — Online Matchmaking acceptance tests.
    /// All run in Edit Mode (no network, no server required).
    ///
    /// Tests cover:
    /// - MatchProtocol message serialisation / deserialisation
    /// - TimeControl enum values
    /// - MatchPhase state transitions
    /// - LiveMatchState data model
    /// - MatchRecord serialisation
    /// - Clock display formatting
    /// </summary>
    public class Phase08_OnlineMatchmakingTests
    {
        // ================================================================== //
        //  TimeControl
        // ================================================================== //

        [Test]
        public void TimeControl_Bullet1_Is60Seconds()
        {
            Assert.AreEqual(60, (int)TimeControl.Bullet1);
        }

        [Test]
        public void TimeControl_Blitz5_Is300Seconds()
        {
            Assert.AreEqual(300, (int)TimeControl.Blitz5);
        }

        [Test]
        public void TimeControl_Classical30_Is1800Seconds()
        {
            Assert.AreEqual(1800, (int)TimeControl.Classical30);
        }

        [Test]
        public void TimeControl_AllValues_ArePositive()
        {
            foreach (TimeControl tc in System.Enum.GetValues(typeof(TimeControl)))
                Assert.Greater((int)tc, 0, $"{tc} should be positive");
        }

        [Test]
        public void TimeControl_FivePresetsExist()
        {
            Assert.AreEqual(5, System.Enum.GetValues(typeof(TimeControl)).Length);
        }

        // ================================================================== //
        //  MatchPhase
        // ================================================================== //

        [Test]
        public void MatchPhase_AllExpectedValuesExist()
        {
            Assert.IsTrue(System.Enum.IsDefined(typeof(MatchPhase), "None"));
            Assert.IsTrue(System.Enum.IsDefined(typeof(MatchPhase), "Queuing"));
            Assert.IsTrue(System.Enum.IsDefined(typeof(MatchPhase), "Active"));
            Assert.IsTrue(System.Enum.IsDefined(typeof(MatchPhase), "Reconnecting"));
            Assert.IsTrue(System.Enum.IsDefined(typeof(MatchPhase), "Completed"));
            Assert.IsTrue(System.Enum.IsDefined(typeof(MatchPhase), "Abandoned"));
        }

        // ================================================================== //
        //  LiveMatchState
        // ================================================================== //

        [Test]
        public void LiveMatchState_DefaultPhaseIsNone()
        {
            var state = new LiveMatchState();
            Assert.AreEqual(MatchPhase.None, state.Phase);
        }

        [Test]
        public void LiveMatchState_DefaultIsWhiteTurnTrue()
        {
            var state = new LiveMatchState();
            Assert.IsTrue(state.IsWhiteTurn);
        }

        [Test]
        public void LiveMatchState_CanSetAllFields()
        {
            var state = new LiveMatchState
            {
                MatchId       = "match-123",
                WhitePlayerId = "uid-white",
                BlackPlayerId = "uid-black",
                WhiteUsername = "Swift",
                BlackUsername = "Bold",
                TimeControl   = TimeControl.Blitz3,
                Phase         = MatchPhase.Active,
                IsLocalWhite  = true,
                LocalPlayerId = "uid-white"
            };
            Assert.AreEqual("match-123",  state.MatchId);
            Assert.AreEqual(TimeControl.Blitz3, state.TimeControl);
            Assert.AreEqual(MatchPhase.Active,  state.Phase);
            Assert.IsTrue(state.IsLocalWhite);
        }

        // ================================================================== //
        //  MatchRecord serialisation
        // ================================================================== //

        [Test]
        public void MatchRecord_JsonRoundTrip_PreservesFields()
        {
            var record = new MatchRecord
            {
                MatchId        = "m-001",
                WhitePlayerId  = "uid-w",
                BlackPlayerId  = "uid-b",
                WhiteUsername  = "Swift",
                BlackUsername  = "Bold",
                TimeControl    = "Blitz5",
                Result         = "WhiteWins",
                EndReason      = "checkmate",
                MoveHistoryUCI = "e2e4 e7e5 g1f3",
                StartedAt      = "2026-12-21T10:00:00Z",
                EndedAt        = "2026-12-21T10:05:00Z"
            };

            var json     = JsonUtility.ToJson(record);
            var restored = JsonUtility.FromJson<MatchRecord>(json);

            Assert.AreEqual(record.MatchId,       restored.MatchId);
            Assert.AreEqual(record.Result,         restored.Result);
            Assert.AreEqual(record.EndReason,      restored.EndReason);
            Assert.AreEqual(record.MoveHistoryUCI, restored.MoveHistoryUCI);
        }

        // ================================================================== //
        //  Protocol message types
        // ================================================================== //

        [Test]
        public void MsgType_AllConstants_AreNonEmpty()
        {
            Assert.IsFalse(string.IsNullOrEmpty(MsgType.JoinQueue));
            Assert.IsFalse(string.IsNullOrEmpty(MsgType.MakeMove));
            Assert.IsFalse(string.IsNullOrEmpty(MsgType.MoveConfirmed));
            Assert.IsFalse(string.IsNullOrEmpty(MsgType.MoveRejected));
            Assert.IsFalse(string.IsNullOrEmpty(MsgType.OpponentMove));
            Assert.IsFalse(string.IsNullOrEmpty(MsgType.GameOver));
            Assert.IsFalse(string.IsNullOrEmpty(MsgType.StateSync));
            Assert.IsFalse(string.IsNullOrEmpty(MsgType.Reconnect));
            Assert.IsFalse(string.IsNullOrEmpty(MsgType.Ping));
            Assert.IsFalse(string.IsNullOrEmpty(MsgType.Pong));
        }

        [Test]
        public void JoinQueueMsg_SerialisesCorrectly()
        {
            var msg = new JoinQueueMsg
            {
                playerId    = "uid-123",
                accessToken = "token-abc",
                timeControl = "Blitz5"
            };
            var json = JsonUtility.ToJson(msg);
            Assert.IsTrue(json.Contains("\"type\":\"join_queue\""));
            Assert.IsTrue(json.Contains("uid-123"));
            Assert.IsTrue(json.Contains("Blitz5"));
        }

        [Test]
        public void MakeMoveMsg_SerialisesCorrectly()
        {
            var msg = new MakeMoveMsg
            {
                matchId   = "m-001",
                uciMove   = "e2e4",
                requestId = "req-123"
            };
            var json = JsonUtility.ToJson(msg);
            Assert.IsTrue(json.Contains("\"type\":\"make_move\""));
            Assert.IsTrue(json.Contains("e2e4"));
        }

        [Test]
        public void TypeEnvelope_DeserialiseDiscriminator()
        {
            const string json = "{\"type\":\"match_found\",\"matchId\":\"m-001\"}";
            var env = JsonUtility.FromJson<TypeEnvelope>(json);
            Assert.AreEqual("match_found", env.type);
        }

        [Test]
        public void GameOverMsg_DeserialiseResult()
        {
            const string json =
                "{\"type\":\"game_over\",\"matchId\":\"m-1\",\"result\":\"WhiteWins\"," +
                "\"reason\":\"checkmate\",\"winnerPlayerId\":\"uid-w\"," +
                "\"whiteRatingAfter\":1250,\"blackRatingAfter\":1150}";
            var msg = JsonUtility.FromJson<GameOverMsg>(json);
            Assert.AreEqual("game_over",  msg.type);
            Assert.AreEqual("WhiteWins",  msg.result);
            Assert.AreEqual("checkmate",  msg.reason);
            Assert.AreEqual(1250, msg.whiteRatingAfter);
        }

        [Test]
        public void StateSyncMsg_DeserialiseIsWhiteTurn()
        {
            const string json =
                "{\"type\":\"state_sync\",\"matchId\":\"m-1\"," +
                "\"fen\":\"rnbqkbnr/pppppppp/8/8/4P3/8/PPPP1PPP/RNBQKBNR b KQkq e3 0 1\"," +
                "\"moveHistoryUCI\":\"e2e4\",\"whiteClockSecs\":295,\"blackClockSecs\":300," +
                "\"isWhiteTurn\":false}";
            var msg = JsonUtility.FromJson<StateSyncMsg>(json);
            Assert.IsFalse(msg.isWhiteTurn);
            Assert.That(msg.whiteClockSecs, Is.EqualTo(295f).Within(0.01f));
        }

        // ================================================================== //
        //  Clock display
        // ================================================================== //

        [Test]
        public void ClockDisplay_300Seconds_Shows5Minutes()
        {
            // Simulate the MatchClock.GetDisplay logic
            float secs = 300f;
            int m = (int)secs / 60;
            int s = (int)secs % 60;
            Assert.AreEqual("5:00", $"{m}:{s:D2}");
        }

        [Test]
        public void ClockDisplay_65Seconds_Shows1Min05()
        {
            float secs = 65f;
            int m = (int)secs / 60;
            int s = (int)secs % 60;
            Assert.AreEqual("1:05", $"{m}:{s:D2}");
        }

        [Test]
        public void ClockDisplay_0Seconds_Shows0Min00()
        {
            float secs = 0f;
            int m = (int)secs / 60;
            int s = (int)secs % 60;
            Assert.AreEqual("0:00", $"{m}:{s:D2}");
        }

        // ================================================================== //
        //  Move validation helpers (reuse Phase 05 engine)
        // ================================================================== //

        [Test]
        public void OnlineMove_ParseUCI_e2e4_IsLegalInStartPosition()
        {
            var engine = new Chess.Engine.ChessEngine();
            var move   = AI.AITurnController.ParseUciMove("e2e4", engine);
            Assert.IsTrue(engine.IsLegalMove(move), "e2e4 should be legal from start");
        }

        [Test]
        public void OnlineMove_ParseUCI_InvalidMove_IsNotLegal()
        {
            var engine = new Chess.Engine.ChessEngine();
            var move   = AI.AITurnController.ParseUciMove("e2e5", engine); // illegal leap
            Assert.IsFalse(engine.IsLegalMove(move), "e2e5 should not be legal");
        }
    }
}
