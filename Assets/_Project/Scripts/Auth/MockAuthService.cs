using System;
using System.Threading;
using System.Threading.Tasks;

namespace ChessRealms.Auth
{
    /// <summary>
    /// In-memory mock of IAuthService for unit tests.
    /// Does not touch PlayerPrefs, network or Unity API.
    /// </summary>
    public sealed class MockAuthService : IAuthService
    {
        public AuthState   CurrentState   { get; private set; } = AuthState.SignedOut;
        public AuthSession CurrentSession { get; private set; }
        public bool        IsSignedIn     => CurrentState == AuthState.SignedIn;
        public bool        IsGuest        => CurrentState == AuthState.Guest;

        // Configurable test outcomes
        public bool  ShouldGoogleSignInSucceed { get; set; } = true;
        public bool  ShouldRefreshSucceed      { get; set; } = true;
        public string ForcedUserId             { get; set; } = "test-user-id";
        public string ForcedGuestId            { get; set; } = "test-guest-id";

        public Task<AuthSession> RestoreSessionAsync(CancellationToken ct = default)
        {
            CurrentState = AuthState.SignedOut;
            return Task.FromResult<AuthSession>(null);
        }

        public Task<AuthSession> SignInAsGuestAsync(CancellationToken ct = default)
        {
            CurrentSession = AuthSession.CreateGuest(ForcedGuestId, "TestGuest");
            CurrentState   = AuthState.Guest;
            return Task.FromResult(CurrentSession);
        }

        public Task<AuthSession> SignInWithGoogleAsync(CancellationToken ct = default)
        {
            if (!ShouldGoogleSignInSucceed)
            {
                CurrentState = AuthState.SignedOut;
                return Task.FromResult<AuthSession>(null);
            }
            CurrentSession = new AuthSession(
                ForcedUserId, "test@example.com", "Test User",
                null, false, true,
                "fake-access-token", "fake-refresh-token");
            CurrentState = AuthState.SignedIn;
            return Task.FromResult(CurrentSession);
        }

        public Task<bool> RefreshTokenAsync(CancellationToken ct = default) =>
            Task.FromResult(ShouldRefreshSucceed);

        public Task SignOutAsync(CancellationToken ct = default)
        {
            CurrentSession = null;
            CurrentState   = AuthState.SignedOut;
            return Task.CompletedTask;
        }

        public Task<AuthSession> LinkGuestToGoogleAsync(CancellationToken ct = default)
        {
            if (CurrentState != AuthState.Guest) return Task.FromResult<AuthSession>(null);
            CurrentSession = new AuthSession(
                ForcedUserId, "linked@example.com", "LinkedUser",
                null, false, true, "access", "refresh");
            CurrentState = AuthState.SignedIn;
            return Task.FromResult(CurrentSession);
        }

        public Task<bool> DeleteAccountAsync(CancellationToken ct = default)
        {
            CurrentSession = null;
            CurrentState   = AuthState.SignedOut;
            return Task.FromResult(true);
        }
    }
}
