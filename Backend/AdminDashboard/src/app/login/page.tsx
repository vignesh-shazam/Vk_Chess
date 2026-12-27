"use client";
import { useState } from "react";
import { supabase } from "@/lib/supabase";

export default function LoginPage() {
  const [email,        setEmail]        = useState("");
  const [password,     setPassword]     = useState("");
  const [showPassword, setShowPassword] = useState(false);
  const [rememberMe,   setRememberMe]   = useState(true);
  const [error,        setError]        = useState("");
  const [info,         setInfo]         = useState("");
  const [loading,      setLoading]      = useState(false);

  function clearAdminCookie() {
    document.cookie = "admin-token=; path=/; expires=Thu, 01 Jan 1970 00:00:00 GMT; SameSite=Lax";
  }

  async function handleLogin(e: React.FormEvent) {
    e.preventDefault();
    setLoading(true);
    setError("");
    setInfo("");

    try {
      const { data, error: authErr } = await supabase.auth.signInWithPassword({
        email: email.trim(),
        password
      });

      if (authErr || !data?.session?.access_token) {
        setError(authErr?.message ?? "Login failed. Check your email and password.");
        return;
      }

      const maxAgeSecs = rememberMe ? 60 * 60 * 24 : 60 * 60;
      const expires    = new Date(Date.now() + maxAgeSecs * 1000).toUTCString();
      document.cookie  = `admin-token=${data.session.access_token}; path=/; expires=${expires}; SameSite=Lax`;

      // Verify server-side middleware + is_admin authorization before leaving /login
      const verifyRes = await fetch("/api/admin/config", {
        method: "GET",
        credentials: "same-origin",
        cache: "no-store"
      });

      if (verifyRes.status === 401) {
        clearAdminCookie();
        setError("Session verification failed (401). Please check Supabase configuration and try again.");
        return;
      }

      if (verifyRes.status === 403) {
        clearAdminCookie();
        setError("Access denied: this account does not have admin privileges.");
        return;
      }

      if (!verifyRes.ok && verifyRes.status !== 500) {
        clearAdminCookie();
        setError(`Unexpected authorization response (HTTP ${verifyRes.status}).`);
        return;
      }

      window.location.assign("/dashboard");
    } catch (err) {
      clearAdminCookie();
      const msg = err instanceof Error ? err.message : "Unable to reach authentication server.";
      setError(msg);
    } finally {
      setLoading(false);
    }
  }

  async function handleForgotPassword() {
    setError("");
    setInfo("");
    const trimmed = email.trim();
    if (!trimmed) {
      setError("Enter your admin email above first to request a password reset.");
      return;
    }
    try {
      const { error: resetErr } = await supabase.auth.resetPasswordForEmail(trimmed);
      if (resetErr) {
        setError(resetErr.message);
      } else {
        setInfo("If this admin email exists, a password reset link has been sent.");
      }
    } catch (err) {
      setError(err instanceof Error ? err.message : "Failed to send reset email.");
    }
  }

  return (
    <div className="relative min-h-screen w-full overflow-x-hidden bg-[#050509] select-none">
      {/* ═══════════════ FULL-BLEED CINEMATIC CHESSBOARD BACKDROP ═══════════════ */}
      <img
        src="/images/admin-login-bg.jpg"
        alt=""
        aria-hidden="true"
        className="pointer-events-none fixed inset-0 h-full w-full object-cover object-[26.3%_center]"
      />
      {/* Subtle edge vignette to preserve crisp legibility on ultra-wide & narrow screens */}
      <div
        aria-hidden="true"
        className="pointer-events-none fixed inset-0"
        style={{
          background:
            "radial-gradient(circle at 26.3% 58%, transparent 18%, rgba(4,4,8,0.22) 72%, rgba(4,4,8,0.5) 100%)"
        }}
      />

      {/* ═══════════════ FULL-SCREEN STAGE (PINNED TO MEASURED KING & CARD COORDS) ═══════════════ */}
      <div className="relative z-10 min-h-screen w-full flex flex-col lg:block items-center justify-center px-5 py-8 lg:p-0 gap-7">
        {/* ─── LEFT: CREST + WORDMARK (EXACTLY CENTERED AT X=26.3%, ABOVE KING CROSS Y=42.7%) ─── */}
        <div className="flex flex-col items-center text-center lg:absolute lg:left-[26.3%] lg:top-[2.4vh] lg:-translate-x-1/2 lg:w-[min(38vw,460px)]">
          <div className="relative flex flex-col items-center">
            {/* Soft warm halo behind crest */}
            <div
              aria-hidden="true"
              className="pointer-events-none absolute -top-3 h-40 w-40 lg:h-[22vh] lg:w-[22vh] rounded-full blur-3xl opacity-25"
              style={{ background: "radial-gradient(circle, #f5a623 0%, transparent 70%)" }}
            />
            <img
              src="/images/vmate-crest.png"
              alt="VKing Royal Chess Crest"
              className="relative w-[160px] sm:w-[200px] lg:w-auto lg:h-[26.2vh] lg:max-h-[290px] h-auto object-contain drop-shadow-[0_10px_28px_rgba(0,0,0,0.9)]"
            />

            {/* VKing Wordmark */}
            <h1
              className="relative -mt-1.5 lg:mt-[-0.8vh] text-5xl sm:text-6xl lg:text-[clamp(3rem,9vh,5.8rem)] font-black italic tracking-[-0.03em] leading-[0.95]"
              style={{
                fontFamily: "'Montserrat', 'Inter', sans-serif",
                filter: "drop-shadow(0 6px 16px rgba(0,0,0,0.92))"
              }}
            >
              <span
                className="bg-clip-text text-transparent pr-0.5"
                style={{
                  backgroundImage: "linear-gradient(180deg, #FFF3B0 0%, #FFC933 42%, #D48806 100%)"
                }}
              >
                V
              </span>
              <span
                className="bg-clip-text text-transparent"
                style={{
                  backgroundImage: "linear-gradient(180deg, #FFFFFF 0%, #F1F5F9 55%, #B8C2D1 100%)"
                }}
              >
                King
              </span>
            </h1>

            {/* Tagline with tapered gold flare dividers */}
            <div className="mt-2 lg:mt-[0.9vh] flex items-center justify-center gap-2.5 sm:gap-3">
              <span
                className="block h-[2px] w-8 sm:w-12 rounded-full"
                style={{ background: "linear-gradient(90deg, transparent 0%, #F5A623 85%, #FFD666 100%)" }}
              />
              <span
                className="text-xs sm:text-sm lg:text-[clamp(13px,2vh,22px)] italic font-medium text-white/95 tracking-wide whitespace-nowrap"
                style={{ textShadow: "0 2px 10px rgba(0,0,0,0.95)" }}
              >
                Rule Every Move
              </span>
              <span
                className="block h-[2px] w-8 sm:w-12 rounded-full"
                style={{ background: "linear-gradient(90deg, #FFD666 0%, #F5A623 15%, transparent 100%)" }}
              />
            </div>
          </div>
        </div>

        {/* ─── RIGHT: GLOWING GOLD GLASSMORPHIC ADMIN LOGIN CARD ─── */}
        <div className="w-full max-w-[560px] lg:max-w-none lg:absolute lg:right-[5.8%] lg:top-1/2 lg:-translate-y-1/2 lg:w-[min(47vw,660px)]">
          <div
            className="relative w-full rounded-[28px] px-6 py-7 sm:px-10 sm:py-9 lg:px-[clamp(2rem,3.4vw,3.4rem)] lg:py-[clamp(1.75rem,4.4vh,3rem)] select-text"
            style={{
              background:
                "linear-gradient(155deg, rgba(16, 15, 22, 0.72) 0%, rgba(10, 9, 14, 0.82) 60%, rgba(18, 12, 6, 0.78) 100%)",
              backdropFilter: "blur(9px)",
              WebkitBackdropFilter: "blur(9px)",
              border: "1.75px solid rgba(255, 200, 74, 0.92)",
              boxShadow:
                "0 0 18px rgba(255, 178, 36, 0.42), 0 0 58px rgba(245, 158, 11, 0.2), inset 0 0 26px rgba(245, 166, 35, 0.14), inset 0 1px 0 rgba(255, 240, 180, 0.45)"
            }}
          >
            {/* Subtle watermark crown in top-right corner */}
            <svg
              aria-hidden="true"
              className="pointer-events-none absolute top-4 right-5 w-20 h-20 rotate-[14deg]"
              style={{ color: "rgba(245, 166, 35, 0.22)" }}
              viewBox="0 0 64 48"
              fill="currentColor"
            >
              <path d="M8 38L4 14l14 10L32 6l14 18 14-10-4 24H8zm0 4h48v4H8v-4z" />
              <circle cx="4" cy="12" r="3" />
              <circle cx="32" cy="5" r="3.5" />
              <circle cx="60" cy="12" r="3" />
            </svg>

            {/* Admin Panel shield-lock pill badge */}
            <div className="flex justify-center mb-4 lg:mb-[2.2vh]">
              <div className="relative inline-flex items-center">
                {/* Shield icon */}
                <span
                  className="relative z-10 flex items-center justify-center w-12 h-12 -mr-5"
                  style={{ filter: "drop-shadow(0 0 12px rgba(255,192,40,0.45))" }}
                >
                  <svg className="w-12 h-12" viewBox="0 0 48 52" fill="none">
                    <path
                      d="M24 3L6 10v14c0 12.2 7.7 22.8 18 26 10.3-3.2 18-13.8 18-26V10L24 3z"
                      fill="#120E08"
                      stroke="#FFC933"
                      strokeWidth="3.5"
                    />
                    <path
                      d="M24 9L11 14v10c0 9 5.5 16.8 13 19.3C31.5 40.8 37 33 37 24V14L24 9z"
                      fill="url(#shieldGold)"
                    />
                    <rect x="18" y="24" width="12" height="9.5" rx="2" fill="#120E08" />
                    <path d="M20.5 24v-2.8a3.5 3.5 0 0 1 7 0V24" stroke="#120E08" strokeWidth="2.4" fill="none" />
                    <circle cx="24" cy="28" r="1.4" fill="#FFC933" />
                    <path d="M23.3 29h1.4l.4 2.5h-2.2l.4-2.5z" fill="#FFC933" />
                    <defs>
                      <linearGradient id="shieldGold" x1="11" y1="9" x2="37" y2="43" gradientUnits="userSpaceOnUse">
                        <stop stopColor="#FFE47A" />
                        <stop offset="0.55" stopColor="#FDB813" />
                        <stop offset="1" stopColor="#D48806" />
                      </linearGradient>
                    </defs>
                  </svg>
                </span>
                {/* Pill label */}
                <span
                  className="inline-flex items-center rounded-full border border-amber-400/75 bg-[#0e0c0a]/85 pl-8 pr-6 py-2 text-sm sm:text-base font-semibold text-white tracking-wide"
                  style={{ boxShadow: "0 0 12px rgba(245,166,35,0.18)" }}
                >
                  Admin Panel
                </span>
              </div>
            </div>

            {/* Heading & Subtitle */}
            <div className="text-center mb-6 lg:mb-[3vh]">
              <h2 className="text-3xl sm:text-[40px] font-bold text-white tracking-tight leading-tight">
                Admin Login
              </h2>
              <p className="text-sm sm:text-[16px] text-slate-300 mt-1.5 font-normal">
                Access the VKing admin dashboard
              </p>
            </div>

            {/* Login Form */}
            <form onSubmit={handleLogin} className="space-y-3.5 lg:space-y-[2vh]">
              {/* Admin Email Input */}
              <div className="relative">
                <span className="pointer-events-none absolute inset-y-0 left-4 flex items-center text-white/90">
                  <svg className="w-5 h-5" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.9" strokeLinecap="round" strokeLinejoin="round">
                    <rect x="2" y="4" width="20" height="16" rx="2.5" />
                    <path d="m22 7-8.97 5.7a1.94 1.94 0 0 1-2.06 0L2 7" />
                  </svg>
                </span>
                <input
                  type="email"
                  value={email}
                  onChange={e => setEmail(e.target.value)}
                  placeholder="Admin Email"
                  required
                  autoComplete="email"
                  className="w-full h-[54px] rounded-xl border border-slate-400/45 bg-[#1b202e]/80 pl-12 pr-4 text-[15px] text-white placeholder-slate-300/80 transition focus:outline-none focus:border-amber-400 focus:ring-2 focus:ring-amber-400/35"
                />
              </div>

              {/* Password Input */}
              <div className="relative">
                <span className="pointer-events-none absolute inset-y-0 left-4 flex items-center text-white/90">
                  <svg className="w-5 h-5" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.9" strokeLinecap="round" strokeLinejoin="round">
                    <rect x="4" y="11" width="16" height="10" rx="2.5" />
                    <path d="M8 11V7a4 4 0 0 1 8 0v4" />
                  </svg>
                </span>
                <input
                  type={showPassword ? "text" : "password"}
                  value={password}
                  onChange={e => setPassword(e.target.value)}
                  placeholder="Password"
                  required
                  autoComplete="current-password"
                  className="w-full h-[54px] rounded-xl border border-slate-400/45 bg-[#1b202e]/80 pl-12 pr-12 text-[15px] text-white placeholder-slate-300/80 transition focus:outline-none focus:border-amber-400 focus:ring-2 focus:ring-amber-400/35"
                />
                <button
                  type="button"
                  onClick={() => setShowPassword(v => !v)}
                  aria-label={showPassword ? "Hide password" : "Show password"}
                  className="absolute inset-y-0 right-4 flex items-center text-white/85 hover:text-amber-300 transition"
                >
                  {showPassword ? (
                    <svg className="w-5 h-5" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.9" strokeLinecap="round" strokeLinejoin="round">
                      <path d="M2 12s3-7 10-7 10 7 10 7-3 7-10 7-10-7-10-7Z" />
                      <circle cx="12" cy="12" r="3" />
                    </svg>
                  ) : (
                    <svg className="w-5 h-5" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.9" strokeLinecap="round" strokeLinejoin="round">
                      <path d="M17.94 17.94A10.07 10.07 0 0 1 12 20c-7 0-11-8-11-8a18.45 18.45 0 0 1 5.06-5.94" />
                      <path d="M9.9 4.24A9.12 9.12 0 0 1 12 4c7 0 11 8 11 8a18.5 18.5 0 0 1-2.16 3.19" />
                      <path d="M14.12 14.12a3 3 0 1 1-4.24-4.24" />
                      <line x1="2" y1="2" x2="22" y2="22" />
                    </svg>
                  )}
                </button>
              </div>

              {/* Remember me & Forgot Password */}
              <div className="flex items-center justify-between pt-1 pb-1 text-sm">
                <label className="inline-flex items-center gap-2.5 cursor-pointer text-white/95 select-none">
                  <button
                    type="button"
                    role="checkbox"
                    aria-checked={rememberMe}
                    onClick={() => setRememberMe(v => !v)}
                    className={`flex items-center justify-center w-[22px] h-[22px] rounded-[6px] transition ${
                      rememberMe
                        ? "bg-gradient-to-b from-[#FFE066] to-[#F5A623] text-[#111111] shadow-[0_0_10px_rgba(245,166,35,0.4)]"
                        : "border border-slate-400/60 bg-[#1b202e]/80"
                    }`}
                  >
                    {rememberMe && (
                      <svg className="w-3.5 h-3.5" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="3.5" strokeLinecap="round" strokeLinejoin="round">
                        <polyline points="20 6 9 17 4 12" />
                      </svg>
                    )}
                  </button>
                  <span>Remember me</span>
                </label>

                <button
                  type="button"
                  onClick={handleForgotPassword}
                  className="text-[#FFD04D] hover:text-[#FFE58F] font-medium transition"
                >
                  Forgot Password?
                </button>
              </div>

              {error && (
                <div className="rounded-xl border border-red-400/50 bg-red-950/70 px-4 py-2.5 text-xs sm:text-sm text-red-200">
                  {error}
                </div>
              )}

              {info && (
                <div className="rounded-xl border border-amber-400/45 bg-amber-950/60 px-4 py-2.5 text-xs sm:text-sm text-amber-100">
                  {info}
                </div>
              )}

              {/* Gold Pill Login Button */}
              <div className="pt-2">
                <button
                  type="submit"
                  disabled={loading}
                  className="w-full h-[58px] inline-flex items-center justify-center gap-2.5 rounded-full text-[20px] font-bold text-[#14110A] transition hover:brightness-105 active:scale-[0.99] disabled:opacity-60 disabled:cursor-not-allowed"
                  style={{
                    background: "linear-gradient(180deg, #FFE46B 0%, #FFC424 52%, #FFAA00 100%)",
                    boxShadow:
                      "0 0 28px rgba(255, 194, 36, 0.5), 0 8px 20px rgba(0,0,0,0.45), inset 0 1.5px 0 rgba(255,255,255,0.65)"
                  }}
                >
                  {loading ? (
                    <>
                      <svg className="animate-spin h-5 w-5" viewBox="0 0 24 24" fill="none">
                        <circle className="opacity-25" cx="12" cy="12" r="10" stroke="currentColor" strokeWidth="4" />
                        <path className="opacity-75" fill="currentColor" d="M4 12a8 8 0 018-8v8z" />
                      </svg>
                      <span>Signing in...</span>
                    </>
                  ) : (
                    <>
                      <svg className="w-6 h-6" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2.4" strokeLinecap="round" strokeLinejoin="round">
                        <path d="M15 3h4a2 2 0 0 1 2 2v14a2 2 0 0 1-2 2h-4" />
                        <polyline points="10 17 15 12 10 7" />
                        <line x1="15" y1="12" x2="3" y2="12" />
                      </svg>
                      <span>Login</span>
                    </>
                  )}
                </button>
              </div>
            </form>
          </div>
        </div>
      </div>
    </div>
  );
}
