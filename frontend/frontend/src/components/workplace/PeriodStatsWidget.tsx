import React, { useState } from 'react'
import {
  Paper,
  Typography,
  Box,
  Stack,
  alpha,
  useTheme,
  CircularProgress,
  Tabs,
  Tab,
  Chip,
  Grid,
  Card,
  CardContent,
  LinearProgress,
} from '@mui/material'
import { useQuery } from '@tanstack/react-query'
import TrendingUpIcon from '@mui/icons-material/TrendingUp'
import TrendingDownIcon from '@mui/icons-material/TrendingDown'
import { format, startOfDay, endOfDay, startOfWeek, endOfWeek, startOfMonth, endOfMonth, subDays, subWeeks, subMonths } from 'date-fns'
import { ru } from 'date-fns/locale'
import { appointmentsService } from '@/services/appointments.service'
import { clinicalDocumentsService } from '@/services/clinical/clinicalDocuments.service'
import { useAuthStore } from '@/stores/authStore'
import { queryKeys } from '@/config/queryKeys'

type Period = 'today' | 'week' | 'month' | 'quarter' | 'year'

interface PeriodStats {
  totalAppointments: number
  completedAppointments: number
  completionRate: number
  totalDocuments: number
  signedDocuments: number
  signingRate: number
  averageAppointmentDuration: number
  uniquePatients: number
  comparison?: {
    appointmentsChange: number
    documentsChange: number
  }
}

export const PeriodStatsWidget = () => {
  const theme = useTheme()
  const { user } = useAuthStore()
  const [selectedPeriod, setSelectedPeriod] = useState<Period>('week')

  const getPeriodDates = (period: Period) => {
    const now = new Date()
    switch (period) {
      case 'today':
        return { start: startOfDay(now), end: endOfDay(now) }
      case 'week':
        return { start: startOfWeek(now, { weekStartsOn: 1 }), end: endOfWeek(now, { weekStartsOn: 1 }) }
      case 'month':
        return { start: startOfMonth(now), end: endOfMonth(now) }
      case 'quarter': {
        const quarter = Math.floor(now.getMonth() / 3)
        const quarterStart = new Date(now.getFullYear(), quarter * 3, 1)
        const quarterEnd = new Date(now.getFullYear(), (quarter + 1) * 3, 0, 23, 59, 59)
        return { start: quarterStart, end: quarterEnd }
      }
      case 'year':
        return { start: new Date(now.getFullYear(), 0, 1), end: new Date(now.getFullYear(), 11, 31, 23, 59, 59) }
      default:
        return { start: startOfWeek(now), end: endOfWeek(now) }
    }
  }

  const getPreviousPeriodDates = (period: Period) => {
    const now = new Date()
    switch (period) {
      case 'today':
        return { start: startOfDay(subDays(now, 1)), end: endOfDay(subDays(now, 1)) }
      case 'week':
        return { start: startOfWeek(subWeeks(now, 1), { weekStartsOn: 1 }), end: endOfWeek(subWeeks(now, 1), { weekStartsOn: 1 }) }
      case 'month':
        return { start: startOfMonth(subMonths(now, 1)), end: endOfMonth(subMonths(now, 1)) }
      default:
        return { start: startOfWeek(subWeeks(now, 1)), end: endOfWeek(subWeeks(now, 1)) }
    }
  }

  const { start, end } = getPeriodDates(selectedPeriod)
  const prevPeriod = getPreviousPeriodDates(selectedPeriod)

  // Проверяем, является ли пользователь администратором
  const isAdminUser = user?.roles?.some(role => 
    role.toLowerCase() === 'admin' || role.toLowerCase() === 'administrator'
  ) || false

  const { data: appointments = [], isLoading: appointmentsLoading } = useQuery({
    queryKey: ['my-appointments-period', user?.staffId, isAdminUser, start.toISOString(), end.toISOString()],
    queryFn: async () => {
      const allAppointments = await appointmentsService.getAll(start, end)
      console.log('PeriodStatsWidget - user?.staffId:', user?.staffId)
      console.log('PeriodStatsWidget - isAdminUser:', isAdminUser)
      console.log('PeriodStatsWidget - allAppointments:', allAppointments.length)
      // Если администратор - показываем все приемы, иначе фильтруем по staffId
      if (isAdminUser) {
        return allAppointments
      }
      const filtered = allAppointments.filter((apt: any) => String(apt.staffId) === String(user?.staffId))
      console.log('PeriodStatsWidget - filtered:', filtered.length)
      return filtered
    },
    enabled: isAdminUser || !!user?.staffId,
  })

  const { data: prevAppointments = [] } = useQuery({
    queryKey: ['my-appointments-period-prev', user?.staffId, isAdminUser, prevPeriod.start.toISOString(), prevPeriod.end.toISOString()],
    queryFn: async () => {
      const allAppointments = await appointmentsService.getAll(prevPeriod.start, prevPeriod.end)
      // Если администратор - показываем все приемы, иначе фильтруем по staffId
      if (isAdminUser) {
        return allAppointments
      }
      return allAppointments.filter((apt: any) => String(apt.staffId) === String(user?.staffId))
    },
    enabled: isAdminUser || !!user?.staffId,
  })

  const { data: documents = [], isLoading: documentsLoading } = useQuery({
    queryKey: queryKeys.workplace.period(user?.staffId, isAdminUser),
    queryFn: async () => {
      return await clinicalDocumentsService.getAll({
        staffId: user?.staffId,
        dateFrom: start.toISOString(),
        dateTo: end.toISOString(),
      })
    },
    enabled: !!user?.staffId,
  })

  const { data: prevDocuments = [] } = useQuery({
    queryKey: [...queryKeys.workplace.period(user?.staffId, isAdminUser), 'prev', prevPeriod.start.toISOString(), prevPeriod.end.toISOString()] as const,
    queryFn: async () => {
      return await clinicalDocumentsService.getAll({
        staffId: user?.staffId,
        dateFrom: prevPeriod.start.toISOString(),
        dateTo: prevPeriod.end.toISOString(),
      })
    },
    enabled: !!user?.staffId,
  })

  const isLoading = appointmentsLoading || documentsLoading

  const stats: PeriodStats = React.useMemo(() => {
    const completed = appointments.filter((apt: any) => apt.status?.toLowerCase() === 'completed').length
    const total = appointments.length
    const signed = documents.filter((doc: any) => doc.isSigned).length
    const totalDocs = documents.length

    const uniquePatients = new Set(appointments.map((apt: any) => apt.patientId)).size

    const totalDuration = appointments.reduce((sum: number, apt: any) => {
      return sum + (apt.durationMinutes || 0)
    }, 0)
    const avgDuration = total > 0 ? totalDuration / total : 0

    const prevCompleted = prevAppointments.filter((apt: any) => apt.status?.toLowerCase() === 'completed').length
    const prevTotal = prevAppointments.length
    const prevSigned = prevDocuments.filter((doc: any) => doc.isSigned).length
    const prevTotalDocs = prevDocuments.length

    const appointmentsChange = prevTotal > 0 ? ((total - prevTotal) / prevTotal) * 100 : 0
    const documentsChange = prevTotalDocs > 0 ? ((totalDocs - prevTotalDocs) / prevTotalDocs) * 100 : 0

    return {
      totalAppointments: total,
      completedAppointments: completed,
      completionRate: total > 0 ? (completed / total) * 100 : 0,
      totalDocuments: totalDocs,
      signedDocuments: signed,
      signingRate: totalDocs > 0 ? (signed / totalDocs) * 100 : 0,
      averageAppointmentDuration: avgDuration,
      uniquePatients,
      comparison: {
        appointmentsChange,
        documentsChange,
      },
    }
  }, [appointments, documents, prevAppointments, prevDocuments])

  const getPeriodLabel = (period: Period) => {
    switch (period) {
      case 'today':
        return 'Сегодня'
      case 'week':
        return 'Неделя'
      case 'month':
        return 'Месяц'
      case 'quarter':
        return 'Квартал'
      case 'year':
        return 'Год'
      default:
        return period
    }
  }

  return (
    <Paper
      elevation={2}
      sx={{
        p: 2.5,
        borderRadius: 2,
        background: `linear-gradient(135deg, ${alpha(theme.palette.primary.main, 0.05)} 0%, ${alpha(
          theme.palette.background.paper,
          1
        )} 100%)`,
      }}
    >
      <Stack direction="row" alignItems="center" spacing={1} sx={{ mb: 2 }}>
        <TrendingUpIcon color="primary" />
        <Typography variant="h6" fontWeight={700}>
          Статистика за период
        </Typography>
      </Stack>

      <Tabs
        value={selectedPeriod}
        onChange={(_, newValue) => setSelectedPeriod(newValue)}
        variant="scrollable"
        scrollButtons="auto"
        sx={{ mb: 2 }}
      >
        <Tab label="Сегодня" value="today" />
        <Tab label="Неделя" value="week" />
        <Tab label="Месяц" value="month" />
        <Tab label="Квартал" value="quarter" />
        <Tab label="Год" value="year" />
      </Tabs>

      {isLoading ? (
        <Box sx={{ display: 'flex', justifyContent: 'center', py: 4 }}>
          <CircularProgress />
        </Box>
      ) : (
        <Grid container spacing={2}>
          {/* Приемы */}
          <Grid item xs={12} sm={6}>
            <Card>
              <CardContent>
                <Stack direction="row" justifyContent="space-between" alignItems="center" sx={{ mb: 1 }}>
                  <Typography variant="body2" color="text.secondary">
                    Приемы
                  </Typography>
                  {stats.comparison && (
                    <Chip
                      icon={
                        stats.comparison.appointmentsChange >= 0 ? (
                          <TrendingUpIcon fontSize="small" />
                        ) : (
                          <TrendingDownIcon fontSize="small" />
                        )
                      }
                      label={`${stats.comparison.appointmentsChange >= 0 ? '+' : ''}${stats.comparison.appointmentsChange.toFixed(0)}%`}
                      size="small"
                      color={stats.comparison.appointmentsChange >= 0 ? 'success' : 'error'}
                    />
                  )}
                </Stack>
                <Typography variant="h4" fontWeight={700}>
                  {stats.completedAppointments} / {stats.totalAppointments}
                </Typography>
                <LinearProgress
                  variant="determinate"
                  value={stats.completionRate}
                  sx={{ mt: 1, height: 8, borderRadius: 4 }}
                />
                <Typography variant="caption" color="text.secondary" sx={{ mt: 0.5 }}>
                  {stats.completionRate.toFixed(0)}% завершено
                </Typography>
              </CardContent>
            </Card>
          </Grid>

          {/* Документы */}
          <Grid item xs={12} sm={6}>
            <Card>
              <CardContent>
                <Stack direction="row" justifyContent="space-between" alignItems="center" sx={{ mb: 1 }}>
                  <Typography variant="body2" color="text.secondary">
                    Документы
                  </Typography>
                  {stats.comparison && (
                    <Chip
                      icon={
                        stats.comparison.documentsChange >= 0 ? (
                          <TrendingUpIcon fontSize="small" />
                        ) : (
                          <TrendingDownIcon fontSize="small" />
                        )
                      }
                      label={`${stats.comparison.documentsChange >= 0 ? '+' : ''}${stats.comparison.documentsChange.toFixed(0)}%`}
                      size="small"
                      color={stats.comparison.documentsChange >= 0 ? 'success' : 'error'}
                    />
                  )}
                </Stack>
                <Typography variant="h4" fontWeight={700}>
                  {stats.signedDocuments} / {stats.totalDocuments}
                </Typography>
                <LinearProgress
                  variant="determinate"
                  value={stats.signingRate}
                  color="warning"
                  sx={{ mt: 1, height: 8, borderRadius: 4 }}
                />
                <Typography variant="caption" color="text.secondary" sx={{ mt: 0.5 }}>
                  {stats.signingRate.toFixed(0)}% подписано
                </Typography>
              </CardContent>
            </Card>
          </Grid>

          {/* Дополнительные метрики */}
          <Grid item xs={12} sm={6}>
            <Card>
              <CardContent>
                <Typography variant="body2" color="text.secondary" sx={{ mb: 1 }}>
                  Среднее время приема
                </Typography>
                <Typography variant="h5" fontWeight={600}>
                  {stats.averageAppointmentDuration.toFixed(0)} мин
                </Typography>
              </CardContent>
            </Card>
          </Grid>

          <Grid item xs={12} sm={6}>
            <Card>
              <CardContent>
                <Typography variant="body2" color="text.secondary" sx={{ mb: 1 }}>
                  Уникальных пациентов
                </Typography>
                <Typography variant="h5" fontWeight={600}>
                  {stats.uniquePatients}
                </Typography>
              </CardContent>
            </Card>
          </Grid>
        </Grid>
      )}
    </Paper>
  )
}

