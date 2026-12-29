"use client";
import Link from "next/link";
import { usePathname } from "next/navigation";
import { useState } from "react";
import { supabase } from "@/lib/supabase";

const NAV = [
  { href: "/dashboard",           icon: "⊞",  label: "Dashboard" },
  { href: "/dashboard/players",   icon: "👥", label: "Users" },
  { href: "/dashboard/matches",   icon: "🎮", label: "Matches" },
  { href: "/dashboard/rooms",     icon: "🏆", label: "Rooms" },
  { href: "/dashboard/coins",     icon: "🪙", label: "Coins & Rewards" },
  { href: "/dashboard/ads",       icon: "📺", label: "Ads (AdMob)" },
  { href: "/dashboard/revenue",   icon: "💰", label: "Revenue & Payouts" },
  { href: "/dashboard/support",   icon: "🎫", label: "Reviews & Support" },
  { href: "/dashboard/settings",  icon: "⚙️", label: "Settings" },
];

const NAV_SECTIONS = [
  { label: "Main", items: NAV.slice(0, 1) },
  { label: "Management", items: NAV.slice(1, 5) },
  { label: "Monetization", items: NAV.slice(5, 7) },
  { label: "System", items: NAV.slice(7) },
];

export function DashboardShell({
  adminUsername,
  children
}: {
  adminUsername: string;
  children: React.ReactNode;
}) {
  const pathname = usePathname();
  const [signingOut, setSigningOut] = useState(false);

  async function handleLogout() {
    if (signingOut) return;
    setSigningOut(true);
    try {
      await fetch("/api/admin/logout", {
        method: "POST",
        credentials: "same-origin"
      });
      await supabase.auth.signOut().catch(() => {});
    } finally {
      window.location.assign("/login");
    }
  }

  return (
    <div className="flex min-h-screen" style={{ background: "#0A0A0F" }}>

      {/* ═══════════════ SIDEBAR ═══════════════ */}
      <aside className="w-60 flex-shrink-0 flex flex-col fixed inset-y-0 left-0 z-30"
        style={{ background: "linear-gradient(180deg,#0F0F1A 0%,#0A0A12 100%)", borderRight: "1px solid rgba(245,166,35,0.12)" }}>

        {/* Logo */}
        <div className="px-5 pt-5 pb-4" style={{ borderBottom: "1px solid rgba(245,166,35,0.08)" }}>
          <div className="flex items-center gap-3">
            <svg width="32" height="32" viewBox="0 0 48 48" fill="none">
              <path d="M24 6L29 16L38 10L34 22H14L10 10L19 16L24 6Z" fill="#F5A623"/>
              <rect x="13" y="22" width="22" height="5" rx="2.5" fill="#F5A623" opacity="0.8"/>
              <ellipse cx="24" cy="40" rx="9" ry="3.5" fill="#C07D0D" opacity="0.4"/>
              <rect x="20" y="27" width="8" height="11" rx="2" fill="url(#sg)"/>
              <circle cx="24" cy="25" r="3.5" fill="#FFD166"/>
              <defs>
                <linearGradient id="sg" x1="20" y1="27" x2="28" y2="38">
                  <stop stopColor="#FFD166"/>
                  <stop offset="1" stopColor="#C07D0D"/>
                </linearGradient>
              </defs>
            </svg>
            <div>
              <div className="text-lg font-black leading-none">
                <span style={{ color: "#F5A623" }}>V</span><span className="text-white">King</span>
              </div>
              <div className="text-xs mt-0.5 px-2 py-0.5 rounded-full text-center font-semibold"
                style={{ background: "rgba(245,166,35,0.15)", color: "#F5A623", fontSize: "10px" }}>
                Admin Panel
              </div>
            </div>
          </div>
        </div>

        {/* Nav */}
        <nav className="flex-1 overflow-y-auto py-3 px-3 space-y-1">
          {NAV_SECTIONS.map(section => (
            <div key={section.label} className="mb-2">
              <p className="text-xs uppercase tracking-widest px-3 py-1 font-semibold"
                style={{ color: "rgba(245,166,35,0.35)", fontSize: "9px" }}>
                {section.label}
              </p>
              {section.items.map(item => {
                const active = pathname === item.href ||
                  (item.href !== "/dashboard" && pathname.startsWith(item.href));
                return (
                  <Link key={item.href} href={item.href}
                    className="flex items-center gap-3 px-3 py-2.5 rounded-xl text-sm font-medium transition-all duration-200 group"
                    style={active ? {
                      background: "linear-gradient(90deg,rgba(245,166,35,0.18) 0%,rgba(245,166,35,0.04) 100%)",
                      borderLeft: "3px solid #F5A623",
                      color: "#F5A623",
                      paddingLeft: "9px"
                    } : {
                      color: "rgba(255,255,255,0.5)",
                      borderLeft: "3px solid transparent",
                    }}>
                    <span className="text-base w-5 text-center transition-transform group-hover:scale-110">
                      {item.icon}
                    </span>
                    <span className={active ? "font-semibold" : "group-hover:text-white transition-colors"}>
                      {item.label}
                    </span>
                    {active && (
                      <span className="ml-auto w-1.5 h-1.5 rounded-full flex-shrink-0"
                        style={{ background: "#F5A623", boxShadow: "0 0 6px #F5A623" }} />
                    )}
                  </Link>
                );
              })}
            </div>
          ))}
        </nav>

        {/* Sign Out + edition label */}
        <div className="p-4 space-y-3" style={{ borderTop: "1px solid rgba(245,166,35,0.08)" }}>
          <button
            type="button"
            onClick={handleLogout}
            disabled={signingOut}
            className="w-full py-2 px-3 rounded-xl text-xs font-semibold text-red-300 hover:bg-red-500/15 transition-colors disabled:opacity-50"
            style={{ border: "1px solid rgba(239,68,68,0.3)" }}
          >
            {signingOut ? "Signing out..." : "Sign Out"}
          </button>
          <div className="text-center">
            <div className="text-5xl opacity-10 select-none leading-none">♛ ♞</div>
            <p className="text-xs mt-2 font-semibold"
              style={{ color: "rgba(245,166,35,0.4)", fontSize: "10px", letterSpacing: "0.1em" }}>
              SINGLE ADMIN EDITION
            </p>
          </div>
        </div>
      </aside>

      {/* ═══════════════ MAIN ═══════════════ */}
      <div className="flex-1 flex flex-col ml-60 min-w-0">

        {/* Top bar */}
        <header className="sticky top-0 z-20 flex items-center justify-between px-6 py-3"
          style={{ background: "rgba(10,10,15,0.95)", backdropFilter: "blur(12px)", borderBottom: "1px solid rgba(245,166,35,0.08)" }}>
          <div className="flex items-center gap-3">
            <button className="p-1.5 rounded-lg hover:bg-white/5 transition-colors lg:hidden">
              <svg className="w-5 h-5 text-gray-400" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M4 6h16M4 12h16M4 18h16"/>
              </svg>
            </button>
            <div>
              <h2 className="text-base font-bold text-white leading-none">
                {NAV.find(n => pathname === n.href || (n.href !== "/dashboard" && pathname.startsWith(n.href)))?.label ?? "Dashboard"}
              </h2>
              <p className="text-xs mt-0.5" style={{ color: "rgba(255,255,255,0.35)" }}>VKing Admin Panel</p>
            </div>
          </div>

          <div className="flex items-center gap-3">
            <div className="hidden md:flex items-center gap-2 px-3 py-1.5 rounded-xl"
              style={{ background: "rgba(255,255,255,0.05)", border: "1px solid rgba(255,255,255,0.08)" }}>
              <svg className="w-4 h-4" style={{ color: "rgba(255,255,255,0.3)" }} fill="none" stroke="currentColor" viewBox="0 0 24 24">
                <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M21 21l-6-6m2-5a7 7 0 11-14 0 7 7 0 0114 0z"/>
              </svg>
              <input placeholder="Search..." className="bg-transparent text-sm outline-none w-32"
                style={{ color: "rgba(255,255,255,0.5)" }} />
            </div>

            <button className="relative p-2 rounded-xl hover:bg-white/5 transition-colors"
              style={{ border: "1px solid rgba(255,255,255,0.08)" }}>
              <svg className="w-5 h-5 text-gray-400" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2}
                  d="M15 17h5l-1.405-1.405A2.032 2.032 0 0118 14.158V11a6.002 6.002 0 00-4-5.659V5a2 2 0 10-4 0v.341C7.67 6.165 6 8.388 6 11v3.159c0 .538-.214 1.055-.595 1.436L4 17h5m6 0v1a3 3 0 11-6 0v-1m6 0H9"/>
              </svg>
              <span className="absolute top-1 right-1 w-2 h-2 rounded-full bg-red-500"
                style={{ boxShadow: "0 0 6px rgba(239,68,68,0.8)" }} />
            </button>

            <div className="flex items-center gap-2 px-3 py-1.5 rounded-xl cursor-pointer transition-colors hover:bg-white/5"
              style={{ border: "1px solid rgba(245,166,35,0.2)" }}>
              <div className="w-8 h-8 rounded-full flex items-center justify-center font-bold text-sm"
                style={{ background: "linear-gradient(135deg,#F5A623 0%,#C07D0D 100%)", color: "#0D0D0F" }}>
                {(adminUsername || "A")[0].toUpperCase()}
              </div>
              <div className="hidden sm:block">
                <p className="text-xs font-bold text-white leading-tight">{adminUsername || "Admin"}</p>
                <p className="text-xs" style={{ color: "#F5A623", fontSize: "10px" }}>Admin</p>
              </div>
            </div>
          </div>
        </header>

        <main className="flex-1 overflow-auto p-6" style={{ background: "#0A0A0F" }}>
          {children}
        </main>
      </div>
    </div>
  );
}
