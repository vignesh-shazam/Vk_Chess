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
    <div
      className="relative min-h-screen overflow-hidden flex items-center justify-center px-4 py-8 lg:px-12"
      style={{
        background: "radial-gradient(circle at 28% 55%, rgba(245,166,35,0.14) 0%, rgba(18,12,30,0.95) 45%, #06060b 100%)"
      }}
    >
      {/* Ambient gold light ribbons */}
      <div
        aria-hidden="true"
        className="pointer-events-none absolute -top-24 -left-24 w-96 h-96 rounded-full blur-3xl opacity-25"
        style={{ background: "radial-gradient(circle, #f5a623 0%, transparent 70%)" }}
      />
      <div
        aria-hidden="true"
        className="pointer-events-none absolute -bottom-24 -right-24 w-96 h-96 rounded-full blur-3xl opacity-20"
        style={{ background: "radial-gradient(circle, #f5a623 0%, transparent 70%)" }}
      />

      <div className="relative z-10 w-full max-w-6xl grid grid-cols-1 lg:grid-cols-12 gap-8 lg:gap-12 items-center">
        {/* ═══════════════ LEFT HERO PANEL ═══════════════ */}
        <div className="lg:col-span-6 flex flex-col items-center text-center select-none">
          {/* Crown + VKing Chess Wordmark */}
          <div className="flex flex-col items-center mb-4">
            <img
              src="/images/crown.png"
              alt="VKing Crown"
              className="w-20 h-20 object-contain drop-shadow-[0_0_24px_rgba(245,166,35,0.55)] mb-1"
            />
            <h1 className="text-5xl sm:text-6xl font-extrabold tracking-tight leading-none">
              <span className="bg-gradient-to-b from-amber-200 via-amber-400 to-amber-600 bg-clip-text text-transparent">
                V
              </span>
              <span className="text-white">King</span>
            </h1>
            <p className="text-xs sm:text-sm font-semibold tracking-[0.45em] text-amber-400/90 mt-1.5 uppercase">
              Chess
            </p>
            <div className="flex items-center gap-3 mt-3">
              <span className="h-px w-10 bg-gradient-to-r from-transparent to-amber-400/80" />
              <span className="text-xs sm:text-sm italic text-gray-300 tracking-wide">
                Your Next Move Starts Here.
              </span>
              <span className="h-px w-10 bg-gradient-to-l from-transparent to-amber-400/80" />
            </div>
          </div>

          {/* Golden Chessboard Hero Scene */}
          <div className="relative w-full max-w-md mt-2">
            <div
              aria-hidden="true"
              className="absolute inset-6 rounded-full blur-2xl opacity-35"
              style={{ background: "radial-gradient(circle, #f5a623 0%, transparent 70%)" }}
            />
            <img
              src="/images/home-chess-hero.png"
              alt="VKing Chess Golden King and Knights"
              className="relative w-full h-auto rounded-2xl object-contain drop-shadow-[0_18px_40px_rgba(0,0,0,0.85)]"
              style={{
                maskImage: "radial-gradient(ellipse 90% 85% at 50% 50%, black 60%, transparent 100%)",
                WebkitMaskImage: "radial-gradient(ellipse 90% 85% at 50% 50%, black 60%, transparent 100%)"
              }}
            />
          </div>
        </div>

        {/* ═══════════════ RIGHT LOGIN CARD ═══════════════ */}
        <div className="lg:col-span-6 flex justify-center">
          <div
            className="relative w-full max-w-md rounded-3xl p-7 sm:p-9 border border-amber-400/60"
            style={{
              background: "linear-gradient(165deg, rgba(24,20,34,0.92) 0%, rgba(12,10,18,0.96) 100%)",
              boxShadow: "0 0 45px rgba(245,166,35,0.18), inset 0 1px 0 rgba(255,215,120,0.18)"
            }}
          >
            {/* Subtle top-right watermark crown */}
            <svg
              aria-hidden="true"
              className="pointer-events-none absolute top-5 right-6 w-14 h-14 text-amber-400/10"
              viewBox="0 0 24 24"
              fill="currentColor"
            >
              <path d="M5 16L3 5l5.5 5L12 4l3.5 6L21 5l-2 11H5zm14 3c0 .6-.4 1-1 1H6c-.6 0-1-.4-1-1v-1h14v1z" />
            </svg>

            {/* Admin Panel Pill Badge */}
            <div className="flex justify-center mb-5">
              <div className="inline-flex items-center gap-2 rounded-full border border-amber-400/50 bg-amber-500/10 px-4 py-1.5">
                <span className="flex items-center justify-center w-6 h-6 rounded-full bg-amber-400/20 text-amber-300">
                  <svg className="w-3.5 h-3.5" viewBox="0 0 24 24" fill="currentColor">
                    <path d="M12 1L3 5v6c0 5.55 3.84 10.74 9 12 5.16-1.26 9-6.45 9-12V5l-9-4zm0 10.99h7c-.53 4.12-3.28 7.79-7 8.94V12H5V6.3l7-3.11v8.8z" />
                  </svg>
                </span>
                <span className="text-xs font-semibold tracking-wide text-amber-100">
                  Admin Panel
                </span>
              </div>
            </div>

            <div className="text-center mb-6">
              <h2 className="text-3xl font-bold text-white tracking-tight">Admin Login</h2>
              <p className="text-sm text-gray-400 mt-1">
                Access the VKing admin dashboard
              </p>
            </div>

            <form onSubmit={handleLogin} className="space-y-4">
              {/* Email */}
              <div className="relative">
                <span className="pointer-events-none absolute inset-y-0 left-3.5 flex items-center text-gray-400">
                  <svg className="w-4 h-4" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2">
                    <rect x="2" y="4" width="20" height="16" rx="2" />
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
                  className="w-full rounded-xl border border-white/10 bg-[#171923] pl-10 pr-4 py-3 text-sm text-white placeholder-gray-400 focus:outline-none focus:border-amber-400 focus:ring-1 focus:ring-amber-400/50 transition"
                />
              </div>

              {/* Password */}
              <div className="relative">
                <span className="pointer-events-none absolute inset-y-0 left-3.5 flex items-center text-gray-400">
                  <svg className="w-4 h-4" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2">
                    <rect x="3" y="11" width="18" height="11" rx="2" />
                    <path d="M7 11V7a5 5 0 0 1 10 0v4" />
                  </svg>
                </span>
                <input
                  type={showPassword ? "text" : "password"}
                  value={password}
                  onChange={e => setPassword(e.target.value)}
                  placeholder="Password"
                  required
                  autoComplete="current-password"
                  className="w-full rounded-xl border border-white/10 bg-[#171923] pl-10 pr-11 py-3 text-sm text-white placeholder-gray-400 focus:outline-none focus:border-amber-400 focus:ring-1 focus:ring-amber-400/50 transition"
                />
                <button
                  type="button"
                  onClick={() => setShowPassword(v => !v)}
                  aria-label={showPassword ? "Hide password" : "Show password"}
                  className="absolute inset-y-0 right-3 flex items-center text-gray-400 hover:text-amber-300 transition"
                >
                  {showPassword ? (
                    <svg className="w-4 h-4" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2">
                      <path d="M2 12s3-7 10-7 10 7 10 7-3 7-10 7-10-7-10-7Z" />
                      <circle cx="12" cy="12" r="3" />
                    </svg>
                  ) : (
                    <svg className="w-4 h-4" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2">
                      <path d="M9.88 9.88a3 3 0 1 0 4.24 4.24" />
                      <path d="M10.73 5.08A10.43 10.43 0 0 1 12 5c7 0 10 7 10 7a13.16 13.16 0 0 1-1.67 2.68" />
                      <path d="M6.61 6.61A13.526 13.526 0 0 0 2 12s3 7 10 7a9.74 9.74 0 0 0 5.39-1.61" />
                      <line x1="2" y1="2" x2="22" y2="22" />
                    </svg>
                  )}
                </button>
              </div>

              {/* Remember me & Forgot Password */}
              <div className="flex items-center justify-between text-xs pt-0.5">
                <label className="inline-flex items-center gap-2 cursor-pointer text-gray-300 select-none">
                  <input
                    type="checkbox"
                    checked={rememberMe}
                    onChange={e => setRememberMe(e.target.checked)}
                    className="h-4 w-4 rounded border-amber-400/50 bg-[#171923] text-amber-400 accent-amber-400"
                  />
                  <span>Remember me</span>
                </label>

                <button
                  type="button"
                  onClick={handleForgotPassword}
                  className="text-amber-400 hover:text-amber-300 font-medium transition"
                >
                  Forgot Password?
                </button>
              </div>

              {error && (
                <div className="rounded-xl border border-red-500/50 bg-red-950/50 px-3.5 py-2.5 text-xs text-red-300">
                  {error}
                </div>
              )}

              {info && (
                <div className="rounded-xl border border-amber-400/40 bg-amber-950/40 px-3.5 py-2.5 text-xs text-amber-200">
                  {info}
                </div>
              )}

              {/* Submit Button */}
              <button
                type="submit"
                disabled={loading}
                className="w-full mt-2 inline-flex items-center justify-center gap-2 rounded-full bg-gradient-to-r from-amber-300 via-amber-400 to-yellow-500 py-3 px-6 text-sm font-bold text-gray-950 shadow-[0_0_24px_rgba(245,166,35,0.4)] hover:brightness-105 active:scale-[0.99] transition disabled:opacity-60 disabled:cursor-not-allowed"
              >
                {loading ? (
                  <>
                    <svg className="animate-spin h-4 w-4" viewBox="0 0 24 24" fill="none">
                      <circle className="opacity-25" cx="12" cy="12" r="10" stroke="currentColor" strokeWidth="4" />
                      <path className="opacity-75" fill="currentColor" d="M4 12a8 8 0 018-8v8z" />
                    </svg>
                    <span>Signing in...</span>
                  </>
                ) : (
                  <>
                    <svg className="w-4 h-4" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2.4">
                      <path d="M15 3h4a2 2 0 0 1 2 2v14a2 2 0 0 1-2 2h-4" />
                      <polyline points="10 17 15 12 10 7" />
                      <line x1="15" y1="12" x2="3" y2="12" />
                    </svg>
                    <span>Login</span>
                  </>
                )}
              </button>
            </form>
          </div>
        </div>
      </div>
    </div>
  );
}
