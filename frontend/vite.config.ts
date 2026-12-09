import react from "@vitejs/plugin-react";
import { defineConfig } from "vite";
import pkg from "./package.json" with { type: "json" };

// https://vite.dev/config/
export default defineConfig({
  plugins: [react()],
  // A versão do package.json (a mesma da tag do Git), mostrada no rodapé do menu
  define: { __APP_VERSION__: JSON.stringify(pkg.version) },
});
