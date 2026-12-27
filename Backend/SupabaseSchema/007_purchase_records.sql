-- Migration 007: purchase_records table
-- Authoritative ledger of all verified in-app purchases.
-- Inserted by the backend verify-purchase endpoint after Google Play API confirmation.
-- Clients never insert here directly.

create table if not exists purchase_records (
  id               uuid primary key default gen_random_uuid(),
  transaction_id   text unique not null,     -- Google Play order ID (idempotency key)
  product_id       text not null,
  player_id        uuid not null references profiles(id) on delete cascade,
  state            text not null default 'Purchased'
                     check (state in ('Purchased','Pending','Failed','Refunded','Revoked')),
  purchase_token   text,                     -- Google Play purchase token
  server_verified  bool default false,
  acknowledged_at  timestamptz,
  purchased_at     timestamptz default now(),
  created_at       timestamptz default now()
);

-- RLS: players can read their own purchase history
alter table purchase_records enable row level security;

drop policy if exists "read own purchases" on purchase_records;
create policy "read own purchases" on purchase_records
  for select using (auth.uid() = player_id);

-- Only service role inserts (verify-purchase endpoint)
drop policy if exists "service insert purchases" on purchase_records;
create policy "service insert purchases" on purchase_records
  for insert to service_role with check (true);

-- Service role can update (acknowledge, refund, revoke)
drop policy if exists "service update purchases" on purchase_records;
create policy "service update purchases" on purchase_records
  for update to service_role using (true) with check (true);

-- Indices
create index if not exists idx_purchase_player
  on purchase_records(player_id, purchased_at desc);
create index if not exists idx_purchase_product
  on purchase_records(player_id, product_id);

-- Auto-update trigger reuses update_updated_at() from migration 004
