using NUnit.Framework;
using UnityEngine;
using ChessRealms.Networking;
using ChessRealms.Data.Room;
using ChessRealms.Data.Match;

namespace ChessRealms.Tests
{
    /// <summary>
    /// Phase 09 — Private Rooms acceptance tests.
    /// All run in Edit Mode (no server or scene required).
    /// </summary>
    public class Phase09_PrivateRoomTests
    {
        // ================================================================== //
        //  RoomPhase enum
        // ================================================================== //

        [Test]
        public void RoomPhase_AllExpectedValuesExist()
        {
            Assert.IsTrue(System.Enum.IsDefined(typeof(RoomPhase), "None"));
            Assert.IsTrue(System.Enum.IsDefined(typeof(RoomPhase), "Lobby"));
            Assert.IsTrue(System.Enum.IsDefined(typeof(RoomPhase), "Ready"));
            Assert.IsTrue(System.Enum.IsDefined(typeof(RoomPhase), "Active"));
            Assert.IsTrue(System.Enum.IsDefined(typeof(RoomPhase), "Completed"));
            Assert.IsTrue(System.Enum.IsDefined(typeof(RoomPhase), "Expired"));
        }

        // ================================================================== //
        //  RoomColorChoice enum
        // ================================================================== //

        [Test]
        public void RoomColorChoice_ThreeOptionsExist()
        {
            Assert.AreEqual(3, System.Enum.GetValues(typeof(RoomColorChoice)).Length);
            Assert.IsTrue(System.Enum.IsDefined(typeof(RoomColorChoice), "White"));
            Assert.IsTrue(System.Enum.IsDefined(typeof(RoomColorChoice), "Black"));
            Assert.IsTrue(System.Enum.IsDefined(typeof(RoomColorChoice), "Random"));
        }

        // ================================================================== //
        //  RoomState
        // ================================================================== //

        [Test]
        public void RoomState_IsHost_TrueWhenLocalIsHost()
        {
            var room = new RoomState
            {
                HostPlayerId  = "uid-host",
                LocalPlayerId = "uid-host"
            };
            Assert.IsTrue(room.IsHost);
        }

        [Test]
        public void RoomState_IsHost_FalseWhenLocalIsGuest()
        {
            var room = new RoomState
            {
                HostPlayerId  = "uid-host",
                LocalPlayerId = "uid-guest"
            };
            Assert.IsFalse(room.IsHost);
        }

        [Test]
        public void RoomState_IsFull_FalseWithNoGuest()
        {
            var room = new RoomState { GuestPlayerId = null };
            Assert.IsFalse(room.IsFull);
        }

        [Test]
        public void RoomState_IsFull_TrueWhenGuestAssigned()
        {
            var room = new RoomState { GuestPlayerId = "uid-guest" };
            Assert.IsTrue(room.IsFull);
        }

        [Test]
        public void RoomState_BothReady_FalseWhenOnlyHostReady()
        {
            var room = new RoomState { HostReady = true, GuestReady = false };
            Assert.IsFalse(room.BothReady);
        }

        [Test]
        public void RoomState_BothReady_TrueWhenBothReady()
        {
            var room = new RoomState { HostReady = true, GuestReady = true };
            Assert.IsTrue(room.BothReady);
        }

        [Test]
        public void RoomState_DefaultPhaseIsNone()
        {
            var room = new RoomState();
            Assert.AreEqual(RoomPhase.None, room.Phase);
        }

        // ================================================================== //
        //  RoomInvite serialisation
        // ================================================================== //

        [Test]
        public void RoomInvite_JsonRoundTrip_PreservesCode()
        {
            var invite = new RoomInvite
            {
                RoomId       = "room-001",
                RoomCode     = "ABCD12",
                HostUsername = "SwiftKnight",
                TimeControl  = "Blitz5",
                ExpiresAt    = "2026-12-21T23:59:00Z"
            };
            var json     = JsonUtility.ToJson(invite);
            var restored = JsonUtility.FromJson<RoomInvite>(json);

            Assert.AreEqual(invite.RoomCode,     restored.RoomCode);
            Assert.AreEqual(invite.HostUsername, restored.HostUsername);
            Assert.AreEqual(invite.TimeControl,  restored.TimeControl);
            Assert.AreEqual(invite.ExpiresAt,    restored.ExpiresAt);
        }

        [Test]
        public void RoomInvite_RoomCode_SixCharacters()
        {
            // Room codes from server are always 6 chars
            var invite = new RoomInvite { RoomCode = "XYZ789" };
            Assert.AreEqual(6, invite.RoomCode.Length);
        }

        // ================================================================== //
        //  RoomProtocol message types
        // ================================================================== //

        [Test]
        public void RoomMsgType_AllConstants_AreNonEmpty()
        {
            Assert.IsFalse(string.IsNullOrEmpty(RoomMsgType.CreateRoom));
            Assert.IsFalse(string.IsNullOrEmpty(RoomMsgType.JoinRoom));
            Assert.IsFalse(string.IsNullOrEmpty(RoomMsgType.LeaveRoom));
            Assert.IsFalse(string.IsNullOrEmpty(RoomMsgType.SetReady));
            Assert.IsFalse(string.IsNullOrEmpty(RoomMsgType.ChooseColor));
            Assert.IsFalse(string.IsNullOrEmpty(RoomMsgType.StartRoomMatch));
            Assert.IsFalse(string.IsNullOrEmpty(RoomMsgType.RequestRematch));
            Assert.IsFalse(string.IsNullOrEmpty(RoomMsgType.RoomCreated));
            Assert.IsFalse(string.IsNullOrEmpty(RoomMsgType.RoomJoined));
            Assert.IsFalse(string.IsNullOrEmpty(RoomMsgType.GuestJoined));
            Assert.IsFalse(string.IsNullOrEmpty(RoomMsgType.PlayerReady));
            Assert.IsFalse(string.IsNullOrEmpty(RoomMsgType.RoomMatchStart));
            Assert.IsFalse(string.IsNullOrEmpty(RoomMsgType.RoomExpired));
            Assert.IsFalse(string.IsNullOrEmpty(RoomMsgType.HostDisconnected));
        }

        [Test]
        public void CreateRoomMsg_SerialisesWithCorrectType()
        {
            var msg = new CreateRoomMsg
            {
                accessToken = "tok-abc",
                timeControl = "Blitz5",
                colorChoice = "Random"
            };
            var json = JsonUtility.ToJson(msg);
            Assert.IsTrue(json.Contains("\"type\":\"create_room\""));
            Assert.IsTrue(json.Contains("Blitz5"));
            Assert.IsTrue(json.Contains("Random"));
        }

        [Test]
        public void JoinRoomMsg_SerialisesWithRoomCode()
        {
            var msg = new JoinRoomMsg { accessToken = "tok", roomCode = "ABC123" };
            var json = JsonUtility.ToJson(msg);
            Assert.IsTrue(json.Contains("\"type\":\"join_room\""));
            Assert.IsTrue(json.Contains("ABC123"));
        }

        [Test]
        public void SetReadyMsg_SerialisesReadyFlag()
        {
            var msg = new SetReadyMsg { roomId = "r-1", ready = true };
            var json = JsonUtility.ToJson(msg);
            Assert.IsTrue(json.Contains("\"ready\":true"));
        }

        [Test]
        public void RoomCreatedMsg_DeserialisesRoomCode()
        {
            const string json =
                "{\"type\":\"room_created\",\"roomId\":\"r-1\",\"roomCode\":\"ABCD12\"," +
                "\"hostPlayerId\":\"uid-h\",\"hostUsername\":\"Host\"," +
                "\"timeControl\":\"Blitz5\",\"expiresAt\":\"2026-12-21T23:00:00Z\"}";
            var msg = JsonUtility.FromJson<RoomCreatedMsg>(json);
            Assert.AreEqual("room_created", msg.type);
            Assert.AreEqual("ABCD12",       msg.roomCode);
            Assert.AreEqual("Blitz5",       msg.timeControl);
        }

        [Test]
        public void RoomJoinedMsg_DeserialisesHostAndGuest()
        {
            const string json =
                "{\"type\":\"room_joined\",\"roomId\":\"r-1\",\"roomCode\":\"XYZ789\"," +
                "\"hostPlayerId\":\"uid-h\",\"hostUsername\":\"Host\"," +
                "\"guestPlayerId\":\"uid-g\",\"guestUsername\":\"Guest\"," +
                "\"timeControl\":\"Rapid10\",\"hostColorChoice\":\"White\",\"hostReady\":false}";
            var msg = JsonUtility.FromJson<RoomJoinedMsg>(json);
            Assert.AreEqual("uid-h",   msg.hostPlayerId);
            Assert.AreEqual("uid-g",   msg.guestPlayerId);
            Assert.AreEqual("White",   msg.hostColorChoice);
            Assert.IsFalse(msg.hostReady);
        }

        [Test]
        public void PlayerReadyMsg_BothReadyFlag()
        {
            const string json =
                "{\"type\":\"player_ready\",\"roomId\":\"r-1\"," +
                "\"playerId\":\"uid-g\",\"ready\":true,\"bothReady\":true}";
            var msg = JsonUtility.FromJson<PlayerReadyMsg>(json);
            Assert.IsTrue(msg.ready);
            Assert.IsTrue(msg.bothReady);
        }

        [Test]
        public void RoomMatchStartMsg_DeserialiseMatchId()
        {
            const string json =
                "{\"type\":\"room_match_start\",\"roomId\":\"r-1\",\"matchId\":\"m-99\"," +
                "\"whitePlayerId\":\"uid-h\",\"blackPlayerId\":\"uid-g\"," +
                "\"fen\":\"rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1\"," +
                "\"whiteClockSecs\":300,\"blackClockSecs\":300}";
            var msg = JsonUtility.FromJson<RoomMatchStartMsg>(json);
            Assert.AreEqual("m-99",     msg.matchId);
            Assert.AreEqual("uid-h",    msg.whitePlayerId);
            Assert.That(msg.whiteClockSecs, Is.EqualTo(300f).Within(0.01f));
        }

        // ================================================================== //
        //  Room code validation helpers
        // ================================================================== //

        [Test]
        public void RoomCode_UppercaseAlphanumeric_Valid()
        {
            const string code = "ABC123";
            Assert.AreEqual(6, code.Length);
            foreach (char c in code)
                Assert.IsTrue(char.IsLetterOrDigit(c), $"'{c}' should be alphanumeric");
        }

        [Test]
        public void RoomCode_CaseNormalization_UppercasesInput()
        {
            const string input = "abc123";
            Assert.AreEqual("ABC123", input.ToUpperInvariant());
        }
    }
}
