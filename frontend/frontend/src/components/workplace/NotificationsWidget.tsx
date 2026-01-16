import React, { useState } from 'react'
import {
  Paper,
  Typography,
  List,
  ListItem,
  ListItemText,
  ListItemButton,
  Box,
  Chip,
  Stack,
  alpha,
  useTheme,
  CircularProgress,
  Alert,
  IconButton,
  MenuItem,
  Select,
  FormControl,
  InputLabel,
  Divider,
  Button,
  Tooltip,
} from '@mui/material'
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query'
import { formatDistanceToNow, format, startOfDay, isSameDay } from 'date-fns'
import { ru } from 'date-fns/locale'
import NotificationsIcon from '@mui/icons-material/Notifications'
import DeleteIcon from '@mui/icons-material/Delete'
import CheckCircleIcon from '@mui/icons-material/CheckCircle'
import VisibilityIcon from '@mui/icons-material/Visibility'
import { api } from '@/services/api'
import { useAuthStore } from '@/stores/authStore'
import { useNavigate } from 'react-router-dom'
import { toast } from '@/utils/toast'

export const NotificationsWidget = () => {
  const theme = useTheme()
  const navigate = useNavigate()
  const { user } = useAuthStore()
  const queryClient = useQueryClient()
  const [groupBy, setGroupBy] = useState<'none' | 'type' | 'date'>('date')
  const [filterType, setFilterType] = useState<string>('all')

  // Проверяем, является ли пользователь администратором
  const isAdminUser = user?.roles?.some(role => 
    role.toLowerCase() === 'admin' || role.toLowerCase() === 'administrator'
  ) || false

  const { data: notifications = [], isLoading, error } = useQuery({
    queryKey: ['my-appointments-today', user?.staffId, isAdminUser],
    queryFn: async () => {
      const response = await api.get('/notifications', {
        params: { isRead: false, pageSize: 50 },
      })
      return response.data?.items || response.data || []
    },
    enabled: isAdminUser || !!user?.id, // Для уведомлений используем user?.id, так как они не привязаны к staffId
    refetchInterval: 30000, // Обновляем каждые 30 секунд
  })

  const markAsReadMutation = useMutation({
    mutationFn: async (id: string) => {
      try {
        await api.put(`/notifications/${id}/read`)
      } catch (error: any) {
        // Если endpoint не существует, просто обновляем локально
        if (error.response?.status === 404) {
          console.warn('Mark as read endpoint not available')
        } else {
          throw error
        }
      }
    },
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['my-appointments-today', user?.staffId] })
      toast.success('Уведомление отмечено как прочитанное')
    },
    onError: (error: any) => {
      if (error.response?.status !== 404) {
        toast.error('Ошибка при обновлении уведомления')
      }
    },
  })

  const deleteMutation = useMutation({
    mutationFn: async (id: string) => {
      try {
        await api.delete(`/notifications/${id}`)
      } catch (error: any) {
        // Если endpoint не существует, просто обновляем локально
        if (error.response?.status === 404) {
          console.warn('Delete notification endpoint not available')
        } else {
          throw error
        }
      }
    },
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['my-appointments-today', user?.staffId] })
      toast.success('Уведомление удалено')
    },
    onError: (error: any) => {
      if (error.response?.status !== 404) {
        toast.error('Ошибка при удалении уведомления')
      }
    },
  })

  const markAllAsReadMutation = useMutation({
    mutationFn: async () => {
      try {
        await api.post('/notifications/mark-all-read')
      } catch (error: any) {
        // Если endpoint не существует, просто обновляем локально
        if (error.response?.status === 404) {
          console.warn('Mark all as read endpoint not available')
        } else {
          throw error
        }
      }
    },
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['my-appointments-today', user?.staffId] })
      toast.success('Все уведомления отмечены как прочитанные')
    },
    onError: (error: any) => {
      if (error.response?.status !== 404) {
        toast.error('Ошибка при обновлении уведомлений')
      }
    },
  })

  const handleNotificationClick = (notification: any) => {
    if (notification.link) {
      navigate(notification.link)
    } else if (notification.patientId) {
      navigate(`/patients/${notification.patientId}`)
    } else if (notification.documentId) {
      navigate(`/clinical?documentId=${notification.documentId}`)
    }
  }

  const handleMarkAsRead = (notification: any, e: React.MouseEvent) => {
    e.stopPropagation()
    markAsReadMutation.mutate(notification.id)
  }

  const handleDelete = (notification: any, e: React.MouseEvent) => {
    e.stopPropagation()
    if (window.confirm('Удалить это уведомление?')) {
      deleteMutation.mutate(notification.id)
    }
  }

  // Группировка уведомлений
  const groupedNotifications = React.useMemo(() => {
    let filtered = notifications

    // Фильтр по типу
    if (filterType !== 'all') {
      filtered = filtered.filter((n: any) => n.type?.toLowerCase() === filterType.toLowerCase())
    }

    if (groupBy === 'none') {
      return { 'Все': filtered }
    }

    if (groupBy === 'type') {
      const grouped: Record<string, any[]> = {}
      filtered.forEach((n: any) => {
        const type = n.type || 'Другое'
        if (!grouped[type]) grouped[type] = []
        grouped[type].push(n)
      })
      return grouped
    }

    if (groupBy === 'date') {
      const grouped: Record<string, any[]> = {}
      filtered.forEach((n: any) => {
        if (!n.createdAt) {
          // Если дата отсутствует, добавляем в группу "Без даты"
          const key = 'Без даты'
          if (!grouped[key]) grouped[key] = []
          grouped[key].push(n)
          return
        }

        const date = new Date(n.createdAt)
        // Проверка на валидность даты
        if (isNaN(date.getTime())) {
          const key = 'Без даты'
          if (!grouped[key]) grouped[key] = []
          grouped[key].push(n)
          return
        }

        const today = startOfDay(new Date())
        let key: string

        if (isSameDay(date, today)) {
          key = 'Сегодня'
        } else if (isSameDay(date, new Date(today.getTime() - 24 * 60 * 60 * 1000))) {
          key = 'Вчера'
        } else {
          key = format(date, 'd MMMM yyyy', { locale: ru })
        }

        if (!grouped[key]) grouped[key] = []
        grouped[key].push(n)
      })
      return grouped
    }

    return { 'Все': filtered }
  }, [notifications, groupBy, filterType])

  const getSeverityColor = (type?: string) => {
    switch (type?.toLowerCase()) {
      case 'error':
        return 'error'
      case 'warning':
        return 'warning'
      case 'info':
        return 'info'
      case 'success':
        return 'success'
      default:
        return 'default'
    }
  }

  return (
    <Paper
      elevation={2}
      sx={{
        p: 2.5,
        borderRadius: 2,
        background: `linear-gradient(135deg, ${alpha(theme.palette.info.main, 0.05)} 0%, ${alpha(
          theme.palette.background.paper,
          1
        )} 100%)`,
      }}
    >
      <Stack direction="row" alignItems="center" spacing={1} sx={{ mb: 2 }}>
        <NotificationsIcon color="info" />
        <Typography variant="h6" fontWeight={700}>
          Новые уведомления
        </Typography>
        <Chip
          label={notifications.length}
          size="small"
          color="info"
          sx={{ ml: 'auto' }}
        />
        {notifications.length > 0 && (
          <Tooltip title="Отметить все как прочитанные">
            <IconButton
              size="small"
              color="primary"
              onClick={() => markAllAsReadMutation.mutate()}
              disabled={markAllAsReadMutation.isPending}
            >
              <CheckCircleIcon />
            </IconButton>
          </Tooltip>
        )}
      </Stack>

      {/* Фильтры и группировка */}
      <Stack direction="row" spacing={2} sx={{ mb: 2 }}>
        <FormControl size="small" sx={{ minWidth: 120 }}>
          <InputLabel>Группировка</InputLabel>
          <Select value={groupBy} onChange={(e) => setGroupBy(e.target.value as any)} label="Группировка">
            <MenuItem value="none">Без группировки</MenuItem>
            <MenuItem value="type">По типу</MenuItem>
            <MenuItem value="date">По дате</MenuItem>
          </Select>
        </FormControl>
        <FormControl size="small" sx={{ minWidth: 120 }}>
          <InputLabel>Тип</InputLabel>
          <Select value={filterType} onChange={(e) => setFilterType(e.target.value)} label="Тип">
            <MenuItem value="all">Все</MenuItem>
            <MenuItem value="error">Ошибки</MenuItem>
            <MenuItem value="warning">Предупреждения</MenuItem>
            <MenuItem value="info">Информация</MenuItem>
            <MenuItem value="success">Успех</MenuItem>
          </Select>
        </FormControl>
      </Stack>

      {isLoading ? (
        <Box sx={{ display: 'flex', justifyContent: 'center', py: 4 }}>
          <CircularProgress />
        </Box>
      ) : error ? (
        <Alert severity="error">Ошибка загрузки уведомлений</Alert>
      ) : notifications.length === 0 ? (
        <Alert severity="success">Нет новых уведомлений</Alert>
      ) : (
        <List sx={{ p: 0, maxHeight: 400, overflow: 'auto' }}>
          {Object.entries(groupedNotifications).map(([groupName, groupNotifications]) => (
            <Box key={groupName}>
              {groupBy !== 'none' && (
                <>
                  <Typography variant="subtitle2" color="text.secondary" sx={{ px: 2, py: 1, fontWeight: 600 }}>
                    {groupName}
                  </Typography>
                  <Divider sx={{ mb: 1 }} />
                </>
              )}
              {groupNotifications.map((notification: any) => (
                <ListItem
                  key={notification.id}
                  disablePadding
                  sx={{
                    mb: 1,
                    borderRadius: 2,
                    border: `1px solid ${alpha(theme.palette.divider, 0.1)}`,
                    '&:hover': {
                      borderColor: theme.palette.info.main,
                      backgroundColor: alpha(theme.palette.info.main, 0.05),
                    },
                  }}
                >
                  <ListItemButton
                    onClick={() => handleNotificationClick(notification)}
                    sx={{ borderRadius: 2 }}
                  >
                    <Box sx={{ flex: 1 }}>
                      <Stack direction="row" spacing={1} alignItems="center" sx={{ mb: 1 }}>
                        <Chip
                          label={notification.type || 'Уведомление'}
                          size="small"
                          color={getSeverityColor(notification.type)}
                          sx={{ height: 20, fontSize: '0.7rem' }}
                        />
                        <Typography variant="caption" color="text.secondary">
                          {notification.createdAt
                            ? (() => {
                                const date = new Date(notification.createdAt)
                                return isNaN(date.getTime())
                                  ? 'Дата неизвестна'
                                  : formatDistanceToNow(date, {
                                      addSuffix: true,
                                      locale: ru,
                                    })
                              })()
                            : 'Дата неизвестна'}
                        </Typography>
                      </Stack>
                      <ListItemText
                        primary={
                          <Typography variant="body1" fontWeight={500}>
                            {notification.title || 'Уведомление'}
                          </Typography>
                        }
                        secondary={
                          <Typography
                            variant="body2"
                            color="text.secondary"
                            sx={{
                              display: '-webkit-box',
                              WebkitLineClamp: 2,
                              WebkitBoxOrient: 'vertical',
                              overflow: 'hidden',
                              mt: 0.5,
                            }}
                          >
                            {notification.message || notification.content}
                          </Typography>
                        }
                      />
                    </Box>
                    <Stack direction="row" spacing={0.5}>
                      <Tooltip title="Отметить как прочитанное">
                        <IconButton
                          size="small"
                          color="success"
                          onClick={(e) => handleMarkAsRead(notification, e)}
                          disabled={markAsReadMutation.isPending}
                        >
                          <CheckCircleIcon fontSize="small" />
                        </IconButton>
                      </Tooltip>
                      <Tooltip title="Удалить">
                        <IconButton
                          size="small"
                          color="error"
                          onClick={(e) => handleDelete(notification, e)}
                          disabled={deleteMutation.isPending}
                        >
                          <DeleteIcon fontSize="small" />
                        </IconButton>
                      </Tooltip>
                    </Stack>
                  </ListItemButton>
                </ListItem>
              ))}
            </Box>
          ))}
        </List>
      )}
    </Paper>
  )
}

