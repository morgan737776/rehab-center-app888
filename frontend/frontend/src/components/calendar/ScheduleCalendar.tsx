import { useState, useMemo } from 'react'
import {
  Box,
  Typography,
  Paper,
  Grid,
  Card,
  CardContent,
  Chip,
  Button,
  IconButton,
  Tooltip,
} from '@mui/material'
import { AppointmentDto } from '@/services/appointments.service'
import {
  startOfWeek,
  endOfWeek,
  startOfMonth,
  endOfMonth,
  eachDayOfInterval,
  format,
  isSameDay,
  isToday,
  addDays,
  addWeeks,
  addMonths,
  subDays,
  subWeeks,
  subMonths,
} from 'date-fns'
import { ru } from 'date-fns/locale'
import ChevronLeftIcon from '@mui/icons-material/ChevronLeft'
import ChevronRightIcon from '@mui/icons-material/ChevronRight'
import TodayIcon from '@mui/icons-material/Today'
import CalendarTodayIcon from '@mui/icons-material/CalendarToday'

interface ScheduleCalendarProps {
  appointments: AppointmentDto[]
  view: 'day' | 'week' | 'month'
  currentDate: Date
  onDateChange: (date: Date) => void
  onViewChange: (view: 'day' | 'week' | 'month') => void
  onAppointmentClick?: (appointment: AppointmentDto) => void
  onTimeSlotClick?: (date: Date, hour: number) => void
}

const hours = Array.from({ length: 24 }, (_, i) => i)

export const ScheduleCalendar = ({
  appointments,
  view,
  currentDate,
  onDateChange,
  onViewChange,
  onAppointmentClick,
  onTimeSlotClick,
}: ScheduleCalendarProps) => {
  const getViewRange = () => {
    switch (view) {
      case 'day':
        return [currentDate]
      case 'week':
        return eachDayOfInterval({
          start: startOfWeek(currentDate, { locale: ru }),
          end: endOfWeek(currentDate, { locale: ru }),
        })
      case 'month':
        return eachDayOfInterval({
          start: startOfMonth(currentDate),
          end: endOfMonth(currentDate),
        })
      default:
        return [currentDate]
    }
  }

  const dates = useMemo(() => getViewRange(), [view, currentDate])

  const getAppointmentsForDate = (date: Date) => {
    return appointments.filter((apt) => isSameDay(new Date(apt.scheduledDateTime), date))
  }

  const getAppointmentsForHour = (date: Date, hour: number) => {
    const dayAppointments = getAppointmentsForDate(date)
    return dayAppointments.filter((apt) => {
      const aptHour = new Date(apt.scheduledDateTime).getHours()
      const aptMin = new Date(apt.scheduledDateTime).getMinutes()
      const endHour = new Date(apt.scheduledDateTime).getHours() + Math.floor(apt.durationMinutes / 60)
      return aptHour <= hour && hour < endHour + (apt.durationMinutes % 60 > 0 ? 1 : 0)
    })
  }

  const getStatusColor = (status: string) => {
    switch (status.toLowerCase()) {
      case 'scheduled':
        return 'primary'
      case 'completed':
        return 'success'
      case 'cancelled':
        return 'error'
      case 'inprogress':
        return 'warning'
      default:
        return 'default'
    }
  }

  const navigateDate = (direction: 'prev' | 'next' | 'today') => {
    let newDate: Date
    switch (direction) {
      case 'prev':
        if (view === 'day') newDate = subDays(currentDate, 1)
        else if (view === 'week') newDate = subWeeks(currentDate, 1)
        else newDate = subMonths(currentDate, 1)
        break
      case 'next':
        if (view === 'day') newDate = addDays(currentDate, 1)
        else if (view === 'week') newDate = addWeeks(currentDate, 1)
        else newDate = addMonths(currentDate, 1)
        break
      case 'today':
        newDate = new Date()
        break
      default:
        newDate = currentDate
    }
    onDateChange(newDate)
  }

  if (view === 'day') {
    return (
      <Paper>
        <Box sx={{ p: 2, display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
          <Box sx={{ display: 'flex', alignItems: 'center', gap: 2 }}>
            <IconButton onClick={() => navigateDate('prev')}>
              <ChevronLeftIcon />
            </IconButton>
            <Typography variant="h6" sx={{ minWidth: 200, textAlign: 'center' }}>
              {format(currentDate, 'd MMMM yyyy', { locale: ru })}
            </Typography>
            <IconButton onClick={() => navigateDate('next')}>
              <ChevronRightIcon />
            </IconButton>
            <IconButton onClick={() => navigateDate('today')}>
              <TodayIcon />
            </IconButton>
          </Box>
          <Box sx={{ display: 'flex', gap: 1 }}>
            <Button
              size="small"
              variant={view === 'day' ? 'contained' : 'outlined'}
              onClick={() => onViewChange('day')}
            >
              День
            </Button>
            <Button
              size="small"
              variant={view === 'week' ? 'contained' : 'outlined'}
              onClick={() => onViewChange('week')}
            >
              Неделя
            </Button>
            <Button
              size="small"
              variant={view === 'month' ? 'contained' : 'outlined'}
              onClick={() => onViewChange('month')}
            >
              Месяц
            </Button>
          </Box>
        </Box>

        <Box sx={{ maxHeight: '70vh', overflowY: 'auto' }}>
          {hours.map((hour) => {
            const hourAppointments = appointments.filter((apt) => {
              const aptHour = new Date(apt.scheduledDateTime).getHours()
              const aptDate = new Date(apt.scheduledDateTime)
              return (
                isSameDay(aptDate, currentDate) &&
                aptHour === hour
              )
            })

            return (
              <Box
                key={hour}
                sx={{
                  borderBottom: '1px solid',
                  borderColor: 'divider',
                  minHeight: 80,
                  position: 'relative',
                  p: 1,
                  '&:hover': {
                    bgcolor: 'action.hover',
                  },
                }}
                onClick={() => onTimeSlotClick?.(currentDate, hour)}
              >
                <Typography variant="caption" sx={{ position: 'absolute', left: 8, top: 8 }}>
                  {hour.toString().padStart(2, '0')}:00
                </Typography>
                <Box sx={{ ml: 8, display: 'flex', flexWrap: 'wrap', gap: 1 }}>
                  {hourAppointments.map((apt) => (
                    <Tooltip
                      key={apt.id}
                      title={`${apt.patientName} - ${apt.serviceName} (${apt.staffName})`}
                    >
                      <Card
                        sx={{
                          minWidth: 200,
                          cursor: 'pointer',
                          bgcolor: `${getStatusColor(apt.status)}.light`,
                          '&:hover': {
                            bgcolor: `${getStatusColor(apt.status)}.main`,
                            color: 'white',
                          },
                        }}
                        onClick={(e) => {
                          e.stopPropagation()
                          onAppointmentClick?.(apt)
                        }}
                      >
                        <CardContent sx={{ p: 1, '&:last-child': { pb: 1 } }}>
                          <Typography variant="caption" display="block" fontWeight="bold">
                            {format(new Date(apt.scheduledDateTime), 'HH:mm')} -{' '}
                            {format(new Date(apt.endTime), 'HH:mm')}
                          </Typography>
                          <Typography variant="body2" noWrap>
                            {apt.patientName}
                          </Typography>
                          <Typography variant="caption" display="block" color="text.secondary">
                            {apt.serviceName}
                          </Typography>
                          <Chip
                            label={apt.status}
                            size="small"
                            sx={{ mt: 0.5 }}
                            color={getStatusColor(apt.status) as any}
                          />
                        </CardContent>
                      </Card>
                    </Tooltip>
                  ))}
                </Box>
              </Box>
            )
          })}
        </Box>
      </Paper>
    )
  }

  if (view === 'week') {
    return (
      <Paper>
        <Box sx={{ p: 2, display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
          <Box sx={{ display: 'flex', alignItems: 'center', gap: 2 }}>
            <IconButton onClick={() => navigateDate('prev')}>
              <ChevronLeftIcon />
            </IconButton>
            <Typography variant="h6" sx={{ minWidth: 300, textAlign: 'center' }}>
              {format(dates[0], 'd MMM', { locale: ru })} - {format(dates[dates.length - 1], 'd MMM yyyy', { locale: ru })}
            </Typography>
            <IconButton onClick={() => navigateDate('next')}>
              <ChevronRightIcon />
            </IconButton>
            <IconButton onClick={() => navigateDate('today')}>
              <TodayIcon />
            </IconButton>
          </Box>
          <Box sx={{ display: 'flex', gap: 1 }}>
            <Button
              size="small"
              variant={view === 'day' ? 'contained' : 'outlined'}
              onClick={() => onViewChange('day')}
            >
              День
            </Button>
            <Button
              size="small"
              variant={view === 'week' ? 'contained' : 'outlined'}
              onClick={() => onViewChange('week')}
            >
              Неделя
            </Button>
            <Button
              size="small"
              variant={view === 'month' ? 'contained' : 'outlined'}
              onClick={() => onViewChange('month')}
            >
              Месяц
            </Button>
          </Box>
        </Box>

        <Grid container>
          {dates.map((date) => {
            const dayAppointments = getAppointmentsForDate(date)
            return (
              <Grid item xs key={date.toString()}>
                <Box
                  sx={{
                    borderRight: '1px solid',
                    borderColor: 'divider',
                    minHeight: 600,
                    p: 1,
                    bgcolor: isToday(date) ? 'action.selected' : 'background.paper',
                  }}
                >
                  <Typography
                    variant="subtitle2"
                    align="center"
                    fontWeight={isToday(date) ? 'bold' : 'normal'}
                    sx={{ mb: 1 }}
                  >
                    {format(date, 'EEE', { locale: ru })}
                    <br />
                    {format(date, 'd MMM', { locale: ru })}
                  </Typography>
                  <Box sx={{ display: 'flex', flexDirection: 'column', gap: 0.5 }}>
                    {dayAppointments.map((apt) => (
                      <Tooltip
                        key={apt.id}
                        title={`${apt.patientName} - ${apt.serviceName} (${apt.staffName})`}
                      >
                        <Card
                          sx={{
                            cursor: 'pointer',
                            bgcolor: `${getStatusColor(apt.status)}.light`,
                            '&:hover': {
                              bgcolor: `${getStatusColor(apt.status)}.main`,
                              color: 'white',
                            },
                          }}
                          onClick={() => onAppointmentClick?.(apt)}
                        >
                          <CardContent sx={{ p: 1, '&:last-child': { pb: 1 } }}>
                            <Typography variant="caption" display="block" fontWeight="bold">
                              {format(new Date(apt.scheduledDateTime), 'HH:mm')}
                            </Typography>
                            <Typography variant="caption" noWrap display="block">
                              {apt.patientName}
                            </Typography>
                          </CardContent>
                        </Card>
                      </Tooltip>
                    ))}
                  </Box>
                </Box>
              </Grid>
            )
          })}
        </Grid>
      </Paper>
    )
  }

  // Month view
  return (
    <Paper>
      <Box sx={{ p: 2, display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
        <Box sx={{ display: 'flex', alignItems: 'center', gap: 2 }}>
          <IconButton onClick={() => navigateDate('prev')}>
            <ChevronLeftIcon />
          </IconButton>
          <Typography variant="h6" sx={{ minWidth: 250, textAlign: 'center' }}>
            {format(currentDate, 'MMMM yyyy', { locale: ru })}
          </Typography>
          <IconButton onClick={() => navigateDate('next')}>
            <ChevronRightIcon />
          </IconButton>
          <IconButton onClick={() => navigateDate('today')}>
            <TodayIcon />
          </IconButton>
        </Box>
        <Box sx={{ display: 'flex', gap: 1 }}>
          <Button
            size="small"
            variant={view === 'day' ? 'contained' : 'outlined'}
            onClick={() => onViewChange('day')}
          >
            День
          </Button>
          <Button
            size="small"
            variant={view === 'week' ? 'contained' : 'outlined'}
            onClick={() => onViewChange('week')}
          >
            Неделя
          </Button>
          <Button
            size="small"
            variant={view === 'month' ? 'contained' : 'outlined'}
            onClick={() => onViewChange('month')}
          >
            Месяц
          </Button>
        </Box>
      </Box>

      <Grid container>
        {['Пн', 'Вт', 'Ср', 'Чт', 'Пт', 'Сб', 'Вс'].map((day) => (
          <Grid item xs key={day} sx={{ textAlign: 'center', p: 1, fontWeight: 'bold' }}>
            {day}
          </Grid>
        ))}
        {dates.map((date) => {
          const dayAppointments = getAppointmentsForDate(date)
          
          return (
            <Grid
              item
              xs
              key={date.toString()}
              sx={{
                border: '1px solid',
                borderColor: 'divider',
                minHeight: 100,
                p: 0.5,
                bgcolor: isToday(date) ? 'action.selected' : 'background.paper',
              }}
            >
              <Typography
                variant="caption"
                sx={{
                  fontWeight: isToday(date) ? 'bold' : 'normal',
                  color: isToday(date) ? 'primary.main' : 'text.primary',
                }}
              >
                {format(date, 'd')}
              </Typography>
              <Box sx={{ mt: 0.5, display: 'flex', flexDirection: 'column', gap: 0.25 }}>
                {dayAppointments.slice(0, 3).map((apt) => (
                  <Chip
                    key={apt.id}
                    label={`${format(new Date(apt.scheduledDateTime), 'HH:mm')} ${apt.patientName.split(' ')[0]}`}
                    size="small"
                    sx={{ fontSize: '0.65rem', height: 18 }}
                    color={getStatusColor(apt.status) as any}
                    onClick={() => onAppointmentClick?.(apt)}
                  />
                ))}
                {dayAppointments.length > 3 && (
                  <Typography variant="caption" color="text.secondary">
                    +{dayAppointments.length - 3} еще
                  </Typography>
                )}
              </Box>
            </Grid>
          )
        })}
      </Grid>
    </Paper>
  )
}

