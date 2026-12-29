import { getServiceClient } from "@/lib/supabase";
import { requireAdminPage } from "@/lib/auth";
import { PageHeader, GoldButton, Badge, Card } from "@/components/ui/PageHeader";
import { AdminActionButton } from "@/components/ui/AdminActionButton";

export const dynamic = "force-dynamic";

async function getPlayers(search = "") {
  try {
    const sb = getServiceClient();
    let q = sb.from("profiles")
      .select("id,username,display_name,rating,games_played,games_won,created_at,is_admin,is_banned")
      .order("created_at", { ascending: false }).limit(50);
    if (search) q = q.ilike("username", `%${search}%`);
    const { data } = await q;
    return data ?? [];
  } catch { return []; }
}

export default async function PlayersPage({ searchParams }: { searchParams: { q?: string } }) {
  await requireAdminPage();
  const players = await getPlayers(searchParams.q);

  return (
    <div className="fade-up space-y-5">
      <PageHeader title="Users" subtitle="Manage registered players" icon="👥">
        <GoldButton variant="primary">➕ Add Coins</GoldButton>
        <GoldButton variant="outline">📤 Export</GoldButton>
      </PageHeader>

      {/* Search + stats row */}
      <div className="flex flex-wrap gap-3 items-center">
        <form method="GET" className="flex-1 min-w-56 max-w-sm">
          <div className="relative">
            <span className="absolute left-3 top-1/2 -translate-y-1/2 text-gray-500">🔍</span>
            <input name="q" defaultValue={searchParams.q}
              placeholder="Search by ID, name or email..."
              className="w-full pl-9 pr-4 py-2.5 rounded-xl text-sm outline-none transition-colors"
              style={{ background: "#1A1A24", border: "1px solid rgba(245,166,35,0.2)", color: "white" }}/>
          </div>
        </form>
        <div className="flex items-center gap-2 text-sm" style={{ color: "rgba(255,255,255,0.4)" }}>
          <span>{players.length} players</span>
        </div>
      </div>

      {/* Table */}
      <Card>
        <div className="overflow-x-auto">
          <table className="w-full">
            <thead>
              <tr style={{ borderBottom: "1px solid rgba(245,166,35,0.1)" }}>
                {["#","Player","User ID","Coins","Joined On","Status","Action"].map(h => (
                  <th key={h} className="text-left pb-3 pr-4 text-xs font-semibold uppercase tracking-wider"
                    style={{ color: "rgba(255,255,255,0.4)" }}>{h}</th>
                ))}
              </tr>
            </thead>
            <tbody>
              {players.map((p: any, i: number) => (
                <tr key={p.id} className="transition-colors hover:bg-white/[0.02]"
                  style={{ borderBottom: "1px solid rgba(255,255,255,0.04)" }}>
                  <td className="py-3 pr-4 text-sm text-gray-500">{i + 1}</td>
                  <td className="py-3 pr-4">
                    <div className="flex items-center gap-3">
                      <div className="w-8 h-8 rounded-full flex items-center justify-center text-sm font-bold"
                        style={{ background: "linear-gradient(135deg,#F5A623,#C07D0D)", color: "#0D0D0F" }}>
                        {(p.username || "?")[0].toUpperCase()}
                      </div>
                      <div>
                        <p className="text-sm font-semibold text-white">{p.display_name || p.username}</p>
                        {p.is_admin && <span className="text-xs" style={{ color: "#F5A623" }}>Admin</span>}
                      </div>
                    </div>
                  </td>
                  <td className="py-3 pr-4 text-xs font-mono" style={{ color: "rgba(255,255,255,0.4)" }}>
                    VM{p.id.slice(-6).toUpperCase()}
                  </td>
                  <td className="py-3 pr-4">
                    <span className="flex items-center gap-1 text-sm font-semibold" style={{ color: "#F5A623" }}>
                      🪙 {(p.rating || 0).toLocaleString()}
                    </span>
                  </td>
                  <td className="py-3 pr-4 text-sm" style={{ color: "rgba(255,255,255,0.4)" }}>
                    {p.created_at?.slice(0, 10) ?? "—"}
                  </td>
                  <td className="py-3 pr-4">
                    <Badge color={p.is_banned ? "red" : "green"}>
                      {p.is_banned ? "Banned" : "Active"}
                    </Badge>
                  </td>
                  <td className="py-3">
                    <div className="flex items-center gap-2">
                      <AdminActionButton
                        endpoint={`/api/admin/players/${p.id}/ban`}
                        confirmMessage={p.is_banned ? "Unban this player?" : "Ban this player?"}
                        className="p-1.5 rounded-lg transition-colors hover:bg-red-500/20 disabled:opacity-50"
                        title={p.is_banned ? "Unban" : "Ban"}>
                        <span className="text-sm">{p.is_banned ? "🔓" : "🚫"}</span>
                      </AdminActionButton>
                      <button className="p-1.5 rounded-lg transition-colors hover:bg-yellow-500/20" title="Edit">
                        <span className="text-sm">✏️</span>
                      </button>
                    </div>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
          {players.length === 0 && (
            <div className="text-center py-16">
              <div className="text-4xl mb-3">👥</div>
              <p className="text-gray-500">No players found.</p>
            </div>
          )}
        </div>
      </Card>
    </div>
  );
}
