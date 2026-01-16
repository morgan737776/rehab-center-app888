import { useQuery } from '@tanstack/react-query'
import { api } from '@/services/api'
import { useAuthStore } from '@/stores/authStore'

export interface UserSettings {
  emailNotifications: boolean
  pushNotifications: boolean
  smsNotifications: boolean
  notificationSound: boolean
  notificationEmailDigest: boolean
  notificationEmailFrequency: string
  language: string
  theme: string
  timezone: string
  dateFormat: string
  timeFormat: string
  compactMode: boolean
  density: string
  fontSize: string
  twoFactorAuth: boolean
  sessionTimeout: number
  loginAlerts: boolean
  passwordExpiry: boolean
  passwordExpiryDays: number
}

const defaultSettings: UserSettings = {
  emailNotifications: true,
  pushNotifications: true,
  smsNotifications: false,
  notificationSound: true,
  notificationEmailDigest: false,
  notificationEmailFrequency: 'daily',
  language: 'ru',
  theme: 'light',
  timezone: 'Europe/Moscow',
  dateFormat: 'dd.MM.yyyy',
  timeFormat: '24',
  compactMode: false,
  density: 'comfortable',
  fontSize: 'medium',
  twoFactorAuth: false,
  sessionTimeout: 30,
  loginAlerts: true,
  passwordExpiry: false,
  passwordExpiryDays: 90,
}

export const useThemeSettings = () => {
  const { user } = useAuthStore()

  const { data: settings, isLoading } = useQuery<UserSettings>({
    queryKey: ['user-settings'],
    queryFn: async () => {
      try {
        const response = await api.get('/auth/settings')
        return response.data || defaultSettings
      } catch {
        // Пытаемся загрузить из localStorage
        const localTheme = localStorage.getItem('userTheme')
        const localLanguage = localStorage.getItem('userLanguage')
        const localSettings = localStorage.getItem('userSettings')
        
        if (localSettings) {
          try {
            return { ...defaultSettings, ...JSON.parse(localSettings) }
          } catch {
            return { ...defaultSettings, theme: localTheme || 'light', language: localLanguage || 'ru' }
          }
        }
        
        return { ...defaultSettings, theme: localTheme || 'light', language: localLanguage || 'ru' }
      }
    },
    enabled: !!user,
    staleTime: 5 * 60 * 1000, // 5 minutes
  })

  // Определяем текущую тему с учетом настройки "auto"
  const currentTheme = settings?.theme || localStorage.getItem('userTheme') || 'light'
  const resolvedTheme = currentTheme === 'auto' 
    ? (typeof window !== 'undefined' && window.matchMedia && window.matchMedia('(prefers-color-scheme: dark)').matches ? 'dark' : 'light')
    : currentTheme

  return {
    settings: settings || defaultSettings,
    theme: resolvedTheme,
    isLoading,
  }
}
