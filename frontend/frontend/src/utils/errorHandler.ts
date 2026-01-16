/**
 * Обработчик ошибок загрузки внешних ресурсов
 * Игнорирует ошибки, связанные с внешними аналитическими скриптами
 */

// Список доменов, ошибки загрузки с которых можно игнорировать
const IGNORED_DOMAINS = [
  'mc.yandex.ru',
  'mc.yandex.com',
  'google-analytics.com',
  'googletagmanager.com',
  'doubleclick.net',
  'facebook.net',
]

/**
 * Проверяет, нужно ли игнорировать ошибку загрузки ресурса
 */
export function shouldIgnoreResourceError(url: string): boolean {
  try {
    const urlObj = new URL(url)
    return IGNORED_DOMAINS.some(domain => urlObj.hostname.includes(domain))
  } catch {
    return false
  }
}

/**
 * Инициализирует глобальный обработчик ошибок для игнорирования некритичных ошибок
 */
export function initErrorHandler() {
  // Обработка ошибок загрузки ресурсов
  window.addEventListener('error', (event) => {
    if (event.target && 'src' in event.target) {
      const src = (event.target as HTMLScriptElement | HTMLImageElement).src
      if (src && shouldIgnoreResourceError(src)) {
        console.debug(`Игнорируем ошибку загрузки внешнего ресурса: ${src}`)
        event.preventDefault()
        event.stopPropagation()
        return false
      }
    }
    return true
  }, true)

  // Обработка ошибок Promise (для async операций)
  window.addEventListener('unhandledrejection', (event) => {
    const reason = event.reason
    if (reason && typeof reason === 'object' && 'message' in reason) {
      const message = String(reason.message)
      if (message.includes('ERR_PROXY_CONNECTION_FAILED') || 
          message.includes('mc.yandex.ru') ||
          message.includes('metrika')) {
        console.debug('Игнорируем ошибку прокси-соединения для внешних аналитических сервисов')
        event.preventDefault()
        return false
      }
    }
    return true
  })

  // Предупреждение о parser-blocking скриптах
  const originalWrite = document.write
  document.write = function(...args: any[]) {
    const content = args.join('')
    if (content.includes('mc.yandex.ru') || content.includes('metrika')) {
      console.warn(
        'Обнаружен parser-blocking скрипт Yandex Metrika. ' +
        'Это может быть вызвано расширением браузера или прокси-сервером. ' +
        'Ошибка не критична для работы приложения.'
      )
    }
    return originalWrite.apply(document, args as any)
  }
}

