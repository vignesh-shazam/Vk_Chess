/**
 * GET  /api/admin/config        - fetch all config values (admin only)
 * POST /api/admin/config        - update allowlisted config values (admin only, CSRF-checked)
 *
 * Only non-secret game tuning keys defined in migration 011_app_config.sql are writable.
 */
import { NextRequest, NextResponse } from "next/server";
export const dynamic = "force-dynamic";
import { getServiceClient } from "@/lib/supabase";
import { ADMIN_COOKIE_NAME, getAdminUser, isSameOriginRequest } from "@/lib/auth";

const ALLOWED_TIME_CONTROLS = new Set(["Bullet1", "Blitz3", "Blitz5", "Rapid10", "Classical30"]);

type ConfigValidator = (value: unknown) => string | null;

const intRange = (min: number, max: number): ConfigValidator => (value) => {
  const num = typeof value === "number" ? value : Number(String(value ?? "").trim());
  if (!Number.isInteger(num) || num < min || num > max) return null;
  return String(num);
};

const boolVal: ConfigValidator = (value) => {
  if (typeof value === "boolean") return value ? "true" : "false";
  const s = String(value ?? "").trim().toLowerCase();
  if (s === "true" || s === "false") return s;
  return null;
};

const ALLOWED_CONFIG_KEYS: Record<string, ConfigValidator> = {
  ad_coins_per_view:      intRange(0, 10000),
  daily_free_coins:       intRange(0, 10000),
  daily_ad_bonus_coins:   intRange(0, 10000),
  match_win_coins:        intRange(0, 50000),
  referral_coins:         intRange(0, 50000),
  rewarded_ads_enabled:   boolVal,
  ad_cooldown_seconds:    intRange(0, 86400),
  max_ads_per_day:        intRange(0, 100),
  default_time_control:   (v) => {
    const s = String(v ?? "").trim();
    return ALLOWED_TIME_CONTROLS.has(s) ? s : null;
  },
  reconnect_timeout_secs: intRange(5, 300),
  maintenance_mode:       boolVal,
  maintenance_message:    (v) => {
    if (typeof v !== "string") return null;
    const s = v.trim();
    return s.length > 0 && s.length <= 300 ? s : null;
  },
  room_entry_beginner:    intRange(0, 1000000),
  room_entry_casual:      intRange(0, 1000000),
  room_entry_advanced:    intRange(0, 1000000),
  room_entry_expert:      intRange(0, 1000000),
  room_entry_master:      intRange(0, 1000000),
  room_entry_grandmaster: intRange(0, 1000000)
};

export async function GET(req: NextRequest) {
  const token = req.cookies.get(ADMIN_COOKIE_NAME)?.value;
  if (!token) return NextResponse.json({ error: "Unauthorized" }, { status: 401 });
  const admin = await getAdminUser(token);
  if (!admin) return NextResponse.json({ error: "Forbidden" }, { status: 403 });

  try {
    const sb = getServiceClient();
    const { data, error } = await sb.from("app_config").select("key,value,description,updated_at").order("key");
    if (error) {
      console.error(`[AdminConfig] op=select code=${error.code ?? "none"}`);
      return NextResponse.json({ error: "Failed to load configuration" }, { status: 500 });
    }
    return NextResponse.json({ config: data });
  } catch {
    console.error("[AdminConfig] op=select_exception");
    return NextResponse.json({ error: "Internal server error" }, { status: 500 });
  }
}

export async function POST(req: NextRequest) {
  if (!isSameOriginRequest(req)) {
    return NextResponse.json({ error: "Forbidden origin" }, { status: 403 });
  }

  const token = req.cookies.get(ADMIN_COOKIE_NAME)?.value;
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

  const updates: Array<{ key: string; value: string; updated_by: string }> = [];
  for (const [rawKey, rawValue] of Object.entries(body)) {
    const key = typeof rawKey === "string" ? rawKey.trim() : "";
    const validator = Object.prototype.hasOwnProperty.call(ALLOWED_CONFIG_KEYS, key)
      ? ALLOWED_CONFIG_KEYS[key]
      : null;
    if (!validator) {
      return NextResponse.json({ error: `Unsupported config key: ${key}` }, { status: 400 });
    }
    const normalized = validator(rawValue);
    if (normalized === null) {
      return NextResponse.json({ error: `Invalid value for config key: ${key}` }, { status: 400 });
    }
    updates.push({ key, value: normalized, updated_by: admin.userId });
  }

  if (updates.length === 0) {
    return NextResponse.json({ error: "No valid config entries" }, { status: 400 });
  }

  const sb = getServiceClient();
  const { error } = await sb.from("app_config").upsert(updates, { onConflict: "key" });
  if (error) {
    console.error(`[AdminConfig] op=upsert code=${error.code ?? "none"}`);
    return NextResponse.json({ error: "Failed to save configuration" }, { status: 500 });
  }

  const { error: auditErr } = await sb.from("admin_audit_log").insert({
    admin_id: admin.userId,
    action: "update_app_config",
    target_id: updates.map((u) => u.key).join(","),
    metadata: { count: updates.length }
  });
  if (auditErr) {
    console.error(`[AdminConfig] op=audit_insert code=${auditErr.code ?? "none"}`);
  }

  return NextResponse.json({ success: true, updated: updates.length });
}
