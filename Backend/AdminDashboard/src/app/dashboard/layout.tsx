/**
 * Dashboard shell layout.
 *
 * All dashboard pages are protected server-side:
 * the middleware.ts (below) validates the admin cookie before rendering.
 *
 * Sidebar navigation links to all admin sections.
 */
import Link from "next/link";

const NAV = [
  { href: "/dashboard",           label: "Overview" },
  { href: "/dashboard/players",   label: "Players" },
  { href: "/dashboard/matches",   label: "Matches" },
  { href: "/dashboard/rooms",     label: "Rooms" },
  { href: "/dashboard/catalog",   label: "Board Catalog" },
  { href: "/dashboard/reports",   label: "Reports" },
  { href: "/dashboard/analytics", label: "Analytics" },
];

export default function DashboardLayout({ children }: { children: React.ReactNode }) {
  return (
    <div className="flex min-h-screen">
      {/* Sidebar */}
      <aside className="w-56 bg-gray-900 border-r border-gray-800 flex flex-col">
        <div className="px-6 py-5 border-b border-gray-800">
          <span className="text-yellow-400 font-bold text-lg">VigMate</span>
          <span className="text-gray-400 text-xs ml-2">Admin</span>
        </div>
        <nav className="flex-1 py-4">
          {NAV.map((item) => (
            <Link
              key={item.href}
              href={item.href}
              className="block px-6 py-2.5 text-sm text-gray-300 hover:text-white hover:bg-gray-800 transition-colors"
            >
              {item.label}
            </Link>
          ))}
        </nav>
        <div className="px-6 py-4 border-t border-gray-800 text-xs text-gray-500">
          VigMate Admin v0.1
        </div>
      </aside>

      {/* Main content */}
      <main className="flex-1 overflow-auto">
        <div className="p-8">{children}</div>
      </main>
    </div>
  );
}
