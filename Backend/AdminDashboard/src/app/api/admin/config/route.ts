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
  const token = req.cookies.get("admin-token")?.value;
  if (!token) return NextResponse.json({ error: "Unauthorized" }, { status: 401 });
  const admin = await getAdminUser(token);
  if (!admin) return NextResponse.json({ error: "Forbidden" }, { status: 403 });

  try {
    const sb = getServiceClient();
    const { data, error } = await sb.from("app_config").select("key,value,description,updated_at").order("key");
    if (error) {
      console.error(
        `[AdminConfig] op=select table=app_config code=${error.code ?? "none"} msg=${error.message} ` +
        `details=${error.details ?? "none"} hint=${error.hint ?? "none"}`
      );
      return NextResponse.json({ error: "Failed to load configuration" }, { status: 500 });
    }
    return NextResponse.json({ config: data });
  } catch (err) {
    const msg = err instanceof Error ? err.message : "unknown_exception";
    console.error(`[AdminConfig] op=select_exception table=app_config msg=${msg}`);
    return NextResponse.json({ error: "Internal server error" }, { status: 500 });
  }
}

export async function POST(req: NextRequest) {
  const token = req.cookies.get("admin-token")?.value;
  if (!token) return NextResponse.json({ error: "Unauthorized" }, { status: 401 });
  const admin = await getAdminUser(token);
  if (!admin) return NextResponse.json({ error: "Forbidden" }, { status: 403 });

  let body: Record<string, unknown>;
  try {
    body = await req.json();
  } catch {
    return NextResponse.json({ error: "Invalid JSON body" }, { status: 400 });
  }
  if (!body || typeof body !== "object" || Array.isArray(body)) {
    return NextResponse.json({ error: "Invalid config payload" }, { status: 400 });
  }

  const updates = Object.entries(body)
    .filter(([key]) => typeof key === "string" && key.trim().length > 0 && key.length <= 100)
    .map(([key, value]) => ({
      key: key.trim(), value: String(value ?? ""), updated_by: admin.userId
    }));

  if (updates.length === 0) {
    return NextResponse.json({ error: "No valid config entries" }, { status: 400 });
  }

  const sb = getServiceClient();
  const { error } = await sb.from("app_config").upsert(updates, { onConflict: "key" });
  if (error) {
    console.error(
      `[AdminConfig] op=upsert table=app_config code=${error.code ?? "none"} msg=${error.message} ` +
      `details=${error.details ?? "none"} hint=${error.hint ?? "none"}`
    );
    return NextResponse.json({ error: "Failed to save configuration" }, { status: 500 });
  }

  await sb.from("admin_audit_log").insert({
    admin_id: admin.userId,
    action: "update_app_config",
    target_id: updates.map((u) => u.key).join(","),
    metadata: { count: updates.length }
  });

  return NextResponse.json({ success: true, updated: updates.length });
}