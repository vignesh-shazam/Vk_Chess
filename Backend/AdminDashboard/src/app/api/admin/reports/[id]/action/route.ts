import { NextRequest, NextResponse } from "next/server";
export const dynamic = "force-dynamic";
import { getServiceClient } from "@/lib/supabase";
import { ADMIN_COOKIE_NAME, getAdminUser, isSameOriginRequest } from "@/lib/auth";

const UUID_RE = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i;
const VALID_ACTIONS = new Set(["Reviewed", "Dismissed", "ActionTaken"]);

export async function POST(req: NextRequest, { params }: { params: { id: string } }) {
  if (!isSameOriginRequest(req)) {
    return NextResponse.json({ error: "Forbidden origin" }, { status: 403 });
  }

  const token = req.cookies.get(ADMIN_COOKIE_NAME)?.value;
  if (!token) return NextResponse.json({ error: "Unauthorized" }, { status: 401 });
  const admin = await getAdminUser(token);
  if (!admin) return NextResponse.json({ error: "Forbidden" }, { status: 403 });
  if (!UUID_RE.test(params.id)) return NextResponse.json({ error: "Invalid report ID" }, { status: 400 });

  let action = req.nextUrl.searchParams.get("action") ?? "";
  if (!action) {
    try {
      const body = await req.json();
      action = typeof body?.action === "string" ? body.action : "";
    } catch {
      action = "";
    }
  }
  if (!action) action = "Reviewed";
  if (!VALID_ACTIONS.has(action)) {
    return NextResponse.json({ error: "Invalid action" }, { status: 400 });
  }

  const sb = getServiceClient();
  const { error } = await sb.from("player_reports").update({
    status: action, reviewed_at: new Date().toISOString(), reviewer_id: admin.userId
  }).eq("report_id", params.id);
  if (error) return NextResponse.json({ error: "Failed to update report" }, { status: 500 });

  const { error: auditErr } = await sb.from("admin_audit_log").insert({
    admin_id: admin.userId,
    action: `report_${action.toLowerCase()}`,
    target_id: params.id
  });
  if (auditErr) {
    console.error(`[AdminReport] op=audit_insert code=${auditErr.code ?? "none"}`);
  }

  return NextResponse.json({ success: true, reportId: params.id, status: action });
}
