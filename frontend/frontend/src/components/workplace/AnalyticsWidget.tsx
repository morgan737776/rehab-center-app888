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
  Card,
  CardContent,
  Chip,
  Grid,
} from '@mui/material'
import { useQuery } from '@tanstack/react-query'
import TrendingUpIcon from '@mui/icons-material/TrendingUp'
import { appointmentsService } from '@/services/appointments.service'
import { clinicalDocumentsService } from '@/services/clinical/clinicalDocuments.service'
import { useAuthStore } from '@/stores/authStore'
import { format, startOfWeek, endOfWeek, subWeeks, eachDayOfInterval } from 'date-fns'
import { ru } from 'date-fns/locale'
import { queryKeys } from '@/config/queryKeys'

interface AnalyticsData {
  appointmentsByDay: Array<{ date: string; count: number }>
  documentsByDay: Array<{ date: string; count: number }>
  averageAppointmentDuration: number
  documentsPerDay: number
  appointmentsPerDay: number
  efficiencyTrend: 'up' | 'down' | 'stable'
}

export const AnalyticsWidget = () => {
  const theme = useTheme()
  const { user } = useAuthStore()
  const [timeframe, setTimeframe] = useState<'week' | 'month'>('week')

  // Правильно вычисляем диапазон дат с нормализацией времени
  const { startDate, endDate } = React.useMemo(() => {
    const now = new Date()
    let start: Date
    let end: Date

    if (timeframe === 'week') {
      start = startOfWeek(now, { weekStartsOn: 1 })
      end = endOfWeek(now, { weekStartsOn: 1 })
    } else {
      start = new Date(now.getFullYear(), now.getMonth(), 1)
      end = new Date(now.getFullYear(), now.getMonth() + 1, 0)
    }

    // Нормализуем время для стабильности
    start.setHours(0, 0, 0, 0)
    end.setHours(23, 59, 59, 999)

    return { startDate: start, endDate: end }
  }, [timeframe])

  // Проверяем, является ли пользователь администратором
  const isAdminUser = user?.roles?.some(role => 
    role.toLowerCase() === 'admin' || role.toLowerCase() === 'administrator'
  ) || false

  const { data: appointments = [], isLoading: appointmentsLoading } = useQuery({
    queryKey: ['my-appointments-analytics', user?.staffId, isAdminUser, startDate.toISOString(), endDate.toISOString()],
    queryFn: async () => {
      try {
        const allAppointments = await appointmentsService.getAll(startDate, endDate)
        console.log('[AnalyticsWidget] Всего appointments получено:', allAppointments.length)
        console.log('[AnalyticsWidget] user?.staffId:', user?.staffId, typeof user?.staffId)
        
        // Если администратор - показываем все приемы, иначе фильтруем по staffId
        if (isAdminUser) {
          console.log('[AnalyticsWidget] Администратор - возвращаем все приемы')
          return allAppointments
        }
        
        if (!user?.staffId) {
          console.warn('[AnalyticsWidget] user?.staffId отсутствует!')
          return []
        }
        
        // Фильтруем по staffId (используем String для надежного сравнения GUID)
        const filtered = allAppointments.filter((apt: any) => {
          const aptStaffId = apt.staffId?.toString() || apt.staffId
          const userStaffId = user.staffId?.toString() || user.staffId
          const match = String(aptStaffId) === String(userStaffId)
          if (!match && allAppointments.length > 0 && allAppointments.indexOf(apt) === 0) {
            console.log('[AnalyticsWidget] Первый appointment:', {
              aptStaffId,
              userStaffId,
              match,
              aptStaffIdType: typeof aptStaffId,
              userStaffIdType: typeof userStaffId
            })
          }
          return match
        })
        
        console.log('[AnalyticsWidget] Отфильтровано appointments:', filtered.length)
        return filtered
      } catch (error) {
        console.error('[AnalyticsWidget] Ошибка загрузки appointments:', error)
        return []
      }
    },
    enabled: isAdminUser || !!user?.staffId,
  })

  const { data: documents = [], isLoading: documentsLoading } = useQuery({
    queryKey: queryKeys.workplace.analytics(user?.staffId, isAdminUser, startDate.toISOString(), endDate.toISOString()),
    queryFn: async () => {
      try {
        // Если администратор - получаем все документы, иначе фильтруем по staffId
        let result: any[] = []
        if (isAdminUser) {
          result = await clinicalDocumentsService.getAll({
            dateFrom: startDate.toISOString(),
            dateTo: endDate.toISOString(),
          })
        } else {
          result = await clinicalDocumentsService.getAll({
            staffId: user?.staffId,
            dateFrom: startDate.toISOString(),
            dateTo: endDate.toISOString(),
          })
        }
        console.log('[AnalyticsWidget] Документы получены:', result.length, {
          staffId: user?.staffId,
          isAdminUser,
          dateFrom: startDate.toISOString(),
          dateTo: endDate.toISOString()
        })
        return Array.isArray(result) ? result : []
      } catch (error) {
        console.error('[AnalyticsWidget] Ошибка загрузки документов:', error)
        return []
      }
    },
    enabled: (isAdminUser || !!user?.staffId) && !!startDate && !!endDate,
  })

  const isLoading = appointmentsLoading || documentsLoading

  const analyticsData: AnalyticsData = React.useMemo(() => {
    const days = eachDayOfInterval({ start: startDate, end: endDate })
    
    const appointmentsByDay = days.map((day) => {
      const dayStart = new Date(day)
      dayStart.setHours(0, 0, 0, 0)
      const dayEnd = new Date(day)
      dayEnd.setHours(23, 59, 59, 999)

      const count = appointments.filter((apt: any) => {
        if (!apt.scheduledDateTime) return false
        try {
          const aptDate = new Date(apt.scheduledDateTime)
          if (isNaN(aptDate.getTime())) return false
          // Сравниваем только даты (без времени) для надежности
          const aptDateOnly = new Date(aptDate.getFullYear(), aptDate.getMonth(), aptDate.getDate())
          const dayDateOnly = new Date(day.getFullYear(), day.getMonth(), day.getDate())
          return aptDateOnly.getTime() === dayDateOnly.getTime()
        } catch (error) {
          console.warn('[AnalyticsWidget] Ошибка обработки даты appointment:', apt.scheduledDateTime, error)
          return false
        }
      }).length

      return {
        date: format(day, 'yyyy-MM-dd'),
        count,
      }
    })

    const documentsByDay = days.map((day) => {
      const dayStart = new Date(day)
      dayStart.setHours(0, 0, 0, 0)
      const dayEnd = new Date(day)
      dayEnd.setHours(23, 59, 59, 999)

      const count = documents.filter((doc: any) => {
        // Используем examinationDate как приоритетное поле (как в ActivityHistoryWidget)
        const timestamp = doc.examinationDate || doc.createdAt || doc.createdDate || doc.dateCreated
        if (!timestamp) return false
        try {
          const docDate = new Date(timestamp)
          if (isNaN(docDate.getTime())) return false
          // Сравниваем только даты (без времени) для надежности
          const docDateOnly = new Date(docDate.getFullYear(), docDate.getMonth(), docDate.getDate())
          const dayDateOnly = new Date(day.getFullYear(), day.getMonth(), day.getDate())
          return docDateOnly.getTime() === dayDateOnly.getTime()
        } catch (error) {
          console.warn('[AnalyticsWidget] Ошибка обработки даты документа:', timestamp, error)
          return false
        }
      }).length

      return {
        date: format(day, 'yyyy-MM-dd'),
        count,
      }
    })

    const totalDuration = appointments.reduce((sum: number, apt: any) => {
      return sum + (apt.durationMinutes || 0)
    }, 0)
    const avgDuration = appointments.length > 0 ? totalDuration / appointments.length : 0

    const totalDays = days.length
    const docsPerDay = totalDays > 0 ? documents.length / totalDays : 0
    const aptsPerDay = totalDays > 0 ? appointments.length / totalDays : 0

    // Определяем тренд эффективности (упрощенная логика)
    const recentDays = appointmentsByDay.slice(-3)
    const earlierDays = appointmentsByDay.slice(-6, -3)
    const recentAvg = recentDays.reduce((sum, d) => sum + d.count, 0) / recentDays.length
    const earlierAvg = earlierDays.reduce((sum, d) => sum + d.count, 0) / earlierDays.length

    let efficiencyTrend: 'up' | 'down' | 'stable' = 'stable'
    if (recentAvg > earlierAvg * 1.1) efficiencyTrend = 'up'
    else if (recentAvg < earlierAvg * 0.9) efficiencyTrend = 'down'

    const result = {
      appointmentsByDay,
      documentsByDay,
      averageAppointmentDuration: avgDuration,
      documentsPerDay: docsPerDay,
      appointmentsPerDay: aptsPerDay,
      efficiencyTrend,
    }

    // Логирование для отладки (только в dev режиме)
    if (process.env.NODE_ENV === 'development') {
      console.log('[AnalyticsWidget] Данные аналитики:', {
        totalAppointments: appointments.length,
        totalDocuments: documents.length,
        appointmentsByDay: appointmentsByDay.map(d => `${d.date}: ${d.count}`).join(', '),
        documentsByDay: documentsByDay.map(d => `${d.date}: ${d.count}`).join(', '),
        avgDuration: avgDuration.toFixed(1),
        docsPerDay: docsPerDay.toFixed(1),
        aptsPerDay: aptsPerDay.toFixed(1),
        dateRange: `${startDate.toISOString()} - ${endDate.toISOString()}`,
      })
    }

    return result
  }, [appointments, documents, startDate, endDate])

  const maxAppointments = Math.max(...analyticsData.appointmentsByDay.map((d) => d.count), 1)
  const maxDocuments = Math.max(...analyticsData.documentsByDay.map((d) => d.count), 1)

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
          Аналитика и тренды
        </Typography>
      </Stack>

      <Tabs
        value={timeframe}
        onChange={(_, newValue) => setTimeframe(newValue)}
        sx={{ mb: 2 }}
      >
        <Tab label="Неделя" value="week" />
        <Tab label="Месяц" value="month" />
      </Tabs>

      {isLoading ? (
        <Box sx={{ display: 'flex', justifyContent: 'center', py: 4 }}>
          <CircularProgress />
        </Box>
      ) : (
        <Grid container spacing={2}>
          {/* Метрики */}
          <Grid item xs={12} sm={6} md={3}>
            <Card>
              <CardContent>
                <Typography variant="body2" color="text.secondary" gutterBottom>
                  Среднее время приема
                </Typography>
                <Typography variant="h5" fontWeight={700}>
                  {analyticsData.averageAppointmentDuration.toFixed(0)} мин
                </Typography>
              </CardContent>
            </Card>
          </Grid>

          <Grid item xs={12} sm={6} md={3}>
            <Card>
              <CardContent>
                <Typography variant="body2" color="text.secondary" gutterBottom>
                  Приемов в день
                </Typography>
                <Typography variant="h5" fontWeight={700}>
                  {analyticsData.appointmentsPerDay.toFixed(1)}
                </Typography>
              </CardContent>
            </Card>
          </Grid>

          <Grid item xs={12} sm={6} md={3}>
            <Card>
              <CardContent>
                <Typography variant="body2" color="text.secondary" gutterBottom>
                  Документов в день
                </Typography>
                <Typography variant="h5" fontWeight={700}>
                  {analyticsData.documentsPerDay.toFixed(1)}
                </Typography>
              </CardContent>
            </Card>
          </Grid>

          <Grid item xs={12} sm={6} md={3}>
            <Card>
              <CardContent>
                <Typography variant="body2" color="text.secondary" gutterBottom>
                  Тренд эффективности
                </Typography>
                <Chip
                  label={
                    analyticsData.efficiencyTrend === 'up'
                      ? '↑ Растет'
                      : analyticsData.efficiencyTrend === 'down'
                        ? '↓ Снижается'
                        : '→ Стабильно'
                  }
                  color={
                    analyticsData.efficiencyTrend === 'up'
                      ? 'success'
                      : analyticsData.efficiencyTrend === 'down'
                        ? 'error'
                        : 'default'
                  }
                  sx={{ mt: 1 }}
                />
              </CardContent>
            </Card>
          </Grid>

          {/* График приемов */}
          <Grid item xs={12} md={6}>
            <Card>
              <CardContent>
                <Typography variant="subtitle1" fontWeight={600} gutterBottom>
                  Приемы по дням
                </Typography>
                <Box sx={{ mt: 2, display: 'flex', alignItems: 'flex-end', gap: 0.5, height: 150 }}>
                  {analyticsData.appointmentsByDay.map((day, index) => {
                    const height = (day.count / maxAppointments) * 100
                    return (
                      <Box
                        key={index}
                        sx={{
                          flex: 1,
                          display: 'flex',
                          flexDirection: 'column',
                          alignItems: 'center',
                          gap: 0.5,
                        }}
                      >
                        <Box
                          sx={{
                            width: '100%',
                            height: `${height}%`,
                            minHeight: day.count > 0 ? 20 : 0,
                            bgcolor: theme.palette.primary.main,
                            borderRadius: '4px 4px 0 0',
                            transition: 'all 0.3s',
                            '&:hover': {
                              opacity: 0.8,
                            },
                          }}
                        />
                        <Typography variant="caption" color="text.secondary" sx={{ fontSize: '0.65rem' }}>
                          {format(new Date(day.date), 'dd', { locale: ru })}
                        </Typography>
                        {day.count > 0 && (
                          <Typography variant="caption" fontWeight={600} color="primary">
                            {day.count}
                          </Typography>
                        )}
                      </Box>
                    )
                  })}
                </Box>
              </CardContent>
            </Card>
          </Grid>

          {/* График документов */}
          <Grid item xs={12} md={6}>
            <Card>
              <CardContent>
                <Typography variant="subtitle1" fontWeight={600} gutterBottom>
                  Документы по дням
                </Typography>
                <Box sx={{ mt: 2, display: 'flex', alignItems: 'flex-end', gap: 0.5, height: 150 }}>
                  {analyticsData.documentsByDay.map((day, index) => {
                    const height = (day.count / maxDocuments) * 100
                    return (
                      <Box
                        key={index}
                        sx={{
                          flex: 1,
                          display: 'flex',
                          flexDirection: 'column',
                          alignItems: 'center',
                          gap: 0.5,
                        }}
                      >
                        <Box
                          sx={{
                            width: '100%',
                            height: `${height}%`,
                            minHeight: day.count > 0 ? 20 : 0,
                            bgcolor: theme.palette.warning.main,
                            borderRadius: '4px 4px 0 0',
                            transition: 'all 0.3s',
                            '&:hover': {
                              opacity: 0.8,
                            },
                          }}
                        />
                        <Typography variant="caption" color="text.secondary" sx={{ fontSize: '0.65rem' }}>
                          {format(new Date(day.date), 'dd', { locale: ru })}
                        </Typography>
                        {day.count > 0 && (
                          <Typography variant="caption" fontWeight={600} color="warning.main">
                            {day.count}
                          </Typography>
                        )}
                      </Box>
                    )
                  })}
                </Box>
              </CardContent>
            </Card>
          </Grid>
        </Grid>
      )}
    </Paper>
  )
}

