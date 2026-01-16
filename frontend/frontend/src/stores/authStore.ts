import { create } from 'zustand'
import { UserDto } from '../types/auth.types'
import { authService } from '../services/auth.service'

interface AuthState {
  user: UserDto | null
  isAuthenticated: boolean
  setUser: (user: UserDto | null) => void
  login: (email: string, password: string) => Promise<void>
  logout: () => Promise<void>
  checkAuth: () => Promise<void>
  initialize: () => Promise<void>
}

export const useAuthStore = create<AuthState>((set, get) => ({
  user: null,
  isAuthenticated: false,

  setUser: (user) => {
    set({ user, isAuthenticated: !!user })
  },

  login: async (email: string, password: string) => {
    try {
      const response = await authService.login(email, password)
      set({
        user: response.user,
        isAuthenticated: true,
      })
    } catch (error: any) {
      console.error('Login error:', error)
      
      // Provide user-friendly error messages
      if (error.code === 'ERR_NETWORK' || error.message?.includes('Network Error') || error.message?.includes('ERR_CONNECTION_REFUSED')) {
        throw new Error('Не удалось подключиться к серверу. Убедитесь, что backend сервер запущен и доступен.')
      }
      
      if (error.response?.status === 401) {
        throw new Error('Неверный email или пароль')
      }
      
      if (error.response?.status === 400) {
        throw new Error(error.response?.data?.message || 'Неверные данные для входа')
      }
      
      if (error.response?.status >= 500) {
        throw new Error('Ошибка сервера. Попробуйте позже')
      }
      
      throw new Error(error.response?.data?.message || error.message || 'Ошибка при входе в систему')
    }
  },

  logout: async () => {
    try {
      await authService.logout()
    } catch (error) {
      console.error('Logout error:', error)
    } finally {
      set({
        user: null,
        isAuthenticated: false,
      })
    }
  },

  checkAuth: async () => {
    const token = authService.getAccessToken()
    if (!token) {
      set({ isAuthenticated: false, user: null })
      return
    }

    // Проверяем токен, пытаясь получить профиль
    try {
      const { api } = await import('../services/api')
      const response = await api.get('/auth/profile')
      if (response.data) {
        // Токен валиден, обновляем состояние
        const roles = response.data.roles || []
        const userData = {
          id: response.data.id,
          email: response.data.email,
          firstName: response.data.firstName || '',
          lastName: response.data.lastName || '',
          middleName: response.data.middleName || '',
          fullName: `${response.data.lastName || ''} ${response.data.firstName || ''} ${response.data.middleName || ''}`.trim(),
          roles,
          staffId: response.data.staffId || null,
        }
        console.log('checkAuth - User data loaded:', userData)
        console.log('checkAuth - Is Admin:', roles.some((role: string) => role.toLowerCase() === 'admin' || role.toLowerCase() === 'administrator'))
        set({
          user: userData,
          isAuthenticated: true,
        })
        return
      }
    } catch (error: any) {
      // Если 401, пытаемся обновить токен (но это уже обрабатывается в interceptor)
      console.error('Profile check failed:', error)
      // Не обновляем состояние здесь, пусть interceptor обработает
    }
  },

  initialize: async () => {
    const token = authService.getAccessToken()
    if (token) {
      // Быстрая проверка - если есть токен, считаем авторизованным
      // Детальная проверка будет при первом запросе
      set({ isAuthenticated: true })
      // Пытаемся загрузить профиль в фоне
      get().checkAuth().catch(() => {
        // Если не удалось, токен обновится через interceptor
      })
    } else {
      set({ isAuthenticated: false, user: null })
    }
  },
}))


