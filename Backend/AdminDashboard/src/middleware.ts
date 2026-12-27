import { NextRequest, NextResponse } from "next/server";
import { createServerClient, type SetAllCookies } from "@supabase/ssr";

/**
 * Fast middleware — uses Supabase JWT verification locally.
 * No database round-trip on every request.
 * Full is_admin check only happens in Server Components / API routes.
 */
function getSafeProjectRef(url?: string): string {
  const match = url?.match(/^https?:\/\/([^./]+)\./);
  return match ? match[1] : "unconfigured";
}

async function shortKeyFingerprint(key: string): Promise<string> {
  const bytes = new TextEncoder().encode(key);
  const hash  = await crypto.subtle.digest("SHA-256", bytes);
  return Array.from(new Uint8Array(hash))
    .slice(0, 6)
    .map((b) => b.toString(16).padStart(2, "0"))
    .join("")
    .toUpperCase();
}

export async function middleware(req: NextRequest) {
  if (!req.nextUrl.pathname.startsWith("/dashboard") &&
      !req.nextUrl.pathname.startsWith("/api/admin")) {
    return NextResponse.next();
  }

  const isApiRoute = req.nextUrl.pathname.startsWith("/api/admin");
  const unauthorizedResponse = () =>
    isApiRoute
      ? NextResponse.json({ error: "Unauthorized" }, { status: 401 })
      : NextResponse.redirect(new URL("/login", req.url));

  const token = req.cookies.get("admin-token")?.value;
  if (!token) {
    console.warn(`[AdminMiddleware] stage=cookie_missing tokenPresent=false path=${req.nextUrl.pathname} status=401`);
    return unauthorizedResponse();
  }

  const projectRef = getSafeProjectRef(process.env.NEXT_PUBLIC_SUPABASE_URL);
  try {
    const url     = process.env.NEXT_PUBLIC_SUPABASE_URL;
    const anonKey = process.env.NEXT_PUBLIC_SUPABASE_ANON_KEY;
    if (!url || !anonKey) {
      console.error(`[AdminMiddleware] stage=env_missing projectRef=${projectRef} tokenPresent=true status=401`);
      return unauthorizedResponse();
    }

    const anonFp = await shortKeyFingerprint(anonKey);
    const res = NextResponse.next();
    const supabase = createServerClient(url, anonKey, {
      cookies: {
        getAll:  () => req.cookies.getAll(),
        setAll: (cookies: Parameters<SetAllCookies>[0]) => cookies.forEach(({ name, value, options }) =>
          res.cookies.set(name, value, options))
      }
    });

    const { data: { user }, error } = await supabase.auth.getUser(token);
    if (error || !user) {
      console.warn(
        `[AdminMiddleware] stage=jwt_verify_failed projectRef=${projectRef} anonFp=${anonFp} tokenPresent=true ` +
        `path=${req.nextUrl.pathname} errStatus=${error?.status ?? "none"} errCode=${error?.code ?? "none"} errMsg=${error?.message ?? "no_user"}`
      );
      return unauthorizedResponse();
    }

    return res;
  } catch (err) {
    const msg = err instanceof Error ? err.message : "unknown_exception";
    console.error(`[AdminMiddleware] stage=exception projectRef=${projectRef} tokenPresent=true path=${req.nextUrl.pathname} msg=${msg}`);
    return unauthorizedResponse();
  }
}

export const config = {
  matcher: ["/dashboard/:path*", "/api/admin/:path*"]
};
