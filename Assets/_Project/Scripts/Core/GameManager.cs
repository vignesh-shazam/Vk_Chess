using UnityEngine;

namespace ChessRealms.Core
{
    /// <summary>
    /// Central singleton that owns the application lifecycle, scene routing,
    /// and top-level service references. Does not contain chess rules or UI logic.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        // ------------------------------------------------------------------ //
        //  Singleton
        // ------------------------------------------------------------------ //
        public static GameManager Instance { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState() => Instance = null;

        // ------------------------------------------------------------------ //
        //  Inspector references
        // ------------------------------------------------------------------ //
        [Header("Service References")]
        [SerializeField] private ServiceLocator _serviceLocator;

        // ------------------------------------------------------------------ //
        //  State
        // ------------------------------------------------------------------ //
        public AppState CurrentState { get; private set; } = AppState.Initializing;

        // ------------------------------------------------------------------ //
        //  Unity lifecycle
        // ------------------------------------------------------------------ //
        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            Initialize();
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        private void Initialize()
        {
            Debug.Log("[GameManager] Initializing Chess Realms 3D");
            SetState(AppState.MainMenu);
        }

        // ------------------------------------------------------------------ //
        //  State machine
        // ------------------------------------------------------------------ //
        public void SetState(AppState newState)
        {
            if (CurrentState == newState) return;

            Debug.Log($"[GameManager] State: {CurrentState} -> {newState}");
            CurrentState = newState;
        }

        // ------------------------------------------------------------------ //
        //  Application quit
        // ------------------------------------------------------------------ //
        public void QuitApplication()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }

    /// <summary>
    /// Top-level application states. Drives scene loading and UI visibility.
    /// </summary>
    public enum AppState
    {
        Initializing,
        MainMenu,
        OfflineGame,
        OnlineGame,
        PrivateRoom,
        ScheduledMatch,
        BoardPreview,
        Marketplace,
        Profile,
        Settings
    }
}
