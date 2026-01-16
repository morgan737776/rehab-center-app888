import { Card, CardContent, Typography, Box, List, ListItem, ListItemText, Chip, Button, Avatar, Alert } from '@mui/material'
import { useNavigate } from 'react-router-dom'
import CalendarTodayIcon from '@mui/icons-material/CalendarToday'
import AccessTimeIcon from '@mui/icons-material/AccessTime'
import { format, parseISO, isToday, isTomorrow } from 'date-fns'
import { ru } from 'date-fns/locale'

interface Appointment {
  id: string
  patientName: string
  serviceName: string
  staffName: string
  scheduledDateTime: string
  status: string
}

interface UpcomingAppointmentsWidgetProps {
  appointments: Appointment[]
  maxItems?: number
}

export const UpcomingAppointmentsWidget = ({ appointments, maxItems = 5 }: UpcomingAppointmentsWidgetProps) => {
  const navigate = useNavigate()

  const getStatusColor = (status: string) => {
    switch (status.toLowerCase()) {
      case 'scheduled':
        return 'info'
      case 'inprogress':
        return 'warning'
      case 'completed':
        return 'success'
      case 'cancelled':
        return 'error'
      default:
        return 'default'
    }
  }

  const getStatusLabel = (status: string) => {
    const statusMap: Record<string, string> = {
      scheduled: 'Запланировано',
      inprogress: 'В процессе',
      completed: 'Завершено',
      cancelled: 'Отменено',
    }
    return statusMap[status.toLowerCase()] || status
  }

  const getDateLabel = (date: string) => {
    const parsedDate = parseISO(date)
    if (isToday(parsedDate)) return 'Сегодня'
    if (isTomorrow(parsedDate)) return 'Завтра'
    return format(parsedDate, 'dd.MM', { locale: ru })
  }

  const displayAppointments = appointments.slice(0, maxItems)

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
            Ближайшие назначения
          </Typography>
          <Chip 
            label={appointments.length} 
            color="primary" 
            size="small"
            sx={{ height: 22, fontSize: '0.75rem' }}
          />
        </Box>
        {displayAppointments.length === 0 ? (
          <Alert severity="info" sx={{ borderRadius: 1.5, py: 0.5 }}>
            Нет предстоящих назначений
          </Alert>
        ) : (
          <List sx={{ p: 0 }}>
            {displayAppointments.map((appointment) => {
              const parsedDate = parseISO(appointment.scheduledDateTime)
              return (
                <ListItem
                  key={appointment.id}
                  sx={{
                    borderLeft: '2px solid',
                    borderColor: 'primary.main',
                    mb: 0.75,
                    bgcolor: 'background.default',
                    borderRadius: 1.5,
                    cursor: 'pointer',
                    p: 1,
                    transition: 'all 0.2s ease',
                    '&:hover': { 
                      bgcolor: 'action.hover',
                      transform: 'translateX(2px)',
                    },
                  }}
                  onClick={() => navigate(`/schedule?id=${appointment.id}`)}
                >
                  <Avatar sx={{ bgcolor: 'primary.main', mr: 1.5, width: 32, height: 32, fontSize: '0.85rem' }}>
                    {appointment.patientName[0]}
                  </Avatar>
                  <ListItemText
                    primary={
                      <Box sx={{ display: 'flex', alignItems: 'center', gap: 0.75, mb: 0.25, flexWrap: 'wrap' }}>
                        <Typography variant="caption" sx={{ fontWeight: 600, fontSize: '0.8rem' }}>
                          {appointment.patientName}
                        </Typography>
                        <Chip
                          label={getStatusLabel(appointment.status)}
                          color={getStatusColor(appointment.status) as any}
                          size="small"
                          sx={{ height: 18, fontSize: '0.65rem', minHeight: 18 }}
                        />
                      </Box>
                    }
                    secondary={
                      <>
                        <Box component="span" sx={{ display: 'flex', alignItems: 'center', gap: 0.5, mb: 0.25 }}>
                          <CalendarTodayIcon sx={{ fontSize: '0.75rem' }} color="action" />
                          <Typography variant="caption" sx={{ fontSize: '0.7rem' }}>
                            {getDateLabel(appointment.scheduledDateTime)} - {format(parsedDate, 'HH:mm', { locale: ru })}
                          </Typography>
                        </Box>
                        <Typography variant="caption" color="text.secondary" sx={{ display: 'block', fontSize: '0.7rem' }}>
                          {appointment.serviceName} • {appointment.staffName}
                        </Typography>
                      </>
                    }
                    sx={{ m: 0 }}
                  />
                </ListItem>
              )
            })}
          </List>
        )}
        {appointments.length > maxItems && (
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
            onClick={() => navigate('/schedule')}
          >
            Показать все ({appointments.length})
          </Button>
        )}
      </CardContent>
    </Card>
  )
}

