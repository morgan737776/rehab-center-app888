import { create } from 'zustand'
import { persist } from 'zustand/middleware'

export type ThemeMode = 'standard' | 'premium-light' | 'premium-dark'

interface ThemeSettingsState {
  mode: ThemeMode
  setThemeMode: (mode: ThemeMode) => void
}

/**
 * Zustand store для управления настройками темы
 * Использует persist middleware для сохранения в localStorage
 */
export const useThemeSettings = create<ThemeSettingsState>()(
  persist(
    (set) => ({
      mode: 'standard',
      setThemeMode: (mode: ThemeMode) => {
        set({ mode })
        // Отправляем событие для обновления темы в других компонентах
        window.dispatchEvent(new CustomEvent('theme-change', { detail: { mode } }))
      },
    }),
    {
      name: 'theme-settings-storage', // ключ в localStorage
    }
  )
)

