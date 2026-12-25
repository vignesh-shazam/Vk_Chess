using UnityEngine;

namespace ChessRealms.Data.Performance
{
    /// <summary>
    /// Performance configuration ScriptableObject.
    ///
    /// Create: Assets > Create > VKing > Performance Config
    /// Save to: Assets/_Project/Config/Performance/PerformanceConfig.asset
    /// </summary>
    [CreateAssetMenu(menuName = "VKing/Performance Config", fileName = "PerformanceConfig")]
    public class PerformanceConfig : ScriptableObject
    {
        [Header("Quality Presets")]
        [Tooltip("RAM (MB) threshold below which Low quality is forced.")]
        public int LowQualityRAMThreshold    = 2048;

        [Tooltip("RAM (MB) threshold above which High quality is allowed.")]
        public int HighQualityRAMThreshold   = 4096;

        [Header("FPS Targets")]
        [Tooltip("Minimum acceptable FPS before quality downgrade.")]
        public float TargetMinFPS            = 28f;

        [Tooltip("FPS to consider upgrading quality.")]
        public float TargetUpgradeFPS        = 55f;

        [Header("Memory")]
        [Tooltip("Maximum memory usage (MB) before forced downgrade.")]
        public int MaxMemoryMB               = 1400;

        [Header("Battery")]
        [Tooltip("Battery level (0-1) below which High quality is disabled.")]
        [Range(0f, 1f)]
        public float LowBatteryThreshold     = 0.2f;

        [Header("Downgrade / Upgrade Delays")]
        [Tooltip("Seconds of sustained low FPS before quality is reduced.")]
        public float DowngradeDelaySecs      = 3f;

        [Tooltip("Seconds of sustained high FPS before quality is raised.")]
        public float UpgradeDelaySecs        = 10f;

        [Header("Draw Call Budgets")]
        public int MaxDrawCallsLow           = 80;
        public int MaxDrawCallsMedium        = 150;
        public int MaxDrawCallsHigh          = 300;

        [Header("Texture Limits")]
        public int MaxTextureSizeLow         = 512;
        public int MaxTextureSizeMedium      = 1024;
        public int MaxTextureSizeHigh        = 2048;
    }
}