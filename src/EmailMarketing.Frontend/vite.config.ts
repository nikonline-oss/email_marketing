import { defineConfig, loadEnv } from 'vite';
import react from '@vitejs/plugin-react';

export default defineConfig(({ mode }) => {
  const env = loadEnv(mode, process.cwd(), '');
  const apiHeaders = env.EMAIL_MARKETING_API_KEY
    ? { 'X-Api-Key': env.EMAIL_MARKETING_API_KEY }
    : undefined;

  return {
    plugins: [react()],
    server: {
      port: 5173,
      proxy: {
        '/api': {
          target: 'http://localhost:5118',
          changeOrigin: true,
          headers: apiHeaders,
        },
        '/email-marketing': {
          target: 'http://localhost:5118',
          changeOrigin: true,
        },
        '/openapi': {
          target: 'http://localhost:5118',
          changeOrigin: true,
        },
        '/mailpit': {
          target: 'http://localhost:8025',
          changeOrigin: true,
        },
      },
    },
  };
});
