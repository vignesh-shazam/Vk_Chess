using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ChessRealms.Core
{
    /// <summary>
    /// BootstrapLoader — handles startup sequence and scene transition.
    ///
    /// Two entry points guarantee it always runs:
    ///   1. RuntimeInitializeOnLoadMethod — fires even without scene attachment.
    ///   2. MonoBehaviour Start() — transition after a short startup delay.
    ///
    /// Flow: Bootstrap (index 0) → forces LandscapeLeft → loads MainMenu (index 1)
    ///
    /// Note: SceneUtility.GetScenePathByIndex is Editor-only and must NOT be
    /// called in runtime builds. We use SceneManager.sceneCountInBuildSettings
    /// together with direct scene name loading instead.
    /// </summary>
    public class BootstrapLoader : MonoBehaviour
    {
        [Header("Startup")]
        [Tooltip("Seconds before loading MainMenu (0.1 allows Bootstrap to fully initialize).")]
        [SerializeField] private float _startupDelay = 0.1f;

        [Tooltip("Exact scene name to load after bootstrap. Must be in Build Settings.")]
        [SerializeField] private string _mainMenuScene = "MainMenu";

        // ── Static entry point ─────────────────────────────────────────────
        // RuntimeInitializeOnLoadMethod fires even if no MonoBehaviour exists
        // in the Bootstrap scene — acts as a guaranteed fallback.

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void EnforceLandscapeOrientation()
        {
            // Enforce landscape at runtime regardless of which scene is loaded first.
            // ProjectSettings sets the default, but this ensures it on devices
            // that cached a previous portrait orientation or when launching MainMenu directly.
            Screen.orientation                    = ScreenOrientation.LandscapeLeft;
            Screen.autorotateToPortrait           = false;
            Screen.autorotateToPortraitUpsideDown = false;
            Screen.autorotateToLandscapeLeft      = true;
            Screen.autorotateToLandscapeRight     = true;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void OnAfterSceneLoad()
        {
            // Only activate on Bootstrap scene (build index 0)
            if (SceneManager.GetActiveScene().buildIndex != 0) return;

            // If a BootstrapLoader already exists in the scene, do not create a duplicate
            if (FindAnyObjectByType<BootstrapLoader>() != null) return;

            var go = new GameObject("[BootstrapLoader_Auto]");
            go.AddComponent<BootstrapLoader>();
            Debug.Log("[Bootstrap] Auto-created BootstrapLoader (not found in Bootstrap scene).");
        }

        // ── Instance startup ───────────────────────────────────────────────

        private void Start()
        {
            EnforceLandscapeOrientation();

            Debug.Log("[Bootstrap] VKing starting. Loading MainMenu...");
            StartCoroutine(LoadMainMenu());
        }

        private IEnumerator LoadMainMenu()
        {
            yield return new WaitForSeconds(_startupDelay);

            // Verify the target scene count. sceneCountInBuildSettings is
            // available at runtime (unlike SceneUtility which is Editor-only).
            // MainMenu is at index 1 — if the build has fewer than 2 scenes,
            // the build settings are misconfigured.
            int buildSceneCount = SceneManager.sceneCountInBuildSettings;
            if (buildSceneCount < 2)
            {
                Debug.LogError(
                    $"[Bootstrap] Build Settings has only {buildSceneCount} scene(s). " +
                    "MainMenu scene (index 1) is missing. " +
                    "Open File > Build Settings and add MainMenu at index 1.");
                yield break;
            }

            // Load by name — Unity resolves the name against Build Settings.
            // If the scene name is wrong, Unity logs an error; we add our own message too.
            Debug.Log($"[Bootstrap] Loading '{_mainMenuScene}'...");
            var op = SceneManager.LoadSceneAsync(_mainMenuScene);
            if (op == null)
            {
                Debug.LogError(
                    $"[Bootstrap] Failed to load scene '{_mainMenuScene}'. " +
                    "Check that the scene name matches exactly in File > Build Settings.");
            }
        }
    }
}