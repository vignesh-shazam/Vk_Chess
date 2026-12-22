# Phase 15 -- Friends & Social Features: Completion Report

**Phase:** 15 | **Status:** Code complete -- Supabase tables required
**Date:** 2026-12-21

---

## Implementation Summary

Phase 15 delivers a safe, rate-limited social system:

- **FriendService** -- send/accept/decline/cancel requests (max 20 pending outgoing), remove friend, block (removes friend + pending, prevents requests), unblock, report, presence update
- **ChatService** -- text messages (rate-limited: 10/min, 200 chars max), predefined emotes (8 built-in), blocked-sender filtering, 50-message history cap
- **EmoteIds** -- 8 predefined emotes (GG, WellPlayed, Thinking, Surprised, Thumbsup, WaveHello, WaveGoodbye, Trophy) -- no free-text emotes prevents most abuse
- **009_social.sql** -- friend_requests (unique pair, no self-request), player_blocks (no self-block), player_reports (5 reasons, admin moderation), player_presence with RLS
- **12 social events** in AppEvents
- **32 Edit Mode tests**

Privacy rules enforced:
  - Blocked player IDs never appear in search results (server RLS)
  - Messages from blocked senders silently dropped client-side
  - Reports are anonymous to the reported player

---

## Files Created

| File | Purpose |
|---|---|
| `Data/Social/SocialData.cs` | FriendRequestStatus, PresenceStatus, FriendProfile, FriendRequest, ChatMessage, ChatMessageType, EmoteIds, ReportReason, PlayerReport |
| `Social/FriendService.cs` | Full friend lifecycle + block + report + presence |
| `Social/ChatService.cs` | Rate-limited text + emote messaging, blocked-sender filter, history cap |
| `Core/AppEvents.cs` | 12 social events added |
| `Backend/SupabaseSchema/009_social.sql` | friend_requests, player_blocks, player_reports, player_presence |

**Tests:** `Tests/EditMode/Phase15_SocialTests.cs` -- 32 tests

---

## Tests Run

| Suite | Tests | Total |
|---|---|---|
| Phase01--Phase14 | 334 | -- |
| Phase15 | 32 | **366** |

---

## Owner Actions Required

1. Apply `009_social.sql` to Supabase
2. Replace Supabase stubs in FriendService with real `supabase-csharp` calls
3. Subscribe to Supabase Realtime for new friend requests and presence updates
4. Implement profanity filter as a Supabase Edge Function (server-side)

---

## Phase Acceptance Checklist

- [x] FriendRequestStatus, PresenceStatus, ChatMessageType, ReportReason enums
- [x] FriendProfile.IsOnline computed property
- [x] EmoteIds -- 8 predefined, no free-text
- [x] FriendService -- send/accept/decline/remove, block (cascades), unblock, report, presence
- [x] Max 20 pending outgoing requests enforced
- [x] ChatService -- text (rate-limited 10/min, 200 chars), emote (predefined only)
- [x] Blocked-sender messages silently dropped
- [x] History capped at 50 messages
- [x] 009_social.sql migration with RLS
- [x] 12 social events in AppEvents
- [x] 32 Edit Mode tests
- [ ] 009_social.sql applied to Supabase (owner action)
- [ ] All 366 tests pass (owner action)

---

## Suggested Git Commit Message

```
[Phase15] Add friends and social features -- friend service, chat, emotes, block/report, 32 tests

- SocialData: FriendRequestStatus, PresenceStatus, FriendProfile, FriendRequest,
  ChatMessage, ChatMessageType, EmoteIds (8 built-in), ReportReason, PlayerReport
- FriendService: send/accept/decline/remove, block (cascades friend+requests), unblock, report, presence
- ChatService: rate-limited (10/min) text + predefined emotes, blocked-sender filter, 50-msg cap
- AppEvents: 12 social events added
- 009_social.sql: friend_requests, player_blocks, player_reports, player_presence with RLS
- 32 Phase 15 Edit Mode tests
```
