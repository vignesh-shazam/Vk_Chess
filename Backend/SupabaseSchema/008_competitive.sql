-- Migration 008: competitive features schema additions
-- Adds tournament tables and achievement tables.
-- Rating columns already exist in profiles (from 001_profiles.sql).
-- This migration adds the missing competitive columns if not present.

-- ------------------------------------------------------------------ --
-- Ensure profiles has rating columns (idempotent)
-- ------------------------------------------------------------------ --
alter table profiles
  add column if not exists rating        int default 1200,
  add column if not exists rating_peak   int default 1200,
  add column if not exists games_played  int default 0,
  add column if not exists games_won     int default 0,
  add column if not exists games_lost    int default 0,
  add column if not exists games_drawn   int default 0;

-- Index for leaderboard queries
create index if not exists idx_profiles_rating
  on profiles(rating desc);

-- ------------------------------------------------------------------ --
-- Achievements
-- ------------------------------------------------------------------ --
create table if not exists player_achievements (
  id              uuid primary key default gen_random_uuid(),
  player_id       uuid not null references profiles(id) on delete cascade,
  achievement_id  text not null,
  is_unlocked     bool default false,
  progress        int  default 0,
  target          int  default 1,
  unlocked_at     timestamptz,
  created_at      timestamptz default now(),
  unique (player_id, achievement_id)
);

alter table player_achievements enable row level security;

drop policy if exists "read own achievements" on player_achievements;
create policy "read own achievements" on player_achievements
  for select using (auth.uid() = player_id);

drop policy if exists "service upsert achievements" on player_achievements;
create policy "service upsert achievements" on player_achievements
  for all to service_role using (true) with check (true);

create index if not exists idx_achievements_player
  on player_achievements(player_id);

-- ------------------------------------------------------------------ --
-- Tournaments
-- ------------------------------------------------------------------ --
create table if not exists tournaments (
  tournament_id      uuid primary key default gen_random_uuid(),
  name               text not null,
  description        text,
  status             text not null default 'Upcoming'
                       check (status in ('Upcoming','Registering','Active','Completed','Cancelled')),
  format             text not null default 'Swiss'
                       check (format in ('Swiss','RoundRobin','SingleElimination','DoubleElimination')),
  time_control       text not null default 'Blitz5',
  max_players        int  default 16,
  prize_coins        int  default 0,
  starts_at          timestamptz not null,
  ends_at            timestamptz,
  created_at         timestamptz default now()
);

alter table tournaments enable row level security;

drop policy if exists "read all tournaments" on tournaments;
create policy "read all tournaments" on tournaments
  for select using (true);

drop policy if exists "service manage tournaments" on tournaments;
create policy "service manage tournaments" on tournaments
  for all to service_role using (true) with check (true);

-- Tournament registrations
create table if not exists tournament_registrations (
  id              uuid primary key default gen_random_uuid(),
  tournament_id   uuid not null references tournaments(tournament_id) on delete cascade,
  player_id       uuid not null references profiles(id) on delete cascade,
  registered_at   timestamptz default now(),
  unique (tournament_id, player_id)
);

alter table tournament_registrations enable row level security;

drop policy if exists "read registrations" on tournament_registrations;
create policy "read registrations" on tournament_registrations
  for select using (true);

drop policy if exists "player register" on tournament_registrations;
create policy "player register" on tournament_registrations
  for insert with check (auth.uid() = player_id);

drop policy if exists "player unregister" on tournament_registrations;
create policy "player unregister" on tournament_registrations
  for delete using (auth.uid() = player_id);

-- Tournament standings (computed by backend after each round)
create table if not exists tournament_standings (
  id              uuid primary key default gen_random_uuid(),
  tournament_id   uuid not null references tournaments(tournament_id) on delete cascade,
  player_id       uuid not null references profiles(id) on delete cascade,
  rank            int  default 0,
  points          real default 0,
  games_played    int  default 0,
  wins            int  default 0,
  losses          int  default 0,
  draws           int  default 0,
  updated_at      timestamptz default now(),
  unique (tournament_id, player_id)
);

alter table tournament_standings enable row level security;

drop policy if exists "read standings" on tournament_standings;
create policy "read standings" on tournament_standings
  for select using (true);

drop policy if exists "service update standings" on tournament_standings;
create policy "service update standings" on tournament_standings
  for all to service_role using (true) with check (true);
