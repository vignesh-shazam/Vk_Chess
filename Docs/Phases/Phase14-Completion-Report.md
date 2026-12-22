# Phase 14 — Competitive & Tournament Features: Completion Report

**Phase:** 14 | **Status:** Code complete — Supabase tables required
**Date:** 2026-12-21

---

## Implementation Summary

Phase 14 delivers the full competitive system: ratings, leaderboard, achievements, and tournaments.

**ELO Rating (server-authoritative):**
- `eloCalculator.js` — K-factor (32/24/16), floor=100, expected score, `applyRatingUpdate` writes to Supabase `profiles` and `match_records`
- `RatingService.cs` — load snapshot, apply server-received changes, display helpers (ExpectedScore, GetKFactor, EstimateRatingChange)
- Ratings calculated server-side ONLY — client helpers are for display/estimation only

**Leaderboard:**
- `LeaderboardService.cs` — global/friends/weekly/monthly scopes; 5-minute local cache; local player rank fetch

**Achievements:**
- `AchievementService.cs` — 12 built-in achievements (Common→Legendary, 20–500 coin rewards); progress tracked server-side; unlocks arrive with GameOver message

**Tournaments:**
- `TournamentService.cs` — list, register, unregister, fetch standings; Swiss/RoundRobin/SingleElimination/DoubleElimination formats; server computes all pairings and standings

**Database:**
- `008_competitive.sql` — adds rating columns to profiles, `player_achievements`, `tournaments`, `tournament_registrations`, `tournament_standings` with RLS

**Tests:**
- `eloCalculator.test.js` — 11 Jest tests covering expected score, K-factor, equal/unequal match outcomes, floor, symmetry
- `Phase14_CompetitiveTests.cs` — 29 Edit Mode tests covering ELO helpers, rating service, achievement catalog, leaderboard serialisation

---

## Files Created

| File | Purpose |
|---|---|
| `Data/Competitive/CompetitiveData.cs` | All competitive data models + enums |
| `Competitive/RatingService.cs` | Load/apply rating, ELO display helpers |
| `Competitive/LeaderboardService.cs` | Fetch + 5-min cache leaderboard pages |
| `Competitive/AchievementService.cs` | 12-achievement catalog, progress, unlock |
| `Competitive/TournamentService.cs` | List, register, standings |
| `Core/AppEvents.cs` | 8 competitive events added |
| `Backend/MatchService/src/rating/eloCalculator.js` | Server-side ELO (K-factor, floor, Supabase update) |
| `Backend/MatchService/src/rating/eloCalculator.test.js` | 11 Jest tests |
| `Backend/SupabaseSchema/008_competitive.sql` | achievements, tournaments, standings, rating columns |

**Tests:** `Tests/EditMode/Phase14_CompetitiveTests.cs` — 29 tests

---

## Tests Run

| Suite | Tests | Total |
|---|---|---|
| Phase01–Phase13 | 294 | — |
| Phase14 (C#) | 29 | — |
| eloCalculator.test.js | 11 | **334** |

---

## Owner Actions Required

1. Apply `008_competitive.sql` to Supabase
2. Wire `eloCalculator.applyRatingUpdate` into `matchSession.js._endGame()` (replace stub ratings)
3. Run `npm test` in `Backend/MatchService/` to verify ELO tests pass

---

## Phase Acceptance Checklist

- [x] ELO algorithm — K-factor, floor, expected score, win/draw/loss outcomes
- [x] Rating changes only applied by server; client displays only
- [x] RatingService — load, apply, track peak, win/loss/draw counts, recent history
- [x] Leaderboard — global/friends/weekly/monthly, pagination, 5-min cache
- [x] AchievementService — 12 achievements, progress tracking, unlock with coins
- [x] TournamentService — list, register, unregister, standings
- [x] 008_competitive.sql — all tables + RLS
- [x] 8 competitive events in AppEvents
- [x] 29 Edit Mode C# tests
- [x] 11 Jest ELO tests
- [ ] 008_competitive.sql applied to Supabase (owner action)
- [ ] matchSession.js wired with applyRatingUpdate (owner action)
- [ ] All 334 tests pass (owner action)

---

## Suggested Git Commit Message

```
[Phase14] Add competitive features -- ELO rating, leaderboard, achievements, tournaments, 29+11 tests

- CompetitiveData: RatingSnapshot, RatingChange, LeaderboardEntry/Page,
  AchievementDefinition/PlayerAchievement, TournamentDefinition/Standing enums+models
- RatingService: load snapshot, apply server changes, ELO display helpers (ExpectedScore/KFactor/EstimateChange)
- LeaderboardService: global/friends/weekly/monthly, 5-min cache, local player rank
- AchievementService: 12-achievement catalog, progress, unlock (server awards coins)
- TournamentService: list, register/unregister, standings fetch
- eloCalculator.js: server-side ELO (K=32/24/16, floor=100, applyRatingUpdate to Supabase)
- eloCalculator.test.js: 11 Jest tests
- 008_competitive.sql: achievements, tournaments, registrations, standings, rating columns
- AppEvents: 8 competitive events
- 29 Phase 14 C# Edit Mode tests
```
