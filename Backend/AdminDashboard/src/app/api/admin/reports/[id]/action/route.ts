import { NextRequest, NextResponse } from "next/server";
export const dynamic = "force-dynamic";
import { getServiceClient } from "@/lib/supabase";
import { getAdminUser } from "@/lib/auth";

export async function GET(req: NextRequest, { params }: { params: { id: string } }) {
  const token = req.cookies.get("admin-token")?.value;
  if (!token) return NextResponse.json({ error: "Unauthorized" }, { status: 401 });
  const admin = await getAdminUser(token);
  if (!admin)  return NextResponse.json({ error: "Forbidden" },    { status: 403 });
  const action = req.nextUrl.searchParams.get("action") ?? "Reviewed";
  const valid  = ["Reviewed", "Dismissed", "ActionTaken"];
  if (!valid.includes(action)) return NextResponse.json({ error: "Invalid action" }, { status: 400 });
  const sb = getServiceClient();
  await sb.from("player_reports").update({
    status: action, reviewed_at: new Date().toISOString(), reviewer_id: admin.userId
  }).eq("report_id", params.id);
  return NextResponse.redirect(new URL("/dashboard/reports", req.url));
}