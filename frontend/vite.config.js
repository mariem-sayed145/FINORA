import { defineConfig, loadEnv } from 'vite';
import react from '@vitejs/plugin-react';

/**
 * Dev server proxies /api to the ASP.NET backend so the React app and the
 * API share one origin during development (no CORS tuning needed).
 */
export default defineConfig(({ mode }) => {
  const env = loadEnv(mode, process.cwd(), '');
  return {
    plugins: [react()],
    server: {
      host: '0.0.0.0',
      port: 5173,
      strictPort: true,
      watch: {
        // Docker Desktop bind mounts on Windows may not emit native file events.
        usePolling: env.VITE_USE_POLLING === 'true',
        interval: 300,
      },
      proxy: {
        '/api': {
          target: env.VITE_API_PROXY ?? 'http://localhost:5290',
          changeOrigin: true,
        },
        '/hubs': {
          target: env.VITE_API_PROXY ?? 'http://localhost:5290',
          changeOrigin: true,
          ws: true,
        },
      },
    },
  };
});
