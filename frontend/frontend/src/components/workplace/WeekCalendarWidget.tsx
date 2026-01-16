import React, { useState } from 'react'
import {
  Paper,
  Typography,
  Box,
  Stack,
  alpha,
  useTheme,
  IconButton,
  Chip,
  Tooltip,
} from '@mui/material'
import { useQuery } from '@tanstack/react-query'
import { useNavigate } from 'react-router-dom'
import ChevronLeftIcon from '@mui/icons-material/ChevronLeft'
import ChevronRightIcon from '@mui/icons-material/ChevronRight'
import TodayIcon from '@mui/icons-material/Today'
import { format, startOfWeek, addDays, addWeeks, isSameDay, isToday, startOfDay } from 'date-fns'
import { ru } from 'date-fns/locale'
import { appointmentsService } from '@/services/appointments.service'
import { useAuthStore } from '@/stores/authStore'

interface DayAppointments {
  date: Date
  scheduled: number
  completed: number
  inProgress: number
  cancelled: number
  total: number
}

export const WeekCalendarWidget = () => {
  const navigate = useNavigate()
  const theme = useTheme()
  const { user } = useAuthStore()
  const [currentWeek, setCurrentWeek] = useState(new Date())

  const weekStart = startOfWeek(currentWeek, { weekStartsOn: 1 }) // Понедельник
  const weekDays = Array.from({ length: 7 }, (_, i) => addDays(weekStart, i))

  const weekStartDate = startOfDay(weekStart)
  const weekEndDate = addDays(weekStartDate, 7)

  // Проверяем, является ли пользователь администратором
  const isAdminUser = user?.roles?.some(role => 
    role.toLowerCase() === 'admin' || role.toLowerCase() === 'administrator'
  ) || false

  const { data: appointments = [], isLoading } = useQuery({
    queryKey: ['my-appointments-week', user?.staffId, isAdminUser, weekStartDate.toISOString()],
    queryFn: async () => {
      const allAppointments = await appointmentsService.getAll(weekStartDate, weekEndDate)
      // Если администратор - показываем все приемы, иначе фильтруем по staffId
      if (isAdminUser) {
        return allAppointments
      }
      return allAppointments.filter((apt: any) => String(apt.staffId) === String(user?.staffId))
    },
    enabled: isAdminUser || !!user?.staffId,
  })

  // Группируем приемы по дням
  const dayAppointments: DayAppointments[] = weekDays.map((day) => {
    const dayStart = startOfDay(day)
    const dayEnd = addDays(dayStart, 1)

    const dayApts = appointments.filter((apt: any) => {
      const aptDate = new Date(apt.scheduledDateTime)
      return aptDate >= dayStart && aptDate < dayEnd
    })

    return {
      date: day,
      scheduled: dayApts.filter((a: any) => a.status?.toLowerCase() === 'scheduled').length,
      completed: dayApts.filter((a: any) => a.status?.toLowerCase() === 'completed').length,
      inProgress: dayApts.filter((a: any) => a.status?.toLowerCase() === 'inprogress').length,
      cancelled: dayApts.filter((a: any) => a.status?.toLowerCase() === 'cancelled').length,
      total: dayApts.length,
    }
  })

  const handleDayClick = (date: Date) => {
    const dateStr = format(date, 'yyyy-MM-dd')
    navigate(`/schedule?date=${dateStr}`)
  }

  const handlePrevWeek = () => {
    setCurrentWeek(addWeeks(currentWeek, -1))
  }

  const handleNextWeek = () => {
    setCurrentWeek(addWeeks(currentWeek, 1))
  }

  const handleToday = () => {
    setCurrentWeek(new Date())
  }

  const getDayColor = (day: DayAppointments) => {
    if (day.cancelled > 0 && day.total === day.cancelled) return theme.palette.grey[400]
    if (day.completed === day.total && day.total > 0) return theme.palette.success.main
    if (day.inProgress > 0) return theme.palette.warning.main
    if (day.scheduled > 0) return theme.palette.primary.main
    return theme.palette.grey[300]
  }

  return (
    <Paper
      elevation={2}
        sx={{
          p: 2.5,
          borderRadius: 2,
          height: '100%',
          background: `linear-gradient(135deg, ${alpha(theme.palette.info.main, 0.05)} 0%, ${alpha(
            theme.palette.background.paper,
            1
          )} 100%)`,
        }}
    >
      <Stack direction="row" alignItems="center" spacing={1} sx={{ mb: 2 }}>
        <TodayIcon color="info" />
        <Typography variant="h6" fontWeight={700}>
          Календарь на неделю
        </Typography>
        <Box sx={{ ml: 'auto', display: 'flex', alignItems: 'center', gap: 1 }}>
          <IconButton size="small" onClick={handlePrevWeek}>
            <ChevronLeftIcon />
          </IconButton>
          <IconButton size="small" onClick={handleToday}>
            <TodayIcon />
          </IconButton>
          <IconButton size="small" onClick={handleNextWeek}>
            <ChevronRightIcon />
          </IconButton>
        </Box>
      </Stack>

      <Typography variant="body2" color="text.secondary" sx={{ mb: 1.5, textAlign: 'center' }}>
        {format(weekStart, 'd MMM', { locale: ru })} - {format(addDays(weekStart, 6), 'd MMM yyyy', { locale: ru })}
      </Typography>

      <Box
        sx={{
          display: 'grid',
          gridTemplateColumns: 'repeat(7, 1fr)',
          gap: 1,
        }}
      >
        {dayAppointments.map((day, index) => {
          const isCurrentDay = isToday(day.date)
          const dayColor = getDayColor(day)

          return (
            <Tooltip
              key={index}
              title={
                <Box>
                  <Typography variant="body2" fontWeight={600}>
                    {format(day.date, 'd MMMM yyyy', { locale: ru })}
                  </Typography>
                  <Typography variant="caption">
                    Всего: {day.total} | Запланировано: {day.scheduled} | Завершено: {day.completed}
                    {day.inProgress > 0 && ` | В процессе: ${day.inProgress}`}
                    {day.cancelled > 0 && ` | Отменено: ${day.cancelled}`}
                  </Typography>
                </Box>
              }
              arrow
            >
              <Box
                onClick={() => handleDayClick(day.date)}
                sx={{
                  p: 1.5,
                  borderRadius: 2,
                  border: `2px solid ${isCurrentDay ? theme.palette.primary.main : 'transparent'}`,
                  backgroundColor: isCurrentDay
                    ? alpha(theme.palette.primary.main, 0.1)
                    : alpha(dayColor, 0.1),
                  cursor: 'pointer',
                  transition: 'all 0.2s',
                  '&:hover': {
                    backgroundColor: alpha(dayColor, 0.2),
                    transform: 'translateY(-2px)',
                  },
                  display: 'flex',
                  flexDirection: 'column',
                  alignItems: 'center',
                  gap: 0.5,
                  minHeight: 70,
                }}
              >
                <Typography
                  variant="caption"
                  color="text.secondary"
                  sx={{ fontWeight: isCurrentDay ? 600 : 400 }}
                >
                  {format(day.date, 'EEE', { locale: ru })}
                </Typography>
                <Typography
                  variant="h6"
                  sx={{
                    fontWeight: isCurrentDay ? 700 : 500,
                    color: isCurrentDay ? 'primary.main' : 'text.primary',
                  }}
                >
                  {format(day.date, 'd')}
                </Typography>
                {day.total > 0 && (
                  <Chip
                    label={day.total}
                    size="small"
                    sx={{
                      height: 20,
                      fontSize: '0.7rem',
                      backgroundColor: dayColor,
                      color: 'white',
                      fontWeight: 600,
                    }}
                  />
                )}
              </Box>
            </Tooltip>
          )
        })}
      </Box>

      {/* Легенда */}
      <Stack direction="row" spacing={1} sx={{ mt: 2, justifyContent: 'center', flexWrap: 'wrap' }}>
        <Chip label="Запланировано" size="small" sx={{ bgcolor: theme.palette.primary.main, color: 'white' }} />
        <Chip label="Завершено" size="small" sx={{ bgcolor: theme.palette.success.main, color: 'white' }} />
        <Chip label="В процессе" size="small" sx={{ bgcolor: theme.palette.warning.main, color: 'white' }} />
        <Chip label="Отменено" size="small" sx={{ bgcolor: theme.palette.grey[400], color: 'white' }} />
      </Stack>
    </Paper>
  )
}

