import { defineConfig } from "vite";
import react from "@vitejs/plugin-react";
import tailwindcss from "@tailwindcss/vite";
import basicSsl from "@vitejs/plugin-basic-ssl";

export default defineConfig({
  plugins: [react(), tailwindcss(), basicSsl()],

  server: {
    host: "localhost",
    port: 5173,
    strictPort: true,

    proxy: {
      "/api": {
        target: "https://localhost:7278",
        changeOrigin: true,

        // Development only: local ASP.NET certificate.
        secure: false,
      },
    },
  },
});
