# Phase 06 — Offline AI & Local Play: Completion Report

**Phase:** 06 | **Status:** Code complete — Stockfish binary requires owner action
**Date:** 2026-12-21

---

## Implementation Summary

Phase 06 delivers the full offline gameplay pipeline:

- **vs AI:** `StockfishBridge` communicates with the Stockfish process via UCI, `AITurnController` intercepts chess events, requests moves asynchronously, validates through `ChessEngine`, and applies on the Unity main thread.
- **Pass-and-play:** Two players share one device; no AI, no network.
- **Difficulty system:** 6 levels (Beginner–Master) mapping to Stockfish depth 2–18 and Skill Level 0–20.
- **Pause/resume:** `OfflineGameController` gates AI requests, publishes pause events.
- **Autosave:** Written atomically after every move and on `OnApplicationPause`.
- **Save/load:** FEN-based JSON in `persistentDataPath`; version-checked; corrupted saves discarded gracefully.
- **Main-thread dispatch:** `UnityMainThreadDispatcher` queues async AI callbacks to the Unity main thread.
- **WebGL guard:** `StockfishBridge` returns null on WebGL (no process spawning); callers handle gracefully.
- **GPL compliance stub:** Stockfish binary placement, license notice requirement, and source-offer obligation all documented.

---

## Files Created

**AI** (`Scripts/AI/`)

| File | Purpose |
|---|---|
| `AIDifficulty.cs` | Enum + config — 6 levels, depth/skill/display-name mappings |
| `IChessAI.cs` | Interface contract for any chess AI |
| `StockfishBridge.cs` | UCI process bridge; async `GetBestMoveAsync`; WebGL guard; GPL notice |
| `AITurnController.cs` | Event-driven AI turn trigger; UCI→ChessMove parser; main-thread dispatch |

**Utils**

| File | Purpose |
|---|---|
| `Utils/UnityMainThreadDispatcher.cs` | ConcurrentQueue dispatcher; routes Task callbacks to Unity Update |

**GameModes/Offline**

| File | Purpose |
|---|---|
| `OfflineGameController.cs` | Owns offline session lifecycle — start/resume/pause/resign/autosave |

**Data/Save**

| File | Purpose |
|---|---|
| `Data/Save/OfflineSaveData.cs` | Serialisable save snapshot (FEN, UCI history, mode, difficulty) |
| `Data/Save/OfflineSaveManager.cs` | Atomic JSON read/write to `persistentDataPath`; version check |

**Modified**

| File | Changes |
|---|---|
| `Core/AppEvents.cs` | Added `AIThinkingStartedEvent`, `AIThinkingEndedEvent`, `GameSavedEvent`, `GameRestoredEvent` |

**Tests**

| File | Tests |
|---|---|
| `Tests/EditMode/Phase06_OfflineAITests.cs` | 22 tests — difficulty config, UCI parsing, save serialisation, FEN round-trip, legal move after restore |

---

## Stockfish Integration — Owner Actions Required

### ⚠️ GPL-3.0 Compliance (mandatory before shipping)

| Obligation | Action |
|---|---|
| Include GPL-3.0 license text | Add to app About/Legal screen |
| Offer Stockfish source code | Add link to `https://github.com/official-stockfish/Stockfish` in Legal screen |
| Keep offer valid 3 years | Store in app metadata / Play Store listing |
| Record in asset log | Update `Docs/Architecture/03-Asset-Licensing-Log.md` |

### Binary placement

1. Download Stockfish 16 ARM64 for Android from `https://stockfishchess.org/download/`
2. Place binary (no extension) at `Assets/Plugins/Android/Stockfish/stockfish`
3. Mark as Android plugin in Unity Inspector (CPU: ARM64, Platform: Android)
4. On first Android launch: copy binary to `Application.persistentDataPath` and `chmod +x`

### Android extraction helper

`StockfishBridge.GetBinaryPath()` already resolves `persistentDataPath/stockfish` on Android.
Add a one-time extraction step in a `StockfishInstaller` MonoBehaviour:

```csharp
var src  = Path.Combine(Application.streamingAssetsPath, "stockfish");
var dest = Path.Combine(Application.persistentDataPath,  "stockfish");
if (!File.Exists(dest)) File.Copy(src, dest);
// Android: set executable bit via JNI or shell command
```

Place the binary in `StreamingAssets/` for the simplest extraction path.

---

## Setup Steps (Unity Editor)

1. **AnimationSettings** (if not done) — create asset per Phase 04 report.
2. **GameplayOffline scene wiring:**
   - Add `OfflineGameController` — assign `GameStateManager`, `PieceSpawner`, `AITurnController`.
   - Add `AITurnController` — no extra wiring needed; initialised by `OfflineGameController`.
   - Add `UnityMainThreadDispatcher` — drag to any persistent GameObject or leave auto-created.
3. **Test with proxy AI** — in `OfflineGameController.InitStockfish`, if `IsReady == false` after init, the AI simply doesn't move. This is the graceful fallback when the binary is absent (expected during development).

---

## Tests Run

| Suite | Tests | Status |
|---|---|---|
| Phase01–Phase05 | 95 | ⏳ Run in Unity Editor |
| Phase06_OfflineAITests | 22 | ⏳ Run in Unity Editor |
| **Total** | **117** | |

---

## Manual QA Steps

- [ ] All 117 tests pass
- [ ] New game vs AI starts without errors (even without Stockfish binary — AI simply skips its turn)
- [ ] Pass-and-play: two players can alternate moves on same device
- [ ] Pause button pauses AI thinking; resume restarts it
- [ ] Resign ends game with correct result
- [ ] Kill the app mid-game → relaunch → resume dialog appears → game restores to correct position
- [ ] `OnApplicationPause` triggers save (minimize app)
- [ ] Save file exists at `Application.persistentDataPath/offline_vs_ai.json`
- [ ] Corrupted save (edit JSON manually) → discarded, fresh game starts
- [ ] With real Stockfish binary: AI makes legal moves at all 6 difficulty levels
- [ ] AI responds within reasonable time (< 5s at Expert)
- [ ] WebGL build: AI unavailable warning logged, game playable without AI

---

## Known Issues

| ID | Issue | Severity | Resolution |
|---|---|---|---|
| KI-021 | Stockfish binary not included — owner must source and comply with GPL | **High (Blocker for AI)** | Owner action — see setup above |
| KI-022 | Android executable-bit extraction not implemented in this phase | Medium | Add `StockfishInstaller` before Phase 19 |
| KI-023 | Only one save slot per game mode — overwritten on new game | Low | Acceptable for MVP |
| KI-024 | PGN save not included in `OfflineSaveData` (only FEN + UCI history) | Low | Full PGN replay in Phase 14 |

---

## Phase Acceptance Checklist

- [x] AIDifficulty enum — 6 levels, correct depth/skill mappings
- [x] IChessAI interface — async contract
- [x] StockfishBridge — UCI handshake, async move request, cancel, dispose, WebGL guard
- [x] AITurnController — event-driven, validates move through engine, main-thread dispatch
- [x] UCI → ChessMove parser (normal, promotion, castling, en passant)
- [x] UnityMainThreadDispatcher — ConcurrentQueue, Task-based RunAsync
- [x] OfflineGameController — start/resume/pause/resign/autosave lifecycle
- [x] OfflineSaveData — serialisable, version-stamped
- [x] OfflineSaveManager — atomic write, version check, discard on corruption
- [x] AppEvents extended — AI and save events
- [x] 22 Edit Mode tests
- [x] GPL compliance plan documented
- [ ] Stockfish binary placed and GPL obligations fulfilled (owner action — BLOCKER for AI)
- [ ] Android binary extraction implemented (Phase 19)
- [ ] All 117 tests pass in Test Runner (owner action)

---

## Suggested Git Commit Message

```
[Phase06] Add offline AI and local play -- Stockfish bridge, difficulty, save/load, 22 tests

- AIDifficulty: 6 levels with depth/skill/display mappings
- IChessAI: async interface contract
- StockfishBridge: UCI process bridge, async GetBestMoveAsync, WebGL guard, GPL notice
- AITurnController: event-driven AI turns, UCI->ChessMove parser, main-thread dispatch
- UnityMainThreadDispatcher: ConcurrentQueue routing Task callbacks to Unity Update
- OfflineGameController: full session lifecycle (start/resume/pause/resign/autosave)
- OfflineSaveData + OfflineSaveManager: atomic JSON save, version check, FEN-based restore
- AppEvents: AIThinkingStarted/Ended, GameSaved/Restored events added
- 22 Phase 06 Edit Mode tests
BLOCKER: Stockfish binary not included -- owner must source, place and fulfil GPL-3.0 obligations
```
