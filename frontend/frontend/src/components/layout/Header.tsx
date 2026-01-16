import { useState, useRef, useEffect } from 'react'
import { useLocation } from 'react-router-dom'
import {
  Box,
  IconButton,
  Menu,
  MenuItem,
  Avatar,
  Typography,
  Divider,
  Toolbar,
  Paper,
  Chip,
  alpha,
  useTheme,
  InputBase,
  Popper,
  ClickAwayListener,
  List,
  ListItemButton,
  ListItemText,
} from '@mui/material'
import {
  AccountCircle as AccountCircleIcon,
  Settings as SettingsIcon,
  Logout as LogoutIcon,
  Person as PersonIcon,
  Search as SearchIcon,
} from '@mui/icons-material'
import { useNavigate } from 'react-router-dom'
import { useAuthStore } from '@/stores/authStore'
import { authService } from '@/services/auth.service'
import { NotificationBell } from '../notifications/NotificationBell'
import { GlobalSearchBar } from '../common/GlobalSearchBar'

const getPageTitle = (pathname: string): string => {
  const titles: Record<string, string> = {
    '/dashboard': 'Панель управления',
    '/patients': 'Пациенты',
    '/staff': 'Персонал',
    '/schedule': 'Расписание',
    '/beds': 'Стационар',
    '/reports': 'Отчеты',
    '/analytics': 'Аналитика',
    '/billing': 'Биллинг',
    '/document-generation': 'Генерация документов',
    '/quality-control': 'Контроль качества',
    '/social-monitoring': 'Социальный мониторинг',
    '/admin': 'Администрирование',
    '/profile': 'Профиль',
    '/settings': 'Настройки',
    '/tracing': 'Трассировка',
  }
  return titles[pathname] || 'RehabCenter Manager'
}

export const Header = () => {
  const navigate = useNavigate()
  const location = useLocation()
  const { user, logout } = useAuthStore()
  const [anchorEl, setAnchorEl] = useState<null | HTMLElement>(null)
  const [searchOpen, setSearchOpen] = useState(false)
  const [globalSearchOpen, setGlobalSearchOpen] = useState(false)
  const [searchQuery, setSearchQuery] = useState('')
  const searchRef = useRef<HTMLDivElement>(null)
  const theme = useTheme()
  const mode = theme.palette.mode

  // Обработка Ctrl+K / Cmd+K
  useEffect(() => {
    const handleKeyDown = (e: KeyboardEvent) => {
      if ((e.ctrlKey || e.metaKey) && e.key === 'k') {
        e.preventDefault()
        setGlobalSearchOpen(true)
      }
    }

    window.addEventListener('keydown', handleKeyDown)
    return () => window.removeEventListener('keydown', handleKeyDown)
  }, [])

  const handleMenuOpen = (event: React.MouseEvent<HTMLElement>) => {
    setAnchorEl(event.currentTarget)
  }

  const handleMenuClose = () => {
    setAnchorEl(null)
  }

  const handleLogout = async () => {
    try {
      await authService.logout()
      logout()
      navigate('/login')
    } catch (error) {
      console.error('Logout error:', error)
      logout()
      navigate('/login')
    }
  }

  const handleSearchFocus = () => {
    setSearchOpen(true)
  }

  const handleSearchClose = () => {
    setSearchOpen(false)
    setSearchQuery('')
  }

  const quickActions = [
    { label: 'Создать назначение', path: '/schedule', icon: '📅' },
    { label: 'Добавить пациента', path: '/patients', icon: '👤' },
    { label: 'Новый отчет', path: '/reports-analytics', icon: '📊' },
    { label: 'Создать документ', path: '/document-generation', icon: '📄' },
  ]

  const filteredActions = searchQuery
    ? quickActions.filter((action) =>
        action.label.toLowerCase().includes(searchQuery.toLowerCase())
      )
    : quickActions

  const pageTitle = getPageTitle(location.pathname)

  return (
    <Paper
      elevation={0}
      sx={{
        borderBottom: `1px solid ${alpha(theme.palette.divider, 0.08)}`,
        background: mode === 'dark' 
          ? `linear-gradient(135deg, ${alpha(theme.palette.background.paper, 0.95)} 0%, ${alpha(theme.palette.background.paper, 0.98)} 100%)`
          : `linear-gradient(135deg, ${alpha('#ffffff', 0.98)} 0%, ${alpha('#f8fafc', 0.95)} 100%)`,
        borderRadius: 0,
        backdropFilter: 'blur(10px)',
        boxShadow: `0 1px 3px ${alpha(theme.palette.divider, 0.12)}`,
      }}
    >
      <Toolbar
        sx={{
          minHeight: '80px !important',
          px: { xs: 2, sm: 3 },
          gap: 2,
        }}
      >
        <Box sx={{ flexGrow: 1 }}>
          <Typography
            variant="h5"
            sx={{
              fontWeight: 700,
              fontSize: { xs: '1.25rem', sm: '1.5rem' },
              background: `linear-gradient(135deg, ${theme.palette.primary.main}, ${theme.palette.secondary.main})`,
              backgroundClip: 'text',
              WebkitBackgroundClip: 'text',
              WebkitTextFillColor: 'transparent',
            }}
          >
            {pageTitle}
          </Typography>
          {user?.roles && user.roles.length > 0 && (
            <Chip
              label={user.roles[0]}
              size="small"
              sx={{
                mt: 0.5,
                height: 20,
                fontSize: '0.7rem',
                fontWeight: 600,
                background: alpha(theme.palette.primary.main, 0.1),
                color: theme.palette.primary.main,
              }}
            />
          )}
        </Box>

        <Box sx={{ display: 'flex', alignItems: 'center', gap: 1 }}>
          {/* Глобальный поиск */}
          <Paper
            ref={searchRef}
            component="form"
            sx={{
              display: 'flex',
              alignItems: 'center',
              width: { xs: 200, sm: 300 },
              height: 40,
              borderRadius: 2,
              border: `1px solid ${alpha(theme.palette.divider, 0.2)}`,
              boxShadow: 'none',
              transition: 'all 0.3s ease',
              '&:hover': {
                borderColor: alpha(theme.palette.primary.main, 0.5),
                boxShadow: `0 2px 8px ${alpha(theme.palette.primary.main, 0.1)}`,
              },
              '&:focus-within': {
                borderColor: theme.palette.primary.main,
                boxShadow: `0 4px 12px ${alpha(theme.palette.primary.main, 0.2)}`,
                width: { xs: 250, sm: 400 },
              },
            }}
          >
            <Box sx={{ p: '10px', display: 'flex', alignItems: 'center' }}>
              <SearchIcon sx={{ color: 'text.secondary', fontSize: 20 }} />
            </Box>
            <InputBase
              placeholder="Поиск..."
              value={searchQuery}
              onChange={(e) => setSearchQuery(e.target.value)}
              onFocus={handleSearchFocus}
              sx={{
                flex: 1,
                fontSize: '0.875rem',
                '& input': {
                  '&::placeholder': {
                    opacity: 0.6,
                  },
                },
              }}
            />
          </Paper>

          <Popper
            open={searchOpen}
            anchorEl={searchRef.current}
            placement="bottom-start"
            sx={{ zIndex: 1300, width: searchRef.current?.clientWidth }}
          >
            <ClickAwayListener onClickAway={handleSearchClose}>
              <Paper
                sx={{
                  mt: 1,
                  width: '100%',
                  maxHeight: 400,
                  overflow: 'auto',
                  borderRadius: 2,
                  boxShadow: '0 8px 24px rgba(0,0,0,0.15)',
                  border: `1px solid ${alpha(theme.palette.divider, 0.1)}`,
                }}
              >
                {filteredActions.length > 0 ? (
                  <List sx={{ p: 0.5 }}>
                    {filteredActions.map((action) => (
                      <ListItemButton
                        key={action.path}
                        onClick={() => {
                          navigate(action.path)
                          handleSearchClose()
                        }}
                        sx={{
                          borderRadius: 1,
                          '&:hover': {
                            backgroundColor: alpha(theme.palette.primary.main, 0.08),
                          },
                        }}
                      >
                        <ListItemText
                          primary={action.label}
                          primaryTypographyProps={{
                            fontSize: '0.875rem',
                            fontWeight: 500,
                          }}
                        />
                      </ListItemButton>
                    ))}
                  </List>
                ) : (
                  <Box sx={{ p: 2, textAlign: 'center' }}>
                    <Typography variant="body2" color="text.secondary">
                      Ничего не найдено
                    </Typography>
                  </Box>
                )}
              </Paper>
            </ClickAwayListener>
          </Popper>

          <NotificationBell />

          <IconButton
            onClick={handleMenuOpen}
            sx={{
              ml: 1,
              borderRadius: 2,
              transition: 'all 0.3s cubic-bezier(0.4, 0, 0.2, 1)',
              '&:hover': {
                backgroundColor: alpha(theme.palette.primary.main, 0.1),
                transform: 'scale(1.05)',
              },
            }}
          >
            <Avatar
              sx={{
                width: 42,
                height: 42,
                background: `linear-gradient(135deg, ${theme.palette.primary.main}, ${theme.palette.secondary.main})`,
                fontSize: '0.95rem',
                fontWeight: 700,
                boxShadow: `0 4px 12px ${alpha(theme.palette.primary.main, 0.4)}`,
                transition: 'all 0.3s ease',
                '&:hover': {
                  boxShadow: `0 6px 16px ${alpha(theme.palette.primary.main, 0.5)}`,
                  transform: 'scale(1.05)',
                },
              }}
            >
              {user?.firstName?.[0] || ''}
              {user?.lastName?.[0] || ''}
            </Avatar>
          </IconButton>
        </Box>

        <Menu
          anchorEl={anchorEl}
          open={Boolean(anchorEl)}
          onClose={handleMenuClose}
          anchorOrigin={{ vertical: 'bottom', horizontal: 'right' }}
          transformOrigin={{ vertical: 'top', horizontal: 'right' }}
          PaperProps={{
            sx: {
              mt: 1.5,
              minWidth: 260,
              borderRadius: 3,
              boxShadow: '0 12px 32px rgba(0,0,0,0.15)',
              border: `1px solid ${alpha(theme.palette.divider, 0.1)}`,
              overflow: 'hidden',
            },
          }}
        >
          <Box
            sx={{
              px: 2.5,
              py: 2,
              background: `linear-gradient(135deg, ${alpha(theme.palette.primary.main, 0.08)} 0%, ${alpha(theme.palette.secondary.main, 0.05)} 100%)`,
            }}
          >
            <Typography variant="subtitle2" fontWeight={700} sx={{ mb: 0.5 }}>
              {user?.firstName} {user?.lastName}
            </Typography>
            <Typography variant="caption" color="text.secondary" sx={{ fontSize: '0.75rem' }}>
              {user?.email}
            </Typography>
          </Box>
          <Divider />
          <MenuItem
            onClick={() => {
              handleMenuClose()
              navigate('/profile')
            }}
            sx={{
              py: 1.5,
              borderRadius: 1.5,
              mx: 1,
              mb: 0.5,
              transition: 'all 0.2s ease',
              '&:hover': {
                backgroundColor: alpha(theme.palette.primary.main, 0.1),
                transform: 'translateX(4px)',
              },
            }}
          >
            <PersonIcon sx={{ mr: 2, fontSize: 20, color: 'text.secondary' }} />
            <Typography sx={{ fontWeight: 500 }}>Профиль</Typography>
          </MenuItem>
          <MenuItem
            onClick={() => {
              handleMenuClose()
              navigate('/settings')
            }}
            sx={{
              py: 1.5,
              borderRadius: 1.5,
              mx: 1,
              mb: 0.5,
              transition: 'all 0.2s ease',
              '&:hover': {
                backgroundColor: alpha(theme.palette.primary.main, 0.1),
                transform: 'translateX(4px)',
              },
            }}
          >
            <SettingsIcon sx={{ mr: 2, fontSize: 20, color: 'text.secondary' }} />
            <Typography sx={{ fontWeight: 500 }}>Настройки</Typography>
          </MenuItem>
          <Divider />
          <MenuItem
            onClick={handleLogout}
            sx={{
              py: 1.5,
              borderRadius: 1.5,
              mx: 1,
              mt: 0.5,
              color: theme.palette.error.main,
              transition: 'all 0.2s ease',
              '&:hover': {
                backgroundColor: alpha(theme.palette.error.main, 0.1),
                transform: 'translateX(4px)',
              },
            }}
          >
            <LogoutIcon sx={{ mr: 2, fontSize: 20 }} />
            <Typography sx={{ fontWeight: 600 }}>Выйти</Typography>
          </MenuItem>
          </Menu>
      </Toolbar>
      <GlobalSearchBar open={globalSearchOpen} onClose={() => setGlobalSearchOpen(false)} />
    </Paper>
  )
}

















