import { useMemo } from 'react'
import {
  Box,
  Card,
  CardContent,
  Typography,
  Grid,
  LinearProgress,
  Chip,
  Stack,
  Divider,
  Paper,
} from '@mui/material'
import { AppointmentDto } from '@/services/appointments.service'
import { format, startOfWeek, endOfWeek, eachDayOfInterval, isSameDay } from 'date-fns'
import { ru } from 'date-fns/locale'
import CheckCircleIcon from '@mui/icons-material/CheckCircle'
import CancelIcon from '@mui/icons-material/Cancel'
import { BarChart, Bar, XAxis, YAxis, CartesianGrid, Tooltip, Legend, ResponsiveContainer } from 'recharts'

interface ScheduleWorkloadDashboardProps {
  appointments: AppointmentDto[]
  staff: Array<{ id: string; name: string; fullName?: string }>
  currentDate: Date
}

export const ScheduleWorkloadDashboard = ({
  appointments,
  staff,
  currentDate,
}: ScheduleWorkloadDashboardProps) => {
  // Вычисляем диапазон недели
  const weekRange = useMemo(() => {
    const start = startOfWeek(currentDate, { weekStartsOn: 1 })
    const end = endOfWeek(currentDate, { weekStartsOn: 1 })
    return { start, end, dates: eachDayOfInterval({ start, end }) }
  }, [currentDate])

  // Фильтруем назначения за неделю
  const weekAppointments = useMemo(() => {
    return appointments.filter((apt) => {
      const aptDate = new Date(apt.scheduledDateTime)
      return aptDate >= weekRange.start && aptDate <= weekRange.end
    })
  }, [appointments, weekRange])

  // Общая статистика за неделю
  const overallStats = useMemo(() => {
    const total = weekAppointments.length
    const totalHours = weekAppointments.reduce((sum, apt) => sum + apt.durationMinutes, 0) / 60
    const completed = weekAppointments.filter((apt) => apt.status.toLowerCase() === 'completed').length
    const cancelled = weekAppointments.filter((apt) => apt.status.toLowerCase() === 'cancelled').length
    const completionRate = total > 0 ? Math.round((completed / total) * 100) : 0
    
    // Средняя загрузка (предполагаем 8 часов в день, 5 дней в неделю = 40 часов)
    const totalWorkHours = staff.length * 40
    const utilization = totalWorkHours > 0 ? Math.round((totalHours / totalWorkHours) * 100) : 0

    return {
      total,
      totalHours: Math.round(totalHours * 10) / 10,
      utilization,
      completionRate,
      completed,
      cancelled,
    }
  }, [weekAppointments, staff.length])

  // Статистика по дням недели
  const dayStats = useMemo(() => {
    return weekRange.dates.map((date) => {
      const dayAppointments = weekAppointments.filter((apt) =>
        isSameDay(new Date(apt.scheduledDateTime), date)
      )
      const totalMinutes = dayAppointments.reduce((sum, apt) => sum + apt.durationMinutes, 0)
      const totalHours = totalMinutes / 60
      const workHours = staff.length * 8 // 8 часов в день на сотрудника
      const utilization = workHours > 0 ? Math.round((totalHours / workHours) * 100) : 0
      const uniqueStaff = new Set(dayAppointments.map((apt) => apt.staffId)).size

      return {
        date,
        dayName: format(date, 'EEEE', { locale: ru }),
        dayNumber: format(date, 'd'),
        count: dayAppointments.length,
        totalHours: Math.round(totalHours * 10) / 10,
        utilization,
        staffCount: uniqueStaff,
      }
    })
  }, [weekRange.dates, weekAppointments, staff.length])

  // Загруженность по сотрудникам
  const staffStats = useMemo(() => {
    return staff.map((s) => {
      const staffAppointments = weekAppointments.filter((apt) => apt.staffId === s.id)
      const totalMinutes = staffAppointments.reduce((sum, apt) => sum + apt.durationMinutes, 0)
      const totalHours = totalMinutes / 60
      const workHours = 40 // 40 часов в неделю
      const utilization = Math.round((totalHours / workHours) * 100)
      const completed = staffAppointments.filter((apt) => apt.status.toLowerCase() === 'completed').length
      const scheduled = staffAppointments.filter((apt) => apt.status.toLowerCase() === 'scheduled').length
      const cancelled = staffAppointments.filter((apt) => apt.status.toLowerCase() === 'cancelled').length
      const averageDuration = staffAppointments.length > 0
        ? Math.round(totalMinutes / staffAppointments.length)
        : 0

      return {
        staffId: s.id,
        staffName: s.fullName || s.name,
        utilization: Math.min(100, utilization),
        appointmentsCount: staffAppointments.length,
        totalHours: Math.round(totalHours * 10) / 10,
        averageDuration,
        completed,
        scheduled,
        cancelled,
      }
    }).sort((a, b) => b.utilization - a.utilization)
  }, [weekAppointments, staff])

  // Данные для графика загрузки по дням
  const chartData = dayStats.map((day) => ({
    name: day.dayName,
    'Загрузка (%)': day.utilization,
    'Назначений': day.count,
  }))

  const getUtilizationColor = (utilization: number): 'default' | 'primary' | 'warning' | 'error' => {
    if (utilization >= 90) return 'error'
    if (utilization >= 70) return 'warning'
    if (utilization >= 50) return 'primary'
    return 'default'
  }

  return (
    <Box>
      <Typography variant="h5" gutterBottom sx={{ mb: 3 }}>
        Аналитика загруженности расписания
      </Typography>

      {/* Общая статистика за неделю */}
      <Card sx={{ mb: 3 }}>
        <CardContent>
          <Typography variant="h6" gutterBottom>
            Общая статистика за неделю
          </Typography>
          <Divider sx={{ my: 2 }} />
          <Grid container spacing={3}>
            <Grid item xs={12} sm={6} md={3}>
              <Box>
                <Typography variant="body2" color="text.secondary" gutterBottom>
                  Всего назначений
                </Typography>
                <Typography variant="h4">{overallStats.total}</Typography>
              </Box>
            </Grid>
            <Grid item xs={12} sm={6} md={3}>
              <Box>
                <Typography variant="body2" color="text.secondary" gutterBottom>
                  Всего часов работы
                </Typography>
                <Typography variant="h4">{overallStats.totalHours}</Typography>
              </Box>
            </Grid>
            <Grid item xs={12} sm={6} md={3}>
              <Box>
                <Typography variant="body2" color="text.secondary" gutterBottom>
                  Средняя загрузка
                </Typography>
                <Typography variant="h4">{overallStats.utilization}%</Typography>
                <LinearProgress
                  variant="determinate"
                  value={overallStats.utilization}
                  color={getUtilizationColor(overallStats.utilization)}
                  sx={{ mt: 1, height: 8, borderRadius: 4 }}
                />
              </Box>
            </Grid>
            <Grid item xs={12} sm={6} md={3}>
              <Box>
                <Typography variant="body2" color="text.secondary" gutterBottom>
                  Процент завершения
                </Typography>
                <Typography variant="h4">{overallStats.completionRate}%</Typography>
                <Stack direction="row" spacing={1} sx={{ mt: 1 }}>
                  <Chip
                    icon={<CheckCircleIcon />}
                    label={`${overallStats.completed} завершено`}
                    color="success"
                    size="small"
                  />
                  <Chip
                    icon={<CancelIcon />}
                    label={`${overallStats.cancelled} отменено`}
                    color="error"
                    size="small"
                  />
                </Stack>
              </Box>
            </Grid>
          </Grid>
        </CardContent>
      </Card>

      {/* Загруженность по дням недели */}
      <Card sx={{ mb: 3 }}>
        <CardContent>
          <Typography variant="h6" gutterBottom>
            Загруженность по дням недели
          </Typography>
          <Divider sx={{ my: 2 }} />
          <Grid container spacing={2} sx={{ mb: 3 }}>
            {dayStats.map((day) => (
              <Grid item xs={12} sm={6} md={4} key={format(day.date, 'yyyy-MM-dd')}>
                <Card variant="outlined">
                  <CardContent>
                    <Stack spacing={1}>
                      <Typography variant="subtitle1" fontWeight="bold">
                        {day.dayName}
                      </Typography>
                      <Typography variant="caption" color="text.secondary">
                        {format(day.date, 'd MMMM yyyy', { locale: ru })}
                      </Typography>
                      <Box>
                        <LinearProgress
                          variant="determinate"
                          value={day.utilization}
                          color={getUtilizationColor(day.utilization)}
                          sx={{ height: 8, borderRadius: 4 }}
                        />
                        <Typography variant="body2" sx={{ mt: 0.5 }}>
                          {day.utilization}% загрузка
                        </Typography>
                      </Box>
                      <Stack direction="row" spacing={2} justifyContent="space-between">
                        <Box>
                          <Typography variant="caption" color="text.secondary">
                            Назначений
                          </Typography>
                          <Typography variant="body1" fontWeight="bold">
                            {day.count}
                          </Typography>
                        </Box>
                        <Box>
                          <Typography variant="caption" color="text.secondary">
                            Сотрудников
                          </Typography>
                          <Typography variant="body1" fontWeight="bold">
                            {day.staffCount}
                          </Typography>
                        </Box>
                        <Box>
                          <Typography variant="caption" color="text.secondary">
                            Часов
                          </Typography>
                          <Typography variant="body1" fontWeight="bold">
                            {day.totalHours}
                          </Typography>
                        </Box>
                      </Stack>
                    </Stack>
                  </CardContent>
                </Card>
              </Grid>
            ))}
          </Grid>
          
          {/* График загрузки */}
          <Box sx={{ mt: 3, height: 300 }}>
            <ResponsiveContainer width="100%" height="100%">
              <BarChart data={chartData}>
                <CartesianGrid strokeDasharray="3 3" />
                <XAxis dataKey="name" />
                <YAxis />
                <Tooltip />
                <Legend />
                <Bar dataKey="Загрузка (%)" fill="#1976d2" />
                <Bar dataKey="Назначений" fill="#2e7d32" />
              </BarChart>
            </ResponsiveContainer>
          </Box>
        </CardContent>
      </Card>

      {/* Загруженность по сотрудникам */}
      <Card>
        <CardContent>
          <Typography variant="h6" gutterBottom>
            Загруженность по сотрудникам
          </Typography>
          <Divider sx={{ my: 2 }} />
          <Grid container spacing={2}>
            {staffStats.map((stat) => (
              <Grid item xs={12} sm={6} md={4} key={stat.staffId}>
                <Card variant="outlined">
                  <CardContent>
                    <Stack spacing={1}>
                      <Typography variant="subtitle1" fontWeight="bold">
                        {stat.staffName}
                      </Typography>
                      <Box>
                        <Stack direction="row" justifyContent="space-between" alignItems="center" sx={{ mb: 0.5 }}>
                          <Typography variant="body2" color="text.secondary">
                            Загрузка
                          </Typography>
                          <Chip
                            label={`${stat.utilization}%`}
                            color={getUtilizationColor(stat.utilization)}
                            size="small"
                          />
                        </Stack>
                        <LinearProgress
                          variant="determinate"
                          value={stat.utilization}
                          color={getUtilizationColor(stat.utilization)}
                          sx={{ height: 6, borderRadius: 3 }}
                        />
                      </Box>
                      <Divider />
                      <Stack spacing={0.5}>
                        <Stack direction="row" justifyContent="space-between">
                          <Typography variant="caption" color="text.secondary">
                            Назначений:
                          </Typography>
                          <Typography variant="body2" fontWeight="bold">
                            {stat.appointmentsCount}
                          </Typography>
                        </Stack>
                        <Stack direction="row" justifyContent="space-between">
                          <Typography variant="caption" color="text.secondary">
                            Часов:
                          </Typography>
                          <Typography variant="body2" fontWeight="bold">
                            {stat.totalHours}
                          </Typography>
                        </Stack>
                        <Stack direction="row" justifyContent="space-between">
                          <Typography variant="caption" color="text.secondary">
                            Средняя длительность:
                          </Typography>
                          <Typography variant="body2" fontWeight="bold">
                            {stat.averageDuration} мин
                          </Typography>
                        </Stack>
                      </Stack>
                      <Divider />
                      <Stack direction="row" spacing={1} flexWrap="wrap">
                        <Chip
                          icon={<CheckCircleIcon />}
                          label={stat.completed}
                          color="success"
                          size="small"
                          variant="outlined"
                        />
                        <Chip
                          label={stat.scheduled}
                          color="primary"
                          size="small"
                          variant="outlined"
                        />
                        <Chip
                          icon={<CancelIcon />}
                          label={stat.cancelled}
                          color="error"
                          size="small"
                          variant="outlined"
                        />
                      </Stack>
                    </Stack>
                  </CardContent>
                </Card>
              </Grid>
            ))}
          </Grid>
        </CardContent>
      </Card>
    </Box>
  )
}

