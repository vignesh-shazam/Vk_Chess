# VKing Chess — Safe Project File Restructuring Plan

## 1. Current Directory Structure Summary

### Root (`E:\User V\Projects\Vk_Chess`)
- **Unity Required Roots**: `Assets/`, `Packages/`, `ProjectSettings/`, `UserSettings/`
- **Generated / IDE / Cache**: `Library/`, `Temp/`, `Logs/`, `.vs/`, `.utmp/`, `*.csproj`, `Vk_Chess.slnx`
- **Backend & Dashboard**: `Backend/MatchService/`, `Backend/AdminDashboard/`, `Backend/SupabaseSchema/`, `Backend/Scripts/`
- **Documentation**: `Docs/` (`Architecture/`, `Phases/`, `QA/`, `Release/`, `BUILD-AND-TEST-GUIDE.md`, `PRE-RELEASE-CHECKLIST.md`), plus root `README.md`, `CONTRIBUTING.md`, `LICENSE`, `QUICK-BUILD-GUIDE.md`
- **Builds**: `Builds/Android/`, `Builds/Release/`, `Builds/build.log`
- **Stray Root Scripts & Generated Artifacts**:
  - `build-and-install.ps1`, `check-build-status.ps1`, `install-to-device.ps1`, `monitor-build.ps1`, `share-apk.ps1`
  - `project_file_inventory.csv` (~9.8 MB, untracked), `project_structure.txt` (~4.1 MB, untracked)
  - `package-lock.json` (87 bytes empty root lockfile)

### Unity `Assets/`
- `Assets/Editor/`: `BuildScript.cs`, `ReleasePipeline.cs`, `VigMateBrandingSetup.cs`, `VKChessGameViewSetup.cs`, and `VKChessUIBuilder/` (own `VKing.Editor.UIBuilder` `.asmdef`)
- `Assets/VKing/`: `VKing.UI.asmdef`, `Art/GeneratedUI/`, `Art/Splash/`, `Scripts/` (`Components/`, `Core/`, `Navigation/`, `Screens/`)
- `Assets/_Project/`: `Scripts/ChessRealms.asmdef`, `Scenes/`, `Tests/` (`EditMode/`, `PlayMode/`, `QA/`), `Config/`
- `Assets/Plugins/`, `Assets/Resources/`, `Assets/TextMesh Pro/`, `Assets/ThirdParty/`

### Audit Findings
1. **Editor-only script inside runtime assembly**: `Assets/_Project/Scripts/Characters/PieceImportValidator.cs` (`#if UNITY_EDITOR`, `namespace ChessRealms.Characters.Editor`) sits inside `ChessRealms.asmdef` instead of `Assets/Editor/Validation/`.
2. **Duplicate C# class**: `BoardCatalog.cs` exists in both `Assets/_Project/Config/Boards/BoardCatalog.cs` (GUID `59d7c72384a7fc244abec3b4afb753d6`, compiled into `Assembly-CSharp`) and `Assets/_Project/Scripts/Board/BoardCatalog.cs` (GUID `3ebbeefb5cfcb674f99f06d0f2d56c7e`, compiled into `ChessRealms`). Neither GUID is referenced by any scene, prefab, or `.asset`. Preserved without deletion per Rule 2; documented for team review.
3. **Runtime scripts with `#if UNITY_EDITOR` blocks**: `ProxyPieceBuilder.cs` (MonoBehaviour) and `GameManager.cs` (`UnityEditor.EditorApplication.isPlaying = false` inside `#if UNITY_EDITOR`) are valid runtime scripts and remain in place.
4. **Root clutter**: 5 PowerShell build/install scripts and `QUICK-BUILD-GUIDE.md` sit at repository root instead of `Tools/Scripts/` and `Docs/Build/`.
5. **Untracked generated dumps**: `project_file_inventory.csv` (9.8 MB) and `project_structure.txt` (4.1 MB) at root.

---

## 2. Proposed Target Structure (Adapted)

```text
Vk_Chess/
├── Assets/
│   ├── Editor/
│   │   ├── Tools/                 (BuildScript, ReleasePipeline, VigMateBrandingSetup, VKChessGameViewSetup)
│   │   ├── Validation/            (PieceImportValidator)
│   │   └── VKChessUIBuilder/      (preserved with VKChessUIBuilder.asmdef)
│   ├── VKing/                     (preserved — VKing.UI.asmdef, Art, Scripts)
│   ├── _Project/                  (preserved — ChessRealms.asmdef, Scenes, Scripts, Tests)
│   └── Plugins/, Resources/, TextMesh Pro/, ThirdParty/ (preserved)
├── Backend/                       (preserved — MatchService, AdminDashboard, SupabaseSchema, Scripts)
├── Docs/
│   ├── Architecture/
│   ├── Build/                     (QUICK-BUILD-GUIDE.md, BUILD-AND-TEST-GUIDE.md)
│   ├── Phases/
│   ├── QA/
│   └── Release/                   (PRE-RELEASE-CHECKLIST.md, play-store-listing.md, privacy-policy.md, release-notes.md)
├── Tools/
│   └── Scripts/                   (build-and-install.ps1, check-build-status.ps1, install-to-device.ps1, monitor-build.ps1, share-apk.ps1)
├── Builds/                        (preserved)
├── README.md, CONTRIBUTING.md, LICENSE
└── Unity project/solution files
```

---

## 3. File-by-File Migration Table

| Current Path | Proposed Path | Reason | Dependency Risks | Required Reference Updates |
|---|---|---|---|---|
| `build-and-install.ps1` | `Tools/Scripts/build-and-install.ps1` | Group root utility scripts | Low (verify relative paths inside script) | Check internal paths |
| `check-build-status.ps1` | `Tools/Scripts/check-build-status.ps1` | Group root utility scripts | None | None |
| `install-to-device.ps1` | `Tools/Scripts/install-to-device.ps1` | Group root utility scripts | None | None |
| `monitor-build.ps1` | `Tools/Scripts/monitor-build.ps1` | Group root utility scripts | None | None |
| `share-apk.ps1` | `Tools/Scripts/share-apk.ps1` | Group root utility scripts | None | None |
| `QUICK-BUILD-GUIDE.md` | `Docs/Build/QUICK-BUILD-GUIDE.md` | Consolidate build docs | None | None |
| `Docs/BUILD-AND-TEST-GUIDE.md` | `Docs/Build/BUILD-AND-TEST-GUIDE.md` | Consolidate build docs | None | None |
| `Docs/PRE-RELEASE-CHECKLIST.md` | `Docs/Release/PRE-RELEASE-CHECKLIST.md` | Consolidate release docs | String ref in `ReleasePipeline.cs` & `release-notes.md` | Update to `Docs/Release/PRE-RELEASE-CHECKLIST.md` |
| `Assets/_Project/Scripts/Characters/PieceImportValidator.cs` (+ `.meta`) | `Assets/Editor/Validation/PieceImportValidator.cs` (+ `.meta`) | Isolate Editor-only script from runtime `ChessRealms.asmdef` | Low (`Assembly-CSharp-Editor` already references `ChessRealms`) | None (static class, no GUID refs) |
| `Assets/Editor/BuildScript.cs` (+ `.meta`) | `Assets/Editor/Tools/BuildScript.cs` (+ `.meta`) | Organize Editor tools | Low (both in `Assembly-CSharp-Editor`) | None (GUID preserved) |
| `Assets/Editor/ReleasePipeline.cs` (+ `.meta`) | `Assets/Editor/Tools/ReleasePipeline.cs` (+ `.meta`) | Organize Editor tools | Low (`Docs/Release/PRE-RELEASE-CHECKLIST.md` log string) | Update checklist path string |
| `Assets/Editor/VigMateBrandingSetup.cs` (+ `.meta`) | `Assets/Editor/Tools/VigMateBrandingSetup.cs` (+ `.meta`) | Organize Editor tools | Low | None (GUID preserved) |
| `Assets/Editor/VKChessGameViewSetup.cs` (+ `.meta`) | `Assets/Editor/Tools/VKChessGameViewSetup.cs` (+ `.meta`) | Organize Editor tools | Low (`VKChessUIBuilder` invokes via `MenuItem` string) | None |

---

## 4. Files Deliberately Left Untouched & Not Deleted

- `Assets/_Project/Scripts/**` (except `PieceImportValidator.cs`), `Assets/VKing/**`, `Assets/Editor/VKChessUIBuilder/**`: Preserved to avoid disturbing `.asmdef` boundaries, `SpriteGen` paths, and scene/prefab GUIDs.
- `Assets/_Project/Scenes/**`, `Assets/_Project/Tests/**`, `Assets/Plugins/**`, `Assets/TextMesh Pro/**`, `Assets/Resources/**`, `Assets/ThirdParty/**`: Preserved intact.
- `Assets/_Project/Config/Boards/BoardCatalog.cs`: Duplicate of `Assets/_Project/Scripts/Board/BoardCatalog.cs`; not deleted per Rule 2, flagged in report.
- `Assets/VKing/Scripts/Screens/OnboardingScreen.cs`: Unused after onboarding removal; not deleted per Rule 2, flagged in report.
- `Backend/**`, `Builds/**`, `ProjectSettings/**`, `Packages/**`: Preserved intact.
- `project_file_inventory.csv`, `project_structure.txt`, `package-lock.json`: Untracked/root files left untouched or only documented to avoid unintended deletions.

---

## 5. Validation Steps (Per Batch)
1. Compile-check `ChessRealms.csproj`, `VKing.UI.csproj`, `VKing.Editor.UIBuilder.csproj`, `Assembly-CSharp-Editor.csproj`, `Assembly-CSharp.csproj`.
2. Verify `.meta` files and GUIDs are preserved for all moved Unity assets.
3. Verify `Backend/AdminDashboard` (`npm run lint`, `npx tsc --noEmit`, `npm run build`) and `Backend/MatchService` (`npm test`).
4. Verify no broken references or missing scripts in `Assets/_Project/Scenes/*.unity`.

---

## 6. Phase 7 — C# Code Refactoring Plan

### Audit of Large / Mixed-Responsibility C# Files
- **`HomeScreen.cs` (131 lines) & `HomeModeCarousel.cs` (194 lines)**: Note that `VKingHomeDashboard.cs` does not exist in the codebase; the Home Dashboard is already cleanly separated into `HomeScreen.cs` (header binding, mode routing, quick-access handlers) and `HomeModeCarousel.cs` (infinite looping, drag/tap, dot indicators). Left unsplit to avoid unnecessary wrapper classes.
- **`VKChessScreenFactory.cs` (1,224 lines)**: Monolithic static class mixing shared layout helpers with 26 screen builders across 5 domains. Split into `partial static class ScreenFactory` across `VKChessScreenFactory.cs` (core helpers) and `Screens/{SplashAndHome,Gameplay,Social,EconomyShop,System}ScreenBuilder.cs`.
- **`VKChessSpriteGen.cs` (804 lines)**: Mixed texture generation/asset-import plumbing with 24 vector SDF icon/piece definitions. Split into `partial static class SpriteGen` across `VKChessSpriteGen.cs` (texture/import builders) and `VKChessIconSdfs.cs` (SDF primitives and `Draw*` shapes).
- **`VKChessUIComponents.cs`**: Cleaned up leftover `1920` landscape defaults (`Theme.RefW`) and replaced `"♟"` / `"⟳"` placeholder glyphs in `EmptyState` / `LoadingSpinner` with `SpriteGen.IconKing` / `SpriteGen.IconKnight` sprites.
