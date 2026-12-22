-- =====================================================
-- VigMate Complete Setup SQL
-- Run this in: https://supabase.com/dashboard/project/xfdkuxslstcsfpujgjhs/sql/new
-- =====================================================

-- STEP 1: Create profiles table
CREATE TABLE IF NOT EXISTS profiles (
  id              uuid PRIMARY KEY REFERENCES auth.users(id) ON DELETE CASCADE,
  username        text UNIQUE NOT NULL DEFAULT '',
  display_name    text NOT NULL DEFAULT '',
  avatar_url      text,
  avatar_local_id text,
  games_played    int DEFAULT 0,
  games_won       int DEFAULT 0,
  games_lost      int DEFAULT 0,
  games_drawn     int DEFAULT 0,
  rating          int DEFAULT 1200,
  rating_peak     int DEFAULT 1200,
  is_admin        bool DEFAULT false,
  is_banned       bool DEFAULT false,
  created_at      timestamptz DEFAULT now()
);

-- STEP 2: Enable RLS
ALTER TABLE profiles ENABLE ROW LEVEL SECURITY;

-- STEP 3: Add RLS policy (safe to re-run)
DO $$ BEGIN
  IF NOT EXISTS (
    SELECT 1 FROM pg_policies WHERE tablename='profiles' AND policyname='own profile'
  ) THEN
    CREATE POLICY "own profile" ON profiles
      USING (auth.uid() = id)
      WITH CHECK (auth.uid() = id);
  END IF;
END $$;

-- STEP 4: Add admin columns if missing
ALTER TABLE profiles ADD COLUMN IF NOT EXISTS is_admin  bool DEFAULT false;
ALTER TABLE profiles ADD COLUMN IF NOT EXISTS is_banned bool DEFAULT false;

-- STEP 5: Admin audit log
CREATE TABLE IF NOT EXISTS admin_audit_log (
  id         uuid PRIMARY KEY DEFAULT gen_random_uuid(),
  admin_id   uuid REFERENCES profiles(id) ON DELETE SET NULL,
  action     text NOT NULL,
  target_id  text,
  metadata   jsonb,
  created_at timestamptz DEFAULT now()
);
ALTER TABLE admin_audit_log ENABLE ROW LEVEL SECURITY;

DO $$ BEGIN
  IF NOT EXISTS (
    SELECT 1 FROM pg_policies WHERE tablename='admin_audit_log' AND policyname='admin read audit log'
  ) THEN
    CREATE POLICY "admin read audit log" ON admin_audit_log
      FOR SELECT USING (
        EXISTS (SELECT 1 FROM profiles WHERE id = auth.uid() AND is_admin = true)
      );
  END IF;
END $$;

DO $$ BEGIN
  IF NOT EXISTS (
    SELECT 1 FROM pg_policies WHERE tablename='admin_audit_log' AND policyname='service insert audit log'
  ) THEN
    CREATE POLICY "service insert audit log" ON admin_audit_log
      FOR INSERT WITH CHECK (true);
  END IF;
END $$;

CREATE INDEX IF NOT EXISTS idx_audit_log_admin ON admin_audit_log(admin_id, created_at DESC);

-- STEP 6: Auto-create profile on new user signup
CREATE OR REPLACE FUNCTION public.handle_new_user()
RETURNS TRIGGER LANGUAGE plpgsql SECURITY DEFINER SET search_path = public AS $$
BEGIN
  INSERT INTO public.profiles (id, username, display_name)
  VALUES (
    NEW.id,
    COALESCE(NEW.raw_user_meta_data->>'username', SPLIT_PART(NEW.email, '@', 1)),
    COALESCE(NEW.raw_user_meta_data->>'full_name', SPLIT_PART(NEW.email, '@', 1))
  )
  ON CONFLICT (id) DO NOTHING;
  RETURN NEW;
END;
$$;

DROP TRIGGER IF EXISTS on_auth_user_created ON auth.users;
CREATE TRIGGER on_auth_user_created
  AFTER INSERT ON auth.users
  FOR EACH ROW EXECUTE FUNCTION public.handle_new_user();

-- Done! Now create your admin user in Authentication > Users
-- Then run the STEP 7 block below (after getting the user UUID)

-- STEP 7: Grant admin access
-- After creating user via Auth dashboard, replace the UUID below:
-- INSERT INTO profiles (id, username, display_name)
-- VALUES ('YOUR-UUID-HERE', 'admin', 'VigMate Admin')
-- ON CONFLICT (id) DO NOTHING;
-- UPDATE profiles SET is_admin = true WHERE id = 'YOUR-UUID-HERE';
-- SELECT id, username, is_admin FROM profiles WHERE is_admin = true;