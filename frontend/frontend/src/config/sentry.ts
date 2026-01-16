import * as Sentry from '@sentry/react'

/**
 * Инициализация Sentry для мониторинга ошибок
 * DSN можно получить на https://sentry.io после создания проекта
 */
export function initSentry() {
  const dsn = import.meta.env.VITE_SENTRY_DSN
  
  if (!dsn) {
    // Не выводим предупреждение в production, только в dev режиме
    if (import.meta.env.DEV) {
      console.debug('Sentry DSN не настроен. Ошибки не будут отправляться в Sentry.')
    }
    return
  }

  Sentry.init({
    dsn,
    environment: import.meta.env.MODE || 'development',
    integrations: [
      Sentry.browserTracingIntegration(),
      Sentry.replayIntegration({
        maskAllText: true,
        blockAllMedia: true,
      }),
    ],
    // Performance Monitoring
    tracesSampleRate: import.meta.env.PROD ? 0.1 : 1.0, // 10% в production, 100% в dev
    // Session Replay
    replaysSessionSampleRate: import.meta.env.PROD ? 0.1 : 1.0,
    replaysOnErrorSampleRate: 1.0, // Всегда записываем сессии с ошибками
    
    // Фильтрация ошибок
    beforeSend(event, hint) {
      // Игнорируем ошибки из расширений браузера
      if (event.exception) {
        const error = hint.originalException
        if (error && typeof error === 'object' && 'message' in error) {
          const message = String(error.message)
          if (
            message.includes('chrome-extension://') ||
            message.includes('moz-extension://') ||
            message.includes('safari-extension://')
          ) {
            return null
          }
        }
      }
      return event
    },
  })

  // Устанавливаем Correlation ID в контекст Sentry
  const correlationId = sessionStorage.getItem('correlationId') || 
                       sessionStorage.getItem('lastCorrelationId')
  if (correlationId) {
    Sentry.setTag('correlation_id', correlationId)
  }
}

/**
 * Обновляет Correlation ID в контексте Sentry
 */
export function updateSentryCorrelationId(correlationId: string) {
  Sentry.setTag('correlation_id', correlationId)
  Sentry.setContext('request', {
    correlationId,
  })
}

