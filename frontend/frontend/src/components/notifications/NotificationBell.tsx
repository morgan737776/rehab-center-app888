import { useState, useEffect } from 'react'
import { useNavigate } from 'react-router-dom'
import {
  IconButton,
  Badge,
  Menu,
  MenuItem,
  Typography,
  Box,
  Divider,
  ListItemIcon,
  ListItemText,
  IconButton as MuiIconButton,
  Tooltip,
  Chip,
  Button,
} from '@mui/material'
import NotificationsIcon from '@mui/icons-material/Notifications'
import NotificationsNoneIcon from '@mui/icons-material/NotificationsNone'
import CheckCircleIcon from '@mui/icons-material/CheckCircle'
import DeleteIcon from '@mui/icons-material/Delete'
import InfoIcon from '@mui/icons-material/Info'
import WarningIcon from '@mui/icons-material/Warning'
import ErrorIcon from '@mui/icons-material/Error'
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query'
import { api } from '@/services/api'
import { useSignalR } from '@/hooks/useSignalR'
import { formatDistanceToNow } from 'date-fns'
import { ru } from 'date-fns/locale'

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
      return <ErrorIcon fontSize="small" color="error" />
    case 'warning':
      return <WarningIcon fontSize="small" color="warning" />
    case 'info':
      return <InfoIcon fontSize="small" color="info" />
    default:
      return <NotificationsIcon fontSize="small" />
  }
}

export const NotificationBell = () => {
  const navigate = useNavigate()
  const queryClient = useQueryClient()
  const [anchorEl, setAnchorEl] = useState<null | HTMLElement>(null)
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
    refetchInterval: 60000, // Poll every 60 seconds
  })

  // Подписываемся на SignalR уведомления
  useEffect(() => {
    if (notificationConnection) {
      const handleNotification = (notification: Notification) => {
        queryClient.setQueryData<Notification[]>(['notifications'], (old = []) => {
          // Добавляем новое уведомление в начало, избегая дубликатов
          const generatedId = notification.id || `${Date.now()}-${Math.random().toString(36).slice(2)}`
          if (!old.find(n => n.id === (notification.id || generatedId))) {
            // Убеждаемся, что есть стабильный id и корректный createdAt
            const normalizedNotification: Notification = {
              id: generatedId,
              title: notification.title,
              message: notification.message,
              type: notification.type,
              isRead: Boolean(notification.isRead),
              createdAt: notification.createdAt || new Date().toISOString(),
            }
            return [normalizedNotification, ...old]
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

  const unreadCount = notifications.filter((n) => !n.isRead).length

  const handleOpen = (event: React.MouseEvent<HTMLElement>) => {
    setAnchorEl(event.currentTarget)
  }

  const handleClose = () => {
    setAnchorEl(null)
  }

  const handleNotificationClick = async (notification: Notification) => {
    if (!notification.isRead) {
      await markAsReadMutation.mutateAsync(notification.id)
    }
    handleClose()
    // Можно добавить навигацию на основе типа уведомления
  }

  const handleMarkAllRead = async (e: React.MouseEvent) => {
    e.stopPropagation()
    await markAllAsReadMutation.mutateAsync()
  }

  const handleDelete = async (e: React.MouseEvent, id: string) => {
    e.stopPropagation()
    await deleteMutation.mutateAsync(id)
  }

  const displayedNotifications = notifications.slice(0, 5)

  return (
    <>
      <IconButton color="inherit" onClick={handleOpen}>
        <Badge badgeContent={unreadCount} color="error" max={99}>
          {unreadCount > 0 ? <NotificationsIcon /> : <NotificationsNoneIcon />}
        </Badge>
      </IconButton>

      <Menu
        anchorEl={anchorEl}
        open={Boolean(anchorEl)}
        onClose={handleClose}
        anchorOrigin={{ vertical: 'bottom', horizontal: 'right' }}
        transformOrigin={{ vertical: 'top', horizontal: 'right' }}
        PaperProps={{
          sx: { width: 380, maxHeight: 500 },
        }}
      >
        <Box sx={{ px: 2, py: 1.5, display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
          <Typography variant="subtitle1" fontWeight="bold">
            Уведомления
          </Typography>
          {unreadCount > 0 && (
            <Button
              size="small"
              onClick={handleMarkAllRead}
              disabled={markAllAsReadMutation.isPending}
              startIcon={<CheckCircleIcon />}
            >
              Прочитать все
            </Button>
          )}
        </Box>
        <Divider />

        {isLoading ? (
          <MenuItem disabled>
            <Typography variant="body2" color="text.secondary">
              Загрузка...
            </Typography>
          </MenuItem>
        ) : displayedNotifications.length === 0 ? (
          <MenuItem disabled>
            <Box sx={{ textAlign: 'center', py: 2, width: '100%' }}>
              <NotificationsNoneIcon sx={{ fontSize: 48, color: 'text.secondary', mb: 1 }} />
              <Typography variant="body2" color="text.secondary">
                Нет уведомлений
              </Typography>
            </Box>
          </MenuItem>
        ) : (
          <>
            {displayedNotifications.map((notification) => (
              <MenuItem
                key={`${notification.id || 'noid'}-${notification.createdAt}`}
                onClick={() => handleNotificationClick(notification)}
                sx={{
                  bgcolor: notification.isRead ? 'transparent' : 'action.selected',
                  '&:hover': { bgcolor: 'action.hover' },
                }}
              >
                <ListItemIcon>{getNotificationIcon(notification.type)}</ListItemIcon>
                <ListItemText
                  primary={
                    <Box sx={{ display: 'flex', alignItems: 'center', gap: 1 }}>
                      <Typography
                        variant="body2"
                        fontWeight={notification.isRead ? 'normal' : 'bold'}
                        sx={{ flex: 1 }}>
                        {notification.title}
                      </Typography>
                      {!notification.isRead && (
                        <Chip label="Новое" size="small" color="primary" sx={{ height: 20, fontSize: '0.65rem' }} />
                      )}
                    </Box>
                  }
                  secondary={
                    <Box component="div">
                      <Typography variant="caption" component="span" color="text.secondary" sx={{ display: 'block' }}>
                        {notification.message}
                      </Typography>
                      <Typography variant="caption" component="span" color="text.secondary" sx={{ fontSize: '0.7rem', display: 'block' }}>
                        {(() => {
                          try {
                            if (!notification.createdAt) return 'только что'
                            const date = new Date(notification.createdAt)
                            if (isNaN(date.getTime())) return 'только что'
                            return formatDistanceToNow(date, { addSuffix: true, locale: ru })
                          } catch (error) {
                            return 'только что'
                          }
                        })()}
                      </Typography>
                    </Box>
                  }
                />
                <Tooltip title="Удалить">
                  <MuiIconButton
                    size="small"
                    edge="end"
                    onClick={(e) => handleDelete(e, notification.id)}
                    sx={{ ml: 1 }}
                  >
                    <DeleteIcon fontSize="small" />
                  </MuiIconButton>
                </Tooltip>
              </MenuItem>
            ))}
            {notifications.length > 5 && (
              <>
                <Divider />
                <MenuItem
                  onClick={() => {
                    handleClose()
                    navigate('/notifications')
                  }}
                  sx={{ justifyContent: 'center' }}
                >
                  <Typography variant="body2" color="primary" fontWeight="medium">
                    Показать все уведомления ({notifications.length})
                  </Typography>
                </MenuItem>
              </>
            )}
          </>
        )}
      </Menu>
    </>
  )
}


