"use client";
interface PageHeaderProps {
  title: string;
  subtitle: string;
  icon?: string;
  children?: React.ReactNode;
}

export function PageHeader({ title, subtitle, icon, children }: PageHeaderProps) {
  return (
    <div className="flex items-start justify-between mb-6">
      <div className="flex items-center gap-3">
        {icon && (
          <div className="w-10 h-10 rounded-xl flex items-center justify-center text-xl"
            style={{ background: "rgba(245,166,35,0.15)", border: "1px solid rgba(245,166,35,0.3)" }}>
            {icon}
          </div>
        )}
        <div>
          <h1 className="text-xl font-extrabold text-white">{title}</h1>
          <p className="text-sm" style={{ color: "rgba(255,255,255,0.4)" }}>{subtitle}</p>
        </div>
      </div>
      {children && <div className="flex items-center gap-2">{children}</div>}
    </div>
  );
}

export function GoldButton({ children, onClick, variant = "primary" }: {
  children: React.ReactNode;
  onClick?: () => void;
  variant?: "primary" | "outline";
}) {
  return (
    <button onClick={onClick}
      className="flex items-center gap-2 px-4 py-2 rounded-xl text-sm font-semibold transition-all hover:scale-105 active:scale-95"
      style={variant === "primary"
        ? { background: "linear-gradient(135deg,#F5A623,#C07D0D)", color: "#0D0D0F" }
        : { background: "rgba(245,166,35,0.1)", color: "#F5A623", border: "1px solid rgba(245,166,35,0.3)" }}>
      {children}
    </button>
  );
}

export function Badge({ children, color = "green" }: { children: React.ReactNode; color?: "green"|"yellow"|"red"|"gray" }) {
  const styles: Record<string, string> = {
    green:  "rgba(34,197,94,0.15)",
    yellow: "rgba(245,166,35,0.15)",
    red:    "rgba(239,68,68,0.15)",
    gray:   "rgba(107,114,128,0.15)",
  };
  const textStyles: Record<string, string> = {
    green: "#4ADE80", yellow: "#F5A623", red: "#F87171", gray: "#9CA3AF"
  };
  return (
    <span className="inline-flex items-center px-2.5 py-0.5 rounded-full text-xs font-semibold"
      style={{ background: styles[color], color: textStyles[color] }}>
      {children}
    </span>
  );
}

export function Card({ children, className = "" }: { children: React.ReactNode; className?: string }) {
  return (
    <div className={`rounded-2xl p-5 ${className}`}
      style={{ background: "#13131A", border: "1px solid rgba(245,166,35,0.1)" }}>
      {children}
    </div>
  );
}

export function Toggle({ checked = true }: { checked?: boolean }) {
  return (
    <div className="relative inline-flex items-center">
      <div className="w-11 h-6 rounded-full transition-colors"
        style={{ background: checked ? "#22C55E" : "#374151" }}>
        <div className="absolute top-0.5 w-5 h-5 bg-white rounded-full shadow transition-transform"
          style={{ transform: checked ? "translateX(22px)" : "translateX(2px)" }} />
      </div>
    </div>
  );
}
