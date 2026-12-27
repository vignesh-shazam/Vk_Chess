-- Migration 004: scheduled_invites table
-- Stores scheduled match invitations between players.

create table if not exists scheduled_invites (
  invite_id              uuid primary key default gen_random_uuid(),
  host_player_id         uuid not null references profiles(id) on delete cascade,
  guest_player_id        uuid not null references profiles(id) on delete cascade,
  scheduled_at           timestamptz not null,
  host_timezone          text not null default 'UTC',
  guest_timezone         text,
  time_control           text not null default 'Blitz5',
  status                 text not null default 'Pending'
                           check (status in (
                             'Pending','Accepted','Declined',
                             'Rescheduled','Cancelled','Expired','Completed'
                           )),
  lobby_open_minutes_before  int default 10,
  lobby_expiry_minutes_after int default 30,
  match_id               uuid,          -- set when match_records row is created
  reschedule_note        text,
  created_at             timestamptz default now(),
  updated_at             timestamptz default now(),

  -- Prevent scheduling with yourself
  constraint no_self_invite check (host_player_id != guest_player_id)
);

-- RLS: players can read invites they are part of
alter table scheduled_invites enable row level security;

drop policy if exists "read own invites" on scheduled_invites;
create policy "read own invites" on scheduled_invites
  for select
  using (
    auth.uid() = host_player_id or
    auth.uid() = guest_player_id
  );

-- Host can create invites
drop policy if exists "host insert" on scheduled_invites;
create policy "host insert" on scheduled_invites
  for insert
  with check (auth.uid() = host_player_id);

-- Either party can update (accept/decline/reschedule/cancel)
drop policy if exists "parties update" on scheduled_invites;
create policy "parties update" on scheduled_invites
  for update
  using (
    auth.uid() = host_player_id or
    auth.uid() = guest_player_id
  );

-- Indices for upcoming-invites queries
create index if not exists idx_invite_host
  on scheduled_invites(host_player_id, scheduled_at);
create index if not exists idx_invite_guest
  on scheduled_invites(guest_player_id, scheduled_at);
create index if not exists idx_invite_status
  on scheduled_invites(status, scheduled_at);

-- Auto-update updated_at on change
create or replace function update_updated_at()
returns trigger language plpgsql as $$
begin
  new.updated_at = now();
  return new;
end;
$$;

drop trigger if exists scheduled_invites_updated_at on scheduled_invites;
create trigger scheduled_invites_updated_at
  before update on scheduled_invites
  for each row execute function update_updated_at();
