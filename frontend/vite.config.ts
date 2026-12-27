import react from '@vitejs/plugin-react'
import { defineConfig, loadEnv } from 'vite'

// In development the Vite server forwards API calls to the Mono host, so the
// browser sees one origin and the backend needs no CORS policy.
const API_PREFIXES = ['/Auth', '/Patients', '/Doctors', '/Appointments']

export default defineConfig(({ mode }) => {
  const env = loadEnv(mode, process.cwd(), '')
  const target = env.HMS_API_URL ?? 'http://localhost:5293'

  return {
    plugins: [react()],
    server: {
      proxy: {
        ...Object.fromEntries(API_PREFIXES.map((prefix) => [prefix, { target, changeOrigin: true }])),
        // SignalR live notifications: WebSocket upgrade included.
        '/hubs': { target, changeOrigin: true, ws: true },
      },
    },
  }
})
