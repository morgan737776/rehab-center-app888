import { useEffect, useMemo, useState } from 'react'
import { QueryClientProvider, QueryClient } from '@tanstack/react-query'
import { SnackbarProvider } from 'notistack'
import { ErrorBoundary } from './components/common/ErrorBoundary'
import { useAuthStore } from './stores/authStore'
import { AppContent } from './components/AppContent'
import { AppThemeProvider } from './components/providers/ThemeProvider'
import { createQueryClient } from './config/queryClientConfig'
import { initSentry } from './config/sentry'
import { offlineService } from './services/offline.service'
import { operationQueueService } from './services/operationQueue.service'

function App() {
  const { initialize } = useAuthStore()
  const [isOfflineReady, setIsOfflineReady] = useState(false)

  // Инициализация Sentry при старте приложения
  useEffect(() => {
    initSentry()
  }, [])

  // Инициализация offline сервиса при старте приложения
  useEffect(() => {
    const initOffline = async () => {
      try {
        await offlineService.init()
        setIsOfflineReady(true)

        // Начинаем синхронизацию операций из очереди
        operationQueueService.startSync()

        // Подписываемся на изменения статуса подключения
        const unsubscribe = offlineService.onOnlineStatusChange((isOnline) => {
          if (isOnline) {
            // При восстановлении подключения сразу синхронизируем операции
            operationQueueService.syncOperations().catch((error) => {
              console.error('[App] Error syncing operations on reconnect:', error)
            })
          }
        })

        return () => {
          unsubscribe()
          operationQueueService.stopSync()
        }
      } catch (error) {
        console.error('[App] Failed to initialize offline service:', error)
        // Продолжаем работу даже если offline сервис не инициализирован
        setIsOfflineReady(true)
      }
    }

    initOffline()
  }, [])

  // Создаем QueryClient один раз (singleton)
  // Персистентность инициализируется асинхронно внутри createQueryClient
  const queryClient = useMemo(() => createQueryClient(), [])

  // Инициализация auth при старте приложения
  useEffect(() => {
    initialize()
  }, [initialize])

  // Регистрация Service Worker для офлайн-режима (только в production)
  useEffect(() => {
    // В dev режиме полностью пропускаем работу с Service Worker
    if (!import.meta.env.PROD) {
      return
    }

    // Проверяем поддержку Service Worker
    if (typeof navigator === 'undefined' || !('serviceWorker' in navigator)) {
      console.warn('Service Workers are not supported in this browser.')
      return
    }

    const swContainer = navigator.serviceWorker
    if (!swContainer) {
      console.warn('navigator.serviceWorker is not available.')
      return
    }

    // Регистрируем Service Worker только в production
    try {
      swContainer
        .register('/service-worker.js')
        .then((registration) => {
          console.log('Service Worker зарегистрирован:', registration.scope)

          // Проверяем обновления Service Worker
          registration.addEventListener('updatefound', () => {
            const newWorker = registration.installing
            if (newWorker) {
              newWorker.addEventListener('statechange', () => {
                if (newWorker.state === 'installed' && swContainer.controller) {
                  // Новый Service Worker установлен, но НЕ перезагружаем автоматически
                  console.log('Новая версия Service Worker доступна')
                }
              })
            }
          })
        })
        .catch((error) => {
          console.error('Ошибка регистрации Service Worker:', error)
        })
    } catch (error) {
      console.error('Ошибка при попытке зарегистрировать Service Worker:', error)
    }
  }, [])

  return (
    <ErrorBoundary>
      <QueryClientProvider client={queryClient}>
        <AppThemeProvider>
          <SnackbarProvider
            maxSnack={3}
            anchorOrigin={{ vertical: 'top', horizontal: 'right' }}
            autoHideDuration={5000}
            dense={false}
            preventDuplicate={true}
          >
            <AppContent />
          </SnackbarProvider>
        </AppThemeProvider>
      </QueryClientProvider>
    </ErrorBoundary>
  )
}

export default App
















