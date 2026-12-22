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
    /// Manages in-game chat and emotes.
    ///
    /// Design rules:
    ///   - Chat is limited to friends and in-match opponents.
    ///   - Messages are rate-limited: max 10 per minute per player.
    ///   - Emotes are predefined (EmoteIds) -- no free-text emotes to prevent abuse.
    ///   - Blocked players see no messages from each other.
    ///   - Messages are NOT stored long-term -- ephemeral session chat only.
    ///   - Profanity filtering is handled server-side.
    ///   - Chat history is capped at the last 50 messages per conversation.
    /// </summary>
    public sealed class ChatService
    {
        // ------------------------------------------------------------------ //
        //  Constants
        // ------------------------------------------------------------------ //
        public const int MaxMessagesPerMinute = 10;
        public const int MaxHistoryCount      = 50;
        public const int MaxMessageLength     = 200;

        // ------------------------------------------------------------------ //
        //  State
        // ------------------------------------------------------------------ //
        public List<ChatMessage> ActiveHistory { get; private set; } = new();

        private readonly IAuthService  _auth;
        private readonly FriendService _friends;

        // Rate-limit tracking: timestamps of recent sends
        private readonly Queue<DateTime> _sendTimestamps = new();

        public ChatService(IAuthService auth, FriendService friends)
        {
            _auth    = auth;
            _friends = friends;
        }

        // ------------------------------------------------------------------ //
        //  Send text message
        // ------------------------------------------------------------------ //

        public async Task<bool> SendMessageAsync(
            string recipientId, string content,
            CancellationToken ct = default)
        {
            if (!CanSendMessage(out var reason))
            {
                Debug.LogWarning($"[Chat] Cannot send: {reason}");
                return false;
            }

            if (string.IsNullOrWhiteSpace(content)) return false;
            if (content.Length > MaxMessageLength)
                content = content.Substring(0, MaxMessageLength);

            if (_friends.IsBlocked(recipientId)) return false;

            var msg = new ChatMessage
            {
                MessageId      = Guid.NewGuid().ToString(),
                SenderId       = _auth.CurrentSession?.UserId,
                SenderUsername = _auth.CurrentSession?.DisplayName ?? "Player",
                RecipientId    = recipientId,
                Content        = content,
                Type           = ChatMessageType.Text,
                SentAt         = DateTime.UtcNow.ToString("o"),
                IsRead         = false
            };

            try
            {
                // TODO: send via Supabase Realtime or WebSocket
                await Task.CompletedTask;

                RecordSend();
                AddToHistory(msg);
                EventBus.Publish(new ChatMessageSentEvent(msg));
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[Chat] SendMessage failed: {ex.Message}");
                return false;
            }
        }

        // ------------------------------------------------------------------ //
        //  Send emote
        // ------------------------------------------------------------------ //

        public async Task<bool> SendEmoteAsync(
            string recipientId, string emoteId,
            CancellationToken ct = default)
        {
            if (!IsValidEmote(emoteId))
            {
                Debug.LogWarning($"[Chat] Unknown emote: {emoteId}");
                return false;
            }

            if (!CanSendMessage(out _)) return false;
            if (_friends.IsBlocked(recipientId)) return false;

            var msg = new ChatMessage
            {
                MessageId      = Guid.NewGuid().ToString(),
                SenderId       = _auth.CurrentSession?.UserId,
                SenderUsername = _auth.CurrentSession?.DisplayName ?? "Player",
                RecipientId    = recipientId,
                Content        = emoteId,
                Type           = ChatMessageType.Emote,
                SentAt         = DateTime.UtcNow.ToString("o")
            };

            try
            {
                await Task.CompletedTask;
                RecordSend();
                AddToHistory(msg);
                EventBus.Publish(new ChatMessageSentEvent(msg));
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[Chat] SendEmote failed: {ex.Message}");
                return false;
            }
        }

        // ------------------------------------------------------------------ //
        //  Receive (called when a message arrives from server)
        // ------------------------------------------------------------------ //

        public void ReceiveMessage(ChatMessage msg)
        {
            if (msg == null) return;
            if (_friends.IsBlocked(msg.SenderId)) return; // silently drop blocked sender
            AddToHistory(msg);
            EventBus.Publish(new ChatMessageReceivedEvent(msg));
        }

        // ------------------------------------------------------------------ //
        //  History management
        // ------------------------------------------------------------------ //

        public void ClearHistory() => ActiveHistory.Clear();

        // ------------------------------------------------------------------ //
        //  Rate limiting
        // ------------------------------------------------------------------ //

        private bool CanSendMessage(out string reason)
        {
            var cutoff = DateTime.UtcNow.AddMinutes(-1);
            while (_sendTimestamps.Count > 0 && _sendTimestamps.Peek() < cutoff)
                _sendTimestamps.Dequeue();

            if (_sendTimestamps.Count >= MaxMessagesPerMinute)
            {
                reason = $"Rate limit: max {MaxMessagesPerMinute} messages per minute.";
                return false;
            }
            reason = null;
            return true;
        }

        private void RecordSend() => _sendTimestamps.Enqueue(DateTime.UtcNow);

        private void AddToHistory(ChatMessage msg)
        {
            ActiveHistory.Add(msg);
            if (ActiveHistory.Count > MaxHistoryCount)
                ActiveHistory.RemoveAt(0);
        }

        private static bool IsValidEmote(string emoteId)
        {
            foreach (var id in EmoteIds.All)
                if (id == emoteId) return true;
            return false;
        }
    }
}
