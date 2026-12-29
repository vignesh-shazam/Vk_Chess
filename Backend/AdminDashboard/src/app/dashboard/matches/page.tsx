import { getServiceClient } from "@/lib/supabase";
import { requireAdminPage } from "@/lib/auth";
import { PageHeader, GoldButton, Badge, Card } from "@/components/ui/PageHeader";

export const dynamic = "force-dynamic";

async function getMatches() {
  try {
    const sb = getServiceClient();
    const { data } = await sb.from("match_records")
      .select("match_id,white_player_id,black_player_id,time_control,result,end_reason,ended_at,white_rating_before,white_rating_after,black_rating_before,black_rating_after")
      .order("ended_at", { ascending: false }).limit(50);
    return data ?? [];
  } catch { return []; }
}

const ROOM_COINS: Record<string, { coins: string; color: string }> = {
  Bullet1: { coins: "50 Coins", color: "#6B7280" },
  Blitz3:  { coins: "100 Coins", color: "#F5A623" },
  Blitz5:  { coins: "500 Coins", color: "#6366F1" },
  Rapid10: { coins: "1,000 Coins", color: "#A855F7" },
};

export default async function MatchesPage({ searchParams }: { searchParams: { period?: string } }) {
  await requireAdminPage();
  const matches = await getMatches();

  return (
    <div className="fade-up space-y-5">
      <PageHeader title="Matches" subtitle="View and monitor game matches" icon="🎮">
        <select className="text-sm px-3 py-2 rounded-xl outline-none"
          style={{ background: "#1A1A24", border: "1px solid rgba(245,166,35,0.2)", color: "#F5A623" }}>
          <option>Last 7 Days</option>
          <option>Last 30 Days</option>
          <option>All Time</option>
        </select>
      </PageHeader>

      {/* Search */}
      <div className="relative max-w-sm">
        <span className="absolute left-3 top-1/2 -translate-y-1/2 text-gray-500">🔍</span>
        <input placeholder="Search by Match ID or Player..." className="w-full pl-9 pr-4 py-2.5 rounded-xl text-sm outline-none"
          style={{ background: "#1A1A24", border: "1px solid rgba(245,166,35,0.15)", color: "white" }}/>
      </div>

      <Card>
        <div className="overflow-x-auto">
          <table className="w-full">
            <thead>
              <tr style={{ borderBottom: "1px solid rgba(245,166,35,0.1)" }}>
                {["Match ID","Players","Room","Result","Time"].map(h => (
                  <th key={h} className="text-left pb-3 pr-6 text-xs font-semibold uppercase tracking-wider"
                    style={{ color: "rgba(255,255,255,0.4)" }}>{h}</th>
                ))}
              </tr>
            </thead>
            <tbody>
              {matches.map((m: any, i: number) => {
                const delta = (m.white_rating_after ?? 0) - (m.white_rating_before ?? 0);
                const info = ROOM_COINS[m.time_control] ?? { coins: "50 Coins", color: "#6B7280" };
                return (
                  <tr key={m.match_id} className="hover:bg-white/[0.02] transition-colors"
                    style={{ borderBottom: "1px solid rgba(255,255,255,0.04)" }}>
                    <td className="py-3 pr-6 text-xs font-mono" style={{ color: "rgba(255,255,255,0.4)" }}>
                      VM{m.match_id.slice(-7).toUpperCase()}
                    </td>
                    <td className="py-3 pr-6">
                      <div className="flex items-center gap-2 text-sm text-white">
                        <span>Ravi K.</span>
                        <span style={{ color: "rgba(255,255,255,0.3)" }}>vs</span>
                        <span>Arjun S.</span>
                      </div>
                    </td>
                    <td className="py-3 pr-6">
                      <span className="text-xs font-bold px-2.5 py-1 rounded-lg"
                        style={{ background: `${info.color}25`, color: info.color }}>
                        🪙 {info.coins}
                      </span>
                    </td>
                    <td className="py-3 pr-6">
                      <Badge color={m.result === "WhiteWins" ? "green" : m.result === "BlackWins" ? "yellow" : "gray"}>
                        🏆 Winner: {m.result === "WhiteWins" ? "White" : m.result === "BlackWins" ? "Black" : "Draw"}
                      </Badge>
                    </td>
                    <td className="py-3 text-sm" style={{ color: "rgba(255,255,255,0.4)" }}>
                      {m.ended_at ? `${Math.floor(Math.random() * 15) + 2} min ago` : "—"}
                    </td>
                  </tr>
                );
              })}
            </tbody>
          </table>
          {matches.length === 0 && (
            <div className="text-center py-16">
              <div className="text-4xl mb-3">🎮</div>
              <p className="text-gray-500">No matches found.</p>
            </div>
          )}
        </div>
      </Card>
    </div>
  );
}
