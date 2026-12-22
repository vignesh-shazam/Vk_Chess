using UnityEngine;
using ChessRealms.Data.Performance;

namespace ChessRealms.Performance
{
    /// <summary>
    /// WebGL-specific compatibility and performance settings.
    ///
    /// WebGL limitations compared to Android:
    ///   - No process spawning → Stockfish AI unavailable (graceful fallback required)
    ///   - Lower memory ceiling (~2 GB heap limit in most browsers)
    ///   - No ClientWebSocket → online matchmaking requires NativeWebSocket package
    ///   - No GPU instancing on all WebGL targets (check at runtime)
    ///   - No adaptive render scale on all browsers
    ///   - Reduced texture compression (DXT5 instead of ASTC)
    ///
    /// This class applies WebGL-specific overrides on startup and
    /// exposes capability flags the rest of the game can query.
    ///
    /// Supported browsers (Phase 16 scope):
    ///   Chrome 100+, Firefox 100+, Edge 100+ on desktop.
    ///   Mobile browsers not officially supported in this release.
    /// </summary>
    public class WebGLCompatibilityManager : MonoBehaviour
    {
        // ------------------------------------------------------------------ //
        //  Capability flags
        // ------------------------------------------------------------------ //

        /// <summary>True when running in a WebGL build.</summary>
        public static bool IsWebGL =>
#if UNITY_WEBGL
            true;
#else
            false;
#endif

        /// <summary>Stockfish AI is not available on WebGL.</summary>
        public static bool IsAIAvailable =>
#if UNITY_WEBGL && !UNITY_EDITOR
            false;
#else
            true;
#endif

        /// <summary>ClientWebSocket not available — requires NativeWebSocket package.</summary>
        public static bool IsWebSocketAvailable =>
#if UNITY_WEBGL && !UNITY_EDITOR
            false; // Set to true after integrating NativeWebSocket
#else
            true;
#endif

        /// <summary>AdMob not available on WebGL.</summary>
        public static bool IsAdMobAvailable =>
#if UNITY_WEBGL
            false;
#else
            true;
#endif

        // ------------------------------------------------------------------ //
        //  Unity lifecycle
        // ------------------------------------------------------------------ //

        private void Start()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            ApplyWebGLSettings();
            LogWebGLCapabilities();
#endif
        }

        // ------------------------------------------------------------------ //
        //  WebGL overrides
        // ------------------------------------------------------------------ //

        private static void ApplyWebGLSettings()
        {
            // Force Low quality on WebGL to stay within memory limits
            if (GraphicsSettingsController.Instance != null)
                GraphicsSettingsController.Instance.ApplyPreset(GraphicsPreset.Low);

            // Reduce target FPS to ease browser main-thread pressure
            Application.targetFrameRate = 30;

            // Disable streaming mip maps (not supported on WebGL)
            QualitySettings.streamingMipmapsActive = false;

            // Disable shadows on WebGL Low
            QualitySettings.shadows = ShadowQuality.Disable;

            Debug.Log("[WebGL] WebGL compatibility settings applied.");
        }

        private static void LogWebGLCapabilities()
        {
            Debug.Log($"[WebGL] Capabilities:" +
                      $"\n  AI:         {IsAIAvailable}" +
                      $"\n  WebSocket:  {IsWebSocketAvailable}" +
                      $"\n  AdMob:      {IsAdMobAvailable}" +
                      $"\n  GPU:        {SystemInfo.graphicsDeviceName}" +
                      $"\n  MaxTexture: {SystemInfo.maxTextureSize}");
        }
    }
}
