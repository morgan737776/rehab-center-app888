import { useEffect, useRef, useCallback } from 'react'

/**
 * Хук для автосохранения черновиков
 * Автоматически сохраняет данные в localStorage и восстанавливает при загрузке
 */

interface UseAutoSaveOptions<T> {
  key: string // Ключ для сохранения в localStorage
  data: T // Данные для сохранения
  interval?: number // Интервал автосохранения в миллисекундах (по умолчанию 5 секунд)
  enabled?: boolean // Включить/выключить автосохранение
  onRestore?: (data: T) => void // Callback для восстановления данных
  debounce?: number // Debounce для сохранения в миллисекундах (по умолчанию 1000)
}

/**
 * Хук для автосохранения данных в localStorage
 */
export function useAutoSave<T>({
  key,
  data,
  interval = 5000,
  enabled = true,
  onRestore,
  debounce: debounceMs = 1000,
}: UseAutoSaveOptions<T>) {
  const dataRef = useRef<T>(data)
  const saveTimeoutRef = useRef<NodeJS.Timeout | null>(null)
  const intervalRef = useRef<NodeJS.Timeout | null>(null)
  const lastSavedRef = useRef<string>('')

  // Обновляем ref при изменении данных
  useEffect(() => {
    dataRef.current = data
  }, [data])

  // Функция сохранения в localStorage
  const saveToStorage = useCallback(() => {
    try {
      const dataToSave = JSON.stringify(dataRef.current)
      
      // Сохраняем только если данные изменились
      if (dataToSave !== lastSavedRef.current) {
        localStorage.setItem(key, dataToSave)
        localStorage.setItem(`${key}_timestamp`, new Date().toISOString())
        lastSavedRef.current = dataToSave
        // Убрали избыточное логирование для производительности
        // console.log(`[AutoSave] Данные сохранены: ${key}`)
      }
    } catch (error) {
      console.error(`[AutoSave] Ошибка сохранения: ${key}`, error)
    }
  }, [key])

  // Функция восстановления из localStorage (без автоматического вызова onRestore)
  const restoreFromStorage = useCallback(() => {
    try {
      const savedData = localStorage.getItem(key)
      const savedTimestamp = localStorage.getItem(`${key}_timestamp`)
      
      if (savedData) {
        const parsed = JSON.parse(savedData) as T
        
        // Обновляем ref
        dataRef.current = parsed
        lastSavedRef.current = savedData
        
        // НЕ вызываем onRestore автоматически - это должно быть сделано явно в компоненте
        // Это предотвращает бесконечный цикл
        
        return parsed
      }
    } catch (error) {
      console.error(`[AutoSave] Ошибка восстановления: ${key}`, error)
    }
    
    return null
  }, [key]) // Убрали onRestore из зависимостей

  // Debounced сохранение
  const debouncedSave = useCallback(() => {
    if (saveTimeoutRef.current) {
      clearTimeout(saveTimeoutRef.current)
    }
    
    saveTimeoutRef.current = setTimeout(() => {
      saveToStorage()
    }, debounceMs)
  }, [saveToStorage, debounceMs])

  // Автосохранение при изменении данных (debounced)
  useEffect(() => {
    if (!enabled) return

    debouncedSave()

    return () => {
      if (saveTimeoutRef.current) {
        clearTimeout(saveTimeoutRef.current)
      }
    }
  }, [data, enabled, debouncedSave])

  // Периодическое автосохранение
  useEffect(() => {
    if (!enabled) return

    intervalRef.current = setInterval(() => {
      saveToStorage()
    }, interval)

    return () => {
      if (intervalRef.current) {
        clearInterval(intervalRef.current)
      }
    }
  }, [enabled, interval, saveToStorage])

  // УБРАЛИ автоматическое восстановление при монтировании
  // Восстановление теперь происходит только по явному запросу через restore()
  // Это предотвращает бесконечный цикл при изменении onRestore

  // Сохранение при размонтировании (перед закрытием страницы)
  useEffect(() => {
    const handleBeforeUnload = () => {
      saveToStorage()
    }

    window.addEventListener('beforeunload', handleBeforeUnload)

    return () => {
      window.removeEventListener('beforeunload', handleBeforeUnload)
      // Финальное сохранение при размонтировании
      saveToStorage()
    }
  }, [saveToStorage])

  return {
    save: saveToStorage,
    restore: restoreFromStorage,
    clear: () => {
      localStorage.removeItem(key)
      localStorage.removeItem(`${key}_timestamp`)
      lastSavedRef.current = ''
      dataRef.current = data // Сбрасываем ref на текущие данные
      // console.log(`[AutoSave] Данные очищены: ${key}`)
    },
    getLastSavedTime: useCallback(() => {
      const timestamp = localStorage.getItem(`${key}_timestamp`)
      return timestamp ? new Date(timestamp) : null
    }, [key]),
  }
}

