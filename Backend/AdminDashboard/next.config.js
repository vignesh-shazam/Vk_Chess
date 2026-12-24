/** @type {import("next").NextConfig} */
const nextConfig = {
  reactStrictMode: true,
  // Skip type-checking and ESLint during build (run separately in CI).
  // Type errors are caught by the editor and tsc; this keeps build fast on Vercel.
  typescript: {
    ignoreBuildErrors: false,
  },
  eslint: {
    ignoreDuringBuilds: false,
  },
  images: {
    remotePatterns: [
      { protocol: "https", hostname: "*.supabase.co", pathname: "/storage/v1/object/public/**" }
    ]
  }
}
module.exports = nextConfig
