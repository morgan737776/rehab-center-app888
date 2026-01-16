/**
 * ⭐ АВТОНОМНЫЙ РЕЖИМ (Offline Mode v4.1)
 * Утилита для регистрации Service Worker
 */

export function registerServiceWorker(): void {
  if ('serviceWorker' in navigator) {
    window.addEventListener('load', () => {
      navigator.serviceWorker
        .register('/sw.js')
        .then((registration) => {
          console.log('[Service Worker] Registered:', registration.scope)

          // Проверка обновлений каждые 60 секунд
          setInterval(() => {
            registration.update()
          }, 60000)

          // Обработка обновления Service Worker
          registration.addEventListener('updatefound', () => {
            const newWorker = registration.installing
            if (newWorker) {
              newWorker.addEventListener('statechange', () => {
                if (newWorker.state === 'installed' && navigator.serviceWorker.controller) {
                  // Новый Service Worker установлен, можно обновить страницу
                  console.log('[Service Worker] New version available')
                  // Можно показать уведомление пользователю
                }
              })
            }
          })
        })
        .catch((error) => {
          console.error('[Service Worker] Registration failed:', error)
        })
    })
  }
}

export function unregisterServiceWorker(): void {
  if ('serviceWorker' in navigator) {
    navigator.serviceWorker.ready.then((registration) => {
      registration.unregister()
    })
  }
}

