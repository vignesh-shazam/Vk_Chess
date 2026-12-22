using System;

namespace ChessRealms.Data.Ads
{
    /// <summary>
    /// What the player receives for completing a rewarded ad.
    /// </summary>
    public enum RewardType
    {
        BoardTrial,         // Temporary board unlock (one match)
        VirtualCoins,       // In-app currency
        SchedulingToken,    // Bonus scheduled-match slot
        DailyBonus,         // Daily login coin bonus via ad
        RemoveAdsCooldown   // Waive the cooldown between ads (not full remove-ads)
    }

    /// <summary>
    /// One reward granted after a verified ad completion.
    /// </summary>
    [Serializable]
    public sealed class AdReward
    {
        public RewardType Type;
        public string     ItemId;        // ThemeId for BoardTrial; null for coins/tokens
        public int        Amount;        // Coin count, token count, etc.
        public string     ExpiresAt;     // ISO 8601 UTC — for trials
    }

    /// <summary>
    /// Serialisable record of a completed and rewarded ad session.
    /// Stored locally (and optionally in Supabase) to enforce idempotency and limits.
    /// </summary>
    [Serializable]
    public sealed class AdLedgerEntry
    {
        public string     EntryId;       // Client-generated UUID (idempotency key)
        public string     PlayerId;
        public string     AdUnitId;
        public RewardType RewardType;
        public string     ItemId;
        public int        Amount;
        public string     GrantedAt;     // ISO 8601 UTC
        public bool       ServerConfirmed; // true once backend has acknowledged
    }

    /// <summary>
    /// Per-reward-type configuration loaded from GameConfig or remote config.
    /// </summary>
    [Serializable]
    public sealed class AdRewardConfig
    {
        public RewardType RewardType;
        public int        CoinAmount          = 50;
        public int        SchedulingTokens    = 1;
        public float      TrialDurationHours  = 1f;   // board trial duration
        public float      CooldownSeconds     = 300f; // 5 minutes between ads
        public int        MaxPerDay           = 5;
    }
}
