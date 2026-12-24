/**
 * GET  /api/admin/config        - fetch all config values
 * POST /api/admin/config        - update one or more config values
 *
 * This is what makes admin panel changes appear in the APK within 60 seconds:
 *   1. Admin edits a setting in the dashboard
 *   2. Browser POSTs to this endpoint
 *   3. Supabase app_config table is updated
 *   4. APK polls app_config every 60s and applies new values
 */
import { NextRequest, NextResponse } from "next/server";
export const dynamic = "force-dynamic";
import { getServiceClient } from "@/lib/supabase";
import { getAdminUser } from "@/lib/auth";

export async function GET(req: NextRequest) {
  try {
    const sb = getServiceClient();
    const { data, error } = await sb.from("app_config").select("key,value,description,updated_at").order("key");
    if (error) return NextResponse.json({ error: error.message }, { status: 500 });
    return NextResponse.json({ config: data });
  } catch (err: any) {
    return NextResponse.json({ error: err.message }, { status: 500 });
  }
}

export async function POST(req: NextRequest) {
  const token = req.cookies.get("admin-token")?.value;
  if (!token) return NextResponse.json({ error: "Unauthorized" }, { status: 401 });
  const admin = await getAdminUser(token);
  if (!admin) return NextResponse.json({ error: "Forbidden" }, { status: 403 });

  const body: Record<string, string> = await req.json();
  const sb = getServiceClient();
  const updates = Object.entries(body).map(([key, value]) => ({
    key, value: String(value), updated_by: admin.userId
  }));

  const { error } = await sb.from("app_config").upsert(updates, { onConflict: "key" });
  if (error) return NextResponse.json({ error: error.message }, { status: 500 });

  return NextResponse.json({ success: true, updated: updates.length });
}