using System;
using System.Collections.Generic;

namespace ChessRealms.Data.Social
{
    // ------------------------------------------------------------------ //
    //  Friends
    // ------------------------------------------------------------------ //

    public enum FriendRequestStatus
    {
        Pending,     // Sent, waiting for response
        Accepted,    // Both players are friends
        Declined,    // Recipient declined
        Cancelled,   // Sender cancelled before response
        Blocked      // Either party has blocked the other
    }

    public enum PresenceStatus
    {
        Offline,
        Online,
        InGame,
        Away
    }

    [Serializable]
    public sealed class FriendProfile
    {
        public string         PlayerId;
        public string         Username;
        public string         AvatarUrl;
        public int            Rating;
        public PresenceStatus Presence;
        public string         LastSeenAt;   // ISO 8601 UTC
        public bool           IsOnline      => Presence == PresenceStatus.Online
                                            || Presence == PresenceStatus.InGame;
    }

    [Serializable]
    public sealed class FriendRequest
    {
        public string              RequestId;
        public string              SenderId;
        public string              SenderUsername;
        public string              RecipientId;
        public FriendRequestStatus Status;
        public string              SentAt;    // ISO 8601 UTC
    }

    // ------------------------------------------------------------------ //
    //  Chat & Emotes
    // ------------------------------------------------------------------ //

    public enum ChatMessageType
    {
        Text,
        Emote,
        SystemMessage
    }

    [Serializable]
    public sealed class ChatMessage
    {
        public string          MessageId;
        public string          SenderId;
        public string          SenderUsername;
        public string          RecipientId;      // null = broadcast (future)
        public string          Content;
        public ChatMessageType Type;
        public string          SentAt;           // ISO 8601 UTC
        public bool            IsRead;
    }

    /// <summary>
    /// Predefined in-game emote identifiers.
    /// Content is family-friendly and cannot contain user text.
    /// </summary>
    public static class EmoteIds
    {
        public const string GoodGame    = "gg";
        public const string WellPlayed  = "wp";
        public const string Thinking    = "thinking";
        public const string Surprised   = "surprised";
        public const string Thumbsup    = "thumbsup";
        public const string WaveHello   = "wave_hello";
        public const string WaveGoodbye = "wave_goodbye";
        public const string Trophy      = "trophy";

        public static readonly string[] All =
        {
            GoodGame, WellPlayed, Thinking, Surprised,
            Thumbsup, WaveHello, WaveGoodbye, Trophy
        };
    }

    // ------------------------------------------------------------------ //
    //  Block / Report
    // ------------------------------------------------------------------ //

    public enum ReportReason
    {
        Cheating,
        Harassment,
        InappropriateName,
        Spam,
        Other
    }

    [Serializable]
    public sealed class PlayerReport
    {
        public string       ReportId;
        public string       ReporterId;
        public string       ReportedPlayerId;
        public ReportReason Reason;
        public string       Details;        // Optional extra context
        public string       MatchId;        // If report relates to a specific match
        public string       ReportedAt;     // ISO 8601 UTC
    }
}
