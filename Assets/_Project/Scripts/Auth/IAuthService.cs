using System.Threading;
using System.Threading.Tasks;

namespace ChessRealms.Auth
{
    /// <summary>
    /// Contract for the authentication service.
    /// Concrete implementation: SupabaseAuthService.
    /// Tests use MockAuthService.
    ///
    /// All methods are async and safe to call from any thread;
    /// they publish auth events on the Unity main thread via UnityMainThreadDispatcher.
    /// </summary>
    public interface IAuthService
    {
        AuthState   CurrentState   { get; }
        AuthSession CurrentSession { get; }
        bool        IsSignedIn     => CurrentState == AuthState.SignedIn;
        bool        IsGuest        => CurrentState == AuthState.Guest;

        // ------------------------------------------------------------------ //
        //  Initialise — call once at app start
        // ------------------------------------------------------------------ //

        /// <summary>
        /// Restore a persisted session if one exists.
        /// Returns the restored session or null.
        /// </summary>
        Task<AuthSession> RestoreSessionAsync(CancellationToken ct = default);

        // ------------------------------------------------------------------ //
        //  Guest play
        // ------------------------------------------------------------------ //

        /// <summary>Start a guest session. Creates a local UUID if none exists.</summary>
        Task<AuthSession> SignInAsGuestAsync(CancellationToken ct = default);

        // ------------------------------------------------------------------ //
        //  Google Sign-In
        // ------------------------------------------------------------------ //

        /// <summary>
        /// Launch the Google Sign-In flow (opens consent screen on Android/Web).
        /// Returns the session on success or null on cancellation/error.
        /// </summary>
        Task<AuthSession> SignInWithGoogleAsync(CancellationToken ct = default);

        // ------------------------------------------------------------------ //
        //  Token management
        // ------------------------------------------------------------------ //

        /// <summary>Silently refresh the access token. Returns false on failure.</summary>
        Task<bool> RefreshTokenAsync(CancellationToken ct = default);

        // ------------------------------------------------------------------ //
        //  Sign out
        // ------------------------------------------------------------------ //

        Task SignOutAsync(CancellationToken ct = default);

        // ------------------------------------------------------------------ //
        //  Guest → Account linking
        // ------------------------------------------------------------------ //

        /// <summary>
        /// Link the current guest session to a Google account without losing progress.
        /// Returns the new full session or null on failure.
        /// </summary>
        Task<AuthSession> LinkGuestToGoogleAsync(CancellationToken ct = default);

        // ------------------------------------------------------------------ //
        //  Account deletion (GDPR / Play Store requirement)
        // ------------------------------------------------------------------ //

        /// <summary>Permanently delete the current user account and all data.</summary>
        Task<bool> DeleteAccountAsync(CancellationToken ct = default);
    }
}
