namespace ChessRealms.Auth
{
    /// <summary>
    /// All possible authentication states the app can be in.
    /// Transitions are driven by AuthService.
    /// </summary>
    public enum AuthState
    {
        /// <summary>Not yet determined — app is starting up.</summary>
        Unknown,

        /// <summary>No session exists. Show sign-in / guest screen.</summary>
        SignedOut,

        /// <summary>Playing as a guest (no account). Limited features.</summary>
        Guest,

        /// <summary>Signed in with a full account (Google or email).</summary>
        SignedIn,

        /// <summary>Sign-in is in progress.</summary>
        SigningIn,

        /// <summary>Sign-out is in progress.</summary>
        SigningOut,

        /// <summary>Token refresh in progress (transparent to player).</summary>
        RefreshingToken
    }

    /// <summary>
    /// Snapshot of the authenticated session.
    /// Null fields indicate absence (e.g. guest has no email or avatar URL).
    /// </summary>
    public sealed class AuthSession
    {
        public string UserId        { get; }   // Supabase UUID
        public string Email         { get; }   // null for guest
        public string DisplayName   { get; }
        public string AvatarUrl     { get; }   // null until profile set
        public bool   IsGuest       { get; }
        public bool   IsEmailVerified { get; }
        public string AccessToken   { get; }
        public string RefreshToken  { get; }

        public AuthSession(
            string userId, string email, string displayName,
            string avatarUrl, bool isGuest, bool isEmailVerified,
            string accessToken, string refreshToken)
        {
            UserId          = userId;
            Email           = email;
            DisplayName     = displayName;
            AvatarUrl       = avatarUrl;
            IsGuest         = isGuest;
            IsEmailVerified = isEmailVerified;
            AccessToken     = accessToken;
            RefreshToken    = refreshToken;
        }

        /// <summary>Create a guest session with a local-only UUID.</summary>
        public static AuthSession CreateGuest(string guestId, string guestName) =>
            new(guestId, null, guestName, null, true, false, null, null);

        public override string ToString() =>
            IsGuest ? $"Guest({DisplayName})" : $"User({UserId}, {Email})";
    }
}
