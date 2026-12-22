using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using ChessRealms.Auth;
using ChessRealms.Core;
using ChessRealms.Data.Social;

namespace ChessRealms.Social
{
    /// <summary>
    /// Manages the friends list and friend request flow.
    ///
    /// Design rules:
    ///   - Friend requests are stored in Supabase; Supabase Realtime delivers new ones.
    ///   - Blocked players cannot send requests, see the player, or be paired with them in matchmaking.
    ///   - The block list is enforced server-side; this service only manages local state.
    ///   - Rate limiting: max 20 pending outgoing requests at a time.
    ///   - Privacy: blocked player IDs are never exposed in search results.
    /// </summary>
    public sealed class FriendService
    {
        // ------------------------------------------------------------------ //
        //  State
        // ------------------------------------------------------------------ //
        public List<FriendProfile> Friends        { get; private set; } = new();
        public List<FriendRequest> PendingReceived { get; private set; } = new();
        public List<FriendRequest> PendingSent     { get; private set; } = new();
        public List<string>        BlockedIds      { get; private set; } = new();
        public bool                IsLoaded        { get; private set; }

        private readonly IAuthService _auth;
        private const int MaxPendingOutgoing = 20;

        public FriendService(IAuthService auth) => _auth = auth;

        // ------------------------------------------------------------------ //
        //  Load
        // ------------------------------------------------------------------ //

        public async Task LoadAsync(CancellationToken ct = default)
        {
            var session = _auth.CurrentSession;
            if (session == null || session.IsGuest) return;

            try
            {
                // TODO: load friends, pending requests and block list from Supabase
                await Task.CompletedTask;
                IsLoaded = true;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[FriendService] Load failed: {ex.Message}");
            }

            EventBus.Publish(new FriendsLoadedEvent(Friends));
        }

        // ------------------------------------------------------------------ //
        //  Friend requests
        // ------------------------------------------------------------------ //

        public async Task<bool> SendRequestAsync(string recipientId, CancellationToken ct = default)
        {
            var session = _auth.CurrentSession;
            if (session == null) return false;
            if (IsAlreadyFriend(recipientId)) return false;
            if (IsBlocked(recipientId)) return false;
            if (PendingSent.Count >= MaxPendingOutgoing)
            {
                Debug.LogWarning("[FriendService] Max pending outgoing requests reached.");
                return false;
            }

            try
            {
                // TODO: await _supabase.From<FriendRequestRow>().Insert(...)
                await Task.CompletedTask;

                var req = new FriendRequest
                {
                    RequestId       = Guid.NewGuid().ToString(),
                    SenderId        = session.UserId,
                    SenderUsername  = session.DisplayName ?? "Player",
                    RecipientId     = recipientId,
                    Status          = FriendRequestStatus.Pending,
                    SentAt          = DateTime.UtcNow.ToString("o")
                };
                PendingSent.Add(req);
                EventBus.Publish(new FriendRequestSentEvent(req));
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[FriendService] SendRequest failed: {ex.Message}");
                return false;
            }
        }

        public async Task<bool> AcceptRequestAsync(string requestId, CancellationToken ct = default)
        {
            var req = PendingReceived.Find(r => r.RequestId == requestId);
            if (req == null) return false;

            try
            {
                // TODO: server update status = "Accepted", create friendship row
                await Task.CompletedTask;

                req.Status = FriendRequestStatus.Accepted;
                PendingReceived.Remove(req);

                // Add to friends list
                Friends.Add(new FriendProfile
                {
                    PlayerId  = req.SenderId,
                    Username  = req.SenderUsername,
                    Presence  = PresenceStatus.Offline
                });

                EventBus.Publish(new FriendRequestAcceptedEvent(req));
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[FriendService] AcceptRequest failed: {ex.Message}");
                return false;
            }
        }

        public async Task<bool> DeclineRequestAsync(string requestId, CancellationToken ct = default)
        {
            var req = PendingReceived.Find(r => r.RequestId == requestId);
            if (req == null) return false;

            try
            {
                await Task.CompletedTask;
                req.Status = FriendRequestStatus.Declined;
                PendingReceived.Remove(req);
                EventBus.Publish(new FriendRequestDeclinedEvent(req));
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[FriendService] DeclineRequest failed: {ex.Message}");
                return false;
            }
        }

        public async Task<bool> RemoveFriendAsync(string friendId, CancellationToken ct = default)
        {
            var friend = Friends.Find(f => f.PlayerId == friendId);
            if (friend == null) return false;

            try
            {
                await Task.CompletedTask;
                Friends.Remove(friend);
                EventBus.Publish(new FriendRemovedEvent(friendId));
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[FriendService] RemoveFriend failed: {ex.Message}");
                return false;
            }
        }

        // ------------------------------------------------------------------ //
        //  Block
        // ------------------------------------------------------------------ //

        public async Task<bool> BlockPlayerAsync(string playerId, CancellationToken ct = default)
        {
            if (IsBlocked(playerId)) return true;

            try
            {
                await Task.CompletedTask;
                BlockedIds.Add(playerId);
                // Also remove from friends if present
                Friends.RemoveAll(f => f.PlayerId == playerId);
                // Cancel any pending requests
                PendingReceived.RemoveAll(r => r.SenderId == playerId);
                PendingSent.RemoveAll(r => r.RecipientId == playerId);

                EventBus.Publish(new PlayerBlockedEvent(playerId));
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[FriendService] BlockPlayer failed: {ex.Message}");
                return false;
            }
        }

        public async Task<bool> UnblockPlayerAsync(string playerId, CancellationToken ct = default)
        {
            if (!IsBlocked(playerId)) return false;
            try
            {
                await Task.CompletedTask;
                BlockedIds.Remove(playerId);
                EventBus.Publish(new PlayerUnblockedEvent(playerId));
                return true;
            }
            catch { return false; }
        }

        // ------------------------------------------------------------------ //
        //  Report
        // ------------------------------------------------------------------ //

        public async Task<bool> ReportPlayerAsync(
            PlayerReport report, CancellationToken ct = default)
        {
            if (report == null || string.IsNullOrEmpty(report.ReportedPlayerId)) return false;

            report.ReportId   = Guid.NewGuid().ToString();
            report.ReporterId = _auth.CurrentSession?.UserId;
            report.ReportedAt = DateTime.UtcNow.ToString("o");

            try
            {
                // TODO: await _supabase.From<PlayerReportRow>().Insert(report)
                await Task.CompletedTask;
                Debug.Log($"[FriendService] Report submitted: {report.ReportId}");
                EventBus.Publish(new PlayerReportedEvent(report));
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[FriendService] ReportPlayer failed: {ex.Message}");
                return false;
            }
        }

        // ------------------------------------------------------------------ //
        //  Presence
        // ------------------------------------------------------------------ //

        public void UpdatePresence(string playerId, PresenceStatus status)
        {
            var friend = Friends.Find(f => f.PlayerId == playerId);
            if (friend == null) return;
            friend.Presence = status;
            EventBus.Publish(new FriendPresenceChangedEvent(playerId, status));
        }

        // ------------------------------------------------------------------ //
        //  Queries
        // ------------------------------------------------------------------ //

        public bool IsAlreadyFriend(string playerId) =>
            Friends.Exists(f => f.PlayerId == playerId);

        public bool IsBlocked(string playerId) =>
            BlockedIds.Contains(playerId);

        public List<FriendProfile> GetOnlineFriends() =>
            Friends.FindAll(f => f.IsOnline);
    }
}
