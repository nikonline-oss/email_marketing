import { defineConfig } from 'vite';
import react from '@vitejs/plugin-react';

export default defineConfig({
  plugins: [react()],
  server: {
    port: 5173,
    proxy: {
      '/api': {
        target: 'http://localhost:5118',
        changeOrigin: true,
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
});
