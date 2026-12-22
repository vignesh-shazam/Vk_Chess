namespace ChessRealms.Data.Performance
{
    /// <summary>
    /// Graphics quality preset levels.
    /// Maps to Unity's QualitySettings indices (0=Low, 1=Medium, 2=High).
    /// Matches the existing QualitySettings.asset configuration.
    /// </summary>
    public enum GraphicsPreset
    {
        Low    = 0,   // Devices < 2 GB RAM, Snapdragon 400-series and below
        Medium = 1,   // Default — Snapdragon 600-series, mid-range devices
        High   = 2    // Snapdragon 800-series+, > 4 GB RAM
    }

    /// <summary>
    /// Performance measurement snapshot taken at runtime.
    /// Used by PerformanceMonitor for adaptive quality decisions.
    /// </summary>
    public sealed class PerformanceSnapshot
    {
        public float FPS;
        public float FrameTimeMs;
        public long  MemoryUsageMB;
        public float BatteryLevel;         // 0-1; -1 if unavailable
        public bool  IsCharging;
        public int   QualityLevel;
        public string DeviceModel;
        public int   SystemRAM_MB;
        public string Timestamp;           // ISO 8601
    }

    /// <summary>
    /// Target performance thresholds.
    /// Used by AdaptiveQualityController to decide when to lower/raise settings.
    /// </summary>
    public sealed class PerformanceTargets
    {
        /// <summary>Target minimum FPS. Drop below this for 3 consecutive seconds to trigger downgrade.</summary>
        public float TargetMinFPS       = 28f;

        /// <summary>FPS threshold to consider upgrading quality.</summary>
        public float TargetUpgradeFPS   = 55f;

        /// <summary>Maximum memory usage before forced downgrade (MB).</summary>
        public int   MaxMemoryMB        = 1400;

        /// <summary>Battery level below which High quality is disabled.</summary>
        public float LowBatteryThreshold = 0.2f;

        /// <summary>Seconds of sustained low FPS before quality is reduced.</summary>
        public float DowngradeDelaySecs = 3f;

        /// <summary>Seconds of sustained high FPS before quality is raised.</summary>
        public float UpgradeDelaySecs   = 10f;
    }
}
