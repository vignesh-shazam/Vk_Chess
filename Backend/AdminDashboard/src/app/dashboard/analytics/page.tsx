import { getServiceClient } from "@/lib/supabase";

async function getAdStats() {
  try {
    const sb    = getServiceClient();
    const today = new Date().toISOString().split("T")[0];
    const { data } = await sb
      .from("ad_ledger")
      .select("reward_type, granted_at")
      .gte("granted_at", today);
    const all = data ?? [];
    const byType: Record<string, number> = {};
    for (const row of all) {
      byType[row.reward_type] = (byType[row.reward_type] ?? 0) + 1;
    }
    return { total: all.length, byType };
  } catch { return { total: 0, byType: {} }; }
}

export default async function AnalyticsPage() {
  const ads = await getAdStats();

  return (
    <div>
      <h1 className="text-2xl font-bold text-white mb-6">Analytics</h1>
      <div className="grid grid-cols-2 gap-4 mb-8">
        <div className="bg-gray-800 rounded-xl p-5 border border-gray-700">
          <p className="text-xs text-gray-400 uppercase mb-1">Total Rewarded Ads Today</p>
          <p className="text-3xl font-bold text-yellow-400">{ads.total}</p>
        </div>
      </div>

      <h2 className="text-lg font-semibold text-white mb-4">Ads by Reward Type (Today)</h2>
      <div className="bg-gray-800 rounded-xl p-5 border border-gray-700">
        {Object.entries(ads.byType).length === 0 && (
          <p className="text-gray-500 text-sm">No ad data for today.</p>
        )}
        {Object.entries(ads.byType).map(([type, count]) => (
          <div key={type} className="flex items-center justify-between py-2 border-b border-gray-700 last:border-0">
            <span className="text-sm text-gray-300">{type}</span>
            <span className="text-sm font-bold text-yellow-400">{count}</span>
          </div>
        ))}
      </div>

      <p className="mt-6 text-xs text-gray-500">
        Connect Firebase Analytics for deeper retention and funnel data.
      </p>
    </div>
  );
}
