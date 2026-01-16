import { useState, useMemo, useEffect, useRef } from 'react'
import { useNavigate, useLocation } from 'react-router-dom'
import {
  Drawer,
  List,
  ListItem,
  ListItemButton,
  ListItemIcon,
  ListItemText,
  Toolbar,
  Box,
  Divider,
  Typography,
  Avatar,
  Chip,
  alpha,
  useTheme,
  TextField,
  InputAdornment,
  IconButton,
  Collapse,
  Tooltip,
  Paper,
  ListItemSecondaryAction,
} from '@mui/material'
import DashboardIcon from '@mui/icons-material/Dashboard'
import PeopleIcon from '@mui/icons-material/People'
import PersonIcon from '@mui/icons-material/Person'
import CalendarTodayIcon from '@mui/icons-material/CalendarToday'
import HotelIcon from '@mui/icons-material/Hotel'
import AssessmentIcon from '@mui/icons-material/Assessment'
import AnalyticsIcon from '@mui/icons-material/Analytics'
import AdminPanelSettingsIcon from '@mui/icons-material/AdminPanelSettings'
import ReceiptIcon from '@mui/icons-material/Receipt'
import ChecklistIcon from '@mui/icons-material/Checklist'
import MenuIcon from '@mui/icons-material/Menu'
import MedicalServicesIcon from '@mui/icons-material/MedicalServices'
import DirectionsCarIcon from '@mui/icons-material/DirectionsCar'
import PhoneIcon from '@mui/icons-material/Phone'
import AssignmentIcon from '@mui/icons-material/Assignment'
import RouteIcon from '@mui/icons-material/Route'
import MessageIcon from '@mui/icons-material/Message'
import ArticleIcon from '@mui/icons-material/Article'
import TimelineIcon from '@mui/icons-material/Timeline'
import WorkIcon from '@mui/icons-material/Work'
import HealingIcon from '@mui/icons-material/Healing'
import GroupsIcon from '@mui/icons-material/Groups'
import SearchIcon from '@mui/icons-material/Search'
import ClearIcon from '@mui/icons-material/Clear'
import ExpandMoreIcon from '@mui/icons-material/ExpandMore'
import ExpandLessIcon from '@mui/icons-material/ExpandLess'
import StarIcon from '@mui/icons-material/Star'
import StarBorderIcon from '@mui/icons-material/StarBorder'
import HistoryIcon from '@mui/icons-material/History'
import LocalHospitalIcon from '@mui/icons-material/LocalHospital'
import ChevronLeftIcon from '@mui/icons-material/ChevronLeft'
import ChevronRightIcon from '@mui/icons-material/ChevronRight'
import { useAuthStore } from '@/stores/authStore'
import { useLocalStorage } from '@/hooks/useLocalStorage'

const DRAWER_WIDTH = 280
const DRAWER_WIDTH_COLLAPSED = 72

// Группировка пунктов меню для лучшей навигации
const menuItems = [
  // Основные разделы
  { 
    group: 'Основное',
    items: [
      { path: '/dashboard', label: 'Панель управления', icon: <DashboardIcon /> },
      { path: '/clinical', label: 'Клиника', icon: <MedicalServicesIcon /> },
      // Режим обхода доступен через страницу "Клиника" (вкладка "Режим обхода")
      { path: '/my-workplace', label: 'Мой кабинет', icon: <WorkIcon /> },
      { path: '/my-schedule', label: 'Мое расписание', icon: <CalendarTodayIcon /> },
    ]
  },
  // Работа с данными
  {
    group: 'Данные',
    items: [
      { path: '/patients', label: 'Пациенты', icon: <PeopleIcon /> },
      { path: '/staff', label: 'Персонал', icon: <PersonIcon /> },
      { path: '/schedule', label: 'Расписание', icon: <CalendarTodayIcon /> },
    ]
  },
  // Услуги и ресурсы
  {
    group: 'Услуги',
    items: [
      { path: '/beds', label: 'Стационар', icon: <HotelIcon /> },
      { path: '/mobile-brigades', label: 'Мобильные бригады', icon: <DirectionsCarIcon /> },
      { path: '/social-monitoring', label: 'Социальный мониторинг', icon: <PhoneIcon /> },
      // План реабилитации доступен через карточку пациента (вкладка "План реабилитации")
    ]
  },
  // Коммуникации
  {
    group: 'Коммуникации',
    items: [
      { path: '/messages', label: 'Мессенджер', icon: <MessageIcon /> },
    ]
  },
  // Reports & Analytics (только для управленческих ролей)
  {
    group: 'Отчеты и аналитика',
    items: [
      { 
        path: '/analytics/operational', 
        label: 'Операционный дашборд', 
        icon: <DashboardIcon />,
        roles: ['Admin', 'HeadOfDepartment', 'ChiefPhysician', 'Manager']
      },
      { 
        path: '/analytics/clinical', 
        label: 'Клинические результаты', 
        icon: <LocalHospitalIcon />,
        roles: ['Admin', 'HeadOfDepartment', 'ChiefPhysician', 'Manager']
      },
      { 
        path: '/analytics/staff', 
        label: 'Эффективность персонала', 
        icon: <PersonIcon />,
        roles: ['Admin', 'HeadOfDepartment', 'ChiefPhysician', 'Manager']
      },
      { 
        path: '/analytics/financial', 
        label: 'Финансы и биллинг', 
        icon: <ReceiptIcon />,
        roles: ['Admin', 'HeadOfDepartment', 'ChiefPhysician', 'Manager']
      },
      { 
        path: '/analytics/quality', 
        label: 'Контроль качества', 
        icon: <ChecklistIcon />,
        roles: ['Admin', 'HeadOfDepartment', 'ChiefPhysician', 'Manager']
      },
      { 
        path: '/contracts', 
        label: 'Учет договоров', 
        icon: <ArticleIcon />,
        roles: ['Admin', 'HeadOfDepartment', 'ChiefPhysician', 'Manager']
      },
    ]
  },
  // Административные функции
  {
    group: 'Администрирование',
    items: [
      { path: '/tracing', label: 'Трассировка', icon: <TimelineIcon />, roles: ['Admin'] },
    ]
  },
]

interface MenuItem {
  path: string
  label: string
  icon: React.ReactNode
  roles?: string[]
  children?: MenuItem[] // Подпункты для вложенного меню
}

interface MenuGroup {
  group: string
  items: MenuItem[]
}

export const Sidebar = () => {
  const navigate = useNavigate()
  const location = useLocation()
  const { user } = useAuthStore()
  const [mobileOpen, setMobileOpen] = useState(false)
  const [searchQuery, setSearchQuery] = useState('')
  const [collapsed, setCollapsed] = useLocalStorage<boolean>('sidebar-collapsed', false)
  const [expandedGroups, setExpandedGroups] = useLocalStorage<Record<string, boolean>>('sidebar-expanded-groups', {
    'Основное': true,
    'Данные': true,
    'Услуги': true,
    'Коммуникации': true,
    'Отчеты и аналитика': true,
    'Дополнительно': false,
    'Администрирование': true,
  })
  const [expandedMenuItems, setExpandedMenuItems] = useLocalStorage<Record<string, boolean>>('sidebar-expanded-items', {})
  const [favorites, setFavorites] = useLocalStorage<string[]>('sidebar-favorites', [])
  const [recentPages, setRecentPages] = useLocalStorage<Array<{ path: string; label: string; timestamp: number }>>('sidebar-recent-pages', [])
  const theme = useTheme()
  const searchInputRef = useRef<HTMLInputElement>(null)

  // Отслеживание недавно посещенных страниц
  useEffect(() => {
    const currentPath = location.pathname
    const currentItem = getAllMenuItems().find(item => item.path === currentPath)
    
    if (currentItem && currentPath !== '/dashboard') {
      setRecentPages(prev => {
        const filtered = prev.filter(p => p.path !== currentPath)
        const updated = [
          { path: currentPath, label: currentItem.label, timestamp: Date.now() },
          ...filtered
        ].slice(0, 5) // Храним только последние 5 страниц
        return updated
      })
    }
  }, [location.pathname])

  // Получить все пункты меню (для поиска)
  const getAllMenuItems = (): Array<MenuItem & { group: string }> => {
    const allItems: Array<MenuItem & { group: string }> = []
    menuItems.forEach(group => {
      group.items.forEach(item => {
        allItems.push({ ...item, group: group.group })
      })
    })
    // Добавляем админ панель
    if (user?.roles?.includes('Admin')) {
      allItems.push({ path: '/admin', label: 'Администрирование', icon: <AdminPanelSettingsIcon />, group: 'Администрирование' })
    }
    return allItems
  }

  // Фильтрация пунктов меню по поисковому запросу
  const filteredMenuItems = useMemo(() => {
    if (!searchQuery.trim()) {
      return menuItems
    }

    const query = searchQuery.toLowerCase()
    const allItems = getAllMenuItems()
    const matchingItems = allItems.filter(item => 
      item.label.toLowerCase().includes(query) || 
      item.path.toLowerCase().includes(query) ||
      item.group.toLowerCase().includes(query)
    )

    // Группируем результаты по категориям
    const grouped: Record<string, MenuItem[]> = {}
    matchingItems.forEach(item => {
      if (!grouped[item.group]) {
        grouped[item.group] = []
      }
      grouped[item.group].push(item)
    })

    return Object.entries(grouped).map(([group, items]) => ({
      group,
      items
    }))
  }, [searchQuery, user?.roles])

  const handleDrawerToggle = () => {
    setMobileOpen(!mobileOpen)
  }

  const handleToggleGroup = (groupName: string) => {
    setExpandedGroups(prev => ({
      ...prev,
      [groupName]: !prev[groupName]
    }))
  }

  const handleToggleMenuItem = (itemPath: string) => {
    setExpandedMenuItems(prev => ({
      ...prev,
      [itemPath]: !prev[itemPath]
    }))
  }

  const handleToggleFavorite = (path: string, label: string, e: React.MouseEvent) => {
    e.stopPropagation()
    setFavorites(prev => {
      if (prev.includes(path)) {
        return prev.filter(p => p !== path)
      } else {
        return [...prev, path]
      }
    })
  }

  const isFavorite = (path: string) => favorites.includes(path)

  // Получить избранные пункты
  const favoriteItems = useMemo(() => {
    const allItems = getAllMenuItems()
    return favorites
      .map(path => allItems.find(item => item.path === path))
      .filter((item): item is MenuItem & { group: string } => item !== undefined)
  }, [favorites, user?.roles])

  // Обработка горячих клавиш
  useEffect(() => {
    const handleKeyDown = (e: KeyboardEvent) => {
      // Ctrl+K или Cmd+K для фокуса на поиск
      if ((e.ctrlKey || e.metaKey) && e.key === 'k') {
        e.preventDefault()
        searchInputRef.current?.focus()
      }
    }

    window.addEventListener('keydown', handleKeyDown)
    return () => window.removeEventListener('keydown', handleKeyDown)
  }, [])

  const drawer = (
    <Box
      sx={{
        height: '100%',
        display: 'flex',
        flexDirection: 'column',
        background: `linear-gradient(180deg, ${alpha(theme.palette.primary.main, 0.08)} 0%, ${alpha(theme.palette.secondary.main, 0.03)} 100%)`,
        position: 'relative',
        transition: 'all 0.3s cubic-bezier(0.4, 0, 0.2, 1)',
        '&::before': {
          content: '""',
          position: 'absolute',
          top: 0,
          left: 0,
          right: 0,
          bottom: 0,
          background: `radial-gradient(circle at 0% 0%, ${alpha(theme.palette.primary.main, 0.05)} 0%, transparent 50%)`,
          pointerEvents: 'none',
        },
      }}
    >
      {/* Collapse Toggle Button */}
      <Box
        sx={{
          position: 'absolute',
          top: '50%',
          right: -12,
          transform: 'translateY(-50%)',
          zIndex: 1300,
          display: { xs: 'none', md: 'block' },
        }}
      >
        <Tooltip title={collapsed ? 'Развернуть меню' : 'Свернуть меню'} placement="right">
          <IconButton
            onClick={() => setCollapsed(!collapsed)}
            sx={{
              backgroundColor: theme.palette.background.paper,
              border: `1px solid ${alpha(theme.palette.divider, 0.2)}`,
              boxShadow: theme.shadows[4],
              width: 24,
              height: 24,
              '&:hover': {
                backgroundColor: alpha(theme.palette.primary.main, 0.1),
                transform: 'scale(1.1)',
              },
              transition: 'all 0.2s ease',
            }}
          >
            {collapsed ? (
              <ChevronRightIcon sx={{ fontSize: 16 }} />
            ) : (
              <ChevronLeftIcon sx={{ fontSize: 16 }} />
            )}
          </IconButton>
        </Tooltip>
      </Box>

      {/* Header with Logo */}
      <Toolbar
        sx={{
          minHeight: '80px !important',
          px: 3,
          background: `linear-gradient(135deg, ${alpha(theme.palette.primary.main, 0.12)} 0%, ${alpha(theme.palette.secondary.main, 0.06)} 100%)`,
          borderBottom: `1px solid ${alpha(theme.palette.divider, 0.15)}`,
          transition: 'all 0.3s ease',
          position: 'relative',
          overflow: 'hidden',
          '&::after': {
            content: '""',
            position: 'absolute',
            bottom: 0,
            left: 0,
            right: 0,
            height: '2px',
            background: `linear-gradient(90deg, transparent, ${alpha(theme.palette.primary.main, 0.3)}, transparent)`,
          },
        }}
      >
        <Box
          sx={{
            display: 'flex',
            alignItems: 'center',
            gap: 2,
            width: '100%',
          }}
        >
          <Box
            sx={{
              width: 48,
              height: 48,
              borderRadius: 2,
              background: `linear-gradient(135deg, ${theme.palette.primary.main}, ${theme.palette.secondary.main})`,
              display: 'flex',
              alignItems: 'center',
              justifyContent: 'center',
              boxShadow: `0 4px 12px ${alpha(theme.palette.primary.main, 0.3)}`,
            }}
          >
            <MedicalServicesIcon sx={{ color: 'white', fontSize: 28 }} />
          </Box>
          <Box sx={{ flex: 1, minWidth: 0 }}>
            <Typography
              variant="h6"
              sx={{
                fontWeight: 700,
                fontSize: '1rem',
                lineHeight: 1.2,
                background: `linear-gradient(135deg, ${theme.palette.primary.main}, ${theme.palette.secondary.main})`,
                backgroundClip: 'text',
                WebkitBackgroundClip: 'text',
                WebkitTextFillColor: 'transparent',
              }}
            >
              RehabCenter
            </Typography>
            <Typography
              variant="caption"
              sx={{
                color: 'text.secondary',
                fontSize: '0.7rem',
                fontWeight: 500,
              }}
            >
              Manager
            </Typography>
          </Box>
        </Box>
      </Toolbar>

      <Divider sx={{ borderColor: alpha(theme.palette.divider, 0.1) }} />

      {/* User Info */}
      {user && (
        <Box
          sx={{
            p: 2,
            mx: 2,
            mt: 2,
            mb: 1,
            borderRadius: 2,
            background: alpha(theme.palette.primary.main, 0.06),
            border: `1px solid ${alpha(theme.palette.primary.main, 0.1)}`,
          }}
        >
          <Box sx={{ display: 'flex', alignItems: 'center', gap: 1.5 }}>
            <Avatar
              sx={{
                width: 40,
                height: 40,
                background: `linear-gradient(135deg, ${theme.palette.primary.main}, ${theme.palette.secondary.main})`,
                fontSize: '0.9rem',
                fontWeight: 600,
              }}
            >
              {user?.firstName?.[0] || ''}
              {user?.lastName?.[0] || ''}
            </Avatar>
            <Box sx={{ flex: 1, minWidth: 0 }}>
              <Typography
                variant="subtitle2"
                sx={{
                  fontWeight: 600,
                  fontSize: '0.85rem',
                  lineHeight: 1.2,
                  overflow: 'hidden',
                  textOverflow: 'ellipsis',
                  whiteSpace: 'nowrap',
                }}
              >
                {user?.firstName} {user?.lastName}
              </Typography>
              <Typography
                variant="caption"
                sx={{
                  color: 'text.secondary',
                  fontSize: '0.7rem',
                  display: 'block',
                  overflow: 'hidden',
                  textOverflow: 'ellipsis',
                  whiteSpace: 'nowrap',
                }}
              >
                {user?.email}
              </Typography>
              {user?.roles && user.roles.length > 0 && (
                <Box sx={{ mt: 0.5 }}>
                  <Chip
                    label={user.roles[0]}
                    size="small"
                    sx={{
                      height: 18,
                      fontSize: '0.65rem',
                      fontWeight: 600,
                      background: alpha(theme.palette.primary.main, 0.1),
                      color: theme.palette.primary.main,
                    }}
                  />
                </Box>
              )}
            </Box>
          </Box>
        </Box>
      )}

      <Divider sx={{ borderColor: alpha(theme.palette.divider, 0.1) }} />

      {/* Search */}
      {!collapsed && (
        <Box sx={{ p: 2, pb: 1 }}>
          <TextField
            inputRef={searchInputRef}
            fullWidth
            size="small"
            placeholder="Поиск по меню (Ctrl+K)"
            value={searchQuery}
            onChange={(e) => setSearchQuery(e.target.value)}
            InputProps={{
              startAdornment: (
                <InputAdornment position="start">
                  <SearchIcon fontSize="small" sx={{ color: 'text.secondary' }} />
                </InputAdornment>
              ),
              endAdornment: searchQuery && (
                <InputAdornment position="end">
                  <IconButton
                    size="small"
                    onClick={() => setSearchQuery('')}
                    sx={{ p: 0.5 }}
                  >
                    <ClearIcon fontSize="small" />
                  </IconButton>
                </InputAdornment>
              ),
            }}
            sx={{
              '& .MuiOutlinedInput-root': {
                backgroundColor: alpha(theme.palette.background.paper, 0.9),
                borderRadius: 2,
                transition: 'all 0.2s ease',
                '&:hover': {
                  backgroundColor: theme.palette.background.paper,
                  boxShadow: `0 2px 8px ${alpha(theme.palette.primary.main, 0.1)}`,
                },
                '&.Mui-focused': {
                  backgroundColor: theme.palette.background.paper,
                  boxShadow: `0 4px 12px ${alpha(theme.palette.primary.main, 0.15)}`,
                  borderColor: theme.palette.primary.main,
                },
              },
            }}
          />
        </Box>
      )}

      <Divider sx={{ borderColor: alpha(theme.palette.divider, 0.1) }} />

      {/* Navigation */}
      <List sx={{ flex: 1, px: 1.5, overflowY: 'auto', pt: 1 }}>
        {/* Избранное */}
        {!searchQuery && favoriteItems.length > 0 && (
          <Box>
            <Box
              sx={{
                display: 'flex',
                alignItems: 'center',
                justifyContent: 'space-between',
                px: 1.5,
                py: 0.75,
              }}
            >
              <Typography
                variant="caption"
                sx={{
                  fontSize: '0.7rem',
                  fontWeight: 700,
                  textTransform: 'uppercase',
                  letterSpacing: '0.1em',
                  color: 'text.secondary',
                  display: 'flex',
                  alignItems: 'center',
                  gap: 0.5,
                }}
              >
                <StarIcon sx={{ fontSize: '0.9rem', color: theme.palette.warning.main }} />
                Избранное
              </Typography>
            </Box>
            {favoriteItems.map((item) => {
              const isSelected = location.pathname === item.path
              return (
                <ListItem key={`favorite-${item.path}`} disablePadding sx={{ mb: 0.5 }}>
                  <ListItemButton
                    selected={isSelected}
                    onClick={() => navigate(item.path)}
                    sx={{
                      borderRadius: 2,
                      py: 1,
                      px: 1.5,
                      transition: 'all 0.3s cubic-bezier(0.4, 0, 0.2, 1)',
                      '& .MuiListItemIcon-root': {
                        minWidth: 40,
                      },
                      '&.Mui-selected': {
                        background: `linear-gradient(135deg, ${alpha(theme.palette.primary.main, 0.15)} 0%, ${alpha(theme.palette.secondary.main, 0.08)} 100%)`,
                        borderLeft: `4px solid ${theme.palette.primary.main}`,
                      },
                      '&:hover': {
                        background: alpha(theme.palette.primary.main, 0.06),
                        transform: 'translateX(4px)',
                      },
                    }}
                  >
                    <ListItemIcon
                      sx={{
                        color: isSelected ? theme.palette.primary.main : 'text.secondary',
                      }}
                    >
                      {item.icon}
                    </ListItemIcon>
                    <ListItemText
                      primary={item.label}
                      primaryTypographyProps={{
                        fontWeight: isSelected ? 700 : 500,
                        fontSize: '0.85rem',
                        color: isSelected ? 'primary.main' : 'inherit',
                      }}
                    />
                    <ListItemSecondaryAction>
                      <IconButton
                        edge="end"
                        size="small"
                        onClick={(e) => handleToggleFavorite(item.path, item.label, e)}
                        sx={{ p: 0.5 }}
                      >
                        <StarIcon sx={{ fontSize: '0.9rem', color: theme.palette.warning.main }} />
                      </IconButton>
                    </ListItemSecondaryAction>
                  </ListItemButton>
                </ListItem>
              )
            })}
            <Divider sx={{ my: 1.5, mx: 1, borderColor: alpha(theme.palette.divider, 0.1) }} />
          </Box>
        )}

        {/* Недавние страницы */}
        {!searchQuery && recentPages.length > 0 && (
          <Box>
            <Box
              sx={{
                display: 'flex',
                alignItems: 'center',
                justifyContent: 'space-between',
                px: 1.5,
                py: 0.75,
              }}
            >
              <Typography
                variant="caption"
                sx={{
                  fontSize: '0.7rem',
                  fontWeight: 700,
                  textTransform: 'uppercase',
                  letterSpacing: '0.1em',
                  color: 'text.secondary',
                  display: 'flex',
                  alignItems: 'center',
                  gap: 0.5,
                }}
              >
                <HistoryIcon sx={{ fontSize: '0.9rem' }} />
                Недавние
              </Typography>
            </Box>
            {recentPages.slice(0, 3).map((page) => {
              const allItems = getAllMenuItems()
              const menuItem = allItems.find(item => item.path === page.path)
              if (!menuItem) return null
              
              const isSelected = location.pathname === page.path
              return (
                <ListItem key={`recent-${page.path}`} disablePadding sx={{ mb: 0.5 }}>
                  <ListItemButton
                    selected={isSelected}
                    onClick={() => navigate(page.path)}
                    sx={{
                      borderRadius: 2,
                      py: 1,
                      px: 1.5,
                      transition: 'all 0.3s cubic-bezier(0.4, 0, 0.2, 1)',
                      '& .MuiListItemIcon-root': {
                        minWidth: 40,
                      },
                      '&.Mui-selected': {
                        background: `linear-gradient(135deg, ${alpha(theme.palette.primary.main, 0.15)} 0%, ${alpha(theme.palette.secondary.main, 0.08)} 100%)`,
                        borderLeft: `4px solid ${theme.palette.primary.main}`,
                      },
                      '&:hover': {
                        background: alpha(theme.palette.primary.main, 0.06),
                        transform: 'translateX(4px)',
                      },
                    }}
                  >
                    <ListItemIcon
                      sx={{
                        color: isSelected ? theme.palette.primary.main : 'text.secondary',
                      }}
                    >
                      {menuItem.icon}
                    </ListItemIcon>
                    <ListItemText
                      primary={page.label}
                      primaryTypographyProps={{
                        fontWeight: isSelected ? 700 : 500,
                        fontSize: '0.85rem',
                        color: isSelected ? 'primary.main' : 'inherit',
                      }}
                    />
                    <ListItemSecondaryAction>
                      <IconButton
                        edge="end"
                        size="small"
                        onClick={(e) => {
                          e.stopPropagation()
                          handleToggleFavorite(page.path, page.label, e)
                        }}
                        sx={{ p: 0.5 }}
                      >
                        {isFavorite(page.path) ? (
                          <StarIcon sx={{ fontSize: '0.9rem', color: theme.palette.warning.main }} />
                        ) : (
                          <StarBorderIcon sx={{ fontSize: '0.9rem', color: 'text.secondary' }} />
                        )}
                      </IconButton>
                    </ListItemSecondaryAction>
                  </ListItemButton>
                </ListItem>
              )
            })}
            <Divider sx={{ my: 1.5, mx: 1, borderColor: alpha(theme.palette.divider, 0.1) }} />
          </Box>
        )}

        {/* Сообщение, если поиск не дал результатов */}
        {searchQuery && filteredMenuItems.length === 0 && (
          <Box sx={{ p: 3, textAlign: 'center' }}>
            <Typography variant="body2" color="text.secondary">
              Ничего не найдено
            </Typography>
            <Typography variant="caption" color="text.secondary" sx={{ mt: 1, display: 'block' }}>
              Попробуйте другой запрос
            </Typography>
          </Box>
        )}

        {/* Основное меню */}
        {(searchQuery ? filteredMenuItems : menuItems).map((group, groupIndex) => {
          // Фильтруем элементы группы по ролям
          const filteredItems = group.items.filter((item) => {
            // Проверяем доступ по ролям для родительского элемента
            if (item.roles && user?.roles) {
              const hasAccess = item.roles.some((role: string) => user.roles?.includes(role))
              if (!hasAccess) return false
            }
            // Если есть дочерние элементы, также проверяем их доступность
            if (item.children && item.children.length > 0) {
              const accessibleChildren = item.children.filter((child) => {
                if (child.roles && user?.roles) {
                  return child.roles.some((role: string) => user.roles?.includes(role))
                }
                return true
              })
              // Если нет доступных дочерних элементов, скрываем родительский
              if (accessibleChildren.length === 0) return false
            }
            return true
          })

          // Пропускаем группу, если в ней нет доступных элементов
          if (filteredItems.length === 0) return null

          // При поиске всегда показываем группы развернутыми
          const isExpanded = searchQuery ? true : (expandedGroups[group.group] !== false)
          
          return (
            <Box key={group.group}>
              {/* Заголовок группы */}
              {groupIndex > 0 && (
                <Divider sx={{ my: 1.5, mx: 1, borderColor: alpha(theme.palette.divider, 0.1) }} />
              )}
              {!searchQuery && (
                <ListItemButton
                  onClick={() => handleToggleGroup(group.group)}
                  sx={{
                    px: 1.5,
                    py: 0.75,
                    minHeight: 'auto',
                    borderRadius: 1,
                    '&:hover': {
                      backgroundColor: alpha(theme.palette.primary.main, 0.04),
                    },
                  }}
                >
                  <Typography
                    variant="caption"
                    sx={{
                      fontSize: '0.7rem',
                      fontWeight: 700,
                      textTransform: 'uppercase',
                      letterSpacing: '0.1em',
                      color: 'text.secondary',
                      flex: 1,
                      transition: 'color 0.2s ease',
                    }}
                  >
                    {group.group}
                  </Typography>
                  <IconButton
                    size="small"
                    sx={{
                      p: 0.25,
                      color: 'text.secondary',
                    }}
                  >
                    {isExpanded ? (
                      <ExpandLessIcon fontSize="small" />
                    ) : (
                      <ExpandMoreIcon fontSize="small" />
                    )}
                  </IconButton>
                </ListItemButton>
              )}
              {searchQuery && (
                <Typography
                  variant="caption"
                  sx={{
                    px: 1.5,
                    py: 0.75,
                    fontSize: '0.7rem',
                    fontWeight: 700,
                    textTransform: 'uppercase',
                    letterSpacing: '0.1em',
                    color: 'text.secondary',
                    display: 'block',
                  }}
                >
                  {group.group}
                </Typography>
              )}
              
              {/* Элементы группы */}
              <Collapse in={isExpanded} timeout="auto" unmountOnExit>
                {filteredItems.map((item) => {
                  const hasChildren = item.children && item.children.length > 0
                  const isItemExpanded = expandedMenuItems[item.path] !== false
                  const isSelected = location.pathname === item.path || (hasChildren && item.children?.some(child => location.pathname === child.path))
                  const itemIsFavorite = isFavorite(item.path)
                  
                  return (
                    <Box key={item.path}>
                      <ListItem 
                        disablePadding 
                        sx={{ mb: 0.5 }}
                        onMouseEnter={(e) => {
                          const starButton = e.currentTarget.querySelector('[data-star-button]') as HTMLElement
                          if (starButton) {
                            starButton.style.opacity = '1'
                          }
                        }}
                        onMouseLeave={(e) => {
                          if (!itemIsFavorite) {
                            const starButton = e.currentTarget.querySelector('[data-star-button]') as HTMLElement
                            if (starButton) {
                              starButton.style.opacity = '0'
                            }
                          }
                        }}
                      >
                        <ListItemButton
                          selected={isSelected && !hasChildren}
                          onClick={() => {
                            if (hasChildren) {
                              handleToggleMenuItem(item.path)
                            } else {
                              navigate(item.path)
                              if (searchQuery) {
                                setSearchQuery('')
                              }
                            }
                          }}
                          sx={{
                            borderRadius: 2,
                            py: 1.25,
                            px: 1.5,
                            transition: 'all 0.3s cubic-bezier(0.4, 0, 0.2, 1)',
                            '& .MuiListItemIcon-root': {
                              minWidth: 40,
                            },
                            '&.Mui-selected': {
                              background: `linear-gradient(135deg, ${alpha(theme.palette.primary.main, 0.18)} 0%, ${alpha(theme.palette.secondary.main, 0.1)} 100%)`,
                              borderLeft: `4px solid ${theme.palette.primary.main}`,
                              boxShadow: `0 2px 8px ${alpha(theme.palette.primary.main, 0.2)}`,
                              '&::before': {
                                content: '""',
                                position: 'absolute',
                                left: 0,
                                top: 0,
                                bottom: 0,
                                width: '4px',
                                background: `linear-gradient(180deg, ${theme.palette.primary.main}, ${theme.palette.secondary.main})`,
                                borderRadius: '0 4px 4px 0',
                              },
                              '&:hover': {
                                background: `linear-gradient(135deg, ${alpha(theme.palette.primary.main, 0.22)} 0%, ${alpha(theme.palette.secondary.main, 0.14)} 100%)`,
                              },
                            },
                            '&:hover': {
                              background: `linear-gradient(135deg, ${alpha(theme.palette.primary.main, 0.08)} 0%, ${alpha(theme.palette.secondary.main, 0.04)} 100%)`,
                              transform: 'translateX(4px)',
                              boxShadow: `0 2px 6px ${alpha(theme.palette.primary.main, 0.1)}`,
                            },
                          }}
                        >
                          <ListItemIcon
                            sx={{
                              color: isSelected ? theme.palette.primary.main : 'text.secondary',
                              transition: 'all 0.3s ease',
                              position: 'relative',
                              '& svg': {
                                transition: 'all 0.3s cubic-bezier(0.4, 0, 0.2, 1)',
                              },
                              '&:hover svg': {
                                transform: 'scale(1.1) rotate(5deg)',
                              },
                            }}
                          >
                            {item.icon}
                          </ListItemIcon>
                          <ListItemText
                            primary={
                              searchQuery ? (
                                <span>
                                  {item.label.split(new RegExp(`(${searchQuery})`, 'gi')).map((part, i) => 
                                    part.toLowerCase() === searchQuery.toLowerCase() ? (
                                      <strong key={i} style={{ backgroundColor: alpha(theme.palette.warning.main, 0.3) }}>
                                        {part}
                                      </strong>
                                    ) : (
                                      part
                                    )
                                  )}
                                </span>
                              ) : (
                                item.label
                              )
                            }
                            primaryTypographyProps={{
                              fontWeight: isSelected ? 700 : 500,
                              fontSize: '0.9rem',
                              color: isSelected ? 'primary.main' : 'inherit',
                            }}
                          />
                          {hasChildren && (
                            <IconButton
                              size="small"
                              onClick={(e) => {
                                e.stopPropagation()
                                handleToggleMenuItem(item.path)
                              }}
                              sx={{ p: 0.5, mr: 0.5 }}
                            >
                              {isItemExpanded ? (
                                <ExpandLessIcon fontSize="small" />
                              ) : (
                                <ExpandMoreIcon fontSize="small" />
                              )}
                            </IconButton>
                          )}
                          <ListItemSecondaryAction>
                            <Tooltip title={itemIsFavorite ? 'Удалить из избранного' : 'Добавить в избранное'}>
                              <IconButton
                                data-star-button
                                edge="end"
                                size="small"
                                onClick={(e) => handleToggleFavorite(item.path, item.label, e)}
                                sx={{ 
                                  p: 0.5,
                                  opacity: itemIsFavorite ? 1 : 0,
                                  transition: 'opacity 0.2s',
                                  '&:hover': {
                                    opacity: 1,
                                  },
                                }}
                              >
                                {itemIsFavorite ? (
                                  <StarIcon sx={{ fontSize: '0.9rem', color: theme.palette.warning.main }} />
                                ) : (
                                  <StarBorderIcon sx={{ fontSize: '0.9rem', color: 'text.secondary' }} />
                                )}
                              </IconButton>
                            </Tooltip>
                          </ListItemSecondaryAction>
                        </ListItemButton>
                      </ListItem>
                      {/* Дочерние элементы */}
                      {hasChildren && (
                        <Collapse in={isItemExpanded} timeout="auto" unmountOnExit>
                          <Box sx={{ pl: 3 }}>
                            {item.children?.map((child) => {
                              const isChildSelected = location.pathname === child.path
                              return (
                                <ListItem key={child.path} disablePadding sx={{ mb: 0.5 }}>
                                  <ListItemButton
                                    selected={isChildSelected}
                                    onClick={() => {
                                      navigate(child.path)
                                      if (searchQuery) {
                                        setSearchQuery('')
                                      }
                                    }}
                                    sx={{
                                      borderRadius: 2,
                                      py: 1,
                                      px: 1.5,
                                      transition: 'all 0.3s cubic-bezier(0.4, 0, 0.2, 1)',
                                      '& .MuiListItemIcon-root': {
                                        minWidth: 36,
                                      },
                                      '&.Mui-selected': {
                                        background: `linear-gradient(135deg, ${alpha(theme.palette.primary.main, 0.12)} 0%, ${alpha(theme.palette.secondary.main, 0.06)} 100%)`,
                                        borderLeft: `3px solid ${theme.palette.primary.main}`,
                                      },
                                      '&:hover': {
                                        background: alpha(theme.palette.primary.main, 0.05),
                                        transform: 'translateX(2px)',
                                      },
                                    }}
                                  >
                                    <ListItemIcon
                                      sx={{
                                        color: isChildSelected ? theme.palette.primary.main : 'text.secondary',
                                        fontSize: '0.85rem',
                                      }}
                                    >
                                      {child.icon}
                                    </ListItemIcon>
                                    <ListItemText
                                      primary={child.label}
                                      primaryTypographyProps={{
                                        fontWeight: isChildSelected ? 600 : 400,
                                        fontSize: '0.85rem',
                                        color: isChildSelected ? 'primary.main' : 'inherit',
                                      }}
                                    />
                                  </ListItemButton>
                                </ListItem>
                              )
                            })}
                          </Box>
                        </Collapse>
                      )}
                    </Box>
                  )
                })}
              </Collapse>
            </Box>
          )
        })}
        {/* Админ панель - показываем только если не в режиме поиска и не в избранном */}
        {!searchQuery && user?.roles?.includes('Admin') && !favorites.includes('/admin') && (
          <>
            <Divider sx={{ my: 1, mx: 2, borderColor: alpha(theme.palette.divider, 0.1) }} />
            <ListItem disablePadding sx={{ mb: 0.5 }}>
              <ListItemButton
                selected={location.pathname === '/admin'}
                onClick={() => navigate('/admin')}
                sx={{
                  borderRadius: 2,
                  py: 1.25,
                  px: 1.5,
                  transition: 'all 0.3s cubic-bezier(0.4, 0, 0.2, 1)',
                  '& .MuiListItemIcon-root': {
                    minWidth: 40,
                  },
                  '&.Mui-selected': {
                    background: `linear-gradient(135deg, ${alpha(theme.palette.primary.main, 0.15)} 0%, ${alpha(theme.palette.secondary.main, 0.08)} 100%)`,
                    borderLeft: `4px solid ${theme.palette.primary.main}`,
                    '&:hover': {
                      background: `linear-gradient(135deg, ${alpha(theme.palette.primary.main, 0.2)} 0%, ${alpha(theme.palette.secondary.main, 0.12)} 100%)`,
                    },
                  },
                  '&:hover': {
                    background: alpha(theme.palette.primary.main, 0.06),
                    transform: 'translateX(4px)',
                  },
                }}
              >
                <ListItemIcon
                  sx={{
                    color: location.pathname === '/admin' ? theme.palette.primary.main : 'text.secondary',
                    transition: 'all 0.3s ease',
                  }}
                >
                  <AdminPanelSettingsIcon />
                </ListItemIcon>
                <ListItemText
                  primary="Администрирование"
                  primaryTypographyProps={{
                    fontWeight: location.pathname === '/admin' ? 700 : 500,
                    fontSize: '0.9rem',
                    color: location.pathname === '/admin' ? 'primary.main' : 'inherit',
                  }}
                />
                <ListItemSecondaryAction>
                  <Tooltip title={isFavorite('/admin') ? 'Удалить из избранного' : 'Добавить в избранное'}>
                    <IconButton
                      data-star-button
                      edge="end"
                      size="small"
                      onClick={(e) => handleToggleFavorite('/admin', 'Администрирование', e)}
                      sx={{ 
                        p: 0.5,
                        opacity: isFavorite('/admin') ? 1 : 0,
                        transition: 'opacity 0.2s',
                        '&:hover': {
                          opacity: 1,
                        },
                      }}
                    >
                      {isFavorite('/admin') ? (
                        <StarIcon sx={{ fontSize: '0.9rem', color: theme.palette.warning.main }} />
                      ) : (
                        <StarBorderIcon sx={{ fontSize: '0.9rem', color: 'text.secondary' }} />
                      )}
                    </IconButton>
                  </Tooltip>
                </ListItemSecondaryAction>
              </ListItemButton>
            </ListItem>
          </>
        )}
      </List>

      {/* Footer */}
      <Box
        sx={{
          p: 2,
          borderTop: `1px solid ${alpha(theme.palette.divider, 0.1)}`,
          background: alpha(theme.palette.background.paper, 0.5),
        }}
      >
        <Typography variant="caption" color="text.secondary" sx={{ fontSize: '0.7rem' }}>
          © {new Date().getFullYear()} RehabCenter
        </Typography>
      </Box>
    </Box>
  )

  return (
    <Box
      component="nav"
      sx={{ width: { sm: DRAWER_WIDTH }, flexShrink: { sm: 0 } }}
    >
      <Drawer
        variant="temporary"
        open={mobileOpen}
        onClose={handleDrawerToggle}
        ModalProps={{
          keepMounted: true,
        }}
        sx={{
          display: { xs: 'block', sm: 'none' },
          '& .MuiDrawer-paper': {
            boxSizing: 'border-box',
            width: collapsed ? DRAWER_WIDTH_COLLAPSED : DRAWER_WIDTH,
            transition: 'width 0.3s cubic-bezier(0.4, 0, 0.2, 1)',
          },
        }}
      >
        {drawer}
      </Drawer>
      <Drawer
        variant="permanent"
        sx={{
          display: { xs: 'none', sm: 'block' },
          '& .MuiDrawer-paper': {
            boxSizing: 'border-box',
            width: collapsed ? DRAWER_WIDTH_COLLAPSED : DRAWER_WIDTH,
            transition: 'width 0.3s cubic-bezier(0.4, 0, 0.2, 1)',
          },
        }}
        open
      >
        {drawer}
      </Drawer>
    </Box>
  )
}



