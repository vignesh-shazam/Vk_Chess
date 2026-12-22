using UnityEngine;

namespace ChessRealms.Data
{
    /// <summary>
    /// Central ScriptableObject for game-wide tunable constants.
    /// Create one instance at Assets/_Project/Config/GameConfig.asset
    /// and reference it from GameManager.
    /// </summary>
    [CreateAssetMenu(menuName = "ChessRealms/Game Config", fileName = "GameConfig")]
    public class GameConfig : ScriptableObject
    {
        [Header("Application")]
        public string AppVersion   = "0.1.0";
        public string AppName      = "VigMate";
        public string AppTagline   = "Think Smart. Play Legendary.";
        public string PackageId    = "com.vigmate.chess";
        public int BuildNumber = 1;

        [Header("Board")]
        public float SquareSizeWorldUnits = 1f;
        public float PieceHeightOffset = 0.05f;

        [Header("Animation")]
        public float DefaultMoveAnimDuration = 0.4f;
        public float DefaultCaptureAnimDuration = 0.6f;
        public float AnimationSkipThreshold = 0.1f;

        [Header("AI")]
        public int StockfishDefaultDepth = 10;
        public int[] DifficultyDepths = { 2, 5, 8, 12, 16, 20 };

        [Header("Networking")]
        public string MatchServiceUrl = "wss://PLACEHOLDER.yourdomain.com/match";
        public float ReconnectTimeoutSeconds = 30f;
        public int MaxReconnectAttempts = 5;

        [Header("Ads")]
        public float AdRewardCooldownSeconds = 300f;
        public int MaxRewardedAdsPerDay = 5;

        [Header("Gameplay")]
        public int[] TimeControlsSeconds = { 60, 180, 300, 600, 1800 };
        public string[] TimeControlLabels = { "1 min", "3 min", "5 min", "10 min", "30 min" };

        [Header("Supabase / Backend")]
        [Tooltip("Set via environment or secrets manager â€” do NOT commit real values")]
        public string SupabaseUrl = "https://PLACEHOLDER.supabase.co";
        [Tooltip("Anon public key â€” safe to ship in client, but keep URL controlled")]
        public string SupabaseAnonKey = "PLACEHOLDER_ANON_KEY";
    }
}

