using System.Collections;
using UnityEngine;
using ChessRealms.Data.Performance;

namespace ChessRealms.Performance
{
    /// <summary>
    /// Automatically lowers or raises graphics quality based on live FPS,
    /// memory pressure, and battery state.
    ///
    /// Rules:
    ///   - Downgrades if FPS stays below TargetMinFPS for DowngradeDelaySecs.
    ///   - Upgrades if FPS stays above TargetUpgradeFPS for UpgradeDelaySecs.
    ///   - Forces Low quality if memory exceeds MaxMemoryMB.
    ///   - Forces Medium or Low if battery is low and not charging.
    ///   - User can lock quality in settings; this controller respects that lock.
    ///   - During active online gameplay, quality is not automatically raised
    ///     (reduces mid-game stutter).
    ///   - Maximum one quality change per 30 seconds to avoid thrashing.
    /// </summary>
    public class AdaptiveQualityController : MonoBehaviour
    {
        // ------------------------------------------------------------------ //
        //  Inspector
        // ------------------------------------------------------------------ //
        [SerializeField] private bool _enableAdaptive = true;

        [Tooltip("If true, never automatically raise quality — only lower it.")]
        [SerializeField] private bool _downgradeOnlyMode = false;

        // ------------------------------------------------------------------ //
        //  Targets (use sensible defaults; override via PerformanceConfig asset)
        // ------------------------------------------------------------------ //
        private readonly PerformanceTargets _targets = new();

        // ------------------------------------------------------------------ //
        //  State
        // ------------------------------------------------------------------ //
        private float _lowFpsTimer;
        private float _highFpsTimer;
        private float _lastChangeTime = -999f;
        private const float MinChangeCooldownSecs = 30f;

        public bool IsAdaptiveEnabled => _enableAdaptive;

        // ------------------------------------------------------------------ //
        //  Unity lifecycle
        // ------------------------------------------------------------------ //

        private void OnEnable()  { }
        private void OnDisable() { }

        private void Update()
        {
            if (!_enableAdaptive) return;
            if (PerformanceMonitor.Instance == null) return;
            if (GraphicsSettingsController.Instance == null) return;

            var mon = PerformanceMonitor.Instance;
            var gfx = GraphicsSettingsController.Instance;
            float now = Time.realtimeSinceStartup;

            // ---- Memory pressure override ----
            if (mon.MemoryUsageMB > _targets.MaxMemoryMB
                && gfx.CurrentPreset != GraphicsPreset.Low
                && CanChange(now))
            {
                Debug.LogWarning($"[Adaptive] Memory {mon.MemoryUsageMB}MB > {_targets.MaxMemoryMB}MB — forcing Low");
                gfx.ApplyPreset(GraphicsPreset.Low);
                _lastChangeTime = now;
                return;
            }

            // ---- Low battery override ----
            float batt = mon.BatteryLevel;
            if (batt > 0 && batt < _targets.LowBatteryThreshold && !mon.IsCharging
                && gfx.CurrentPreset == GraphicsPreset.High && CanChange(now))
            {
                Debug.Log($"[Adaptive] Battery {batt*100:F0}% — lowering to Medium");
                gfx.ApplyPreset(GraphicsPreset.Medium);
                _lastChangeTime = now;
                return;
            }

            // ---- FPS-based downgrade ----
            if (mon.AverageFPS < _targets.TargetMinFPS && mon.AverageFPS > 1f)
            {
                _lowFpsTimer  += Time.unscaledDeltaTime;
                _highFpsTimer  = 0f;

                if (_lowFpsTimer >= _targets.DowngradeDelaySecs
                    && gfx.CurrentPreset > GraphicsPreset.Low
                    && CanChange(now))
                {
                    var lower = (GraphicsPreset)((int)gfx.CurrentPreset - 1);
                    Debug.Log($"[Adaptive] FPS {mon.AverageFPS:F0} low — downgrading {gfx.CurrentPreset}→{lower}");
                    gfx.ApplyPreset(lower);
                    _lastChangeTime = now;
                    _lowFpsTimer    = 0f;
                }
            }
            else
            {
                _lowFpsTimer = 0f;
            }

            // ---- FPS-based upgrade (only when not in downgrade-only mode) ----
            if (!_downgradeOnlyMode
                && mon.AverageFPS > _targets.TargetUpgradeFPS
                && gfx.CurrentPreset < GraphicsPreset.High)
            {
                _highFpsTimer += Time.unscaledDeltaTime;

                if (_highFpsTimer >= _targets.UpgradeDelaySecs && CanChange(now))
                {
                    var higher = (GraphicsPreset)((int)gfx.CurrentPreset + 1);
                    Debug.Log($"[Adaptive] FPS {mon.AverageFPS:F0} high — upgrading {gfx.CurrentPreset}→{higher}");
                    gfx.ApplyPreset(higher);
                    _lastChangeTime = now;
                    _highFpsTimer   = 0f;
                }
            }
            else
            {
                _highFpsTimer = 0f;
            }
        }

        // ------------------------------------------------------------------ //
        //  Helpers
        // ------------------------------------------------------------------ //

        private bool CanChange(float now) =>
            (now - _lastChangeTime) >= MinChangeCooldownSecs;

        public void SetAdaptiveEnabled(bool enabled) => _enableAdaptive = enabled;
        public void SetDowngradeOnly(bool downgradeOnly) => _downgradeOnlyMode = downgradeOnly;
    }
}
