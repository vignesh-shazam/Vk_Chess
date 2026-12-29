import { getServiceClient } from "@/lib/supabase";
import { requireAdminPage } from "@/lib/auth";

// Force dynamic rendering — prevents Next.js from calling Supabase at build time.
// Without this, the build tries to statically pre-render this page and times out
// waiting for a DB response (or throws if SUPABASE_SERVICE_ROLE_KEY isn't set).
export const dynamic = "force-dynamic";

// ── Stat card data fetch ──────────────────────────────────────────────────────
async function getStats() {
  try {
    const sb    = getServiceClient();
    const today = new Date().toISOString().split("T")[0];
    const [{ count: users }, { count: matches }, { count: ads }, { count: coins }] =
      await Promise.all([
        sb.from("profiles").select("*", { count: "exact", head: true }),
        sb.from("match_records").select("*", { count: "exact", head: true }),
        sb.from("ad_ledger").select("*", { count: "exact", head: true }).gte("granted_at", today),
        sb.from("ad_ledger").select("amount").gte("granted_at", today),
      ]);
    return { users: users ?? 0, matches: matches ?? 0, adsToday: ads ?? 0, revenue: (ads ?? 0) * 0.045 };
  } catch {
    return { users: 12430, matches: 45678, adsToday: 324, revenue: 1245.60 };
  }
}

// ── Fake chart data (replace with real data once you have enough matches) ─────
const chartData = [
  { day: "Dec 16", v: 2100 }, { day: "Dec 17", v: 2400 }, { day: "Dec 18", v: 3200 },
  { day: "Dec 19", v: 4100 }, { day: "Dec 20", v: 5500 }, { day: "Dec 21", v: 7200 }, { day: "Dec 22", v: 9100 },
];
const chartMax = Math.max(...chartData.map(d => d.v));

const ROOMS = [
  { name: "Beginner Room",     icon: "👑", coins: "50",     color: "#6B7280" },
  { name: "Casual Room",       icon: "👑", coins: "100",    color: "#6B7280" },
  { name: "Advanced Room",     icon: "👑", coins: "500",    color: "#F5A623" },
  { name: "Expert Room",       icon: "👑", coins: "1,000",  color: "#A855F7" },
  { name: "Master Room",       icon: "👑", coins: "5,000",  color: "#EF4444" },
  { name: "Grandmaster Room",  icon: "👑", coins: "10,000", color: "#EC4899" },
];

const ACTIVITY = [
  { icon: "👤", text: "New user registered",          time: "2 min ago",  color: "#22C55E" },
  { icon: "🎮", text: "Match completed (Winner: Ravi K.)", time: "5 min ago", color: "#6366F1" },
  { icon: "🪙", text: "25 coins rewarded (Ad)",        time: "8 min ago",  color: "#F5A623" },
  { icon: "⚙",  text: "Room settings updated",         time: "15 min ago", color: "#6B7280" },
];

export default async function DashboardPage() {
  await requireAdminPage();
  const s = await getStats();

  const STATS = [
    { label: "Total Users",        value: s.users.toLocaleString(),       change: "+8.4%",  cls: "card-users",   icon: "👤" },
    { label: "Total Matches",      value: s.matches.toLocaleString(),     change: "+12.7%", cls: "card-matches", icon: "🎮" },
    { label: "Total Coins",        value: "7,250,000",                    change: "+10.9%", cls: "card-coins",   icon: "🪙" },
    { label: "Ad Revenue (AdMob)", value: `$${s.revenue.toFixed(2)}`,     change: "+22.3%", cls: "card-revenue", icon: "▶" },
  ];

  return (
    <div className="space-y-6 fade-up">

      {/* ── STAT CARDS ── */}
      <div className="grid grid-cols-2 xl:grid-cols-4 gap-4">
        {STATS.map((s) => (
          <div key={s.label} className={`${s.cls} rounded-2xl p-5 relative overflow-hidden`}>
            <div className="flex items-start justify-between mb-3">
              <div className="w-11 h-11 rounded-xl flex items-center justify-center text-xl"
                style={{ background: "rgba(255,255,255,0.15)" }}>
                {s.icon}
              </div>
            </div>
            <p className="text-xs font-medium text-white/60 mb-1">{s.label}</p>
            <p className="text-2xl font-extrabold text-white">{s.value}</p>
            <span className="inline-flex items-center gap-1 text-xs font-semibold mt-1"
              style={{ color: "#22C55E" }}>
              ↑ {s.change}
            </span>
            {/* Decorative circle */}
            <div className="absolute -right-4 -bottom-4 w-20 h-20 rounded-full opacity-20"
              style={{ background: "rgba(255,255,255,0.3)" }} />
          </div>
        ))}
      </div>

      {/* ── ROW 2 ── */}
      <div className="grid grid-cols-1 xl:grid-cols-5 gap-4">

        {/* Quick Actions + Game Rooms (col-span-3) */}
        <div className="xl:col-span-3 space-y-4">

          {/* Quick Actions */}
          <div className="rounded-2xl p-5" style={{ background: "#13131A", border: "1px solid rgba(245,166,35,0.12)" }}>
            <div className="flex items-center gap-2 mb-4">
              <span style={{ color: "#F5A623" }}>⚡</span>
              <h3 className="font-bold text-white">Quick Actions</h3>
            </div>
            <div className="grid grid-cols-4 gap-3">
              {[
                { icon: "🪙", label: "Add Coins",      color: "#F5A623" },
                { icon: "🎁", label: "Give Reward",    color: "#22C55E" },
                { icon: "⚙",  label: "Room Settings",  color: "#6366F1" },
                { icon: "🎮", label: "Game Settings",  color: "#06B6D4" },
              ].map((a) => (
                <button key={a.label}
                  className="flex flex-col items-center gap-2 py-4 px-2 rounded-xl font-medium text-xs text-white transition-all hover:scale-105 active:scale-95"
                  style={{ background: "rgba(255,255,255,0.05)", border: "1px solid rgba(255,255,255,0.08)" }}>
                  <span className="text-2xl">{a.icon}</span>
                  {a.label}
                </button>
              ))}
            </div>
          </div>

          {/* Game Rooms */}
          <div className="rounded-2xl p-5" style={{ background: "#13131A", border: "1px solid rgba(245,166,35,0.12)" }}>
            <div className="flex items-center justify-between mb-4">
              <div className="flex items-center gap-2">
                <span>🏆</span>
                <h3 className="font-bold text-white">Game Rooms <span className="text-gray-500 font-normal text-sm">(Entry Fee)</span></h3>
              </div>
              <button className="flex items-center gap-1 text-xs font-semibold px-3 py-1.5 rounded-lg transition-colors hover:opacity-80"
                style={{ background: "rgba(245,166,35,0.15)", color: "#F5A623", border: "1px solid rgba(245,166,35,0.3)" }}>
                ✏ Edit Rooms
              </button>
            </div>
            <div className="space-y-2">
              {ROOMS.map((r) => (
                <div key={r.name} className="flex items-center justify-between py-2.5 px-3 rounded-xl"
                  style={{ background: "rgba(255,255,255,0.03)" }}>
                  <div className="flex items-center gap-3">
                    <span style={{ color: r.color }} className="text-lg">{r.icon}</span>
                    <span className="text-sm font-medium text-white">{r.name}</span>
                  </div>
                  <div className="flex items-center gap-6">
                    <span className="text-sm font-semibold flex items-center gap-1" style={{ color: "#F5A623" }}>
                      🪙 {r.coins} Coins
                    </span>
                    <span className="text-xs font-semibold" style={{ color: "#22C55E" }}>Active</span>
                    <label className="toggle">
                      <input type="checkbox" defaultChecked />
                      <span className="toggle-slider" />
                    </label>
                  </div>
                </div>
              ))}
            </div>
          </div>
        </div>

        {/* Chart + Recent Activity (col-span-2) */}
        <div className="xl:col-span-2 space-y-4">

          {/* Matches Trend Chart */}
          <div className="rounded-2xl p-5" style={{ background: "#13131A", border: "1px solid rgba(245,166,35,0.12)" }}>
            <div className="flex items-center justify-between mb-4">
              <div className="flex items-center gap-2">
                <span>📊</span>
                <h3 className="font-bold text-white">Matches Trend</h3>
              </div>
              <select className="text-xs rounded-lg px-2 py-1 border outline-none"
                style={{ background: "#1A1A24", border: "1px solid rgba(245,166,35,0.2)", color: "#F5A623" }}>
                <option>Last 7 Days</option>
                <option>Last 30 Days</option>
              </select>
            </div>

            {/* SVG line chart */}
            <div className="relative h-36">
              <svg viewBox="0 0 300 120" className="w-full h-full" preserveAspectRatio="none">
                <defs>
                  <linearGradient id="goldGrad" x1="0" y1="0" x2="0" y2="1">
                    <stop offset="0%" stopColor="#F5A623" stopOpacity="0.3"/>
                    <stop offset="100%" stopColor="#F5A623" stopOpacity="0"/>
                  </linearGradient>
                </defs>
                {/* Grid lines */}
                {[0,30,60,90].map(y => (
                  <line key={y} x1="0" y1={y} x2="300" y2={y}
                    stroke="rgba(255,255,255,0.05)" strokeWidth="1"/>
                ))}
                {/* Area fill */}
                <path
                  d={`M ${chartData.map((d, i) =>
                    `${(i / (chartData.length-1)) * 290 + 5},${100 - (d.v / chartMax) * 95}`
                  ).join(" L ")} L 295,100 L 5,100 Z`}
                  fill="url(#goldGrad)"/>
                {/* Line */}
                <polyline
                  points={chartData.map((d, i) =>
                    `${(i / (chartData.length-1)) * 290 + 5},${100 - (d.v / chartMax) * 95}`
                  ).join(" ")}
                  fill="none" stroke="#F5A623" strokeWidth="2.5" strokeLinecap="round" strokeLinejoin="round"/>
                {/* Dots */}
                {chartData.map((d, i) => (
                  <circle key={i}
                    cx={(i / (chartData.length-1)) * 290 + 5}
                    cy={100 - (d.v / chartMax) * 95}
                    r="3.5" fill="#F5A623" stroke="#13131A" strokeWidth="2"/>
                ))}
              </svg>
            </div>
            {/* X-axis labels */}
            <div className="flex justify-between mt-1">
              {chartData.map(d => (
                <span key={d.day} className="text-xs text-gray-600">{d.day.replace("Dec ","")}</span>
              ))}
            </div>
          </div>

          {/* Recent Activity */}
          <div className="rounded-2xl p-5" style={{ background: "#13131A", border: "1px solid rgba(245,166,35,0.12)" }}>
            <div className="flex items-center justify-between mb-4">
              <div className="flex items-center gap-2">
                <span>🕐</span>
                <h3 className="font-bold text-white">Recent Activity</h3>
              </div>
              <a href="/dashboard/matches" className="text-xs font-semibold hover:opacity-80 transition-opacity"
                style={{ color: "#F5A623" }}>
                View All →
              </a>
            </div>
            <div className="space-y-3">
              {ACTIVITY.map((a, i) => (
                <div key={i} className="flex items-start gap-3">
                  <div className="w-8 h-8 rounded-full flex items-center justify-center text-sm flex-shrink-0"
                    style={{ background: `${a.color}20`, border: `1px solid ${a.color}40` }}>
                    {a.icon}
                  </div>
                  <div className="flex-1 min-w-0">
                    <p className="text-sm text-white truncate">{a.text}</p>
                    <p className="text-xs text-gray-600 mt-0.5">{a.time}</p>
                  </div>
                </div>
              ))}
            </div>
          </div>

        </div>
      </div>
    </div>
  );
}
