# Phase 04 — Animation System: Completion Report

**Phase:** 04 | **Status:** Code complete — full integration requires real animated prefabs (Phase 02 blocker)
**Date:** 2026-12-21

---

## Implementation Summary

Phase 04 delivers a fully event-driven animation system that:
- Intercepts every `PieceMoveEvent` and plays a smooth parabolic arc from source to destination square.
- Knights get a higher arc via a configurable multiplier.
- Captures use a distinct overshoot-and-snap motion.
- Castling animates King and Rook simultaneously.
- Check, checkmate, victory and promotion sequences fire the correct Animator trigger on the correct piece.
- Idle animations start with randomised phase offsets so pieces don't breathe in unison.
- All timing is driven by `AnimationSettings` ScriptableObject — zero magic numbers in code.
- Speed multiplier (`AppSettings.AnimationSpeed`) scales every duration uniformly.
- `SkipSpeedThreshold` allows instant snap-to for fast-forward or accessibility.
- `AppSettings.ReduceAnimations` flag bypasses all animations for accessibility.
- Falls back to pure transform lerp on pieces with no `Animator` component (proxy meshes).
- **Game state is never touched** — the system is purely presentational.

---

## Files Created / Modified

**New scripts** (`Assets/_Project/Scripts/Animation/`)

| File | Purpose |
|---|---|
| `AnimationConstants.cs` | All Animator parameter names and state names as typed constants |
| `AnimationSettings.cs` | ScriptableObject — all tunable timing/arc values, `ScaledMoveDuration()` helpers |
| `PieceMoveAnimator.cs` | Per-piece component — arc coroutine, capture overshoot, snap-to, trigger/bool helpers |
| `AnimationSystem.cs` | Central coordinator — subscribes to all chess events, drives PieceMoveAnimators |
| `IdleAnimationDriver.cs` | Starts idle clips with random offsets after game start |
| `PromotionAnimationHandler.cs` | Pawn promotion sequence: start trigger → wait → swap → end trigger |

**Modified**

| File | Changes |
|---|---|
| `Characters/PieceSpawner.cs` | Added `AnimationSystem` reference; calls `RegisterPiece/UnregisterPiece/ClearAll`; removed Phase 02 teleport; calls `PieceViewController.Initialize` |

**Tests**

| File | Tests |
|---|---|
| `Tests/EditMode/Phase04_AnimationSystemTests.cs` | 14 tests — settings values, constants, snap-to, skip threshold, arc multiplier, AppSettings flags |

---

## Animator Controller Specification

One `AnimatorController` asset is needed per piece type (or one shared controller if all clips are present on all rigs). Create at `Assets/_Project/Art/Characters/AnimatorControllers/`.

### Required parameters
| Parameter | Type | Purpose |
|---|---|---|
| `Move` | Trigger | Enter walk/travel state |
| `Capture` | Trigger | Enter capture attack state |
| `CheckReaction` | Trigger | Flinch on check |
| `Checkmate` | Trigger | Defeat sequence |
| `Victory` | Trigger | Win celebration |
| `Arrive` | Trigger | Land/settle after move |
| `PromotionStart` | Trigger | Begin transform sequence (Pawn only) |
| `PromotionEnd` | Trigger | Complete transform |
| `IsSelected` | Bool | Drive hover bob blend tree |
| `IsMoving` | Bool | Suppress idle breathing during travel |
| `MoveSpeed` | Float | Animator speed multiplier |

### Required states
`Idle → (Move trigger) → Walk → (Arrive trigger) → Idle`
`Idle → (Capture trigger) → Capture → Idle`
`Idle → (CheckReaction trigger) → CheckReaction → Idle`
`Idle → (Checkmate trigger) → Checkmate` *(no return)*
`Idle → (Victory trigger) → Victory` *(loops)*
`Idle → (IsSelected=true) → SelectHover` *(blend tree)*

---

## Setup Steps (Required in Unity Editor)

1. **AnimationSettings asset**: `Assets > Create > ChessRealms > Animation Settings` → save to `Assets/_Project/Config/Animation/AnimationSettings.asset`.
2. **AnimatorControllers**: Create one controller per piece type in `Assets/_Project/Art/Characters/AnimatorControllers/`. Add all parameters and states from the spec above. Assign to each piece prefab's `Animator` component.
3. **AnimationSystem GameObject**: Add to `GameplayOffline` scene. Assign `AnimationSettings`, `PieceSpawner`, `BoardController` in Inspector.
4. **PieceSpawner**: Assign `AnimationSystem` reference in Inspector.
5. **IdleAnimationDriver**: Add to scene, assign `PieceSpawner`.
6. **PromotionAnimationHandler**: Add to scene, assign `PieceSpawner`, `PieceRegistry`, `AnimationSettings`.

---

## Tests Run

| Suite | Tests | Status |
|---|---|---|
| Phase01_FoundationTests | 14 | ⏳ Run in Unity Editor |
| Phase02_CharacterPipelineTests | 10 | ⏳ Run in Unity Editor |
| Phase03_BoardEnvironmentTests | 15 | ⏳ Run in Unity Editor |
| Phase04_AnimationSystemTests | 14 | ⏳ Run in Unity Editor |
**Total: 53 tests**

---

## Manual QA Steps

- [ ] All 14 Phase 04 tests pass
- [ ] `AnimationSettings` asset created and all fields show positive values
- [ ] With proxy pieces: move plays instant snap (no Animator = fallback path)
- [ ] With real animated pieces: arc animation plays on move
- [ ] Knight arc visibly higher than other pieces
- [ ] Capture motion shows overshoot-and-snap
- [ ] Castling: King and Rook both animate simultaneously
- [ ] Check event: King flinches
- [ ] Checkmate: losing King plays defeat; winning pieces celebrate
- [ ] `AppSettings.AnimationSpeed = 2` — animations play at 2× speed
- [ ] `AppSettings.ReduceAnimations = true` — all pieces snap, no arcs
- [ ] `AppSettings.AnimationSpeed ≥ SkipSpeedThreshold` — instant snap
- [ ] Idle animations start with varied offsets (not all in sync)
- [ ] No game state changes during or after animations
- [ ] No null reference errors during full game playthrough

---

## Known Issues

| ID | Issue | Severity | Resolution |
|---|---|---|---|
| KI-015 | Animator triggers are no-ops until real animated prefabs exist (Phase 02 blocker) | Medium | Expected; PieceMoveAnimator falls back to pure transform lerp |
| KI-016 | `HoverBobCoroutine` in AnimationSystem uses `CoroutineRunner` which requires scene context | Low | Works in Play Mode; not tested in Edit Mode |
| KI-017 | Promotion sequence timing assumes engine spawns new piece within half the duration — may need a callback contract with PieceSpawner | Medium | Revisit in Phase 05 when engine integration is complete |

---

## Phase Acceptance Checklist

- [x] Event-driven animation architecture — no game-state coupling
- [x] `AnimationSettings` ScriptableObject — all timing values configurable
- [x] `AnimParam` constants — all Animator parameter/state names centralised
- [x] `PieceMoveAnimator` — parabolic arc, capture overshoot, snap-to, trigger/bool wrappers
- [x] Knight higher arc multiplier
- [x] `AnimationSystem` — coordinates all events, registers/unregisters pieces
- [x] Castling: simultaneous King + Rook animation
- [x] Check, checkmate, victory triggers on correct pieces
- [x] `IdleAnimationDriver` — randomised phase offsets
- [x] `PromotionAnimationHandler` — start/end trigger sequence
- [x] Speed multiplier scaling (`AppSettings.AnimationSpeed`)
- [x] Skip threshold for instant snap
- [x] `ReduceAnimations` accessibility flag
- [x] Fallback: pure transform lerp when no Animator present
- [x] `PieceSpawner` updated — registers pieces, delegates movement to AnimationSystem
- [x] 14 Edit Mode tests
- [ ] `AnimationSettings` asset created in Unity Editor
- [ ] AnimatorControllers created with correct parameters and states
- [ ] All 53 tests pass in Test Runner
- [ ] Manual QA completed with real animated pieces (pending Phase 02 real assets)

---

## Suggested Git Commit Message

```
[Phase04] Add animation system -- arc movement, capture, castling, check/mate, idle, 14 tests

- AnimationConstants: all Animator parameter and state name constants
- AnimationSettings: ScriptableObject with all timing values and ScaledDuration helpers
- PieceMoveAnimator: parabolic arc coroutine, capture overshoot, snap-to, GetBool_IsSelected
- AnimationSystem: central coordinator -- subscribes to all chess events, drives PieceMoveAnimators,
  handles check/checkmate/victory/promotion, respects AnimationSpeed and ReduceAnimations
- IdleAnimationDriver: randomised idle start offsets after game start
- PromotionAnimationHandler: pawn promotion start/end trigger sequence
- PieceSpawner: updated to register pieces with AnimationSystem, removed Phase 02 teleport
- 14 Phase 04 Edit Mode acceptance tests
```
