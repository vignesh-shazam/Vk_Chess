-- Migration 010: admin dashboard support
-- Adds is_admin, is_banned to profiles and creates admin_audit_log.

alter table profiles
  add column if not exists is_admin  bool default false,
  add column if not exists is_banned bool default false;

-- Mark specific users as admin (replace with real admin user ID)
-- update profiles set is_admin = true where id = 'YOUR_ADMIN_USER_UUID';

-- Audit log for all admin actions
create table if not exists admin_audit_log (
  id         uuid primary key default gen_random_uuid(),
  admin_id   uuid references profiles(id) on delete set null,
  action     text not null,
  target_id  text,
  metadata   jsonb,
  created_at timestamptz default now()
);

alter table admin_audit_log enable row level security;

-- Only admins can read the audit log
drop policy if exists "admin read audit log" on admin_audit_log;
create policy "admin read audit log" on admin_audit_log
  for select using (
    exists (select 1 from profiles where id = auth.uid() and is_admin = true)
  );

-- Service role inserts
drop policy if exists "service insert audit log" on admin_audit_log;
create policy "service insert audit log" on admin_audit_log
  for insert to service_role with check (true);

create index if not exists idx_audit_log_admin
  on admin_audit_log(admin_id, created_at desc);