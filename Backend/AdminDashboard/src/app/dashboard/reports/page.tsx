import { getServiceClient } from "@/lib/supabase";
import { requireAdminPage } from "@/lib/auth";
import { AdminActionButton } from "@/components/ui/AdminActionButton";
import type { AdminReport } from "@/types/admin";

export const dynamic = "force-dynamic";

async function getReports(status = "Pending"): Promise<AdminReport[]> {
  try {
    const sb = getServiceClient();
    const { data } = await sb
      .from("player_reports")
      .select(`
        report_id,reporter_id,reported_id,reason,details,match_id,status,created_at,reviewed_at,
        reporter:profiles!player_reports_reporter_id_fkey(username),
        reported:profiles!player_reports_reported_id_fkey(username)
      `)
      .eq("status", status)
      .order("created_at", { ascending: false })
      .limit(50);
    return (data ?? []) as unknown as AdminReport[];
  } catch { return []; }
}

const STATUS_OPTS = ["Pending", "Reviewed", "Dismissed", "ActionTaken"];

export default async function ReportsPage({ searchParams }: { searchParams: { status?: string } }) {
  await requireAdminPage();
  const status  = searchParams.status ?? "Pending";
  const reports = await getReports(status);

  return (
    <div>
      <div className="flex items-center justify-between mb-6">
        <h1 className="text-2xl font-bold text-white">Player Reports</h1>
        <div className="flex gap-2">
          {STATUS_OPTS.map((s) => (
            <a key={s} href={`?status=${s}`}
              className={`text-xs px-3 py-1.5 rounded-full border ${s === status ? "bg-yellow-400 text-gray-900 border-yellow-400" : "border-gray-700 text-gray-400"}`}>
              {s}
            </a>
          ))}
        </div>
      </div>

      <div className="space-y-3">
        {reports.map((r) => (
          <div key={r.report_id} className="bg-gray-800 rounded-xl p-4 border border-gray-700">
            <div className="flex items-start justify-between">
              <div>
                <span className="text-sm font-medium text-white">
                  {(r as any).reporter?.username ?? r.reporter_id.slice(0,8)} reported{" "}
                  <span className="text-red-400">{(r as any).reported?.username ?? r.reported_id.slice(0,8)}</span>
                </span>
                <span className="ml-3 text-xs bg-gray-700 px-2 py-0.5 rounded text-gray-300">{r.reason}</span>
              </div>
              <span className="text-xs text-gray-500">{r.created_at?.slice(0,10)}</span>
            </div>
            {r.details && <p className="mt-2 text-sm text-gray-400">{r.details}</p>}
            <div className="mt-3 flex gap-3">
              <AdminActionButton
                endpoint={`/api/admin/reports/${r.report_id}/action`}
                body={{ action: "ActionTaken" }}
                className="text-xs text-red-400 hover:text-red-300 disabled:opacity-50">Take Action</AdminActionButton>
              <AdminActionButton
                endpoint={`/api/admin/reports/${r.report_id}/action`}
                body={{ action: "Dismissed" }}
                className="text-xs text-gray-400 hover:text-gray-300 disabled:opacity-50">Dismiss</AdminActionButton>
            </div>
          </div>
        ))}
        {reports.length === 0 && <p className="text-center text-gray-500 py-8">No {status} reports.</p>}
      </div>
    </div>
  );
}
