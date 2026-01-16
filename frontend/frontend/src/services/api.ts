import axios, { AxiosError, InternalAxiosRequestConfig } from 'axios'
import * as Sentry from '@sentry/react'

// Определяем API URL динамически на основе текущего хоста
// Если доступ с локальной сети (IP адрес), используем прямой URL к API
// Если localhost, используем относительный путь для прокси
function getApiUrl(): string {
  const envUrl = import.meta.env.VITE_API_URL
  if (envUrl && !envUrl.startsWith('/')) {
    return envUrl
  }
  
  // Если текущий хост - это IP адрес (не localhost), используем прямой URL
  const hostname = window.location.hostname
  const isLocalNetwork = hostname !== 'localhost' && hostname !== '127.0.0.1' && hostname !== '::1'
  
  if (isLocalNetwork) {
    // Используем тот же хост, но порт 5000 для API
    const protocol = window.location.protocol
    // Всегда используем порт 5000 для API при доступе по IP
    return `${protocol}//${hostname}:5000/api`
  }
  
  // Для localhost используем относительный путь (работает через Vite proxy)
  return '/api'
}

const API_URL = getApiUrl()

// Для относительных путей используем пустой BASE_URL, иначе удаляем /api
const BASE_URL = API_URL.startsWith('/') ? '' : API_URL.replace('/api', '')

export const api = axios.create({
  baseURL: API_URL,
  withCredentials: true,
  // Axios автоматически обрабатывает UTF-8 из заголовков ответа
  responseType: 'json',
  // Устанавливаем заголовки для правильной обработки UTF-8
  headers: {
    'Accept': 'application/json',
  },
})

// Request deduplication: предотвращаем множественные одновременные запросы
const pendingRequests = new Map<string, Promise<any>>()

function getRequestKey(config: InternalAxiosRequestConfig): string {
  return `${config.method?.toUpperCase()}_${config.url}_${JSON.stringify(config.params || {})}`
}

/**
 * Генерирует Idempotency-Key для защиты от дублей запросов
 * Ключ основан на методе, URL и хэше данных запроса
 */
function generateIdempotencyKey(config: InternalAxiosRequestConfig): string {
  const method = config.method?.toUpperCase() || 'GET'
  const url = config.url || ''
  
  // Создаем хэш от данных запроса для уникальности
  let dataHash = ''
  if (config.data) {
    try {
      const dataStr = typeof config.data === 'string' 
        ? config.data 
        : JSON.stringify(config.data)
      // Простой хэш (можно заменить на crypto.subtle для более надежного)
      let hash = 0
      for (let i = 0; i < dataStr.length; i++) {
        const char = dataStr.charCodeAt(i)
        hash = ((hash << 5) - hash) + char
        hash = hash & hash // Convert to 32bit integer
      }
      dataHash = Math.abs(hash).toString(36)
    } catch (e) {
      // Если не удалось сериализовать данные, используем timestamp
      dataHash = Date.now().toString(36)
    }
  }
  
  // Комбинируем метод, URL и хэш данных с уникальным идентификатором
  const uniqueId = `${Date.now()}-${Math.random().toString(36).substring(2, 9)}`
  const keyBase = `${method}:${url}:${dataHash}:${uniqueId}`
  
  // Ограничиваем длину ключа (макс 256 символов)
  if (keyBase.length > 200) {
    // Если ключ слишком длинный, хэшируем его
    let hash = 0
    for (let i = 0; i < keyBase.length; i++) {
      const char = keyBase.charCodeAt(i)
      hash = ((hash << 5) - hash) + char
      hash = hash & hash
    }
    return `idempotency-${Math.abs(hash).toString(36)}-${uniqueId}`
  }
  
  return keyBase
}

// Request interceptor to add auth token and set Content-Type
api.interceptors.request.use(
  (config) => {
    const token = localStorage.getItem('accessToken')
    if (token) {
      config.headers.Authorization = `Bearer ${token}`
    }
    
    // Добавляем Correlation ID для отслеживания запросов
    if (!config.headers['X-Correlation-ID']) {
      const correlationId = sessionStorage.getItem('correlationId') || 
                           `${Date.now()}-${Math.random().toString(36).substring(2, 9)}`
      sessionStorage.setItem('correlationId', correlationId)
      config.headers['X-Correlation-ID'] = correlationId
      
      // Обновляем Correlation ID в Sentry для связи с backend логами (если Sentry инициализирован)
      try {
        Sentry.setTag('correlation_id', correlationId)
        Sentry.setContext('request', {
          correlationId,
          url: config.url,
          method: config.method,
        })
      } catch (sentryError) {
        // Sentry не инициализирован - игнорируем
      }
    }
    
    // Добавляем Idempotency-Key для POST/PUT/PATCH/DELETE запросов (защита от дублей)
    const method = config.method?.toUpperCase()
    if ((method === 'POST' || method === 'PUT' || method === 'PATCH' || method === 'DELETE') && 
        !config.headers['Idempotency-Key']) {
      // Генерируем уникальный ключ на основе метода, URL и данных запроса
      const idempotencyKey = generateIdempotencyKey(config)
      config.headers['Idempotency-Key'] = idempotencyKey
    }
    
    // Устанавливаем Content-Type только если это НЕ FormData
    // Для FormData браузер сам установит правильный multipart/form-data с boundary
    if (!(config.data instanceof FormData)) {
      if (!config.headers['Content-Type']) {
        config.headers['Content-Type'] = 'application/json'
      }
    } else {
      // Для FormData явно удаляем Content-Type, чтобы браузер установил его с boundary
      delete (config.headers as any)['Content-Type']
    }
    
    // Request deduplication для GET запросов
    if (config.method?.toLowerCase() === 'get' && !config.headers['X-Skip-Deduplication']) {
      const requestKey = getRequestKey(config)
      const pendingRequest = pendingRequests.get(requestKey)
      
      if (pendingRequest) {
        // Возвращаем существующий запрос
        return pendingRequest.then(() => config)
      }
      
      // Создаём новый запрос и сохраняем его
      const requestPromise = Promise.resolve(config).finally(() => {
        pendingRequests.delete(requestKey)
      })
      pendingRequests.set(requestKey, requestPromise)
    }
    
    return config
  },
  (error) => {
    return Promise.reject(error)
  }
)

// Response interceptor to handle errors
api.interceptors.response.use(
  (response) => {
    // Сохраняем Correlation ID из ответа для логирования
    const correlationId = response.headers['x-correlation-id']
    if (correlationId) {
      sessionStorage.setItem('lastCorrelationId', correlationId)
    }
    return response
  },
  async (error) => {
    const originalRequest = error.config
    
    // Логируем Correlation ID при ошибке для отладки
    const correlationId = error.response?.headers['x-correlation-id'] || 
                         originalRequest?.headers['X-Correlation-ID']
    if (correlationId) {
      console.error(`[Correlation ID: ${correlationId}] Request failed:`, {
        url: originalRequest?.url,
        method: originalRequest?.method,
        status: error.response?.status,
        message: error.message
      })
      
      // Отправляем ошибку в Sentry с Correlation ID (если Sentry инициализирован)
      try {
        Sentry.captureException(error, {
        tags: {
          correlation_id: correlationId,
          http_status: error.response?.status?.toString() || 'unknown',
          request_method: originalRequest?.method || 'unknown',
        },
        contexts: {
          request: {
            correlationId,
            url: originalRequest?.url,
            method: originalRequest?.method,
            status: error.response?.status,
          }
        },
        level: error.response?.status && error.response.status >= 500 ? 'error' : 'warning',
        })
      } catch (sentryError) {
        // Sentry не инициализирован или произошла ошибка - игнорируем
        console.warn('Не удалось отправить ошибку в Sentry:', sentryError)
      }
    }

    // Suppress 404 errors for mobile rehab endpoints (tables may not exist yet)
    if (error.response?.status === 404) {
      const url = error.config?.url || ''
      const isMobileRehabEndpoint = 
        url.includes('/mobile-visits') ||
        url.includes('/mobile-rehab-statistics') ||
        url.includes('/route-optimization') ||
        url.includes('/visit-reports')
      
      if (isMobileRehabEndpoint) {
        // Don't log as error, just return a silent rejection
        // The component will handle it gracefully
        return Promise.reject(error)
      }
    }

    // If 401 and haven't tried to refresh yet
    if (error.response?.status === 401 && !originalRequest._retry) {
      originalRequest._retry = true

      // Skip refresh for auth endpoints to avoid loops
      if (originalRequest.url?.includes('/auth/login') || originalRequest.url?.includes('/auth/refresh')) {
        return Promise.reject(error)
      }

      // Request deduplication для refresh token: если refresh уже идёт, ждём его
      const refreshKey = 'refresh_token'
      let refreshPromise = pendingRequests.get(refreshKey)
      
      if (!refreshPromise) {
        refreshPromise = (async () => {
          try {
            const refreshToken = localStorage.getItem('refreshToken')
            if (!refreshToken) {
              throw new Error('No refresh token')
            }
            
            // Use axios directly to avoid interceptor loop
            // Используем относительный путь для прокси Vite
            const refreshUrl = BASE_URL ? `${BASE_URL}/api/auth/refresh` : '/auth/refresh'
            const response = await axios.post(refreshUrl, {
              refreshToken,
            }, {
              headers: { 'X-Skip-Deduplication': 'true' }
            })

            const { accessToken, refreshToken: newRefreshToken } = response.data
            if (accessToken) {
              localStorage.setItem('accessToken', accessToken)
              if (newRefreshToken) {
                localStorage.setItem('refreshToken', newRefreshToken)
              }

              // Update auth store
              const { useAuthStore } = await import('../stores/authStore')
              const store = useAuthStore.getState()
              if (response.data.user) {
                store.setUser(response.data.user)
              }
              
              return { accessToken, newRefreshToken }
            }
            throw new Error('No access token in response')
          } catch (err) {
            // Refresh failed, logout user
            console.error('Token refresh failed:', err)
            localStorage.removeItem('accessToken')
            localStorage.removeItem('refreshToken')
            
            // Update auth store
            const { useAuthStore } = await import('../stores/authStore')
            useAuthStore.getState().logout()
            
            // Only redirect if not already on login page
            if (window.location.pathname !== '/login') {
              window.location.href = '/login'
            }
            throw err
          } finally {
            pendingRequests.delete(refreshKey)
          }
        })()
        
        pendingRequests.set(refreshKey, refreshPromise)
      }

      try {
        const { accessToken } = await refreshPromise
        
        // Retry original request with new token
        originalRequest.headers.Authorization = `Bearer ${accessToken}`
        return api(originalRequest)
      } catch (refreshError: any) {
        return Promise.reject(refreshError)
      }
    }

    // For other errors, check if it's auth related
    if (error.response?.status === 401 && !originalRequest._retry) {
      // If we get here, refresh didn't work or wasn't attempted
      localStorage.removeItem('accessToken')
      localStorage.removeItem('refreshToken')
      const { useAuthStore } = await import('../stores/authStore')
      useAuthStore.getState().logout()
      if (window.location.pathname !== '/login') {
        window.location.href = '/login'
      }
    }

    return Promise.reject(error)
  }
)

