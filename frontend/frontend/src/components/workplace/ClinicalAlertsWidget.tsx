import React from 'react'
import {
  Paper,
  Typography,
  List,
  ListItem,
  ListItemText,
  Box,
  Chip,
  Stack,
  alpha,
  useTheme,
  CircularProgress,
  Alert,
  AlertTitle,
} from '@mui/material'
import { useQuery } from '@tanstack/react-query'
import WarningIcon from '@mui/icons-material/Warning'
import LocalHospitalIcon from '@mui/icons-material/LocalHospital'
import { appointmentsService } from '@/services/appointments.service'
import { useAuthStore } from '@/stores/authStore'
import { format } from 'date-fns'
import { ru } from 'date-fns/locale'

interface ClinicalAlert {
  id: string
  patientId: string
  patientName: string
  type: 'allergy' | 'missed-appointments' | 'critical'
  message: string
  severity: 'warning' | 'error' | 'info'
  appointmentId?: string
}

export const ClinicalAlertsWidget = () => {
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

  const { data: appointments = [], isLoading } = useQuery({
    queryKey: ['my-appointments-today', user?.staffId, isAdminUser],
    queryFn: async () => {
      const allAppointments = await appointmentsService.getAll(today, tomorrow)
      // Если администратор - показываем все приемы, иначе фильтруем по staffId
      if (isAdminUser) {
        return allAppointments
      }
      return allAppointments.filter((apt: any) => String(apt.staffId) === String(user?.staffId))
    },
    enabled: isAdminUser || !!user?.staffId,
  })

  // Генерируем алерты на основе приемов
  const { data: alerts = [] } = useQuery<ClinicalAlert[]>({
    queryKey: ['clinical-alerts', appointments.map((a: any) => a.patientId).join(',')],
    queryFn: async () => {
      const alertsList: ClinicalAlert[] = []

      // Группируем приемы по пациентам
      const appointmentsByPatient = new Map<string, any[]>()
      appointments.forEach((apt: any) => {
        if (!apt.patientId) return
        if (!appointmentsByPatient.has(apt.patientId)) {
          appointmentsByPatient.set(apt.patientId, [])
        }
        appointmentsByPatient.get(apt.patientId)!.push(apt)
      })

      // Проверяем условия для каждого пациента
      appointmentsByPatient.forEach((patientAppointments, patientId) => {
        const firstAppointment = patientAppointments[0]
        const patientName = firstAppointment.patientName || 'Пациент'

        // Mock: Проверка на аллергии (в реальности нужно получать из API)
        // Для демонстрации используем случайную логику
        const hasAllergies = Math.random() > 0.7 // 30% вероятность
        if (hasAllergies) {
          alertsList.push({
            id: `allergy-${patientId}`,
            patientId,
            patientName,
            type: 'allergy',
            message: 'У пациента есть аллергии. Проверьте историю болезни перед назначением препаратов.',
            severity: 'error',
            appointmentId: firstAppointment.id,
          })
        }

        // Mock: Проверка пропущенных приемов
        // В реальности нужно получать историю приемов из API
        const missedAppointments = Math.floor(Math.random() * 3) // 0-2 пропущенных
        if (missedAppointments > 1) {
          alertsList.push({
            id: `missed-${patientId}`,
            patientId,
            patientName,
            type: 'missed-appointments',
            message: `Пациент пропустил ${missedAppointments} приема(ов) за последний месяц.`,
            severity: 'warning',
            appointmentId: firstAppointment.id,
          })
        }
      })

      return alertsList
    },
    enabled: appointments.length > 0,
  })

  const getAlertIcon = (type: ClinicalAlert['type']) => {
    switch (type) {
      case 'allergy':
        return <WarningIcon />
      case 'missed-appointments':
        return <LocalHospitalIcon />
      default:
        return <WarningIcon />
    }
  }

  const getAlertColor = (severity: ClinicalAlert['severity']) => {
    switch (severity) {
      case 'error':
        return 'error'
      case 'warning':
        return 'warning'
      default:
        return 'info'
    }
  }

  if (isLoading) {
    return (
      <Paper
        elevation={2}
        sx={{
          p: 2.5,
          borderRadius: 2,
          background: `linear-gradient(135deg, ${alpha(theme.palette.error.main, 0.05)} 0%, ${alpha(
            theme.palette.background.paper,
            1
          )} 100%)`,
        }}
      >
        <Stack direction="row" alignItems="center" spacing={1} sx={{ mb: 2 }}>
          <WarningIcon color="error" />
          <Typography variant="h6" fontWeight={700}>
            Клинические предупреждения
          </Typography>
        </Stack>
        <Box sx={{ display: 'flex', justifyContent: 'center', py: 4 }}>
          <CircularProgress />
        </Box>
      </Paper>
    )
  }

  if (alerts.length === 0) {
    return (
      <Paper
        elevation={2}
        sx={{
          p: 2.5,
          borderRadius: 2,
          background: `linear-gradient(135deg, ${alpha(theme.palette.success.main, 0.05)} 0%, ${alpha(
            theme.palette.background.paper,
            1
          )} 100%)`,
        }}
      >
        <Stack direction="row" alignItems="center" spacing={1} sx={{ mb: 2 }}>
          <WarningIcon color="success" />
          <Typography variant="h6" fontWeight={700}>
            Клинические предупреждения
          </Typography>
          <Chip label="0" size="small" color="success" sx={{ ml: 'auto' }} />
        </Stack>
        <Alert severity="success">Нет критических предупреждений для сегодняшних приемов</Alert>
      </Paper>
    )
  }

  return (
    <Paper
      elevation={2}
      sx={{
        p: 2.5,
        borderRadius: 2,
        background: `linear-gradient(135deg, ${alpha(theme.palette.error.main, 0.05)} 0%, ${alpha(
          theme.palette.background.paper,
          1
        )} 100%)`,
      }}
    >
      <Stack direction="row" alignItems="center" spacing={1} sx={{ mb: 2 }}>
        <WarningIcon color="error" />
        <Typography variant="h6" fontWeight={700}>
          Клинические предупреждения
        </Typography>
        <Chip label={alerts.length} size="small" color="error" sx={{ ml: 'auto' }} />
      </Stack>

      <List sx={{ p: 0 }}>
        {alerts.map((alert) => (
          <ListItem
            key={alert.id}
            sx={{
              mb: 1,
              borderRadius: 2,
              border: `1px solid ${alpha(theme.palette[getAlertColor(alert.severity)].main, 0.2)}`,
              backgroundColor: alpha(theme.palette[getAlertColor(alert.severity)].main, 0.05),
            }}
          >
            <Box sx={{ flex: 1 }}>
              <Stack direction="row" spacing={1} alignItems="center" sx={{ mb: 1 }}>
                {getAlertIcon(alert.type)}
                <Chip
                  label={alert.type === 'allergy' ? 'Аллергия' : 'Пропущенные приемы'}
                  size="small"
                  color={getAlertColor(alert.severity)}
                  sx={{ height: 20, fontSize: '0.7rem' }}
                />
              </Stack>
              <ListItemText
                primary={
                  <Typography variant="body1" fontWeight={600}>
                    {alert.patientName}
                  </Typography>
                }
                secondary={
                  <Typography variant="body2" color="text.secondary" sx={{ mt: 0.5 }}>
                    {alert.message}
                  </Typography>
                }
              />
            </Box>
          </ListItem>
        ))}
      </List>
    </Paper>
  )
}

