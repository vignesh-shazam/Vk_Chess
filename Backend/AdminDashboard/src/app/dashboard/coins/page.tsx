"use client";
import { useState } from "react";
import { PageHeader, GoldButton, Card } from "@/components/ui/PageHeader";

const REWARD_SETTINGS = [
  { icon: "📺", label: "Rewarded Ad Coins",   value: "25 Coins per video",  key: "ad_coins" },
  { icon: "📅", label: "Daily Login Reward",  value: "50 Coins",            key: "daily" },
  { icon: "🏆", label: "Match Reward (Win)",  value: "100 Coins",           key: "match_win" },
  { icon: "👥", label: "Referral Reward",     value: "200 Coins",           key: "referral" },
];

export default function CoinsPage() {
  const [activeTab, setActiveTab] = useState<"settings"|"history">("settings");

  return (
    <div className="fade-up space-y-5">
      <PageHeader title="Coins & Rewards" subtitle="Manage coin rewards and game incentives" icon="🪙">
        <GoldButton variant="primary">💾 Save Changes</GoldButton>
      </PageHeader>

      {/* Tabs */}
      <div className="flex gap-2">
        {(["settings","history"] as const).map(tab => (
          <button key={tab} onClick={() => setActiveTab(tab)}
            className="px-5 py-2 rounded-xl text-sm font-semibold transition-all"
            style={activeTab === tab
              ? { background: "linear-gradient(135deg,#F5A623,#C07D0D)", color: "#0D0D0F" }
              : { background: "rgba(255,255,255,0.05)", color: "rgba(255,255,255,0.5)", border: "1px solid rgba(255,255,255,0.08)" }}>
            {tab === "settings" ? "⚙️ Reward Settings" : "📋 Reward History"}
          </button>
        ))}
      </div>

      {activeTab === "settings" && (
        <div className="space-y-4">
          <Card>
            <h3 className="font-bold text-white mb-4 flex items-center gap-2">
              <span>⚙️</span> Reward Configuration
            </h3>
            <div className="space-y-3">
              {REWARD_SETTINGS.map(r => (
                <div key={r.key} className="flex items-center justify-between py-3 px-4 rounded-xl"
                  style={{ background: "rgba(255,255,255,0.03)", border: "1px solid rgba(255,255,255,0.06)" }}>
                  <div className="flex items-center gap-3">
                    <span className="text-xl">{r.icon}</span>
                    <div>
                      <p className="text-sm font-semibold text-white">{r.label}</p>
                      <p className="text-xs" style={{ color: "#F5A623" }}>{r.value}</p>
                    </div>
                  </div>
                  <button className="px-3 py-1.5 rounded-lg text-xs font-semibold transition-colors hover:bg-yellow-500/20"
                    style={{ color: "#F5A623", border: "1px solid rgba(245,166,35,0.3)" }}>
                    ✏️ Edit
                  </button>
                </div>
              ))}
            </div>
          </Card>

          {/* Summary cards */}
          <div className="grid grid-cols-3 gap-4">
            {[
              { label: "Total Coins Issued",   value: "7,250,000", icon: "🪙", color: "#F5A623" },
              { label: "Coins from Ads Today", value: "12,450",    icon: "📺", color: "#6366F1" },
              { label: "Active Coin Holders",  value: "8,934",     icon: "👥", color: "#22C55E" },
            ].map(s => (
              <Card key={s.label}>
                <div className="text-center">
                  <span className="text-3xl">{s.icon}</span>
                  <p className="text-2xl font-black mt-2" style={{ color: s.color }}>{s.value}</p>
                  <p className="text-xs mt-1" style={{ color: "rgba(255,255,255,0.4)" }}>{s.label}</p>
                </div>
              </Card>
            ))}
          </div>
        </div>
      )}

      {activeTab === "history" && (
        <Card>
          <div className="text-center py-16">
            <span className="text-4xl">📋</span>
            <p className="text-gray-500 mt-3">Reward history will appear here once transactions are recorded.</p>
          </div>
        </Card>
      )}
    </div>
  );
}
