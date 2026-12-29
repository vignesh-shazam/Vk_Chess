import { getServiceClient } from "@/lib/supabase";
import { requireAdminPage } from "@/lib/auth";
import { PageHeader, Card } from "@/components/ui/PageHeader";

export const dynamic = "force-dynamic";

async function getAdStats() {
  try {
    const sb    = getServiceClient();
    const today = new Date().toISOString().split("T")[0];
    const { data } = await sb.from("ad_ledger")
      .select("reward_type,amount,granted_at").gte("granted_at", today);
    const all = data ?? [];
    const byType: Record<string, number> = {};
    let totalAmount = 0;
    for (const row of all) {
      byType[row.reward_type] = (byType[row.reward_type] ?? 0) + 1;
      totalAmount += (row.amount ?? 0);
    }
    return { total: all.length, byType, totalAmount };
  } catch { return { total: 0, byType: {}, totalAmount: 0 }; }
}

const TYPE_CONFIG: Record<string, { icon: string; color: string; label: string }> = {
  BoardTrial:      { icon: "♟️", color: "#6366F1", label: "Board Trials" },
  VirtualCoins:   { icon: "🪙", color: "#F5A623", label: "Virtual Coins" },
  SchedulingToken:{ icon: "📅", color: "#22C55E", label: "Scheduling Tokens" },
  DailyBonus:     { icon: "🎁", color: "#EC4899", label: "Daily Bonus" },
};

const WEEKLY_DATA = [
  { day: "Mon", ads: 180, revenue: 4.2 },
  { day: "Tue", ads: 240, revenue: 5.8 },
  { day: "Wed", ads: 320, revenue: 7.1 },
  { day: "Thu", ads: 290, revenue: 6.5 },
  { day: "Fri", ads: 410, revenue: 9.2 },
  { day: "Sat", ads: 380, revenue: 8.4 },
  { day: "Sun", ads: 460, revenue: 10.3 },
];
const maxAds = Math.max(...WEEKLY_DATA.map(d => d.ads));

export default async function AnalyticsPage() {
  await requireAdminPage();
  const ads = await getAdStats();

  return (
    <div className="fade-up space-y-5">
      <PageHeader title="Analytics" subtitle="Ad performance and revenue tracking" icon="📊"/>

      {/* KPI cards */}
      <div className="grid grid-cols-2 xl:grid-cols-4 gap-4">
        {[
          { label: "Total Ads Today",     value: ads.total.toString(),       icon: "📺", color: "#6366F1", bg: "linear-gradient(135deg,#1E1B4B,#2D1B69)" },
          { label: "Completion Rate",     value: "84.2%",                    icon: "✅", color: "#22C55E", bg: "linear-gradient(135deg,#064E3B,#065F46)" },
          { label: "Revenue Today",       value: `$${(ads.total * 0.045).toFixed(2)}`, icon: "💰", color: "#F5A623", bg: "linear-gradient(135deg,#78350F,#92400E)" },
          { label: "Active Players",      value: "1,247",                    icon: "👥", color: "#EC4899", bg: "linear-gradient(135deg,#831843,#9D174D)" },
        ].map(s => (
          <div key={s.label} className="rounded-2xl p-5 relative overflow-hidden transition-transform hover:scale-[1.02]"
            style={{ background: s.bg, border: "1px solid rgba(255,255,255,0.08)" }}>
            <div className="w-11 h-11 rounded-xl flex items-center justify-center text-xl mb-3"
              style={{ background: "rgba(255,255,255,0.15)" }}>{s.icon}</div>
            <p className="text-xs font-medium uppercase tracking-wider mb-1"
              style={{ color: "rgba(255,255,255,0.65)" }}>{s.label}</p>
            <p className="text-2xl font-black text-white">{s.value}</p>
            <div className="absolute -right-4 -bottom-4 w-20 h-20 rounded-full"
              style={{ background: "rgba(255,255,255,0.08)" }}/>
          </div>
        ))}
      </div>

      {/* Chart + breakdown */}
      <div className="grid grid-cols-1 xl:grid-cols-5 gap-5">
        {/* Bar chart */}
        <Card className="xl:col-span-3">
          <div className="flex items-center justify-between mb-5">
            <h3 className="font-bold text-white flex items-center gap-2">📈 Weekly Ad Performance</h3>
            <select className="text-xs px-2 py-1 rounded-lg outline-none"
              style={{ background: "#1A1A24", border: "1px solid rgba(245,166,35,0.2)", color: "#F5A623" }}>
              <option>This Week</option><option>Last Week</option>
            </select>
          </div>
          <div className="flex items-end gap-3 h-32">
            {WEEKLY_DATA.map(d => (
              <div key={d.day} className="flex-1 flex flex-col items-center gap-1">
                <span className="text-xs" style={{ color: "#F5A623", fontSize: "10px" }}>
                  ${d.revenue}
                </span>
                <div className="w-full rounded-t-lg transition-all hover:opacity-80"
                  style={{
                    height: `${(d.ads / maxAds) * 100}px`,
                    background: "linear-gradient(180deg,#F5A623,#C07D0D)",
                    minHeight: "8px"
                  }}/>
                <span className="text-xs" style={{ color: "rgba(255,255,255,0.4)", fontSize: "10px" }}>
                  {d.day}
                </span>
              </div>
            ))}
          </div>
        </Card>

        {/* Reward type breakdown */}
        <Card className="xl:col-span-2">
          <h3 className="font-bold text-white mb-4">🎯 Ads by Reward Type</h3>
          {Object.keys(TYPE_CONFIG).map(type => {
            const cfg   = TYPE_CONFIG[type];
            const count = ads.byType[type] ?? 0;
            const pct   = ads.total > 0 ? Math.round((count / ads.total) * 100) : 0;
            return (
              <div key={type} className="mb-3">
                <div className="flex items-center justify-between mb-1">
                  <div className="flex items-center gap-2 text-sm">
                    <span>{cfg.icon}</span>
                    <span style={{ color: "rgba(255,255,255,0.7)" }}>{cfg.label}</span>
                  </div>
                  <span className="text-xs font-bold" style={{ color: cfg.color }}>
                    {count} ({pct}%)
                  </span>
                </div>
                <div className="h-1.5 rounded-full" style={{ background: "rgba(255,255,255,0.08)" }}>
                  <div className="h-full rounded-full transition-all"
                    style={{ width: `${pct || 5}%`, background: cfg.color }}/>
                </div>
              </div>
            );
          })}
          {ads.total === 0 && (
            <p className="text-gray-500 text-sm text-center py-4">No ad data for today.</p>
          )}
        </Card>
      </div>
    </div>
  );
}
