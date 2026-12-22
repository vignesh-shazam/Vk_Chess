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
    /// Manages player ratings.
    ///
    /// Design rules:
    ///   - Ratings are calculated SERVER-SIDE ONLY via the ELO algorithm.
    ///   - Clients display ratings — they never compute or submit them.
    ///   - Rating changes arrive with the GameOver message from the match service.
    ///   - Disconnect/abandon outcomes are handled server-side (Phase 08).
    ///   - Anti-abuse: rating cannot decrease below 100; max change per game is ±32.
    ///
    /// ELO parameters (server-side, mirrored here for display logic only):
    ///   K-factor: 32 (beginners < 10 games), 24 (10-30 games), 16 (30+ games)
    ///   Floor: 100
    /// </summary>
    public sealed class RatingService
    {
        // ------------------------------------------------------------------ //
        //  State
        // ------------------------------------------------------------------ //
        public RatingSnapshot CurrentRating { get; private set; }
        public List<RatingChange> RecentChanges { get; private set; } = new();

        private readonly IAuthService _auth;

        // ------------------------------------------------------------------ //
        //  Constructor
        // ------------------------------------------------------------------ //
        public RatingService(IAuthService auth) => _auth = auth;

        // ------------------------------------------------------------------ //
        //  Load
        // ------------------------------------------------------------------ //

        public async Task<RatingSnapshot> LoadAsync(CancellationToken ct = default)
        {
            var session = _auth.CurrentSession;
            if (session == null || session.IsGuest)
                return BuildGuestSnapshot();

            try
            {
                // TODO: var row = await _supabase.From<ProfileRow>()
                //   .Select("id,rating,rating_peak,games_played,games_won,games_lost,games_drawn")
                //   .Where(r => r.Id == session.UserId).Single();
                // CurrentRating = MapRow(row);

                await Task.CompletedTask; // stub
                CurrentRating ??= BuildDefaultSnapshot(session.UserId);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[Rating] Load failed: {ex.Message}");
                CurrentRating ??= BuildDefaultSnapshot(session.UserId);
            }

            EventBus.Publish(new RatingLoadedEvent(CurrentRating));
            return CurrentRating;
        }

        // ------------------------------------------------------------------ //
        //  Apply a rating change received from the server
        // ------------------------------------------------------------------ //

        public void ApplyRatingChange(RatingChange change)
        {
            if (CurrentRating == null) return;

            CurrentRating.Rating      = change.After;
            CurrentRating.RatingPeak  = Math.Max(CurrentRating.RatingPeak, change.After);
            CurrentRating.GamesPlayed++;

            switch (change.Result)
            {
                case "Win":  CurrentRating.GamesWon++;   break;
                case "Loss": CurrentRating.GamesLost++;  break;
                case "Draw": CurrentRating.GamesDrawn++; break;
            }

            RecentChanges.Insert(0, change);
            if (RecentChanges.Count > 20) RecentChanges.RemoveAt(RecentChanges.Count - 1);

            EventBus.Publish(new RatingChangedEvent(change));
        }

        // ------------------------------------------------------------------ //
        //  ELO helpers (display only — server is authoritative)
        // ------------------------------------------------------------------ //

        /// <summary>
        /// Estimate the expected score for a player against an opponent.
        /// Used for UI "expected win %" display only.
        /// </summary>
        public static double ExpectedScore(int playerRating, int opponentRating)
        {
            return 1.0 / (1.0 + Math.Pow(10, (opponentRating - playerRating) / 400.0));
        }

        /// <summary>Display-only K-factor estimate based on games played.</summary>
        public static int GetKFactor(int gamesPlayed) =>
            gamesPlayed < 10  ? 32 :
            gamesPlayed < 30  ? 24 : 16;

        /// <summary>Estimate the rating change for a hypothetical result (display only).</summary>
        public static int EstimateRatingChange(
            int playerRating, int opponentRating, int gamesPlayed, string result)
        {
            double expected = ExpectedScore(playerRating, opponentRating);
            double actual   = result == "Win" ? 1.0 : result == "Draw" ? 0.5 : 0.0;
            int    k        = GetKFactor(gamesPlayed);
            int    change   = (int)Math.Round(k * (actual - expected));
            // Floor at 100
            return Math.Max(change, -(playerRating - 100));
        }

        // ------------------------------------------------------------------ //
        //  Helpers
        // ------------------------------------------------------------------ //

        private static RatingSnapshot BuildDefaultSnapshot(string playerId) =>
            new() { PlayerId = playerId, Rating = 1200, RatingPeak = 1200 };

        private static RatingSnapshot BuildGuestSnapshot() =>
            new() { PlayerId = "guest", Rating = 1200, RatingPeak = 1200 };
    }
}
