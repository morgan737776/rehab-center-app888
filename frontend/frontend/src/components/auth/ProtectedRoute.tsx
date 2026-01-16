import { useEffect, useState } from 'react'
import { Navigate } from 'react-router-dom'
import { useAuthStore } from '@/stores/authStore'
import { LoadingSpinner } from '../common/LoadingSpinner'
import { authService } from '@/services/auth.service'

interface ProtectedRouteProps {
  children: React.ReactNode
  requiredRole?: string
  requiredRoles?: string[] // Множественные роли (достаточно одной)
}

export const ProtectedRoute = ({ children, requiredRole, requiredRoles }: ProtectedRouteProps) => {
  const { isAuthenticated, user } = useAuthStore()
  
  // Проверяем токен напрямую как fallback
  const hasToken = authService.getAccessToken()
  const finalIsAuthenticated = isAuthenticated || !!hasToken

  // Если токен есть, но isAuthenticated false - считаем авторизованным
  // Детальная проверка токена произойдет при первом API запросе через interceptor
  if (!finalIsAuthenticated) {
    return <Navigate to="/login" replace />
  }

  // Проверка одной роли
  if (requiredRole && !user?.roles?.includes(requiredRole)) {
    return <Navigate to="/dashboard" replace />
  }

  // Проверка множественных ролей (достаточно одной)
  if (requiredRoles && requiredRoles.length > 0) {
    const hasAnyRole = requiredRoles.some(role => user?.roles?.includes(role))
    if (!hasAnyRole) {
      return <Navigate to="/dashboard" replace />
    }
  }

  return <>{children}</>
}


