import { getServiceClient } from "@/lib/supabase";
import { requireAdminPage } from "@/lib/auth";

export const dynamic = "force-dynamic";

async function getInventoryStats() {
  try {
    const sb = getServiceClient();
    const { data } = await sb
      .from("player_inventory")
      .select("item_id, ownership_state");
    const all = data ?? [];
    const byItem: Record<string, number> = {};
    for (const row of all) { byItem[row.item_id] = (byItem[row.item_id] ?? 0) + 1; }
    return byItem;
  } catch { return {}; }
}

export default async function CatalogPage() {
  await requireAdminPage();
  const stats = await getInventoryStats();

  return (
    <div>
      <h1 className="text-2xl font-bold text-white mb-6">Board Catalog</h1>
      <div className="bg-gray-800 rounded-xl p-5 border border-gray-700">
        <h2 className="text-sm font-semibold text-gray-300 mb-4">Item Ownership Counts</h2>
        {Object.keys(stats).length === 0 && <p className="text-gray-500 text-sm">No inventory data.</p>}
        {Object.entries(stats).map(([itemId, count]) => (
          <div key={itemId} className="flex justify-between py-2 border-b border-gray-700 last:border-0">
            <span className="text-sm text-gray-300">{itemId}</span>
            <span className="text-sm font-bold text-yellow-400">{count} players</span>
          </div>
        ))}
      </div>
    </div>
  );
}
