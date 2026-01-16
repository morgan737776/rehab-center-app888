import { useState, useEffect } from 'react'

export function useLocalStorage<T>(key: string, initialValue: T): [T, (value: T | ((val: T) => T)) => void] {
  // Состояние для хранения значения
  const [storedValue, setStoredValue] = useState<T>(() => {
    try {
      // Получаем из локального хранилища по ключу
      const item = window.localStorage.getItem(key)
      // Парсим сохраненный json или возвращаем initialValue
      return item ? JSON.parse(item) : initialValue
    } catch (error) {
      // Если ошибка, возвращаем initialValue
      console.error(`Error reading localStorage key "${key}":`, error)
      return initialValue
    }
  })

  // Функция для обновления значения
  const setValue = (value: T | ((val: T) => T)) => {
    try {
      // Поддерживаем функцию как в useState
      const valueToStore = value instanceof Function ? value(storedValue) : value
      // Сохраняем состояние
      setStoredValue(valueToStore)
      // Сохраняем в локальное хранилище
      window.localStorage.setItem(key, JSON.stringify(valueToStore))
    } catch (error) {
      // Более расширенная обработка ошибок
      console.error(`Error setting localStorage key "${key}":`, error)
    }
  }

  return [storedValue, setValue]
}

