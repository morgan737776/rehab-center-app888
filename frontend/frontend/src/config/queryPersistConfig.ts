// src/config/queryPersistConfig.ts
import { QueryClient } from '@tanstack/react-query'
import { logger } from '@/utils/logger'
import { offlineService } from '@/services/offline.service'

/**
 * Конфигурация персистентности React Query
 * Использует IndexedDB через offlineService для сохранения кэша
 */

/**
 * Persister для React Query с использованием IndexedDB
 */
export async function createQueryPersister(queryClient: QueryClient) {
  // Проверяем, доступен ли offlineService
  if (!offlineService.isAvailable()) {
    // Только в dev режиме показываем предупреждение, в production - тихо игнорируем
    if (import.meta.env.DEV) {
      logger.debug('[QueryPersist] IndexedDB не доступен. Персистентность кэша отключена.')
    }
    return null
  }

  try {
    // Инициализируем offlineService, если еще не инициализирован
    if (!offlineService.isAvailable()) {
      await offlineService.init()
    }

    return {
      // Сохраняем кэш в IndexedDB
      persistClient: async (client: any) => {
        try {
          const cacheKey = 'react-query-cache'
          // Сериализуем данные перед сохранением, чтобы убрать функции и несериализуемые объекты
          const serializedClient = safeSerialize(client)
          if (serializedClient) {
            await offlineService.saveToCache(cacheKey, serializedClient, 7 * 24 * 60 * 60 * 1000) // 7 дней TTL
          }
        } catch (error) {
          logger.error('[QueryPersist] Failed to persist cache:', error)
        }
      },

      // Восстанавливаем кэш из IndexedDB
      restoreClient: async () => {
        try {
          const cacheKey = 'react-query-cache'
          const cached = await offlineService.getFromCache<any>(cacheKey)
          return cached || null
        } catch (error) {
          logger.error('[QueryPersist] Failed to restore cache:', error)
          return null
        }
      },

      // Удаляем кэш
      removeClient: async () => {
        try {
          const cacheKey = 'react-query-cache'
          await offlineService.removeFromCache(cacheKey)
        } catch (error) {
          logger.error('[QueryPersist] Failed to remove cache:', error)
        }
      },
    }
  } catch (error) {
    logger.error('[QueryPersist] Failed to create persister:', error)
    return null
  }
}

/**
 * Проверяет, содержит ли объект функции
 */
function containsFunctions(obj: any, visited = new WeakSet()): boolean {
  if (obj === null || obj === undefined) return false
  if (typeof obj === 'function') return true
  if (typeof obj !== 'object') return false
  if (visited.has(obj)) return false
  
  visited.add(obj)
  
  if (Array.isArray(obj)) {
    return obj.some(item => containsFunctions(item, visited))
  }
  
  for (const key in obj) {
    if (Object.prototype.hasOwnProperty.call(obj, key)) {
      // Пропускаем известные проблемные ключи (axios и другие несериализуемые объекты)
      if (key === 'config' || key === 'request' || key === 'response' || key === 'interceptors' ||
          key === 'adapter' || key === 'transformRequest' || key === 'transformResponse' ||
          key === 'validateStatus' || key === 'cancelToken' || key === 'signal' ||
          key === 'timeout' || key === 'xsrfCookieName' || key === 'xsrfHeaderName' ||
          key === 'headers' || key === 'fetchMeta' || key === 'defaults' ||
          key === 'get' || key === 'post' || key === 'put' || key === 'delete' ||
          key === 'patch' || key === 'head' || key === 'options' || key === 'request') {
        return undefined
      }
      if (containsFunctions(obj[key], visited)) {
        return true
      }
    }
  }
  return false
}

/**
 * Простая и надежная функция для очистки данных
 * Использует только JSON.parse(JSON.stringify()) для максимальной надежности
 */
function safeSerialize(obj: any): any {
  if (obj === null || obj === undefined) return obj
  if (typeof obj === 'function') return undefined
  
  // Проверяем на наличие функций перед сериализацией
  if (containsFunctions(obj)) {
    // Если содержит функции, пытаемся извлечь только безопасные данные
    if (obj && typeof obj === 'object' && 'data' in obj) {
      return safeSerialize(obj.data)
    }
    return undefined
  }
  
  try {
    // Используем JSON для сериализации - это самый надежный способ
    const jsonStr = JSON.stringify(obj, (key, value) => {
      // Пропускаем все проблемные ключи (axios и другие несериализуемые объекты)
      if (key === 'config' || key === 'request' || key === 'response' || key === 'interceptors' ||
          key === 'adapter' || key === 'transformRequest' || key === 'transformResponse' ||
          key === 'validateStatus' || key === 'cancelToken' || key === 'signal' ||
          key === 'timeout' || key === 'xsrfCookieName' || key === 'xsrfHeaderName' ||
          key === 'headers' || key === 'fetchMeta' || key === 'defaults' ||
          key === 'get' || key === 'post' || key === 'put' || key === 'delete' ||
          key === 'patch' || key === 'head' || key === 'options' || key === 'request') {
        return undefined
      }
      if (typeof value === 'function') return undefined
      if (value instanceof Date) return value.toISOString()
      if (value instanceof RegExp) return value.toString()
      if (value instanceof Error) return { message: value.message, name: value.name }
      return value
    })
    return JSON.parse(jsonStr)
  } catch (error) {
    // Если не удалось сериализовать, возвращаем undefined
    logger.warn('[QueryPersist] Failed to serialize object:', error)
    return undefined
  }
}

/**
 * Инициализирует персистентность кэша React Query
 */
export async function initializeQueryPersist(queryClient: QueryClient): Promise<void> {
  try {
    const persister = await createQueryPersister(queryClient)
    
    if (!persister) {
      return
    }

    // Восстанавливаем кэш при инициализации
    const restoredCache = await persister.restoreClient()
    if (restoredCache) {
      queryClient.setQueryData(['__persisted'], restoredCache)
      logger.info('[QueryPersist] Cache restored from IndexedDB')
    }

    // Функция для безопасного сохранения кэша
    const saveCacheSafely = async () => {
      try {
        const cacheData = queryClient.getQueryCache().getAll()
        const serializedQueries: any[] = []
        
        for (const query of cacheData) {
          try {
            // Извлекаем только data из axios response, если это axios response объект
            let dataToSerialize = query.state.data
            if (dataToSerialize && typeof dataToSerialize === 'object') {
              // Проверяем, является ли это axios response объектом
              if ('data' in dataToSerialize && 'status' in dataToSerialize && 'headers' in dataToSerialize) {
                // Это axios response - извлекаем только data
                dataToSerialize = dataToSerialize.data
              }
              // Дополнительная проверка: если объект содержит axios-специфичные поля с функциями, очищаем их
              if ('config' in dataToSerialize || 'request' in dataToSerialize || 'response' in dataToSerialize) {
                // Это axios объект - извлекаем только data, если есть
                if ('data' in dataToSerialize) {
                  dataToSerialize = dataToSerialize.data
                } else {
                  // Если нет data, пропускаем этот query
                  continue
                }
              }
            }
            
            // Сериализуем данные
            const cleanedData = safeSerialize(dataToSerialize)
            
            // Пропускаем query, если данные не удалось сериализовать
            if (cleanedData === undefined && dataToSerialize !== null && dataToSerialize !== undefined) {
              continue
            }
            
            serializedQueries.push({
              queryKey: safeSerialize(query.queryKey),
              queryHash: query.queryHash,
              state: {
                data: cleanedData,
                dataUpdatedAt: query.state.dataUpdatedAt,
                error: query.state.error ? {
                  message: query.state.error.message,
                  name: query.state.error.name,
                } : null,
                errorUpdatedAt: query.state.errorUpdatedAt,
                fetchFailureCount: query.state.fetchFailureCount,
                fetchFailureReason: query.state.fetchFailureReason,
                // НЕ сохраняем fetchMeta - он содержит axios config с функциями
                fetchStatus: query.state.fetchStatus,
                isInvalidated: query.state.isInvalidated,
                status: query.state.status,
              },
            })
          } catch (error) {
            // Пропускаем проблемные queries
            logger.warn('[QueryPersist] Skipping query due to serialization error:', query.queryKey, error)
          }
        }
        
        const serializedCache = {
          queries: serializedQueries,
          timestamp: Date.now(),
        }
        
        // Проверяем финальный объект на наличие функций перед сохранением
        if (!containsFunctions(serializedCache)) {
          // Передаем уже сериализованный объект, persistClient дополнительно сериализует для безопасности
          await persister.persistClient(serializedCache)
        } else {
          logger.warn('[QueryPersist] Skipping cache save - contains functions')
        }
      } catch (error) {
        logger.error('[QueryPersist] Failed to save cache:', error)
      }
    }

    // Подписываемся на изменения кэша для сохранения
    const unsubscribe = queryClient.getQueryCache().subscribe((event) => {
      if (event?.type === 'updated' || event?.type === 'added') {
        // Сохраняем с задержкой 1 секунда
        setTimeout(saveCacheSafely, 1000)
      }
    })

    // Сохраняем кэш при выгрузке страницы
    window.addEventListener('beforeunload', () => {
      saveCacheSafely().catch(console.error)
    })

    logger.info('[QueryPersist] Query persistence initialized')
  } catch (error) {
    logger.error('[QueryPersist] Failed to initialize persistence:', error)
  }
}
