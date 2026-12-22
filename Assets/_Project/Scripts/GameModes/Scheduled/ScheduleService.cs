using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using ChessRealms.Auth;
using ChessRealms.Core;
using ChessRealms.Data.Schedule;

namespace ChessRealms.GameModes.Scheduled
{
    /// <summary>
    /// Manages the scheduled-match invitation lifecycle.
    ///
    /// All times are stored and transmitted in UTC.
    /// The UI layer converts to/from the device's local timezone for display.
    ///
    /// Design rules:
    ///   - Basic scheduling (create, accept, decline) is NEVER paywalled.
    ///   - Optional rewarded ads may grant bonus scheduling tokens in Phase 12.
    ///   - Reminders are delivered via FCM (Phase 10 stubs the notification call).
    ///   - Server timestamps are authoritative — client clocks are display only.
    ///
    /// SETUP: requires Supabase `scheduled_invites` table (see 004_scheduled_invites.sql).
    /// </summary>
    public sealed class ScheduleService
    {
        // ------------------------------------------------------------------ //
        //  State
        // ------------------------------------------------------------------ //
        public List<ScheduledMatchInvite> UpcomingInvites { get; private set; } = new();
        public bool IsLoaded { get; private set; }

        private readonly IAuthService _auth;

        // ------------------------------------------------------------------ //
        //  Constructor
        // ------------------------------------------------------------------ //
        public ScheduleService(IAuthService auth) => _auth = auth;

        // ------------------------------------------------------------------ //
        //  Load upcoming invites
        // ------------------------------------------------------------------ //

        /// <summary>
        /// Fetch all active invites for the current player.
        /// Returns accepted + pending invites in ascending scheduled-time order.
        /// </summary>
        public async Task<List<ScheduledMatchInvite>> LoadUpcomingAsync(
            CancellationToken ct = default)
        {
            if (_auth.CurrentSession == null) return new List<ScheduledMatchInvite>();

            try
            {
                // TODO: var rows = await _supabase
                //   .From<ScheduledInviteRow>()
                //   .Where(r => (r.HostPlayerId == userId || r.GuestPlayerId == userId)
                //             && (r.Status == "Pending" || r.Status == "Accepted"))
                //   .Order(r => r.ScheduledAtUtc, Ascending)
                //   .Get();
                // UpcomingInvites = rows.Models.Select(MapRow).ToList();

                await Task.CompletedTask; // stub
                IsLoaded = true;
                EventBus.Publish(new ScheduleLoadedEvent(UpcomingInvites));
                return UpcomingInvites;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[ScheduleService] LoadUpcoming failed: {ex.Message}");
                return UpcomingInvites;
            }
        }

        // ------------------------------------------------------------------ //
        //  Create invite
        // ------------------------------------------------------------------ //

        /// <summary>
        /// Create a new scheduled match invitation.
        /// Returns the created invite or null on failure.
        /// Basic scheduling never requires ad viewing.
        /// </summary>
        public async Task<ScheduledMatchInvite> CreateInviteAsync(
            CreateInviteRequest request, CancellationToken ct = default)
        {
            var session = _auth.CurrentSession;
            if (session == null) return null;

            // Validate scheduled time is in the future
            if (!DateTime.TryParse(request.ScheduledAtUtc, out var scheduledAt))
                return null;
            if (scheduledAt.ToUniversalTime() <= DateTime.UtcNow.AddMinutes(5))
            {
                Debug.LogWarning("[ScheduleService] Scheduled time must be at least 5 minutes in the future.");
                return null;
            }

            try
            {
                // TODO: var row = await _supabase.From<ScheduledInviteRow>().Insert(new {
                //   host_player_id  = session.UserId,
                //   guest_player_id = request.GuestPlayerId,
                //   scheduled_at    = request.ScheduledAtUtc,
                //   host_timezone   = request.HostTimezone,
                //   time_control    = request.TimeControl,
                //   status          = "Pending"
                // });
                // var invite = MapRow(row.Model);
                // ScheduleReminder(invite);

                var invite = new ScheduledMatchInvite
                {
                    InviteId       = Guid.NewGuid().ToString(),
                    HostPlayerId   = session.UserId,
                    HostUsername   = session.DisplayName ?? "Host",
                    GuestPlayerId  = request.GuestPlayerId,
                    ScheduledAtUtc = request.ScheduledAtUtc,
                    HostTimezone   = request.HostTimezone,
                    TimeControl    = request.TimeControl,
                    Status         = InviteStatus.Pending.ToString(),
                    CreatedAt      = DateTime.UtcNow.ToString("o")
                };
                invite.Hydrate();

                UpcomingInvites.Add(invite);
                UpcomingInvites.Sort((a, b) =>
                    a.ScheduledAtUtcParsed.CompareTo(b.ScheduledAtUtcParsed));

                await Task.CompletedTask;
                EventBus.Publish(new InviteCreatedEvent(invite));
                return invite;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[ScheduleService] CreateInvite failed: {ex.Message}");
                return null;
            }
        }

        // ------------------------------------------------------------------ //
        //  Accept / decline
        // ------------------------------------------------------------------ //

        public async Task<bool> AcceptInviteAsync(string inviteId, string guestTimezone,
            CancellationToken ct = default)
        {
            var invite = FindById(inviteId);
            if (invite == null) return false;

            try
            {
                // TODO: server update status = "Accepted", guest_timezone = guestTimezone
                await Task.CompletedTask;

                invite.Status        = InviteStatus.Accepted.ToString();
                invite.GuestTimezone = guestTimezone;
                invite.UpdatedAt     = DateTime.UtcNow.ToString("o");
                invite.Hydrate();

                EventBus.Publish(new InviteAcceptedEvent(invite));
                ScheduleReminder(invite);
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[ScheduleService] AcceptInvite failed: {ex.Message}");
                return false;
            }
        }

        public async Task<bool> DeclineInviteAsync(string inviteId,
            CancellationToken ct = default)
        {
            var invite = FindById(inviteId);
            if (invite == null) return false;

            try
            {
                // TODO: server update status = "Declined"
                await Task.CompletedTask;

                invite.Status    = InviteStatus.Declined.ToString();
                invite.UpdatedAt = DateTime.UtcNow.ToString("o");
                invite.Hydrate();

                UpcomingInvites.Remove(invite);
                EventBus.Publish(new InviteDeclinedEvent(invite));
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[ScheduleService] DeclineInvite failed: {ex.Message}");
                return false;
            }
        }

        // ------------------------------------------------------------------ //
        //  Reschedule / cancel
        // ------------------------------------------------------------------ //

        public async Task<bool> RescheduleAsync(RescheduleRequest request,
            CancellationToken ct = default)
        {
            var invite = FindById(request.InviteId);
            if (invite == null) return false;

            if (!DateTime.TryParse(request.NewScheduledAtUtc, out var newTime))
                return false;
            if (newTime.ToUniversalTime() <= DateTime.UtcNow.AddMinutes(5))
            {
                Debug.LogWarning("[ScheduleService] Rescheduled time must be at least 5 minutes in future.");
                return false;
            }

            try
            {
                // TODO: server update scheduled_at, status = "Rescheduled", note
                await Task.CompletedTask;

                invite.ScheduledAtUtc  = request.NewScheduledAtUtc;
                invite.RescheduleNote  = request.Note;
                invite.Status          = InviteStatus.Rescheduled.ToString();
                invite.UpdatedAt       = DateTime.UtcNow.ToString("o");
                invite.Hydrate();

                UpcomingInvites.Sort((a, b) =>
                    a.ScheduledAtUtcParsed.CompareTo(b.ScheduledAtUtcParsed));

                EventBus.Publish(new InviteRescheduledEvent(invite));
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[ScheduleService] Reschedule failed: {ex.Message}");
                return false;
            }
        }

        public async Task<bool> CancelAsync(string inviteId,
            CancellationToken ct = default)
        {
            var invite = FindById(inviteId);
            if (invite == null) return false;

            try
            {
                // TODO: server update status = "Cancelled"
                await Task.CompletedTask;

                invite.Status    = InviteStatus.Cancelled.ToString();
                invite.UpdatedAt = DateTime.UtcNow.ToString("o");
                invite.Hydrate();

                UpcomingInvites.Remove(invite);
                EventBus.Publish(new InviteCancelledEvent(invite));
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[ScheduleService] Cancel failed: {ex.Message}");
                return false;
            }
        }

        // ------------------------------------------------------------------ //
        //  Lobby entry check
        // ------------------------------------------------------------------ //

        /// <summary>
        /// Check if the player can enter the lobby for a scheduled match right now.
        /// Returns the invite if the lobby is open, null otherwise.
        /// </summary>
        public ScheduledMatchInvite GetLobbyReadyInvite()
        {
            var now = DateTime.UtcNow;
            foreach (var invite in UpcomingInvites)
                if (invite.CanJoinLobby(now))
                    return invite;
            return null;
        }

        // ------------------------------------------------------------------ //
        //  Timezone helpers
        // ------------------------------------------------------------------ //

        /// <summary>
        /// Convert a UTC time to a display string in the given IANA timezone.
        /// Falls back to device local time if timezone lookup fails.
        /// </summary>
        public static string ToLocalDisplay(string utcIso, string ianaTimezone)
        {
            if (!DateTime.TryParse(utcIso, out var utc)) return utcIso;
            utc = utc.ToUniversalTime();

            try
            {
                var tz    = TimeZoneInfo.FindSystemTimeZoneById(ianaTimezone);
                var local = TimeZoneInfo.ConvertTimeFromUtc(utc, tz);
                return local.ToString("ddd, dd MMM yyyy HH:mm");
            }
            catch
            {
                // IANA timezone names not supported on all platforms — fall back to local
                return utc.ToLocalTime().ToString("ddd, dd MMM yyyy HH:mm");
            }
        }

        /// <summary>Device's current IANA-style timezone offset as UTC±HH:MM string.</summary>
        public static string GetDeviceTimezoneId()
        {
            var offset = TimeZoneInfo.Local.GetUtcOffset(DateTime.UtcNow);
            return $"UTC{(offset >= TimeSpan.Zero ? "+" : "")}{offset:hh\\:mm}";
        }

        // ------------------------------------------------------------------ //
        //  Reminder scheduling (stub — FCM integration in Phase 12)
        // ------------------------------------------------------------------ //

        private void ScheduleReminder(ScheduledMatchInvite invite)
        {
            // TODO Phase 12: schedule FCM notification 1 hour before and 10 minutes before.
            // For now, log the reminder times.
            var oneHourBefore = invite.ScheduledAtUtcParsed.AddHours(-1);
            var tenMinBefore  = invite.ScheduledAtUtcParsed.AddMinutes(-10);
            Debug.Log($"[ScheduleService] Reminders planned for {invite.InviteId}:" +
                      $" 1h before ({oneHourBefore:o}), 10m before ({tenMinBefore:o})");
        }

        // ------------------------------------------------------------------ //
        //  Helpers
        // ------------------------------------------------------------------ //

        private ScheduledMatchInvite FindById(string id) =>
            UpcomingInvites.Find(i => i.InviteId == id);
    }
}
