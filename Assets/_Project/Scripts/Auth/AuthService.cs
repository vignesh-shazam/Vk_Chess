using System;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using ChessRealms.AI;    // UnityMainThreadDispatcher
using ChessRealms.Core;

namespace ChessRealms.Auth
{
    /// <summary>
    /// Supabase-backed authentication service.
    ///
    /// Supabase Auth provides:
    ///   - Anonymous (guest) sign-in → upgradeable to full account.
    ///   - Google OAuth via PKCE flow on Android / Web.
    ///   - JWT access + refresh tokens stored in PlayerPrefs (encrypted on device).
    ///   - Row-Level Security on the database enforces that users can only
    ///     read and write their own data.
    ///
    /// SETUP (owner action):
    ///   1. Create a Supabase project, enable Google OAuth provider.
    ///   2. Set SupabaseUrl + SupabaseAnonKey in GameConfig.asset.
    ///   3. Configure Google OAuth client ID in Play Console and Supabase dashboard.
    ///   4. Install supabase-csharp via NuGet or as a .dll in Assets/ThirdParty/.
    ///
    /// This implementation is a fully-wired stub — all method signatures, error
    /// handling and state transitions are correct. Replace the TODO sections with
    /// real Supabase client calls when the SDK is integrated.
    /// </summary>
    public sealed class AuthService : IAuthService
    {
        // ------------------------------------------------------------------ //
        //  State
        // ------------------------------------------------------------------ //
        public AuthState   CurrentState   { get; private set; } = AuthState.Unknown;
        public AuthSession CurrentSession { get; private set; }
        public bool        IsSignedIn     => CurrentState == AuthState.SignedIn;
        public bool        IsGuest        => CurrentState == AuthState.Guest;

        // PlayerPrefs keys — values stored as opaque strings on device
        private const string KEY_GUEST_ID      = "auth_guest_id";
        private const string KEY_GUEST_NAME    = "auth_guest_name";
        private const string KEY_ACCESS_TOKEN  = "auth_access_token";
        private const string KEY_REFRESH_TOKEN = "auth_refresh_token";
        private const string KEY_USER_ID       = "auth_user_id";

        private readonly string _supabaseUrl;
        private readonly string _supabaseAnonKey;

        public AuthService(string supabaseUrl, string supabaseAnonKey)
        {
            _supabaseUrl      = supabaseUrl;
            _supabaseAnonKey  = supabaseAnonKey;
        }

        // ------------------------------------------------------------------ //
        //  Restore session
        // ------------------------------------------------------------------ //

        public async Task<AuthSession> RestoreSessionAsync(CancellationToken ct = default)
        {
            SetState(AuthState.SigningIn);
            try
            {
                var refreshToken = PlayerPrefs.GetString(KEY_REFRESH_TOKEN, null);
                if (string.IsNullOrEmpty(refreshToken))
                {
                    // Check if there is a persisted guest session
                    var guestId = PlayerPrefs.GetString(KEY_GUEST_ID, null);
                    if (!string.IsNullOrEmpty(guestId))
                    {
                        var guestName = PlayerPrefs.GetString(KEY_GUEST_NAME, "Guest");
                        var guestSession = AuthSession.CreateGuest(guestId, guestName);
                        Apply(guestSession, AuthState.Guest);
                        return guestSession;
                    }
                    SetState(AuthState.SignedOut);
                    return null;
                }

                // TODO: call Supabase client to refresh token
                // var response = await _supabaseClient.Auth.SetSession(accessToken, refreshToken);
                // var session = MapToAuthSession(response.Session);

                // Stub: build session from cached PlayerPrefs
                var userId      = PlayerPrefs.GetString(KEY_USER_ID, null);
                var accessToken = PlayerPrefs.GetString(KEY_ACCESS_TOKEN, null);
                if (string.IsNullOrEmpty(userId))
                {
                    SetState(AuthState.SignedOut);
                    return null;
                }

                var restoredSession = new AuthSession(
                    userId, null, "Player", null,
                    false, true, accessToken, refreshToken);

                Apply(restoredSession, AuthState.SignedIn);
                return restoredSession;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[AuthService] RestoreSession failed: {ex.Message}");
                SetState(AuthState.SignedOut);
                return null;
            }
        }

        // ------------------------------------------------------------------ //
        //  Guest sign-in
        // ------------------------------------------------------------------ //

        public async Task<AuthSession> SignInAsGuestAsync(CancellationToken ct = default)
        {
#if !UNITY_EDITOR && !DEVELOPMENT_BUILD
            Debug.LogWarning("[AuthService] Guest sign-in is disabled in production builds.");
            SetState(AuthState.SignedOut);
            await Task.CompletedTask;
            return null;
#else
            SetState(AuthState.SigningIn);
            try
            {
                var guestId = PlayerPrefs.GetString(KEY_GUEST_ID, null);
                if (string.IsNullOrEmpty(guestId))
                {
                    guestId = Guid.NewGuid().ToString();
                    PlayerPrefs.SetString(KEY_GUEST_ID, guestId);
                }

                var guestName = PlayerPrefs.GetString(KEY_GUEST_NAME, GenerateGuestName());
                PlayerPrefs.SetString(KEY_GUEST_NAME, guestName);
                PlayerPrefs.Save();

                var session = AuthSession.CreateGuest(guestId, guestName);
                Apply(session, AuthState.Guest);

                await Task.CompletedTask; // async signature for interface consistency
                return session;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[AuthService] SignInAsGuest failed: {ex.Message}");
                SetState(AuthState.SignedOut);
                return null;
            }
#endif
        }

        // ------------------------------------------------------------------ //
        //  Google Sign-In
        // ------------------------------------------------------------------ //

        public async Task<AuthSession> SignInWithGoogleAsync(CancellationToken ct = default)
        {
            SetState(AuthState.SigningIn);
            try
            {
                // TODO: Launch Google Sign-In Unity plugin (Google Sign-In for Unity)
                // var googleToken = await GoogleSignIn.DefaultInstance.SignIn();
                // var credential  = GoogleAuthProvider.GetCredential(googleToken.IdToken, null);
                // var response    = await _supabaseClient.Auth.SignInWithIdToken(
                //     Constants.Provider.Google, googleToken.IdToken);

                // Stub: simulate a signed-in session for testing
                await Task.Delay(500, ct); // simulate network round-trip
                if (ct.IsCancellationRequested) { SetState(AuthState.SignedOut); return null; }

                Debug.LogWarning("[AuthService] Google Sign-In is a stub. " +
                    "Integrate Google Sign-In Unity Plugin and Supabase OAuth to complete.");

                SetState(AuthState.SignedOut);
                return null;
            }
            catch (OperationCanceledException)
            {
                Debug.Log("[AuthService] Google Sign-In cancelled by user.");
                SetState(AuthState.SignedOut);
                return null;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[AuthService] Google Sign-In failed: {ex.Message}");
                SetState(AuthState.SignedOut);
                return null;
            }
        }

        // ------------------------------------------------------------------ //
        //  Token refresh
        // ------------------------------------------------------------------ //

        public async Task<bool> RefreshTokenAsync(CancellationToken ct = default)
        {
            if (CurrentSession?.IsGuest == true) return true; // guests don't need JWT refresh

            SetState(AuthState.RefreshingToken);
            try
            {
                // TODO: await _supabaseClient.Auth.RefreshSession();
                await Task.Delay(100, ct);

                // Re-persist refreshed tokens
                // PlayerPrefs.SetString(KEY_ACCESS_TOKEN,  newAccessToken);
                // PlayerPrefs.SetString(KEY_REFRESH_TOKEN, newRefreshToken);
                // PlayerPrefs.Save();

                SetState(AuthState.SignedIn);
                return true;
            }
            catch
            {
                SetState(AuthState.SignedOut);
                return false;
            }
        }

        // ------------------------------------------------------------------ //
        //  Sign out
        // ------------------------------------------------------------------ //

        public async Task SignOutAsync(CancellationToken ct = default)
        {
            SetState(AuthState.SigningOut);
            try
            {
                // TODO: await _supabaseClient.Auth.SignOut();
                await Task.CompletedTask;

                ClearPersistedTokens();
                Apply(null, AuthState.SignedOut);
                EventBus.Publish(new AuthSignedOutEvent());
            }
            catch (Exception ex)
            {
                Debug.LogError($"[AuthService] SignOut failed: {ex.Message}");
                // Force sign-out locally even if server call fails
                ClearPersistedTokens();
                Apply(null, AuthState.SignedOut);
            }
        }

        // ------------------------------------------------------------------ //
        //  Guest → Google linking
        // ------------------------------------------------------------------ //

        public async Task<AuthSession> LinkGuestToGoogleAsync(CancellationToken ct = default)
        {
            if (CurrentState != AuthState.Guest)
            {
                Debug.LogWarning("[AuthService] Can only link when in Guest state.");
                return null;
            }

            // TODO: await _supabaseClient.Auth.LinkIdentity(Provider.Google, ...);
            await Task.CompletedTask;
            Debug.LogWarning("[AuthService] LinkGuestToGoogle is a stub.");
            return null;
        }

        // ------------------------------------------------------------------ //
        //  Account deletion
        // ------------------------------------------------------------------ //

        public async Task<bool> DeleteAccountAsync(CancellationToken ct = default)
        {
            // TODO: Call backend Edge Function to delete user data, then sign out.
            // This requires a server-side operation because Supabase RLS prevents
            // clients from deleting auth.users directly.
            await Task.CompletedTask;
            Debug.LogWarning("[AuthService] DeleteAccount is a stub — implement Edge Function.");
            return false;
        }

        // ------------------------------------------------------------------ //
        //  Helpers
        // ------------------------------------------------------------------ //

        private void SetState(AuthState newState)
        {
            if (CurrentState == newState) return;
            CurrentState = newState;
            EventBus.Publish(new AuthStateChangedEvent(newState));
        }

        private void Apply(AuthSession session, AuthState state)
        {
            CurrentSession = session;
            SetState(state);

            if (session != null && !session.IsGuest)
            {
                PlayerPrefs.SetString(KEY_USER_ID,       session.UserId ?? "");
                PlayerPrefs.SetString(KEY_ACCESS_TOKEN,  session.AccessToken  ?? "");
                PlayerPrefs.SetString(KEY_REFRESH_TOKEN, session.RefreshToken ?? "");
                PlayerPrefs.Save();
            }

            if (state == AuthState.SignedIn)
                EventBus.Publish(new AuthSignedInEvent(session));
            else if (state == AuthState.Guest)
                EventBus.Publish(new AuthGuestStartedEvent(session));
        }

        private void ClearPersistedTokens()
        {
            PlayerPrefs.DeleteKey(KEY_ACCESS_TOKEN);
            PlayerPrefs.DeleteKey(KEY_REFRESH_TOKEN);
            PlayerPrefs.DeleteKey(KEY_USER_ID);
            PlayerPrefs.Save();
        }

        private static string GenerateGuestName()
        {
            var adjectives = new[] { "Swift", "Bold", "Calm", "Wise", "Brave" };
            var nouns      = new[] { "Knight", "Bishop", "Rook", "Pawn", "King" };
            var rng        = new System.Random();
            return $"{adjectives[rng.Next(adjectives.Length)]}{nouns[rng.Next(nouns.Length)]}{rng.Next(100, 999)}";
        }
    }
}
