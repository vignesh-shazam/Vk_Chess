interface StatCardProps {
  label: string;
  value: string | number;
  change?: string;
  icon: string;
  gradient: string;
  positive?: boolean;
}

export function StatCard({ label, value, change, icon, gradient, positive = true }: StatCardProps) {
  return (
    <div className="rounded-2xl p-5 relative overflow-hidden transition-transform hover:scale-[1.02]"
      style={{ background: gradient, border: "1px solid rgba(255,255,255,0.08)" }}>
      {/* Icon */}
      <div className="w-12 h-12 rounded-xl flex items-center justify-center text-2xl mb-3"
        style={{ background: "rgba(255,255,255,0.15)", backdropFilter: "blur(4px)" }}>
        {icon}
      </div>
      <p className="text-xs font-medium uppercase tracking-wider mb-1"
        style={{ color: "rgba(255,255,255,0.65)" }}>{label}</p>
      <p className="text-3xl font-black text-white leading-none">{value}</p>
      {change && (
        <div className="flex items-center gap-1 mt-2">
          <span className="text-xs font-semibold"
            style={{ color: positive ? "#4ADE80" : "#F87171" }}>
            {positive ? "↑" : "↓"} {change}
          </span>
        </div>
      )}
      {/* Decorative circles */}
      <div className="absolute -right-6 -bottom-6 w-24 h-24 rounded-full"
        style={{ background: "rgba(255,255,255,0.08)" }} />
      <div className="absolute -right-2 -bottom-2 w-14 h-14 rounded-full"
        style={{ background: "rgba(255,255,255,0.05)" }} />
    </div>
  );
}
