-- Migration 005: player_inventory table
-- Stores board theme ownership records per player.
-- Linked to match_records for purchase verification audit trail.

create table if not exists player_inventory (
  id              uuid primary key default gen_random_uuid(),
  player_id       uuid not null references profiles(id) on delete cascade,
  item_id         text not null,            -- matches BoardThemeData.ThemeId
  ownership_state text not null default 'Owned'
                    check (ownership_state in ('Owned','TrialActive','Equipped')),
  purchase_token  text,                     -- Google Play purchase token
  trial_expires_at timestamptz,
  acquired_at     timestamptz default now(),
  updated_at      timestamptz default now(),

  -- One row per player per item
  unique (player_id, item_id)
);

-- RLS: players read and update only their own inventory
alter table player_inventory enable row level security;

drop policy if exists "read own inventory" on player_inventory;
create policy "read own inventory" on player_inventory
  for select using (auth.uid() = player_id);

-- Only backend (service role) can insert — prevents client-side grant fraud
drop policy if exists "service insert" on player_inventory;
create policy "service insert" on player_inventory
  for insert to service_role with check (true);

-- Players can update equipped state (equip/unequip)
drop policy if exists "player update equipped" on player_inventory;
create policy "player update equipped" on player_inventory
  for update using (auth.uid() = player_id)
  with check (auth.uid() = player_id);

-- Index for fast player lookups
create index if not exists idx_inventory_player
  on player_inventory(player_id);

-- Auto-update updated_at
drop trigger if exists inventory_updated_at on player_inventory;
create trigger inventory_updated_at
  before update on player_inventory
  for each row execute function update_updated_at();

-- ------------------------------------------------------------------ --
-- Seed: grant Classic Wood (free default) to all existing players
-- Run once after migration; safe to re-run (ON CONFLICT DO NOTHING).
-- ------------------------------------------------------------------ --
insert into player_inventory (player_id, item_id, ownership_state)
select id, 'classic_wood', 'Owned'
from   profiles
on conflict (player_id, item_id) do nothing;
