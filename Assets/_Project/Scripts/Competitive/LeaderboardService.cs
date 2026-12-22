using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using ChessRealms.Auth;
using ChessRealms.Core;
using ChessRealms.Data.Competitive;

namespace ChessRealms.Competitive
{
    /// <summary>
    /// Fetches and caches leaderboard pages from Supabase.
    ///
    /// Design rules:
    ///   - Leaderboard data is read-only on the client.
    ///   - Rankings are calculated server-side by ordered query on profiles.rating.
    ///   - Leaderboard is cached locally (5-minute TTL) to avoid hammering the DB.
    ///   - Friends leaderboard requires the Social system (Phase 15) for friend IDs.
    /// </summary>
    public sealed class LeaderboardService
    {
        // ------------------------------------------------------------------ //
        //  State
        // ------------------------------------------------------------------ //
        public LeaderboardPage CurrentPage { get; private set; }

        private readonly IAuthService _auth;
        private const int PageSize       = 50;
        private const int CacheTtlSecs   = 300; // 5 minutes

        // ------------------------------------------------------------------ //
        //  Constructor
        // ------------------------------------------------------------------ //
        public LeaderboardService(IAuthService auth) => _auth = auth;

        // ------------------------------------------------------------------ //
        //  Fetch
        // ------------------------------------------------------------------ //

        public async Task<LeaderboardPage> FetchPageAsync(
            LeaderboardScope scope = LeaderboardScope.Global,
            int pageIndex          = 0,
            CancellationToken ct   = default)
        {
            // Check cache
            var cached = LoadCache(scope, pageIndex);
            if (cached != null) return cached;

            try
            {
                // TODO: var rows = await _supabase
                //   .From<ProfileRow>()
                //   .Select("id,username,avatar_url,rating,games_played,games_won")
                //   .Order(r => r.Rating, Descending)
                //   .Range(pageIndex * PageSize, (pageIndex + 1) * PageSize - 1)
                //   .Get();
                // CurrentPage = MapRows(rows.Models, scope, pageIndex);
                // SaveCache(CurrentPage);

                await Task.CompletedTask; // stub
                CurrentPage = BuildStubPage(scope, pageIndex);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[Leaderboard] Fetch failed: {ex.Message}");
                CurrentPage = BuildStubPage(scope, pageIndex);
            }

            EventBus.Publish(new LeaderboardFetchedEvent(CurrentPage));
            return CurrentPage;
        }

        /// <summary>Fetch the local player's rank without loading the full page.</summary>
        public async Task<int> GetLocalPlayerRankAsync(CancellationToken ct = default)
        {
            var session = _auth.CurrentSession;
            if (session == null || session.IsGuest) return -1;

            try
            {
                // TODO: select count(*)+1 from profiles where rating > (
                //   select rating from profiles where id = session.UserId)
                await Task.CompletedTask;
                return -1; // stub
            }
            catch { return -1; }
        }

        // ------------------------------------------------------------------ //
        //  Cache (PlayerPrefs JSON, keyed by scope+page)
        // ------------------------------------------------------------------ //

        private void SaveCache(LeaderboardPage page)
        {
            page.FetchedAt = DateTime.UtcNow.ToString("o");
            PlayerPrefs.SetString(
                $"lb_{page.Scope}_{page.PageIndex}",
                UnityEngine.JsonUtility.ToJson(page));
            PlayerPrefs.Save();
        }

        private LeaderboardPage LoadCache(LeaderboardScope scope, int pageIndex)
        {
            var json = PlayerPrefs.GetString($"lb_{scope}_{pageIndex}", null);
            if (string.IsNullOrEmpty(json)) return null;
            try
            {
                var page = UnityEngine.JsonUtility.FromJson<LeaderboardPage>(json);
                if (page == null) return null;
                if (!DateTime.TryParse(page.FetchedAt, out var fetched)) return null;
                if ((DateTime.UtcNow - fetched).TotalSeconds > CacheTtlSecs) return null;
                return page;
            }
            catch { return null; }
        }

        private static LeaderboardPage BuildStubPage(LeaderboardScope scope, int pageIndex) =>
            new()
            {
                Scope      = scope,
                PageIndex  = pageIndex,
                TotalCount = 0,
                Entries    = new List<LeaderboardEntry>(),
                FetchedAt  = DateTime.UtcNow.ToString("o")
            };
    }
}
