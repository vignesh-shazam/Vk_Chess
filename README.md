# VigMate
> **Think Smart. Play Legendary.**
>
> Premium 3D chess — cinematic animations, online multiplayer, offline AI, private rooms,
> scheduled matches, board marketplace and rewarded ads.

**Engine:** Unity 6 LTS | **Platform:** Android (primary), WebGL | **Package ID:** `com.vigmate.chess`

---

## Quick Start

1. Install **Unity 6 LTS** via Unity Hub.
2. Click **Add** in Unity Hub and browse to this folder.
3. Unity will resolve packages from `Packages/manifest.json` on first open (internet required).
4. After packages resolve, follow the setup steps in `Docs/Phases/Phase01-Completion-Report.md`.
5. Open `Window > General > Test Runner > EditMode` and run all tests.

## Branding Assets

| Asset | Location | Dimensions |
|---|---|---|
| APK Icon (source) | `Assets/_Project/Art/Branding/VigMate_APK_Icon.png` | 675 x 685 px |
| Logo (source) | `Assets/_Project/Art/Branding/VigMate_Logo.png` | 770 x 650 px |

See `Docs/Architecture/05-Branding-Guide.md` for icon configuration instructions.

## Build

Inside Unity, use the **Build VigMate** menu:

```
Build VigMate  ->  Android Debug APK      (sideload + USB debug)
Build VigMate  ->  Android Release APK   (signed release)
Build VigMate  ->  Android AAB            (Play Store upload)
```

Output: `Builds/Android/VigMate_vX.X.X_debug.apk`

## Project Structure

```
Assets/_Project/Scripts/      C# source -- namespaced under ChessRealms.*
Assets/_Project/Scenes/       Scenes (Bootstrap, MainMenu, Gameplay...)
Assets/_Project/Tests/        Edit Mode and Play Mode test suites
Assets/_Project/Config/       ScriptableObject config assets
Assets/_Project/Art/Branding/ VigMate icon and logo source assets
Backend/                      Match server, Supabase schema, Admin dashboard
Docs/                         Architecture, coding standards, phase reports
```

## Development Phases

See `Docs/Phases/Phase-Gate-Checklist.md` for the 20-phase roadmap and current status.
Phases 01-15 complete. Currently in Phase 16.

## Documentation

| Document | Location |
|---|---|
| Architecture overview | `Docs/Architecture/01-Architecture-Overview.md` |
| Coding standards | `Docs/Architecture/02-Coding-Standards.md` |
| Asset licensing log | `Docs/Architecture/03-Asset-Licensing-Log.md` |
| **Branding guide** | `Docs/Architecture/05-Branding-Guide.md` |
| Phase gate checklist | `Docs/Phases/Phase-Gate-Checklist.md` |

## Security Notes

- Never commit API keys, OAuth secrets, or service passwords.
- `GameConfig.asset` holds placeholder URLs -- supply real values via secrets manager at build time.
- Server validates all online moves, ad rewards, and purchase receipts.

---

*VigMate -- Think Smart. Play Legendary.*
