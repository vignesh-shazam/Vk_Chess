/**
 * Admin authentication helpers.
 *
 * Admin access is restricted to Supabase users whose profile row has
 * is_admin = true in the profiles table.
 *
 * NEVER expose the service role key to the browser.
 * All admin API routes run in Next.js Server Components or API Routes.
 */
import crypto from "node:crypto";
import { getServiceClient } from "./supabase";

function getSafeProjectRef(url?: string): string {
  const match = url?.match(/^https?:\/\/([^./]+)\./);
  return match ? match[1] : "unconfigured";
}

function getSafeKeyFingerprint(key?: string): string {
  if (!key) return "missing";
  return crypto.createHash("sha256").update(key).digest("hex").slice(0, 12).toUpperCase();
}

export async function getAdminUser(accessToken: string) {
  const projectRef = getSafeProjectRef(process.env.NEXT_PUBLIC_SUPABASE_URL);
  const svcKeyFp   = getSafeKeyFingerprint(process.env.SUPABASE_SERVICE_ROLE_KEY);
  const client     = getServiceClient();

  const { data, error } = await client.auth.getUser(accessToken);
  if (error || !data.user) {
    console.warn(
      `[AdminAuth] stage=getUser_failed projectRef=${projectRef} svcKeyFp=${svcKeyFp} userId=none profileFound=false isAdmin=false ` +
      `reason=${error?.message ?? "no_user"} errStatus=${error?.status ?? "none"} errCode=${error?.code ?? "none"}`
    );
    return null;
  }

  const { data: profile, error: profErr } = await client
    .from("profiles")
    .select("id, username, is_admin")
    .eq("id", data.user.id)
    .single();

  if (profErr || !profile) {
    console.warn(
      `[AdminAuth] stage=profile_lookup_failed projectRef=${projectRef} svcKeyFp=${svcKeyFp} userId=${data.user.id} ` +
      `profileFound=false isAdmin=false reason=${profErr?.message ?? "not_found"} errCode=${profErr?.code ?? "none"}`
    );
    return null;
  }
  if (!profile.is_admin) {
    console.warn(
      `[AdminAuth] stage=role_check_failed projectRef=${projectRef} svcKeyFp=${svcKeyFp} userId=${data.user.id} ` +
      `profileFound=true isAdmin=false reason=not_admin`
    );
    return null;
  }
  return { userId: data.user.id, username: profile.username };
}

export function requireAdminHeader() {
  return { "X-Admin-Request": "1" };
}
