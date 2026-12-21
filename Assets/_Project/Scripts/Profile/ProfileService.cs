using System;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using ChessRealms.Auth;
using ChessRealms.Core;
using ChessRealms.Data.Profile;

namespace ChessRealms.Profile
{
    /// <summary>
    /// Loads, caches and updates the player profile from/to Supabase.
    ///
    /// Design:
    /// - On sign-in, loads profile from Supabase and caches to PlayerPrefs JSON.
    /// - If network unavailable, returns the cached profile.
    /// - Guest profiles are local-only (no server sync).
    /// - Username uniqueness is enforced server-side; client shows validation error.
    ///
    /// SETUP: requires Supabase `profiles` table (see Backend/SupabaseSchema/).
    /// </summary>
    public sealed class ProfileService
    {
        // ------------------------------------------------------------------ //
        //  State
        // ------------------------------------------------------------------ //
        public PlayerProfile CurrentProfile { get; private set; }
        public bool          IsLoaded       => CurrentProfile != null;

        private readonly IAuthService _auth;
        private const string CacheKey = "profile_cache_json";

        // ------------------------------------------------------------------ //
        //  Constructor
        // ------------------------------------------------------------------ //
        public ProfileService(IAuthService auth)
        {
            _auth = auth;
        }

        // ------------------------------------------------------------------ //
        //  Load
        // ------------------------------------------------------------------ //

        /// <summary>
        /// Load the profile for the current session.
        /// Returns cached data immediately if available, then fetches from server.
        /// </summary>
        public async Task<PlayerProfile> LoadProfileAsync(CancellationToken ct = default)
        {
            var session = _auth.CurrentSession;
            if (session == null) return null;

            if (session.IsGuest)
            {
                CurrentProfile = BuildGuestProfile(session);
                return CurrentProfile;
            }

            // Try cache first (offline support)
            var cached = LoadCache(session.UserId);
            if (cached != null) CurrentProfile = cached;

            // Then refresh from server
            try
            {
                // TODO: var row = await _supabaseClient
                //     .From<ProfileRow>()
                //     .Where(r => r.UserId == session.UserId)
                //     .Single();
                // CurrentProfile = MapToProfile(row);
                // SaveCache(CurrentProfile);

                await Task.CompletedTask; // stub
                Debug.Log($"[ProfileService] Profile loaded (stub): {session.UserId}");
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[ProfileService] Server fetch failed, using cache: {ex.Message}");
            }

            EventBus.Publish(new ProfileLoadedEvent(CurrentProfile));
            return CurrentProfile;
        }

        // ------------------------------------------------------------------ //
        //  Update
        // ------------------------------------------------------------------ //

        /// <summary>Update display name. Returns error message or null on success.</summary>
        public async Task<string> UpdateDisplayNameAsync(string newName, CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(newName))    return "Name cannot be empty.";
            if (newName.Length < 2)                    return "Name must be at least 2 characters.";
            if (newName.Length > 32)                   return "Name cannot exceed 32 characters.";
            if (!IsValidDisplayName(newName))          return "Name contains invalid characters.";

            try
            {
                // TODO: await _supabaseClient.From<ProfileRow>()
                //     .Where(r => r.UserId == _auth.CurrentSession.UserId)
                //     .Set(r => r.DisplayName, newName)
                //     .Update();

                if (CurrentProfile != null)
                {
                    CurrentProfile.DisplayName = newName;
                    SaveCache(CurrentProfile);
                }

                EventBus.Publish(new ProfileUpdatedEvent(CurrentProfile));
                await Task.CompletedTask;
                return null; // success
            }
            catch (Exception ex)
            {
                return $"Update failed: {ex.Message}";
            }
        }

        /// <summary>Update avatar. Returns error message or null on success.</summary>
        public async Task<string> UpdateAvatarAsync(string avatarLocalId, CancellationToken ct = default)
        {
            if (string.IsNullOrEmpty(avatarLocalId)) return "Invalid avatar ID.";

            try
            {
                // TODO: server update
                if (CurrentProfile != null)
                {
                    CurrentProfile.AvatarLocalId = avatarLocalId;
                    SaveCache(CurrentProfile);
                }

                EventBus.Publish(new ProfileUpdatedEvent(CurrentProfile));
                await Task.CompletedTask;
                return null;
            }
            catch (Exception ex)
            {
                return $"Avatar update failed: {ex.Message}";
            }
        }

        // ------------------------------------------------------------------ //
        //  Local cache
        // ------------------------------------------------------------------ //

        private void SaveCache(PlayerProfile profile)
        {
            var cache = new PlayerProfileCache
            {
                UserId       = profile.UserId,
                Username     = profile.Username,
                DisplayName  = profile.DisplayName,
                AvatarUrl    = profile.AvatarUrl,
                AvatarLocalId = profile.AvatarLocalId,
                IsGuest      = profile.IsGuest,
                CreatedAt    = profile.CreatedAt,
                GamesPlayed  = profile.GamesPlayed,
                GamesWon     = profile.GamesWon,
                GamesLost    = profile.GamesLost,
                GamesDrawn   = profile.GamesDrawn,
                Rating       = profile.Rating,
                RatingPeak   = profile.RatingPeak,
                CachedAt     = DateTime.UtcNow.ToString("o")
            };
            PlayerPrefs.SetString(CacheKey + "_" + profile.UserId,
                JsonUtility.ToJson(cache));
            PlayerPrefs.Save();
        }

        private PlayerProfile LoadCache(string userId)
        {
            var json = PlayerPrefs.GetString(CacheKey + "_" + userId, null);
            if (string.IsNullOrEmpty(json)) return null;
            try
            {
                var cache = JsonUtility.FromJson<PlayerProfileCache>(json);
                return MapCacheToProfile(cache);
            }
            catch { return null; }
        }

        // ------------------------------------------------------------------ //
        //  Helpers
        // ------------------------------------------------------------------ //

        private static PlayerProfile BuildGuestProfile(AuthSession session) =>
            new()
            {
                UserId      = session.UserId,
                Username    = session.DisplayName,
                DisplayName = session.DisplayName,
                IsGuest     = true,
                Rating      = 1200
            };

        private static PlayerProfile MapCacheToProfile(PlayerProfileCache c) =>
            new()
            {
                UserId       = c.UserId,
                Username     = c.Username,
                DisplayName  = c.DisplayName,
                AvatarUrl    = c.AvatarUrl,
                AvatarLocalId = c.AvatarLocalId,
                IsGuest      = c.IsGuest,
                CreatedAt    = c.CreatedAt,
                GamesPlayed  = c.GamesPlayed,
                GamesWon     = c.GamesWon,
                GamesLost    = c.GamesLost,
                GamesDrawn   = c.GamesDrawn,
                Rating       = c.Rating,
                RatingPeak   = c.RatingPeak
            };

        private static bool IsValidDisplayName(string name)
        {
            foreach (char c in name)
                if (!char.IsLetterOrDigit(c) && c != '_' && c != '-' && c != ' ')
                    return false;
            return true;
        }
    }
}
