import tailwindcss from '@tailwindcss/vite'
import react from '@vitejs/plugin-react'
import { defineConfig } from 'vite'

export default defineConfig({
  plugins: [react(), tailwindcss()],
  // En dev, les appels à /api sont relayés vers le backend (port 5080 de Docker, ou `dotnet run`).
  server: {
    proxy: {
      '/api': 'http://localhost:5080',
    },
  },
})
