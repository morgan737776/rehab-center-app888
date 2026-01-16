/**
 * ⭐ АВТОНОМНЫЙ РЕЖИМ (Offline Mode v4.1)
 * Service Worker для PWA функциональности
 */

const CACHE_NAME = 'rehabcenter-v4.1'
const OFFLINE_URL = '/offline.html'

// Список ресурсов для кэширования
const PRECACHE_RESOURCES = [
  '/',
  '/offline.html',
  '/manifest.json',
]

// Установка Service Worker
self.addEventListener('install', (event: ExtendableEvent) => {
  console.log('[Service Worker] Installing...')
  event.waitUntil(
    caches.open(CACHE_NAME).then((cache) => {
      console.log('[Service Worker] Precaching resources')
      return cache.addAll(PRECACHE_RESOURCES)
    })
  )
  self.skipWaiting()
})

// Активация Service Worker
self.addEventListener('activate', (event: ExtendableEvent) => {
  console.log('[Service Worker] Activating...')
  event.waitUntil(
    caches.keys().then((cacheNames) => {
      return Promise.all(
        cacheNames
          .filter((name) => name !== CACHE_NAME)
          .map((name) => {
            console.log('[Service Worker] Deleting old cache:', name)
            return caches.delete(name)
          })
      )
    })
  )
  return self.clients.claim()
})

// Перехват запросов (Network First стратегия)
self.addEventListener('fetch', (event: FetchEvent) => {
  // Пропускаем не-GET запросы
  if (event.request.method !== 'GET') {
    return
  }

  // Пропускаем запросы к API (они обрабатываются через IndexedDB)
  if (event.request.url.includes('/api/')) {
    return
  }

  event.respondWith(
    fetch(event.request)
      .then((response) => {
        // Клонируем ответ для кэширования
        const responseToCache = response.clone()

        caches.open(CACHE_NAME).then((cache) => {
          cache.put(event.request, responseToCache)
        })

        return response
      })
      .catch(() => {
        // Если сеть недоступна, пытаемся получить из кэша
        return caches.match(event.request).then((cachedResponse) => {
          if (cachedResponse) {
            return cachedResponse
          }

          // Если это навигационный запрос, показываем офлайн страницу
          if (event.request.mode === 'navigate') {
            return caches.match(OFFLINE_URL)
          }

          return new Response('Offline', {
            status: 503,
            statusText: 'Service Unavailable',
          })
        })
      })
  )
})

// Обработка сообщений от клиента
self.addEventListener('message', (event: MessageEvent) => {
  if (event.data && event.data.type === 'SKIP_WAITING') {
    self.skipWaiting()
  }
})

