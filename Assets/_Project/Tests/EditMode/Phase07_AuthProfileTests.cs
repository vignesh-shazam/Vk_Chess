using System.Threading.Tasks;
using NUnit.Framework;
using ChessRealms.Auth;
using ChessRealms.Data.Profile;
using ChessRealms.Profile;

namespace ChessRealms.Tests
{
    /// <summary>
    /// Phase 07 — Authentication and Player Profile acceptance tests.
    /// All run in Edit Mode using MockAuthService (no network, no Unity scene).
    /// </summary>
    public class Phase07_AuthProfileTests
    {
        // ================================================================== //
        //  AuthState / AuthSession
        // ================================================================== //

        [Test]
        public void AuthSession_Guest_IsGuestTrue()
        {
            var session = AuthSession.CreateGuest("guest-id", "GuestUser");
            Assert.IsTrue(session.IsGuest);
            Assert.AreEqual("guest-id",  session.UserId);
            Assert.AreEqual("GuestUser", session.DisplayName);
            Assert.IsNull(session.Email);
            Assert.IsNull(session.AccessToken);
        }

        [Test]
        public void AuthSession_FullUser_IsGuestFalse()
        {
            var session = new AuthSession(
                "uid-123", "user@example.com", "Player One",
                null, false, true, "access", "refresh");
            Assert.IsFalse(session.IsGuest);
            Assert.AreEqual("uid-123",         session.UserId);
            Assert.AreEqual("user@example.com",session.Email);
            Assert.IsTrue(session.IsEmailVerified);
        }

        [Test]
        public void AuthSession_ToString_IncludesIdentifier()
        {
            var guest = AuthSession.CreateGuest("g1", "GuestName");
            Assert.IsTrue(guest.ToString().Contains("Guest"));

            var user = new AuthSession("u1", "u@e.com", "Name", null, false, true, "a", "r");
            Assert.IsTrue(user.ToString().Contains("u1"));
        }

        // ================================================================== //
        //  MockAuthService — guest flow
        // ================================================================== //

        [Test]
        public async Task MockAuth_SignInAsGuest_SetsGuestState()
        {
            var mock    = new MockAuthService();
            var session = await mock.SignInAsGuestAsync();

            Assert.IsNotNull(session);
            Assert.IsTrue(session.IsGuest);
            Assert.AreEqual(AuthState.Guest, mock.CurrentState);
            Assert.AreEqual(session, mock.CurrentSession);
        }

        [Test]
        public async Task MockAuth_RestoreSession_ReturnsNullInitially()
        {
            var mock    = new MockAuthService();
            var session = await mock.RestoreSessionAsync();

            Assert.IsNull(session);
            Assert.AreEqual(AuthState.SignedOut, mock.CurrentState);
        }

        // ================================================================== //
        //  MockAuthService — Google sign-in
        // ================================================================== //

        [Test]
        public async Task MockAuth_GoogleSignIn_Success_SetsSignedInState()
        {
            var mock = new MockAuthService { ShouldGoogleSignInSucceed = true };
            var session = await mock.SignInWithGoogleAsync();

            Assert.IsNotNull(session);
            Assert.IsFalse(session.IsGuest);
            Assert.AreEqual(AuthState.SignedIn, mock.CurrentState);
            Assert.AreEqual("test-user-id", session.UserId);
        }

        [Test]
        public async Task MockAuth_GoogleSignIn_Failure_ReturnsNull()
        {
            var mock = new MockAuthService { ShouldGoogleSignInSucceed = false };
            var session = await mock.SignInWithGoogleAsync();

            Assert.IsNull(session);
            Assert.AreEqual(AuthState.SignedOut, mock.CurrentState);
        }

        // ================================================================== //
        //  MockAuthService — sign-out
        // ================================================================== //

        [Test]
        public async Task MockAuth_SignOut_ClearsSession()
        {
            var mock = new MockAuthService();
            await mock.SignInWithGoogleAsync();
            Assert.AreEqual(AuthState.SignedIn, mock.CurrentState);

            await mock.SignOutAsync();
            Assert.IsNull(mock.CurrentSession);
            Assert.AreEqual(AuthState.SignedOut, mock.CurrentState);
        }

        // ================================================================== //
        //  MockAuthService — guest linking
        // ================================================================== //

        [Test]
        public async Task MockAuth_LinkGuestToGoogle_UpgradesSession()
        {
            var mock = new MockAuthService();
            await mock.SignInAsGuestAsync();
            Assert.IsTrue(mock.IsGuest);

            var linked = await mock.LinkGuestToGoogleAsync();
            Assert.IsNotNull(linked);
            Assert.IsFalse(linked.IsGuest);
            Assert.AreEqual(AuthState.SignedIn, mock.CurrentState);
        }

        [Test]
        public async Task MockAuth_LinkGuest_WhenNotGuest_ReturnsNull()
        {
            var mock = new MockAuthService();
            // Not in guest state
            var result = await mock.LinkGuestToGoogleAsync();
            Assert.IsNull(result);
        }

        // ================================================================== //
        //  MockAuthService — token refresh
        // ================================================================== //

        [Test]
        public async Task MockAuth_RefreshToken_Success_ReturnsTrue()
        {
            var mock = new MockAuthService { ShouldRefreshSucceed = true };
            Assert.IsTrue(await mock.RefreshTokenAsync());
        }

        [Test]
        public async Task MockAuth_RefreshToken_Failure_ReturnsFalse()
        {
            var mock = new MockAuthService { ShouldRefreshSucceed = false };
            Assert.IsFalse(await mock.RefreshTokenAsync());
        }

        // ================================================================== //
        //  MockAuthService — delete account
        // ================================================================== //

        [Test]
        public async Task MockAuth_DeleteAccount_ClearsSession()
        {
            var mock = new MockAuthService();
            await mock.SignInWithGoogleAsync();
            var deleted = await mock.DeleteAccountAsync();

            Assert.IsTrue(deleted);
            Assert.IsNull(mock.CurrentSession);
            Assert.AreEqual(AuthState.SignedOut, mock.CurrentState);
        }

        // ================================================================== //
        //  IAuthService interface
        // ================================================================== //

        [Test]
        public void IAuthService_IsSignedIn_DefaultInterface_UsesCurrentState()
        {
            IAuthService auth = new MockAuthService();
            Assert.IsFalse(auth.IsSignedIn);
            Assert.IsFalse(auth.IsGuest);
        }

        // ================================================================== //
        //  PlayerProfile
        // ================================================================== //

        [Test]
        public void PlayerProfile_WinRate_ZeroWhenNoGames()
        {
            var p = new PlayerProfile { GamesPlayed = 0, GamesWon = 0 };
            Assert.AreEqual(0f, p.WinRate);
            Assert.AreEqual("—", p.WinRateDisplay);
        }

        [Test]
        public void PlayerProfile_WinRate_CalculatesCorrectly()
        {
            var p = new PlayerProfile { GamesPlayed = 10, GamesWon = 7 };
            Assert.That(p.WinRate, Is.EqualTo(0.7f).Within(0.001f));
            Assert.AreEqual("70.0%", p.WinRateDisplay);
        }

        [Test]
        public void PlayerProfile_ToString_ContainsDisplayName()
        {
            var p = new PlayerProfile
            {
                DisplayName = "SwiftKnight",
                Username    = "swiftknight42",
                Rating      = 1350
            };
            Assert.IsTrue(p.ToString().Contains("SwiftKnight"));
            Assert.IsTrue(p.ToString().Contains("1350"));
        }

        // ================================================================== //
        //  ProfileService with MockAuthService
        // ================================================================== //

        [Test]
        public async Task ProfileService_LoadGuestProfile_ReturnsGuestProfile()
        {
            var mock    = new MockAuthService();
            await mock.SignInAsGuestAsync();

            var svc     = new ProfileService(mock);
            var profile = await svc.LoadProfileAsync();

            Assert.IsNotNull(profile);
            Assert.IsTrue(profile.IsGuest);
            Assert.AreEqual(mock.CurrentSession.UserId, profile.UserId);
        }

        [Test]
        public async Task ProfileService_LoadBeforeSignIn_ReturnsNull()
        {
            var mock    = new MockAuthService(); // SignedOut
            var svc     = new ProfileService(mock);
            var profile = await svc.LoadProfileAsync();
            Assert.IsNull(profile);
        }

        [Test]
        public async Task ProfileService_UpdateDisplayName_EmptyName_ReturnsError()
        {
            var mock = new MockAuthService();
            await mock.SignInAsGuestAsync();
            var svc  = new ProfileService(mock);
            await svc.LoadProfileAsync();

            var error = await svc.UpdateDisplayNameAsync("");
            Assert.IsNotNull(error, "Should return error for empty name");
        }

        [Test]
        public async Task ProfileService_UpdateDisplayName_TooShort_ReturnsError()
        {
            var mock = new MockAuthService();
            await mock.SignInAsGuestAsync();
            var svc  = new ProfileService(mock);
            await svc.LoadProfileAsync();

            var error = await svc.UpdateDisplayNameAsync("A");
            Assert.IsNotNull(error, "Single char should be rejected");
        }

        [Test]
        public async Task ProfileService_UpdateDisplayName_TooLong_ReturnsError()
        {
            var mock = new MockAuthService();
            await mock.SignInAsGuestAsync();
            var svc  = new ProfileService(mock);
            await svc.LoadProfileAsync();

            var error = await svc.UpdateDisplayNameAsync(new string('A', 33));
            Assert.IsNotNull(error, "33-char name should be rejected");
        }

        [Test]
        public async Task ProfileService_UpdateDisplayName_ValidName_ReturnsNull()
        {
            var mock = new MockAuthService();
            await mock.SignInAsGuestAsync();
            var svc  = new ProfileService(mock);
            await svc.LoadProfileAsync();

            var error = await svc.UpdateDisplayNameAsync("SwiftKnight");
            Assert.IsNull(error, "Valid name should return null error");
        }

        // ================================================================== //
        //  PlayerProfileCache round-trip
        // ================================================================== //

        [Test]
        public void PlayerProfileCache_JsonRoundTrip_PreservesFields()
        {
            var cache = new PlayerProfileCache
            {
                UserId      = "uid-99",
                Username    = "boldpawn42",
                DisplayName = "BoldPawn",
                Rating      = 1500,
                GamesPlayed = 20,
                GamesWon    = 12,
                CachedAt    = "2026-12-21T00:00:00Z"
            };

            var json     = UnityEngine.JsonUtility.ToJson(cache);
            var restored = UnityEngine.JsonUtility.FromJson<PlayerProfileCache>(json);

            Assert.AreEqual(cache.UserId,      restored.UserId);
            Assert.AreEqual(cache.Username,    restored.Username);
            Assert.AreEqual(cache.Rating,      restored.Rating);
            Assert.AreEqual(cache.GamesPlayed, restored.GamesPlayed);
            Assert.AreEqual(cache.CachedAt,    restored.CachedAt);
        }
    }
}
