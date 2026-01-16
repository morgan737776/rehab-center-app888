import { defineConfig } from 'vite'
import react from '@vitejs/plugin-react'
import path from 'path'

// https://vitejs.dev/config/
// Безопасное получение URL для прокси
const getApiTarget = (): string => {
  // Для прокси всегда используем VITE_API_PROXY_TARGET (полный URL)
  // VITE_API_URL может быть относительным путем (/api) и не подходит для прокси
  const proxyTarget = process.env.VITE_API_PROXY_TARGET
  if (proxyTarget && typeof proxyTarget === 'string' && proxyTarget.trim() && !proxyTarget.startsWith('/')) {
    return proxyTarget.trim()
  }
  // По умолчанию для Docker окружения
  return 'http://api:80'
}

export default defineConfig({
  plugins: [react()],
  server: {
    port: 5174,
    host: '0.0.0.0',
    strictPort: true,
    hmr: process.env.NODE_ENV === 'development' ? {
      // Vite автоматически определит правильный адрес на основе server.host
      // clientPort должен совпадать с server.port для работы через сеть
      port: 5174,
      protocol: 'ws',
      overlay: true,
    } : false,
    // Увеличиваем таймауты для стабильности
    timeout: 60000,
    keepAliveTimeout: 5000,
    watch: {
      usePolling: true,
      interval: 1000,
    },
    cors: true,
    headers: {
      'Access-Control-Allow-Origin': '*',
    },
    proxy: {
      '/api': {
        target: getApiTarget(),
        changeOrigin: true,
        secure: false,
        ws: true,
        rewrite: (path) => path.replace(/^\/api/, '/api'),
      },
      '/hubs': {
        target: getApiTarget(),
        ws: true,
        changeOrigin: true,
        secure: false,
        rewrite: (path) => path,
        configure: (proxy, _options) => {
          proxy.on('error', (err, _req, _res) => {
            console.log('Proxy error:', err)
          })
          proxy.on('proxyReqWs', (proxyReq, req, _socket) => {
            console.log('WebSocket proxy request:', req.url)
          })
        },
      },
      '/uploads': {
        target: getApiTarget(),
        changeOrigin: true,
        secure: false,
        rewrite: (path) => path,
      },
      '/health': {
        target: getApiTarget(),
        changeOrigin: true,
        secure: false,
        ws: false,
        rewrite: (path) => path,
      },
    },
  },
  preview: {
    port: 5173,
    host: '0.0.0.0',
    strictPort: true,
  },
  build: {
    outDir: 'dist',
    sourcemap: false,
    // Игнорируем ошибки для проблемных пакетов FullCalendar
    commonjsOptions: {
      ignore: ['@fullcalendar/resource', '@fullcalendar/resource-timegrid', '@fullcalendar/resource-daygrid'],
    },
    rollupOptions: {
      output: {
        manualChunks: (id) => {
          // React core - важно: все React-зависимости в один chunk
          if (
            id.includes('node_modules/react/') ||
            id.includes('node_modules/react-dom/') ||
            id.includes('node_modules/react-router/') ||
            id.includes('node_modules/react-router-dom/') ||
            id.includes('node_modules/scheduler/')
          ) {
            return 'react-vendor'
          }
          // MUI
          if (id.includes('@mui/material') || id.includes('@mui/icons-material') || id.includes('@mui/x-')) {
            return 'mui-vendor'
          }
          // React Query
          if (id.includes('@tanstack/react-query')) {
            return 'query-vendor'
          }
          // SignalR
          if (id.includes('@microsoft/signalr')) {
            return 'signalr-vendor'
          }
          // Charts (recharts)
          if (id.includes('recharts')) {
            return 'charts-vendor'
          }
          // Maps (leaflet)
          if (id.includes('leaflet')) {
            return 'maps-vendor'
          }
          // Date utilities
          if (id.includes('date-fns')) {
            return 'date-vendor'
          }
          // Forms
          if (id.includes('react-hook-form') || id.includes('yup') || id.includes('@hookform')) {
            return 'forms-vendor'
          }
          // DnD
          if (id.includes('react-dnd') || id.includes('dnd-core')) {
            return 'dnd-vendor'
          }
          // Если модуль больше 100KB, выделяем отдельно
          if (id.includes('node_modules')) {
            return 'vendor-misc'
          }
        },
      },
    },
    chunkSizeWarningLimit: 1000, // Увеличиваем лимит предупреждений
  },
  optimizeDeps: {
    include: [
      'react',
      'react-dom',
      'react-router-dom',
      '@emotion/react',
      '@emotion/styled',
      'date-fns',
      'date-fns/locale',
      '@fullcalendar/core',
      '@fullcalendar/react',
      '@fullcalendar/daygrid',
      '@fullcalendar/timegrid',
      '@fullcalendar/interaction',
      '@fullcalendar/rrule',
      '@tanstack/react-virtual',
      '@monaco-editor/react',
    ],
    exclude: [
      '@fullcalendar/resource',
      '@fullcalendar/resource-timegrid',
      '@fullcalendar/resource-daygrid',
    ],
    esbuildOptions: {
      plugins: [],
      // Игнорируем ошибки разрешения для проблемных пакетов
      logOverride: {
        'this-is-undefined-in-esm': 'silent',
      },
    },
    force: true, // Принудительная пересборка зависимостей
  },
  resolve: {
    alias: {
      '@': path.resolve(__dirname, './src'),
      // Жёстко указываем один экземпляр React/Emotion
      'react': path.resolve(__dirname, 'node_modules/react'),
      'react-dom': path.resolve(__dirname, 'node_modules/react-dom'),
      'react/jsx-runtime': path.resolve(__dirname, 'node_modules/react/jsx-runtime.js'),
      'react/jsx-dev-runtime': path.resolve(__dirname, 'node_modules/react/jsx-dev-runtime.js'),
      '@emotion/react': path.resolve(__dirname, 'node_modules/@emotion/react'),
      '@emotion/styled': path.resolve(__dirname, 'node_modules/@emotion/styled'),
    },
    dedupe: [
      'react',
      'react-dom',
      'react-router',
      'react-router-dom',
      '@emotion/react',
      '@emotion/styled',
      'react/jsx-runtime',
      'react/jsx-dev-runtime',
      'date-fns',
    ],
  },
})
















