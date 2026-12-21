# Phase 03 — Board & Environment Pipeline: Completion Report

**Phase:** 03 | **Status:** Complete (pending Unity Editor visual QA)
**Date:** 2026-12-21

---

## Implementation Summary

Phase 03 delivers the full 3D chessboard with:
- Exact 8×8 algebraic coordinate grid with verified world-space mapping
- Selection, legal-move, last-move and check highlight system (MaterialPropertyBlock — no extra draw calls)
- Board flip for Black's perspective
- Theme switching (materials, environment prefab, skybox, ambient light)
- Gameplay camera with fixed overhead pose + orbit/inspect mode
- Classic Wood and Royal Gold theme data stubs (materials to be created in Editor)
- BoardCatalog ScriptableObject — data-driven, no code changes to add future themes
- 15 Edit Mode acceptance tests covering coordinates, themes, catalog and highlight types

---

## Files Created / Modified

**Modified (extended from Phase 01)**
| File | Changes |
|---|---|
| `Scripts/Board/BoardController.cs` | Last-move highlight, check highlight, theme application, board flip, GameStartedEvent reset |
| `Scripts/Board/BoardSquareView.cs` | Full 4-type highlight set, MaterialPropertyBlock tinting fallback, `SetBaseMaterial()` API |
| `Scripts/Core/AppEvents.cs` | Added `BoardThemeChangedEvent` |

**New Scripts**
| File | Purpose |
|---|---|
| `Scripts/Board/BoardCoordinateValidator.cs` | Stateless round-trip, spacing and algebraic corner validators |
| `Scripts/Board/BoardThemeController.cs` | Applies theme: board materials, environment prefab, skybox, ambient |
| `Scripts/Board/BoardPreviewController.cs` | Drives BoardPreview scene — cycle catalog, hand off to camera/theme |
| `Scripts/Board/BoardCatalog.cs` (in Config/Boards/) | ScriptableObject catalog — ordered theme list, GetDefault/ById/Free/Premium |
| `Scripts/Camera/GameplayCamera.cs` | Gameplay overhead + orbit camera, touch/pinch/mouse input, smooth lerp |
| `Scripts/Environment/EnvironmentController.cs` | Lighting and skybox driven by BoardThemeChangedEvent |

**Tests**
| File | Tests |
|---|---|
| `Tests/EditMode/Phase03_BoardEnvironmentTests.cs` | 15 tests — coordinates, world-space math, board size, themes, catalog, highlights |

**Documentation**
| File | Purpose |
|---|---|
| `Docs/Phases/Phase03-Completion-Report.md` | This file |

---

## Setup Steps (Required in Unity Editor)

### Board square prefab
1. Create a quad or plane GameObject: `Assets/_Project/Art/Boards/Shared/BoardSquare.prefab`
2. Add `MeshRenderer` + `Box Collider` (trigger = false).
3. Add `BoardSquareView` component.
4. Scale: 1 × 0.05 × 1 (thin slab on XZ plane).

### Highlight materials (4 required)
Create URP Lit materials in `Assets/_Project/Art/Boards/Shared/`:
- `M_Highlight_Select.mat` — yellow, slight emission
- `M_Highlight_LegalMove.mat` — green dot or translucent green
- `M_Highlight_LastMove.mat` — blue tint
- `M_Highlight_Check.mat` — red, strong

### Classic Wood theme materials (free default)
In `Assets/_Project/Art/Boards/ClassicWood/`:
- `M_ClassicWood_Light.mat` — warm beige wood URP Lit
- `M_ClassicWood_Dark.mat` — warm brown wood URP Lit
- `M_ClassicWood_Border.mat` — dark wood frame

### Royal Gold theme materials (premium prototype)
In `Assets/_Project/Art/Boards/RoyalGold/`:
- `M_RoyalGold_Light.mat` — polished cream marble, gold veins
- `M_RoyalGold_Dark.mat` — dark marble, gold trim
- `M_RoyalGold_Border.mat` — ornate gold border

### BoardThemeData assets
`Assets > Create > ChessRealms > Board Theme` for each:
- `BoardTheme_ClassicWood.asset` — ThemeId: `classic_wood`, IsFreeDefault: ✓
- `BoardTheme_RoyalGold.asset`   — ThemeId: `royal_gold`,    IsFreeDefault: ✗, StoreProductId: `board_royal_gold`

### BoardCatalog asset
`Assets > Create > ChessRealms > Board Catalog` → save to
`Assets/_Project/Config/Boards/BoardCatalog.asset` → add both themes.

### GameplayOffline scene wiring
1. Add `BoardController` to a GameObject named `Board`.
2. Assign `_squareViewPrefab`, light/dark materials, 4 highlight materials.
3. Add `BoardThemeController` — assign `BoardController`, directional light, environment anchor.
4. Add `EnvironmentController` — assign directional light and global volume.
5. Add `GameplayCamera` — assign camera and pivot Transform.
6. Set `_a1WorldPosition` = `(-3.5, 0, -3.5)`, `_squareSize` = `1`.

### BoardPreview scene wiring
1. Add `BoardController` + `BoardThemeController` same as above.
2. Add `BoardPreviewController` — assign theme controller, GameplayCamera, populate catalog list.
3. Camera starts in `Orbit` mode (right-click drag to orbit, scroll to zoom).

---

## Tests Run

| Test Suite | Tests | Status |
|---|---|---|
| Phase01_FoundationTests | 14 | ⏳ Run in Unity Editor |
| Phase02_CharacterPipelineTests | 10 | ⏳ Run in Unity Editor |
| Phase03_BoardEnvironmentTests | 15 | ⏳ Run in Unity Editor |

*Window > General > Test Runner > EditMode > Run All (39 total)*

---

## Manual QA Steps

- [ ] All 15 Phase 03 tests pass
- [ ] Board renders 8×8 grid with correct light/dark checkerboard pattern
- [ ] a1 is bottom-left from White's perspective (file a = left, rank 1 = bottom)
- [ ] Clicking a square publishes `SquareSelectedEvent` (verify via Console log in `GameStateManager`)
- [ ] Selected square highlights yellow
- [ ] Legal move destinations highlight green (requires `IChessEngine` from Phase 05 — skipped until then)
- [ ] Last-move squares highlight blue after a move
- [ ] King square highlights red on check event
- [ ] `SetFlipped(true)` reorients board — a1 appears top-right, h8 bottom-left
- [ ] Classic Wood theme applies correctly (warm wood tones)
- [ ] Royal Gold theme applies correctly (marble/gold aesthetic)
- [ ] Environment prefab swaps without leftover objects
- [ ] Gameplay camera sits at ~55° overhead, board centred in view
- [ ] Orbit mode responds to right-click drag (desktop) and touch drag (device)
- [ ] Pinch-to-zoom works in orbit mode on device
- [ ] No draw call regression vs Phase 01 baseline (check Profiler/Frame Debugger)
- [ ] No null reference errors in Console

---

## Known Issues

| ID | Issue | Severity | Resolution |
|---|---|---|---|
| KI-010 | Legal-move highlights depend on `IChessEngine` (Phase 05) — board shows no green dots until then | Medium | Expected; `GetLegalDestinations` returns empty list from stub engine |
| KI-011 | `BoardSquareView.OnMouseDown` is legacy input — will be replaced by Input System in Phase 05+ | Low | Acceptable for Phase 03; scheduled for Phase 05 |
| KI-012 | Environment prefabs are placeholder `null` in both theme stubs | Low | Assign real prefabs in Phase 11 |
| KI-013 | Post-processing volume profile switching stubbed — no URP volume profiles yet | Low | Phase 16 |
| KI-014 | Board materials not yet created (require Unity Editor) | Medium | Owner action — follow setup steps above |

---

## Phase Acceptance Checklist

- [x] BoardController extended: last-move, check, theme, flip support
- [x] BoardSquareView: full 4-type highlight set, PropertyBlock tinting
- [x] 8×8 grid construction with correct algebraic coordinate mapping
- [x] `SquareToWorld` / `WorldToSquare` round-trip verified by validator
- [x] BoardCoordinateValidator — stateless, testable without scene
- [x] BoardThemeController — theme application (materials, environment, skybox, ambient)
- [x] BoardCatalog ScriptableObject — data-driven catalog
- [x] GameplayCamera — gameplay pose + orbit/zoom + touch input
- [x] EnvironmentController — lighting driven by BoardThemeChangedEvent
- [x] BoardPreviewController — preview scene driver
- [x] BoardThemeChangedEvent added to AppEvents
- [x] 15 Edit Mode tests defined
- [ ] Materials created in Unity Editor (owner action)
- [ ] BoardThemeData assets created (owner action)
- [ ] BoardCatalog asset created (owner action)
- [ ] Scene wired up and manual QA completed (owner action)
- [ ] All 39 tests (Phases 01–03) pass in Test Runner (owner action)

---

## Suggested Git Commit Message

```
[Phase03] Add board & environment pipeline -- coordinate system, themes, camera, 15 tests

- BoardController: last-move/check highlights, theme application, board flip, GameStartedEvent reset
- BoardSquareView: 4-type highlight set, MaterialPropertyBlock tinting, SetBaseMaterial API
- BoardCoordinateValidator: stateless round-trip, spacing and algebraic corner validators
- BoardThemeController: applies theme materials, environment prefab, skybox, ambient light
- BoardCatalog: data-driven ScriptableObject catalog with GetDefault/ById/Free/Premium queries
- BoardPreviewController: preview scene driver with catalog cycling and camera hand-off
- GameplayCamera: gameplay overhead pose + orbit mode, touch/pinch/mouse, smooth lerp
- EnvironmentController: directional light + skybox driven by BoardThemeChangedEvent
- AppEvents: BoardThemeChangedEvent added
- 15 Phase 03 Edit Mode acceptance tests (coordinates, world-space math, themes, catalog)
```
