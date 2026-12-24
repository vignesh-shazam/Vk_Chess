import { createClient } from "@supabase/supabase-js";

function getUrl() {
  const url = process.env.NEXT_PUBLIC_SUPABASE_URL;
  if (!url) throw new Error("NEXT_PUBLIC_SUPABASE_URL is not set");
  return url;
}

function getAnonKey() {
  const key = process.env.NEXT_PUBLIC_SUPABASE_ANON_KEY;
  if (!key) throw new Error("NEXT_PUBLIC_SUPABASE_ANON_KEY is not set");
  return key;
}

/** Browser-safe Supabase client (anon/publishable key). Lazy — created on first use. */
let _supabase: ReturnType<typeof createClient> | null = null;
export function getSupabaseClient() {
  if (!_supabase) {
    _supabase = createClient(getUrl(), getAnonKey(), {
      auth: {
        persistSession:     true,
        autoRefreshToken:   true,
        detectSessionInUrl: false
      }
    });
  }
  return _supabase;
}

/** Convenience export — same as getSupabaseClient() for client components. */
export const supabase = {
  get auth() { return getSupabaseClient().auth; },
  from: (...args: Parameters<ReturnType<typeof createClient>["from"]>) =>
    getSupabaseClient().from(...args),
};

/** Server-only service client. Never import in client components. */
export function getServiceClient() {
  const url    = getUrl();
  const svcKey = process.env.SUPABASE_SERVICE_ROLE_KEY;
  if (!svcKey) throw new Error("SUPABASE_SERVICE_ROLE_KEY is not set");
  return createClient(url, svcKey, {
    auth: { autoRefreshToken: false, persistSession: false }
  });
}