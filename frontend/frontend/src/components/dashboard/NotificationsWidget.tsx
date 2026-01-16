import { Card, CardContent, Typography, Box, List, ListItem, ListItemIcon, ListItemText, Chip, Button, Alert } from '@mui/material'
import { useNavigate } from 'react-router-dom'
import WarningIcon from '@mui/icons-material/Warning'
import InfoIcon from '@mui/icons-material/Info'
import CheckCircleIcon from '@mui/icons-material/CheckCircle'
import EventIcon from '@mui/icons-material/Event'
import NotificationImportantIcon from '@mui/icons-material/NotificationImportant'
import { format, parseISO, differenceInDays, isToday, isTomorrow } from 'date-fns'
import { ru } from 'date-fns/locale'

interface Notification {
  id: string
  type: 'warning' | 'info' | 'success' | 'error'
  title: string
  message: string
  date?: string
  action?: {
    label: string
    path: string
  }
}

interface NotificationsWidgetProps {
  notifications: Notification[]
  maxItems?: number
}

export const NotificationsWidget = ({ notifications, maxItems = 5 }: NotificationsWidgetProps) => {
  const navigate = useNavigate()

  const getIcon = (type: string) => {
    switch (type) {
      case 'warning':
        return <WarningIcon color="warning" />
      case 'error':
        return <NotificationImportantIcon color="error" />
      case 'success':
        return <CheckCircleIcon color="success" />
      default:
        return <InfoIcon color="info" />
    }
  }

  const getDateLabel = (date?: string) => {
    if (!date) return null
    const parsedDate = parseISO(date)
    if (isToday(parsedDate)) return 'Сегодня'
    if (isTomorrow(parsedDate)) return 'Завтра'
    const daysUntil = differenceInDays(parsedDate, new Date())
    if (daysUntil >= 0 && daysUntil <= 7) {
      return format(parsedDate, 'dd.MM', { locale: ru })
    }
    return format(parsedDate, 'dd.MM.yyyy', { locale: ru })
  }

  const displayNotifications = notifications.slice(0, maxItems)

  if (notifications.length === 0) {
    return (
      <Card
        sx={{
          borderRadius: 2,
          boxShadow: '0 2px 8px rgba(0,0,0,0.06)',
          border: '1px solid',
          borderColor: 'divider',
        }}
      >
        <CardContent sx={{ p: 1.5, '&:last-child': { pb: 1.5 } }}>
          <Typography variant="subtitle1" gutterBottom sx={{ fontWeight: 700, mb: 1.5, fontSize: '0.95rem' }}>
            Уведомления
          </Typography>
          <Alert severity="info" sx={{ borderRadius: 1.5, py: 0.5 }}>
            Нет новых уведомлений
          </Alert>
        </CardContent>
      </Card>
    )
  }

  return (
    <Card
      sx={{
        borderRadius: 2,
        boxShadow: '0 2px 8px rgba(0,0,0,0.06)',
        border: '1px solid',
        borderColor: 'divider',
      }}
    >
      <CardContent sx={{ p: 1.5, '&:last-child': { pb: 1.5 } }}>
        <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', mb: 1.5 }}>
          <Typography variant="subtitle1" sx={{ fontWeight: 700, fontSize: '0.95rem' }}>
            Уведомления
          </Typography>
          <Chip
            label={notifications.length}
            color="primary"
            size="small"
            sx={{
              fontWeight: 700,
              borderRadius: 1.5,
              height: 22,
              fontSize: '0.75rem',
            }}
          />
        </Box>
        <List sx={{ p: 0 }}>
          {displayNotifications.map((notification) => (
            <ListItem
              key={notification.id}
              sx={{
                borderLeft: `3px solid`,
                borderColor: `${notification.type}.main`,
                mb: 1,
                bgcolor: 'background.default',
                borderRadius: 1.5,
                p: 1,
                transition: 'all 0.2s ease',
                '&:hover': {
                  bgcolor: 'action.hover',
                  transform: 'translateX(2px)',
                  boxShadow: '0 1px 4px rgba(0,0,0,0.08)',
                },
              }}
            >
              <ListItemIcon sx={{ minWidth: 32 }}>
                <Box sx={{ fontSize: '1.1rem' }}>{getIcon(notification.type)}</Box>
              </ListItemIcon>
              <ListItemText
                primary={
                  <Box sx={{ display: 'flex', alignItems: 'center', gap: 0.75, mb: 0.25 }}>
                    <Typography variant="caption" sx={{ fontWeight: 600, fontSize: '0.8rem' }}>
                      {notification.title}
                    </Typography>
                    {notification.date && (
                      <Chip
                        label={getDateLabel(notification.date)}
                        size="small"
                        variant="outlined"
                        sx={{ fontSize: '0.65rem', height: 18, minHeight: 18 }}
                      />
                    )}
                  </Box>
                }
                secondary={
                  <Typography variant="caption" color="text.secondary" sx={{ fontSize: '0.75rem', lineHeight: 1.3 }}>
                    {notification.message}
                  </Typography>
                }
                sx={{ m: 0 }}
              />
              {notification.action && (
                <Button
                  size="small"
                  onClick={() => navigate(notification.action!.path)}
                  sx={{
                    ml: 0.5,
                    borderRadius: 1,
                    textTransform: 'none',
                    fontWeight: 600,
                    fontSize: '0.7rem',
                    minWidth: 'auto',
                    px: 1,
                    py: 0.25,
                  }}
                >
                  {notification.action.label}
                </Button>
              )}
            </ListItem>
          ))}
        </List>
        {notifications.length > maxItems && (
          <Button
            fullWidth
            size="small"
            sx={{
              mt: 1.5,
              borderRadius: 1.5,
              textTransform: 'none',
              fontWeight: 600,
              fontSize: '0.85rem',
            }}
            onClick={() => navigate('/notifications')}
          >
            Показать все ({notifications.length})
          </Button>
        )}
      </CardContent>
    </Card>
  )
}