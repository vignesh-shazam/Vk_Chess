using System;

namespace ChessRealms.Data.Profile
{
    /// <summary>
    /// Runtime model of the player's profile.
    /// Synced from Supabase; also cached locally for offline display.
    /// </summary>
    [Serializable]
    public sealed class PlayerProfile
    {
        // ------------------------------------------------------------------ //
        //  Identity
        // ------------------------------------------------------------------ //
        public string UserId        { get; set; }
        public string Username      { get; set; }   // Unique display handle, e.g. "SwiftKnight42"
        public string DisplayName   { get; set; }   // Free-text, may differ from Username
        public string AvatarUrl     { get; set; }   // Remote image URL or null
        public string AvatarLocalId { get; set; }   // Built-in avatar asset ID
        public bool   IsGuest       { get; set; }
        public string CreatedAt     { get; set; }   // ISO 8601

        // ------------------------------------------------------------------ //
        //  Statistics (read-only display; computed server-side)
        // ------------------------------------------------------------------ //
        public int    GamesPlayed   { get; set; }
        public int    GamesWon      { get; set; }
        public int    GamesLost     { get; set; }
        public int    GamesDrawn    { get; set; }
        public int    Rating        { get; set; }   // ELO, default 1200
        public int    RatingPeak    { get; set; }

        // ------------------------------------------------------------------ //
        //  Computed helpers
        // ------------------------------------------------------------------ //
        public float WinRate =>
            GamesPlayed > 0 ? (float)GamesWon / GamesPlayed : 0f;

        public string WinRateDisplay =>
            GamesPlayed > 0 ? $"{WinRate * 100f:F1}%" : "—";

        public override string ToString() =>
            $"{DisplayName} (#{Username}) Rating:{Rating}";
    }

    /// <summary>
    /// Serialisable cache of the profile for offline / local storage via JsonUtility.
    /// </summary>
    [Serializable]
    public sealed class PlayerProfileCache
    {
        public string UserId;
        public string Username;
        public string DisplayName;
        public string AvatarUrl;
        public string AvatarLocalId;
        public bool   IsGuest;
        public string CreatedAt;
        public int    GamesPlayed;
        public int    GamesWon;
        public int    GamesLost;
        public int    GamesDrawn;
        public int    Rating;
        public int    RatingPeak;
        public string CachedAt;     // ISO 8601 timestamp of last sync
    }
}
