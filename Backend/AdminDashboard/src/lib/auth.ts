/**
 * Admin authentication helpers.
 *
 * Admin access is restricted to Supabase users whose profile row has
 * is_admin = true in the profiles table.
 *
 * NEVER expose the service role key to the browser.
 * All admin API routes run in Next.js Server Components or API Routes.
 */
import { getServiceClient } from "./supabase";

export async function getAdminUser(accessToken: string) {
  const client = getServiceClient();
  const { data, error } = await client.auth.getUser(accessToken);
  if (error || !data.user) return null;

  const { data: profile } = await client
    .from("profiles")
    .select("id, username, is_admin")
    .eq("id", data.user.id)
    .single();

  if (!profile?.is_admin) return null;
  return { userId: data.user.id, username: profile.username };
}

export function requireAdminHeader() {
  return { "X-Admin-Request": "1" };
}
