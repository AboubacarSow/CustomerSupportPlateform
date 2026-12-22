import react from '@vitejs/plugin-react'
import { defineConfig } from 'vite'

// https://vite.dev/config/
export default defineConfig({
  plugins: [react()],
  server: {
    port: 5173,
    proxy: {
      // The API runs on http://localhost:5077 during development (see launchSettings.json).
      '/api': {
        target: 'http://localhost:5077',
        changeOrigin: true,
      },
      '/health': {
        target: 'http://localhost:5077',
        changeOrigin: true,
      },
    },
  },
})
