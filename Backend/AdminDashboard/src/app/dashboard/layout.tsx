"use client";
import Link from "next/link";
import { usePathname } from "next/navigation";

const NAV = [
  { href: "/dashboard",           icon: "⊞", label: "Dashboard" },
  { href: "/dashboard/players",   icon: "👤", label: "Users" },
  { href: "/dashboard/matches",   icon: "🎮", label: "Matches" },
  { href: "/dashboard/rooms",     icon: "🏆", label: "Rooms" },
  { href: "/dashboard/catalog",   icon: "🎁", label: "Coins & Rewards" },
  { href: "/dashboard/analytics", icon: "▶", label: "Ads (AdMob)" },
  { href: "/dashboard/reports",   icon: "⚙", label: "Settings" },
];

export default function DashboardLayout({ children }: { children: React.ReactNode }) {
  const pathname = usePathname();

  return (
    <div className="flex min-h-screen" style={{ background: "#0D0D0F" }}>

      {/* ── SIDEBAR ── */}
      <aside className="w-56 flex-shrink-0 flex flex-col"
        style={{ background: "#11111A", borderRight: "1px solid rgba(245,166,35,0.12)" }}>

        {/* Logo */}
        <div className="px-5 py-5">
          <div className="flex items-center gap-2 mb-1">
            <span className="text-2xl">♛</span>
            <span className="text-xl font-extrabold" style={{ color: "#F5A623" }}>VigMate</span>
          </div>
          <span className="text-xs font-semibold tracking-widest px-2 py-0.5 rounded"
            style={{ background: "rgba(245,166,35,0.15)", color: "#F5A623" }}>
            Admin
          </span>
        </div>

        {/* Nav */}
        <nav className="flex-1 py-2 space-y-0.5 px-2">
          {NAV.map((item) => {
            const active = pathname === item.href ||
              (item.href !== "/dashboard" && pathname.startsWith(item.href));
            return (
              <Link key={item.href} href={item.href}
                className={`flex items-center gap-3 px-3 py-2.5 rounded-lg text-sm font-medium transition-all duration-150 ${
                  active ? "nav-active" : "text-gray-400 hover:text-gray-200 hover:bg-white/5"
                }`}>
                <span className="text-base w-5 text-center">{item.icon}</span>
                <span>{item.label}</span>
                {active && (
                  <span className="ml-auto w-1.5 h-1.5 rounded-full" style={{ background: "#F5A623" }} />
                )}
              </Link>
            );
          })}
        </nav>

        {/* Chess piece art */}
        <div className="p-4 text-center">
          <div className="text-6xl opacity-20 select-none">♛</div>
        </div>
      </aside>

      {/* ── MAIN ── */}
      <div className="flex-1 flex flex-col min-w-0">

        {/* Top bar */}
        <header className="flex items-center justify-between px-6 py-3 flex-shrink-0"
          style={{ background: "#11111A", borderBottom: "1px solid rgba(245,166,35,0.1)" }}>
          <div>
            <h2 className="text-lg font-bold text-white">Dashboard</h2>
            <p className="text-xs text-gray-500">VigMate Admin Panel</p>
          </div>
          <div className="flex items-center gap-4">
            {/* Bell */}
            <button className="relative p-2 rounded-lg hover:bg-white/5 transition-colors">
              <span className="text-gray-400 text-lg">🔔</span>
              <span className="absolute top-1.5 right-1.5 w-2 h-2 rounded-full bg-red-500" />
            </button>
            {/* Admin avatar */}
            <div className="flex items-center gap-2 cursor-pointer hover:bg-white/5 rounded-lg px-2 py-1 transition-colors">
              <div className="w-8 h-8 rounded-full flex items-center justify-center font-bold text-sm"
                style={{ background: "linear-gradient(135deg,#F5A623,#C07D0D)", color: "#0D0D0F" }}>
                V
              </div>
              <div className="hidden sm:block">
                <p className="text-sm font-semibold text-white leading-tight">Vignesh</p>
                <p className="text-xs text-gray-500">Admin</p>
              </div>
              <span className="text-gray-500 text-xs">▾</span>
            </div>
          </div>
        </header>

        {/* Page content */}
        <main className="flex-1 overflow-auto p-6">
          {children}
        </main>
      </div>
    </div>
  );
}
