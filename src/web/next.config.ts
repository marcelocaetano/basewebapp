import type { NextConfig } from "next";

const nextConfig: NextConfig = {
  /* config options here */
  async redirects() {
    return [
      {
        source: "/signin",
        destination: "/login",
        permanent: true,
      },
      {
        source: "/sign-in",
        destination: "/login",
        permanent: true,
      },
    ];
  },
  allowedDevOrigins: [
    "demo.basewebapp.local",
    "demo.basewebapp.local:3000",
    "admin.basewebapp.local",
    "admin.basewebapp.local:3000",
    "localhost:3000"
  ]
};

export default nextConfig;
