# Phase 07 — Authentication & Player Profile: Completion Report

**Phase:** 07 | **Status:** Code complete — Supabase + Google OAuth require owner action
**Date:** 2026-12-21

---

## Implementation Summary

Phase 07 delivers the full identity and profile system:

- **Guest play** — instant start with locally-generated UUID, persisted guest name, no network required.
- **Google Sign-In** — wired stub with correct state machine; replace TODO sections with Supabase OAuth + Google Sign-In Unity Plugin.
- **Session restore** — on app launch, restores JWT token from PlayerPrefs or falls back to guest.
- **Token refresh** — transparent background refresh; app stays signed in across launches.
- **Guest → Account linking** — upgrades a guest session to a full account without losing progress.
- **Sign-out** — clears tokens, auto-starts a guest session so offline play remains available.
- **Account deletion** — stub with correct signature; requires Supabase Edge Function server-side.
- **Player profile** — `PlayerProfile` model, `ProfileService` with Supabase fetch + local PlayerPrefs cache for offline display.
- **Display name and avatar validation** — length, character set, server update stub.
- **MockAuthService** — full in-memory mock for testing without network or Unity scene.
- **28 Edit Mode tests** covering all state transitions, profile validation, and cache round-trips.

---

## Files Created

**Auth** (`Scripts/Auth/`)

| File | Purpose |
|---|---|
| `AuthState.cs` | `AuthState` enum + `AuthSession` immutable record |
| `IAuthService.cs` | Interface — guest, Google, refresh, sign-out, link, delete |
| `AuthService.cs` | Supabase-backed implementation with correct state machine (TODOs for SDK calls) |
| `AuthManager.cs` | MonoBehaviour singleton façade — initialises on Bootstrap, exposes `Auth` + `Profile` |
| `MockAuthService.cs` | In-memory test double — configurable outcomes, no Unity/network deps |

**Profile** (`Scripts/Profile/`)

| File | Purpose |
|---|---|
| `ProfileService.cs` | Load/cache/update profile from Supabase; offline cache via PlayerPrefs JSON |

**Data** (`Scripts/Data/Profile/`)

| File | Purpose |
|---|---|
| `PlayerProfile.cs` | Runtime profile model + serialisable cache struct |

**Modified**

| File | Changes |
|---|---|
| `Core/AppEvents.cs` | Added auth events (StateChanged, Ready, SignedIn, Guest, SignedOut) + profile events (Loaded, Updated) |

**Tests**

| File | Tests |
|---|---|
| `Tests/EditMode/Phase07_AuthProfileTests.cs` | 28 tests |

---

## Owner Actions Required

### Supabase setup
1. Create a Supabase project at `supabase.com`.
2. Enable **Google** as an OAuth provider in Authentication → Providers.
3. Create the `profiles` table (see `Backend/SupabaseSchema/`).
4. Set `SupabaseUrl` and `SupabaseAnonKey` in `GameConfig.asset`.
5. Install **supabase-csharp** (MIT license) — add `.dll` to `Assets/ThirdParty/`.

### Google Sign-In
1. Configure an OAuth 2.0 client ID in Google Cloud Console.
2. Add the client ID to Supabase's Google provider settings.
3. Install **Google Sign-In for Unity** plugin.
4. Replace the TODO block in `AuthService.SignInWithGoogleAsync`.

### Account deletion Edge Function
1. Write a Supabase Edge Function that deletes `auth.users` for the calling user.
2. Call it from `AuthService.DeleteAccountAsync`.

### Supabase `profiles` table schema
```sql
create table profiles (
  id           uuid primary key references auth.users(id) on delete cascade,
  username     text unique not null,
  display_name text not null,
  avatar_url   text,
  avatar_local_id text,
  games_played int default 0,
  games_won    int default 0,
  games_lost   int default 0,
  games_drawn  int default 0,
  rating       int default 1200,
  rating_peak  int default 1200,
  created_at   timestamptz default now()
);
-- RLS: users can only read/update their own row
alter table profiles enable row level security;
create policy "own profile" on profiles
  using (auth.uid() = id)
  with check (auth.uid() = id);
```

---

## Tests Run

| Suite | Tests | Status |
|---|---|---|
| Phase01–Phase06 | 117 | ⏳ |
| Phase07_AuthProfileTests | 28 | ⏳ |
| **Total** | **145** | |

---

## Manual QA Steps

- [ ] All 145 tests pass
- [ ] App launches → guest session starts automatically, no sign-in prompt
- [ ] Guest name shown in profile screen
- [ ] "Sign in with Google" button opens consent screen (after SDK integration)
- [ ] After Google sign-in, profile loads with correct display name
- [ ] Display name update: empty → error shown; valid → updated immediately
- [ ] Sign-out → returns to guest, offline play still works
- [ ] Kill app, relaunch → session restored (token or guest)
- [ ] Guest play → Sign in with Google → progress linked, no data loss
- [ ] Token expiry → silent refresh, user not logged out
- [ ] Network offline → cached profile displayed, no crash

---

## Known Issues

| ID | Issue | Severity | Resolution |
|---|---|---|---|
| KI-025 | Google Sign-In is a stub — returns null until SDK integrated | High (Blocker for full auth) | Owner action — integrate SDK |
| KI-026 | Account deletion is a stub — requires Supabase Edge Function | Medium | Phase 17 / before Play Store |
| KI-027 | Access token stored in PlayerPrefs — should use Android Keystore for production | Medium | Phase 18 security hardening |
| KI-028 | No username uniqueness check on client — relies on server UNIQUE constraint | Low | Correct by design |

---

## Phase Acceptance Checklist

- [x] `AuthState` enum with all required states
- [x] `AuthSession` immutable record — guest and full user
- [x] `IAuthService` interface — guest, Google, refresh, sign-out, link, delete
- [x] `AuthService` — correct state machine, all methods wired (stubs for SDK calls)
- [x] `AuthManager` — singleton, Bootstrap lifecycle, auto-guest fallback
- [x] `MockAuthService` — configurable test double
- [x] `PlayerProfile` model + `PlayerProfileCache` serialisable struct
- [x] `ProfileService` — load, cache, update display name, update avatar
- [x] Display name validation (empty, too short, too long, invalid chars)
- [x] Auth + profile events added to AppEvents
- [x] 28 Edit Mode tests
- [ ] Supabase project created + `profiles` table created (owner action)
- [ ] Google OAuth configured (owner action)
- [ ] Google Sign-In Unity Plugin integrated (owner action)
- [ ] All 145 tests pass in Test Runner (owner action)

---

## Suggested Git Commit Message

```
[Phase07] Add authentication and player profile -- auth service, profile, mock, 28 tests

- AuthState/AuthSession: state enum and immutable session record
- IAuthService: interface for guest, Google OAuth, refresh, sign-out, link, delete
- AuthService: Supabase-backed implementation with correct state machine (SDK stubs)
- AuthManager: MonoBehaviour singleton, Bootstrap lifecycle, auto-guest fallback
- MockAuthService: in-memory test double with configurable outcomes
- PlayerProfile + PlayerProfileCache: runtime model and JSON-serialisable cache
- ProfileService: load/cache/update from Supabase, offline fallback to PlayerPrefs cache
- AppEvents: auth state/ready/sign-in/guest/sign-out + profile loaded/updated events
- 28 Phase 07 Edit Mode tests
BLOCKER: Google Sign-In SDK and Supabase project require owner setup
```
