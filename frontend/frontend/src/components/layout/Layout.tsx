import { Outlet, useLocation } from 'react-router-dom'
import { Box, Container, alpha, useTheme } from '@mui/material'
import { Header } from './Header'
import { Sidebar } from './Sidebar'
import { Breadcrumbs } from '../common/Breadcrumbs'
import { BottomNavigation } from './BottomNavigation'
import { MessageNotificationHandler } from '../messenger/MessageNotificationHandler'

export const Layout = () => {
  const theme = useTheme()
  const location = useLocation()
  const isClinicalPage = location.pathname.startsWith('/clinical')

  const mode = theme.palette.mode

  return (
    <Box
      sx={{
        display: 'flex',
        minHeight: '100vh',
        background: mode === 'dark'
          ? `linear-gradient(135deg, ${alpha(theme.palette.primary.main, 0.03)} 0%, ${alpha(theme.palette.secondary.main, 0.02)} 100%)`
          : `linear-gradient(135deg, ${alpha('#f8fafc', 1)} 0%, ${alpha('#ffffff', 1)} 100%)`,
        backgroundImage: mode === 'dark'
          ? `url("data:image/svg+xml,%3Csvg width='100' height='100' viewBox='0 0 100 100' xmlns='http://www.w3.org/2000/svg'%3E%3Cpath d='M50 50L0 0h100L50 50zm0 0L100 100H0L50 50z' fill='%23ffffff' fill-opacity='0.01'/%3E%3C/svg%3E")`
          : `url("data:image/svg+xml,%3Csvg width='100' height='100' viewBox='0 0 100 100' xmlns='http://www.w3.org/2000/svg'%3E%3Cpath d='M50 50L0 0h100L50 50zm0 0L100 100H0L50 50z' fill='%232563eb' fill-opacity='0.015'/%3E%3C/svg%3E")`,
        position: 'relative',
        '&::before': {
          content: '""',
          position: 'fixed',
          top: 0,
          left: 0,
          right: 0,
          bottom: 0,
          background: `radial-gradient(circle at 20% 50%, ${alpha(theme.palette.primary.main, 0.03)} 0%, transparent 50%),
                       radial-gradient(circle at 80% 80%, ${alpha(theme.palette.secondary.main, 0.03)} 0%, transparent 50%)`,
          pointerEvents: 'none',
          zIndex: 0,
        },
      }}
    >
      <Sidebar />
      <Box
        sx={{
          flexGrow: 1,
          display: 'flex',
          flexDirection: 'column',
          minWidth: 0,
          position: 'relative',
          zIndex: 1,
        }}
      >
        <Header />
        {isClinicalPage ? (
          <Box
            sx={{
              flexGrow: 1,
              display: 'flex',
              flexDirection: 'column',
              height: 'calc(100vh - 80px)', // 80px - высота Header
              overflow: 'hidden',
              width: '100%',
              m: 0,
              p: 0,
            }}
          >
            <Outlet />
          </Box>
        ) : location.pathname === '/my-workplace' || location.pathname === '/my-schedule' ? (
          <Box
            sx={{
              flexGrow: 1,
              display: 'flex',
              flexDirection: 'column',
              height: 'calc(100vh - 80px)', // 80px - высота Header
              overflow: 'hidden',
              width: '100%',
              m: 0,
              p: 0,
            }}
          >
            <Outlet />
          </Box>
        ) : (
          <Container
            maxWidth={false}
            sx={{
              flexGrow: 1,
              py: 4,
              px: { xs: 2, sm: 3 },
              pb: { xs: 10, md: 4 },
              display: 'flex',
              flexDirection: 'column',
            }}
          >
            <Breadcrumbs />
            <Box sx={{ flexGrow: 1 }}>
              <Outlet />
            </Box>
          </Container>
        )}
        <BottomNavigation />
        <MessageNotificationHandler />
      </Box>
    </Box>
  )
}


