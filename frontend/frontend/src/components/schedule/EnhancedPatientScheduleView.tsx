import { useState, useMemo } from 'react'
import {
  Box,
  Card,
  CardContent,
  Typography,
  Chip,
  Button,
  Stack,
  Divider,
  IconButton,
  Tooltip,
  Grid,
} from '@mui/material'
import {
  Timeline,
  TimelineItem,
  TimelineSeparator,
  TimelineConnector,
  TimelineContent,
  TimelineDot,
} from '@mui/lab'
import { useQuery } from '@tanstack/react-query'
import { appointmentsService, AppointmentDto } from '@/services/appointments.service'
import { format, startOfWeek, endOfWeek, eachDayOfInterval, isPast, isToday, isFuture } from 'date-fns'
import { ru } from 'date-fns/locale'
import AccessTimeIcon from '@mui/icons-material/AccessTime'
import PersonIcon from '@mui/icons-material/Person'
import CheckCircleIcon from '@mui/icons-material/CheckCircle'
import CancelIcon from '@mui/icons-material/Cancel'
import WarningAmberIcon from '@mui/icons-material/WarningAmber'
import LocalHospitalIcon from '@mui/icons-material/LocalHospital'
import MedicalServicesIcon from '@mui/icons-material/MedicalServices'
import DirectionsCarFilledIcon from '@mui/icons-material/DirectionsCarFilled'
import AddIcon from '@mui/icons-material/Add'
import { AppointmentForm } from '@/components/forms/AppointmentForm'
import { AppointmentDetailsDrawer } from './AppointmentDetailsDrawer'

interface EnhancedPatientScheduleViewProps {
  patientId: string
  patientName: string
  onCreateAppointment?: () => void
}

export const EnhancedPatientScheduleView = ({
  patientId,
  patientName,
  onCreateAppointment,
}: EnhancedPatientScheduleViewProps) => {
  const [currentDate, setCurrentDate] = useState(new Date())
  const [formOpen, setFormOpen] = useState(false)
  const [detailsOpen, setDetailsOpen] = useState(false)
  const [selectedAppointment, setSelectedAppointment] = useState<AppointmentDto | null>(null)

  // Вычисляем диапазон дат (неделя)
  const weekRange = useMemo(() => {
    const start = startOfWeek(currentDate, { weekStartsOn: 1 })
    const end = endOfWeek(currentDate, { weekStartsOn: 1 })
    return { start, end, dates: eachDayOfInterval({ start, end }) }
  }, [currentDate])

  // Загружаем назначения пациента
  const { data: appointments = [], isLoading } = useQuery({
    queryKey: ['patient-appointments', patientId, weekRange.start.toISOString(), weekRange.end.toISOString()],
    queryFn: () => appointmentsService.getAll(weekRange.start, weekRange.end),
  })

  // Фильтруем назначения пациента
  const patientAppointments = useMemo(() => {
    return appointments.filter((apt) => apt.patientId === patientId)
  }, [appointments, patientId])

  // Группируем назначения по дням
  const appointmentsByDay = useMemo(() => {
    const byDay = new Map<string, AppointmentDto[]>()

    patientAppointments.forEach((apt) => {
      const date = new Date(apt.scheduledDateTime)
      const dayKey = format(date, 'yyyy-MM-dd')
      if (!byDay.has(dayKey)) {
        byDay.set(dayKey, [])
      }
      byDay.get(dayKey)!.push(apt)
    })

    // Сортируем назначения по времени
    byDay.forEach((apts) => {
      apts.sort((a, b) => new Date(a.scheduledDateTime).getTime() - new Date(b.scheduledDateTime).getTime())
    })

    return byDay
  }, [patientAppointments])

  // Статистика
  const stats = useMemo(() => {
    const total = patientAppointments.length
    const upcoming = patientAppointments.filter((apt) => {
      const date = new Date(apt.scheduledDateTime)
      return isFuture(date) || isToday(date)
    }).length
    const completed = patientAppointments.filter((apt) => apt.status.toLowerCase() === 'completed').length
    const cancelled = patientAppointments.filter((apt) => apt.status.toLowerCase() === 'cancelled').length

    return { total, upcoming, completed, cancelled }
  }, [patientAppointments])

  // Назначения по дням недели
  const dayAppointments = useMemo(() => {
    return weekRange.dates.map((date) => {
      const dayKey = format(date, 'yyyy-MM-dd')
      const apts = appointmentsByDay.get(dayKey) || []
      return {
        date,
        dayName: format(date, 'EEEE', { locale: ru }),
        dayNumber: format(date, 'd'),
        appointments: apts,
        hasAppointments: apts.length > 0,
      }
    })
  }, [weekRange.dates, appointmentsByDay])

  const handleAppointmentClick = (apt: AppointmentDto) => {
    setSelectedAppointment(apt)
    setDetailsOpen(true)
  }

  const getStatusColor = (status: string): 'default' | 'primary' | 'success' | 'error' | 'warning' => {
    const s = status.toLowerCase()
    if (s === 'completed') return 'success'
    if (s === 'cancelled') return 'error'
    if (s === 'inprogress') return 'warning'
    return 'primary'
  }

  const getStatusIcon = (status: string) => {
    const s = status.toLowerCase()
    if (s === 'completed') return <CheckCircleIcon />
    if (s === 'cancelled') return <CancelIcon />
    if (s === 'inprogress') return <AccessTimeIcon />
    return <AccessTimeIcon />
  }

  const getFormTypeIcon = (formType: number) => {
    switch (formType) {
      case 0:
        return <MedicalServicesIcon fontSize="small" />
      case 1:
        return <LocalHospitalIcon fontSize="small" />
      case 2:
        return <DirectionsCarFilledIcon fontSize="small" />
      default:
        return <MedicalServicesIcon fontSize="small" />
    }
  }

  const getFormTypeLabel = (formType: number): string => {
    switch (formType) {
      case 0:
        return 'Амбулаторная'
      case 1:
        return 'Стационарная'
      case 2:
        return 'Мобильная'
      default:
        return 'Неизвестно'
    }
  }

  const isOverdue = (apt: AppointmentDto): boolean => {
    const date = new Date(apt.scheduledDateTime)
    return isPast(date) && !isToday(date) && apt.status.toLowerCase() === 'scheduled'
  }

  return (
    <Box>
      {/* Общая статистика */}
      <Card sx={{ mb: 3 }}>
        <CardContent>
          <Stack direction="row" spacing={3} alignItems="center">
            <PersonIcon color="primary" />
            <Box sx={{ flex: 1 }}>
              <Typography variant="h6">{patientName}</Typography>
              <Typography variant="body2" color="text.secondary">
                Расписание на неделю {format(weekRange.start, 'd MMM', { locale: ru })} -{' '}
                {format(weekRange.end, 'd MMM', { locale: ru })}
              </Typography>
            </Box>
          </Stack>
          <Divider sx={{ my: 2 }} />
          <Grid container spacing={2}>
            <Grid item xs={6} sm={3}>
              <Typography variant="body2" color="text.secondary">
                Всего назначений
              </Typography>
              <Typography variant="h6">{stats.total}</Typography>
            </Grid>
            <Grid item xs={6} sm={3}>
              <Typography variant="body2" color="text.secondary">
                Предстоящие
              </Typography>
              <Typography variant="h6" color="primary">
                {stats.upcoming}
              </Typography>
            </Grid>
            <Grid item xs={6} sm={3}>
              <Typography variant="body2" color="text.secondary">
                Завершенные
              </Typography>
              <Typography variant="h6" color="success.main">
                {stats.completed}
              </Typography>
            </Grid>
            <Grid item xs={6} sm={3}>
              <Typography variant="body2" color="text.secondary">
                Отмененные
              </Typography>
              <Typography variant="h6" color="error.main">
                {stats.cancelled}
              </Typography>
            </Grid>
          </Grid>
        </CardContent>
      </Card>

      {/* Назначения по дням */}
      <Stack spacing={2}>
        {dayAppointments.map((day) => (
          <Card key={format(day.date, 'yyyy-MM-dd')}>
            <CardContent>
              <Stack direction="row" spacing={2} alignItems="center" sx={{ mb: 2 }}>
                <Box>
                  <Typography variant="h6">{day.dayName}</Typography>
                  <Typography variant="body2" color="text.secondary">
                    {format(day.date, 'd MMMM yyyy', { locale: ru })}
                  </Typography>
                </Box>
                {!day.hasAppointments && (
                  <Button
                    variant="outlined"
                    size="small"
                    startIcon={<AddIcon />}
                    onClick={() => {
                      setFormOpen(true)
                      onCreateAppointment?.()
                    }}
                  >
                    Создать назначение
                  </Button>
                )}
              </Stack>

              {day.hasAppointments ? (
                <Timeline>
                  {day.appointments.map((apt, idx) => {
                    const start = new Date(apt.scheduledDateTime)
                    const end = new Date(apt.endTime)
                    const overdue = isOverdue(apt)

                    return (
                      <TimelineItem key={apt.id}>
                        <TimelineSeparator>
                          <TimelineDot color={getStatusColor(apt.status)}>
                            {getStatusIcon(apt.status)}
                          </TimelineDot>
                          {idx < day.appointments.length - 1 && <TimelineConnector />}
                        </TimelineSeparator>
                        <TimelineContent>
                          <Card
                            sx={{
                              cursor: 'pointer',
                              '&:hover': { boxShadow: 4 },
                              borderLeft: overdue ? '4px solid #f44336' : '4px solid transparent',
                            }}
                            onClick={() => handleAppointmentClick(apt)}
                          >
                            <CardContent>
                              <Stack direction="row" spacing={2} alignItems="flex-start">
                                <Box sx={{ flex: 1 }}>
                                  <Stack direction="row" spacing={1} alignItems="center" sx={{ mb: 1 }}>
                                    <Typography variant="h6">
                                      {format(start, 'HH:mm')} - {format(end, 'HH:mm')}
                                    </Typography>
                                    {overdue && (
                                      <Chip
                                        icon={<WarningAmberIcon />}
                                        label="Просрочено"
                                        color="error"
                                        size="small"
                                      />
                                    )}
                                    {isFuture(start) && (
                                      <Chip label="Предстоящее" color="success" size="small" />
                                    )}
                                  </Stack>
                                  <Stack direction="row" spacing={1} alignItems="center" sx={{ mb: 1 }}>
                                    <PersonIcon fontSize="small" color="action" />
                                    <Typography variant="body2" fontWeight="medium">
                                      <strong>Специалист:</strong> {apt.staffName}
                                    </Typography>
                                  </Stack>
                                  <Stack direction="row" spacing={1} alignItems="center" sx={{ mb: 1 }}>
                                    <MedicalServicesIcon fontSize="small" color="action" />
                                    <Typography variant="body2" fontWeight="medium">
                                      <strong>Процедура:</strong> {apt.serviceName}
                                    </Typography>
                                  </Stack>
                                  {apt.resourceName && (
                                    <Stack direction="row" spacing={1} alignItems="center" sx={{ mb: 1 }}>
                                      <LocalHospitalIcon fontSize="small" color="action" />
                                      <Typography variant="body2" fontWeight="medium">
                                        <strong>Ресурс:</strong> {apt.resourceName}
                                      </Typography>
                                    </Stack>
                                  )}
                                  <Stack direction="row" spacing={1} alignItems="center" flexWrap="wrap">
                                    <Chip
                                      icon={getStatusIcon(apt.status)}
                                      label={apt.status}
                                      color={getStatusColor(apt.status)}
                                      size="small"
                                    />
                                    <Chip
                                      icon={getFormTypeIcon(apt.formType)}
                                      label={getFormTypeLabel(apt.formType)}
                                      size="small"
                                      variant="outlined"
                                    />
                                    <Typography variant="caption" color="text.secondary">
                                      {apt.durationMinutes} мин.
                                    </Typography>
                                  </Stack>
                                </Box>
                              </Stack>
                            </CardContent>
                          </Card>
                        </TimelineContent>
                      </TimelineItem>
                    )
                  })}
                </Timeline>
              ) : (
                <Box sx={{ textAlign: 'center', py: 4 }}>
                  <Typography variant="body2" color="text.secondary">
                    Нет назначений на этот день
                  </Typography>
                </Box>
              )}
            </CardContent>
          </Card>
        ))}
      </Stack>

      {/* Форма создания назначения */}
      <AppointmentForm
        open={formOpen}
        onClose={() => setFormOpen(false)}
        onSuccess={() => setFormOpen(false)}
        initialDate={currentDate}
        patientId={patientId}
        quickCreate={true}
      />

      {/* Детали назначения */}
      {selectedAppointment && (
        <AppointmentDetailsDrawer
          open={detailsOpen}
          onClose={() => {
            setDetailsOpen(false)
            setSelectedAppointment(null)
          }}
          appointment={selectedAppointment}
        />
      )}
    </Box>
  )
}

