"use client";
import Link from "next/link";

export default function NotFound() {
  return (
    <div className="min-h-screen flex flex-col items-center justify-center relative overflow-hidden"
      style={{ background: "radial-gradient(ellipse at center, #1A1200 0%, #0D0D0F 60%)" }}>

      {/* Background chess board pattern */}
      <div className="absolute inset-0 opacity-5" style={{
        backgroundImage: "repeating-conic-gradient(#F5A623 0% 25%, transparent 0% 50%)",
        backgroundSize: "60px 60px"
      }}/>

      {/* Gold ambient glow */}
      <div className="absolute top-1/2 left-1/2 -translate-x-1/2 -translate-y-1/2 w-96 h-96 rounded-full"
        style={{ background: "radial-gradient(circle, rgba(245,166,35,0.12) 0%, transparent 70%)", filter: "blur(40px)" }}/>

      {/* Logo */}
      <div className="relative z-10 text-center mb-8">
        <div className="flex items-center justify-center gap-2 mb-1">
          <span className="text-4xl" style={{ filter: "drop-shadow(0 0 12px #F5A623)" }}>♛</span>
          <span className="text-4xl font-black">
            <span style={{ color: "#F5A623" }}>Vig</span>
            <span className="text-white">Mate</span>
          </span>
        </div>
        <p className="text-sm tracking-[0.3em] uppercase" style={{ color: "rgba(255,255,255,0.4)" }}>
          Chess Game Platform
        </p>
        <div className="flex items-center gap-3 mt-2 justify-center">
          <div className="h-px w-16" style={{ background: "rgba(245,166,35,0.3)" }}/>
          <div className="w-1.5 h-1.5 rounded-full" style={{ background: "#F5A623" }}/>
          <div className="h-px w-16" style={{ background: "rgba(245,166,35,0.3)" }}/>
        </div>
      </div>

      {/* 404 with chess piece */}
      <div className="relative z-10 flex items-center justify-center mb-6">
        {/* 4 */}
        <div className="text-[140px] font-black leading-none select-none"
          style={{ color: "transparent", WebkitTextStroke: "2px rgba(245,166,35,0.6)",
            textShadow: "0 0 40px rgba(245,166,35,0.3)", fontFamily: "serif" }}>
          4
        </div>
        {/* King chess piece */}
        <div className="mx-2 relative">
          <div className="text-8xl leading-none select-none"
            style={{ color: "#F5A623", filter: "drop-shadow(0 0 20px rgba(245,166,35,0.6))", fontFamily: "serif" }}>
            ♔
          </div>
          {/* Glow ring */}
          <div className="absolute inset-0 rounded-full"
            style={{ background: "radial-gradient(circle, rgba(245,166,35,0.3) 0%, transparent 70%)", animation: "pulse 2s infinite" }}/>
        </div>
        {/* 4 */}
        <div className="text-[140px] font-black leading-none select-none"
          style={{ color: "transparent", WebkitTextStroke: "2px rgba(245,166,35,0.6)",
            textShadow: "0 0 40px rgba(245,166,35,0.3)", fontFamily: "serif" }}>
          4
        </div>
      </div>

      {/* Fallen pawns */}
      <div className="relative z-10 flex items-center gap-16 mb-8 opacity-50">
        <span className="text-4xl -rotate-45" style={{ color: "#2D2D2D", fontFamily: "serif" }}>♟</span>
        <span className="text-4xl rotate-30" style={{ color: "#6B6B6B", fontFamily: "serif" }}>♙</span>
      </div>

      {/* Text */}
      <div className="relative z-10 text-center mb-8">
        <h1 className="text-3xl font-black mb-2">
          Page <span style={{ color: "#F5A623" }}>Not Found</span>
        </h1>
        <p className="text-sm max-w-sm" style={{ color: "rgba(255,255,255,0.4)" }}>
          Oops! The page you&apos;re looking for doesn&apos;t exist<br/>or may have been moved.
        </p>
      </div>

      {/* Buttons */}
      <div className="relative z-10 flex items-center gap-4">
        <Link href="/dashboard"
          className="flex items-center gap-2 px-6 py-3 rounded-full text-sm font-bold transition-all hover:scale-105 active:scale-95"
          style={{ background: "linear-gradient(135deg,#F5A623,#C07D0D)", color: "#0D0D0F", boxShadow: "0 0 20px rgba(245,166,35,0.3)" }}>
          🏠 Go to Home
        </Link>
        <button onClick={() => window.history.back()}
          className="flex items-center gap-2 px-6 py-3 rounded-full text-sm font-bold transition-all hover:scale-105 active:scale-95 text-white"
          style={{ border: "1px solid rgba(255,255,255,0.3)", background: "rgba(255,255,255,0.05)" }}>
          ← Go Back
        </button>
      </div>

      {/* Corner chess pieces */}
      <div className="absolute top-8 left-8 text-5xl opacity-10 select-none" style={{ fontFamily: "serif" }}>♞</div>
      <div className="absolute top-8 right-8 text-5xl opacity-10 select-none" style={{ fontFamily: "serif" }}>♞</div>
      <div className="absolute bottom-8 left-8 text-5xl opacity-5 select-none" style={{ fontFamily: "serif" }}>♜</div>
      <div className="absolute bottom-8 right-8 text-5xl opacity-5 select-none" style={{ fontFamily: "serif" }}>♜</div>

      <style>{`
        @keyframes pulse { 0%,100%{opacity:0.3;transform:scale(1)} 50%{opacity:0.7;transform:scale(1.1)} }
      `}</style>
    </div>
  );
}
