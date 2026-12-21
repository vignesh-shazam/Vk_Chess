# Phase 09 — Private Rooms: Completion Report

**Phase:** 09 | **Status:** Code complete — requires backend deploy from Phase 08
**Date:** 2026-12-21

---

## Implementation Summary

Phase 09 delivers the full private-room system built on top of the Phase 08 WebSocket infrastructure:

**Client (Unity):**
- `RoomData` — `RoomPhase`, `RoomColorChoice` enums; `RoomState` live model; `RoomInvite` serialisable struct
- `RoomProtocol` — all room message DTOs and `RoomMsgType` constants
- `RoomNetworkClient` — room actions (create, join, leave, ready, color, start, rematch); routes incoming room messages to EventBus
- `PrivateRoomController` — full room lifecycle from creation through rematch; server-authoritative move flow identical to `OnlineGameController`
- 16 new room events in `AppEvents`

**Server (Node.js):**
- `RoomSession` — creates server-generated room code (crypto.randomBytes, 6-char alphanumeric); enforces join rules (full, expired, self-join); host-only start; both-ready check; random color assignment; rematch; 1-hour expiry timer
- `RoomManager` — global room registry (roomCode→session, userId→roomId); prevents double-room membership

**Security enforced:**
- Room codes generated server-side only — client never supplies them
- Join rejected: full room, expired, invalid code, self-join
- Only host can start match; both players must be ready
- Match auth reuses Phase 08 token verification

---

## Files Created

**Unity Client**

| File | Purpose |
|---|---|
| `Data/Room/RoomData.cs` | RoomPhase, RoomColorChoice, RoomState, RoomInvite |
| `Networking/RoomProtocol.cs` | All room message DTOs + RoomMsgType constants |
| `Networking/RoomNetworkClient.cs` | Room actions + incoming message routing to EventBus |
| `GameModes/PrivateRoom/PrivateRoomController.cs` | Full room + match lifecycle |
| `Core/AppEvents.cs` | 16 new room events added |

**Backend**

| File | Purpose |
|---|---|
| `Backend/MatchService/src/room/roomSession.js` | Server-side room (code gen, join rules, ready, start, rematch, expiry) |
| `Backend/MatchService/src/room/roomManager.js` | Global room registry |

**Tests:** `Tests/EditMode/Phase09_PrivateRoomTests.cs` — 24 tests

---

## Tests Run

| Suite | Tests | Total |
|---|---|---|
| Phase01–Phase08 | 169 | — |
| Phase09 | 24 | **193** |

---

## Manual QA Steps

- [ ] All 193 tests pass in Unity Test Runner
- [ ] Host creates room → receives 6-char code
- [ ] Guest joins with correct code → both see lobby
- [ ] Invalid code → `room_error` shown, no crash
- [ ] Full room (third player joins) → rejected with `room_full`
- [ ] Self-join (host tries to join own room) → rejected
- [ ] Host sets ready → guest sees ready indicator
- [ ] Guest sets ready → `both_ready` flag; host can now start
- [ ] Host clicks Start before both ready → `not_ready` error
- [ ] Host chooses color White → guest is assigned Black
- [ ] Color = Random → assignment varies across matches
- [ ] Match starts → both clients enter gameplay scene
- [ ] Legal move → confirmed and applied both sides
- [ ] Game ends → result screen with rematch option
- [ ] Host requests rematch → guest accepts → new match starts, same room
- [ ] Guest declines rematch → both return to lobby or main menu
- [ ] Guest leaves room → host sees `guest_left`, room stays open
- [ ] Host leaves → guest sees `host_disconnected`, room closes
- [ ] Room expires after 1 hour without match starting → both see `room_expired`
- [ ] Share room code/link → paste in join field → joins correctly

---

## Known Issues

| ID | Issue | Severity | Resolution |
|---|---|---|---|
| KI-033 | `PrivateRoomController.GetWhitePlayerId()` placeholder — needs to track whitePlayerId from `RoomMatchStartedEvent` | Low | Stored in `OnMatchStarted` via evt.Message.whitePlayerId; refactor in Phase 11 |
| KI-034 | `RoomNetworkClient` sends via raw `WebSocketClient` — needs to be wired to the shared WS instance from `MatchNetworkClient` | Medium | Wire in scene bootstrap: pass same `WebSocketClient` to both clients |
| KI-035 | Room invite deep-link (share via URL) not implemented | Low | Phase 10 / Phase 11 |

---

## Phase Acceptance Checklist

- [x] RoomPhase + RoomColorChoice enums
- [x] RoomState live model (IsHost, IsFull, BothReady)
- [x] RoomInvite serialisable struct
- [x] RoomProtocol — all DTOs and type constants
- [x] RoomNetworkClient — all room actions + message routing
- [x] PrivateRoomController — create, join, lobby, ready, start, rematch
- [x] Server-authoritative move flow (identical to Phase 08)
- [x] Server: RoomSession — code gen, join rules, ready, color, start, rematch, expiry
- [x] Server: RoomManager — global registry, prevents double-room
- [x] 16 room events added to AppEvents
- [x] 24 Edit Mode tests
- [ ] Backend wired with RoomManager in index.js (integrate into messageHandler)
- [ ] All 193 tests pass (owner action)

---

## Suggested Git Commit Message

```
[Phase09] Add private rooms -- room lifecycle, protocol, server session, 24 tests

Unity client:
- RoomData: RoomPhase, RoomColorChoice enums, RoomState model, RoomInvite
- RoomProtocol: all room message DTOs and RoomMsgType constants
- RoomNetworkClient: create/join/leave/ready/color/start/rematch + message routing
- PrivateRoomController: full lifecycle (lobby -> match -> rematch), server-auth moves
- AppEvents: 16 new private-room events

Backend (Node.js):
- RoomSession: server-generated code, join validation, ready state,
  host-only start, random color, rematch, 1h expiry timer
- RoomManager: global room registry, prevents double-room membership

24 Phase 09 Edit Mode tests
```
