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
    /// Manages tournament listings, registration and standings.
    ///
    /// Tournament logic (pairing, result recording, advancement) is entirely
    /// server-side. The client only displays data and triggers registration.
    ///
    /// Anti-abuse:
    ///   - Registration validated server-side (minimum rating, one entry per player).
    ///   - Disconnect in tournament is treated as a loss (server-enforced).
    ///   - Prize coins are awarded by the server after final standings are computed.
    /// </summary>
    public sealed class TournamentService
    {
        // ------------------------------------------------------------------ //
        //  State
        // ------------------------------------------------------------------ //
        public List<TournamentDefinition> Tournaments  { get; private set; } = new();
        public TournamentDefinition       ActiveTournament { get; private set; }
        public List<TournamentStanding>   Standings    { get; private set; } = new();

        private readonly IAuthService _auth;

        // ------------------------------------------------------------------ //
        //  Constructor
        // ------------------------------------------------------------------ //
        public TournamentService(IAuthService auth) => _auth = auth;

        // ------------------------------------------------------------------ //
        //  Load tournaments
        // ------------------------------------------------------------------ //

        public async Task<List<TournamentDefinition>> LoadAsync(
            CancellationToken ct = default)
        {
            var session = _auth.CurrentSession;

            try
            {
                // TODO: var rows = await _supabase
                //   .From<TournamentRow>()
                //   .Where(r => r.Status != "Cancelled")
                //   .Order(r => r.StartsAt, Ascending)
                //   .Get();
                // Tournaments = MapRows(rows.Models, session?.UserId);

                await Task.CompletedTask; // stub
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[Tournament] Load failed: {ex.Message}");
            }

            EventBus.Publish(new TournamentsLoadedEvent(Tournaments));
            return Tournaments;
        }

        // ------------------------------------------------------------------ //
        //  Registration
        // ------------------------------------------------------------------ //

        public async Task<bool> RegisterAsync(
            string tournamentId, CancellationToken ct = default)
        {
            var session = _auth.CurrentSession;
            if (session == null || session.IsGuest)
            {
                Debug.LogWarning("[Tournament] Must be signed in to register.");
                return false;
            }

            try
            {
                // TODO: await _supabase.From<TournamentRegistrationRow>().Insert(new {
                //   tournament_id = tournamentId,
                //   player_id     = session.UserId,
                //   registered_at = DateTime.UtcNow.ToIso()
                // });

                await Task.CompletedTask; // stub
                Debug.Log($"[Tournament] Registered for {tournamentId}");
                EventBus.Publish(new TournamentRegisteredEvent(tournamentId));
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[Tournament] Register failed: {ex.Message}");
                return false;
            }
        }

        public async Task<bool> UnregisterAsync(
            string tournamentId, CancellationToken ct = default)
        {
            try
            {
                // TODO: server delete
                await Task.CompletedTask;
                EventBus.Publish(new TournamentUnregisteredEvent(tournamentId));
                return true;
            }
            catch { return false; }
        }

        // ------------------------------------------------------------------ //
        //  Standings
        // ------------------------------------------------------------------ //

        public async Task<List<TournamentStanding>> FetchStandingsAsync(
            string tournamentId, CancellationToken ct = default)
        {
            try
            {
                // TODO: var rows = await _supabase
                //   .From<TournamentStandingRow>()
                //   .Where(r => r.TournamentId == tournamentId)
                //   .Order(r => r.Points, Descending)
                //   .Get();
                // Standings = MapStandings(rows.Models);

                await Task.CompletedTask;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[Tournament] Standings fetch failed: {ex.Message}");
            }

            return Standings;
        }
    }
}
