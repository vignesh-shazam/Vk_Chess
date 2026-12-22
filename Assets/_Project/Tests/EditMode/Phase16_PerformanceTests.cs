using NUnit.Framework;
using UnityEngine;
using ChessRealms.Data;
using ChessRealms.Data.Performance;
using ChessRealms.Performance;

namespace ChessRealms.Tests
{
    /// <summary>
    /// Phase 16 — Graphics and Performance Optimization acceptance tests.
    /// All run in Edit Mode (no device or scene required).
    ///
    /// Tests verify:
    /// - GraphicsPreset enum values and mapping
    /// - PerformanceData models
    /// - PerformanceConfig ScriptableObject defaults
    /// - AppSettings new Phase 16 fields
    /// - DrawCallOptimizer parameter safety
    /// - WebGLCompatibilityManager platform flags
    /// - PerformanceTargets default values
    /// </summary>
    public class Phase16_PerformanceTests
    {
        // ================================================================== //
        //  GraphicsPreset enum
        // ================================================================== //

        [Test]
        public void GraphicsPreset_MapsToQualityIndices()
        {
            Assert.AreEqual(0, (int)GraphicsPreset.Low);
            Assert.AreEqual(1, (int)GraphicsPreset.Medium);
            Assert.AreEqual(2, (int)GraphicsPreset.High);
        }

        [Test]
        public void GraphicsPreset_ThreePresetsExist()
        {
            Assert.AreEqual(3, System.Enum.GetValues(typeof(GraphicsPreset)).Length);
        }

        [Test]
        public void GraphicsPreset_CastsToIntCorrectly()
        {
            int level = (int)GraphicsPreset.Medium;
            Assert.AreEqual(1, level);
            var preset = (GraphicsPreset)level;
            Assert.AreEqual(GraphicsPreset.Medium, preset);
        }

        // ================================================================== //
        //  PerformanceSnapshot
        // ================================================================== //

        [Test]
        public void PerformanceSnapshot_CanBeConstructed()
        {
            var snap = new PerformanceSnapshot
            {
                FPS           = 60f,
                FrameTimeMs   = 16.6f,
                MemoryUsageMB = 512,
                BatteryLevel  = 0.85f,
                IsCharging    = false,
                QualityLevel  = 1,
                DeviceModel   = "TestDevice",
                SystemRAM_MB  = 4096,
                Timestamp     = "2026-12-21T00:00:00Z"
            };

            Assert.That(snap.FPS,           Is.EqualTo(60f).Within(0.01f));
            Assert.AreEqual(512,            snap.MemoryUsageMB);
            Assert.AreEqual("TestDevice",   snap.DeviceModel);
            Assert.AreEqual(1,              snap.QualityLevel);
        }

        // ================================================================== //
        //  PerformanceTargets defaults
        // ================================================================== //

        [Test]
        public void PerformanceTargets_DefaultMinFPS_Is28()
        {
            var t = new PerformanceTargets();
            Assert.That(t.TargetMinFPS, Is.EqualTo(28f).Within(0.1f));
        }

        [Test]
        public void PerformanceTargets_DefaultUpgradeFPS_IsAboveMinFPS()
        {
            var t = new PerformanceTargets();
            Assert.Greater(t.TargetUpgradeFPS, t.TargetMinFPS,
                "Upgrade FPS must be higher than downgrade threshold");
        }

        [Test]
        public void PerformanceTargets_MaxMemoryMB_IsPositive()
        {
            var t = new PerformanceTargets();
            Assert.Greater(t.MaxMemoryMB, 0);
        }

        [Test]
        public void PerformanceTargets_LowBatteryThreshold_Between0And1()
        {
            var t = new PerformanceTargets();
            Assert.GreaterOrEqual(t.LowBatteryThreshold, 0f);
            Assert.LessOrEqual(t.LowBatteryThreshold,    1f);
        }

        [Test]
        public void PerformanceTargets_DowngradeDelay_IsPositive()
        {
            var t = new PerformanceTargets();
            Assert.Greater(t.DowngradeDelaySecs, 0f);
        }

        [Test]
        public void PerformanceTargets_UpgradeDelay_LongerThanDowngradeDelay()
        {
            var t = new PerformanceTargets();
            Assert.Greater(t.UpgradeDelaySecs, t.DowngradeDelaySecs,
                "Upgrade should take longer to trigger than downgrade (avoid thrashing)");
        }

        // ================================================================== //
        //  PerformanceConfig ScriptableObject
        // ================================================================== //

        [Test]
        public void PerformanceConfig_DefaultValues_AreReasonable()
        {
            var cfg = ScriptableObject.CreateInstance<PerformanceConfig>();

            Assert.That(cfg.TargetMinFPS,         Is.EqualTo(28f).Within(0.1f));
            Assert.That(cfg.TargetUpgradeFPS,     Is.EqualTo(55f).Within(0.1f));
            Assert.AreEqual(1400,                  cfg.MaxMemoryMB);
            Assert.AreEqual(true,                  cfg.EnableAdaptive);
            Assert.AreEqual(false,                 cfg.DowngradeOnlyMode);
            Assert.AreEqual(30,                    cfg.TargetFPS_Low);
            Assert.AreEqual(60,                    cfg.TargetFPS_Medium_High);
            Assert.That(cfg.RenderScale_Low,       Is.EqualTo(0.75f).Within(0.01f));
            Assert.That(cfg.RenderScale_Default,   Is.EqualTo(1.0f).Within(0.01f));

            Object.DestroyImmediate(cfg);
        }

        [Test]
        public void PerformanceConfig_HighPresetMinRAM_IsAboveLowPresetMaxRAM()
        {
            var cfg = ScriptableObject.CreateInstance<PerformanceConfig>();
            Assert.Greater(cfg.HighPresetMinRAM, cfg.LowPresetMaxRAM,
                "High preset min RAM must exceed Low preset max RAM");
            Object.DestroyImmediate(cfg);
        }

        [Test]
        public void PerformanceConfig_RenderScaleLow_LessThanDefault()
        {
            var cfg = ScriptableObject.CreateInstance<PerformanceConfig>();
            Assert.Less(cfg.RenderScale_Low, cfg.RenderScale_Default,
                "Low quality render scale must be below default");
            Object.DestroyImmediate(cfg);
        }

        // ================================================================== //
        //  AppSettings — new Phase 16 fields
        // ================================================================== //

        [Test]
        public void AppSettings_AdaptiveGraphics_DefaultIsTrue()
        {
            PlayerPrefs.DeleteKey("settings_adaptive_gfx");
            Assert.IsTrue(AppSettings.AdaptiveGraphics,
                "Adaptive graphics should be on by default");
        }

        [Test]
        public void AppSettings_Target60FPS_DefaultIsTrue()
        {
            PlayerPrefs.DeleteKey("settings_target_60fps");
            Assert.IsTrue(AppSettings.Target60FPS,
                "60 FPS target should be on by default");
        }

        [Test]
        public void AppSettings_AdaptiveGraphics_PersistsAfterSet()
        {
            PlayerPrefs.DeleteKey("settings_adaptive_gfx");
            AppSettings.AdaptiveGraphics = false;
            Assert.IsFalse(AppSettings.AdaptiveGraphics);
            AppSettings.AdaptiveGraphics = true;
            Assert.IsTrue(AppSettings.AdaptiveGraphics);
            PlayerPrefs.DeleteKey("settings_adaptive_gfx");
        }

        [Test]
        public void AppSettings_ResetToDefaults_ClearsPhase16Keys()
        {
            AppSettings.AdaptiveGraphics = false;
            AppSettings.Target60FPS      = false;
            AppSettings.ResetToDefaults();

            // After reset, defaults should be restored
            Assert.IsTrue(AppSettings.AdaptiveGraphics,
                "AdaptiveGraphics should be true after reset");
            Assert.IsTrue(AppSettings.Target60FPS,
                "Target60FPS should be true after reset");
        }

        // ================================================================== //
        //  DrawCallOptimizer — safety with null inputs
        // ================================================================== //

        [Test]
        public void DrawCallOptimizer_NullBoardRoot_DoesNotThrow()
        {
            Assert.DoesNotThrow(() => DrawCallOptimizer.MarkBoardSquaresStatic(null));
        }

        [Test]
        public void DrawCallOptimizer_NullPiecesRoot_GPUInstancing_DoesNotThrow()
        {
            Assert.DoesNotThrow(() => DrawCallOptimizer.EnableGPUInstancingOnMaterials(null));
        }

        [Test]
        public void DrawCallOptimizer_NullPiecesRoot_LOD_DoesNotThrow()
        {
            Assert.DoesNotThrow(() => DrawCallOptimizer.ApplyLODDistances(null, 1));
        }

        // ================================================================== //
        //  WebGL compatibility flags
        // ================================================================== //

        [Test]
        public void WebGL_IsWebGL_FalseInEditMode()
        {
            // In Edit Mode we're not running WebGL
            Assert.IsFalse(WebGLCompatibilityManager.IsWebGL,
                "Should not be WebGL in Edit Mode");
        }

        [Test]
        public void WebGL_IsAIAvailable_TrueInEditMode()
        {
            Assert.IsTrue(WebGLCompatibilityManager.IsAIAvailable,
                "AI should be available in non-WebGL context");
        }

        [Test]
        public void WebGL_IsWebSocketAvailable_TrueInEditMode()
        {
            Assert.IsTrue(WebGLCompatibilityManager.IsWebSocketAvailable,
                "WebSocket should be available in non-WebGL context");
        }

        [Test]
        public void WebGL_IsAdMobAvailable_TrueInEditMode()
        {
            Assert.IsTrue(WebGLCompatibilityManager.IsAdMobAvailable,
                "AdMob should be available in non-WebGL context");
        }

        // ================================================================== //
        //  Quality preset range safety
        // ================================================================== //

        [Test]
        public void QualityLevel_ClampedTo0To2()
        {
            PlayerPrefs.DeleteKey("settings_quality");

            AppSettings.QualityLevel = -1;
            Assert.AreEqual(0, AppSettings.QualityLevel, "Should clamp -1 to 0");

            AppSettings.QualityLevel = 5;
            Assert.AreEqual(2, AppSettings.QualityLevel, "Should clamp 5 to 2");

            AppSettings.QualityLevel = 1;
            Assert.AreEqual(1, AppSettings.QualityLevel, "Medium should stay 1");

            PlayerPrefs.DeleteKey("settings_quality");
        }

        // ================================================================== //
        //  Phase 16 event types exist in AppEvents
        // ================================================================== //

        [Test]
        public void QualityPresetChangedEvent_CanBeConstructed()
        {
            var evt = new Core.QualityPresetChangedEvent(GraphicsPreset.High);
            Assert.AreEqual(GraphicsPreset.High, evt.Preset);
        }

        [Test]
        public void PerformanceWarningEvent_CanBeConstructed()
        {
            var evt = new Core.PerformanceWarningEvent("Low FPS", 0);
            Assert.AreEqual("Low FPS", evt.Reason);
            Assert.AreEqual(0, evt.SuggestedQualityLevel);
        }
    }
}
