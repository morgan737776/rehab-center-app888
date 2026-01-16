// Service Worker для офлайн-режима и кэширования
const CACHE_VERSION = 'rehabcenter-v2'
const STATIC_CACHE = `${CACHE_VERSION}-static`
const API_CACHE = `${CACHE_VERSION}-api`
const ASSETS_CACHE = `${CACHE_VERSION}-assets`

// Статические ресурсы для предкэширования
const STATIC_ASSETS = [
  '/',
  '/index.html',
  '/favicon.ico',
]

// API endpoints для кэширования (только GET запросы)
const CACHEABLE_API_PATTERNS = [
  /\/api\/services$/,
  /\/api\/staff\?activeOnly=true/,
  /\/api\/icd10/,
  /\/api\/dictionaries\/icf/,
  /\/api\/resources$/,
]

// Установка Service Worker
self.addEventListener('install', (event) => {
  console.log('[SW] Installing Service Worker...')
  event.waitUntil(
    Promise.all([
      caches.open(STATIC_CACHE).then((cache) => {
        return cache.addAll(STATIC_ASSETS).catch(err => {
          console.log('[SW] Cache addAll error:', err)
        })
      }),
      self.skipWaiting(),
    ])
  )
})

// Активация Service Worker
self.addEventListener('activate', (event) => {
  console.log('[SW] Activating Service Worker...')
  event.waitUntil(
    Promise.all([
      caches.keys().then((cacheNames) => {
        return Promise.all(
          cacheNames
            .filter((name) => !name.startsWith(CACHE_VERSION))
            .map((name) => {
              console.log('[SW] Deleting old cache:', name)
              return caches.delete(name)
            })
        )
      }),
      // Убираем clients.claim() чтобы избежать конфликтов с HMR
      // self.clients.claim(),
    ])
  )
})

// Перехват запросов
self.addEventListener('fetch', (event) => {
  const { request } = event
  const url = new URL(request.url)

  // Игнорируем не http/https запросы (например, chrome-extension://)
  if (url.protocol !== 'http:' && url.protocol !== 'https:') {
    return
  }

  // Только для GET запросов
  if (request.method !== 'GET') {
    return
  }

  // API запросы - стратегия Network First с fallback на Cache
  if (url.pathname.startsWith('/api/')) {
    event.respondWith(handleApiRequest(request))
    return
  }

  // Статические ресурсы (JS, CSS, изображения) - стратегия Cache First
  if (request.destination === 'script' || 
      request.destination === 'style' || 
      request.destination === 'image' ||
      request.destination === 'font') {
    event.respondWith(handleStaticRequest(request))
    return
  }

  // HTML страницы - стратегия Network First
  if (request.destination === 'document') {
    event.respondWith(handlePageRequest(request))
    return
  }

  // Остальные запросы - Network First
  event.respondWith(handleDefaultRequest(request))
})

// Обработка API запросов (Network First с Cache fallback)
async function handleApiRequest(request) {
  const url = new URL(request.url)
  const shouldCache = CACHEABLE_API_PATTERNS.some(pattern => pattern.test(url.pathname + url.search))

  try {
    const response = await fetch(request)
    
    // Кэшируем только успешные ответы для определенных endpoints
    if (response.status === 200 && shouldCache) {
      const cache = await caches.open(API_CACHE)
      cache.put(request, response.clone())
    }
    
    return response
  } catch (error) {
    // Если сеть недоступна, пытаемся получить из кэша
    const cachedResponse = await caches.match(request)
    if (cachedResponse) {
      return cachedResponse
    }
    
    // Если нет в кэше, возвращаем ошибку
    return new Response(
      JSON.stringify({ error: 'Офлайн режим. Данные недоступны.' }),
      {
        status: 503,
        statusText: 'Service Unavailable',
        headers: { 'Content-Type': 'application/json' }
      }
    )
  }
}

// Обработка статических ресурсов (Cache First)
async function handleStaticRequest(request) {
  const url = new URL(request.url)
  if (url.protocol !== 'http:' && url.protocol !== 'https:') {
    // Не кэшируем нестандартные схемы
    return fetch(request)
  }
  const cachedResponse = await caches.match(request)
  if (cachedResponse) {
    return cachedResponse
  }

  try {
    const response = await fetch(request)
    if (response.status === 200) {
      const cache = await caches.open(ASSETS_CACHE)
      try {
        cache.put(request, response.clone())
      } catch (err) {
        // Безопасно игнорируем ошибки put для неподдерживаемых схем
        // console.log('[SW] cache.put skipped:', err)
      }
    }
    return response
  } catch (error) {
    return new Response('Ресурс недоступен', { status: 503 })
  }
}

// Обработка HTML страниц (Network First)
async function handlePageRequest(request) {
  try {
    const response = await fetch(request)
    if (response.status === 200) {
      const cache = await caches.open(STATIC_CACHE)
      cache.put(request, response.clone())
    }
    return response
  } catch (error) {
    const cachedResponse = await caches.match(request)
    if (cachedResponse) {
      return cachedResponse
    }
    return new Response('Офлайн режим', {
      status: 503,
      headers: { 'Content-Type': 'text/html' }
    })
  }
}

// Обработка остальных запросов (Network First)
async function handleDefaultRequest(request) {
  try {
    return await fetch(request)
  } catch (error) {
    const cachedResponse = await caches.match(request)
    if (cachedResponse) {
      return cachedResponse
    }
    return new Response('Офлайн', { status: 503 })
  }
}

// Фоновая синхронизация
self.addEventListener('sync', (event) => {
  if (event.tag === 'sync-visits') {
    event.waitUntil(syncVisits())
  }
})

async function syncVisits() {
  // Синхронизация отложенных визитов
  const offlineVisits = await getOfflineVisits()
  for (const visit of offlineVisits) {
    try {
      await fetch('/api/mobile-visits', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify(visit)
      })
      await removeOfflineVisit(visit.id)
    } catch (error) {
      console.error('Sync error:', error)
    }
  }
}

async function getOfflineVisits() {
  // Получение из IndexedDB
  return new Promise((resolve) => {
    const request = indexedDB.open('RehabCenterOffline', 1)
    request.onsuccess = (event) => {
      const db = event.target.result
      const transaction = db.transaction(['visits'], 'readonly')
      const store = transaction.objectStore('visits')
      const getAllRequest = store.getAll()
      getAllRequest.onsuccess = () => resolve(getAllRequest.result)
      getAllRequest.onerror = () => resolve([])
    }
    request.onerror = () => resolve([])
  })
}

async function removeOfflineVisit(id) {
  // Удаление из IndexedDB
  return new Promise((resolve) => {
    const request = indexedDB.open('RehabCenterOffline', 1)
    request.onsuccess = (event) => {
      const db = event.target.result
      const transaction = db.transaction(['visits'], 'readwrite')
      const store = transaction.objectStore('visits')
      store.delete(id)
      transaction.oncomplete = () => resolve()
      transaction.onerror = () => resolve()
    }
    request.onerror = () => resolve()
  })
}





