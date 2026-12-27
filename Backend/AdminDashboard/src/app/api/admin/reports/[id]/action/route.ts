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
  if (!UUID_RE.test(params.id)) return NextResponse.json({ error: "Invalid report ID" }, { status: 400 });

  const action = req.nextUrl.searchParams.get("action") ?? "Reviewed";
  const valid  = ["Reviewed", "Dismissed", "ActionTaken"];
  if (!valid.includes(action)) return NextResponse.json({ error: "Invalid action" }, { status: 400 });
  const sb = getServiceClient();
  const { error } = await sb.from("player_reports").update({
    status: action, reviewed_at: new Date().toISOString(), reviewer_id: admin.userId
  }).eq("report_id", params.id);
  if (error) return NextResponse.json({ error: "Failed to update report" }, { status: 500 });

  await sb.from("admin_audit_log").insert({
    admin_id: admin.userId,
    action: `report_${action.toLowerCase()}`,
    target_id: params.id
  });

  return NextResponse.redirect(new URL("/dashboard/reports", req.url));
}