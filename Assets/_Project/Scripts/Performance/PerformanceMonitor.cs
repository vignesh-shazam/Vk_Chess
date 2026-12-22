using System;
using System.Collections;
using UnityEngine;
using ChessRealms.Data.Performance;

namespace ChessRealms.Performance
{
    /// <summary>
    /// Measures live FPS, memory usage, battery level, and thermal state.
    ///
    /// Provides rolling average FPS over a configurable window.
    /// Does NOT make quality decisions — that is AdaptiveQualityController's job.
    ///
    /// Performance data is ONLY used for adaptive quality and debug display.
    /// It is never sent to the server and never affects chess rules.
    ///
    /// Usage:
    ///   PerformanceMonitor.Instance.AverageFPS
    ///   PerformanceMonitor.Instance.TakeSnapshot()
    /// </summary>
    public class PerformanceMonitor : MonoBehaviour
    {
        // ------------------------------------------------------------------ //
        //  Singleton
        // ------------------------------------------------------------------ //
        public static PerformanceMonitor Instance { get; private set; }

        // ------------------------------------------------------------------ //
        //  Inspector
        // ------------------------------------------------------------------ //
        [Header("Measurement")]
        [Tooltip("Number of frames to average FPS over.")]
        [SerializeField] private int _fpsSampleCount = 60;

        [Tooltip("How often to sample memory and battery (seconds).")]
        [SerializeField] private float _heavySampleInterval = 2f;

        // ------------------------------------------------------------------ //
        //  Live metrics (read-only externally)
        // ------------------------------------------------------------------ //
        public float AverageFPS        { get; private set; }
        public float LastFrameTimeMs   { get; private set; }
        public long  MemoryUsageMB     { get; private set; }
        public float BatteryLevel      { get; private set; } = -1f;
        public bool  IsCharging        { get; private set; }

        // ------------------------------------------------------------------ //
        //  Internals
        // ------------------------------------------------------------------ //
        private readonly float[] _fpsSamples;
        private int              _sampleIndex;
        private float            _sampleSum;
        private bool             _bufferFull;

        public PerformanceMonitor()
        {
            _fpsSamples = new float[_fpsSampleCount > 0 ? _fpsSampleCount : 60];
        }

        // ------------------------------------------------------------------ //
        //  Unity lifecycle
        // ------------------------------------------------------------------ //

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        private void Start() => StartCoroutine(HeavySampleLoop());

        private void Update()
        {
            float frameTime = Time.unscaledDeltaTime;
            LastFrameTimeMs = frameTime * 1000f;

            // Rolling average
            _sampleSum -= _fpsSamples[_sampleIndex];
            _fpsSamples[_sampleIndex] = frameTime > 0 ? 1f / frameTime : 0f;
            _sampleSum += _fpsSamples[_sampleIndex];
            _sampleIndex = (_sampleIndex + 1) % _fpsSamples.Length;
            if (_sampleIndex == 0) _bufferFull = true;

            int count = _bufferFull ? _fpsSamples.Length : _sampleIndex;
            AverageFPS = count > 0 ? _sampleSum / count : 0f;
        }

        // ------------------------------------------------------------------ //
        //  Heavy sample loop (memory, battery)
        // ------------------------------------------------------------------ //

        private IEnumerator HeavySampleLoop()
        {
            while (true)
            {
                yield return new WaitForSecondsRealtime(_heavySampleInterval);

                // Memory
                MemoryUsageMB = (long)(UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong()
                                       / 1024 / 1024);

                // Battery
                BatteryLevel = SystemInfo.batteryLevel;
                IsCharging   = SystemInfo.batteryStatus == BatteryStatus.Charging
                            || SystemInfo.batteryStatus == BatteryStatus.Full;
            }
        }

        // ------------------------------------------------------------------ //
        //  Snapshot
        // ------------------------------------------------------------------ //

        public PerformanceSnapshot TakeSnapshot() => new()
        {
            FPS           = AverageFPS,
            FrameTimeMs   = LastFrameTimeMs,
            MemoryUsageMB = MemoryUsageMB,
            BatteryLevel  = BatteryLevel,
            IsCharging    = IsCharging,
            QualityLevel  = QualitySettings.GetQualityLevel(),
            DeviceModel   = SystemInfo.deviceModel,
            SystemRAM_MB  = SystemInfo.systemMemorySize,
            Timestamp     = DateTime.UtcNow.ToString("o")
        };

        // ------------------------------------------------------------------ //
        //  Debug display string
        // ------------------------------------------------------------------ //

        public string GetDebugString() =>
            $"FPS:{AverageFPS:F0}  Frame:{LastFrameTimeMs:F1}ms  " +
            $"Mem:{MemoryUsageMB}MB  Batt:{(BatteryLevel >= 0 ? $"{BatteryLevel*100:F0}%" : "N/A")}  " +
            $"Q:{(GraphicsPreset)QualitySettings.GetQualityLevel()}";
    }
}
