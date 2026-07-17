import type { NextConfig } from "next";

const nextConfig: NextConfig = {
  images: {
    // Menu item images are served by Uyteck.WebAPI's local file storage (wwwroot/uploads) in dev.
    // In production this should be updated to the real API host.
    remotePatterns: [
      { protocol: "https", hostname: "localhost", port: "5001" },
      { protocol: "http", hostname: "localhost", port: "5000" },
      { protocol: "https", hostname: "rms-api.uytechltd.com" },
    ],
  },
};

export default nextConfig;
