using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ChessRealms.Core
{
    /// <summary>
    /// Handles all scene loading and unloading with optional loading-screen support.
    /// Scenes are identified by the SceneName enum to prevent magic strings.
    /// </summary>
    public class SceneController : MonoBehaviour
    {
        public static SceneController Instance { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState() => Instance = null;

        [Header("Loading Screen")]
        [SerializeField] private GameObject _loadingScreenPrefab;

        private GameObject _activeLoadingScreen;
        private bool _isLoading;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        // ------------------------------------------------------------------ //
        //  Public API
        // ------------------------------------------------------------------ //

        public void LoadScene(SceneName scene, LoadSceneMode mode = LoadSceneMode.Single)
        {
            if (_isLoading) return;
            StartCoroutine(LoadSceneAsync(scene.ToString(), mode));
        }

        public void LoadSceneAdditive(SceneName scene) => LoadScene(scene, LoadSceneMode.Additive);

        public void UnloadScene(SceneName scene)
        {
            if (_isLoading) return;
            var target = scene.ToString();
            if (!SceneManager.GetSceneByName(target).isLoaded) return;
            SceneManager.UnloadSceneAsync(target);
        }

        public void ReloadCurrentScene()
        {
            if (_isLoading) return;
            var current = SceneManager.GetActiveScene().name;
            StartCoroutine(LoadSceneAsync(current, LoadSceneMode.Single));
        }

        // ------------------------------------------------------------------ //
        //  Internals
        // ------------------------------------------------------------------ //

        private IEnumerator LoadSceneAsync(string sceneName, LoadSceneMode mode)
        {
            _isLoading = true;
            ShowLoadingScreen();

            var op = SceneManager.LoadSceneAsync(sceneName, mode);
            if (op == null)
            {
                Debug.LogError($"[SceneController] Scene not found in build settings: {sceneName}");
                HideLoadingScreen();
                _isLoading = false;
                yield break;
            }

            op.allowSceneActivation = false;
            while (op.progress < 0.9f)
                yield return null;

            op.allowSceneActivation = true;
            yield return new WaitUntil(() => op.isDone);
            HideLoadingScreen();
            _isLoading = false;
        }

        private void ShowLoadingScreen()
        {
            if (_loadingScreenPrefab != null && _activeLoadingScreen == null)
                _activeLoadingScreen = Instantiate(_loadingScreenPrefab);
        }

        private void HideLoadingScreen()
        {
            if (_activeLoadingScreen != null)
            {
                Destroy(_activeLoadingScreen);
                _activeLoadingScreen = null;
            }
        }
    }

    /// <summary>
    /// All scenes that exist in the build. Add entries here when creating new scenes;
    /// the scene filename must match the enum name exactly.
    /// </summary>
    public enum SceneName
    {
        Bootstrap,
        MainMenu,
        GameplayOffline,
        GameplayOnline,
        BoardPreview,
        Marketplace,
        Profile,
        Settings
    }
}
