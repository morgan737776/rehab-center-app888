import axios from 'axios'
import { api } from './api'
import { LoginRequestDto, LoginResponseDto } from '../types/auth.types'

export const authService = {
  async login(email: string, password: string): Promise<LoginResponseDto> {
    // api already has baseURL with /api, so path is just /auth/login
    const response = await api.post<LoginResponseDto>('/auth/login', {
      email,
      password,
    } as LoginRequestDto)
    
    if (response.data.accessToken) {
      localStorage.setItem('accessToken', response.data.accessToken)
      localStorage.setItem('refreshToken', response.data.refreshToken || '')
    }
    
    return response.data
  },

  async logout(): Promise<void> {
    try {
      const refreshToken = localStorage.getItem('refreshToken')
      if (refreshToken) {
        await api.post('/auth/logout', { refreshToken })
      }
    } catch (error) {
      console.error('Logout error:', error)
    } finally {
      localStorage.removeItem('accessToken')
      localStorage.removeItem('refreshToken')
    }
  },

  async refreshToken(): Promise<string> {
    const refreshToken = localStorage.getItem('refreshToken')
    if (!refreshToken) {
      throw new Error('No refresh token available')
    }

    // Use axios directly to avoid interceptor loop
    // Используем относительный путь для прокси Vite
    const API_URL = import.meta.env.VITE_API_URL || '/api'
    // Для относительных путей используем пустой BASE_URL, иначе удаляем /api
    const BASE_URL = API_URL.startsWith('/') ? '' : API_URL.replace('/api', '')
    const refreshUrl = BASE_URL ? `${BASE_URL}/api/auth/refresh` : '/auth/refresh'
    
    const response = await axios.post<LoginResponseDto>(refreshUrl, {
      refreshToken,
    })

    if (response.data.accessToken) {
      localStorage.setItem('accessToken', response.data.accessToken)
      localStorage.setItem('refreshToken', response.data.refreshToken || refreshToken)
      
      // Update auth store
      const { useAuthStore } = await import('../stores/authStore')
      if (response.data.user) {
        useAuthStore.getState().setUser(response.data.user)
      }
      useAuthStore.setState({ isAuthenticated: true })
    }

    return response.data.accessToken
  },

  getAccessToken(): string | null {
    return localStorage.getItem('accessToken')
  },

  isAuthenticated(): boolean {
    return !!localStorage.getItem('accessToken')
  },
}

