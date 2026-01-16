import { lazy, Suspense } from 'react'
import { BrowserRouter, Routes, Route, Navigate } from 'react-router-dom'
import { PageSkeleton } from './common/PageSkeleton'
import { Layout } from './layout/Layout'
import { ProtectedRoute } from './auth/ProtectedRoute'
import { useSignalR } from '../hooks/useSignalR'
import { usePrefetchPages } from '../hooks/usePrefetchPages'
import { useAuthStore } from '../stores/authStore'

// Lazy load login page (always needed)
const LoginPage = lazy(() => import('../pages/LoginPage'))

// Lazy load role-based route bundles (Code Splitting по ролям)
const AdminRoutes = lazy(() => import('../routes/AdminRoutes').then(m => ({ default: m.AdminRoutes })))
const DoctorRoutes = lazy(() => import('../routes/DoctorRoutes').then(m => ({ default: m.DoctorRoutes })))
const RegistrarRoutes = lazy(() => import('../routes/RegistrarRoutes').then(m => ({ default: m.RegistrarRoutes })))
const CommonRoutes = lazy(() => import('../routes/CommonRoutes').then(m => ({ default: m.CommonRoutes })))

// Внутренний компонент для prefetch (должен быть внутри BrowserRouter)
const AppRoutes = () => {
  usePrefetchPages()
  const { user } = useAuthStore()
  
  // Определяем стартовую страницу в зависимости от роли
  const getDefaultRoute = (): string => {
    if (user?.roles?.some(role => ['Doctor', 'Врач', 'RehabDoctor'].includes(role))) {
      return '/my-workplace'
    }
    return '/dashboard'
  }
  
  // Проверяем роль пользователя для Code Splitting
  const isAdmin = user?.roles?.some(role => ['Admin', 'Администратор'].includes(role))
  const isDoctor = user?.roles?.some(role => ['Doctor', 'Врач', 'RehabDoctor'].includes(role))
  const isRegistrar = user?.roles?.some(role => ['Registrar', 'Регистратор'].includes(role))
  
  const defaultRoute = getDefaultRoute()
  
  // Определяем, какой набор роутов загружать (Code Splitting)
  let RoleRoutes: React.ComponentType | null = null
  if (isAdmin) {
    RoleRoutes = AdminRoutes
  } else if (isDoctor) {
    RoleRoutes = DoctorRoutes
  } else if (isRegistrar) {
    RoleRoutes = RegistrarRoutes
  }
  
  return (
    <Suspense fallback={<PageSkeleton variant="default" showHeader />}>
      <Routes>
        <Route path="/login" element={<LoginPage />} />
        
        <Route
          path="/"
          element={
            <ProtectedRoute>
              <Layout />
            </ProtectedRoute>
          }
        >
          <Route index element={<Navigate to={defaultRoute} replace />} />
          
          {/* Code Splitting: загружаем только нужные роуты для роли */}
          {RoleRoutes ? (
            <Route path="/*" element={<RoleRoutes />} />
          ) : (
            <Route path="/*" element={<CommonRoutes />} />
          )}
        </Route>

        <Route path="*" element={<Navigate to="/dashboard" replace />} />
      </Routes>
    </Suspense>
  )
}

export const AppContent = () => {
  // Инициализация SignalR подключений (вызывается внутри QueryClientProvider)
  useSignalR()

  return (
    <BrowserRouter
      future={{
        v7_startTransition: true,
        v7_relativeSplatPath: true,
      }}
    >
      <AppRoutes />
    </BrowserRouter>
  )
}

