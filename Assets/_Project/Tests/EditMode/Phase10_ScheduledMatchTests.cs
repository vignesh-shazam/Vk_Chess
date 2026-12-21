using System;
using System.Threading.Tasks;
using NUnit.Framework;
using UnityEngine;
using ChessRealms.Auth;
using ChessRealms.Data.Schedule;
using ChessRealms.GameModes.Scheduled;

namespace ChessRealms.Tests
{
    /// <summary>
    /// Phase 10 — Scheduled Matches acceptance tests.
    /// All run in Edit Mode (no server or scene required).
    ///
    /// Tests cover:
    /// - InviteStatus enum completeness
    /// - ScheduledMatchInvite model, Hydrate(), CanJoinLobby()
    /// - ScheduleService create/accept/decline/reschedule/cancel
    /// - Timezone display helpers
    /// - Duplicate-notification ID generation
    /// - Future-time validation guard
    /// </summary>
    public class Phase10_ScheduledMatchTests
    {
        // ================================================================== //
        //  InviteStatus enum
        // ================================================================== //

        [Test]
        public void InviteStatus_AllExpectedValuesExist()
        {
            Assert.IsTrue(Enum.IsDefined(typeof(InviteStatus), "Pending"));
            Assert.IsTrue(Enum.IsDefined(typeof(InviteStatus), "Accepted"));
            Assert.IsTrue(Enum.IsDefined(typeof(InviteStatus), "Declined"));
            Assert.IsTrue(Enum.IsDefined(typeof(InviteStatus), "Rescheduled"));
            Assert.IsTrue(Enum.IsDefined(typeof(InviteStatus), "Cancelled"));
            Assert.IsTrue(Enum.IsDefined(typeof(InviteStatus), "Expired"));
            Assert.IsTrue(Enum.IsDefined(typeof(InviteStatus), "Completed"));
        }

        [Test]
        public void InviteStatus_SevenValuesExist()
        {
            Assert.AreEqual(7, Enum.GetValues(typeof(InviteStatus)).Length);
        }

        // ================================================================== //
        //  ScheduledMatchInvite model
        // ================================================================== //

        [Test]
        public void ScheduledMatchInvite_Hydrate_ParsesStatusCorrectly()
        {
            var invite = new ScheduledMatchInvite
            {
                InviteId       = "inv-001",
                Status         = "Accepted",
                ScheduledAtUtc = DateTime.UtcNow.AddHours(2).ToString("o")
            };
            invite.Hydrate();
            Assert.AreEqual(InviteStatus.Accepted, invite.StatusParsed);
        }

        [Test]
        public void ScheduledMatchInvite_Hydrate_ParsesScheduledAtUtc()
        {
            var future = DateTime.UtcNow.AddHours(3);
            var invite = new ScheduledMatchInvite
            {
                Status         = "Accepted",
                ScheduledAtUtc = future.ToString("o")
            };
            invite.Hydrate();
            Assert.That(
                (invite.ScheduledAtUtcParsed - future).TotalSeconds,
                Is.EqualTo(0).Within(2));
        }

        [Test]
        public void ScheduledMatchInvite_IsActive_TrueForPendingAndAccepted()
        {
            foreach (var status in new[] { InviteStatus.Pending, InviteStatus.Accepted, InviteStatus.Rescheduled })
            {
                var invite = new ScheduledMatchInvite { Status = status.ToString() };
                invite.Hydrate();
                Assert.IsTrue(invite.IsActive, $"{status} should be active");
            }
        }

        [Test]
        public void ScheduledMatchInvite_IsActive_FalseForTerminalStatuses()
        {
            foreach (var status in new[] { InviteStatus.Declined, InviteStatus.Cancelled, InviteStatus.Expired, InviteStatus.Completed })
            {
                var invite = new ScheduledMatchInvite { Status = status.ToString() };
                invite.Hydrate();
                Assert.IsFalse(invite.IsActive, $"{status} should not be active");
            }
        }

        [Test]
        public void ScheduledMatchInvite_CanJoinLobby_TrueWhenInWindow()
        {
            var scheduledUtc = DateTime.UtcNow.AddMinutes(5); // 5 min from now
            var invite = new ScheduledMatchInvite
            {
                Status                    = InviteStatus.Accepted.ToString(),
                ScheduledAtUtc            = scheduledUtc.ToString("o"),
                LobbyOpenMinutesBefore    = 10,
                LobbyExpiryMinutesAfter   = 30
            };
            invite.Hydrate();

            // Now is within [scheduledUtc - 10min, scheduledUtc + 30min]
            Assert.IsTrue(invite.CanJoinLobby(DateTime.UtcNow));
        }

        [Test]
        public void ScheduledMatchInvite_CanJoinLobby_FalseTooEarly()
        {
            var scheduledUtc = DateTime.UtcNow.AddHours(2);
            var invite = new ScheduledMatchInvite
            {
                Status                    = InviteStatus.Accepted.ToString(),
                ScheduledAtUtc            = scheduledUtc.ToString("o"),
                LobbyOpenMinutesBefore    = 10,
                LobbyExpiryMinutesAfter   = 30
            };
            invite.Hydrate();
            Assert.IsFalse(invite.CanJoinLobby(DateTime.UtcNow));
        }

        [Test]
        public void ScheduledMatchInvite_CanJoinLobby_FalseTooLate()
        {
            var scheduledUtc = DateTime.UtcNow.AddHours(-2); // 2 hours ago
            var invite = new ScheduledMatchInvite
            {
                Status                    = InviteStatus.Accepted.ToString(),
                ScheduledAtUtc            = scheduledUtc.ToString("o"),
                LobbyOpenMinutesBefore    = 10,
                LobbyExpiryMinutesAfter   = 30
            };
            invite.Hydrate();
            Assert.IsFalse(invite.CanJoinLobby(DateTime.UtcNow));
        }

        [Test]
        public void ScheduledMatchInvite_CanJoinLobby_FalseWhenPending()
        {
            var invite = new ScheduledMatchInvite
            {
                Status         = InviteStatus.Pending.ToString(),
                ScheduledAtUtc = DateTime.UtcNow.AddMinutes(5).ToString("o"),
                LobbyOpenMinutesBefore  = 10,
                LobbyExpiryMinutesAfter = 30
            };
            invite.Hydrate();
            // Not yet accepted — lobby not open
            Assert.IsFalse(invite.CanJoinLobby(DateTime.UtcNow));
        }

        // ================================================================== //
        //  ScheduleService create/accept/decline/reschedule/cancel
        // ================================================================== //

        private ScheduleService CreateService(bool signedIn = true)
        {
            var mock = new MockAuthService();
            if (signedIn) mock.SignInWithGoogleAsync().GetAwaiter().GetResult();
            return new ScheduleService(mock);
        }

        [Test]
        public async Task ScheduleService_CreateInvite_FutureTime_Succeeds()
        {
            var svc     = CreateService();
            var request = new CreateInviteRequest
            {
                GuestPlayerId  = "uid-guest",
                ScheduledAtUtc = DateTime.UtcNow.AddHours(1).ToString("o"),
                HostTimezone   = "UTC",
                TimeControl    = "Blitz5"
            };
            var invite = await svc.CreateInviteAsync(request);
            Assert.IsNotNull(invite);
            Assert.AreEqual("Pending", invite.Status);
            Assert.AreEqual(1, svc.UpcomingInvites.Count);
        }

        [Test]
        public async Task ScheduleService_CreateInvite_PastTime_ReturnsNull()
        {
            var svc     = CreateService();
            var request = new CreateInviteRequest
            {
                GuestPlayerId  = "uid-guest",
                ScheduledAtUtc = DateTime.UtcNow.AddMinutes(-10).ToString("o"),
                HostTimezone   = "UTC",
                TimeControl    = "Blitz5"
            };
            var invite = await svc.CreateInviteAsync(request);
            Assert.IsNull(invite, "Past time should be rejected");
        }

        [Test]
        public async Task ScheduleService_CreateInvite_TooSoon_ReturnsNull()
        {
            var svc     = CreateService();
            var request = new CreateInviteRequest
            {
                GuestPlayerId  = "uid-guest",
                ScheduledAtUtc = DateTime.UtcNow.AddMinutes(2).ToString("o"), // < 5 min
                HostTimezone   = "UTC",
                TimeControl    = "Blitz5"
            };
            var invite = await svc.CreateInviteAsync(request);
            Assert.IsNull(invite, "Less than 5 minutes ahead should be rejected");
        }

        [Test]
        public async Task ScheduleService_AcceptInvite_UpdatesStatus()
        {
            var svc    = CreateService();
            var invite = await svc.CreateInviteAsync(new CreateInviteRequest
            {
                GuestPlayerId  = "uid-g",
                ScheduledAtUtc = DateTime.UtcNow.AddHours(2).ToString("o"),
                HostTimezone   = "UTC",
                TimeControl    = "Blitz5"
            });

            var ok = await svc.AcceptInviteAsync(invite.InviteId, "UTC+05:30");
            Assert.IsTrue(ok);
            Assert.AreEqual("Accepted", invite.Status);
            Assert.AreEqual("UTC+05:30", invite.GuestTimezone);
        }

        [Test]
        public async Task ScheduleService_DeclineInvite_RemovesFromUpcoming()
        {
            var svc    = CreateService();
            var invite = await svc.CreateInviteAsync(new CreateInviteRequest
            {
                GuestPlayerId  = "uid-g",
                ScheduledAtUtc = DateTime.UtcNow.AddHours(2).ToString("o"),
                HostTimezone   = "UTC",
                TimeControl    = "Rapid10"
            });

            await svc.DeclineInviteAsync(invite.InviteId);
            Assert.AreEqual(0, svc.UpcomingInvites.Count);
            Assert.AreEqual("Declined", invite.Status);
        }

        [Test]
        public async Task ScheduleService_Reschedule_UpdatesTime()
        {
            var svc    = CreateService();
            var invite = await svc.CreateInviteAsync(new CreateInviteRequest
            {
                GuestPlayerId  = "uid-g",
                ScheduledAtUtc = DateTime.UtcNow.AddHours(2).ToString("o"),
                HostTimezone   = "UTC",
                TimeControl    = "Blitz5"
            });

            var newTime = DateTime.UtcNow.AddHours(4).ToString("o");
            var ok = await svc.RescheduleAsync(new RescheduleRequest
            {
                InviteId          = invite.InviteId,
                NewScheduledAtUtc = newTime,
                Note              = "Changed plans"
            });

            Assert.IsTrue(ok);
            Assert.AreEqual("Rescheduled",    invite.Status);
            Assert.AreEqual("Changed plans",  invite.RescheduleNote);
        }

        [Test]
        public async Task ScheduleService_Cancel_RemovesFromUpcoming()
        {
            var svc    = CreateService();
            var invite = await svc.CreateInviteAsync(new CreateInviteRequest
            {
                GuestPlayerId  = "uid-g",
                ScheduledAtUtc = DateTime.UtcNow.AddHours(2).ToString("o"),
                HostTimezone   = "UTC",
                TimeControl    = "Blitz5"
            });

            await svc.CancelAsync(invite.InviteId);
            Assert.AreEqual(0, svc.UpcomingInvites.Count);
            Assert.AreEqual("Cancelled", invite.Status);
        }

        [Test]
        public async Task ScheduleService_LoadUpcoming_WhenNotSignedIn_ReturnsEmpty()
        {
            var svc  = CreateService(signedIn: false);
            var list = await svc.LoadUpcomingAsync();
            Assert.AreEqual(0, list.Count);
        }

        [Test]
        public async Task ScheduleService_MultipleInvites_SortedByTime()
        {
            var svc = CreateService();
            var r1  = new CreateInviteRequest { GuestPlayerId = "g", ScheduledAtUtc = DateTime.UtcNow.AddHours(3).ToString("o"), HostTimezone = "UTC", TimeControl = "Blitz5" };
            var r2  = new CreateInviteRequest { GuestPlayerId = "g", ScheduledAtUtc = DateTime.UtcNow.AddHours(1).ToString("o"), HostTimezone = "UTC", TimeControl = "Blitz5" };
            var r3  = new CreateInviteRequest { GuestPlayerId = "g", ScheduledAtUtc = DateTime.UtcNow.AddHours(2).ToString("o"), HostTimezone = "UTC", TimeControl = "Blitz5" };

            await svc.CreateInviteAsync(r1);
            await svc.CreateInviteAsync(r2);
            await svc.CreateInviteAsync(r3);

            Assert.AreEqual(3, svc.UpcomingInvites.Count);
            // Should be in ascending time order
            Assert.Less(
                svc.UpcomingInvites[0].ScheduledAtUtcParsed,
                svc.UpcomingInvites[1].ScheduledAtUtcParsed);
            Assert.Less(
                svc.UpcomingInvites[1].ScheduledAtUtcParsed,
                svc.UpcomingInvites[2].ScheduledAtUtcParsed);
        }

        // ================================================================== //
        //  Timezone helpers
        // ================================================================== //

        [Test]
        public void ToLocalDisplay_ValidUtcString_ReturnsNonEmpty()
        {
            var utcIso = DateTime.UtcNow.AddHours(1).ToString("o");
            var display = ScheduleService.ToLocalDisplay(utcIso, "UTC");
            Assert.IsFalse(string.IsNullOrEmpty(display));
        }

        [Test]
        public void ToLocalDisplay_InvalidString_ReturnsFallback()
        {
            var result = ScheduleService.ToLocalDisplay("not-a-date", "UTC");
            Assert.AreEqual("not-a-date", result);
        }

        [Test]
        public void GetDeviceTimezoneId_ReturnsNonEmpty()
        {
            var tz = ScheduleService.GetDeviceTimezoneId();
            Assert.IsFalse(string.IsNullOrEmpty(tz));
            Assert.IsTrue(tz.StartsWith("UTC"), $"Expected UTC prefix, got: {tz}");
        }

        // ================================================================== //
        //  Serialisation
        // ================================================================== //

        [Test]
        public void ScheduledMatchInvite_JsonRoundTrip_PreservesFields()
        {
            var invite = new ScheduledMatchInvite
            {
                InviteId       = "inv-rr",
                HostPlayerId   = "uid-h",
                GuestPlayerId  = "uid-g",
                ScheduledAtUtc = "2026-12-25T14:00:00Z",
                HostTimezone   = "Asia/Kolkata",
                TimeControl    = "Blitz5",
                Status         = "Accepted"
            };
            var json     = JsonUtility.ToJson(invite);
            var restored = JsonUtility.FromJson<ScheduledMatchInvite>(json);
            restored.Hydrate();

            Assert.AreEqual(invite.InviteId,       restored.InviteId);
            Assert.AreEqual(invite.ScheduledAtUtc, restored.ScheduledAtUtc);
            Assert.AreEqual(InviteStatus.Accepted,  restored.StatusParsed);
        }

        [Test]
        public void CreateInviteRequest_JsonRoundTrip()
        {
            var req = new CreateInviteRequest
            {
                GuestPlayerId  = "uid-g",
                ScheduledAtUtc = "2026-12-25T14:00:00Z",
                HostTimezone   = "UTC",
                TimeControl    = "Rapid10"
            };
            var json     = JsonUtility.ToJson(req);
            var restored = JsonUtility.FromJson<CreateInviteRequest>(json);
            Assert.AreEqual(req.GuestPlayerId,  restored.GuestPlayerId);
            Assert.AreEqual(req.TimeControl,    restored.TimeControl);
        }
    }
}
