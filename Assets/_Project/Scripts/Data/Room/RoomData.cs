using System;

namespace ChessRealms.Data.Room
{
    /// <summary>Phase of a private room's lifecycle.</summary>
    public enum RoomPhase
    {
        None,
        Creating,
        Lobby,          // Waiting for guest to join
        Ready,          // Both players ready
        Starting,
        Active,
        Completed,
        Expired
    }

    /// <summary>Color selection for room participants.</summary>
    public enum RoomColorChoice
    {
        White,
        Black,
        Random
    }

    /// <summary>
    /// Live state of a private room.  Maintained by the client after
    /// receiving server messages; never used to drive game-logic decisions.
    /// </summary>
    public sealed class RoomState
    {
        public string         RoomId          { get; set; }
        public string         RoomCode        { get; set; }   // 6-char alphanumeric
        public string         HostPlayerId    { get; set; }
        public string         HostUsername    { get; set; }
        public string         GuestPlayerId   { get; set; }
        public string         GuestUsername   { get; set; }
        public RoomPhase      Phase           { get; set; } = RoomPhase.None;
        public RoomColorChoice HostColor      { get; set; } = RoomColorChoice.Random;
        public bool           HostReady       { get; set; }
        public bool           GuestReady      { get; set; }
        public string         TimeControl     { get; set; }
        public string         LocalPlayerId   { get; set; }
        public string         MatchId         { get; set; }   // set when match starts
        public DateTime       ExpiresAt       { get; set; }

        public bool IsHost   => LocalPlayerId == HostPlayerId;
        public bool IsFull   => !string.IsNullOrEmpty(GuestPlayerId);
        public bool BothReady => HostReady && GuestReady;
    }

    /// <summary>Serialisable room invite for sharing via link or code.</summary>
    [Serializable]
    public sealed class RoomInvite
    {
        public string RoomId;
        public string RoomCode;
        public string HostUsername;
        public string TimeControl;
        public string ExpiresAt;
    }
}
