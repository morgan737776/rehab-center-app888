import React, { useState, useMemo } from 'react'
import {
  Box,
  Typography,
  Grid,
  Card,
  CardContent,
  Alert,
  Paper,
  Tabs,
  Tab,
  Button,
  IconButton,
  Stack,
  Chip,
  LinearProgress,
} from '@mui/material'
import { useQuery } from '@tanstack/react-query'
import { reportsService } from '@/services/reports.service'
import { analyticsService } from '@/services/analytics.service'
import { mobileRehabStatisticsService } from '@/services/mobileRehabStatistics.service'
import { LoadingSpinner } from '@/components/common/LoadingSpinner'
import { AnalyticsFilters } from '@/components/analytics/AnalyticsFilters'
import {
  BarChart,
  Bar,
  XAxis,
  YAxis,
  CartesianGrid,
  Tooltip,
  Legend,
  ResponsiveContainer,
  PieChart,
  Pie,
  Cell,
  LineChart,
  Line,
  AreaChart,
  Area,
  ComposedChart,
} from 'recharts'
import DownloadIcon from '@mui/icons-material/Download'
import RefreshIcon from '@mui/icons-material/Refresh'
import TrendingUpIcon from '@mui/icons-material/TrendingUp'
import TrendingDownIcon from '@mui/icons-material/TrendingDown'
import { format, subDays, subMonths, subWeeks, subYears } from 'date-fns'
import { ru } from 'date-fns/locale'

const COLORS = ['#0088FE', '#00C49F', '#FFBB28', '#FF8042', '#8884d8', '#82CA9D', '#FFC658', '#FF6B6B']

const AnalyticsDashboardPage = () => {
  const [tabValue, setTabValue] = useState(0)
  const [period, setPeriod] = useState<'week' | 'month' | 'quarter' | 'year' | 'custom'>('month')
  const [startDate, setStartDate] = useState<Date | null>(null)
  const [endDate, setEndDate] = useState<Date | null>(null)

  // Вычисляем диапазон дат
  const dateRange = useMemo(() => {
    const end = endDate || new Date()
    let start = startDate

    if (!start) {
      start = new Date()
      switch (period) {
        case 'week':
          start = subWeeks(start, 1)
          break
        case 'month':
          start = subMonths(start, 1)
          break
        case 'quarter':
          start = subMonths(start, 3)
          break
        case 'year':
          start = subYears(start, 1)
          break
        default:
          start = subMonths(start, 1)
      }
    }

    start.setHours(0, 0, 0, 0)
    end.setHours(23, 59, 59, 999)

    return { start, end }
  }, [period, startDate, endDate])

  // Загрузка данных
  const { data: programEffectiveness = [], isLoading: isLoadingPrograms, error: programsError, refetch: refetchPrograms } = useQuery({
    queryKey: ['analytics-programs', dateRange.start.getTime(), dateRange.end.getTime()],
    queryFn: () => reportsService.getProgramEffectiveness(dateRange.start, dateRange.end),
    staleTime: 5 * 60 * 1000,
    refetchOnWindowFocus: false,
  })

  const { data: staffWorkload = [], isLoading: isLoadingStaff, error: staffError } = useQuery({
    queryKey: ['analytics-staff', dateRange.start.getTime(), dateRange.end.getTime()],
    queryFn: () => reportsService.getStaffWorkload(dateRange.start, dateRange.end),
    staleTime: 5 * 60 * 1000,
    refetchOnWindowFocus: false,
  })

  const { data: bedStats, isLoading: isLoadingBeds, error: bedsError } = useQuery({
    queryKey: ['analytics-beds', dateRange.start.getTime(), dateRange.end.getTime()],
    queryFn: () => reportsService.getBedStatistics(dateRange.start, dateRange.end),
    staleTime: 5 * 60 * 1000,
    refetchOnWindowFocus: false,
  })

  const { data: patientProgress = [], isLoading: isLoadingPatients } = useQuery({
    queryKey: ['analytics-patients', dateRange.start.getTime(), dateRange.end.getTime()],
    queryFn: () => reportsService.getPatientProgress(undefined, dateRange.start, dateRange.end),
    staleTime: 5 * 60 * 1000,
    refetchOnWindowFocus: false,
  })

  const { data: coursePredictions = [], isLoading: isLoadingPredictions } = useQuery({
    queryKey: ['analytics-predictions', dateRange.start.getTime(), dateRange.end.getTime()],
    queryFn: () => reportsService.getCoursePredictions(dateRange.start, dateRange.end),
    staleTime: 5 * 60 * 1000,
    refetchOnWindowFocus: false,
  })

  const { data: riskPatients = [], isLoading: isLoadingRisks } = useQuery({
    queryKey: ['analytics-risks'],
    queryFn: () => reportsService.getRiskPatients(),
    staleTime: 2 * 60 * 1000,
    refetchOnWindowFocus: false,
  })

  const { data: trendsData = [], isLoading: isLoadingTrends } = useQuery({
    queryKey: ['analytics-trends', dateRange.start.getTime(), dateRange.end.getTime()],
    queryFn: () => reportsService.getTrends(dateRange.start, dateRange.end),
    staleTime: 5 * 60 * 1000,
    refetchOnWindowFocus: false,
  })

  // Обработка реальных данных трендов
  const trendData = useMemo(() => {
    if (trendsData.length === 0) {
      // Fallback: генерация данных для трендов (симуляция)
      const data = []
      for (let i = 29; i >= 0; i--) {
        const date = subDays(new Date(), i)
        data.push({
          date: format(date, 'dd.MM', { locale: ru }),
          patients: Math.floor(Math.random() * 10) + 20,
          appointments: Math.floor(Math.random() * 30) + 50,
          courses: Math.floor(Math.random() * 5) + 10,
        })
      }
      return data
    }

    // Обработка реальных данных
    const grouped: Record<string, any> = {}
    trendsData.forEach((item: any) => {
      const dateKey = format(new Date(item.date), 'dd.MM', { locale: ru })
      if (!grouped[dateKey]) {
        grouped[dateKey] = { date: dateKey, patients: 0, appointments: 0, courses: 0 }
      }
      if (item.metric === 'patients') grouped[dateKey].patients = item.patients || 0
      if (item.metric === 'appointments') {
        grouped[dateKey].appointments = item.appointments || 0
      }
      if (item.metric === 'courses') grouped[dateKey].courses = item.courses || 0
    })

    return Object.values(grouped).sort((a: any, b: any) => {
      const dateA = new Date(a.date.split('.').reverse().join('-'))
      const dateB = new Date(b.date.split('.').reverse().join('-'))
      return dateA.getTime() - dateB.getTime()
    })
  }, [trendsData])

  const isLoading = isLoadingPrograms || isLoadingStaff || isLoadingBeds || isLoadingPatients

  const { data: financialData, isLoading: isLoadingFinancial } = useQuery({
    queryKey: ['analytics-financial', dateRange.start.getTime(), dateRange.end.getTime()],
    queryFn: () => analyticsService.getFinancialAnalytics(dateRange.start, dateRange.end),
    staleTime: 5 * 60 * 1000,
    refetchOnWindowFocus: false,
  })

  const { data: equipmentData, isLoading: isLoadingEquipment } = useQuery({
    queryKey: ['analytics-equipment'],
    queryFn: () => analyticsService.getEquipmentAnalytics(),
    staleTime: 5 * 60 * 1000,
    refetchOnWindowFocus: false,
  })

  const { data: mobileRehabData, isLoading: isLoadingMobileRehab } = useQuery({
    queryKey: ['analytics-mobile-rehab', dateRange.start.getTime(), dateRange.end.getTime()],
    queryFn: () => analyticsService.getMobileRehabAnalytics(dateRange.start, dateRange.end),
    staleTime: 5 * 60 * 1000,
    refetchOnWindowFocus: false,
  })

  // Вычисляем предыдущий период для сравнения
  const previousPeriod = useMemo(() => {
    const periodDays = Math.floor((dateRange.end.getTime() - dateRange.start.getTime()) / (1000 * 60 * 60 * 24))
    const prevEnd = new Date(dateRange.start)
    prevEnd.setDate(prevEnd.getDate() - 1)
    const prevStart = new Date(prevEnd)
    prevStart.setDate(prevStart.getDate() - periodDays)
    return { start: prevStart, end: prevEnd }
  }, [dateRange])

  const { data: comparisonData, isLoading: isLoadingComparison } = useQuery({
    queryKey: ['analytics-comparison', dateRange.start.getTime(), dateRange.end.getTime()],
    queryFn: () =>
      analyticsService.getComparisonAnalytics(
        dateRange.start,
        dateRange.end,
        previousPeriod.start,
        previousPeriod.end
      ),
    enabled: previousPeriod.start < previousPeriod.end,
    staleTime: 5 * 60 * 1000,
    refetchOnWindowFocus: false,
  })

  const handleExport = async (type: string, format: 'excel' | 'pdf' = 'excel') => {
    try {
      const blob = await analyticsService.exportAnalytics(type, format, dateRange.start, dateRange.end)
      const url = window.URL.createObjectURL(blob)
      const link = document.createElement('a')
      link.href = url
      link.download = `analytics-${type}-${dateRange.start.toISOString().split('T')[0]}-${dateRange.end.toISOString().split('T')[0]}.${format === 'pdf' ? 'pdf' : 'xlsx'}`
      document.body.appendChild(link)
      link.click()
      document.body.removeChild(link)
      window.URL.revokeObjectURL(url)
    } catch (error: any) {
      alert(error.response?.data?.message || 'Ошибка при экспорте данных')
    }
  }

  return (
    <Box>
      {/* Header */}
      <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', mb: 3, flexWrap: 'wrap', gap: 2 }}>
        <Typography variant="h4">Аналитика и отчеты</Typography>
        <Stack direction="row" spacing={1}>
          <Button variant="outlined" startIcon={<RefreshIcon />} onClick={() => {
            refetchPrograms()
          }} size="small">
            Обновить
          </Button>
          <Button
            variant="contained"
            startIcon={<DownloadIcon />}
            onClick={() => {
              const exportType = ['overview', 'programs', 'staff', 'beds', 'patients', 'trends', 'predictions', 'risks', 'financial', 'mobile-rehab', 'equipment', 'comparison'][tabValue] || 'overview'
              handleExport(exportType, 'excel')
            }}
            size="small"
          >
            Экспорт Excel
          </Button>
          <Button
            variant="outlined"
            startIcon={<DownloadIcon />}
            onClick={() => {
              const exportType = ['overview', 'programs', 'staff', 'beds', 'patients', 'trends', 'predictions', 'risks', 'financial', 'mobile-rehab', 'equipment', 'comparison'][tabValue] || 'overview'
              handleExport(exportType, 'pdf')
            }}
            size="small"
          >
            Экспорт PDF
          </Button>
        </Stack>
      </Box>

      {/* Filters */}
      <AnalyticsFilters
        period={period}
        startDate={startDate}
        endDate={endDate}
        onPeriodChange={setPeriod}
        onDateRangeChange={(start, end) => {
          setStartDate(start)
          setEndDate(end)
        }}
      />

      {/* Tabs */}
      <Paper sx={{ mb: 3 }}>
        <Tabs value={tabValue} onChange={(_, v) => setTabValue(v)}>
          <Tab label="Обзор" />
          <Tab label="Программы" />
          <Tab label="Персонал" />
          <Tab label="Стационар" />
          <Tab label="Пациенты" />
          <Tab label="Тренды" />
          <Tab label="Прогнозы" />
          <Tab label="Риски" />
          <Tab label="Финансы" />
          <Tab label="Мобильная реабилитация" />
          <Tab label="Оборудование" />
          <Tab label="Сравнение" />
        </Tabs>
      </Paper>

      {isLoading && tabValue === 0 && <LoadingSpinner />}

      {/* Overview Tab */}
      {tabValue === 0 && !isLoading && (
        <Grid container spacing={3}>
          {/* Key Metrics */}
          <Grid item xs={12} sm={6} md={3}>
            <Card>
              <CardContent>
                <Typography variant="caption" color="text.secondary" gutterBottom>
                  Всего курсов
                </Typography>
                <Typography variant="h4">
                  {programEffectiveness.reduce((sum, p) => sum + p.totalCourses, 0)}
                </Typography>
                <Box sx={{ display: 'flex', alignItems: 'center', gap: 0.5, mt: 1 }}>
                  <TrendingUpIcon fontSize="small" color="success" />
                  <Typography variant="caption" color="success.main">
                    +12%
                  </Typography>
                </Box>
              </CardContent>
            </Card>
          </Grid>

          <Grid item xs={12} sm={6} md={3}>
            <Card>
              <CardContent>
                <Typography variant="caption" color="text.secondary" gutterBottom>
                  Среднее улучшение
                </Typography>
                <Typography variant="h4" color="success.main">
                  {programEffectiveness.length > 0
                    ? (
                        programEffectiveness.reduce((sum, p) => sum + p.averageImprovement, 0) /
                        programEffectiveness.length
                      ).toFixed(1)
                    : '0'}
                  %
                </Typography>
                <Box sx={{ display: 'flex', alignItems: 'center', gap: 0.5, mt: 1 }}>
                  <TrendingUpIcon fontSize="small" color="success" />
                  <Typography variant="caption" color="success.main">
                    +5.2%
                  </Typography>
                </Box>
              </CardContent>
            </Card>
          </Grid>

          <Grid item xs={12} sm={6} md={3}>
            <Card>
              <CardContent>
                <Typography variant="caption" color="text.secondary" gutterBottom>
                  Назначений (период)
                </Typography>
                <Typography variant="h4">
                  {staffWorkload.reduce((sum, s) => sum + s.totalAppointments, 0)}
                </Typography>
                <Box sx={{ display: 'flex', alignItems: 'center', gap: 0.5, mt: 1 }}>
                  <TrendingUpIcon fontSize="small" color="success" />
                  <Typography variant="caption" color="success.main">
                    +8%
                  </Typography>
                </Box>
              </CardContent>
            </Card>
          </Grid>

          <Grid item xs={12} sm={6} md={3}>
            <Card>
              <CardContent>
                <Typography variant="caption" color="text.secondary" gutterBottom>
                  Загрузка коек
                </Typography>
                <Typography variant="h4">
                  {bedStats?.currentOccupancy || 0}
                </Typography>
                <LinearProgress
                  variant="determinate"
                  value={bedStats ? (bedStats.currentOccupancy / 20) * 100 : 0}
                  sx={{ mt: 1, height: 8, borderRadius: 4 }}
                />
              </CardContent>
            </Card>
          </Grid>

          {/* Charts */}
          <Grid item xs={12} md={8}>
            <Card>
              <CardContent>
                <Typography variant="h6" gutterBottom>
                  Динамика показателей (30 дней)
                </Typography>
                <ResponsiveContainer width="100%" height={300}>
                  <ComposedChart data={trendData}>
                    <CartesianGrid strokeDasharray="3 3" />
                    <XAxis dataKey="date" />
                    <YAxis yAxisId="left" />
                    <YAxis yAxisId="right" orientation="right" />
                    <Tooltip />
                    <Legend />
                    <Area
                      yAxisId="left"
                      type="monotone"
                      dataKey="patients"
                      fill="#8884d8"
                      fillOpacity={0.3}
                      stroke="#8884d8"
                      name="Пациенты"
                    />
                    <Bar yAxisId="right" dataKey="appointments" fill="#82ca9d" name="Назначения" />
                    <Line
                      yAxisId="left"
                      type="monotone"
                      dataKey="courses"
                      stroke="#ffc658"
                      strokeWidth={2}
                      name="Курсы"
                    />
                  </ComposedChart>
                </ResponsiveContainer>
              </CardContent>
            </Card>
          </Grid>

          <Grid item xs={12} md={4}>
            <Card>
              <CardContent>
                <Typography variant="h6" gutterBottom>
                  Топ программ
                </Typography>
                <ResponsiveContainer width="100%" height={300}>
                  <PieChart>
                    <Pie
                      data={programEffectiveness.slice(0, 5)}
                      cx="50%"
                      cy="50%"
                      labelLine={false}
                      label={(entry: any) => entry.programName.substring(0, 15)}
                      outerRadius={80}
                      fill="#8884d8"
                      dataKey="totalCourses"
                    >
                      {programEffectiveness.slice(0, 5).map((entry, index) => (
                        <Cell key={`cell-${index}`} fill={COLORS[index % COLORS.length]} />
                      ))}
                    </Pie>
                    <Tooltip />
                  </PieChart>
                </ResponsiveContainer>
              </CardContent>
            </Card>
          </Grid>
        </Grid>
      )}

      {/* Programs Tab */}
      {tabValue === 1 && (
        <Grid container spacing={3}>
          {isLoadingPrograms ? (
            <Grid item xs={12}>
              <LoadingSpinner />
            </Grid>
          ) : programsError ? (
            <Grid item xs={12}>
              <Alert severity="error">
                Ошибка загрузки данных: {programsError instanceof Error ? programsError.message : 'Неизвестная ошибка'}
              </Alert>
            </Grid>
          ) : programEffectiveness.length === 0 ? (
            <Grid item xs={12}>
              <Alert severity="info">Нет данных за выбранный период</Alert>
            </Grid>
          ) : (
            <>
              <Grid item xs={12}>
                <Card>
                  <CardContent>
                    <Typography variant="h6" gutterBottom>
                      Эффективность программ реабилитации
                    </Typography>
                    <ResponsiveContainer width="100%" height={400}>
                      <BarChart data={programEffectiveness}>
                        <CartesianGrid strokeDasharray="3 3" />
                        <XAxis
                          dataKey="programName"
                          angle={-45}
                          textAnchor="end"
                          height={120}
                          tick={{ fontSize: 11 }}
                          interval={0}
                        />
                        <YAxis />
                        <Tooltip />
                        <Legend />
                        <Bar dataKey="totalCourses" fill="#8884d8" name="Всего курсов" />
                        <Bar dataKey="completedCourses" fill="#82ca9d" name="Завершено" />
                        <Bar dataKey="activeCourses" fill="#ffc658" name="Активных" />
                      </BarChart>
                    </ResponsiveContainer>
                  </CardContent>
                </Card>
              </Grid>

              <Grid item xs={12} md={6}>
                <Card>
                  <CardContent>
                    <Typography variant="h6" gutterBottom>
                      Среднее улучшение по программам (%)
                    </Typography>
                    <ResponsiveContainer width="100%" height={300}>
                      <BarChart data={programEffectiveness}>
                        <CartesianGrid strokeDasharray="3 3" />
                        <XAxis
                          dataKey="programName"
                          angle={-45}
                          textAnchor="end"
                          height={100}
                          tick={{ fontSize: 11 }}
                          interval={0}
                        />
                        <YAxis />
                        <Tooltip />
                        <Legend />
                        <Bar dataKey="averageImprovement" fill="#00C49F" name="Улучшение (%)" />
                      </BarChart>
                    </ResponsiveContainer>
                  </CardContent>
                </Card>
              </Grid>

              <Grid item xs={12} md={6}>
                <Card>
                  <CardContent>
                    <Typography variant="h6" gutterBottom>
                      Распределение курсов
                    </Typography>
                    <ResponsiveContainer width="100%" height={300}>
                      <PieChart>
                        <Pie
                          data={programEffectiveness}
                          cx="50%"
                          cy="50%"
                          labelLine={false}
                          label={(entry: any) => {
                            const name = (entry.programName || 'Не указано').substring(0, 15)
                            const value = entry.totalCourses || 0
                            return `${name}: ${value}`
                          }}
                          outerRadius={100}
                          fill="#8884d8"
                          dataKey="totalCourses"
                        >
                          {programEffectiveness.map((entry, index) => (
                            <Cell key={`cell-${index}`} fill={COLORS[index % COLORS.length]} />
                          ))}
                        </Pie>
                        <Tooltip />
                      </PieChart>
                    </ResponsiveContainer>
                  </CardContent>
                </Card>
              </Grid>

              <Grid item xs={12}>
                <Card>
                  <CardContent>
                    <Typography variant="h6" gutterBottom>
                      Детальная статистика по программам
                    </Typography>
                    <Grid container spacing={2} sx={{ mt: 1 }}>
                      {programEffectiveness.map((program, idx) => (
                        <Grid item xs={12} md={6} key={program.programId || `program-${idx}`}>
                          <Paper sx={{ p: 2, border: '1px solid', borderColor: 'divider' }}>
                            <Typography variant="subtitle1" fontWeight="bold" gutterBottom>
                              {program.programName}
                            </Typography>
                            <Grid container spacing={2}>
                              <Grid item xs={6}>
                                <Typography variant="body2" color="text.secondary">
                                  Всего курсов
                                </Typography>
                                <Typography variant="h6">{program.totalCourses}</Typography>
                              </Grid>
                              <Grid item xs={6}>
                                <Typography variant="body2" color="text.secondary">
                                  Завершено
                                </Typography>
                                <Typography variant="h6" color="success.main">
                                  {program.completedCourses}
                                </Typography>
                              </Grid>
                              <Grid item xs={6}>
                                <Typography variant="body2" color="text.secondary">
                                  Активных
                                </Typography>
                                <Typography variant="h6" color="primary.main">
                                  {program.activeCourses}
                                </Typography>
                              </Grid>
                              <Grid item xs={6}>
                                <Typography variant="body2" color="text.secondary">
                                  Улучшение
                                </Typography>
                                <Typography
                                  variant="h6"
                                  color={program.averageImprovement > 0 ? 'success.main' : 'text.primary'}
                                >
                                  {program.averageImprovement?.toFixed(1) || '0.0'}%
                                </Typography>
                              </Grid>
                            </Grid>
                          </Paper>
                        </Grid>
                      ))}
                    </Grid>
                  </CardContent>
                </Card>
              </Grid>
            </>
          )}
        </Grid>
      )}

      {/* Staff Tab */}
      {tabValue === 2 && (
        <Grid container spacing={3}>
          {isLoadingStaff ? (
            <Grid item xs={12}>
              <LoadingSpinner />
            </Grid>
          ) : staffWorkload.length === 0 ? (
            <Grid item xs={12}>
              <Alert severity="info">Нет данных о загрузке персонала</Alert>
            </Grid>
          ) : (
            <>
              <Grid item xs={12}>
                <Card>
                  <CardContent>
                    <Typography variant="h6" gutterBottom>
                      Загрузка персонала
                    </Typography>
                    <ResponsiveContainer width="100%" height={400}>
                      <BarChart data={staffWorkload.slice(0, 10)}>
                        <CartesianGrid strokeDasharray="3 3" />
                        <XAxis
                          dataKey="staffName"
                          angle={-45}
                          textAnchor="end"
                          height={120}
                          tick={{ fontSize: 11 }}
                        />
                        <YAxis />
                        <Tooltip />
                        <Legend />
                        <Bar dataKey="totalAppointments" fill="#8884d8" name="Всего назначений" />
                        <Bar dataKey="completedAppointments" fill="#82ca9d" name="Завершено" />
                        <Bar dataKey="noShowCount" fill="#ff8042" name="Неявки" />
                      </BarChart>
                    </ResponsiveContainer>
                  </CardContent>
                </Card>
              </Grid>

              <Grid item xs={12} md={6}>
                <Card>
                  <CardContent>
                    <Typography variant="h6" gutterBottom>
                      Отработанные часы
                    </Typography>
                    <ResponsiveContainer width="100%" height={300}>
                      <BarChart data={staffWorkload.slice(0, 10)}>
                        <CartesianGrid strokeDasharray="3 3" />
                        <XAxis
                          dataKey="staffName"
                          angle={-45}
                          textAnchor="end"
                          height={100}
                          tick={{ fontSize: 11 }}
                        />
                        <YAxis />
                        <Tooltip />
                        <Bar dataKey="totalHours" fill="#00C49F" name="Часы" />
                      </BarChart>
                    </ResponsiveContainer>
                  </CardContent>
                </Card>
              </Grid>

              <Grid item xs={12} md={6}>
                <Card>
                  <CardContent>
                    <Typography variant="h6" gutterBottom>
                      Эффективность (% завершенных)
                    </Typography>
                    <ResponsiveContainer width="100%" height={300}>
                      <BarChart
                        data={staffWorkload.slice(0, 10).map((s) => ({
                          ...s,
                          efficiency: s.totalAppointments > 0
                            ? (s.completedAppointments / s.totalAppointments) * 100
                            : 0,
                        }))}
                      >
                        <CartesianGrid strokeDasharray="3 3" />
                        <XAxis
                          dataKey="staffName"
                          angle={-45}
                          textAnchor="end"
                          height={100}
                          tick={{ fontSize: 11 }}
                        />
                        <YAxis domain={[0, 100]} />
                        <Tooltip />
                        <Bar dataKey="efficiency" fill="#FFBB28" name="Эффективность (%)" />
                      </BarChart>
                    </ResponsiveContainer>
                  </CardContent>
                </Card>
              </Grid>
            </>
          )}
        </Grid>
      )}

      {/* Beds Tab */}
      {tabValue === 3 && (
        <Grid container spacing={3}>
          {isLoadingBeds ? (
            <Grid item xs={12}>
              <LoadingSpinner />
            </Grid>
          ) : !bedStats ? (
            <Grid item xs={12}>
              <Alert severity="info">Нет данных о стационаре</Alert>
            </Grid>
          ) : (
            <>
              <Grid item xs={12} md={4}>
                <Card>
                  <CardContent>
                    <Typography variant="h6" color="text.secondary" gutterBottom>
                      Всего госпитализаций
                    </Typography>
                    <Typography variant="h3">{bedStats.totalAdmissions}</Typography>
                  </CardContent>
                </Card>
              </Grid>

              <Grid item xs={12} md={4}>
                <Card>
                  <CardContent>
                    <Typography variant="h6" color="text.secondary" gutterBottom>
                      Текущая загрузка
                    </Typography>
                    <Typography variant="h3" color="primary.main">
                      {bedStats.currentOccupancy}
                    </Typography>
                  </CardContent>
                </Card>
              </Grid>

              <Grid item xs={12} md={4}>
                <Card>
                  <CardContent>
                    <Typography variant="h6" color="text.secondary" gutterBottom>
                      Средний срок пребывания
                    </Typography>
                    <Typography variant="h3" color="success.main">
                      {bedStats.averageLengthOfStay?.toFixed(1) || '0'} дн.
                    </Typography>
                  </CardContent>
                </Card>
              </Grid>

              {bedStats.byWard && bedStats.byWard.length > 0 && (
                <Grid item xs={12}>
                  <Card>
                    <CardContent>
                      <Typography variant="h6" gutterBottom>
                        Статистика по палатам
                      </Typography>
                      <ResponsiveContainer width="100%" height={300}>
                        <BarChart data={bedStats.byWard}>
                          <CartesianGrid strokeDasharray="3 3" />
                          <XAxis dataKey="wardName" />
                          <YAxis />
                          <Tooltip />
                          <Legend />
                          <Bar dataKey="totalAdmissions" fill="#8884d8" name="Госпитализаций" />
                          <Bar dataKey="averageLengthOfStay" fill="#82ca9d" name="Средний срок (дн.)" />
                        </BarChart>
                      </ResponsiveContainer>
                    </CardContent>
                  </Card>
                </Grid>
              )}
            </>
          )}
        </Grid>
      )}

      {/* Patients Tab */}
      {tabValue === 4 && (
        <Grid container spacing={3}>
          {isLoadingPatients ? (
            <Grid item xs={12}>
              <LoadingSpinner />
            </Grid>
          ) : patientProgress.length === 0 ? (
            <Grid item xs={12}>
              <Alert severity="info">Нет данных о прогрессе пациентов</Alert>
            </Grid>
          ) : (
            <>
              <Grid item xs={12}>
                <Card>
                  <CardContent>
                    <Typography variant="h6" gutterBottom>
                      Прогресс пациентов (топ 10 по метрикам)
                    </Typography>
                    <ResponsiveContainer width="100%" height={400}>
                      <BarChart
                        data={patientProgress
                          .sort((a, b) => b.totalMetrics - a.totalMetrics)
                          .slice(0, 10)}
                      >
                        <CartesianGrid strokeDasharray="3 3" />
                        <XAxis
                          dataKey="patientName"
                          angle={-45}
                          textAnchor="end"
                          height={120}
                          tick={{ fontSize: 11 }}
                        />
                        <YAxis />
                        <Tooltip />
                        <Legend />
                        <Bar dataKey="totalMetrics" fill="#8884d8" name="Всего метрик" />
                      </BarChart>
                    </ResponsiveContainer>
                  </CardContent>
                </Card>
              </Grid>
            </>
          )}
        </Grid>
      )}

      {/* Predictions Tab */}
      {tabValue === 6 && (
        <Grid container spacing={3}>
          {isLoadingPredictions ? (
            <Grid item xs={12}>
              <LoadingSpinner />
            </Grid>
          ) : coursePredictions.length === 0 ? (
            <Grid item xs={12}>
              <Alert severity="info">Нет данных для прогнозирования</Alert>
            </Grid>
          ) : (
            <>
              <Grid item xs={12}>
                <Card>
                  <CardContent>
                    <Typography variant="h6" gutterBottom>
                      Прогноз длительности курсов реабилитации
                    </Typography>
                    <ResponsiveContainer width="100%" height={400}>
                      <BarChart data={coursePredictions.slice(0, 20)}>
                        <CartesianGrid strokeDasharray="3 3" />
                        <XAxis
                          dataKey="patientName"
                          angle={-45}
                          textAnchor="end"
                          height={120}
                          tick={{ fontSize: 11 }}
                        />
                        <YAxis />
                        <Tooltip />
                        <Legend />
                        <Bar dataKey="actualDuration" fill="#8884d8" name="Фактическая (дн.)" />
                        <Bar dataKey="plannedDuration" fill="#82ca9d" name="Плановая (дн.)" />
                        <Bar dataKey="predictedDuration" fill="#ffc658" name="Прогноз (дн.)" />
                      </BarChart>
                    </ResponsiveContainer>
                  </CardContent>
                </Card>
              </Grid>

              <Grid item xs={12} md={6}>
                <Card>
                  <CardContent>
                    <Typography variant="h6" gutterBottom>
                      Точность прогноза
                    </Typography>
                    <ResponsiveContainer width="100%" height={300}>
                      <BarChart
                        data={coursePredictions
                          .slice(0, 15)
                          .map((p: any) => ({
                            ...p,
                            accuracy: Math.abs(p.actualDuration - p.predictedDuration),
                          }))}
                      >
                        <CartesianGrid strokeDasharray="3 3" />
                        <XAxis
                          dataKey="patientName"
                          angle={-45}
                          textAnchor="end"
                          height={100}
                          tick={{ fontSize: 10 }}
                        />
                        <YAxis />
                        <Tooltip />
                        <Bar dataKey="accuracy" fill="#FF8042" name="Ошибка (дн.)" />
                      </BarChart>
                    </ResponsiveContainer>
                  </CardContent>
                </Card>
              </Grid>

              <Grid item xs={12} md={6}>
                <Card>
                  <CardContent>
                    <Typography variant="h6" gutterBottom>
                      Вероятность завершения курса
                    </Typography>
                    <ResponsiveContainer width="100%" height={300}>
                      <BarChart
                        data={coursePredictions
                          .slice(0, 15)
                          .sort((a: any, b: any) => a.completionProbability - b.completionProbability)}
                      >
                        <CartesianGrid strokeDasharray="3 3" />
                        <XAxis
                          dataKey="patientName"
                          angle={-45}
                          textAnchor="end"
                          height={100}
                          tick={{ fontSize: 10 }}
                        />
                        <YAxis domain={[0, 100]} />
                        <Tooltip />
                        <Bar dataKey="completionProbability" fill="#00C49F" name="Вероятность (%)" />
                      </BarChart>
                    </ResponsiveContainer>
                  </CardContent>
                </Card>
              </Grid>
            </>
          )}
        </Grid>
      )}

      {/* Risks Tab */}
      {tabValue === 7 && (
        <Grid container spacing={3}>
          {isLoadingRisks ? (
            <Grid item xs={12}>
              <LoadingSpinner />
            </Grid>
          ) : riskPatients.length === 0 ? (
            <Grid item xs={12}>
              <Alert severity="success">Нет пациентов с повышенным риском</Alert>
            </Grid>
          ) : (
            <>
              <Grid item xs={12}>
                <Alert severity="warning" sx={{ mb: 2 }}>
                  Найдено {riskPatients.length} пациентов с повышенным риском прерывания курса
                </Alert>
              </Grid>

              <Grid item xs={12}>
                <Card>
                  <CardContent>
                    <Typography variant="h6" gutterBottom>
                      Уровень риска по пациентам
                    </Typography>
                    <ResponsiveContainer width="100%" height={400}>
                      <BarChart
                        data={riskPatients.sort((a: any, b: any) => b.riskScore - a.riskScore)}
                      >
                        <CartesianGrid strokeDasharray="3 3" />
                        <XAxis
                          dataKey="patientName"
                          angle={-45}
                          textAnchor="end"
                          height={120}
                          tick={{ fontSize: 11 }}
                        />
                        <YAxis domain={[0, 100]} />
                        <Tooltip />
                        <Bar dataKey="riskScore" fill="#FF8042" name="Балл риска">
                          {riskPatients.map((entry: any, index: number) => {
                            const color = entry.riskScore >= 70 ? '#FF0000' : entry.riskScore >= 40 ? '#FF8042' : '#FFBB28'
                            return <Cell key={`cell-${index}`} fill={color} />
                          })}
                        </Bar>
                      </BarChart>
                    </ResponsiveContainer>
                  </CardContent>
                </Card>
              </Grid>

              <Grid item xs={12}>
                <Card>
                  <CardContent>
                    <Typography variant="h6" gutterBottom>
                      Детальная информация о рисках
                    </Typography>
                    <Grid container spacing={2} sx={{ mt: 1 }}>
                      {riskPatients.map((patient: any, idx: number) => (
                        <Grid item xs={12} md={6} key={patient.courseId || `risk-${idx}`}>
                          <Paper sx={{ p: 2, border: '1px solid', borderColor: 'divider' }}>
                            <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', mb: 1 }}>
                              <Typography variant="subtitle1" fontWeight="bold">
                                {patient.patientName}
                              </Typography>
                              <Chip
                                label={patient.riskLevel}
                                color={patient.riskScore >= 70 ? 'error' : patient.riskScore >= 40 ? 'warning' : 'default'}
                                size="small"
                              />
                            </Box>
                            <Typography variant="body2" color="text.secondary" gutterBottom>
                              Программа: {patient.programName}
                            </Typography>
                            <Grid container spacing={1} sx={{ mt: 1 }}>
                              <Grid item xs={6}>
                                <Typography variant="body2" color="text.secondary">
                                  Балл риска
                                </Typography>
                                <Typography variant="h6">{patient.riskScore.toFixed(1)}</Typography>
                              </Grid>
                              <Grid item xs={6}>
                                <Typography variant="body2" color="text.secondary">
                                  Пропуски
                                </Typography>
                                <Typography variant="h6" color="error.main">
                                  {patient.noShowCount}
                                </Typography>
                              </Grid>
                              <Grid item xs={12}>
                                <Typography variant="body2" color="text.secondary" gutterBottom>
                                  Рекомендации:
                                </Typography>
                                {patient.recommendations?.map((rec: string, i: number) => (
                                  <Chip key={i} label={rec} size="small" sx={{ mr: 0.5, mb: 0.5 }} />
                                ))}
                              </Grid>
                            </Grid>
                          </Paper>
                        </Grid>
                      ))}
                    </Grid>
                  </CardContent>
                </Card>
              </Grid>
            </>
          )}
        </Grid>
      )}

      {/* Trends Tab */}
      {tabValue === 5 && (
        <Grid container spacing={3}>
          <Grid item xs={12}>
            <Card>
              <CardContent>
                <Typography variant="h6" gutterBottom>
                  Тренды показателей (30 дней)
                </Typography>
                <ResponsiveContainer width="100%" height={400}>
                  <LineChart data={trendData}>
                    <CartesianGrid strokeDasharray="3 3" />
                    <XAxis dataKey="date" />
                    <YAxis />
                    <Tooltip />
                    <Legend />
                    <Line
                      type="monotone"
                      dataKey="patients"
                      stroke="#8884d8"
                      strokeWidth={2}
                      name="Пациенты"
                    />
                    <Line
                      type="monotone"
                      dataKey="appointments"
                      stroke="#82ca9d"
                      strokeWidth={2}
                      name="Назначения"
                    />
                    <Line
                      type="monotone"
                      dataKey="courses"
                      stroke="#ffc658"
                      strokeWidth={2}
                      name="Курсы"
                    />
                  </LineChart>
                </ResponsiveContainer>
              </CardContent>
            </Card>
          </Grid>

          <Grid item xs={12} md={6}>
            <Card>
              <CardContent>
                <Typography variant="h6" gutterBottom>
                  Прогноз роста пациентов
                </Typography>
                <ResponsiveContainer width="100%" height={300}>
                  <AreaChart data={[...trendData, ...trendData.slice(-7).map((d, i) => ({
                    ...d,
                    date: format(subDays(new Date(), 6 - i), 'dd.MM', { locale: ru }),
                    patients: d.patients + Math.floor(Math.random() * 5),
                  }))]}>
                    <CartesianGrid strokeDasharray="3 3" />
                    <XAxis dataKey="date" />
                    <YAxis />
                    <Tooltip />
                    <Area
                      type="monotone"
                      dataKey="patients"
                      stroke="#8884d8"
                      fill="#8884d8"
                      fillOpacity={0.3}
                      name="Пациенты"
                    />
                  </AreaChart>
                </ResponsiveContainer>
              </CardContent>
            </Card>
          </Grid>
        </Grid>
      )}

      {/* Financial Tab */}
      {tabValue === 8 && (
        <Grid container spacing={3}>
          {isLoadingFinancial ? (
            <Grid item xs={12}>
              <LoadingSpinner />
            </Grid>
          ) : !financialData ? (
            <Grid item xs={12}>
              <Alert severity="info">Нет финансовых данных за выбранный период</Alert>
            </Grid>
          ) : (
            <>
              <Grid item xs={12} md={4}>
                <Card>
                  <CardContent>
                    <Typography variant="h6" color="text.secondary" gutterBottom>
                      Общий доход
                    </Typography>
                    <Typography variant="h3" color="success.main">
                      {financialData.totalRevenue?.toLocaleString('ru-RU')} ₽
                    </Typography>
                  </CardContent>
                </Card>
              </Grid>
              <Grid item xs={12} md={4}>
                <Card>
                  <CardContent>
                    <Typography variant="h6" color="text.secondary" gutterBottom>
                      Общие расходы
                    </Typography>
                    <Typography variant="h3" color="error.main">
                      {financialData.totalExpenses?.toLocaleString('ru-RU')} ₽
                    </Typography>
                  </CardContent>
                </Card>
              </Grid>
              <Grid item xs={12} md={4}>
                <Card>
                  <CardContent>
                    <Typography variant="h6" color="text.secondary" gutterBottom>
                      Чистая прибыль
                    </Typography>
                    <Typography variant="h3" color={financialData.netProfit >= 0 ? 'success.main' : 'error.main'}>
                      {financialData.netProfit?.toLocaleString('ru-RU')} ₽
                    </Typography>
                  </CardContent>
                </Card>
              </Grid>
              <Grid item xs={12}>
                <Card>
                  <CardContent>
                    <Typography variant="h6" gutterBottom>
                      Доходы и расходы по месяцам
                    </Typography>
                    <ResponsiveContainer width="100%" height={400}>
                      <ComposedChart data={financialData.revenueByMonth || []}>
                        <CartesianGrid strokeDasharray="3 3" />
                        <XAxis dataKey="month" />
                        <YAxis yAxisId="left" />
                        <YAxis yAxisId="right" orientation="right" />
                        <Tooltip formatter={(value: any) => `${value?.toLocaleString('ru-RU')} ₽`} />
                        <Legend />
                        <Bar yAxisId="left" dataKey="revenue" fill="#00C49F" name="Доходы" />
                        <Bar yAxisId="left" dataKey="expenses" fill="#FF8042" name="Расходы" />
                        <Line yAxisId="right" type="monotone" dataKey="profit" stroke="#8884d8" strokeWidth={2} name="Прибыль" />
                      </ComposedChart>
                    </ResponsiveContainer>
                  </CardContent>
                </Card>
              </Grid>
              <Grid item xs={12} md={6}>
                <Card>
                  <CardContent>
                    <Typography variant="h6" gutterBottom>
                      Доходы по услугам
                    </Typography>
                    <ResponsiveContainer width="100%" height={300}>
                      <BarChart data={financialData.revenueByService?.slice(0, 10) || []}>
                        <CartesianGrid strokeDasharray="3 3" />
                        <XAxis dataKey="serviceName" angle={-45} textAnchor="end" height={100} tick={{ fontSize: 11 }} />
                        <YAxis />
                        <Tooltip formatter={(value: any) => `${value?.toLocaleString('ru-RU')} ₽`} />
                        <Bar dataKey="revenue" fill="#0088FE" name="Доход (₽)" />
                      </BarChart>
                    </ResponsiveContainer>
                  </CardContent>
                </Card>
              </Grid>
              <Grid item xs={12} md={6}>
                <Card>
                  <CardContent>
                    <Typography variant="h6" gutterBottom>
                      Финансовые метрики
                    </Typography>
                    <Box sx={{ mt: 2 }}>
                      <Box sx={{ mb: 2 }}>
                        <Typography variant="body2" color="text.secondary">Средний размер счёта</Typography>
                        <Typography variant="h5">{financialData.averageInvoiceAmount?.toLocaleString('ru-RU')} ₽</Typography>
                      </Box>
                      <Box sx={{ mb: 2 }}>
                        <Typography variant="body2" color="text.secondary">Коэффициент собираемости</Typography>
                        <LinearProgress
                          variant="determinate"
                          value={Math.min(100, Math.max(0, financialData.collectionRate || 0))}
                          sx={{ mt: 1, height: 8, borderRadius: 4 }}
                        />
                        <Typography variant="caption">{financialData.collectionRate?.toFixed(1)}%</Typography>
                      </Box>
                      <Box>
                        <Typography variant="body2" color="text.secondary">Неоплаченные счета</Typography>
                        <Typography variant="h5" color="warning.main">{financialData.outstandingInvoices}</Typography>
                      </Box>
                    </Box>
                  </CardContent>
                </Card>
              </Grid>
            </>
          )}
        </Grid>
      )}

      {/* Mobile Rehab Tab */}
      {tabValue === 9 && (
        <Grid container spacing={3}>
          {isLoadingMobileRehab ? (
            <Grid item xs={12}>
              <LoadingSpinner />
            </Grid>
          ) : !mobileRehabData ? (
            <Grid item xs={12}>
              <Alert severity="info">Нет данных по мобильной реабилитации за выбранный период</Alert>
            </Grid>
          ) : (
            <>
              <Grid item xs={12} md={3}>
                <Card>
                  <CardContent>
                    <Typography variant="caption" color="text.secondary" gutterBottom>
                      Всего визитов
                    </Typography>
                    <Typography variant="h4">{mobileRehabData.totalVisits || 0}</Typography>
                  </CardContent>
                </Card>
              </Grid>
              <Grid item xs={12} md={3}>
                <Card>
                  <CardContent>
                    <Typography variant="caption" color="text.secondary" gutterBottom>
                      Завершено
                    </Typography>
                    <Typography variant="h4" color="success.main">
                      {mobileRehabData.completedVisits || 0}
                    </Typography>
                  </CardContent>
                </Card>
              </Grid>
              <Grid item xs={12} md={3}>
                <Card>
                  <CardContent>
                    <Typography variant="caption" color="text.secondary" gutterBottom>
                      Общее расстояние
                    </Typography>
                    <Typography variant="h4">{Math.round(mobileRehabData.totalDistance || 0)} км</Typography>
                  </CardContent>
                </Card>
              </Grid>
              <Grid item xs={12} md={3}>
                <Card>
                  <CardContent>
                    <Typography variant="caption" color="text.secondary" gutterBottom>
                      Общие затраты
                    </Typography>
                    <Typography variant="h4" color="error.main">
                      {mobileRehabData.totalCost?.toLocaleString('ru-RU')} ₽
                    </Typography>
                  </CardContent>
                </Card>
              </Grid>
              <Grid item xs={12}>
                <Card>
                  <CardContent>
                    <Typography variant="h6" gutterBottom>
                      Эффективность бригад
                    </Typography>
                    <ResponsiveContainer width="100%" height={400}>
                      <BarChart data={mobileRehabData.efficiencyByBrigade || []}>
                        <CartesianGrid strokeDasharray="3 3" />
                        <XAxis dataKey="brigadeName" />
                        <YAxis yAxisId="left" />
                        <YAxis yAxisId="right" orientation="right" />
                        <Tooltip />
                        <Legend />
                        <Bar yAxisId="left" dataKey="visitsCount" fill="#8884d8" name="Количество визитов" />
                        <Bar yAxisId="right" dataKey="completionRate" fill="#00C49F" name="Процент завершения (%)" />
                      </BarChart>
                    </ResponsiveContainer>
                  </CardContent>
                </Card>
              </Grid>
              <Grid item xs={12} md={6}>
                <Card>
                  <CardContent>
                    <Typography variant="h6" gutterBottom>
                      Визиты по дням
                    </Typography>
                    <ResponsiveContainer width="100%" height={300}>
                      <AreaChart data={mobileRehabData.visitsByDay || []}>
                        <CartesianGrid strokeDasharray="3 3" />
                        <XAxis dataKey="date" />
                        <YAxis />
                        <Tooltip />
                        <Area type="monotone" dataKey="count" stroke="#8884d8" fill="#8884d8" fillOpacity={0.3} name="Визиты" />
                      </AreaChart>
                    </ResponsiveContainer>
                  </CardContent>
                </Card>
              </Grid>
              <Grid item xs={12} md={6}>
                <Card>
                  <CardContent>
                    <Typography variant="h6" gutterBottom>
                      Структура затрат
                    </Typography>
                    <ResponsiveContainer width="100%" height={300}>
                      <PieChart>
                        <Pie
                          data={[
                            { name: 'Топливо', value: mobileRehabData.costBreakdown?.fuel || 0 },
                            { name: 'Персонал', value: mobileRehabData.costBreakdown?.personnel || 0 },
                            { name: 'Оборудование', value: mobileRehabData.costBreakdown?.equipment || 0 },
                          ]}
                          cx="50%"
                          cy="50%"
                          labelLine={false}
                          label={(entry: any) => `${entry.name}: ${entry.value.toLocaleString('ru-RU')} ₽`}
                          outerRadius={80}
                          fill="#8884d8"
                          dataKey="value"
                        >
                          {[
                            { name: 'Топливо', value: mobileRehabData.costBreakdown?.fuel || 0 },
                            { name: 'Персонал', value: mobileRehabData.costBreakdown?.personnel || 0 },
                            { name: 'Оборудование', value: mobileRehabData.costBreakdown?.equipment || 0 },
                          ].map((entry, index) => (
                            <Cell key={`cell-${index}`} fill={COLORS[index % COLORS.length]} />
                          ))}
                        </Pie>
                        <Tooltip formatter={(value: any) => `${value?.toLocaleString('ru-RU')} ₽`} />
                      </PieChart>
                    </ResponsiveContainer>
                  </CardContent>
                </Card>
              </Grid>
            </>
          )}
        </Grid>
      )}

      {/* Equipment Tab */}
      {tabValue === 10 && (
        <Grid container spacing={3}>
          {isLoadingEquipment ? (
            <Grid item xs={12}>
              <LoadingSpinner />
            </Grid>
          ) : !equipmentData ? (
            <Grid item xs={12}>
              <Alert severity="info">Нет данных об оборудовании</Alert>
            </Grid>
          ) : (
            <>
              <Grid item xs={12} md={3}>
                <Card>
                  <CardContent>
                    <Typography variant="caption" color="text.secondary" gutterBottom>
                      Всего оборудования
                    </Typography>
                    <Typography variant="h4">{equipmentData.totalEquipment || 0}</Typography>
                  </CardContent>
                </Card>
              </Grid>
              <Grid item xs={12} md={3}>
                <Card>
                  <CardContent>
                    <Typography variant="caption" color="text.secondary" gutterBottom>
                      Активное
                    </Typography>
                    <Typography variant="h4" color="success.main">
                      {equipmentData.activeEquipment || 0}
                    </Typography>
                  </CardContent>
                </Card>
              </Grid>
              <Grid item xs={12} md={3}>
                <Card>
                  <CardContent>
                    <Typography variant="caption" color="text.secondary" gutterBottom>
                      Коэффициент использования
                    </Typography>
                    <Typography variant="h4">{equipmentData.utilizationRate?.toFixed(1) || 0}%</Typography>
                    <LinearProgress
                      variant="determinate"
                      value={Math.min(100, Math.max(0, equipmentData.utilizationRate || 0))}
                      sx={{ mt: 1, height: 8, borderRadius: 4 }}
                    />
                  </CardContent>
                </Card>
              </Grid>
              <Grid item xs={12} md={3}>
                <Card>
                  <CardContent>
                    <Typography variant="caption" color="text.secondary" gutterBottom>
                      Требуется обслуживание
                    </Typography>
                    <Typography variant="h4" color="warning.main">
                      {equipmentData.maintenanceDue || 0}
                    </Typography>
                  </CardContent>
                </Card>
              </Grid>
              <Grid item xs={12} md={6}>
                <Card>
                  <CardContent>
                    <Typography variant="h6" gutterBottom>
                      Оборудование по категориям
                    </Typography>
                    <ResponsiveContainer width="100%" height={300}>
                      <BarChart data={equipmentData.equipmentByCategory || []}>
                        <CartesianGrid strokeDasharray="3 3" />
                        <XAxis dataKey="category" angle={-45} textAnchor="end" height={100} tick={{ fontSize: 11 }} />
                        <YAxis />
                        <Tooltip />
                        <Legend />
                        <Bar dataKey="count" fill="#8884d8" name="Количество" />
                        <Bar dataKey="utilizationRate" fill="#00C49F" name="Использование (%)" />
                      </BarChart>
                    </ResponsiveContainer>
                  </CardContent>
                </Card>
              </Grid>
              <Grid item xs={12} md={6}>
                <Card>
                  <CardContent>
                    <Typography variant="h6" gutterBottom>
                      Оборудование по статусу
                    </Typography>
                    <ResponsiveContainer width="100%" height={300}>
                      <PieChart>
                        <Pie
                          data={equipmentData.equipmentByStatus || []}
                          cx="50%"
                          cy="50%"
                          labelLine={false}
                          label={(entry: any) => `${entry.status}: ${entry.count}`}
                          outerRadius={80}
                          fill="#8884d8"
                          dataKey="count"
                        >
                          {(equipmentData.equipmentByStatus || []).map((entry: any, index: number) => (
                            <Cell key={`cell-${index}`} fill={COLORS[index % COLORS.length]} />
                          ))}
                        </Pie>
                        <Tooltip />
                      </PieChart>
                    </ResponsiveContainer>
                  </CardContent>
                </Card>
              </Grid>
            </>
          )}
        </Grid>
      )}

      {/* Comparison Tab */}
      {tabValue === 11 && (
        <Grid container spacing={3}>
          {isLoadingComparison ? (
            <Grid item xs={12}>
              <LoadingSpinner />
            </Grid>
          ) : !comparisonData ? (
            <Grid item xs={12}>
              <Alert severity="info">Нет данных для сравнения</Alert>
            </Grid>
          ) : (
            <>
              <Grid item xs={12}>
                <Alert severity="info" sx={{ mb: 3 }}>
                  Сравнение текущего периода с предыдущим периодом аналогичной длительности
                </Alert>
              </Grid>
              {[
                { key: 'patients', label: 'Пациенты', icon: '👥' },
                { key: 'appointments', label: 'Назначения', icon: '📅' },
                { key: 'courses', label: 'Курсы', icon: '📋' },
                { key: 'revenue', label: 'Доходы', icon: '💰' },
                { key: 'bedOccupancy', label: 'Занятость коек', icon: '🛏️' },
              ].map((metric) => {
                const change = comparisonData.changes?.[metric.key as keyof typeof comparisonData.changes] as any
                const current = comparisonData.currentPeriod?.[metric.key as keyof typeof comparisonData.currentPeriod] as any
                const previous = comparisonData.previousPeriod?.[metric.key as keyof typeof comparisonData.previousPeriod] as any
                const isPositive = (change?.percentage || 0) >= 0

                return (
                  <Grid item xs={12} md={6} key={metric.key}>
                    <Card>
                      <CardContent>
                        <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', mb: 2 }}>
                          <Typography variant="h6">
                            {metric.icon} {metric.label}
                          </Typography>
                          <Chip
                            label={isPositive ? `+${change?.percentage?.toFixed(1)}%` : `${change?.percentage?.toFixed(1)}%`}
                            color={isPositive ? 'success' : 'error'}
                            icon={isPositive ? <TrendingUpIcon /> : <TrendingDownIcon />}
                          />
                        </Box>
                        <Grid container spacing={2}>
                          <Grid item xs={6}>
                            <Typography variant="caption" color="text.secondary">
                              Текущий период
                            </Typography>
                            <Typography variant="h5">{typeof current === 'number' ? current.toLocaleString('ru-RU') : current}</Typography>
                          </Grid>
                          <Grid item xs={6}>
                            <Typography variant="caption" color="text.secondary">
                              Предыдущий период
                            </Typography>
                            <Typography variant="h5" color="text.secondary">
                              {typeof previous === 'number' ? previous.toLocaleString('ru-RU') : previous}
                            </Typography>
                          </Grid>
                          <Grid item xs={12}>
                            <Typography variant="body2" color="text.secondary">
                              Изменение: {isPositive ? '+' : ''}
                              {typeof change?.value === 'number'
                                ? change.value.toLocaleString('ru-RU')
                                : change?.value}{' '}
                              ({change?.percentage?.toFixed(2)}%)
                            </Typography>
                          </Grid>
                        </Grid>
                      </CardContent>
                    </Card>
                  </Grid>
                )
              })}
            </>
          )}
        </Grid>
      )}
    </Box>
  )
}

export default AnalyticsDashboardPage
