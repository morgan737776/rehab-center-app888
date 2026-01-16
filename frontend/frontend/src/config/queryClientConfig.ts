import { QueryClient } from '@tanstack/react-query'
import { initializeQueryPersist } from './queryPersistConfig'

/**
 * Конфигурация React Query с оптимизированными настройками кэширования
 * Разные типы данных имеют разные staleTime и gcTime
 * 
 * ПРИМЕЧАНИЕ: Поддерживается персистентность кэша в IndexedDB для офлайн-режима
 */

// Exponential backoff для retry
const getRetryDelay = (attemptIndex: number) => {
  return Math.min(1000 * Math.pow(2, attemptIndex), 30000) // Максимум 30 секунд
}

export const createQueryClient = () => {
  const queryClient = new QueryClient({
    defaultOptions: {
      queries: {
        refetchOnWindowFocus: false,
        retry: (failureCount, error: any) => {
          // Не повторяем для 4xx ошибок (кроме 408, 429)
          if (error?.response?.status >= 400 && error?.response?.status < 500) {
            if (error?.response?.status === 408 || error?.response?.status === 429) {
              return failureCount < 3
            }
            return false
          }
          // Повторяем для сетевых ошибок и 5xx
          return failureCount < 3
        },
        retryDelay: getRetryDelay,
        staleTime: 5 * 60 * 1000, // 5 minutes по умолчанию
        gcTime: 10 * 60 * 1000, // 10 minutes (garbage collection time)
        onError: (error: any) => {
          // Don't log 404 errors for mobile rehab endpoints
          if (error?.response?.status === 404) {
            const url = error?.config?.url || ''
            const isMobileRehabEndpoint = 
              url.includes('/mobile-visits') ||
              url.includes('/mobile-rehab-statistics') ||
              url.includes('/route-optimization') ||
              url.includes('/visit-reports')
            
            if (isMobileRehabEndpoint) {
              return
            }
          }
          console.error('Query error:', error)
        },
      },
      mutations: {
        retry: (failureCount, error: any) => {
          if (error?.response?.status >= 400 && error?.response?.status < 500) {
            if (error?.response?.status === 408 || error?.response?.status === 429) {
              return failureCount < 2
            }
            return false
          }
          return failureCount < 2
        },
        retryDelay: getRetryDelay,
      },
    },
  })

  // Инициализируем персистентность кэша (асинхронно, не блокирует создание QueryClient)
  initializeQueryPersist(queryClient).catch((error) => {
    console.error('[QueryClient] Failed to initialize query persistence:', error)
  })

  return queryClient
}

/**
 * Настройки кэширования для разных типов данных
 */
export const queryConfig = {
  // Справочники (редко меняются) - длительное кэширование
  dictionaries: {
    staleTime: 60 * 60 * 1000, // 1 час
    gcTime: 2 * 60 * 60 * 1000, // 2 часа
  },
  
  // Списки (пациенты, сотрудники, услуги) - среднее кэширование
  lists: {
    staleTime: 5 * 60 * 1000, // 5 минут
    gcTime: 15 * 60 * 1000, // 15 минут
  },
  
  // Назначения и расписание - короткое кэширование (часто меняются)
  appointments: {
    staleTime: 2 * 60 * 1000, // 2 минуты
    gcTime: 10 * 60 * 1000, // 10 минут
  },
  
  // Сообщения и уведомления - очень короткое кэширование
  messages: {
    staleTime: 30 * 1000, // 30 секунд
    gcTime: 2 * 60 * 1000, // 2 минуты
    // Убираем refetchInterval - обновление через SignalR
    // refetchInterval: 30 * 1000,
  },
  
  // Статистика и аналитика - среднее кэширование
  statistics: {
    staleTime: 5 * 60 * 1000, // 5 минут
    gcTime: 15 * 60 * 1000, // 15 минут
  },
  
  // Детали (пациент, сотрудник) - среднее кэширование
  details: {
    staleTime: 3 * 60 * 1000, // 3 минуты
    gcTime: 10 * 60 * 1000, // 10 минут
  },
}

