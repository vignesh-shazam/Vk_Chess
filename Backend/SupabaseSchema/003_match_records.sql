-- Migration 003: match_records table
-- Stores completed online match results.
-- Applied after 001_profiles.sql.

create table if not exists match_records (
  match_id          uuid primary key default gen_random_uuid(),
  white_player_id   uuid not null references profiles(id) on delete restrict,
  black_player_id   uuid not null references profiles(id) on delete restrict,
  time_control      text not null,
  final_fen         text,
  move_history_uci  text,
  result            text not null,   -- 'WhiteWins' | 'BlackWins' | 'Draw' | 'Stalemate'
  end_reason        text not null,   -- 'checkmate' | 'timeout' | 'resign' | 'draw' | 'abandoned'
  winner_player_id  uuid,
  white_rating_before int default 1200,
  black_rating_before int default 1200,
  white_rating_after  int default 1200,
  black_rating_after  int default 1200,
  started_at        timestamptz default now(),
  ended_at          timestamptz
);

-- Players can read their own match records
alter table match_records enable row level security;

drop policy if exists "read own matches" on match_records;
create policy "read own matches" on match_records
  for select
  using (
    auth.uid() = white_player_id or
    auth.uid() = black_player_id
  );

-- Only the service role can insert/update (match service uses service role key)
drop policy if exists "service insert" on match_records;
create policy "service insert" on match_records
  for insert
  to service_role
  with check (true);  -- restricted to service_role

-- Indices for profile history queries
create index if not exists idx_match_white on match_records(white_player_id);
create index if not exists idx_match_black on match_records(black_player_id);
create index if not exists idx_match_ended  on match_records(ended_at desc);
