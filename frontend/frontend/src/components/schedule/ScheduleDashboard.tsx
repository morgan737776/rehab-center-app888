import { Box, Grid, Card, CardContent, Typography, Paper, LinearProgress, Chip, Stack } from '@mui/material'
import { useMemo } from 'react'
import { AppointmentDto } from '@/services/appointments.service'
import { format, startOfWeek, endOfWeek, eachDayOfInterval, isSameDay } from 'date-fns'
import { ru } from 'date-fns/locale'
import TrendingUpIcon from '@mui/icons-material/TrendingUp'
import TrendingDownIcon from '@mui/icons-material/TrendingDown'
import PeopleIcon from '@mui/icons-material/People'
import AccessTimeIcon from '@mui/icons-material/AccessTime'
import CheckCircleIcon from '@mui/icons-material/CheckCircle'
import CancelIcon from '@mui/icons-material/Cancel'

interface ScheduleDashboardProps {
  appointments: AppointmentDto[]
  staff: any[]
  currentDate: Date
}

export const ScheduleDashboard = ({ appointments, staff, currentDate }: ScheduleDashboardProps) => {
  const stats = useMemo(() => {
    const weekStart = startOfWeek(currentDate, { weekStartsOn: 1 })
    const weekEnd = endOfWeek(currentDate, { weekStartsOn: 1 })
    const weekDays = eachDayOfInterval({ start: weekStart, end: weekEnd })
    
    const weekAppointments = appointments.filter((apt) => {
      const aptDate = new Date(apt.scheduledDateTime)
      return aptDate >= weekStart && aptDate <= weekEnd
    })

    // Загрузка специалистов
    const staffUtilization = staff.map((s) => {
      const staffAppointments = weekAppointments.filter((apt) => apt.staffId === s.id)
      const totalMinutes = staffAppointments.reduce((sum, apt) => sum + apt.durationMinutes, 0)
      const workHours = weekDays.length * 8 // 8 часов в день
      const utilizationPercent = Math.min(100, (totalMinutes / (workHours * 60)) * 100)
      
      return {
        staffId: s.id,
        staffName: s.fullName || `${s.firstName} ${s.lastName}`,
        utilizationPercent: Math.round(utilizationPercent),
        appointmentsCount: staffAppointments.length,
        freeTime: workHours * 60 - totalMinutes,
      }
    }).sort((a, b) => b.utilizationPercent - a.utilizationPercent)

    // Статистика по дням недели
    const dayStats = weekDays.map((day) => {
      const dayAppointments = weekAppointments.filter((apt) =>
        isSameDay(new Date(apt.scheduledDateTime), day)
      )
      return {
        date: day,
        count: dayAppointments.length,
        completed: dayAppointments.filter((a) => a.status.toLowerCase() === 'completed').length,
        cancelled: dayAppointments.filter((a) => a.status.toLowerCase() === 'cancelled').length,
      }
    })

    // Эффективность
    const total = appointments.length
    const completed = appointments.filter((a) => a.status.toLowerCase() === 'completed').length
    const cancelled = appointments.filter((a) => a.status.toLowerCase() === 'cancelled').length
    const inProgress = appointments.filter((a) => a.status.toLowerCase() === 'inprogress').length
    
    const averageDuration = appointments.length > 0
      ? Math.round(
          appointments.reduce((sum, apt) => sum + apt.durationMinutes, 0) / appointments.length
        )
      : 0

    const completionRate = total > 0 ? Math.round((completed / total) * 100) : 0
    const cancellationRate = total > 0 ? Math.round((cancelled / total) * 100) : 0

    return {
      staffUtilization,
      dayStats,
      efficiency: {
        averageDuration,
        completionRate,
        cancellationRate,
        total,
        completed,
        cancelled,
        inProgress,
      },
    }
  }, [appointments, staff, currentDate])

  return (
    <Box sx={{ mb: 3 }}>
      <Typography variant="h6" gutterBottom sx={{ mb: 2 }}>
        Аналитика расписания
      </Typography>

      <Grid container spacing={2}>
        {/* Загрузка специалистов */}
        <Grid item xs={12} md={6}>
          <Card>
            <CardContent>
              <Typography variant="subtitle1" fontWeight="bold" gutterBottom>
                Загрузка специалистов
              </Typography>
              <Stack spacing={1} sx={{ mt: 2 }}>
                {stats.staffUtilization.slice(0, 5).map((staff) => (
                  <Box key={staff.staffId}>
                    <Box sx={{ display: 'flex', justifyContent: 'space-between', mb: 0.5 }}>
                      <Typography variant="body2" noWrap sx={{ flex: 1, mr: 1 }}>
                        {staff.staffName}
                      </Typography>
                      <Typography variant="body2" fontWeight="bold">
                        {staff.utilizationPercent}%
                      </Typography>
                    </Box>
                    <LinearProgress
                      variant="determinate"
                      value={staff.utilizationPercent}
                      color={staff.utilizationPercent > 80 ? 'error' : staff.utilizationPercent > 60 ? 'warning' : 'success'}
                      sx={{ height: 8, borderRadius: 1 }}
                    />
                    <Typography variant="caption" color="text.secondary">
                      {staff.appointmentsCount} назначений • {Math.round(staff.freeTime / 60)}ч свободно
                    </Typography>
                  </Box>
                ))}
              </Stack>
            </CardContent>
          </Card>
        </Grid>

        {/* Статистика по дням */}
        <Grid item xs={12} md={6}>
          <Card>
            <CardContent>
              <Typography variant="subtitle1" fontWeight="bold" gutterBottom>
                Назначения по дням недели
              </Typography>
              <Stack spacing={1} sx={{ mt: 2 }}>
                {stats.dayStats.map((day) => (
                  <Box key={day.date.toString()}>
                    <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', mb: 0.5 }}>
                      <Typography variant="body2" fontWeight="medium">
                        {format(day.date, 'EEEE, d MMM', { locale: ru })}
                      </Typography>
                      <Chip label={day.count} size="small" color="primary" />
                    </Box>
                    <Box sx={{ display: 'flex', gap: 1, mt: 0.5 }}>
                      {day.completed > 0 && (
                        <Chip
                          icon={<CheckCircleIcon />}
                          label={`${day.completed} завершено`}
                          size="small"
                          color="success"
                          variant="outlined"
                        />
                      )}
                      {day.cancelled > 0 && (
                        <Chip
                          icon={<CancelIcon />}
                          label={`${day.cancelled} отменено`}
                          size="small"
                          color="error"
                          variant="outlined"
                        />
                      )}
                    </Box>
                  </Box>
                ))}
              </Stack>
            </CardContent>
          </Card>
        </Grid>

        {/* Эффективность */}
        <Grid item xs={12}>
          <Card>
            <CardContent>
              <Typography variant="subtitle1" fontWeight="bold" gutterBottom>
                Эффективность расписания
              </Typography>
              <Grid container spacing={2} sx={{ mt: 1 }}>
                <Grid item xs={12} sm={6} md={3}>
                  <Paper sx={{ p: 2, textAlign: 'center', bgcolor: 'primary.light' }}>
                    <AccessTimeIcon sx={{ fontSize: 32, color: 'primary.main', mb: 1 }} />
                    <Typography variant="h4" color="primary.main" fontWeight="bold">
                      {stats.efficiency.averageDuration}
                    </Typography>
                    <Typography variant="caption" color="text.secondary">
                      Средняя длительность (мин)
                    </Typography>
                  </Paper>
                </Grid>
                <Grid item xs={12} sm={6} md={3}>
                  <Paper sx={{ p: 2, textAlign: 'center', bgcolor: 'success.light' }}>
                    <CheckCircleIcon sx={{ fontSize: 32, color: 'success.main', mb: 1 }} />
                    <Typography variant="h4" color="success.main" fontWeight="bold">
                      {stats.efficiency.completionRate}%
                    </Typography>
                    <Typography variant="caption" color="text.secondary">
                      Процент завершения
                    </Typography>
                  </Paper>
                </Grid>
                <Grid item xs={12} sm={6} md={3}>
                  <Paper sx={{ p: 2, textAlign: 'center', bgcolor: 'error.light' }}>
                    <CancelIcon sx={{ fontSize: 32, color: 'error.main', mb: 1 }} />
                    <Typography variant="h4" color="error.main" fontWeight="bold">
                      {stats.efficiency.cancellationRate}%
                    </Typography>
                    <Typography variant="caption" color="text.secondary">
                      Процент отмен
                    </Typography>
                  </Paper>
                </Grid>
                <Grid item xs={12} sm={6} md={3}>
                  <Paper sx={{ p: 2, textAlign: 'center', bgcolor: 'info.light' }}>
                    <PeopleIcon sx={{ fontSize: 32, color: 'info.main', mb: 1 }} />
                    <Typography variant="h4" color="info.main" fontWeight="bold">
                      {stats.efficiency.total}
                    </Typography>
                    <Typography variant="caption" color="text.secondary">
                      Всего назначений
                    </Typography>
                  </Paper>
                </Grid>
              </Grid>
            </CardContent>
          </Card>
        </Grid>
      </Grid>
    </Box>
  )
}

