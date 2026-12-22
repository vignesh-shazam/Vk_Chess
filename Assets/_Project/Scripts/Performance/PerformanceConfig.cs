using UnityEngine;
using ChessRealms.Data.Performance;

namespace ChessRealms.Performance
{
    /// <summary>
    /// ScriptableObject containing all tunable performance thresholds.
    ///
    /// Create: Assets > Create > VigMate > Performance Config
    /// Save to: Assets/_Project/Config/Performance/PerformanceConfig.asset
    ///
    /// All fields here drive AdaptiveQualityController and
    /// GraphicsSettingsController at runtime.
    /// </summary>
    [CreateAssetMenu(menuName = "VigMate/Performance Config", fileName = "PerformanceConfig")]
    public class PerformanceConfig : ScriptableObject
    {
        [Header("FPS Targets")]
        [Tooltip("Target minimum FPS. Drop below for 3+ seconds triggers quality downgrade.")]
        public float TargetMinFPS           = 28f;

        [Tooltip("FPS threshold to consider upgrading quality.")]
        public float TargetUpgradeFPS       = 55f;

        [Header("Memory")]
        [Tooltip("Max memory usage in MB before forcing Low quality.")]
        public int   MaxMemoryMB            = 1400;

        [Header("Battery")]
        [Tooltip("Battery fraction below which High quality is disabled (0.2 = 20%).")]
        public float LowBatteryThreshold    = 0.2f;

        [Header("Timing")]
        [Tooltip("Seconds of sustained low FPS before downgrading.")]
        public float DowngradeDelaySecs     = 3f;

        [Tooltip("Seconds of sustained high FPS before upgrading.")]
        public float UpgradeDelaySecs       = 10f;

        [Tooltip("Minimum seconds between any two quality changes.")]
        public float ChangeCooldownSecs     = 30f;

        [Header("Adaptive")]
        [Tooltip("Enable automatic quality switching.")]
        public bool  EnableAdaptive         = true;

        [Tooltip("If true, only downgrades — never auto-upgrades.")]
        public bool  DowngradeOnlyMode      = false;

        [Header("Frame Rate")]
        [Tooltip("Target FPS on Low quality preset.")]
        public int   TargetFPS_Low          = 30;

        [Tooltip("Target FPS on Medium and High quality presets.")]
        public int   TargetFPS_Medium_High  = 60;

        [Header("URP Render Scale")]
        [Tooltip("Render scale on Low quality (< 1.0 = cheaper render).")]
        public float RenderScale_Low        = 0.75f;

        [Tooltip("Render scale on Medium and High.")]
        public float RenderScale_Default    = 1.0f;

        [Header("Device Classification")]
        [Tooltip("Minimum RAM (MB) to auto-select High quality.")]
        public int   HighPresetMinRAM       = 6000;

        [Tooltip("Maximum RAM (MB) to auto-select Low quality.")]
        public int   LowPresetMaxRAM        = 3000;

        [Tooltip("Minimum CPU cores for High quality auto-selection.")]
        public int   HighPresetMinCores     = 6;

        [Tooltip("Minimum CPU frequency (MHz) for High quality.")]
        public float HighPresetMinCPUMHz    = 2000f;
    }
}
