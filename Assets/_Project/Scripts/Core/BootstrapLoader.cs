using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ChessRealms.Core
{
    /// <summary>
    /// BootstrapLoader — handles startup sequence and scene transition.
    ///
    /// Attach to [GameManager] in the Bootstrap scene, OR the static
    /// RuntimeInitializeOnLoadMethod ensures it runs even without a scene attachment.
    ///
    /// Flow: Bootstrap (index 0) → forces Landscape → loads MainMenu (index 1)
    /// </summary>
    public class BootstrapLoader : MonoBehaviour
    {
        [Header("Startup")]
        [Tooltip("Seconds before loading MainMenu (0.1 allows Bootstrap to fully initialize).")]
        [SerializeField] private float _startupDelay = 0.1f;

        [Tooltip("Scene name to load after bootstrap.")]
        [SerializeField] private string _mainMenuScene = "MainMenu";

        // ── Static entry point — runs even if no MonoBehaviour is in the scene ─

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void OnAfterSceneLoad()
        {
            // Only run on the Bootstrap scene (index 0)
            if (SceneManager.GetActiveScene().buildIndex != 0) return;

            // If no BootstrapLoader exists in scene, create one
            if (FindAnyObjectByType<BootstrapLoader>() == null)
            {
                var go = new GameObject("[BootstrapLoader_Auto]");
                go.AddComponent<BootstrapLoader>();
                Debug.Log("[Bootstrap] Auto-created BootstrapLoader (not found in scene).");
            }
        }

        // ── Instance startup ───────────────────────────────────────────────────

        private void Start()
        {
            // Force landscape at runtime (ProjectSettings sets this for new installs,
            // but explicit override ensures it even on devices that cached portrait).
            Screen.orientation                   = ScreenOrientation.LandscapeLeft;
            Screen.autorotateToPortrait          = false;
            Screen.autorotateToPortraitUpsideDown = false;
            Screen.autorotateToLandscapeLeft     = true;
            Screen.autorotateToLandscapeRight    = true;

            Debug.Log("[Bootstrap] VKing starting. Loading MainMenu...");
            StartCoroutine(LoadMainMenu());
        }

        private IEnumerator LoadMainMenu()
        {
            yield return new WaitForSeconds(_startupDelay);

            // Verify scene exists in build settings
            int sceneCount = SceneManager.sceneCountInBuildSettings;
            bool found = false;
            for (int i = 0; i < sceneCount; i++)
            {
                string path = SceneUtility.GetScenePathByIndex(i);
                if (System.IO.Path.GetFileNameWithoutExtension(path) == _mainMenuScene)
                {
                    found = true;
                    break;
                }
            }

            if (!found)
            {
                Debug.LogError($"[Bootstrap] Scene '{_mainMenuScene}' not in Build Settings! " +
                               "Go to File > Build Settings and add MainMenu scene at index 1.");
                yield break;
            }

            SceneManager.LoadScene(_mainMenuScene);
        }
    }
}