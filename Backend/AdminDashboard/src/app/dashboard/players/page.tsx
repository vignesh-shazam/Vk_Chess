/**
 * Players management page.
 * List, search, view profile, ban / unban players.
 * All mutations go through API routes (never direct from browser to service role).
 */
import { getServiceClient } from "@/lib/supabase";
import type { AdminProfile } from "@/types/admin";

async function getPlayers(search = ""): Promise<AdminProfile[]> {
  try {
    const sb = getServiceClient();
    let q = sb
      .from("profiles")
      .select("id,username,display_name,rating,games_played,games_won,created_at,is_admin,is_banned")
      .order("created_at", { ascending: false })
      .limit(50);
    if (search) q = q.ilike("username", `%${search}%`);
    const { data } = await q;
    return (data ?? []) as AdminProfile[];
  } catch { return []; }
}

export default async function PlayersPage({ searchParams }: { searchParams: { q?: string } }) {
  const players = await getPlayers(searchParams.q);

  return (
    <div>
      <div className="flex items-center justify-between mb-6">
        <h1 className="text-2xl font-bold text-white">Players</h1>
        <form method="GET">
          <input
            name="q"
            defaultValue={searchParams.q}
            placeholder="Search username..."
            className="bg-gray-800 border border-gray-700 text-white rounded-lg px-3 py-2 text-sm w-56"
          />
        </form>
      </div>

      <div className="overflow-x-auto">
        <table className="w-full text-sm">
          <thead>
            <tr className="text-left text-xs text-gray-400 border-b border-gray-800">
              <th className="pb-3 pr-4">Username</th>
              <th className="pb-3 pr-4">Rating</th>
              <th className="pb-3 pr-4">Games</th>
              <th className="pb-3 pr-4">Won</th>
              <th className="pb-3 pr-4">Joined</th>
              <th className="pb-3 pr-4">Status</th>
              <th className="pb-3">Actions</th>
            </tr>
          </thead>
          <tbody>
            {players.map((p) => (
              <tr key={p.id} className="border-b border-gray-800 hover:bg-gray-800/50">
                <td className="py-3 pr-4 font-medium">
                  {p.username}
                  {p.is_admin && <span className="ml-2 text-xs text-yellow-400">[admin]</span>}
                </td>
                <td className="py-3 pr-4">{p.rating}</td>
                <td className="py-3 pr-4">{p.games_played}</td>
                <td className="py-3 pr-4">{p.games_won}</td>
                <td className="py-3 pr-4 text-gray-400">{p.created_at?.slice(0, 10)}</td>
                <td className="py-3 pr-4">
                  <span className={`text-xs px-2 py-0.5 rounded-full ${p.is_banned ? "bg-red-900 text-red-300" : "bg-green-900 text-green-300"}`}>
                    {p.is_banned ? "Banned" : "Active"}
                  </span>
                </td>
                <td className="py-3">
                  <a href={`/api/admin/players/${p.id}/ban`} className="text-xs text-red-400 hover:text-red-300 mr-3">
                    {p.is_banned ? "Unban" : "Ban"}
                  </a>
                  <a href={`/dashboard/players/${p.id}`} className="text-xs text-blue-400 hover:text-blue-300">
                    View
                  </a>
                </td>
              </tr>
            ))}
          </tbody>
        </table>
        {players.length === 0 && (
          <p className="text-center text-gray-500 py-8">No players found.</p>
        )}
      </div>
    </div>
  );
}
