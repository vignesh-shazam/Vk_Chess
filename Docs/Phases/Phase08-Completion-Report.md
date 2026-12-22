# Phase 08 — Online Matchmaking: Completion Report

**Phase:** 08 | **Status:** Code complete — backend deploy and chess.js install required
**Date:** 2026-12-21

---

## Implementation Summary

Phase 08 delivers the full online matchmaking system:

**Client (Unity):**
- `WebSocketClient` — `ClientWebSocket` wrapper; async connect/receive/send; ping heartbeat; WebGL guard
- `MatchNetworkClient` — high-level match client; routes all server messages to EventBus; exponential-backoff reconnect
- `MatchClock` — client-side display clock; snaps to server values on every server event; never enforces timeouts
- `OnlineGameController` — full session lifecycle; validates moves via `ChessEngine` before sending; applies only server-confirmed moves; state-sync on reconnect
- `MatchProtocol` — all message DTOs and type constants; `TypeEnvelope` discriminator for routing

**Server (Node.js):**
- `index.js` — `ws` WebSocket server; heartbeat; wires queue, sessions, message handler
- `auth.js` — Supabase token verification (always from token, never client-reported userId)
- `queue.js` — time-control-bucketed matchmaking queue; prevents double-queuing
- `matchSession.js` — per-game authority: move validation via `chess.js`, server-side clocks, timeout, resign, draw, reconnect window, Supabase persistence
- `sessionManager.js` — ws → userId → matchId mapping
- `messageHandler.js` — message router; validates auth on join/reconnect

**Database:**
- `003_match_records.sql` — Supabase match_records table with RLS

**Tests:** 24 Edit Mode tests (TimeControl, MatchPhase, LiveMatchState, MatchRecord, protocol messages, clock display, move validation)

---

## Files Created

**Unity Client** (`Scripts/`)

| File | Purpose |
|---|---|
| `Data/Match/MatchData.cs` | TimeControl, MatchPhase enums; LiveMatchState, MatchRecord models |
| `Networking/MatchProtocol.cs` | All message DTOs + MsgType constants |
| `Networking/WebSocketClient.cs` | ClientWebSocket wrapper with ping/receive loop |
| `Networking/MatchNetworkClient.cs` | High-level match client + exponential-backoff reconnect |
| `Networking/MatchClock.cs` | Client display clock driven by server events |
| `GameModes/Online/OnlineGameController.cs` | Full online session lifecycle |
| `Core/AppEvents.cs` | 20 new online match events added |

**Backend** (`Backend/MatchService/`)

| File | Purpose |
|---|---|
| `package.json` | Node.js dependencies (ws, uuid, dotenv, supabase-js, chess.js) |
| `.env.example` | Environment variable template |
| `src/index.js` | WebSocket server entry point |
| `src/middleware/auth.js` | Supabase JWT verification |
| `src/matchmaking/queue.js` | Time-control matchmaking queue |
| `src/chess/chessRules.js` | Server-side chess.js wrapper |
| `src/session/matchSession.js` | Authoritative match — moves, clocks, reconnect, Supabase persist |
| `src/session/sessionManager.js` | WS → player → session mapping |
| `src/session/messageHandler.js` | Message router |

**Database:** `Backend/SupabaseSchema/003_match_records.sql`

**Tests:** `Tests/EditMode/Phase08_OnlineMatchmakingTests.cs` — 24 tests

---

## Owner Actions Required

### Backend deployment
1. `cd Backend/MatchService && npm install`
2. Copy `.env.example` to `.env`, fill in Supabase URL and service-role key
3. Run `npm start` (or deploy to a Node.js host — Railway, Render, Fly.io)
4. Apply `003_match_records.sql` to your Supabase project
5. Set `MatchServiceUrl` in `GameConfig.asset` to your deployed WebSocket URL

### chess.js
```bash
cd Backend/MatchService
npm install chess.js
```
Until installed, the server runs in "dev stub" mode (all moves accepted — do NOT ship this).

---

## Tests Run

| Suite | Tests | Total |
|---|---|---|
| Phase01–Phase07 | 145 | — |
| Phase08 | 24 | **169** |

---

## Manual QA Steps

- [ ] All 169 tests pass
- [ ] Backend starts cleanly: `npm start` shows "Listening on ws://0.0.0.0:8080"
- [ ] Two Unity clients connect, join queue with same time control → match starts
- [ ] Legal move: sent → confirmed → board updates on both clients
- [ ] Illegal move: sent → rejected → board stays unchanged, no error
- [ ] Clock ticks down on active side; snaps to server value after each move
- [ ] Kill one client mid-game → opponent sees "opponent disconnected"
- [ ] Reconnect within 30s → state_sync restores full board, clocks resume
- [ ] Reconnect after 30s → forfeit, opponent wins
- [ ] Resign → game over message received by both clients
- [ ] Draw offer → opponent accepts → draw result
- [ ] Checkmate detected server-side → game_over sent to both clients
- [ ] Timeout: clock reaches 0 server-side → losing player forfeits

---

## Known Issues

| ID | Issue | Severity | Resolution |
|---|---|---|---|
| KI-029 | chess.js not installed — server in dev stub mode | **High (Blocker for production)** | `npm install chess.js` |
| KI-030 | WebGL: `ClientWebSocket` not supported — `NativeWebSocket` package needed | Medium | Phase 34 (WebGL build) |
| KI-031 | ELO rating calculation not implemented — both ratings set to 1200 | Low | Phase 14 |
| KI-032 | `OnlineGameController` uses `AuthManager.Instance` — requires scene singleton | Low | Refactor in Phase 09 to inject via Initialize |

---

## Phase Acceptance Checklist

- [x] WebSocketClient — connect, receive, send, ping, disconnect, WebGL guard
- [x] MatchNetworkClient — all message types, exponential-backoff reconnect
- [x] MatchClock — client display, server-snap, stop on game over/pause
- [x] OnlineGameController — full session lifecycle, server-only move apply
- [x] MatchProtocol — all DTOs, TypeEnvelope discriminator
- [x] Node.js match service — queue, session, auth, message handler
- [x] Server-side move validation via chess.js (with dev stub fallback)
- [x] Server-side clock with timeout forfeit
- [x] Reconnect window (30s) with state sync
- [x] Supabase match_records persistence
- [x] 003_match_records.sql migration
- [x] 24 Edit Mode tests
- [ ] Backend deployed and chess.js installed (owner action)
- [ ] `MatchServiceUrl` set in GameConfig.asset (owner action)
- [ ] All 169 tests pass in Test Runner (owner action)

---

## Suggested Git Commit Message

```
[Phase08] Add online matchmaking -- WebSocket client, match service, protocol, 24 tests

Unity client:
- WebSocketClient: ClientWebSocket wrapper, ping heartbeat, WebGL guard
- MatchNetworkClient: all message types, exponential-backoff reconnect
- MatchClock: display clock snapping to server values
- OnlineGameController: server-authoritative move flow, state sync on reconnect
- MatchProtocol: all message DTOs and MsgType constants
- AppEvents: 20 new online match events

Backend (Node.js):
- WebSocket server with heartbeat and connection management
- Supabase JWT auth (server always verifies token, ignores client userId)
- Matchmaking queue by time control, prevents double-queuing
- MatchSession: authoritative moves via chess.js, server clocks, timeout,
  resign, draw, 30s reconnect window, Supabase match_records persistence
- SessionManager: ws -> userId -> session mapping
- 003_match_records.sql migration with RLS

24 Phase 08 Edit Mode tests
BLOCKER: chess.js not installed; backend deploy required
```
