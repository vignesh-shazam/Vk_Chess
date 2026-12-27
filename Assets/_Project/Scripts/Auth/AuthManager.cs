using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using ChessRealms.Core;
using ChessRealms.Data;
using ChessRealms.Profile;

namespace ChessRealms.Auth
{
    /// <summary>
    /// MonoBehaviour façade over IAuthService + ProfileService.
    /// Registered as a persistent singleton; all UI and game systems
    /// talk to AuthManager rather than directly to the services.
    ///
    /// Lifecycle:
    ///   Bootstrap scene → AuthManager.InitializeAsync()
    ///     → RestoreSession (token or guest)
    ///     → LoadProfile
    ///     → Publish AuthReadyEvent
    ///   Then: sign-in / sign-out / link happen on demand.
    /// </summary>
    public class AuthManager : MonoBehaviour
    {
        // ------------------------------------------------------------------ //
        //  Singleton
        // ------------------------------------------------------------------ //
        public static AuthManager Instance { get; private set; }

        // ------------------------------------------------------------------ //
        //  Services
        // ------------------------------------------------------------------ //
        public IAuthService   Auth    { get; private set; }
        public ProfileService Profile { get; private set; }

        // ------------------------------------------------------------------ //
        //  State shortcuts
        // ------------------------------------------------------------------ //
        public bool IsSignedIn  => Auth?.IsSignedIn  ?? false;
        public bool IsGuest     => Auth?.IsGuest     ?? false;
        public bool IsReady     { get; private set; }

        // ------------------------------------------------------------------ //
        //  Unity lifecycle
        // ------------------------------------------------------------------ //

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        private async void Start()
        {
            try
            {
                await InitializeAsync();
            }
            catch (System.Exception ex)
            {
                Debug.LogError($"[AuthManager] Startup initialization failed: {ex.Message}");
            }
        }

        // ------------------------------------------------------------------ //
        //  Initialization
        // ------------------------------------------------------------------ //

        public async Task InitializeAsync()
        {
            var config = Resources.Load<GameConfig>("GameConfig");
            bool hasValidConfig = config != null
                && !string.IsNullOrWhiteSpace(config.SupabaseUrl)
                && !config.SupabaseUrl.Contains("PLACEHOLDER")
                && !string.IsNullOrWhiteSpace(config.SupabaseAnonKey)
                && !config.SupabaseAnonKey.Contains("PLACEHOLDER");

            if (!hasValidConfig)
            {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                Debug.LogWarning("[AuthManager] GameConfig missing or using PLACEHOLDER backend values. Falling back to guest mode (Editor/Dev only).");
                await InitAsGuest();
#else
                Debug.LogError("[AuthManager] Production GameConfig is missing or unconfigured (PLACEHOLDER values). Guest fallback is disabled in release builds.");
                Auth    = new AuthService("", "");
                Profile = new ProfileService(Auth);
                IsReady = true;
                EventBus.Publish(new AuthReadyEvent(null));
#endif
                return;
            }

            Auth    = new AuthService(config.SupabaseUrl, config.SupabaseAnonKey);
            Profile = new ProfileService(Auth);

            var session = await Auth.RestoreSessionAsync();

            if (session == null)
            {
                // No prior session — start as guest automatically
                session = await Auth.SignInAsGuestAsync();
            }

            if (session != null)
                await Profile.LoadProfileAsync();

            IsReady = true;
            EventBus.Publish(new AuthReadyEvent(session));
            Debug.Log($"[AuthManager] Ready. State={Auth.CurrentState}");
        }

        // ------------------------------------------------------------------ //
        //  Public API (delegates to Auth)
        // ------------------------------------------------------------------ //

        public async Task<bool> SignInWithGoogleAsync()
        {
            var session = await Auth.SignInWithGoogleAsync();
            if (session == null) return false;
            await Profile.LoadProfileAsync();
            return true;
        }

        public async Task SignOutAsync()
        {
            await Auth.SignOutAsync();
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            await Auth.SignInAsGuestAsync(); // Auto-guest in Editor/Dev only
#endif
            await Profile.LoadProfileAsync();
        }

        public async Task<bool> LinkGuestToGoogleAsync()
        {
            var session = await Auth.LinkGuestToGoogleAsync();
            if (session == null) return false;
            await Profile.LoadProfileAsync();
            return true;
        }

        // ------------------------------------------------------------------ //
        //  Helpers
        // ------------------------------------------------------------------ //

        private async Task InitAsGuest()
        {
            Auth    = new AuthService("", "");
            Profile = new ProfileService(Auth);
            await Auth.SignInAsGuestAsync();
            await Profile.LoadProfileAsync();
            IsReady = true;
            EventBus.Publish(new AuthReadyEvent(Auth.CurrentSession));
        }
    }
}
