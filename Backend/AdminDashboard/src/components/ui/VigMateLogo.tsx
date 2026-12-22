// VigMate SVG Logo — crown + chess knight + text
// Used in sidebar, login, and 404 page
export function VigMateLogo({ size = 32 }: { size?: number }) {
  return (
    <svg width={size} height={size} viewBox="0 0 48 48" fill="none" xmlns="http://www.w3.org/2000/svg">
      {/* Crown */}
      <path d="M24 4L28 14L36 8L32 20H16L12 8L20 14L24 4Z" fill="#F5A623"/>
      <path d="M24 4L28 14L36 8L32 20H16L12 8L20 14L24 4Z" fill="url(#crownGrad)" opacity="0.6"/>
      {/* Crown base */}
      <rect x="14" y="20" width="20" height="4" rx="2" fill="#F5A623"/>
      {/* Chess piece body */}
      <ellipse cx="24" cy="38" rx="8" ry="3" fill="#C07D0D" opacity="0.6"/>
      <rect x="20" y="24" width="8" height="12" rx="2" fill="#FFD166"/>
      <circle cx="24" cy="22" r="3" fill="#FFD166"/>
      <defs>
        <linearGradient id="crownGrad" x1="12" y1="4" x2="36" y2="20">
          <stop stopColor="#FFD166"/>
          <stop offset="1" stopColor="#F5A623"/>
        </linearGradient>
      </defs>
    </svg>
  );
}

export function VigMateWordmark({ className = "" }: { className?: string }) {
  return (
    <span className={`font-extrabold tracking-tight ${className}`}>
      <span style={{ color: "#F5A623" }}>Vig</span>
      <span style={{ color: "#FFFFFF" }}>Mate</span>
    </span>
  );
}
