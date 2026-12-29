"use client";
import { useState } from "react";
import { useRouter } from "next/navigation";

interface AdminActionButtonProps {
  endpoint: string;
  body?: Record<string, unknown>;
  confirmMessage?: string;
  className?: string;
  style?: React.CSSProperties;
  title?: string;
  children: React.ReactNode;
}

export function AdminActionButton({
  endpoint,
  body,
  confirmMessage,
  className,
  style,
  title,
  children
}: AdminActionButtonProps) {
  const router = useRouter();
  const [busy, setBusy] = useState(false);

  async function handleClick() {
    if (busy) return;
    if (confirmMessage && !window.confirm(confirmMessage)) return;
    setBusy(true);
    try {
      const res = await fetch(endpoint, {
        method: "POST",
        credentials: "same-origin",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify(body ?? {})
      });
      if (!res.ok) {
        const data = await res.json().catch(() => ({}));
        window.alert(data?.error ?? `Action failed (HTTP ${res.status}).`);
        return;
      }
      router.refresh();
    } catch {
      window.alert("Network error while performing admin action.");
    } finally {
      setBusy(false);
    }
  }

  return (
    <button
      type="button"
      disabled={busy}
      onClick={handleClick}
      className={className}
      style={style}
      title={title}
    >
      {children}
    </button>
  );
}
