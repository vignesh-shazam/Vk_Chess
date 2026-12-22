import { createClient } from "@supabase/supabase-js";

const url     = process.env.NEXT_PUBLIC_SUPABASE_URL!;
const anonKey = process.env.NEXT_PUBLIC_SUPABASE_ANON_KEY!;

/** Browser-safe Supabase client (anon/publishable key). */
export const supabase = createClient(url, anonKey, {
  auth: {
    persistSession:    true,
    autoRefreshToken:  true,
    detectSessionInUrl: false
  }
});

/** Server-only service client. Never import in client components. */
export function getServiceClient() {
  const svcKey = process.env.SUPABASE_SERVICE_ROLE_KEY;
  if (!svcKey) throw new Error("SUPABASE_SERVICE_ROLE_KEY not set in environment");
  return createClient(url, svcKey, {
    auth: { autoRefreshToken: false, persistSession: false }
  });
}
