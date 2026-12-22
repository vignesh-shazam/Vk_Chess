import { PageHeader, Card } from "@/components/ui/PageHeader";

export default function RevenuePage() {
  return (
    <div className="fade-up space-y-5">
      <PageHeader title="Revenue & Payouts" subtitle="Withdraw your AdMob earnings" icon="💰"/>

      {/* Revenue cards */}
      <div className="grid grid-cols-3 gap-4">
        {[
          { label: "Available to Redeem", value: "$1,245.60", color: "#F5A623", bg: "rgba(245,166,35,0.1)" },
          { label: "Total Earnings",      value: "$6,890.40", color: "#22C55E", bg: "rgba(34,197,94,0.1)" },
          { label: "Total Redeemed",      value: "$5,644.80", color: "#6366F1", bg: "rgba(99,102,241,0.1)" },
        ].map(r => (
          <Card key={r.label} className="text-center">
            <div className="w-12 h-12 rounded-full mx-auto mb-3 flex items-center justify-center"
              style={{ background: r.bg }}>
              <span className="text-xl">💰</span>
            </div>
            <p className="text-xs" style={{ color: "rgba(255,255,255,0.4)" }}>{r.label}</p>
            <p className="text-2xl font-black mt-1" style={{ color: r.color }}>{r.value}</p>
          </Card>
        ))}
      </div>

      {/* Redeem button */}
      <Card>
        <div className="text-center py-4">
          <button className="px-10 py-3.5 rounded-2xl text-base font-black transition-all hover:scale-105 active:scale-95"
            style={{ background: "linear-gradient(135deg,#F5A623 0%,#C07D0D 100%)", color: "#0D0D0F", boxShadow: "0 0 30px rgba(245,166,35,0.3)" }}>
            💳 Redeem / Withdraw
          </button>
          <p className="text-xs mt-3" style={{ color: "rgba(255,255,255,0.3)" }}>
            Minimum withdrawal: $10.00 · Processing time: 3-5 business days
          </p>
        </div>
      </Card>

      {/* Payout settings + flow */}
      <div className="grid grid-cols-1 xl:grid-cols-2 gap-5">
        <Card>
          <h3 className="font-bold text-white mb-4">⚙️ Payout Settings</h3>
          <div className="space-y-3">
            <div>
              <label className="text-xs font-semibold mb-2 block" style={{ color: "rgba(255,255,255,0.4)" }}>
                Payout Method
              </label>
              <select className="w-full px-4 py-2.5 rounded-xl text-sm outline-none"
                style={{ background: "#1A1A24", border: "1px solid rgba(245,166,35,0.2)", color: "#F5A623" }}>
                <option>UPI (Recommended)</option>
                <option>Bank Transfer</option>
                <option>PayPal</option>
              </select>
            </div>
            <div>
              <label className="text-xs font-semibold mb-2 block" style={{ color: "rgba(255,255,255,0.4)" }}>
                UPI ID
              </label>
              <input defaultValue="vignesh@upi" className="w-full px-4 py-2.5 rounded-xl text-sm outline-none"
                style={{ background: "#1A1A24", border: "1px solid rgba(245,166,35,0.2)", color: "rgba(255,255,255,0.7)" }}/>
            </div>
            <a href="/dashboard/analytics"
              className="inline-flex items-center gap-2 px-3 py-1.5 rounded-xl text-xs font-semibold transition-colors hover:opacity-80"
              style={{ color: "#F5A623", border: "1px solid rgba(245,166,35,0.3)", background: "rgba(245,166,35,0.1)" }}>
              📋 Payout History
            </a>
          </div>
        </Card>

        <Card>
          <h3 className="font-bold text-white mb-4">🔄 Revenue Redeem Flow</h3>
          <div className="flex items-center justify-between">
            {[
              { icon: "📺", label: "Ads run in Game App" },
              { icon: "📊", label: "Earnings accumulate" },
              { icon: "💳", label: "View & Redeem in Admin" },
              { icon: "🏦", label: "Receive to UPI / Bank" },
            ].map((step, i) => (
              <div key={i} className="flex items-center">
                <div className="text-center">
                  <div className="w-12 h-12 rounded-full flex items-center justify-center text-xl mx-auto"
                    style={{ background: "rgba(245,166,35,0.15)", border: "1px solid rgba(245,166,35,0.3)" }}>
                    {step.icon}
                  </div>
                  <p className="text-xs mt-2 max-w-16 text-center leading-tight"
                    style={{ color: "rgba(255,255,255,0.4)", fontSize: "10px" }}>
                    {step.label}
                  </p>
                </div>
                {i < 3 && (
                  <span className="mx-2 text-lg" style={{ color: "rgba(245,166,35,0.4)" }}>→</span>
                )}
              </div>
            ))}
          </div>
        </Card>
      </div>
    </div>
  );
}
