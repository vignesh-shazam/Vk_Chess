-- Migration 011: app_config table
-- Stores key-value configuration that the Unity APK reads in real-time.
-- Admin dashboard writes to this table; the APK polls it every 60 seconds.
-- Changes in the admin panel are reflected in the APK within 60 seconds.

CREATE TABLE IF NOT EXISTS app_config (
  key         text PRIMARY KEY,
  value       text NOT NULL,
  description text,
  updated_at  timestamptz DEFAULT now(),
  updated_by  uuid REFERENCES profiles(id) ON DELETE SET NULL
);

-- RLS: Anyone can read config (APK needs this without auth for maintenance mode)
ALTER TABLE app_config ENABLE ROW LEVEL SECURITY;

DROP POLICY IF EXISTS "read all config" ON app_config;
CREATE POLICY "read all config" ON app_config
  FOR SELECT USING (true);

-- Only admins can write config
DROP POLICY IF EXISTS "admin write config" ON app_config;
CREATE POLICY "admin write config" ON app_config
  FOR ALL USING (
    EXISTS (SELECT 1 FROM profiles WHERE id = auth.uid() AND is_admin = true)
  );

-- ── Seed default configuration values ────────────────────────────────────────
INSERT INTO app_config (key, value, description) VALUES
  ('ad_coins_per_view',      '25',           'Coins awarded per completed rewarded ad'),
  ('daily_free_coins',       '25',           'Free daily coins without watching ad'),
  ('daily_ad_bonus_coins',   '100',          'Extra coins after watching daily bonus ad'),
  ('match_win_coins',        '100',          'Coins awarded for winning a match'),
  ('referral_coins',         '200',          'Coins for each successful referral'),
  ('rewarded_ads_enabled',   'true',         'Enable or disable rewarded ads in APK'),
  ('ad_cooldown_seconds',    '300',          'Seconds between ad watches per player'),
  ('max_ads_per_day',        '5',            'Maximum rewarded ads per player per day'),
  ('default_time_control',   'Blitz5',       'Default matchmaking time control'),
  ('reconnect_timeout_secs', '30',           'Seconds to reconnect before forfeit'),
  ('maintenance_mode',       'false',        'Set true to show maintenance screen in APK'),
  ('maintenance_message',    'VKing is under maintenance. Back soon!', 'Maintenance message shown in APK'),
  ('room_entry_beginner',    '50',           'Beginner room entry fee in coins'),
  ('room_entry_casual',      '100',          'Casual room entry fee in coins'),
  ('room_entry_advanced',    '500',          'Advanced room entry fee in coins'),
  ('room_entry_expert',      '1000',         'Expert room entry fee in coins'),
  ('room_entry_master',      '5000',         'Master room entry fee in coins'),
  ('room_entry_grandmaster', '10000',        'Grandmaster room entry fee in coins')
ON CONFLICT (key) DO NOTHING;

-- Auto-update updated_at
DROP TRIGGER IF EXISTS app_config_updated_at ON app_config;
CREATE TRIGGER app_config_updated_at
  BEFORE UPDATE ON app_config
  FOR EACH ROW EXECUTE FUNCTION update_updated_at();
