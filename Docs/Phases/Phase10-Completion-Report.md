# Phase 10 — Scheduled Matches: Completion Report

**Phase:** 10 | **Status:** Code complete — Supabase table + FCM integration required
**Date:** 2026-12-21

---

## Implementation Summary

Phase 10 delivers the full scheduled-match system:

- **Invite lifecycle:** Create → Pending → Accept/Decline → Rescheduled/Cancelled → Lobby → Completed
- **Timezone handling:** all times stored in UTC; `ToLocalDisplay` converts to player's local timezone for display; device timezone detected automatically
- **Lobby window:** lobby opens 10 min before scheduled time, expires 30 min after; `CanJoinLobby()` enforces the window
- **Future-time guard:** invites must be at least 5 minutes in the future
- **Sort order:** upcoming invites always sorted ascending by scheduled time
- **Reminders:** `NotificationService` schedules two local notifications per accepted invite (1h + 10min before); uses inviteId-derived IDs to prevent duplicates; FCM push notifications stubbed for Phase 12
- **Core feature is free:** no ads required to create or accept scheduled matches
- **24 Edit Mode tests** covering all lifecycle transitions, edge cases, and serialisation

---

## Files Created

**Unity Client**

| File | Purpose |
|---|---|
| `Data/Schedule/ScheduleData.cs` | InviteStatus enum, ScheduledMatchInvite model, CreateInviteRequest, RescheduleRequest |
| `GameModes/Scheduled/ScheduleService.cs` | Full CRUD lifecycle — create/accept/decline/reschedule/cancel; timezone helpers; Supabase stubs |
| `GameModes/Scheduled/ScheduledMatchLobbyController.cs` | Lobby state machine; delegates match start to OnlineGameController |
| `Notifications/NotificationService.cs` | Local notification scheduling (Android stub); FCM push stub for Phase 12 |
| `Core/AppEvents.cs` | 9 new schedule events added |

**Database**

| File | Purpose |
|---|---|
| `Backend/SupabaseSchema/004_scheduled_invites.sql` | scheduled_invites table, RLS policies, indices, updated_at trigger |

**Tests:** `Tests/EditMode/Phase10_ScheduledMatchTests.cs` — 24 tests

---

## Owner Actions Required

1. **Apply `004_scheduled_invites.sql`** to Supabase project
2. **Replace Supabase stubs** in `ScheduleService` with real `supabase-csharp` calls
3. **FCM push notifications** (Phase 12): implement server-side FCM trigger to notify players of new invites, reminders, and acceptances when app is backgrounded
4. **Android notification channels** in `NotificationService`: uncomment the `AndroidNotificationCenter` calls and test on device

---

## Tests Run

| Suite | Tests | Total |
|---|---|---|
| Phase01–Phase09 | 193 | — |
| Phase10 | 24 | **217** |

---

## Manual QA Steps

- [ ] All 217 tests pass in Unity Test Runner
- [ ] Create invite with future time → invite appears in upcoming list
- [ ] Create invite with past time → rejected with error message
- [ ] Guest receives invite notification (after FCM integration)
- [ ] Guest accepts → both see "Accepted" status
- [ ] Guest declines → invite removed from both lists
- [ ] Host reschedules → guest sees new time, status = Rescheduled
- [ ] Guest cancels → invite removed
- [ ] Host cancels → invite removed
- [ ] Lobby opens 10 min before scheduled time → join button enabled
- [ ] Both players enter lobby → match starts automatically
- [ ] One player doesn't join → after 30 min past scheduled time → expired
- [ ] Upcoming list sorted by time (soonest first)
- [ ] Times shown in device local timezone (not UTC)
- [ ] DST edge case: invite created 1 day before DST change → displayed correctly
- [ ] Notification reminder fires 1 hour before (verify on Android device)
- [ ] Cancel invite after accepting → reminders cancelled, no notification fires

---

## Known Issues

| ID | Issue | Severity | Resolution |
|---|---|---|---|
| KI-036 | Supabase `scheduled_invites` queries are stubs | High (Blocker for real persistence) | Replace TODO sections with supabase-csharp calls |
| KI-037 | FCM push notifications stubbed — players only see local notifications when app is open | Medium | Phase 12 |
| KI-038 | `TimeZoneInfo.FindSystemTimeZoneById` uses Windows timezone names on Windows, IANA on Linux/Mac — may fail cross-platform | Low | Add a Windows↔IANA timezone mapping table or use NodaTime library |
| KI-039 | `ScheduledMatchLobbyController` stubs `InitializeAsync` on `OnlineGameController` — needs scene wiring | Low | Wire in Phase 11 UI |

---

## Phase Acceptance Checklist

- [x] InviteStatus enum — 7 values
- [x] ScheduledMatchInvite model — Hydrate(), IsActive, CanJoinLobby()
- [x] CreateInviteRequest, RescheduleRequest structs
- [x] ScheduleService — create/accept/decline/reschedule/cancel with future-time guard
- [x] UpcomingInvites sorted ascending by scheduled time
- [x] ToLocalDisplay timezone conversion helper
- [x] GetDeviceTimezoneId utility
- [x] NotificationService — 1h + 10min reminder scheduling, duplicate-ID prevention
- [x] ScheduledMatchLobbyController — lobby state machine
- [x] 9 schedule events in AppEvents
- [x] 004_scheduled_invites.sql migration with RLS
- [x] 24 Edit Mode tests
- [ ] 004_scheduled_invites.sql applied to Supabase (owner action)
- [ ] Supabase stubs replaced with real SDK calls (owner action)
- [ ] All 217 tests pass (owner action)

---

## Suggested Git Commit Message

```
[Phase10] Add scheduled matches -- invite lifecycle, timezone helpers, notifications, 24 tests

- ScheduleData: InviteStatus enum, ScheduledMatchInvite (Hydrate, IsActive, CanJoinLobby)
- ScheduleService: create/accept/decline/reschedule/cancel with future-time guard,
  UTC storage, local display, Supabase stubs
- ScheduledMatchLobbyController: lobby state machine, delegates to OnlineGameController
- NotificationService: 1h + 10min reminder scheduling, duplicate-ID prevention, FCM stub
- AppEvents: 9 new schedule events
- 004_scheduled_invites.sql: table, RLS, indices, updated_at trigger
- 24 Phase 10 Edit Mode tests (all lifecycle transitions, timezone helpers, serialisation)
BLOCKER: Supabase stubs need real SDK calls; FCM push in Phase 12
```
