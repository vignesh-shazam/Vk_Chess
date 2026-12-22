import { NextRequest, NextResponse } from "next/server";
import { getAdminUser } from "@/lib/auth";

export async function middleware(req: NextRequest) {
  if (req.nextUrl.pathname.startsWith("/dashboard")) {
    const token = req.cookies.get("admin-token")?.value;
    if (!token) return NextResponse.redirect(new URL("/login", req.url));
    const admin = await getAdminUser(token);
    if (!admin) return NextResponse.redirect(new URL("/login", req.url));
  }
  return NextResponse.next();
}

export const config = { matcher: ["/dashboard/:path*", "/api/admin/:path*"] };