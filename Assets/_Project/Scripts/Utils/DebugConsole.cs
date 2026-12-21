using UnityEngine;

namespace ChessRealms.Utils
{
    /// <summary>
    /// Thin wrapper around Debug.Log that can be globally disabled in release
    /// builds without removing call sites. Use CR prefix for easy log filtering.
    /// </summary>
    public static class CR
    {
        [System.Diagnostics.Conditional("UNITY_EDITOR")]
        [System.Diagnostics.Conditional("DEVELOPMENT_BUILD")]
        public static void Log(string msg) => Debug.Log($"[CR] {msg}");

        [System.Diagnostics.Conditional("UNITY_EDITOR")]
        [System.Diagnostics.Conditional("DEVELOPMENT_BUILD")]
        public static void Warn(string msg) => Debug.LogWarning($"[CR] {msg}");

        // Errors always log regardless of build type.
        public static void Error(string msg) => Debug.LogError($"[CR] {msg}");
    }
}
