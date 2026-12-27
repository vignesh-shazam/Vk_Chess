-- Migration 009: social features schema
-- Friends, chat presence, block/report tables.

-- ------------------------------------------------------------------ --
-- Friend requests + friendships
-- ------------------------------------------------------------------ --
create table if not exists friend_requests (
  request_id      uuid primary key default gen_random_uuid(),
  sender_id       uuid not null references profiles(id) on delete cascade,
  recipient_id    uuid not null references profiles(id) on delete cascade,
  status          text not null default 'Pending'
                    check (status in ('Pending','Accepted','Declined','Cancelled','Blocked')),
  sent_at         timestamptz default now(),
  updated_at      timestamptz default now(),
  constraint no_self_request check (sender_id != recipient_id),
  unique (sender_id, recipient_id)
);

alter table friend_requests enable row level security;

drop policy if exists "read own friend requests" on friend_requests;
create policy "read own friend requests" on friend_requests
  for select using (auth.uid() = sender_id or auth.uid() = recipient_id);

drop policy if exists "sender insert request" on friend_requests;
create policy "sender insert request" on friend_requests
  for insert with check (auth.uid() = sender_id);

drop policy if exists "parties update request" on friend_requests;
create policy "parties update request" on friend_requests
  for update using (auth.uid() = sender_id or auth.uid() = recipient_id);

create index if not exists idx_friend_requests_recipient
  on friend_requests(recipient_id, status);
create index if not exists idx_friend_requests_sender
  on friend_requests(sender_id, status);

-- ------------------------------------------------------------------ --
-- Block list
-- ------------------------------------------------------------------ --
create table if not exists player_blocks (
  id              uuid primary key default gen_random_uuid(),
  blocker_id      uuid not null references profiles(id) on delete cascade,
  blocked_id      uuid not null references profiles(id) on delete cascade,
  created_at      timestamptz default now(),
  unique (blocker_id, blocked_id),
  constraint no_self_block check (blocker_id != blocked_id)
);

alter table player_blocks enable row level security;

drop policy if exists "manage own blocks" on player_blocks;
create policy "manage own blocks" on player_blocks
  for all using (auth.uid() = blocker_id);

-- Blocked player cannot see blocker profile -- enforced at API level

-- ------------------------------------------------------------------ --
-- Player reports (abuse reporting)
-- ------------------------------------------------------------------ --
create table if not exists player_reports (
  report_id         uuid primary key default gen_random_uuid(),
  reporter_id       uuid not null references profiles(id) on delete cascade,
  reported_id       uuid not null references profiles(id) on delete cascade,
  reason            text not null
                      check (reason in ('Cheating','Harassment','InappropriateName','Spam','Other')),
  details           text,
  match_id          uuid,
  status            text not null default 'Pending'
                      check (status in ('Pending','Reviewed','Dismissed','ActionTaken')),
  created_at        timestamptz default now(),
  reviewed_at       timestamptz,
  reviewer_id       uuid,  -- admin who reviewed (Phase 17)
  constraint no_self_report check (reporter_id != reported_id)
);

alter table player_reports enable row level security;

drop policy if exists "reporter insert" on player_reports;
create policy "reporter insert" on player_reports
  for insert with check (auth.uid() = reporter_id);

drop policy if exists "reporter read own" on player_reports;
create policy "reporter read own" on player_reports
  for select using (auth.uid() = reporter_id);

-- Admin can read/update all reports (Phase 17 adds admin role check)
create index if not exists idx_reports_reported
  on player_reports(reported_id, created_at desc);
create index if not exists idx_reports_status
  on player_reports(status, created_at desc);

-- ------------------------------------------------------------------ --
-- Presence (updated via Supabase Realtime on connect/disconnect)
-- ------------------------------------------------------------------ --
create table if not exists player_presence (
  player_id    uuid primary key references profiles(id) on delete cascade,
  status       text not null default 'Offline'
                 check (status in ('Offline','Online','InGame','Away')),
  updated_at   timestamptz default now()
);

alter table player_presence enable row level security;

drop policy if exists "read all presence" on player_presence;
create policy "read all presence" on player_presence
  for select using (true);

drop policy if exists "update own presence" on player_presence;
create policy "update own presence" on player_presence
  for all using (auth.uid() = player_id);
