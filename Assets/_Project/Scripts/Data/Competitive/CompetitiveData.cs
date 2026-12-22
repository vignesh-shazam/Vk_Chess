using System;
using System.Collections.Generic;

namespace ChessRealms.Data.Competitive
{
    // ------------------------------------------------------------------ //
    //  Rating
    // ------------------------------------------------------------------ //

    /// <summary>
    /// A player's rating snapshot at a point in time.
    /// Ratings are calculated server-side only — clients display, never compute.
    /// </summary>
    [Serializable]
    public sealed class RatingSnapshot
    {
        public string PlayerId;
        public int    Rating;        // ELO, default 1200
        public int    RatingPeak;
        public int    GamesPlayed;
        public int    GamesWon;
        public int    GamesLost;
        public int    GamesDrawn;
        public string UpdatedAt;    // ISO 8601 UTC
    }

    /// <summary>
    /// Rating change after a single match.
    /// </summary>
    [Serializable]
    public sealed class RatingChange
    {
        public int    Before;
        public int    After;
        public int    Delta;         // After - Before (positive = gain)
        public string MatchId;
        public string OpponentId;
        public string OpponentUsername;
        public string Result;        // "Win" | "Loss" | "Draw"
    }

    // ------------------------------------------------------------------ //
    //  Leaderboard
    // ------------------------------------------------------------------ //

    public enum LeaderboardScope
    {
        Global,
        Friends,
        Weekly,
        Monthly
    }

    [Serializable]
    public sealed class LeaderboardEntry
    {
        public int    Rank;
        public string PlayerId;
        public string Username;
        public string AvatarUrl;
        public int    Rating;
        public int    GamesPlayed;
        public int    WinCount;
        public bool   IsLocalPlayer;
    }

    [Serializable]
    public sealed class LeaderboardPage
    {
        public LeaderboardScope       Scope;
        public List<LeaderboardEntry> Entries   = new();
        public int                    TotalCount;
        public int                    PageIndex;
        public string                 FetchedAt;   // ISO 8601 UTC
    }

    // ------------------------------------------------------------------ //
    //  Achievements
    // ------------------------------------------------------------------ //

    public enum AchievementRarity
    {
        Common,
        Rare,
        Epic,
        Legendary
    }

    [Serializable]
    public sealed class AchievementDefinition
    {
        public string             AchievementId;
        public string             DisplayName;
        public string             Description;
        public AchievementRarity  Rarity;
        public int                CoinReward;
        public string             IconName;    // sprite name in atlas
    }

    [Serializable]
    public sealed class PlayerAchievement
    {
        public string AchievementId;
        public bool   IsUnlocked;
        public int    Progress;      // current value toward threshold
        public int    Target;        // threshold to unlock
        public string UnlockedAt;    // ISO 8601 UTC — null if locked
    }

    // ------------------------------------------------------------------ //
    //  Tournaments
    // ------------------------------------------------------------------ //

    public enum TournamentStatus
    {
        Upcoming,
        Registering,
        Active,
        Completed,
        Cancelled
    }

    public enum TournamentFormat
    {
        Swiss,
        RoundRobin,
        SingleElimination,
        DoubleElimination
    }

    [Serializable]
    public sealed class TournamentDefinition
    {
        public string            TournamentId;
        public string            Name;
        public string            Description;
        public TournamentStatus  Status;
        public TournamentFormat  Format;
        public string            TimeControl;
        public int               MaxPlayers;
        public int               RegisteredPlayers;
        public string            StartsAt;        // ISO 8601 UTC
        public string            EndsAt;
        public int               PrizeCoins;      // Top prize in virtual coins
        public bool              IsRegistered;    // local player registered?
    }

    [Serializable]
    public sealed class TournamentStanding
    {
        public int    Rank;
        public string PlayerId;
        public string Username;
        public float  Points;        // Swiss: 1=win, 0.5=draw, 0=loss
        public int    GamesPlayed;
        public int    Wins;
        public int    Losses;
        public int    Draws;
    }
}
