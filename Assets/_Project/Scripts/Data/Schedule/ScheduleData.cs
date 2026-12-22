using System;

namespace ChessRealms.Data.Schedule
{
    /// <summary>Lifecycle state of a scheduled match invitation.</summary>
    public enum InviteStatus
    {
        Pending,     // Sent, waiting for recipient response
        Accepted,    // Recipient accepted — match will happen
        Declined,    // Recipient declined
        Rescheduled, // Host or guest requested new time
        Cancelled,   // Cancelled by either party
        Expired,     // Nobody joined in time after the scheduled slot
        Completed    // Match was played
    }

    /// <summary>
    /// A scheduled match invitation exchanged between two players.
    /// All times are stored in UTC; display conversion happens in the UI layer.
    /// </summary>
    [Serializable]
    public sealed class ScheduledMatchInvite
    {
        // ------------------------------------------------------------------ //
        //  Identity
        // ------------------------------------------------------------------ //
        public string InviteId;
        public string HostPlayerId;
        public string HostUsername;
        public string GuestPlayerId;
        public string GuestUsername;

        // ------------------------------------------------------------------ //
        //  Scheduling
        // ------------------------------------------------------------------ //
        /// <summary>Scheduled start time in UTC (ISO 8601).</summary>
        public string ScheduledAtUtc;

        /// <summary>IANA timezone of the host at time of creation, e.g. "Asia/Kolkata".</summary>
        public string HostTimezone;

        /// <summary>IANA timezone of the guest (set on accept), e.g. "America/New_York".</summary>
        public string GuestTimezone;

        public string TimeControl;
        public string Status;          // InviteStatus enum name

        // ------------------------------------------------------------------ //
        //  Lobby
        // ------------------------------------------------------------------ //
        /// <summary>How many minutes before scheduled time the lobby opens.</summary>
        public int    LobbyOpenMinutesBefore = 10;

        /// <summary>How many minutes after scheduled time the lobby auto-expires.</summary>
        public int    LobbyExpiryMinutesAfter = 30;

        // ------------------------------------------------------------------ //
        //  Metadata
        // ------------------------------------------------------------------ //
        public string CreatedAt;
        public string UpdatedAt;
        public string MatchId;         // set when match actually plays
        public string RescheduleNote;  // optional message on reschedule

        // ------------------------------------------------------------------ //
        //  Computed helpers (not serialised — runtime only)
        // ------------------------------------------------------------------ //
        [NonSerialized] public DateTime ScheduledAtUtcParsed;
        [NonSerialized] public InviteStatus StatusParsed;

        public bool IsActive =>
            StatusParsed == InviteStatus.Pending ||
            StatusParsed == InviteStatus.Accepted ||
            StatusParsed == InviteStatus.Rescheduled;

        public bool CanJoinLobby(DateTime nowUtc)
        {
            if (StatusParsed != InviteStatus.Accepted) return false;
            var open   = ScheduledAtUtcParsed.AddMinutes(-LobbyOpenMinutesBefore);
            var expiry = ScheduledAtUtcParsed.AddMinutes(LobbyExpiryMinutesAfter);
            return nowUtc >= open && nowUtc <= expiry;
        }

        /// <summary>
        /// Parse string fields into typed properties after deserialisation.
        /// Call this after JsonUtility.FromJson.
        /// </summary>
        public void Hydrate()
        {
            if (DateTime.TryParse(ScheduledAtUtc, out var dt))
                ScheduledAtUtcParsed = dt.ToUniversalTime();
            if (Enum.TryParse<InviteStatus>(Status, out var s))
                StatusParsed = s;
        }
    }

    /// <summary>
    /// Payload for creating a new scheduled match invite.
    /// </summary>
    [Serializable]
    public sealed class CreateInviteRequest
    {
        public string GuestPlayerId;
        public string ScheduledAtUtc;
        public string HostTimezone;
        public string TimeControl;
    }

    /// <summary>
    /// Payload for rescheduling an existing invite.
    /// </summary>
    [Serializable]
    public sealed class RescheduleRequest
    {
        public string InviteId;
        public string NewScheduledAtUtc;
        public string Note;
    }
}
