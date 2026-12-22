using System;
using System.Threading.Tasks;
using NUnit.Framework;
using ChessRealms.Auth;
using ChessRealms.Data.Social;
using ChessRealms.Social;

namespace ChessRealms.Tests
{
    /// <summary>
    /// Phase 15 -- Friends and Social Features acceptance tests.
    /// All run in Edit Mode (no server or scene required).
    /// </summary>
    public class Phase15_SocialTests
    {
        // ================================================================== //
        //  Data model enums
        // ================================================================== //

        [Test]
        public void FriendRequestStatus_AllValuesExist()
        {
            foreach (var v in new[] { "Pending","Accepted","Declined","Cancelled","Blocked" })
                Assert.IsTrue(Enum.IsDefined(typeof(FriendRequestStatus), v));
        }

        [Test]
        public void PresenceStatus_AllValuesExist()
        {
            foreach (var v in new[] { "Offline","Online","InGame","Away" })
                Assert.IsTrue(Enum.IsDefined(typeof(PresenceStatus), v));
        }

        [Test]
        public void ChatMessageType_AllValuesExist()
        {
            foreach (var v in new[] { "Text","Emote","SystemMessage" })
                Assert.IsTrue(Enum.IsDefined(typeof(ChatMessageType), v));
        }

        [Test]
        public void ReportReason_AllValuesExist()
        {
            foreach (var v in new[] { "Cheating","Harassment","InappropriateName","Spam","Other" })
                Assert.IsTrue(Enum.IsDefined(typeof(ReportReason), v));
        }

        // ================================================================== //
        //  EmoteIds
        // ================================================================== //

        [Test]
        public void EmoteIds_AllHaveNonEmptyStrings()
        {
            foreach (var id in EmoteIds.All)
                Assert.IsFalse(string.IsNullOrEmpty(id), $"Emote ID should not be empty");
        }

        [Test]
        public void EmoteIds_AtLeastFiveEmotes()
        {
            Assert.GreaterOrEqual(EmoteIds.All.Length, 5);
        }

        [Test]
        public void EmoteIds_NoDuplicates()
        {
            var seen = new System.Collections.Generic.HashSet<string>();
            foreach (var id in EmoteIds.All)
                Assert.IsTrue(seen.Add(id), $"Duplicate emote ID: {id}");
        }

        // ================================================================== //
        //  FriendProfile
        // ================================================================== //

        [Test]
        public void FriendProfile_IsOnline_TrueForOnlineAndInGame()
        {
            Assert.IsTrue(new FriendProfile  { Presence = PresenceStatus.Online  }.IsOnline);
            Assert.IsTrue(new FriendProfile  { Presence = PresenceStatus.InGame  }.IsOnline);
            Assert.IsFalse(new FriendProfile { Presence = PresenceStatus.Offline }.IsOnline);
            Assert.IsFalse(new FriendProfile { Presence = PresenceStatus.Away    }.IsOnline);
        }

        // ================================================================== //
        //  FriendService
        // ================================================================== //

        private (FriendService svc, MockAuthService auth) CreateFriendService(bool signedIn = true)
        {
            var mock = new MockAuthService();
            if (signedIn) mock.SignInWithGoogleAsync().GetAwaiter().GetResult();
            return (new FriendService(mock), mock);
        }

        [Test]
        public async Task FriendService_SendRequest_AddsToSentList()
        {
            var (svc, _) = CreateFriendService();
            var ok = await svc.SendRequestAsync("uid-other");
            Assert.IsTrue(ok);
            Assert.AreEqual(1, svc.PendingSent.Count);
            Assert.AreEqual("uid-other", svc.PendingSent[0].RecipientId);
        }

        [Test]
        public async Task FriendService_SendRequest_AlreadyFriend_ReturnsFalse()
        {
            var (svc, _) = CreateFriendService();
            svc.Friends.Add(new FriendProfile { PlayerId = "uid-friend" });
            var ok = await svc.SendRequestAsync("uid-friend");
            Assert.IsFalse(ok);
        }

        [Test]
        public async Task FriendService_SendRequest_BlockedPlayer_ReturnsFalse()
        {
            var (svc, _) = CreateFriendService();
            await svc.BlockPlayerAsync("uid-blocked");
            var ok = await svc.SendRequestAsync("uid-blocked");
            Assert.IsFalse(ok);
        }

        [Test]
        public async Task FriendService_AcceptRequest_AddsFriendAndRemovesPending()
        {
            var (svc, auth) = CreateFriendService();
            var req = new FriendRequest
            {
                RequestId      = "req-1",
                SenderId       = "uid-sender",
                SenderUsername = "Sender",
                RecipientId    = auth.CurrentSession.UserId,
                Status         = FriendRequestStatus.Pending
            };
            svc.PendingReceived.Add(req);

            var ok = await svc.AcceptRequestAsync("req-1");
            Assert.IsTrue(ok);
            Assert.AreEqual(0, svc.PendingReceived.Count);
            Assert.AreEqual(1, svc.Friends.Count);
            Assert.AreEqual("uid-sender", svc.Friends[0].PlayerId);
        }

        [Test]
        public async Task FriendService_DeclineRequest_RemovesPending()
        {
            var (svc, _) = CreateFriendService();
            svc.PendingReceived.Add(new FriendRequest
            {
                RequestId = "req-2", SenderId = "uid-s", RecipientId = "uid-r",
                Status = FriendRequestStatus.Pending
            });
            var ok = await svc.DeclineRequestAsync("req-2");
            Assert.IsTrue(ok);
            Assert.AreEqual(0, svc.PendingReceived.Count);
        }

        [Test]
        public async Task FriendService_RemoveFriend_RemovesFromList()
        {
            var (svc, _) = CreateFriendService();
            svc.Friends.Add(new FriendProfile { PlayerId = "uid-f" });
            var ok = await svc.RemoveFriendAsync("uid-f");
            Assert.IsTrue(ok);
            Assert.AreEqual(0, svc.Friends.Count);
        }

        [Test]
        public async Task FriendService_Block_RemovesFriendAndPendingRequests()
        {
            var (svc, _) = CreateFriendService();
            svc.Friends.Add(new FriendProfile { PlayerId = "uid-block" });
            svc.PendingReceived.Add(new FriendRequest
            {
                RequestId = "rq", SenderId = "uid-block", RecipientId = "me",
                Status = FriendRequestStatus.Pending
            });

            await svc.BlockPlayerAsync("uid-block");

            Assert.IsFalse(svc.IsAlreadyFriend("uid-block"), "Should not be friend after block");
            Assert.AreEqual(0, svc.PendingReceived.Count, "Pending request should be removed");
            Assert.IsTrue(svc.IsBlocked("uid-block"));
        }

        [Test]
        public async Task FriendService_Unblock_RemovesFromBlockList()
        {
            var (svc, _) = CreateFriendService();
            await svc.BlockPlayerAsync("uid-x");
            Assert.IsTrue(svc.IsBlocked("uid-x"));
            await svc.UnblockPlayerAsync("uid-x");
            Assert.IsFalse(svc.IsBlocked("uid-x"));
        }

        [Test]
        public async Task FriendService_GetOnlineFriends_FiltersCorrectly()
        {
            var (svc, _) = CreateFriendService();
            svc.Friends.Add(new FriendProfile { PlayerId = "a", Presence = PresenceStatus.Online });
            svc.Friends.Add(new FriendProfile { PlayerId = "b", Presence = PresenceStatus.Offline });
            svc.Friends.Add(new FriendProfile { PlayerId = "c", Presence = PresenceStatus.InGame });
            var online = svc.GetOnlineFriends();
            Assert.AreEqual(2, online.Count);
        }

        [Test]
        public async Task FriendService_Report_SetsReportId()
        {
            var (svc, _) = CreateFriendService();
            var report = new PlayerReport
            {
                ReportedPlayerId = "uid-bad",
                Reason           = ReportReason.Cheating
            };
            var ok = await svc.ReportPlayerAsync(report);
            Assert.IsTrue(ok);
            Assert.IsFalse(string.IsNullOrEmpty(report.ReportId));
            Assert.IsFalse(string.IsNullOrEmpty(report.ReportedAt));
        }

        // ================================================================== //
        //  ChatService
        // ================================================================== //

        private ChatService CreateChatService(bool signedIn = true)
        {
            var auth    = new MockAuthService();
            if (signedIn) auth.SignInWithGoogleAsync().GetAwaiter().GetResult();
            var friends = new FriendService(auth);
            return new ChatService(auth, friends);
        }

        [Test]
        public async Task ChatService_SendMessage_AddsToHistory()
        {
            var svc = CreateChatService();
            var ok  = await svc.SendMessageAsync("uid-recipient", "Hello!");
            Assert.IsTrue(ok);
            Assert.AreEqual(1, svc.ActiveHistory.Count);
            Assert.AreEqual("Hello!", svc.ActiveHistory[0].Content);
            Assert.AreEqual(ChatMessageType.Text, svc.ActiveHistory[0].Type);
        }

        [Test]
        public async Task ChatService_SendMessage_Empty_ReturnsFalse()
        {
            var svc = CreateChatService();
            var ok  = await svc.SendMessageAsync("uid-r", "");
            Assert.IsFalse(ok);
        }

        [Test]
        public async Task ChatService_SendMessage_TooLong_TruncatesTo200()
        {
            var svc     = CreateChatService();
            var longMsg = new string('A', 300);
            await svc.SendMessageAsync("uid-r", longMsg);
            Assert.AreEqual(ChatService.MaxMessageLength, svc.ActiveHistory[0].Content.Length);
        }

        [Test]
        public async Task ChatService_SendEmote_ValidId_Succeeds()
        {
            var svc = CreateChatService();
            var ok  = await svc.SendEmoteAsync("uid-r", EmoteIds.GoodGame);
            Assert.IsTrue(ok);
            Assert.AreEqual(ChatMessageType.Emote, svc.ActiveHistory[0].Type);
            Assert.AreEqual(EmoteIds.GoodGame, svc.ActiveHistory[0].Content);
        }

        [Test]
        public async Task ChatService_SendEmote_InvalidId_ReturnsFalse()
        {
            var svc = CreateChatService();
            var ok  = await svc.SendEmoteAsync("uid-r", "not_a_valid_emote");
            Assert.IsFalse(ok);
        }

        [Test]
        public async Task ChatService_RateLimit_BlocksAfterMax()
        {
            var svc = CreateChatService();
            for (int i = 0; i < ChatService.MaxMessagesPerMinute; i++)
                await svc.SendMessageAsync("uid-r", $"msg {i}");

            var ok = await svc.SendMessageAsync("uid-r", "one too many");
            Assert.IsFalse(ok, "Should be rate-limited after max messages");
        }

        [Test]
        public async Task ChatService_History_CapsAtMaxCount()
        {
            var svc = CreateChatService();
            // Directly add to history bypassing rate limit
            for (int i = 0; i < ChatService.MaxHistoryCount + 10; i++)
                svc.ReceiveMessage(new ChatMessage
                {
                    MessageId = i.ToString(), SenderId = "uid-s",
                    Content = $"msg{i}", Type = ChatMessageType.Text,
                    SentAt = DateTime.UtcNow.ToString("o")
                });

            Assert.AreEqual(ChatService.MaxHistoryCount, svc.ActiveHistory.Count);
        }

        [Test]
        public void ChatService_ReceiveMessage_BlockedSender_IsDropped()
        {
            var auth    = new MockAuthService();
            auth.SignInWithGoogleAsync().GetAwaiter().GetResult();
            var friends = new FriendService(auth);
            friends.BlockPlayerAsync("uid-blocked").GetAwaiter().GetResult();
            var svc = new ChatService(auth, friends);

            svc.ReceiveMessage(new ChatMessage
            {
                MessageId = "m1", SenderId = "uid-blocked",
                Content = "sneaky", Type = ChatMessageType.Text,
                SentAt = DateTime.UtcNow.ToString("o")
            });

            Assert.AreEqual(0, svc.ActiveHistory.Count, "Blocked sender message should be dropped");
        }

        // ================================================================== //
        //  Serialisation
        // ================================================================== //

        [Test]
        public void FriendRequest_JsonRoundTrip()
        {
            var req = new FriendRequest
            {
                RequestId      = "rq-1",
                SenderId       = "uid-s",
                SenderUsername = "Swift",
                RecipientId    = "uid-r",
                Status         = FriendRequestStatus.Pending,
                SentAt         = DateTime.UtcNow.ToString("o")
            };
            var json     = UnityEngine.JsonUtility.ToJson(req);
            var restored = UnityEngine.JsonUtility.FromJson<FriendRequest>(json);
            Assert.AreEqual(req.RequestId,      restored.RequestId);
            Assert.AreEqual(req.SenderUsername, restored.SenderUsername);
            Assert.AreEqual(FriendRequestStatus.Pending, restored.Status);
        }

        [Test]
        public void PlayerReport_JsonRoundTrip()
        {
            var report = new PlayerReport
            {
                ReportId         = "rep-1",
                ReporterId       = "uid-r",
                ReportedPlayerId = "uid-bad",
                Reason           = ReportReason.Harassment,
                Details          = "Rude messages"
            };
            var json     = UnityEngine.JsonUtility.ToJson(report);
            var restored = UnityEngine.JsonUtility.FromJson<PlayerReport>(json);
            Assert.AreEqual(ReportReason.Harassment, restored.Reason);
            Assert.AreEqual(report.Details, restored.Details);
        }
    }
}
