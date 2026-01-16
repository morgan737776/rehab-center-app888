import { useEffect } from 'react'
import { useLocation } from 'react-router-dom'

/**
 * Хук для prefetch часто используемых страниц
 * Предзагружает страницы при наведении на ссылки или при приближении к ним
 */
export function usePrefetchPages() {
  const location = useLocation()

  useEffect(() => {
    // Prefetch страниц на основе текущего маршрута
    const prefetchMap: Record<string, string[]> = {
      '/dashboard': [
        '/patients',
        '/schedule',
        '/staff',
      ],
      '/patients': [
        '/patients/:id',
        '/schedule',
      ],
      '/schedule': [
        '/patients',
        '/staff',
        '/resources',
      ],
      '/staff': [
        '/staff/:id',
        '/schedule',
      ],
    }

    const pagesToPrefetch = prefetchMap[location.pathname] || []
    
    // Prefetch страниц с небольшой задержкой
    const timeoutId = setTimeout(() => {
      pagesToPrefetch.forEach((path) => {
        // Удаляем параметры для prefetch
        const cleanPath = path.replace(/:[^/]+/g, '')
        try {
          // Динамический import для prefetch
          if (cleanPath === '/patients') {
            import('../pages/PatientsPage')
          } else if (cleanPath === '/schedule') {
            import('../pages/SchedulePage')
          } else if (cleanPath === '/staff') {
            import('../pages/StaffPage')
          } else if (cleanPath === '/resources') {
            import('../pages/ResourcesPage')
          }
        } catch (error) {
          // Игнорируем ошибки prefetch
          console.debug('Prefetch failed for', cleanPath, error)
        }
      })
    }, 2000) // Prefetch через 2 секунды после загрузки страницы

    return () => clearTimeout(timeoutId)
  }, [location.pathname])
}

/**
 * Хук для prefetch при наведении на ссылку
 */
export function usePrefetchOnHover() {
  useEffect(() => {
    const handleMouseEnter = (e: MouseEvent) => {
      const target = e.target as HTMLElement
      const link = target.closest('a[href]') as HTMLAnchorElement
      
      if (link && link.href) {
        const url = new URL(link.href)
        const pathname = url.pathname
        
        // Prefetch только для внутренних ссылок
        if (pathname.startsWith('/') && !pathname.startsWith('//')) {
          // Определяем какую страницу нужно prefetch
          const prefetchMap: Record<string, () => Promise<any>> = {
            '/dashboard': () => import('../pages/Dashboard'),
            '/patients': () => import('../pages/PatientsPage'),
            '/schedule': () => import('../pages/SchedulePage'),
            '/staff': () => import('../pages/StaffPage'),
            '/resources': () => import('../pages/ResourcesPage'),
            '/beds': () => import('../pages/BedsPage'),
            '/reports': () => import('../pages/ReportsPage'),
            '/analytics': () => import('../pages/AnalyticsDashboardPage'),
          }
          
          const prefetchFn = prefetchMap[pathname]
          if (prefetchFn) {
            // Prefetch с небольшой задержкой
            setTimeout(() => {
              prefetchFn().catch(() => {
                // Игнорируем ошибки
              })
            }, 100)
          }
        }
      }
    }

    document.addEventListener('mouseenter', handleMouseEnter, true)
    
    return () => {
      document.removeEventListener('mouseenter', handleMouseEnter, true)
    }
  }, [])
}

