using System;
using System.Threading.Tasks;
using UnityEngine;
using ChessRealms.Core;
using ChessRealms.Data.Schedule;

namespace ChessRealms.Notifications
{
    /// <summary>
    /// Schedules and cancels local and push notifications for:
    ///   - Scheduled match reminders (1 hour before, 10 minutes before)
    ///   - Invitation received
    ///   - Invitation accepted/declined
    ///   - Match outcome
    ///
    /// Platform:
    ///   - Android: Unity Mobile Notifications package (local notifications)
    ///   - Push (FCM): triggered server-side via Supabase Edge Function or
    ///     Firebase Admin SDK when the app is backgrounded/closed.
    ///
    /// Design rule:
    ///   - Notifications are opt-in with per-category user controls.
    ///   - Scheduled play notifications are never required to access core features.
    ///   - Duplicate notifications prevented by using the inviteId as the
    ///     notification identifier.
    ///
    /// SETUP: requires Unity Mobile Notifications package (already in manifest.json).
    /// </summary>
    public sealed class NotificationService
    {
        // ------------------------------------------------------------------ //
        //  Notification channels (Android)
        // ------------------------------------------------------------------ //
        public const string ChannelScheduled = "chess_scheduled";
        public const string ChannelInvites   = "chess_invites";
        public const string ChannelMatches   = "chess_matches";

        // ------------------------------------------------------------------ //
        //  State
        // ------------------------------------------------------------------ //
        private bool _isInitialised;

        // ------------------------------------------------------------------ //
        //  Initialization
        // ------------------------------------------------------------------ //

        public async Task InitializeAsync()
        {
#if UNITY_ANDROID
            await RegisterChannelsAsync();
#endif
            _isInitialised = true;
            await Task.CompletedTask;
        }

        // ------------------------------------------------------------------ //
        //  Scheduled match reminders
        // ------------------------------------------------------------------ //

        /// <summary>
        /// Schedule two reminders for an accepted scheduled match:
        /// one 1 hour before and one 10 minutes before the scheduled time.
        /// Uses the inviteId as the notification ID to prevent duplicates.
        /// </summary>
        public void ScheduleMatchReminders(ScheduledMatchInvite invite)
        {
            if (!_isInitialised) return;
            if (invite.StatusParsed != InviteStatus.Accepted) return;

            var scheduledUtc = invite.ScheduledAtUtcParsed;
            var now          = DateTime.UtcNow;

            var oneHourBefore = scheduledUtc.AddHours(-1);
            var tenMinBefore  = scheduledUtc.AddMinutes(-10);

            if (oneHourBefore > now)
                ScheduleLocalNotification(
                    id:      HashInviteId(invite.InviteId, 1),
                    title:   "Chess Realms — Match in 1 hour",
                    body:    $"Your match vs {invite.GuestUsername} starts in 1 hour.",
                    fireAt:  oneHourBefore,
                    channel: ChannelScheduled);

            if (tenMinBefore > now)
                ScheduleLocalNotification(
                    id:      HashInviteId(invite.InviteId, 2),
                    title:   "Chess Realms — Match starting soon!",
                    body:    $"Your match vs {invite.GuestUsername} starts in 10 minutes. Tap to join.",
                    fireAt:  tenMinBefore,
                    channel: ChannelScheduled);

            Debug.Log($"[Notifications] Reminders scheduled for invite {invite.InviteId}");
        }

        /// <summary>Cancel all reminders for the given invite (on cancel/decline).</summary>
        public void CancelMatchReminders(string inviteId)
        {
            CancelLocalNotification(HashInviteId(inviteId, 1));
            CancelLocalNotification(HashInviteId(inviteId, 2));
        }

        // ------------------------------------------------------------------ //
        //  Invite notifications
        // ------------------------------------------------------------------ //

        public void NotifyInviteReceived(ScheduledMatchInvite invite)
        {
            ScheduleLocalNotification(
                id:      HashInviteId(invite.InviteId, 0),
                title:   "Chess Realms — Match Invitation",
                body:    $"{invite.HostUsername} invited you to a match on {FormatTime(invite.ScheduledAtUtc)}.",
                fireAt:  DateTime.UtcNow.AddSeconds(2),
                channel: ChannelInvites);
        }

        public void NotifyInviteAccepted(ScheduledMatchInvite invite)
        {
            ScheduleLocalNotification(
                id:      HashInviteId(invite.InviteId, 3),
                title:   "Chess Realms — Invitation Accepted",
                body:    $"{invite.GuestUsername} accepted your match invitation.",
                fireAt:  DateTime.UtcNow.AddSeconds(2),
                channel: ChannelInvites);
        }

        // ------------------------------------------------------------------ //
        //  Notification permission
        // ------------------------------------------------------------------ //

        public async Task<bool> RequestPermissionAsync()
        {
#if UNITY_ANDROID
            // Unity Mobile Notifications handles permission on Android 13+
            // TODO: await NotificationCenterAndroid.RequestUserPermission();
            await Task.CompletedTask;
            return true;
#else
            await Task.CompletedTask;
            return true;
#endif
        }

        // ------------------------------------------------------------------ //
        //  Internals
        // ------------------------------------------------------------------ //

        private void ScheduleLocalNotification(
            int id, string title, string body, DateTime fireAt, string channel)
        {
#if UNITY_ANDROID
            // TODO: use Unity.Notifications.Android.AndroidNotification
            // var notification = new AndroidNotification
            // {
            //     Title       = title,
            //     Text        = body,
            //     FireTime    = fireAt,
            //     SmallIcon   = "default",
            //     LargeIcon   = "default"
            // };
            // AndroidNotificationCenter.SendNotificationWithExplicitID(notification, channel, id);
            Debug.Log($"[Notifications] Scheduled [{id}] '{title}' at {fireAt:o}");
#elif UNITY_IOS
            // TODO: Unity.Notifications.iOS equivalent
            Debug.Log($"[Notifications] Scheduled [{id}] '{title}' at {fireAt:o}");
#else
            Debug.Log($"[Notifications] (Editor) Scheduled [{id}] '{title}' at {fireAt:o}");
#endif
        }

        private void CancelLocalNotification(int id)
        {
#if UNITY_ANDROID
            // TODO: AndroidNotificationCenter.CancelScheduledNotification(id);
            Debug.Log($"[Notifications] Cancelled notification [{id}]");
#endif
        }

        private async Task RegisterChannelsAsync()
        {
#if UNITY_ANDROID
            // TODO: Register notification channels on Android 8+
            // AndroidNotificationCenter.RegisterNotificationChannel(new AndroidNotificationChannel {
            //     Id = ChannelScheduled, Name = "Scheduled Matches", Importance = Importance.High
            // });
            await Task.CompletedTask;
#else
            await Task.CompletedTask;
#endif
        }

        private static int HashInviteId(string inviteId, int slot) =>
            Math.Abs(inviteId.GetHashCode()) * 10 + slot;

        private static string FormatTime(string utcIso)
        {
            if (DateTime.TryParse(utcIso, out var dt))
                return dt.ToLocalTime().ToString("ddd dd MMM, HH:mm");
            return utcIso;
        }
    }
}
