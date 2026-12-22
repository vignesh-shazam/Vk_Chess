import { PageHeader, GoldButton, Card, Toggle } from "@/components/ui/PageHeader";

const ROOMS = [
  { name: "Beginner Room",    icon: "👑", coins: "50",      color: "#6B7280", desc: "Entry: 50 Coins" },
  { name: "Casual Room",      icon: "👑", coins: "100",     color: "#22C55E", desc: "Entry: 100 Coins" },
  { name: "Advanced Room",    icon: "👑", coins: "500",     color: "#F5A623", desc: "Entry: 500 Coins" },
  { name: "Expert Room",      icon: "👑", coins: "1,000",   color: "#6366F1", desc: "Entry: 1,000 Coins" },
  { name: "Master Room",      icon: "👑", coins: "5,000",   color: "#EF4444", desc: "Entry: 5,000 Coins" },
  { name: "Grandmaster Room", icon: "♛", coins: "10,000",  color: "#EC4899", desc: "Entry: 10,000 Coins" },
];

export default function RoomsPage() {
  return (
    <div className="fade-up space-y-5">
      <PageHeader title="Rooms" subtitle="Manage game rooms & entry fees" icon="🏆">
        <GoldButton variant="primary">➕ Create Room</GoldButton>
      </PageHeader>

      {/* Room grid */}
      <div className="grid grid-cols-2 xl:grid-cols-3 gap-4">
        {ROOMS.map((r) => (
          <Card key={r.name} className="group hover:border-yellow-500/20 transition-all">
            <div className="flex items-start justify-between mb-4">
              <div className="flex items-center gap-3">
                <div className="w-12 h-12 rounded-xl flex items-center justify-center text-2xl"
                  style={{ background: `${r.color}20`, border: `1px solid ${r.color}40` }}>
                  {r.icon}
                </div>
                <div>
                  <p className="font-bold text-white">{r.name}</p>
                  <p className="text-xs" style={{ color: "rgba(255,255,255,0.4)" }}>{r.desc}</p>
                </div>
              </div>
              <Toggle checked />
            </div>
            <div className="flex items-center justify-between">
              <div>
                <p className="text-xs" style={{ color: "rgba(255,255,255,0.4)" }}>Entry Fee</p>
                <p className="text-xl font-black" style={{ color: r.color }}>
                  🪙 {r.coins}
                </p>
              </div>
              <div className="flex gap-2">
                <button className="p-2 rounded-lg text-sm hover:bg-white/5 transition-colors"
                  title="Edit" style={{ border: "1px solid rgba(255,255,255,0.08)" }}>✏️</button>
                <button className="p-2 rounded-lg text-sm hover:bg-red-500/10 transition-colors"
                  title="Delete" style={{ border: "1px solid rgba(255,255,255,0.08)" }}>🗑️</button>
              </div>
            </div>
          </Card>
        ))}
      </div>

      {/* Quick stats */}
      <div className="grid grid-cols-3 gap-4">
        {[
          { label: "Total Active Rooms", value: "6", icon: "🏆" },
          { label: "Players Online", value: "1,247", icon: "👥" },
          { label: "Matches Today", value: "3,891", icon: "🎮" },
        ].map(s => (
          <Card key={s.label}>
            <div className="flex items-center gap-3">
              <span className="text-2xl">{s.icon}</span>
              <div>
                <p className="text-xs" style={{ color: "rgba(255,255,255,0.4)" }}>{s.label}</p>
                <p className="text-xl font-black" style={{ color: "#F5A623" }}>{s.value}</p>
              </div>
            </div>
          </Card>
        ))}
      </div>
    </div>
  );
}
