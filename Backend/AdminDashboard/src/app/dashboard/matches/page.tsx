import { getServiceClient } from "@/lib/supabase";
import type { AdminMatchRecord } from "@/types/admin";

async function getMatches(): Promise<AdminMatchRecord[]> {
  try {
    const sb = getServiceClient();
    const { data } = await sb
      .from("match_records")
      .select(`
        match_id,white_player_id,black_player_id,
        white_username:profiles!match_records_white_player_id_fkey(username),
        black_username:profiles!match_records_black_player_id_fkey(username),
        time_control,result,end_reason,ended_at,
        white_rating_before,white_rating_after,
        black_rating_before,black_rating_after
      `)
      .order("ended_at", { ascending: false })
      .limit(100);
    return (data ?? []) as unknown as AdminMatchRecord[];
  } catch { return []; }
}

export default async function MatchesPage() {
  const matches = await getMatches();

  return (
    <div>
      <h1 className="text-2xl font-bold text-white mb-6">Match Records</h1>
      <div className="overflow-x-auto">
        <table className="w-full text-sm">
          <thead>
            <tr className="text-left text-xs text-gray-400 border-b border-gray-800">
              <th className="pb-3 pr-4">White</th>
              <th className="pb-3 pr-4">Black</th>
              <th className="pb-3 pr-4">Time</th>
              <th className="pb-3 pr-4">Result</th>
              <th className="pb-3 pr-4">Reason</th>
              <th className="pb-3 pr-4">Rating ΔW</th>
              <th className="pb-3">Date</th>
            </tr>
          </thead>
          <tbody>
            {matches.map((m) => (
              <tr key={m.match_id} className="border-b border-gray-800 hover:bg-gray-800/50">
                <td className="py-2 pr-4">{(m as any).white_username?.username ?? m.white_player_id.slice(0,8)}</td>
                <td className="py-2 pr-4">{(m as any).black_username?.username ?? m.black_player_id.slice(0,8)}</td>
                <td className="py-2 pr-4">{m.time_control}</td>
                <td className="py-2 pr-4">
                  <span className={`text-xs ${m.result === "WhiteWins" ? "text-white" : m.result === "BlackWins" ? "text-gray-400" : "text-yellow-400"}`}>
                    {m.result}
                  </span>
                </td>
                <td className="py-2 pr-4 text-gray-400">{m.end_reason}</td>
                <td className="py-2 pr-4">
                  <span className={(m.white_rating_after - m.white_rating_before) >= 0 ? "text-green-400" : "text-red-400"}>
                    {m.white_rating_after - m.white_rating_before >= 0 ? "+" : ""}
                    {m.white_rating_after - m.white_rating_before}
                  </span>
                </td>
                <td className="py-2 text-gray-400">{m.ended_at?.slice(0,10)}</td>
              </tr>
            ))}
          </tbody>
        </table>
        {matches.length === 0 && <p className="text-center text-gray-500 py-8">No matches found.</p>}
      </div>
    </div>
  );
}
