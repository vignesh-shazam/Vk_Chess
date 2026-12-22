using UnityEngine;
using ChessRealms.Core;
using ChessRealms.Data;
using ChessRealms.Data.Performance;

namespace ChessRealms.Performance
{
    /// <summary>
    /// Applies and persists graphics quality presets at runtime.
    ///
    /// Three presets are defined in QualitySettings.asset (Low / Medium / High).
    /// This controller:
    ///   - Applies the preset saved in AppSettings.QualityLevel on startup.
    ///   - Receives requests from AdaptiveQualityController and Settings UI.
    ///   - Applies per-preset overrides (shadows, AA, LOD bias, resolution scale).
    ///   - Publishes QualityChangedEvent so UI can refresh.
    ///
    /// Phase 16: full preset switching.
    /// Phase 03: EnvironmentController already handles lighting per theme.
    /// </summary>
    public class GraphicsSettingsController : MonoBehaviour
    {
        // ------------------------------------------------------------------ //
        //  Singleton
        // ------------------------------------------------------------------ //
        public static GraphicsSettingsController Instance { get; private set; }

        // ------------------------------------------------------------------ //
        //  State
        // ------------------------------------------------------------------ //
        public GraphicsPreset CurrentPreset { get; private set; }

        // ------------------------------------------------------------------ //
        //  Unity lifecycle
        // ------------------------------------------------------------------ //

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        private void Start()
        {
            // Restore saved quality level, or auto-detect for first run
            int saved = AppSettings.QualityLevel;
            if (PlayerPrefs.GetInt("quality_ever_set", 0) == 0)
            {
                saved = AutoDetectPreset();
                PlayerPrefs.SetInt("quality_ever_set", 1);
                PlayerPrefs.Save();
            }
            ApplyPreset((GraphicsPreset)saved);
        }

        private void OnEnable()  => EventBus.Subscribe<SettingsChangedEvent>(OnSettingsChanged);
        private void OnDisable() => EventBus.Unsubscribe<SettingsChangedEvent>(OnSettingsChanged);

        // ------------------------------------------------------------------ //
        //  Public API
        // ------------------------------------------------------------------ //

        public void ApplyPreset(GraphicsPreset preset)
        {
            CurrentPreset = preset;
            AppSettings.QualityLevel = (int)preset;

            // Apply Unity Quality Level (drives shadows, textures, AA etc.)
            QualitySettings.SetQualityLevel((int)preset, applyExpensiveChanges: true);

            // Apply additional per-preset tweaks not covered by QualitySettings.asset
            switch (preset)
            {
                case GraphicsPreset.Low:
                    ApplyLow();
                    break;
                case GraphicsPreset.Medium:
                    ApplyMedium();
                    break;
                case GraphicsPreset.High:
                    ApplyHigh();
                    break;
            }

            EventBus.Publish(new QualityPresetChangedEvent(preset));
            Debug.Log($"[Graphics] Preset applied: {preset}");
        }

        public void CyclePreset()
        {
            int next = ((int)CurrentPreset + 1) % 3;
            ApplyPreset((GraphicsPreset)next);
        }

        // ------------------------------------------------------------------ //
        //  Per-preset overrides
        // ------------------------------------------------------------------ //

        private static void ApplyLow()
        {
            // Shadows: off
            QualitySettings.shadows              = ShadowQuality.Disable;
            QualitySettings.antiAliasing         = 0;
            QualitySettings.vSyncCount           = 0;
            QualitySettings.lodBias              = 0.4f;
            QualitySettings.maximumLODLevel      = 2;
            QualitySettings.anisotropicFiltering = AnisotropicFiltering.Disable;
            QualitySettings.realtimeReflectionProbes = false;
            QualitySettings.streamingMipmapsActive   = true;
            QualitySettings.streamingMipmapsMemoryBudget = 128;

            // Target 30 FPS to reduce power consumption
            Application.targetFrameRate = 30;

            // Reduce resolution scale via URP (if URP pipeline asset is set)
            SetURPRenderScale(0.75f);
        }

        private static void ApplyMedium()
        {
            QualitySettings.shadows              = ShadowQuality.HardOnly;
            QualitySettings.shadowResolution     = ShadowResolution.Medium;
            QualitySettings.antiAliasing         = 2;
            QualitySettings.vSyncCount           = 1;
            QualitySettings.lodBias              = 0.7f;
            QualitySettings.maximumLODLevel      = 1;
            QualitySettings.anisotropicFiltering = AnisotropicFiltering.Enable;
            QualitySettings.realtimeReflectionProbes = false;
            QualitySettings.streamingMipmapsActive   = true;
            QualitySettings.streamingMipmapsMemoryBudget = 256;

            Application.targetFrameRate = 60;
            SetURPRenderScale(1.0f);
        }

        private static void ApplyHigh()
        {
            QualitySettings.shadows              = ShadowQuality.All;
            QualitySettings.shadowResolution     = ShadowResolution.High;
            QualitySettings.shadowDistance       = 60f;
            QualitySettings.antiAliasing         = 4;
            QualitySettings.vSyncCount           = 1;
            QualitySettings.lodBias              = 1.5f;
            QualitySettings.maximumLODLevel      = 0;
            QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable;
            QualitySettings.realtimeReflectionProbes = true;
            QualitySettings.streamingMipmapsActive   = false;

            Application.targetFrameRate = 60;
            SetURPRenderScale(1.0f);
        }

        // ------------------------------------------------------------------ //
        //  URP render scale
        // ------------------------------------------------------------------ //

        private static void SetURPRenderScale(float scale)
        {
#if UNITY_6000_0_OR_NEWER
            var pipeline = UnityEngine.Rendering.GraphicsSettings.defaultRenderPipeline
                as UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset;
            if (pipeline != null)
                pipeline.renderScale = Mathf.Clamp(scale, 0.5f, 1.5f);
#endif
        }

        // ------------------------------------------------------------------ //
        //  Auto-detect preset based on device capability
        // ------------------------------------------------------------------ //

        private static int AutoDetectPreset()
        {
            int   ram   = SystemInfo.systemMemorySize;
            float freq  = SystemInfo.processorFrequency;
            int   cores = SystemInfo.processorCount;

            // High: > 6 GB RAM and multi-core 2+ GHz
            if (ram >= 6000 && cores >= 6 && freq >= 2000f) return (int)GraphicsPreset.High;
            // Low: < 3 GB RAM
            if (ram < 3000) return (int)GraphicsPreset.Low;
            // Medium: everything else
            return (int)GraphicsPreset.Medium;
        }

        // ------------------------------------------------------------------ //
        //  Event handlers
        // ------------------------------------------------------------------ //

        private void OnSettingsChanged(SettingsChangedEvent _) =>
            ApplyPreset((GraphicsPreset)AppSettings.QualityLevel);
    }
}
