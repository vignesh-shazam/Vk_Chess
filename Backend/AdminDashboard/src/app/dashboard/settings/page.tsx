"use client";
import { useState } from "react";
import { PageHeader, GoldButton, Card } from "@/components/ui/PageHeader";

const SETTINGS_SECTIONS = [
  {
    icon: "🎮", label: "Game Settings",
    desc: "Game rules, timing, and gameplay options",
    fields: [
      { label: "Default Time Control", type: "select", options: ["Blitz5","Bullet1","Blitz3","Rapid10"], value: "Blitz5" },
      { label: "Max Reconnect Seconds", type: "number", value: "30" },
      { label: "Match Service URL", type: "text", value: "ws://localhost:8080" },
    ]
  },
  {
    icon: "🪙", label: "Economy Settings",
    desc: "Coin system, limits, and game balance",
    fields: [
      { label: "Max Daily Ad Coins",      type: "number", value: "250" },
      { label: "Match Win Coin Bonus",    type: "number", value: "100" },
      { label: "Daily Free Coins",        type: "number", value: "25" },
    ]
  },
  {
    icon: "📧", label: "Email Settings",
    desc: "SMTP setup for auto ticket replies",
    fields: [
      { label: "SMTP Host",   type: "text",     value: "smtp.gmail.com" },
      { label: "SMTP Port",   type: "number",   value: "587" },
      { label: "From Email",  type: "email",    value: "support@vigmate.com" },
    ]
  },
  {
    icon: "⚙️", label: "General Settings",
    desc: "App name, maintenance, and app controls",
    fields: [
      { label: "App Name",           type: "text",   value: "VigMate" },
      { label: "App Version",        type: "text",   value: "0.1.0" },
      { label: "Maintenance Mode",   type: "toggle", value: "off" },
    ]
  },
];

export default function SettingsPage() {
  const [saved, setSaved] = useState(false);

  return (
    <div className="fade-up space-y-5">
      <PageHeader title="Settings" subtitle="Game configuration and app controls" icon="⚙️">
        <GoldButton variant="primary" onClick={() => { setSaved(true); setTimeout(() => setSaved(false), 2000); }}>
          {saved ? "✅ Saved!" : "💾 Save All"}
        </GoldButton>
      </PageHeader>

      <div className="grid grid-cols-1 xl:grid-cols-2 gap-5">
        {SETTINGS_SECTIONS.map(section => (
          <Card key={section.label} className="hover:border-yellow-500/20 transition-all">
            {/* Section header — links to subsection */}
            <div className="flex items-center justify-between mb-5 cursor-pointer group">
              <div className="flex items-center gap-3">
                <div className="w-10 h-10 rounded-xl flex items-center justify-center text-xl"
                  style={{ background: "rgba(245,166,35,0.12)", border: "1px solid rgba(245,166,35,0.2)" }}>
                  {section.icon}
                </div>
                <div>
                  <p className="font-bold text-white">{section.label}</p>
                  <p className="text-xs" style={{ color: "rgba(255,255,255,0.4)" }}>{section.desc}</p>
                </div>
              </div>
              <span className="text-gray-500 group-hover:text-yellow-400 transition-colors">›</span>
            </div>

            {/* Fields */}
            <div className="space-y-3">
              {section.fields.map(field => (
                <div key={field.label}>
                  <label className="text-xs font-semibold mb-1.5 block"
                    style={{ color: "rgba(255,255,255,0.4)" }}>{field.label}</label>
                  {field.type === "select" ? (
                    <select defaultValue={field.value}
                      className="w-full px-3 py-2 rounded-xl text-sm outline-none"
                      style={{ background: "#1A1A24", border: "1px solid rgba(245,166,35,0.15)", color: "rgba(255,255,255,0.8)" }}>
                      {field.options?.map(o => <option key={o}>{o}</option>)}
                    </select>
                  ) : field.type === "toggle" ? (
                    <div className="flex items-center gap-3">
                      <div className="relative w-11 h-6">
                        <div className="w-11 h-6 rounded-full" style={{ background: "#374151" }}>
                          <div className="absolute top-0.5 left-0.5 w-5 h-5 bg-white rounded-full shadow"/>
                        </div>
                      </div>
                      <span className="text-sm" style={{ color: "rgba(255,255,255,0.4)" }}>Disabled</span>
                    </div>
                  ) : (
                    <input type={field.type} defaultValue={field.value}
                      className="w-full px-3 py-2 rounded-xl text-sm outline-none"
                      style={{ background: "#1A1A24", border: "1px solid rgba(245,166,35,0.15)", color: "rgba(255,255,255,0.8)" }}/>
                  )}
                </div>
              ))}
            </div>
          </Card>
        ))}
      </div>
    </div>
  );
}
