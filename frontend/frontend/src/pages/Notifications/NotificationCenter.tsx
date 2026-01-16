import { useState, useMemo } from 'react'
import {
  Box,
  Typography,
  Card,
  CardContent,
  List,
  ListItem,
  ListItemIcon,
  ListItemText,
  IconButton,
  Chip,
  Button,
  Tabs,
  Tab,
  TextField,
  InputAdornment,
  MenuItem,
  Select,
  FormControl,
  InputLabel,
  Paper,
  Divider,
  Tooltip,
  Stack,
} from '@mui/material'
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query'
import { api } from '@/services/api'
import { LoadingSpinner } from '@/components/common/LoadingSpinner'
import NotificationsNoneIcon from '@mui/icons-material/NotificationsNone'
import CheckCircleIcon from '@mui/icons-material/CheckCircle'
import DeleteIcon from '@mui/icons-material/Delete'
import InfoIcon from '@mui/icons-material/Info'
import WarningIcon from '@mui/icons-material/Warning'
import ErrorIcon from '@mui/icons-material/Error'
import SearchIcon from '@mui/icons-material/Search'
import FilterListIcon from '@mui/icons-material/FilterList'
import { format, formatDistanceToNow, parseISO } from 'date-fns'
import { ru } from 'date-fns/locale'
import { useSignalR } from '@/hooks/useSignalR'

interface Notification {
  id: string
  title: string
  message: string
  type: string
  isRead: boolean
  createdAt: string
}

const getNotificationIcon = (type: string) => {
  switch (type?.toLowerCase()) {
    case 'error':
      return <ErrorIcon color="error" />
    case 'warning':
      return <WarningIcon color="warning" />
    case 'info':
      return <InfoIcon color="info" />
    default:
      return <InfoIcon />
  }
}

const getNotificationColor = (type: string) => {
  switch (type?.toLowerCase()) {
    case 'error':
      return 'error'
    case 'warning':
      return 'warning'
    case 'info':
      return 'info'
    default:
      return 'default'
  }
}

export const NotificationCenter = () => {
  const queryClient = useQueryClient()
  const [filterTab, setFilterTab] = useState(0) // 0: Все, 1: Непрочитанные, 2: Прочитанные
  const [searchQuery, setSearchQuery] = useState('')
  const [typeFilter, setTypeFilter] = useState<string>('all')
  const { notificationConnection } = useSignalR()

  const { data: notifications = [], isLoading } = useQuery<Notification[]>({
    queryKey: ['notifications'],
    queryFn: async () => {
      try {
        const response = await api.get('/notifications')
        return response.data || []
      } catch {
        return []
      }
    },
    refetchInterval: 30000, // Poll every 30 seconds
  })

  // Подписываемся на SignalR уведомления
  useMemo(() => {
    if (notificationConnection) {
      const handleNotification = (notification: Notification) => {
        queryClient.setQueryData<Notification[]>(['notifications'], (old = []) => {
          if (!old.find(n => n.id === notification.id)) {
            return [notification, ...old]
          }
          return old
        })
      }

      notificationConnection.on('ReceiveNotification', handleNotification)
      notificationConnection.on('NotificationCreated', handleNotification)

      return () => {
        notificationConnection.off('ReceiveNotification', handleNotification)
        notificationConnection.off('NotificationCreated', handleNotification)
      }
    }
  }, [notificationConnection, queryClient])

  const markAsReadMutation = useMutation({
    mutationFn: async (id: string) => {
      await api.post(`/notifications/${id}/mark-read`)
    },
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['notifications'] })
    },
  })

  const markAllAsReadMutation = useMutation({
    mutationFn: async () => {
      await api.post('/notifications/mark-all-read')
    },
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['notifications'] })
    },
  })

  const deleteMutation = useMutation({
    mutationFn: async (id: string) => {
      await api.delete(`/notifications/${id}`)
    },
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['notifications'] })
    },
  })

  // Фильтрация уведомлений
  const filteredNotifications = useMemo(() => {
    let filtered = [...notifications]

    // Фильтр по статусу прочитанности
    if (filterTab === 1) {
      filtered = filtered.filter(n => !n.isRead)
    } else if (filterTab === 2) {
      filtered = filtered.filter(n => n.isRead)
    }

    // Фильтр по типу
    if (typeFilter !== 'all') {
      filtered = filtered.filter(n => n.type?.toLowerCase() === typeFilter.toLowerCase())
    }

    // Поиск
    if (searchQuery) {
      const query = searchQuery.toLowerCase()
      filtered = filtered.filter(
        n =>
          n.title?.toLowerCase().includes(query) ||
          n.message?.toLowerCase().includes(query)
      )
    }

    return filtered
  }, [notifications, filterTab, typeFilter, searchQuery])

  const unreadCount = notifications.filter(n => !n.isRead).length

  const handleMarkAsRead = async (id: string) => {
    await markAsReadMutation.mutateAsync(id)
  }

  const handleMarkAllAsRead = async () => {
    await markAllAsReadMutation.mutateAsync()
  }

  const handleDelete = async (id: string) => {
    if (window.confirm('Вы уверены, что хотите удалить это уведомление?')) {
      await deleteMutation.mutateAsync(id)
    }
  }

  if (isLoading) {
    return <LoadingSpinner />
  }

  return (
    <Box>
      <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', mb: 3 }}>
        <Typography variant="h4">Центр уведомлений</Typography>
        <Stack direction="row" spacing={2}>
          {unreadCount > 0 && (
            <Button
              variant="outlined"
              startIcon={<CheckCircleIcon />}
              onClick={handleMarkAllAsRead}
              disabled={markAllAsReadMutation.isPending}
            >
              Прочитать все ({unreadCount})
            </Button>
          )}
          <Chip
            label={`Всего: ${notifications.length}`}
            color="primary"
            variant="outlined"
          />
        </Stack>
      </Box>

      <Paper sx={{ mb: 3 }}>
        <Box sx={{ p: 2 }}>
          <Stack direction="row" spacing={2} sx={{ mb: 2 }}>
            <TextField
              fullWidth
              placeholder="Поиск уведомлений..."
              value={searchQuery}
              onChange={(e) => setSearchQuery(e.target.value)}
              InputProps={{
                startAdornment: (
                  <InputAdornment position="start">
                    <SearchIcon />
                  </InputAdornment>
                ),
              }}
            />
            <FormControl sx={{ minWidth: 200 }}>
              <InputLabel>Тип</InputLabel>
              <Select
                value={typeFilter}
                label="Тип"
                onChange={(e) => setTypeFilter(e.target.value)}
                startAdornment={<FilterListIcon sx={{ mr: 1 }} />}
              >
                <MenuItem value="all">Все типы</MenuItem>
                <MenuItem value="info">Информация</MenuItem>
                <MenuItem value="warning">Предупреждение</MenuItem>
                <MenuItem value="error">Ошибка</MenuItem>
              </Select>
            </FormControl>
          </Stack>

          <Tabs value={filterTab} onChange={(_, v) => setFilterTab(v)}>
            <Tab label={`Все (${notifications.length})`} />
            <Tab label={`Непрочитанные (${unreadCount})`} />
            <Tab label={`Прочитанные (${notifications.length - unreadCount})`} />
          </Tabs>
        </Box>
      </Paper>

      <Card>
        <CardContent sx={{ p: 0 }}>
          {filteredNotifications.length === 0 ? (
            <Box sx={{ textAlign: 'center', py: 8 }}>
              <NotificationsNoneIcon sx={{ fontSize: 64, color: 'text.secondary', mb: 2 }} />
              <Typography variant="h6" color="text.secondary" gutterBottom>
                {searchQuery || typeFilter !== 'all' || filterTab > 0
                  ? 'Уведомления не найдены'
                  : 'Нет уведомлений'}
              </Typography>
              <Typography variant="body2" color="text.secondary">
                {searchQuery || typeFilter !== 'all' || filterTab > 0
                  ? 'Попробуйте изменить фильтры поиска'
                  : 'Когда появятся новые уведомления, они будут отображены здесь'}
              </Typography>
            </Box>
          ) : (
            <List sx={{ p: 0 }}>
              {filteredNotifications.map((notification, index) => (
                <Box key={notification.id}>
                  <ListItem
                    sx={{
                      bgcolor: notification.isRead ? 'transparent' : 'action.selected',
                      borderLeft: `4px solid`,
                      borderColor: `${getNotificationColor(notification.type)}.main`,
                      '&:hover': { bgcolor: 'action.hover' },
                    }}
                  >
                    <ListItemIcon>{getNotificationIcon(notification.type)}</ListItemIcon>
                    <ListItemText
                      primary={
                        <Box sx={{ display: 'flex', alignItems: 'center', gap: 1, mb: 0.5 }} component="div">
                          <Typography
                            variant="subtitle1"
                            component="span"
                            fontWeight={notification.isRead ? 'normal' : 'bold'}
                            sx={{ flex: 1 }}
                          >
                            {notification.title}
                          </Typography>
                          {!notification.isRead && (
                            <Chip
                              label="Новое"
                              size="small"
                              color="primary"
                              sx={{ height: 20, fontSize: '0.65rem' }}
                            />
                          )}
                          <Chip
                            label={notification.type}
                            size="small"
                            color={getNotificationColor(notification.type) as any}
                            variant="outlined"
                            sx={{ height: 20, fontSize: '0.65rem' }}
                          />
                        </Box>
                      }
                      secondary={
                        <Box component="div">
                          <Typography variant="body2" component="div" color="text.secondary" sx={{ mb: 0.5 }}>
                            {notification.message}
                          </Typography>
                          <Typography variant="caption" component="span" color="text.secondary">
                            {format(parseISO(notification.createdAt), 'dd.MM.yyyy HH:mm', {
                              locale: ru,
                            })}{' '}
                            ({formatDistanceToNow(parseISO(notification.createdAt), {
                              addSuffix: true,
                              locale: ru,
                            })})
                          </Typography>
                        </Box>
                      }
                    />
                    <Stack direction="row" spacing={1}>
                      {!notification.isRead && (
                        <Tooltip title="Отметить как прочитанное">
                          <IconButton
                            size="small"
                            onClick={() => handleMarkAsRead(notification.id)}
                            disabled={markAsReadMutation.isPending}
                          >
                            <CheckCircleIcon fontSize="small" />
                          </IconButton>
                        </Tooltip>
                      )}
                      <Tooltip title="Удалить">
                        <IconButton
                          size="small"
                          onClick={() => handleDelete(notification.id)}
                          disabled={deleteMutation.isPending}
                          color="error"
                        >
                          <DeleteIcon fontSize="small" />
                        </IconButton>
                      </Tooltip>
                    </Stack>
                  </ListItem>
                  {index < filteredNotifications.length - 1 && <Divider />}
                </Box>
              ))}
            </List>
          )}
        </CardContent>
      </Card>
    </Box>
  )
}

export default NotificationCenter

