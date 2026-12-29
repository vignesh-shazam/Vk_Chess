import { NextRequest, NextResponse } from "next/server";
import { createServerClient, type SetAllCookies } from "@supabase/ssr";

/**
 * Fast middleware — checks cookie presence and Supabase JWT validity.
 * Full is_admin check is enforced independently in DashboardLayout,
 * every Server Component page under /dashboard, and every /api/admin route.
 */
function getSafeProjectRef(url?: string): string {
  const match = url?.match(/^https?:\/\/([^./]+)\./);
  return match ? match[1] : "unconfigured";
}

export async function middleware(req: NextRequest) {
  if (!req.nextUrl.pathname.startsWith("/dashboard") &&
      !req.nextUrl.pathname.startsWith("/api/admin")) {
    return NextResponse.next();
  }

  // Allow public auth endpoints to execute without an existing session cookie
  if (req.nextUrl.pathname === "/api/admin/login" ||
      req.nextUrl.pathname === "/api/admin/logout") {
    return NextResponse.next();
  }

  const isApiRoute = req.nextUrl.pathname.startsWith("/api/admin");
  const unauthorizedResponse = () =>
    isApiRoute
      ? NextResponse.json({ error: "Unauthorized" }, { status: 401 })
      : NextResponse.redirect(new URL("/login", req.url));

  const token = req.cookies.get("admin-token")?.value;
  if (!token) {
    return unauthorizedResponse();
  }

  const projectRef = getSafeProjectRef(process.env.NEXT_PUBLIC_SUPABASE_URL);
  try {
    const url     = process.env.NEXT_PUBLIC_SUPABASE_URL;
    const anonKey = process.env.NEXT_PUBLIC_SUPABASE_ANON_KEY;
    if (!url || !anonKey) {
      console.error(`[AdminMiddleware] stage=env_missing projectRef=${projectRef} status=401`);
      return unauthorizedResponse();
    }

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
        `[AdminMiddleware] stage=jwt_verify_failed projectRef=${projectRef} ` +
        `path=${req.nextUrl.pathname} errStatus=${error?.status ?? "none"} errCode=${error?.code ?? "none"}`
      );
      return unauthorizedResponse();
    }

    return res;
  } catch {
    console.error(`[AdminMiddleware] stage=exception projectRef=${projectRef} path=${req.nextUrl.pathname}`);
    return unauthorizedResponse();
  }
}

export const config = {
  matcher: ["/dashboard/:path*", "/api/admin/:path*"]
};
