namespace ChessRealms.AI
{
    /// <summary>
    /// Difficulty levels exposed to the player.
    /// Each maps to a Stockfish search depth and optional skill-level constraint.
    /// </summary>
    public enum AIDifficulty
    {
        Beginner     = 0,   // depth 2,  Skill Level 0
        Easy         = 1,   // depth 4,  Skill Level 3
        Medium       = 2,   // depth 6,  Skill Level 8
        Hard         = 3,   // depth 10, Skill Level 15
        Expert       = 4,   // depth 14, Skill Level 18
        Master       = 5    // depth 18, Skill Level 20 (maximum)
    }

    /// <summary>
    /// Maps each difficulty level to Stockfish UCI parameters.
    /// </summary>
    public static class AIDifficultyConfig
    {
        public static int GetDepth(AIDifficulty difficulty) => difficulty switch
        {
            AIDifficulty.Beginner => 2,
            AIDifficulty.Easy     => 4,
            AIDifficulty.Medium   => 6,
            AIDifficulty.Hard     => 10,
            AIDifficulty.Expert   => 14,
            AIDifficulty.Master   => 18,
            _                     => 6
        };

        /// <summary>Stockfish UCI Skill Level (0-20). Lower values introduce errors.</summary>
        public static int GetSkillLevel(AIDifficulty difficulty) => difficulty switch
        {
            AIDifficulty.Beginner => 0,
            AIDifficulty.Easy     => 3,
            AIDifficulty.Medium   => 8,
            AIDifficulty.Hard     => 15,
            AIDifficulty.Expert   => 18,
            AIDifficulty.Master   => 20,
            _                     => 8
        };

        public static string GetDisplayName(AIDifficulty difficulty) => difficulty switch
        {
            AIDifficulty.Beginner => "Beginner",
            AIDifficulty.Easy     => "Easy",
            AIDifficulty.Medium   => "Medium",
            AIDifficulty.Hard     => "Hard",
            AIDifficulty.Expert   => "Expert",
            AIDifficulty.Master   => "Master",
            _                     => "Medium"
        };
    }
}
