using System;

namespace ChessRealms.Data.Match
{
    /// <summary>
    /// All time-control presets available in matchmaking.
    /// Values are total seconds per side.
    /// </summary>
    public enum TimeControl
    {
        Bullet1    = 60,
        Blitz3     = 180,
        Blitz5     = 300,
        Rapid10    = 600,
        Classical30 = 1800
    }

    /// <summary>
    /// Current phase of an online match session.
    /// </summary>
    public enum MatchPhase
    {
        None,
        Queuing,
        Connecting,
        WaitingForOpponent,
        Active,
        Paused,
        Reconnecting,
        Completed,
        Abandoned
    }

    /// <summary>
    /// Serialisable snapshot of an online match — stored in Supabase after completion.
    /// </summary>
    [Serializable]
    public sealed class MatchRecord
    {
        public string MatchId;
        public string WhitePlayerId;
        public string BlackPlayerId;
        public string WhiteUsername;
        public string BlackUsername;
        public string TimeControl;         // enum name
        public string FinalFEN;
        public string MoveHistoryUCI;      // space-separated
        public string Result;              // GameResult enum name
        public string EndReason;           // "checkmate", "timeout", "resign", "draw"
        public int    WhiteRatingBefore;
        public int    BlackRatingBefore;
        public int    WhiteRatingAfter;
        public int    BlackRatingAfter;
        public string StartedAt;           // ISO 8601
        public string EndedAt;
    }

    /// <summary>
    /// Live match state maintained on the client — mirrors the server's authoritative state.
    /// Never used to make game-logic decisions; only for display.
    /// </summary>
    public sealed class LiveMatchState
    {
        public string        MatchId        { get; set; }
        public string        WhitePlayerId  { get; set; }
        public string        BlackPlayerId  { get; set; }
        public string        WhiteUsername  { get; set; }
        public string        BlackUsername  { get; set; }
        public TimeControl   TimeControl    { get; set; }
        public MatchPhase    Phase          { get; set; } = MatchPhase.None;
        public string        CurrentFEN     { get; set; }
        public int           MoveCount      { get; set; }
        public float         WhiteClockSecs { get; set; }
        public float         BlackClockSecs { get; set; }
        public bool          IsWhiteTurn    { get; set; } = true;
        public bool          IsLocalWhite   { get; set; }
        public string        LocalPlayerId  { get; set; }
    }
}
