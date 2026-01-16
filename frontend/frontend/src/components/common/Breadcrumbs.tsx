import { Breadcrumbs as MuiBreadcrumbs, Link, Typography, Box, alpha, useTheme } from '@mui/material'
import { Link as RouterLink, useLocation } from 'react-router-dom'
import NavigateNextIcon from '@mui/icons-material/NavigateNext'
import HomeIcon from '@mui/icons-material/Home'

interface BreadcrumbItem {
  label: string
  path?: string
}

const getBreadcrumbsFromPath = (pathname: string): BreadcrumbItem[] => {
  const paths = pathname.split('/').filter(Boolean)
  const breadcrumbs: BreadcrumbItem[] = [
    { label: 'Главная', path: '/dashboard' },
  ]

  const pathMap: Record<string, string> = {
    'patients': 'Пациенты',
    'staff': 'Персонал',
    'schedule': 'Расписание',
    'beds': 'Стационар',
    'mobile-brigades': 'Мобильные бригады',
    'social-monitoring': 'Социальный мониторинг',
    'messages': 'Мессенджер',
    'reports-analytics': 'Отчеты и аналитика',
    'billing': 'Биллинг',
    'document-generation': 'Генерация документов',
    'quality-control': 'Контроль качества',
    'contracts': 'Учет договоров',
    'tracing': 'Трассировка',
    'admin': 'Администрирование',
    'my-schedule': 'Мой кабинет',
  }

  let currentPath = ''
  paths.forEach((path, index) => {
    currentPath += `/${path}`
    const label = pathMap[path] || path
    const isLast = index === paths.length - 1
    breadcrumbs.push({
      label,
      path: isLast ? undefined : currentPath,
    })
  })

  return breadcrumbs
}

export const Breadcrumbs = () => {
  const location = useLocation()
  const theme = useTheme()
  const breadcrumbs = getBreadcrumbsFromPath(location.pathname)

  // Не показываем breadcrumbs на главной странице
  if (breadcrumbs.length <= 1) {
    return null
  }

  return (
    <Box
      sx={{
        mb: 2,
        py: 1,
        px: 2,
        borderRadius: 2,
        background: `linear-gradient(135deg, ${alpha(theme.palette.primary.main, 0.05)} 0%, ${alpha(theme.palette.secondary.main, 0.02)} 100%)`,
        border: `1px solid ${alpha(theme.palette.divider, 0.1)}`,
      }}
    >
      <MuiBreadcrumbs
        separator={<NavigateNextIcon fontSize="small" sx={{ color: 'text.secondary' }} />}
        aria-label="breadcrumb"
        sx={{
          '& .MuiBreadcrumbs-ol': {
            flexWrap: 'nowrap',
          },
        }}
      >
        {breadcrumbs.map((crumb, index) => {
          const isLast = index === breadcrumbs.length - 1

          if (isLast || !crumb.path) {
            return (
              <Typography
                key={crumb.path || 'current'}
                color="text.primary"
                sx={{
                  fontWeight: 600,
                  fontSize: '0.875rem',
                  display: 'flex',
                  alignItems: 'center',
                  gap: 0.5,
                }}
              >
                {index === 0 && <HomeIcon fontSize="small" />}
                {crumb.label}
              </Typography>
            )
          }

          return (
            <Link
              key={crumb.path}
              component={RouterLink}
              to={crumb.path}
              sx={{
                display: 'flex',
                alignItems: 'center',
                gap: 0.5,
                color: 'text.secondary',
                textDecoration: 'none',
                fontSize: '0.875rem',
                fontWeight: 500,
                transition: 'all 0.2s ease',
                '&:hover': {
                  color: theme.palette.primary.main,
                  transform: 'translateX(2px)',
                },
              }}
            >
              {index === 0 && <HomeIcon fontSize="small" />}
              {crumb.label}
            </Link>
          )
        })}
      </MuiBreadcrumbs>
    </Box>
  )
}

