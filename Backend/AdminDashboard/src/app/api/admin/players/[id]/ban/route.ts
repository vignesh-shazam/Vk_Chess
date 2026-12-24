import { NextRequest, NextResponse } from "next/server";
export const dynamic = "force-dynamic";
import { getServiceClient } from "@/lib/supabase";
import { getAdminUser } from "@/lib/auth";

export async function GET(req: NextRequest, { params }: { params: { id: string } }) {
  const token = req.cookies.get("admin-token")?.value;
  if (!token) return NextResponse.json({ error: "Unauthorized" }, { status: 401 });
  const admin = await getAdminUser(token);
  if (!admin)  return NextResponse.json({ error: "Forbidden" },    { status: 403 });
  const sb = getServiceClient();
  const { data: p } = await sb.from("profiles").select("is_banned").eq("id", params.id).single();
  if (!p) return NextResponse.json({ error: "Not found" }, { status: 404 });
  await sb.from("profiles").update({ is_banned: !p.is_banned }).eq("id", params.id);
  return NextResponse.redirect(new URL("/dashboard/players", req.url));
}