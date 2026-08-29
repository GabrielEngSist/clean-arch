import { defineConfig } from "vite";
import react from "@vitejs/plugin-react";

const lanPort = Number(process.env.LAN_PORT ?? process.env.PORT ?? 5173);

export default defineConfig({
  plugins: [react()],
  server: {
    host: true,
    port: lanPort,
    strictPort: true,
    allowedHosts: true,
    proxy: {
      "/api": "http://127.0.0.1:5230"
    }
  },
  preview: {
    host: true,
    port: lanPort,
    strictPort: true,
    allowedHosts: true,
    proxy: {
      "/api": "http://127.0.0.1:5230"
    }
  }
});
