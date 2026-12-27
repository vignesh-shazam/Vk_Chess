-- Migration 006: ad_ledger table
-- Server-side record of every rewarded-ad reward granted.
-- Used for idempotency (prevent duplicate rewards), daily limit enforcement,
-- and analytics. The service role inserts; players can only read their own rows.

create table if not exists ad_ledger (
  entry_id         uuid primary key,       -- client-generated UUID (idempotency key)
  player_id        uuid not null references profiles(id) on delete cascade,
  ad_unit_id       text not null,
  reward_type      text not null
                     check (reward_type in (
                       'BoardTrial','VirtualCoins','SchedulingToken',
                       'DailyBonus','RemoveAdsCooldown'
                     )),
  item_id          text,                   -- non-null for BoardTrial
  amount           int default 0,
  granted_at       timestamptz default now(),
  created_at       timestamptz default now()
);

-- RLS: players read their own entries; service role inserts
alter table ad_ledger enable row level security;

drop policy if exists "read own ad ledger" on ad_ledger;
create policy "read own ad ledger" on ad_ledger
  for select using (auth.uid() = player_id);

drop policy if exists "service insert ad ledger" on ad_ledger;
create policy "service insert ad ledger" on ad_ledger
  for insert to service_role with check (true);

-- Indices for daily-limit and cooldown queries
create index if not exists idx_ad_ledger_player_type
  on ad_ledger(player_id, reward_type, granted_at desc);

-- View: today's ad counts per player/type (used by daily-limit endpoint)
create or replace view ad_counts_today as
select
  player_id,
  reward_type,
  count(*) as count_today
from ad_ledger
where granted_at >= current_date at time zone 'UTC'
group by player_id, reward_type;
