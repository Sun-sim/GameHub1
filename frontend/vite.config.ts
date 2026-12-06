import { defineConfig, loadEnv } from "vite";
import vue from "@vitejs/plugin-vue";
import tailwind from "@tailwindcss/vite";
export default defineConfig(({ mode }) => {
  const target =
    loadEnv(mode, process.cwd(), "BACKEND_").BACKEND_URL ||
    "http://localhost:5169";
  return {
    plugins: [vue(), tailwind()],
    server: {
      proxy: {
        "/api": { target, changeOrigin: true },
        "/hubs": { target, changeOrigin: true, ws: true },
      },
    },
  };
});
