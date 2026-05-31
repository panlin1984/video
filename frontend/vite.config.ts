import { defineConfig } from 'vite'
import vue from '@vitejs/plugin-vue'
import { resolve } from 'path'

export default defineConfig({
  plugins: [vue()],
  resolve: {
    alias: {
      '@': resolve(__dirname, 'src')
    }
  },
  server: {
    port: 5173,
    proxy: {
      '/api': {
        target: 'http://localhost:5280',
        changeOrigin: true
      },
      '/hls': {
        target: 'http://localhost:5280',
        changeOrigin: true
      },
      '/thumbnails': {
        target: 'http://localhost:5280',
        changeOrigin: true
      },
      '/hubs': {
        target: 'ws://localhost:5280',
        ws: true
      }
    }
  }
})
