import { useState, useMemo, useCallback } from 'react'
import {
  Box,
  Typography,
  Paper,
  Button,
  Chip,
  IconButton,
  Tooltip,
  Card,
  CardContent,
  Grid,
  Divider,
  Stack,
  alpha,
} from '@mui/material'
import { useQuery } from '@tanstack/react-query'
import { appointmentsService, AppointmentDto } from '@/services/appointments.service'
import { format, startOfWeek, endOfWeek, eachDayOfInterval, isSameDay, addMinutes, isBefore, isAfter } from 'date-fns'
import { ru } from 'date-fns/locale'
import PrintIcon from '@mui/icons-material/Print'
import AddIcon from '@mui/icons-material/Add'
import ChevronLeftIcon from '@mui/icons-material/ChevronLeft'
import ChevronRightIcon from '@mui/icons-material/ChevronRight'
import TodayIcon from '@mui/icons-material/Today'
import AccessTimeIcon from '@mui/icons-material/AccessTime'
import EventAvailableIcon from '@mui/icons-material/EventAvailable'
import PersonIcon from '@mui/icons-material/Person'
import { PrintScheduleDialog, PrintOptions } from './PrintScheduleDialog'
import { PrintScheduleView } from './PrintScheduleView'

interface StaffScheduleViewProps {
  staffId: string
  staffName: string
  workStartHour?: number
  workEndHour?: number
  slotDuration?: number // в минутах
  onTimeSlotClick?: (date: Date, time: string) => void
  onCreateAppointment?: (date: Date, time: string) => void
}

interface TimeSlot {
  time: string
  date: Date
  isAvailable: boolean
  appointment?: AppointmentDto
  isPast: boolean
}

export const StaffScheduleView = ({
  staffId,
  staffName,
  workStartHour = 9,
  workEndHour = 18,
  slotDuration = 30,
  onTimeSlotClick,
  onCreateAppointment,
}: StaffScheduleViewProps) => {
  const [currentDate, setCurrentDate] = useState(new Date())
  const [view, setView] = useState<'day' | 'week'>('week')
  const [printDialogOpen, setPrintDialogOpen] = useState(false)
  const [printOptions, setPrintOptions] = useState<PrintOptions | null>(null)

  // Вычисляем диапазон дат
  const dateRange = useMemo(() => {
    if (view === 'day') {
      const start = new Date(currentDate)
      start.setHours(0, 0, 0, 0)
      const end = new Date(currentDate)
      end.setHours(23, 59, 59, 999)
      return { start, end, dates: [currentDate] }
    } else {
      const start = startOfWeek(currentDate, { weekStartsOn: 1 })
      const end = endOfWeek(currentDate, { weekStartsOn: 1 })
      const dates = eachDayOfInterval({ start, end })
      return { start, end, dates }
    }
  }, [view, currentDate])

  // Загружаем назначения сотрудника
  const { data: appointments = [], isLoading } = useQuery({
    queryKey: ['staff-appointments', staffId, dateRange.start.toISOString(), dateRange.end.toISOString()],
    queryFn: () => appointmentsService.getAll(dateRange.start, dateRange.end),
  })

  // Фильтруем назначения сотрудника
  const staffAppointments = useMemo(() => {
    return appointments.filter((apt) => apt.staffId === staffId)
  }, [appointments, staffId])

  // Вычисляем свободные слоты для каждого дня
  const timeSlots = useMemo(() => {
    const slots: TimeSlot[] = []
    const now = new Date()

    dateRange.dates.forEach((date) => {
      const dayStart = new Date(date)
      dayStart.setHours(workStartHour, 0, 0, 0)
      const dayEnd = new Date(date)
      dayEnd.setHours(workEndHour, 0, 0, 0)

      // Получаем назначения на этот день
      const dayAppointments = staffAppointments
        .filter((apt) => isSameDay(new Date(apt.scheduledDateTime), date))
        .sort((a, b) => new Date(a.scheduledDateTime).getTime() - new Date(b.scheduledDateTime).getTime())

      // Генерируем слоты
      let currentTime = new Date(dayStart)
      while (currentTime < dayEnd) {
        const slotEnd = addMinutes(currentTime, slotDuration)
        const isPast = isBefore(slotEnd, now)

        // Проверяем, занят ли слот
        const conflictingAppointment = dayAppointments.find((apt) => {
          const aptStart = new Date(apt.scheduledDateTime)
          const aptEnd = apt.endTime ? new Date(apt.endTime) : addMinutes(aptStart, apt.durationMinutes)
          return (
            (currentTime >= aptStart && currentTime < aptEnd) ||
            (slotEnd > aptStart && slotEnd <= aptEnd) ||
            (currentTime <= aptStart && slotEnd >= aptEnd)
          )
        })

        slots.push({
          time: format(currentTime, 'HH:mm'),
          date: new Date(date),
          isAvailable: !conflictingAppointment && !isPast,
          appointment: conflictingAppointment,
          isPast,
        })

        currentTime = addMinutes(currentTime, slotDuration)
      }
    })

    return slots
  }, [dateRange.dates, staffAppointments, workStartHour, workEndHour, slotDuration])

  // Группируем слоты по дням
  const slotsByDay = useMemo(() => {
    const grouped: Record<string, TimeSlot[]> = {}
    timeSlots.forEach((slot) => {
      const dayKey = format(slot.date, 'yyyy-MM-dd')
      if (!grouped[dayKey]) {
        grouped[dayKey] = []
      }
      grouped[dayKey].push(slot)
    })
    return grouped
  }, [timeSlots])

  // Статистика
  const stats = useMemo(() => {
    const total = timeSlots.length
    const available = timeSlots.filter((s) => s.isAvailable).length
    const busy = timeSlots.filter((s) => !s.isAvailable && s.appointment).length
    const past = timeSlots.filter((s) => s.isPast).length
    const utilization = total > 0 ? Math.round((busy / (total - past)) * 100) : 0

    return { total, available, busy, past, utilization }
  }, [timeSlots])

  const handlePrint = () => {
    setPrintOptions({
      scope: 'staff',
      staffId,
      startDate: dateRange.start,
      endDate: dateRange.end,
      layout: 'detailed',
      includeCompleted: true,
      includeCancelled: false,
      showNotes: true,
      showResources: true,
      groupBy: 'time',
      title: `Расписание сотрудника: ${staffName}`,
    })
    setPrintDialogOpen(true)
  }

  const handlePrintConfirm = (options: PrintOptions) => {
    setPrintOptions(options)
    setPrintDialogOpen(false)
    setTimeout(() => {
      window.print()
    }, 100)
  }

  const navigateDate = (direction: 'prev' | 'next' | 'today') => {
    const newDate = new Date(currentDate)
    if (direction === 'prev') {
      newDate.setDate(newDate.getDate() - (view === 'day' ? 1 : 7))
    } else if (direction === 'next') {
      newDate.setDate(newDate.getDate() + (view === 'day' ? 1 : 7))
    } else {
      newDate.setTime(Date.now())
    }
    setCurrentDate(newDate)
  }

  if (isLoading) {
    return <Box>Загрузка...</Box>
  }

  return (
    <>
      <Paper sx={{ p: 3 }}>
        {/* Заголовок */}
        <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', mb: 3 }}>
          <Box>
            <Typography variant="h5" gutterBottom>
              Расписание: {staffName}
            </Typography>
            <Typography variant="body2" color="text.secondary">
              {format(dateRange.start, 'dd MMMM yyyy', { locale: ru })} -{' '}
              {format(dateRange.end, 'dd MMMM yyyy', { locale: ru })}
            </Typography>
          </Box>
          <Box sx={{ display: 'flex', gap: 1 }}>
            <Button
              variant={view === 'day' ? 'contained' : 'outlined'}
              size="small"
              onClick={() => setView('day')}
            >
              День
            </Button>
            <Button
              variant={view === 'week' ? 'contained' : 'outlined'}
              size="small"
              onClick={() => setView('week')}
            >
              Неделя
            </Button>
            <Divider orientation="vertical" flexItem sx={{ mx: 1 }} />
            <IconButton onClick={() => navigateDate('prev')} size="small">
              <ChevronLeftIcon />
            </IconButton>
            <IconButton onClick={() => navigateDate('today')} size="small">
              <TodayIcon />
            </IconButton>
            <IconButton onClick={() => navigateDate('next')} size="small">
              <ChevronRightIcon />
            </IconButton>
            <Divider orientation="vertical" flexItem sx={{ mx: 1 }} />
            <Button variant="outlined" startIcon={<PrintIcon />} onClick={handlePrint} size="small">
              Печать
            </Button>
          </Box>
        </Box>

        {/* Статистика */}
        <Box sx={{ display: 'flex', gap: 2, mb: 3, flexWrap: 'wrap' }}>
          <Chip
            icon={<EventAvailableIcon />}
            label={`Свободно: ${stats.available}`}
            color="success"
            variant="outlined"
          />
          <Chip
            icon={<AccessTimeIcon />}
            label={`Занято: ${stats.busy}`}
            color="warning"
            variant="outlined"
          />
          <Chip label={`Загрузка: ${stats.utilization}%`} color="info" variant="outlined" />
          <Chip label={`Всего слотов: ${stats.total}`} variant="outlined" />
        </Box>

        {/* Календарь */}
        <Grid container spacing={2}>
          {dateRange.dates.map((date) => {
            const dayKey = format(date, 'yyyy-MM-dd')
            const daySlots = slotsByDay[dayKey] || []
            const isToday = isSameDay(date, new Date())

            return (
              <Grid item xs={12} sm={view === 'week' ? 12 / 7 : 12} key={dayKey}>
                <Card
                  variant="outlined"
                  sx={{
                    height: '100%',
                    border: isToday ? 2 : 1,
                    borderColor: isToday ? 'primary.main' : 'divider',
                  }}
                >
                  <CardContent>
                    <Typography variant="h6" gutterBottom>
                      {format(date, 'EEEE, d MMMM', { locale: ru })}
                    </Typography>
                    <Divider sx={{ mb: 2 }} />

                    {/* Слоты времени */}
                    <Box
                      sx={{
                        maxHeight: '600px',
                        overflowY: 'auto',
                        display: 'flex',
                        flexDirection: 'column',
                        gap: 0.5,
                      }}
                    >
                      {daySlots.map((slot, index) => (
                        <Box
                          key={`${slot.time}-${index}`}
                          sx={{
                            p: 1,
                            borderRadius: 1,
                            bgcolor: slot.isAvailable
                              ? alpha('#4caf50', 0.1)
                              : slot.appointment
                                ? alpha('#ff9800', 0.1)
                                : alpha('#9e9e9e', 0.1),
                            border: `1px solid ${
                              slot.isAvailable
                                ? alpha('#4caf50', 0.3)
                                : slot.appointment
                                  ? alpha('#ff9800', 0.3)
                                  : alpha('#9e9e9e', 0.3)
                            }`,
                            cursor: slot.isAvailable ? 'pointer' : 'default',
                            '&:hover': slot.isAvailable
                              ? {
                                  bgcolor: alpha('#4caf50', 0.2),
                                  transform: 'scale(1.02)',
                                }
                              : {},
                            transition: 'all 0.2s',
                          }}
                          onClick={() => {
                            if (slot.isAvailable && onCreateAppointment) {
                              onCreateAppointment(slot.date, slot.time)
                            } else if (slot.appointment && onTimeSlotClick) {
                              onTimeSlotClick(slot.date, slot.time)
                            }
                          }}
                        >
                          <Stack direction="row" justifyContent="space-between" alignItems="center">
                            <Typography variant="body2" fontWeight="medium">
                              {slot.time}
                            </Typography>
                            {slot.appointment ? (
                              <Chip
                                label={slot.appointment.patientName}
                                size="small"
                                color="warning"
                                icon={<PersonIcon />}
                                sx={{ fontSize: '0.7rem', height: 20 }}
                              />
                            ) : slot.isAvailable ? (
                              <Chip
                                label="Свободно"
                                size="small"
                                color="success"
                                sx={{ fontSize: '0.7rem', height: 20 }}
                              />
                            ) : (
                              <Chip
                                label="Прошло"
                                size="small"
                                color="default"
                                sx={{ fontSize: '0.7rem', height: 20 }}
                              />
                            )}
                          </Stack>
                          {slot.appointment && (
                            <Typography variant="caption" color="text.secondary" display="block" sx={{ mt: 0.5 }}>
                              {slot.appointment.serviceName}
                            </Typography>
                          )}
                        </Box>
                      ))}
                    </Box>
                  </CardContent>
                </Card>
              </Grid>
            )
          })}
        </Grid>
      </Paper>

      {/* Диалог печати */}
      <PrintScheduleDialog
        open={printDialogOpen}
        onClose={() => setPrintDialogOpen(false)}
        onPrint={handlePrintConfirm}
        appointments={staffAppointments}
        currentDate={currentDate}
        currentView={view}
      />

      {/* Вид для печати */}
      {printOptions && (
        <Box sx={{ display: 'none', '@media print': { display: 'block' } }}>
          <PrintScheduleView appointments={staffAppointments} options={printOptions} />
        </Box>
      )}
    </>
  )
}

