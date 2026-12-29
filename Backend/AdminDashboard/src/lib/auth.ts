/**
 * Admin authentication, authorization, cookie, and CSRF helpers.
 *
 * Admin access is restricted to Supabase users whose profile row has
 * is_admin = true in the profiles table.
 *
 * NEVER expose the service role key to the browser.
 * All admin API routes and dashboard pages run server-side only.
 */
import { cookies } from "next/headers";
import { redirect } from "next/navigation";
import { NextRequest } from "next/server";
import { getServiceClient } from "./supabase";

export const ADMIN_COOKIE_NAME = "admin-token";

function getSafeProjectRef(url?: string): string {
  const match = url?.match(/^https?:\/\/([^./]+)\./);
  return match ? match[1] : "unconfigured";
}

export function buildAdminCookieOptions(maxAgeSecs: number) {
  return {
    httpOnly: true,
    secure: process.env.NODE_ENV === "production",
    sameSite: "strict" as const,
    path: "/",
    maxAge: maxAgeSecs
  };
}

/**
 * Verifies same-origin intent for cookie-authenticated mutating API requests.
 * Rejects cross-site browser requests via Sec-Fetch-Site, Origin, and Referer.
 */
export function isSameOriginRequest(req: NextRequest): boolean {
  const secFetchSite = req.headers.get("sec-fetch-site");
  if (secFetchSite && secFetchSite.toLowerCase() === "cross-site") {
    return false;
  }

  const forwardedHost = req.headers.get("x-forwarded-host")?.split(",")[0]?.trim();
  const expectedHosts = new Set<string>();
  const hostHeader = req.headers.get("host")?.trim();
  if (forwardedHost) expectedHosts.add(forwardedHost.toLowerCase());
  if (hostHeader) expectedHosts.add(hostHeader.toLowerCase());

  if (process.env.NEXT_PUBLIC_APP_URL) {
    try {
      expectedHosts.add(new URL(process.env.NEXT_PUBLIC_APP_URL).host.toLowerCase());
    } catch { /* ignore malformed env URL */ }
  }

  const origin = req.headers.get("origin");
  if (origin) {
    try {
      const originHost = new URL(origin).host.toLowerCase();
      return expectedHosts.size > 0 && expectedHosts.has(originHost);
    } catch {
      return false;
    }
  }

  const referer = req.headers.get("referer");
  if (referer) {
    try {
      const refererHost = new URL(referer).host.toLowerCase();
      return expectedHosts.size > 0 && expectedHosts.has(refererHost);
    } catch {
      return false;
    }
  }

  return true;
}

export interface AdminUser {
  userId: string;
  username: string;
}

export async function getAdminUser(accessToken: string): Promise<AdminUser | null> {
  if (!accessToken) return null;
  const projectRef = getSafeProjectRef(process.env.NEXT_PUBLIC_SUPABASE_URL);
  const client     = getServiceClient();

  const { data, error } = await client.auth.getUser(accessToken);
  if (error || !data.user) {
    console.warn(
      `[AdminAuth] stage=getUser_failed projectRef=${projectRef} errStatus=${error?.status ?? "none"} errCode=${error?.code ?? "none"}`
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
      `[AdminAuth] stage=profile_lookup_failed projectRef=${projectRef} userId=${data.user.id} errCode=${profErr?.code ?? "none"}`
    );
    return null;
  }

  if (!profile.is_admin) {
    console.warn(
      `[AdminAuth] stage=role_check_failed projectRef=${projectRef} userId=${data.user.id} reason=not_admin`
    );
    return null;
  }

  return { userId: data.user.id, username: profile.username ?? "Admin" };
}

/**
 * Server Component guard: verifies the current request cookie belongs to an
 * authenticated Supabase user with profiles.is_admin = true.
 * Redirects to /login on missing, invalid, expired, or non-admin sessions.
 */
export async function requireAdminPage(): Promise<AdminUser> {
  const token = cookies().get(ADMIN_COOKIE_NAME)?.value;
  if (!token) {
    redirect("/login");
  }
  const admin = await getAdminUser(token);
  if (!admin) {
    redirect("/login");
  }
  return admin;
}

export function requireAdminHeader() {
  return { "X-Admin-Request": "1" };
}
