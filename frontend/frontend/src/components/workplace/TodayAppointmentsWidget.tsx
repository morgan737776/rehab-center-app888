import React from 'react'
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
} from '@mui/material'
import { useQuery } from '@tanstack/react-query'
import { useNavigate } from 'react-router-dom'
import { format } from 'date-fns'
import { ru } from 'date-fns/locale'
import AccessTimeIcon from '@mui/icons-material/AccessTime'
import PersonIcon from '@mui/icons-material/Person'
import { appointmentsService } from '@/services/appointments.service'
import { useAuthStore } from '@/stores/authStore'

export const TodayAppointmentsWidget = () => {
  const navigate = useNavigate()
  const theme = useTheme()
  const { user } = useAuthStore()
  const today = new Date()
  today.setHours(0, 0, 0, 0)
  const tomorrow = new Date(today)
  tomorrow.setDate(tomorrow.getDate() + 1)

  // Проверяем, является ли пользователь администратором
  const isAdminUser = user?.roles?.some(role => 
    role.toLowerCase() === 'admin' || role.toLowerCase() === 'administrator'
  ) || false

  const { data: appointments = [], isLoading, error } = useQuery({
    queryKey: ['my-appointments-today', user?.staffId, isAdminUser],
    queryFn: async () => {
      // Получаем приемы на сегодня
      const allAppointments = await appointmentsService.getAll(today, tomorrow)
      
      // Если администратор - показываем все приемы, иначе фильтруем по staffId
      if (isAdminUser) {
        return allAppointments
      }
      
      // Фильтруем по staffId (используем String для сравнения GUID)
      console.log('TodayAppointmentsWidget - user?.staffId:', user?.staffId, typeof user?.staffId)
      console.log('TodayAppointmentsWidget - allAppointments:', allAppointments.length)
      if (allAppointments.length > 0) {
        console.log('TodayAppointmentsWidget - sample appointment staffId:', allAppointments[0]?.staffId, typeof allAppointments[0]?.staffId)
      }
      const filtered = allAppointments.filter((apt: any) => String(apt.staffId) === String(user?.staffId))
      console.log('TodayAppointmentsWidget - filtered:', filtered.length)
      return filtered
    },
    enabled: isAdminUser || !!user?.staffId,
  })

  const getStatusColor = (status: string) => {
    switch (status?.toLowerCase()) {
      case 'scheduled':
        return 'primary'
      case 'inprogress':
        return 'warning'
      case 'completed':
        return 'success'
      case 'cancelled':
        return 'default'
      default:
        return 'default'
    }
  }

  const getStatusLabel = (status: string) => {
    switch (status?.toLowerCase()) {
      case 'scheduled':
        return 'Ожидает'
      case 'inprogress':
        return 'Идет прием'
      case 'completed':
        return 'Завершен'
      case 'cancelled':
        return 'Отменен'
      default:
        return status
    }
  }

  const handleAppointmentClick = (appointment: any) => {
    if (appointment.patientId) {
      navigate(`/patients/${appointment.patientId}`)
    }
  }

  const handleStartAppointment = (appointment: any) => {
    // Можно открыть форму начала приема или перейти к карте пациента
    if (appointment.patientId) {
      navigate(`/patients/${appointment.patientId}`)
    }
  }

  return (
    <Paper
      elevation={2}
      sx={{
        p: 2.5,
        height: '100%',
        borderRadius: 2,
        background: `linear-gradient(135deg, ${alpha(theme.palette.primary.main, 0.05)} 0%, ${alpha(
          theme.palette.background.paper,
          1
        )} 100%)`,
      }}
    >
      <Stack direction="row" alignItems="center" spacing={1} sx={{ mb: 2 }}>
        <AccessTimeIcon color="primary" />
        <Typography variant="h6" fontWeight={700}>
          Мои приемы сегодня
        </Typography>
        <Chip
          label={appointments.length}
          size="small"
          color="primary"
          sx={{ ml: 'auto' }}
        />
      </Stack>

      {isLoading ? (
        <Box sx={{ display: 'flex', justifyContent: 'center', py: 4 }}>
          <CircularProgress />
        </Box>
      ) : error ? (
        <Alert severity="error">Ошибка загрузки приемов</Alert>
      ) : appointments.length === 0 ? (
        <Alert severity="info">
          {isAdminUser 
            ? 'На сегодня в системе нет запланированных приемов' 
            : 'На сегодня приемов не запланировано'}
        </Alert>
      ) : (
        <List sx={{ p: 0 }}>
          {appointments.map((appointment: any) => (
            <ListItem
              key={appointment.id}
              disablePadding
              sx={{
                mb: 1,
                borderRadius: 2,
                border: `1px solid ${alpha(theme.palette.divider, 0.1)}`,
                '&:hover': {
                  borderColor: theme.palette.primary.main,
                  backgroundColor: alpha(theme.palette.primary.main, 0.05),
                },
              }}
            >
              <ListItemButton
                onClick={() => handleAppointmentClick(appointment)}
                sx={{ borderRadius: 2 }}
              >
                <Box sx={{ flex: 1 }}>
                  <Stack direction="row" spacing={1} alignItems="center" sx={{ mb: 1 }}>
                    <Typography variant="body2" fontWeight={600} color="primary">
                      {appointment.scheduledDateTime && !isNaN(new Date(appointment.scheduledDateTime).getTime())
                        ? format(new Date(appointment.scheduledDateTime), 'HH:mm', { locale: ru })
                        : '--:--'}
                    </Typography>
                    <Chip
                      label={getStatusLabel(appointment.status)}
                      size="small"
                      color={getStatusColor(appointment.status)}
                      sx={{ height: 20, fontSize: '0.7rem' }}
                    />
                  </Stack>
                  <ListItemText
                    primary={
                      <Stack direction="row" spacing={1} alignItems="center">
                        <PersonIcon sx={{ fontSize: 16, color: 'text.secondary' }} />
                        <Typography variant="body1" fontWeight={500}>
                          {appointment.patientName || 'Пациент не указан'}
                        </Typography>
                      </Stack>
                    }
                    secondary={
                      <Typography variant="caption" color="text.secondary">
                        {appointment.serviceName || appointment.formType || 'Прием'}
                      </Typography>
                    }
                  />
                  {appointment.status?.toLowerCase() === 'scheduled' && (
                    <Box sx={{ mt: 1 }}>
                      <Chip
                        label="Начать прием"
                        size="small"
                        color="primary"
                        variant="outlined"
                        onClick={(e) => {
                          e.stopPropagation()
                          handleStartAppointment(appointment)
                        }}
                        sx={{ cursor: 'pointer' }}
                      />
                    </Box>
                  )}
                </Box>
              </ListItemButton>
            </ListItem>
          ))}
        </List>
      )}
    </Paper>
  )
}

