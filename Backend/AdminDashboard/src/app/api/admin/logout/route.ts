import { NextRequest, NextResponse } from "next/server";
import {
  ADMIN_COOKIE_NAME,
  buildAdminCookieOptions,
  isSameOriginRequest
} from "@/lib/auth";

export const dynamic = "force-dynamic";

export async function POST(req: NextRequest) {
  if (!isSameOriginRequest(req)) {
    return NextResponse.json({ error: "Forbidden origin" }, { status: 403 });
  }

  const res = NextResponse.json({ success: true });
  res.cookies.set(ADMIN_COOKIE_NAME, "", buildAdminCookieOptions(0));
  return res;
}
