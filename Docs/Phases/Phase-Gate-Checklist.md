# Chess Realms 3D — Phase Gate Checklist

Each phase must satisfy all items in this checklist before being marked complete.
Record actual test results and build evidence — never mark a phase done based only on code generation.

---

## Universal Phase Gate (applies to every phase)

- [ ] Implementation matches the phase scope; nothing outside scope was added
- [ ] All prior phases remain buildable and functional
- [ ] All new tests pass; no existing tests regressed
- [ ] A working build exists (or build attempt was recorded with known errors)
- [ ] Git commit message follows `[PhaseNN] description` format
- [ ] Phase tagged in git: `phase-NN-complete`
- [ ] Phase completion report filed in `Docs/Phases/`
- [ ] No hardcoded secrets
- [ ] No unlicensed assets added
- [ ] Known issues documented

---

## Phase Status

| Phase | Title | Status | Completion Date | Notes |
|---|---|---|---|---|
| 01 | Project Foundation & Architecture | 🟡 Scaffold ready | 2026-12-21 | Requires Unity Editor import and test run |
| 02 | 3D Chess Character Asset Pipeline | 🟡 Pipeline complete | 2026-12-21 | BLOCKER: real 3D assets must be sourced by owner |
| 03 | Board & Environment Pipeline | 🟡 Code complete | 2026-12-21 | Pending material creation and scene wiring in Unity Editor |
| 04 | Animation System | 🟡 Code complete | 2026-12-21 | Full integration pending real animated prefabs (Phase 02 blocker) |
| 05 | Chess Rules & Game State | 🟡 Code complete | 2026-12-21 | 42 tests defined — run all 95 in Unity Test Runner |
| 06 | Offline AI & Local Play | 🟡 Code complete | 2026-12-21 | BLOCKER: Stockfish binary requires owner action (GPL-3.0) |
| 07 | Authentication & Player Profile | 🟡 Code complete | 2026-12-21 | Supabase project + Google Sign-In SDK require owner setup |
| 08 | Online Matchmaking | 🟡 Code complete | 2026-12-21 | chess.js install + backend deploy required |
| 09 | Private Rooms | 🟡 Code complete | 2026-12-21 | Backend integration with RoomManager pending |
| 10 | Scheduled Matches | 🟡 Code complete | 2026-12-21 | Supabase table + FCM push notifications required |
| 11 | Board Marketplace & Inventory | 🟡 Code complete | 2026-12-21 | Supabase table + BoardCatalog asset required |
| 12 | Rewarded Ads & Reward Economy | 🟡 Code complete | 2026-12-21 | AdMob SDK + ad unit IDs + UMP consent required |
| 13 | In-App Purchases | ⬜ Not started | — | |
| 14 | Competitive & Tournament Features | ⬜ Not started | — | |
| 15 | Friends & Social Features | ⬜ Not started | — | |
| 16 | Graphics & Performance Optimization | ⬜ Not started | — | |
| 17 | Backend & Admin Dashboard | ⬜ Not started | — | |
| 18 | End-to-End QA, Security & Compliance | ⬜ Not started | — | |
| 19 | Release Candidate & Closed Beta | ⬜ Not started | — | |
| 20 | Google Play Store Production Launch | ⬜ Not started | — | |

**Status legend:** ⬜ Not started | 🟡 In progress | 🟢 Complete | 🔴 Blocked

---

## Blockers Tracking

| ID | Phase | Blocker | Owner | Resolution |
|---|---|---|---|---|
| BLK-001 | 01 | Unity Editor not yet opened; tests not run | Project owner | Open in Unity Hub |
| BLK-002 | 06 | Stockfish GPL compliance plan needed | Project owner | Phase 06 |
| BLK-003 | 07 | Google OAuth client ID needed | Project owner | Phase 07 |
| BLK-004 | 08 | Backend hosting environment not provisioned | Project owner | Phase 08 |
| BLK-005 | 12 | AdMob account and ad unit IDs needed | Project owner | Phase 12 |
| BLK-006 | 13 | Google Play Console account needed | Project owner | Phase 13 |
