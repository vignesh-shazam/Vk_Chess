import { NextRequest, NextResponse } from "next/server";
import { createClient } from "@supabase/supabase-js";
import {
  ADMIN_COOKIE_NAME,
  buildAdminCookieOptions,
  getAdminUser,
  isSameOriginRequest
} from "@/lib/auth";

export const dynamic = "force-dynamic";

export async function POST(req: NextRequest) {
  if (!isSameOriginRequest(req)) {
    return NextResponse.json({ error: "Forbidden origin" }, { status: 403 });
  }

  let body: { email?: unknown; password?: unknown; rememberMe?: unknown };
  try {
    body = await req.json();
  } catch {
    return NextResponse.json({ error: "Invalid JSON body" }, { status: 400 });
  }

  const email      = typeof body?.email === "string" ? body.email.trim() : "";
  const password   = typeof body?.password === "string" ? body.password : "";
  const rememberMe = body?.rememberMe !== false;

  if (!email || !password || email.length > 254 || password.length > 1024) {
    return NextResponse.json({ error: "Valid email and password are required." }, { status: 400 });
  }

  const url     = process.env.NEXT_PUBLIC_SUPABASE_URL;
  const anonKey = process.env.NEXT_PUBLIC_SUPABASE_ANON_KEY;
  if (!url || !anonKey) {
    return NextResponse.json({ error: "Server auth configuration missing." }, { status: 500 });
  }

  try {
    const sb = createClient(url, anonKey, {
      auth: { autoRefreshToken: false, persistSession: false }
    });

    const { data, error: authErr } = await sb.auth.signInWithPassword({ email, password });
    const accessToken = data?.session?.access_token;
    if (authErr || !accessToken) {
      return NextResponse.json(
        { error: authErr?.message ?? "Invalid email or password." },
        { status: 401 }
      );
    }

    // Verify admin privilege BEFORE issuing any session cookie
    const admin = await getAdminUser(accessToken);
    if (!admin) {
      return NextResponse.json(
        { error: "Access denied: this account does not have admin privileges." },
        { status: 403 }
      );
    }

    const maxAgeSecs = rememberMe ? 60 * 60 * 24 : 60 * 60;
    const res = NextResponse.json({
      success: true,
      admin: { username: admin.username }
    });
    res.cookies.set(ADMIN_COOKIE_NAME, accessToken, buildAdminCookieOptions(maxAgeSecs));
    return res;
  } catch {
    return NextResponse.json({ error: "Authentication service error." }, { status: 500 });
  }
}
