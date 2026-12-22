"use client";
import { useState } from "react";
import { PageHeader, GoldButton, Card, Toggle } from "@/components/ui/PageHeader";

export default function AdsPage() {
  const [activeTab, setActiveTab] = useState<"config"|"performance">("config");

  return (
    <div className="fade-up space-y-5">
      <PageHeader title="Ads (AdMob)" subtitle="Configure and monitor AdMob ads" icon="📺">
        <GoldButton variant="primary">💾 Save Config</GoldButton>
      </PageHeader>

      <div className="flex gap-2">
        {(["config","performance"] as const).map(tab => (
          <button key={tab} onClick={() => setActiveTab(tab)}
            className="px-5 py-2 rounded-xl text-sm font-semibold transition-all"
            style={activeTab === tab
              ? { background: "linear-gradient(135deg,#F5A623,#C07D0D)", color: "#0D0D0F" }
              : { background: "rgba(255,255,255,0.05)", color: "rgba(255,255,255,0.5)", border: "1px solid rgba(255,255,255,0.08)" }}>
            {tab === "config" ? "⚙️ Configuration" : "📊 Performance"}
          </button>
        ))}
      </div>

      {activeTab === "config" && (
        <div className="grid grid-cols-1 xl:grid-cols-2 gap-5">
          <Card>
            <h3 className="font-bold text-white mb-5 flex items-center gap-2">
              <span className="text-xl">📱</span> AdMob Settings
            </h3>
            <div className="space-y-4">
              <div className="flex items-center justify-between py-3 px-4 rounded-xl"
                style={{ background: "rgba(255,255,255,0.03)" }}>
                <div>
                  <p className="text-sm font-semibold text-white">Enable Rewarded Ads</p>
                  <p className="text-xs" style={{ color: "rgba(255,255,255,0.4)" }}>Show ads to players for coin rewards</p>
                </div>
                <Toggle checked />
              </div>

              {[
                { label: "AdMob App ID",        value: "ca-app-pub-xxxxxxxx~xxxxxxxx", icon: "🔑" },
                { label: "Rewarded Ad Unit ID", value: "ca-app-pub-xxxxxxxx/rewarded", icon: "📺" },
              ].map(f => (
                <div key={f.label}>
                  <label className="text-xs font-semibold mb-2 block flex items-center gap-2"
                    style={{ color: "rgba(255,255,255,0.5)" }}>
                    <span>{f.icon}</span> {f.label}
                  </label>
                  <input defaultValue={f.value} className="w-full px-4 py-2.5 rounded-xl text-sm outline-none font-mono"
                    style={{ background: "#1A1A24", border: "1px solid rgba(245,166,35,0.2)", color: "rgba(255,255,255,0.7)" }}/>
                </div>
              ))}

              <div className="flex items-center gap-2 px-3 py-2.5 rounded-xl"
                style={{ background: "rgba(34,197,94,0.08)", border: "1px solid rgba(34,197,94,0.2)" }}>
                <div className="w-2 h-2 rounded-full bg-green-500 animate-pulse" />
                <span className="text-sm font-semibold" style={{ color: "#4ADE80" }}>Ad Status: Connected</span>
              </div>
            </div>
          </Card>

          <Card>
            <h3 className="font-bold text-white mb-5 flex items-center gap-2">
              <span className="text-xl">💰</span> Today&apos;s Revenue
            </h3>
            <div className="space-y-4">
              {[
                { label: "Today Revenue",   value: "$24.60",   color: "#F5A623" },
                { label: "This Month",      value: "$1,245.60", color: "#22C55E" },
                { label: "Total Lifetime",  value: "$6,890.40", color: "#6366F1" },
              ].map(r => (
                <div key={r.label} className="flex items-center justify-between py-3 px-4 rounded-xl"
                  style={{ background: "rgba(255,255,255,0.03)" }}>
                  <p className="text-sm" style={{ color: "rgba(255,255,255,0.5)" }}>{r.label}</p>
                  <p className="text-xl font-black" style={{ color: r.color }}>{r.value}</p>
                </div>
              ))}
              <div className="p-4 rounded-xl text-center"
                style={{ background: "linear-gradient(135deg,rgba(245,166,35,0.1),rgba(245,166,35,0.05))", border: "1px solid rgba(245,166,35,0.2)" }}>
                <p className="text-xs text-gray-500 mb-1">Available to Redeem</p>
                <p className="text-3xl font-black" style={{ color: "#F5A623" }}>$1,245.60</p>
              </div>
            </div>
          </Card>
        </div>
      )}

      {activeTab === "performance" && (
        <div className="grid grid-cols-2 xl:grid-cols-4 gap-4">
          {[
            { label: "Impressions Today", value: "2,847",  icon: "👁️",  color: "#6366F1" },
            { label: "Completion Rate",   value: "84.2%",  icon: "✅",  color: "#22C55E" },
            { label: "Revenue Today",     value: "$24.60", icon: "💰",  color: "#F5A623" },
            { label: "eCPM",             value: "$8.65",  icon: "📊",  color: "#EC4899" },
          ].map(s => (
            <Card key={s.label} className="text-center">
              <span className="text-3xl">{s.icon}</span>
              <p className="text-2xl font-black mt-2" style={{ color: s.color }}>{s.value}</p>
              <p className="text-xs mt-1" style={{ color: "rgba(255,255,255,0.4)" }}>{s.label}</p>
            </Card>
          ))}
        </div>
      )}
    </div>
  );
}
