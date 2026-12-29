import { getServiceClient } from "@/lib/supabase";
import { requireAdminPage } from "@/lib/auth";
import { PageHeader, GoldButton, Badge, Card } from "@/components/ui/PageHeader";
import { AdminActionButton } from "@/components/ui/AdminActionButton";

export const dynamic = "force-dynamic";

async function getReports(status = "Pending") {
  try {
    const sb = getServiceClient();
    const { data } = await sb.from("player_reports")
      .select("report_id,reporter_id,reported_id,reason,details,match_id,status,created_at")
      .eq("status", status).order("created_at", { ascending: false }).limit(30);
    return data ?? [];
  } catch { return []; }
}

const STATUS_TABS = [
  { key: "Pending",     label: "Open",       color: "#F5A623" },
  { key: "Reviewed",   label: "In Progress", color: "#6366F1" },
  { key: "ActionTaken",label: "Resolved",    color: "#22C55E" },
];

const BADGE_COLOR: Record<string, "yellow"|"gray"|"green"> = {
  Pending: "yellow", Reviewed: "gray", ActionTaken: "green",
};

export default async function SupportPage({
  searchParams,
}: { searchParams: { status?: string } }) {
  await requireAdminPage();
  const status  = searchParams.status ?? "Pending";
  const reports = await getReports(status);

  return (
    <div className="fade-up space-y-5">
      <PageHeader title="Reviews & Support" subtitle="User reviews, issues and resolve tickets" icon="🎫">
        <GoldButton variant="primary">➕ Create Ticket</GoldButton>
      </PageHeader>

      {/* Status tabs + search */}
      <div className="flex flex-wrap items-center gap-3">
        <div className="flex gap-2">
          {STATUS_TABS.map(t => (
            <a key={t.key} href={`?status=${t.key}`}
              className="px-4 py-2 rounded-xl text-sm font-semibold transition-all"
              style={status === t.key
                ? { background: `${t.color}25`, color: t.color, border: `1px solid ${t.color}50` }
                : { background: "rgba(255,255,255,0.05)", color: "rgba(255,255,255,0.4)", border: "1px solid rgba(255,255,255,0.08)" }}>
              {t.label} {status === t.key && `(${reports.length})`}
            </a>
          ))}
        </div>
        <div className="relative ml-auto">
          <span className="absolute left-3 top-1/2 -translate-y-1/2 text-gray-500">🔍</span>
          <input placeholder="Search tickets..." className="pl-9 pr-4 py-2 rounded-xl text-sm outline-none w-56"
            style={{ background: "#1A1A24", border: "1px solid rgba(245,166,35,0.15)", color: "white" }}/>
        </div>
      </div>

      {/* Tickets table */}
      <Card>
        <div className="overflow-x-auto">
          <table className="w-full">
            <thead>
              <tr style={{ borderBottom: "1px solid rgba(245,166,35,0.1)" }}>
                {["#","Subject","User Email","Status","Created","Action"].map(h => (
                  <th key={h} className="text-left pb-3 pr-4 text-xs font-semibold uppercase tracking-wider"
                    style={{ color: "rgba(255,255,255,0.4)" }}>{h}</th>
                ))}
              </tr>
            </thead>
            <tbody>
              {reports.length === 0 ? (
                <tr><td colSpan={6} className="py-16 text-center">
                  <div className="text-4xl mb-3">🎫</div>
                  <p className="text-gray-500">No {status.toLowerCase()} tickets.</p>
                </td></tr>
              ) : reports.map((r: any, i: number) => (
                <tr key={r.report_id} className="hover:bg-white/[0.02] transition-colors"
                  style={{ borderBottom: "1px solid rgba(255,255,255,0.04)" }}>
                  <td className="py-3 pr-4 text-sm font-mono" style={{ color: "rgba(255,255,255,0.4)" }}>
                    VM-{1040 + i}
                  </td>
                  <td className="py-3 pr-4">
                    <p className="text-sm text-white font-medium">{r.reason}</p>
                    {r.details && <p className="text-xs mt-0.5 truncate max-w-xs"
                      style={{ color: "rgba(255,255,255,0.4)" }}>{r.details}</p>}
                  </td>
                  <td className="py-3 pr-4 text-sm" style={{ color: "rgba(255,255,255,0.4)" }}>
                    player@gmail.com
                  </td>
                  <td className="py-3 pr-4">
                    <Badge color={BADGE_COLOR[r.status] ?? "gray"}>{r.status}</Badge>
                  </td>
                  <td className="py-3 pr-4 text-sm" style={{ color: "rgba(255,255,255,0.4)" }}>
                    {r.created_at?.slice(0, 10) ?? "—"}
                  </td>
                  <td className="py-3">
                    <div className="flex gap-2">
                      <AdminActionButton
                        endpoint={`/api/admin/reports/${r.report_id}/action`}
                        body={{ action: "ActionTaken" }}
                        className="p-1.5 rounded-lg text-xs hover:bg-green-500/10 transition-colors disabled:opacity-50"
                        style={{ border: "1px solid rgba(255,255,255,0.08)" }} title="Resolve">✅</AdminActionButton>
                      <AdminActionButton
                        endpoint={`/api/admin/reports/${r.report_id}/action`}
                        body={{ action: "Dismissed" }}
                        className="p-1.5 rounded-lg text-xs hover:bg-red-500/10 transition-colors disabled:opacity-50"
                        style={{ border: "1px solid rgba(255,255,255,0.08)" }} title="Dismiss">❌</AdminActionButton>
                    </div>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </Card>
    </div>
  );
}
