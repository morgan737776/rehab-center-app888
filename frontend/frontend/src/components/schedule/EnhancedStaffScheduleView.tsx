import { useState, useMemo } from 'react'
import {
  Box,
  Card,
  CardContent,
  Typography,
  Grid,
  Chip,
  LinearProgress,
  Button,
  Paper,
  Stack,
  Divider,
  Tooltip,
} from '@mui/material'
import { useQuery, useQueryClient } from '@tanstack/react-query'
import { appointmentsService, AppointmentDto } from '@/services/appointments.service'
import { format, startOfWeek, endOfWeek, eachDayOfInterval, addMinutes, isPast, isToday } from 'date-fns'
import { ru } from 'date-fns/locale'
import AccessTimeIcon from '@mui/icons-material/AccessTime'
import PersonIcon from '@mui/icons-material/Person'
import { AppointmentForm } from '@/components/forms/AppointmentForm'

interface EnhancedStaffScheduleViewProps {
  staffId: string
  staffName: string
  workStartHour?: number
  workEndHour?: number
  slotDuration?: number // в минутах
  onTimeSlotClick?: (date: Date, hour: number, minute: number) => void
  onCreateAppointment?: (date: Date, hour: number, minute: number) => void
}

interface TimeSlot {
  date: Date
  hour: number
  minute: number
  appointment?: AppointmentDto
  isPast: boolean
  isAvailable: boolean
}

export const EnhancedStaffScheduleView = ({
  staffId,
  staffName,
  workStartHour = 9,
  workEndHour = 18,
  slotDuration = 30,
  onTimeSlotClick,
  onCreateAppointment,
}: EnhancedStaffScheduleViewProps) => {
  const queryClient = useQueryClient()
  const [currentDate, setCurrentDate] = useState(new Date())
  const [formOpen, setFormOpen] = useState(false)
  const [selectedSlot, setSelectedSlot] = useState<{ date: Date; hour: number; minute: number } | null>(null)

  // Вычисляем диапазон дат (неделя)
  const weekRange = useMemo(() => {
    const start = startOfWeek(currentDate, { weekStartsOn: 1 })
    const end = endOfWeek(currentDate, { weekStartsOn: 1 })
    return { start, end, dates: eachDayOfInterval({ start, end }) }
  }, [currentDate])

  // Загружаем назначения сотрудника
  const { data: appointments = [], isLoading } = useQuery({
    queryKey: ['staff-appointments', staffId, weekRange.start.toISOString(), weekRange.end.toISOString()],
    queryFn: () => appointmentsService.getAll(weekRange.start, weekRange.end),
  })

  // Фильтруем назначения сотрудника
  const staffAppointments = useMemo(() => {
    return appointments.filter((apt) => apt.staffId === staffId)
  }, [appointments, staffId])

  // Генерируем временные слоты для каждого дня
  const timeSlotsByDay = useMemo(() => {
    const slotsByDay = new Map<string, TimeSlot[]>()

    weekRange.dates.forEach((date) => {
      const slots: TimeSlot[] = []
      const dayKey = format(date, 'yyyy-MM-dd')

      // Генерируем слоты с начала до конца рабочего дня
      let currentTime = new Date(date)
      currentTime.setHours(workStartHour, 0, 0, 0)

      const endTime = new Date(date)
      endTime.setHours(workEndHour, 0, 0, 0)

      while (currentTime < endTime) {
        const hour = currentTime.getHours()
        const minute = currentTime.getMinutes()

        // Находим назначение для этого слота
        const appointment = staffAppointments.find((apt) => {
          const aptStart = new Date(apt.scheduledDateTime)
          const aptEnd = new Date(apt.endTime)
          return aptStart <= currentTime && currentTime < aptEnd
        })

        const slot: TimeSlot = {
          date: new Date(currentTime),
          hour,
          minute,
          appointment,
          isPast: isPast(currentTime) && !isToday(currentTime),
          isAvailable: !appointment && (!isPast(currentTime) || isToday(currentTime)),
        }

        slots.push(slot)
        currentTime = addMinutes(currentTime, slotDuration)
      }

      slotsByDay.set(dayKey, slots)
    })

    return slotsByDay
  }, [weekRange.dates, staffAppointments, workStartHour, workEndHour, slotDuration])

  // Статистика
  const stats = useMemo(() => {
    const allSlots = Array.from(timeSlotsByDay.values()).flat()
    const totalSlots = allSlots.length
    const occupiedSlots = allSlots.filter((s) => s.appointment).length
    const availableSlots = allSlots.filter((s) => s.isAvailable).length
    const utilization = totalSlots > 0 ? (occupiedSlots / totalSlots) * 100 : 0

    return {
      totalSlots,
      occupiedSlots,
      availableSlots,
      utilization: Math.round(utilization),
    }
  }, [timeSlotsByDay])

  // Статистика по дням
  const dayStats = useMemo(() => {
    return weekRange.dates.map((date) => {
      const dayKey = format(date, 'yyyy-MM-dd')
      const slots = timeSlotsByDay.get(dayKey) || []
      const total = slots.length
      const occupied = slots.filter((s) => s.appointment).length
      const utilization = total > 0 ? (occupied / total) * 100 : 0

      return {
        date,
        dayName: format(date, 'EEEE', { locale: ru }),
        dayNumber: format(date, 'd'),
        total,
        occupied,
        utilization: Math.round(utilization),
        slots,
      }
    })
  }, [weekRange.dates, timeSlotsByDay])

  const handleSlotClick = (slot: TimeSlot) => {
    if (slot.appointment) {
      // Показать детали назначения
      onTimeSlotClick?.(slot.date, slot.hour, slot.minute)
    } else if (slot.isAvailable) {
      // Создать новое назначение
      setSelectedSlot({ date: slot.date, hour: slot.hour, minute: slot.minute })
      setFormOpen(true)
      onCreateAppointment?.(slot.date, slot.hour, slot.minute)
    }
  }

  const getSlotColor = (slot: TimeSlot): string => {
    if (slot.isPast && !slot.appointment) return '#e0e0e0' // Прошедшее время
    if (slot.appointment) {
      const status = slot.appointment.status.toLowerCase()
      if (status === 'inprogress') return '#ff9800' // Оранжевый - в работе
      if (status === 'completed') return '#4caf50' // Зеленый - завершено
      if (status === 'cancelled') return '#f44336' // Красный - отменено
      return '#2196f3' // Синий - запланировано
    }
    return '#c8e6c9' // Светло-зеленый - свободный слот
  }

  const getSlotBorderColor = (slot: TimeSlot): string => {
    if (slot.appointment) {
      return slot.appointment.status.toLowerCase() === 'inprogress' ? '#ff9800' : '#2196f3'
    }
    return slot.isAvailable ? '#4caf50' : '#9e9e9e'
  }

  return (
    <Box>
      {/* Общая статистика */}
      <Card sx={{ mb: 3 }}>
        <CardContent>
          <Stack direction="row" spacing={3} alignItems="center">
            <PersonIcon color="primary" />
            <Box sx={{ flex: 1 }}>
              <Typography variant="h6">{staffName}</Typography>
              <Typography variant="body2" color="text.secondary">
                Расписание на неделю {format(weekRange.start, 'd MMM', { locale: ru })} -{' '}
                {format(weekRange.end, 'd MMM', { locale: ru })}
              </Typography>
            </Box>
            <Box sx={{ textAlign: 'right' }}>
              <Typography variant="h4">{stats.utilization}%</Typography>
              <Typography variant="caption" color="text.secondary">
                Загрузка
              </Typography>
            </Box>
          </Stack>
          <Divider sx={{ my: 2 }} />
          <Grid container spacing={2}>
            <Grid item xs={12} sm={4}>
              <Typography variant="body2" color="text.secondary">
                Всего слотов
              </Typography>
              <Typography variant="h6">{stats.totalSlots}</Typography>
            </Grid>
            <Grid item xs={12} sm={4}>
              <Typography variant="body2" color="text.secondary">
                Занято
              </Typography>
              <Typography variant="h6" color="primary">
                {stats.occupiedSlots}
              </Typography>
            </Grid>
            <Grid item xs={12} sm={4}>
              <Typography variant="body2" color="text.secondary">
                Свободно
              </Typography>
              <Typography variant="h6" color="success.main">
                {stats.availableSlots}
              </Typography>
            </Grid>
          </Grid>
          <Box sx={{ mt: 2 }}>
            <LinearProgress
              variant="determinate"
              value={stats.utilization}
              color={stats.utilization > 90 ? 'error' : stats.utilization > 70 ? 'warning' : 'primary'}
              sx={{ height: 8, borderRadius: 4 }}
            />
          </Box>
        </CardContent>
      </Card>

      {/* Расписание по дням */}
      <Grid container spacing={2}>
        {dayStats.map((day) => (
          <Grid item xs={12} key={format(day.date, 'yyyy-MM-dd')}>
            <Card>
              <CardContent>
                <Stack direction="row" spacing={2} alignItems="center" sx={{ mb: 2 }}>
                  <Box>
                    <Typography variant="h6">{day.dayName}</Typography>
                    <Typography variant="body2" color="text.secondary">
                      {format(day.date, 'd MMMM yyyy', { locale: ru })}
                    </Typography>
                  </Box>
                  <Box sx={{ flex: 1 }}>
                    <LinearProgress
                      variant="determinate"
                      value={day.utilization}
                      color={day.utilization > 90 ? 'error' : day.utilization > 70 ? 'warning' : 'primary'}
                      sx={{ height: 6, borderRadius: 3 }}
                    />
                  </Box>
                  <Chip
                    label={`${day.occupied}/${day.total} слотов`}
                    size="small"
                    color={day.utilization > 90 ? 'error' : day.utilization > 70 ? 'warning' : 'default'}
                  />
                </Stack>

                {/* Сетка слотов */}
                <Grid container spacing={0.5}>
                  {day.slots.map((slot, idx) => (
                    <Grid item xs={6} sm={4} md={3} lg={2.4} key={idx}>
                      <Tooltip
                        title={
                          slot.appointment
                            ? (
                              <Box>
                                <Typography variant="caption" display="block" fontWeight="bold">
                                  {format(slot.date, 'HH:mm')} - {format(new Date(slot.appointment.endTime), 'HH:mm')}
                                </Typography>
                                <Typography variant="caption" display="block">
                                  <strong>Пациент:</strong> {slot.appointment.patientName}
                                </Typography>
                                <Typography variant="caption" display="block">
                                  <strong>Специалист:</strong> {slot.appointment.staffName}
                                </Typography>
                                <Typography variant="caption" display="block">
                                  <strong>Процедура:</strong> {slot.appointment.serviceName}
                                </Typography>
                                {slot.appointment.resourceName && (
                                  <Typography variant="caption" display="block">
                                    <strong>Ресурс:</strong> {slot.appointment.resourceName}
                                  </Typography>
                                )}
                              </Box>
                            )
                            : slot.isAvailable
                            ? `${format(slot.date, 'HH:mm')} - Свободно`
                            : 'Прошедшее время'
                        }
                        arrow
                      >
                        <Paper
                          sx={{
                            p: 1,
                            cursor: slot.appointment || slot.isAvailable ? 'pointer' : 'default',
                            backgroundColor: getSlotColor(slot),
                            border: `2px solid ${getSlotBorderColor(slot)}`,
                            borderRadius: 1,
                            transition: 'all 0.2s',
                            '&:hover': {
                              transform: slot.appointment || slot.isAvailable ? 'scale(1.05)' : 'none',
                              boxShadow: slot.appointment || slot.isAvailable ? 4 : 0,
                            },
                            opacity: slot.isPast && !slot.appointment ? 0.5 : 1,
                          }}
                          onClick={() => handleSlotClick(slot)}
                        >
                          <Typography variant="caption" sx={{ fontWeight: 'bold', display: 'block' }}>
                            {format(slot.date, 'HH:mm')}
                          </Typography>
                          {slot.appointment && (
                            <Box sx={{ mt: 0.5 }}>
                              <Typography variant="caption" sx={{ fontSize: '0.65rem', display: 'block', fontWeight: 'bold' }}>
                                {slot.appointment.patientName}
                              </Typography>
                              <Typography variant="caption" sx={{ fontSize: '0.6rem', display: 'block', color: 'text.secondary' }}>
                                {slot.appointment.serviceName}
                              </Typography>
                              <Typography variant="caption" sx={{ fontSize: '0.6rem', display: 'block', color: 'text.secondary' }}>
                                {slot.appointment.staffName}
                              </Typography>
                            </Box>
                          )}
                        </Paper>
                      </Tooltip>
                    </Grid>
                  ))}
                </Grid>
              </CardContent>
            </Card>
          </Grid>
        ))}
      </Grid>

      {/* Форма создания назначения */}
      <AppointmentForm
        open={formOpen}
        onClose={() => {
          setFormOpen(false)
          setSelectedSlot(null)
        }}
        onSuccess={() => {
          setFormOpen(false)
          setSelectedSlot(null)
          // Обновляем данные через React Query
          queryClient.invalidateQueries({ queryKey: ['appointments'] })
          queryClient.invalidateQueries({ queryKey: ['staff-appointments', staffId] })
        }}
        initialDate={selectedSlot?.date}
        initialHour={selectedSlot?.hour}
        initialMinute={selectedSlot?.minute}
        staffId={staffId}
        quickCreate={true}
      />
    </Box>
  )
}

