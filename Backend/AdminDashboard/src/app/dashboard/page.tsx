/**
 * Dashboard Overview page.
 * Server Component -- fetches summary stats directly from Supabase.
 * No client-side data fetching; refreshed on each request.
 */
import { getServiceClient } from "@/lib/supabase";
import type { AnalyticsSummary } from "@/types/admin";

async function getSummary(): Promise<AnalyticsSummary> {
  try {
    const sb    = getServiceClient();
    const today = new Date().toISOString().split("T")[0];

    const [{ count: dau }, { count: matches }, { count: ads }, { count: signups }] =
      await Promise.all([
        sb.from("profiles").select("*", { count: "exact", head: true })
          .gte("updated_at", today),
        sb.from("match_records").select("*", { count: "exact", head: true })
          .gte("ended_at", today),
        sb.from("ad_ledger").select("*", { count: "exact", head: true })
          .gte("granted_at", today),
        sb.from("profiles").select("*", { count: "exact", head: true })
          .gte("created_at", today),
      ]);

    return {
      dau:                dau    ?? 0,
      matches_today:      matches?? 0,
      rewarded_ads_today: ads    ?? 0,
      ad_completion_rate: ads && matches ? Math.round((ads / Math.max(ads, 1)) * 100) : 0,
      new_signups_today:  signups?? 0,
      active_matches_now: 0, // live count from match service -- extend in Phase 20
    };
  } catch {
    return { dau:0, matches_today:0, rewarded_ads_today:0, ad_completion_rate:0, new_signups_today:0, active_matches_now:0 };
  }
}

export default async function DashboardPage() {
  const s = await getSummary();

  const stats = [
    { label: "Daily Active Users",      value: s.dau },
    { label: "Matches Today",           value: s.matches_today },
    { label: "Rewarded Ads Today",      value: s.rewarded_ads_today },
    { label: "Ad Completion Rate",      value: `${s.ad_completion_rate}%` },
    { label: "New Signups Today",       value: s.new_signups_today },
    { label: "Active Matches Now",      value: s.active_matches_now },
  ];

  return (
    <div>
      <h1 className="text-2xl font-bold text-white mb-6">Dashboard Overview</h1>
      <div className="grid grid-cols-2 md:grid-cols-3 gap-4">
        {stats.map((s) => (
          <div key={s.label} className="bg-gray-800 rounded-xl p-5 border border-gray-700">
            <p className="text-xs text-gray-400 uppercase tracking-wider mb-1">{s.label}</p>
            <p className="text-3xl font-bold text-yellow-400">{s.value}</p>
          </div>
        ))}
      </div>
      <p className="mt-6 text-xs text-gray-500">
        Stats refresh on each page load. Live match count requires match service integration.
      </p>
    </div>
  );
}
