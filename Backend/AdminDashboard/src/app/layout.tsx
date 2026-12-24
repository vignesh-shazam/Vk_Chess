import type { Metadata } from "next";
import "./globals.css";

export const metadata: Metadata = {
  title: "VKing Admin",
  description: "VKing Chess — Admin Panel",
  icons: { icon: "/favicon.ico" }
};

export default function RootLayout({ children }: { children: React.ReactNode }) {
  return (
    <html lang="en" className="dark">
      <body className="antialiased min-h-screen" style={{ background: "#0D0D0F" }}>
        {children}
      </body>
    </html>
  );
}
