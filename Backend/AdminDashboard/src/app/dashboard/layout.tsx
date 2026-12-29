import { requireAdminPage } from "@/lib/auth";
import { DashboardShell } from "@/components/DashboardShell";

export const dynamic = "force-dynamic";

export default async function DashboardLayout({ children }: { children: React.ReactNode }) {
  const admin = await requireAdminPage();
  return <DashboardShell adminUsername={admin.username}>{children}</DashboardShell>;
}
