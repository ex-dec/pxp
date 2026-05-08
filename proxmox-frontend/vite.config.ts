import path from "path";
import react from "@vitejs/plugin-react";
import { defineConfig } from "vite";
import tailwindcss from "@tailwindcss/vite";

export default defineConfig({
  plugins: [react(), tailwindcss()],
  define: {
    global: "globalThis"
  },
  resolve: {
    alias: {
      "@": path.resolve(__dirname, "./src"),
      buffer: "buffer/"
    }
  },
  optimizeDeps: {
    include: ["buffer"]
  },
  server: {
    allowedHosts: [
      'sandbox2.lasangna.studio'
    ]
  }
});
