import { useEffect, useState } from 'react'
import { offlineStorage } from '@/utils/offlineStorage'

export const useOfflineMode = () => {
  const [isOnline, setIsOnline] = useState(navigator.onLine)
  const [isInitialized, setIsInitialized] = useState(false)

  useEffect(() => {
    // Инициализация офлайн хранилища
    offlineStorage.init().then(() => setIsInitialized(true))

    // Слушаем изменения статуса сети
    const handleOnline = () => {
      setIsOnline(true)
      // Синхронизируем данные при подключении
      offlineStorage.syncOfflineData()
    }

    const handleOffline = () => {
      setIsOnline(false)
    }

    window.addEventListener('online', handleOnline)
    window.addEventListener('offline', handleOffline)

    return () => {
      window.removeEventListener('online', handleOnline)
      window.removeEventListener('offline', handleOffline)
    }
  }, [])

  return {
    isOnline,
    isOffline: !isOnline,
    isInitialized,
    offlineStorage
  }
}





