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

        private static BootstrapLoader _instance;
        private static bool _transitionStarted;

        // ── Static entry points ────────────────────────────────────────────

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            _instance = null;
            _transitionStarted = false;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void EnforceLandscapeOrientation()
        {
            // Enforce Android landscape left (1920x1080) at runtime regardless of first scene.
            Screen.orientation                    = ScreenOrientation.LandscapeLeft;
            Screen.autorotateToPortrait           = false;
            Screen.autorotateToPortraitUpsideDown = false;
            Screen.autorotateToLandscapeLeft      = true;
            Screen.autorotateToLandscapeRight     = false;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void OnAfterSceneLoad()
        {
            // Only activate on Bootstrap scene (build index 0)
            if (SceneManager.GetActiveScene().buildIndex != 0) return;

            // If a BootstrapLoader already exists or transition has begun, do not duplicate
            if (_instance != null || _transitionStarted || FindAnyObjectByType<BootstrapLoader>() != null) return;

            var go = new GameObject("[BootstrapLoader_Auto]");
            go.AddComponent<BootstrapLoader>();
            Debug.Log("[Bootstrap] Auto-created BootstrapLoader (not found in Bootstrap scene).");
        }

        // ── Instance lifecycle ─────────────────────────────────────────────

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this;
        }

        private void OnDestroy()
        {
            if (_instance == this)
                _instance = null;
        }

        private void Start()
        {
            if (_transitionStarted) return;
            _transitionStarted = true;

            EnforceLandscapeOrientation();

            Debug.Log("[Bootstrap] VKing starting (LandscapeLeft). Loading MainMenu...");
            StartCoroutine(LoadMainMenu());
        }

        private IEnumerator LoadMainMenu()
        {
            yield return new WaitForSeconds(_startupDelay);

            if (string.IsNullOrWhiteSpace(_mainMenuScene))
            {
                Debug.LogError("[Bootstrap] _mainMenuScene is empty. Set it to 'MainMenu'.");
                _transitionStarted = false;
                yield break;
            }

            int buildSceneCount = SceneManager.sceneCountInBuildSettings;
            if (buildSceneCount < 2)
            {
                Debug.LogError(
                    $"[Bootstrap] Build Settings has only {buildSceneCount} scene(s). " +
                    "MainMenu scene (index 1) is missing. " +
                    "Open File > Build Settings and add MainMenu at index 1.");
                _transitionStarted = false;
                yield break;
            }

            Debug.Log($"[Bootstrap] Loading '{_mainMenuScene}'...");
            var op = SceneManager.LoadSceneAsync(_mainMenuScene);
            if (op == null)
            {
                Debug.LogError(
                    $"[Bootstrap] Failed to load scene '{_mainMenuScene}'. " +
                    "Check that the scene name matches exactly in File > Build Settings.");
                _transitionStarted = false;
            }
        }
    }
}
