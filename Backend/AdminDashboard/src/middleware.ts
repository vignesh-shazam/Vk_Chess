import { NextRequest, NextResponse } from "next/server";
import { createServerClient, type SetAllCookies } from "@supabase/ssr";

/**
 * Fast middleware — uses Supabase JWT verification locally.
 * No database round-trip on every request.
 * Full is_admin check only happens in Server Components / API routes.
 */
export async function middleware(req: NextRequest) {
  if (!req.nextUrl.pathname.startsWith("/dashboard") &&
      !req.nextUrl.pathname.startsWith("/api/admin")) {
    return NextResponse.next();
  }

  const token = req.cookies.get("admin-token")?.value;
  if (!token) {
    return NextResponse.redirect(new URL("/login", req.url));
  }

  // Fast JWT decode — no network call, just verify signature locally
  try {
    const url     = process.env.NEXT_PUBLIC_SUPABASE_URL!;
    const anonKey = process.env.NEXT_PUBLIC_SUPABASE_ANON_KEY!;

    const res = NextResponse.next();
    const supabase = createServerClient(url, anonKey, {
      cookies: {
        getAll:  () => req.cookies.getAll(),
        setAll: (cookies: Parameters<SetAllCookies>[0]) => cookies.forEach(({ name, value, options }) =>
          res.cookies.set(name, value, options))
      }
    });

    // getUser() with the token — Supabase verifies JWT signature locally (fast)
    const { data: { user }, error } = await supabase.auth.getUser(token);
    if (error || !user) {
      return NextResponse.redirect(new URL("/login", req.url));
    }

    return res;
  } catch {
    return NextResponse.redirect(new URL("/login", req.url));
  }
}

export const config = {
  matcher: ["/dashboard/:path*", "/api/admin/:path*"]
};
