# Chess Realms 3D

> Realistic 3D chess with cinematic animations, online multiplayer, offline AI, private rooms, scheduled matches, board marketplace and rewarded ads.

**Engine:** Unity 6 LTS | **Platform:** Android (primary), WebGL | **Status:** Phase 01 — Foundation scaffold complete

---

## Quick Start

1. Install **Unity 6 LTS** via Unity Hub.
2. Click **Add** in Unity Hub and browse to this folder.
3. Unity will resolve packages from `Packages/manifest.json` on first open (internet required).
4. After packages resolve, follow the setup steps in `Docs/Phases/Phase01-Completion-Report.md`.
5. Open `Window > General > Test Runner > EditMode` and run all tests.

## Project Structure

```
Assets/_Project/Scripts/   C# source — namespaced under ChessRealms.*
Assets/_Project/Scenes/    Scene stubs (Bootstrap, MainMenu, Gameplay…)
Assets/_Project/Tests/     Edit Mode and Play Mode test suites
Assets/_Project/Config/    ScriptableObject config assets (create in Editor)
Backend/                   Match server, Supabase schema, Admin dashboard
Docs/                      Architecture, coding standards, phase reports
```

## Development Phases

See `Docs/Phases/Phase-Gate-Checklist.md` for the 20-phase roadmap and current status.

## Documentation

| Document | Location |
|---|---|
| Architecture overview | `Docs/Architecture/01-Architecture-Overview.md` |
| Coding standards | `Docs/Architecture/02-Coding-Standards.md` |
| Asset licensing log | `Docs/Architecture/03-Asset-Licensing-Log.md` |
| Phase gate checklist | `Docs/Phases/Phase-Gate-Checklist.md` |
| Phase 01 report | `Docs/Phases/Phase01-Completion-Report.md` |

## Security Notes

- Never commit API keys, OAuth secrets, or service passwords.
- `GameConfig.asset` holds placeholder URLs — supply real values via environment/secrets manager at build time.
- Server validates all online moves, ad rewards, and purchase receipts. The client is never trusted for these.

---

*Chess Realms 3D — Planning baseline. Final branding, budgets and release dates require project-owner approval.*
