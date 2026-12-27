import { NextRequest, NextResponse } from "next/server";
export const dynamic = "force-dynamic";
import { getServiceClient } from "@/lib/supabase";
import { getAdminUser } from "@/lib/auth";

const UUID_RE = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i;

export async function GET(req: NextRequest, { params }: { params: { id: string } }) {
  const token = req.cookies.get("admin-token")?.value;
  if (!token) return NextResponse.json({ error: "Unauthorized" }, { status: 401 });
  const admin = await getAdminUser(token);
  if (!admin)  return NextResponse.json({ error: "Forbidden" },    { status: 403 });
  if (!UUID_RE.test(params.id)) return NextResponse.json({ error: "Invalid player ID" }, { status: 400 });
  if (params.id === admin.userId) return NextResponse.json({ error: "Cannot ban self" }, { status: 400 });

  const sb = getServiceClient();
  const { data: p } = await sb.from("profiles").select("is_banned").eq("id", params.id).single();
  if (!p) return NextResponse.json({ error: "Not found" }, { status: 404 });
  const nextBanned = !p.is_banned;
  const { error } = await sb.from("profiles").update({ is_banned: nextBanned }).eq("id", params.id);
  if (error) return NextResponse.json({ error: "Failed to update player" }, { status: 500 });

  await sb.from("admin_audit_log").insert({
    admin_id: admin.userId,
    action: nextBanned ? "ban_player" : "unban_player",
    target_id: params.id
  });

  return NextResponse.redirect(new URL("/dashboard/players", req.url));
}