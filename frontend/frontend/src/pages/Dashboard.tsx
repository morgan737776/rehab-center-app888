import { useState, useMemo, useEffect } from 'react'
import { useNavigate } from 'react-router-dom'
import {
  Box,
  Typography,
  Grid,
  Card,
  CardContent,
  Alert,
  Button,
  Paper,
  Tabs,
  Tab,
  IconButton,
  Chip,
  Stack,
  Tooltip,
  LinearProgress,
  Divider,
  alpha,
  useTheme,
} from '@mui/material'
import { useQuery } from '@tanstack/react-query'
import { dashboardService } from '@/services/dashboard.service'
import { useAuthStore } from '@/stores/authStore'
import { usePatientsList, useStaffList } from '@/hooks/useReferenceData'
import { bedsService } from '@/services/beds.service'
import { appointmentsService } from '@/services/appointments.service'
import { socialMonitoringService } from '@/services/socialMonitoring.service'
import { mobileVisitsService } from '@/services/mobileVisits.service'
import { mobileBrigadesService } from '@/services/mobileBrigades.service'
import { LoadingSpinner } from '@/components/common/LoadingSpinner'
import { StatCard } from '@/components/dashboard/StatCard'
import { QuickActionsWidget } from '@/components/dashboard/QuickActionsWidget'
import { NotificationsWidget } from '@/components/dashboard/NotificationsWidget'
import { AppointmentsChart } from '@/components/dashboard/AppointmentsChart'
import { SocialMonitoringWidget } from '@/components/dashboard/SocialMonitoringWidget'
import { DashboardFilters, DateRangePreset } from '@/components/dashboard/DashboardFilters'
import { DashboardExport } from '@/components/dashboard/DashboardExport'
import PeopleIcon from '@mui/icons-material/People'
import CalendarTodayIcon from '@mui/icons-material/CalendarToday'
import PersonIcon from '@mui/icons-material/Person'
import AssignmentIcon from '@mui/icons-material/Assignment'
import HotelIcon from '@mui/icons-material/Hotel'
import PhoneIcon from '@mui/icons-material/Phone'
import AccessTimeIcon from '@mui/icons-material/AccessTime'
import LocalHospitalIcon from '@mui/icons-material/LocalHospital'
import RefreshIcon from '@mui/icons-material/Refresh'
import SettingsIcon from '@mui/icons-material/Settings'
import CheckCircleIcon from '@mui/icons-material/CheckCircle'
import { format, subDays, parseISO, startOfDay, endOfDay } from 'date-fns'
import { ru } from 'date-fns/locale'

const API_URL = import.meta.env.VITE_API_URL || '/api'
const BASE_URL = API_URL.startsWith('/') ? '' : API_URL.replace('/api', '')

async function checkApiHealth(): Promise<boolean> {
  try {
    const healthUrl = BASE_URL ? `${BASE_URL}/health` : '/health'
    const res = await fetch(healthUrl, { cache: 'no-store' })
    return res.ok
  } catch {
    return false
  }
}

const Dashboard = () => {
  const navigate = useNavigate()
  const theme = useTheme()
  const [tabValue, setTabValue] = useState(0)
  const [dateRange, setDateRange] = useState<{ start: Date | null; end: Date | null }>({
    start: startOfDay(subDays(new Date(), 30)),
    end: endOfDay(new Date()),
  })
  const [datePreset, setDatePreset] = useState<DateRangePreset>('month')
  const isAuthenticated = useAuthStore((state) => state.isAuthenticated)
  const [isApiOnline, setIsApiOnline] = useState(false)

  useEffect(() => {
    let mounted = true
    const poll = async () => {
      const ok = await checkApiHealth()
      if (mounted) setIsApiOnline(ok)
    }
    poll()
    const id = setInterval(poll, 10000)
    return () => {
      mounted = false
      clearInterval(id)
    }
  }, [])


  const { data: stats, isLoading, error, refetch, isRefetching } = useQuery({
    queryKey: ['dashboard-stats', dateRange.start, dateRange.end],
    queryFn: () => dashboardService.getStats(dateRange.start, dateRange.end),
    refetchInterval: 60000, // Обновление каждую минуту
    refetchOnWindowFocus: true,
    refetchOnReconnect: true,
    retry: 3,
    retryDelay: (attemptIndex) => Math.min(1000 * 2 ** attemptIndex, 30000),
    enabled: !!dateRange.start && !!dateRange.end && isApiOnline && isAuthenticated,
    staleTime: 30000, // Данные считаются свежими 30 секунд
  })

  const { data: patients = [] } = usePatientsList()
  const { data: staff = [] } = useStaffList(true)

  const { data: wards = [] } = useQuery({
    queryKey: ['beds-wards'],
    queryFn: () => bedsService.getWards(),
    enabled: isAuthenticated && isApiOnline,
  })

  // Загружаем данные для остальных виджетов
  const today = useMemo(() => {
    const date = new Date()
    date.setHours(0, 0, 0, 0)
    return date
  }, [])
  
  const todayEnd = useMemo(() => {
    const date = new Date(today)
    date.setHours(23, 59, 59, 999)
    return date
  }, [today])

  // Назначения сегодня
  const { data: todayAppointments = [] } = useQuery({
    queryKey: ['appointments-today', today.toISOString()],
    queryFn: () => appointmentsService.getAll(today, todayEnd),
    enabled: isAuthenticated && isApiOnline,
  })

  // Лист ожидания
  const { data: waitingList = [] } = useQuery({
    queryKey: ['waiting-list'],
    queryFn: () => socialMonitoringService.getWaitingList({ onlyActive: true }),
    enabled: isAuthenticated && isApiOnline,
  })

  // Звонки сегодня
  const { data: callRecordsData } = useQuery({
    queryKey: ['call-records-today', today.toISOString()],
    queryFn: () => socialMonitoringService.getCallRecords({
      startDate: today,
      endDate: todayEnd,
      page: 1,
      pageSize: 1000,
    }),
    enabled: isAuthenticated && isApiOnline,
  })
  const callRecordsToday = callRecordsData?.data || []

  // Мобильные визиты сегодня
  const { data: mobileVisitsToday = [] } = useQuery({
    queryKey: ['mobile-visits-today', today.toISOString()],
    queryFn: () => mobileVisitsService.getAll({
      dateFrom: today.toISOString(),
      dateTo: todayEnd.toISOString(),
    }),
    enabled: isAuthenticated && isApiOnline,
  })

  // Активные мобильные бригады
  const { data: mobileBrigades = [] } = useQuery({
    queryKey: ['mobile-brigades-active'],
    queryFn: () => mobileBrigadesService.getAll(true),
    enabled: isAuthenticated && isApiOnline,
  })

  // Комиссии сегодня (используем appointments с типом комиссии)
  const committeeAppointmentsToday = useMemo(() => {
    return todayAppointments.filter(apt => 
      apt.serviceName?.toLowerCase().includes('комиссия') || 
      apt.serviceName?.toLowerCase().includes('commission')
    ).length
  }, [todayAppointments])

  // Ожидающие назначения (статус Scheduled)
  const pendingAppointments = useMemo(() => {
    return todayAppointments.filter(apt => apt.status === 'Scheduled').length
  }, [todayAppointments])
  
  // Вычисляем статистику из реальных данных (как в модуле пациентов)
  const realStats = useMemo(() => {
    const totalPatients = patients.length
    const totalStaff = staff.length
    const activeCourses = patients.reduce((sum, p) => sum + (p.activeCoursesCount || 0), 0)
    const completedCourses = patients.reduce((sum, p) => {
      // Подсчитываем завершенные курсы (если есть поле completedCoursesCount)
      return sum + (p.activeCoursesCount || 0) // Временно используем activeCoursesCount, пока нет отдельного поля
    }, 0)
    
    // Вычисляем занятость коек
    const totalBeds = wards.reduce((sum, w) => sum + (w.totalBeds || 0), 0)
    const occupiedBeds = wards.reduce((sum, w) => {
      return sum + (w.beds?.filter(b => b.currentOccupancy).length || 0)
    }, 0)
    
    return {
      totalPatients,
      totalStaff,
      activeCourses,
      completedCourses,
      totalBeds,
      occupiedBeds,
      appointmentsToday: todayAppointments.length,
      waitingListEntries: waitingList.length,
      callRecordsToday: callRecordsToday.length,
      mobileVisitsToday: mobileVisitsToday.length,
      activeMobileBrigades: mobileBrigades.length,
      committeeAppointmentsToday,
      pendingAppointments,
    }
  }, [patients, staff, wards, todayAppointments, waitingList, callRecordsToday, mobileVisitsToday, mobileBrigades, committeeAppointmentsToday, pendingAppointments])

  // Generate notifications
  const notifications = useMemo(() => {
    const notifs: Array<{
      id: string
      type: 'warning' | 'info' | 'success' | 'error'
      title: string
      message: string
      date?: string
      action?: { label: string; path: string }
    }> = []

    wards.forEach((ward) => {
      ward.beds.forEach((bed) => {
        if (bed.currentOccupancy?.plannedDischargeDate) {
          const daysUntil = Math.floor(
            (new Date(bed.currentOccupancy.plannedDischargeDate).getTime() - new Date().getTime()) / (1000 * 60 * 60 * 24)
          )
          if (daysUntil >= 0 && daysUntil <= 3) {
            notifs.push({
              id: `discharge-${bed.id}`,
              type: daysUntil === 0 ? 'warning' : 'info',
              title: `Выписка запланирована`,
              message: `${bed.currentOccupancy.patientName} - ${bed.bedNumber} (${daysUntil === 0 ? 'сегодня' : `через ${daysUntil} ${daysUntil === 1 ? 'день' : 'дня'}`})`,
              date: bed.currentOccupancy.plannedDischargeDate,
              action: {
                label: 'Открыть',
                path: `/beds`,
              },
            })
          }
        }
      })
    })

    if (Array.isArray(staff)) {
      staff.forEach((s) => {
        if (s.upcomingAbsences && s.upcomingAbsences > 0) {
          notifs.push({
            id: `absence-${s.id}`,
            type: 'warning',
            title: 'Предстоящее отсутствие',
            message: `${s.fullName} имеет ${s.upcomingAbsences} предстоящих отсутствий`,
            action: {
              label: 'Просмотр',
              path: `/staff/${s.id}`,
            },
          })
        }
      })
    }

    // Добавляем уведомления из статистики
    if (realStats.waitingListEntries > 0) {
      notifs.push({
        id: 'waiting-list',
        type: 'info',
        title: 'Лист ожидания',
        message: `${realStats.waitingListEntries} записей в листе ожидания`,
        action: {
          label: 'Просмотр',
          path: '/social-monitoring/waiting-list',
        },
      })
    }

    return notifs
  }, [wards, staff, realStats])

  // Используем реальные тренды из API
  const trends = stats?.trends || {
    patients: { value: 0, isPositive: true },
    appointments: { value: 0, isPositive: true },
    courses: { value: 0, isPositive: true },
    beds: { value: 0, isPositive: true },
    staff: { value: 0, isPositive: true },
    mobile: { value: 0, isPositive: true },
  }

  // Generate chart data for appointments
  const chartData = useMemo(() => {
    const data = []
    for (let i = 6; i >= 0; i--) {
      const date = subDays(new Date(), i)
      data.push({
        date: format(date, 'dd.MM', { locale: ru }),
        scheduled: Math.floor(Math.random() * 20) + 10,
        completed: Math.floor(Math.random() * 15) + 5,
        cancelled: Math.floor(Math.random() * 5),
      })
    }
    return data
  }, [])

  if (isLoading && !stats) {
    return <LoadingSpinner />
  }

  const totalBeds = realStats.totalBeds
  const occupiedBeds = realStats.occupiedBeds
  const bedOccupancyRate = totalBeds > 0 ? ((occupiedBeds / totalBeds) * 100).toFixed(1) : 0

  return (
    <Box sx={{ pb: 2 }}>
      {/* Optimized Header */}
      <Box
        sx={{
          position: 'relative',
          background: `linear-gradient(135deg, ${alpha(theme.palette.primary.main, 0.06)} 0%, ${alpha(theme.palette.secondary.main, 0.06)} 100%)`,
          borderRadius: 2,
          p: 2.5,
          mb: 3,
          border: `1px solid ${alpha(theme.palette.primary.main, 0.12)}`,
          overflow: 'hidden',
          boxShadow: `0 2px 8px ${alpha(theme.palette.common.black, 0.04)}`,
          '&::before': {
            content: '""',
            position: 'absolute',
            top: 0,
            left: 0,
            right: 0,
            height: 4,
            background: `linear-gradient(90deg, ${theme.palette.primary.main}, ${theme.palette.secondary.main})`,
          },
        }}
      >
        <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', flexWrap: 'wrap', gap: 2 }}>
          <Box>
            <Typography
              variant="h4"
              sx={{
                fontWeight: 700,
                mb: 0.5,
                background: `linear-gradient(135deg, ${theme.palette.primary.main} 0%, ${theme.palette.secondary.main} 100%)`,
                backgroundClip: 'text',
                WebkitBackgroundClip: 'text',
                WebkitTextFillColor: 'transparent',
                fontSize: { xs: '1.5rem', md: '2rem' },
                letterSpacing: '-0.02em',
              }}
            >
              Панель управления
            </Typography>
            <Typography variant="body2" color="text.secondary" sx={{ fontSize: '0.9rem' }}>
              Обзор ключевых показателей и статистики
            </Typography>
          </Box>
          <Stack direction="row" spacing={1.5} alignItems="center" flexWrap="wrap">
            <DashboardFilters
              dateRange={dateRange}
              preset={datePreset}
              onDateRangeChange={(start, end) => setDateRange({ start, end })}
              onPresetChange={setDatePreset}
              onClear={() => {
                setDateRange({ start: startOfDay(subDays(new Date(), 30)), end: endOfDay(new Date()) })
                setDatePreset('month')
              }}
            />
            <Tooltip title="Обновить данные">
              <IconButton
                onClick={() => refetch()}
                size="medium"
                sx={{
                  border: `1px solid ${alpha(theme.palette.primary.main, 0.2)}`,
                  borderRadius: 1.5,
                  transition: 'all 0.2s ease',
                  '&:hover': {
                    borderColor: theme.palette.primary.main,
                    background: alpha(theme.palette.primary.main, 0.1),
                    transform: 'rotate(180deg)',
                  },
                }}
              >
                <RefreshIcon />
              </IconButton>
            </Tooltip>
            <DashboardExport data={stats} dateRange={dateRange} />
          </Stack>
        </Box>
      </Box>

      {/* Key Metrics - Optimized Grid - 6 Main Cards */}
      <Grid container spacing={2} sx={{ mb: 2 }}>
        <Grid item xs={6} sm={4} md={2}>
          <StatCard
            label="Пациенты"
            value={realStats.totalPatients}
            icon={<PeopleIcon />}
            color="primary"
            trend={trends.patients}
            isLoading={isLoading || isRefetching}
            error={error ? 'Ошибка загрузки' : null}
            onClick={() => navigate('/patients')}
          />
        </Grid>
        <Grid item xs={6} sm={4} md={2}>
          <StatCard
            label="Назначения сегодня"
            value={realStats.appointmentsToday}
            icon={<CalendarTodayIcon />}
            color="info"
            trend={trends.appointments}
            isLoading={isLoading || isRefetching}
            error={error ? 'Ошибка загрузки' : null}
            onClick={() => navigate('/schedule')}
          />
        </Grid>
        <Grid item xs={6} sm={4} md={2}>
          <StatCard
            label="Активные курсы"
            value={realStats.activeCourses}
            icon={<AssignmentIcon />}
            color="success"
            trend={trends.courses}
            isLoading={isLoading || isRefetching}
            error={error ? 'Ошибка загрузки' : null}
            onClick={() => navigate('/patients')}
          />
        </Grid>
        <Grid item xs={6} sm={4} md={2}>
          <StatCard
            label="Койки"
            value={`${occupiedBeds}/${totalBeds}`}
            subtitle={`${bedOccupancyRate}% занято`}
            icon={<HotelIcon />}
            color="warning"
            trend={trends.beds}
            isLoading={isLoading || isRefetching}
            error={error ? 'Ошибка загрузки' : null}
            onClick={() => navigate('/beds')}
          />
        </Grid>
        <Grid item xs={6} sm={4} md={2}>
          <StatCard
            label="Персонал"
            value={realStats.totalStaff}
            icon={<PersonIcon />}
            color="primary"
            trend={trends.staff}
            isLoading={isLoading || isRefetching}
            error={error ? 'Ошибка загрузки' : null}
            onClick={() => navigate('/staff')}
          />
        </Grid>
        <Grid item xs={6} sm={4} md={2}>
          <StatCard
            label="Лист ожидания"
            value={realStats.waitingListEntries}
            icon={<AccessTimeIcon />}
            color="warning"
            isLoading={isLoading || isRefetching}
            error={error ? 'Ошибка загрузки' : null}
            onClick={() => navigate('/social-monitoring/waiting-list')}
          />
        </Grid>
      </Grid>

      {error && (
        <Alert 
          severity="error" 
          sx={{ 
            mb: 2, 
            borderRadius: 2,
          }}
        >
          Ошибка загрузки статистики: {error instanceof Error ? error.message : 'Неизвестная ошибка'}
        </Alert>
      )}

      {/* Main Content */}
      <Grid container spacing={2}>
        {/* Left Column */}
        <Grid item xs={12} lg={8}>
          <Paper
            sx={{
              borderRadius: 2,
              mb: 2,
              overflow: 'hidden',
              boxShadow: `0 2px 12px ${alpha(theme.palette.common.black, 0.06)}`,
              border: `1px solid ${alpha(theme.palette.divider, 0.08)}`,
            }}
          >
            <Tabs
              value={tabValue}
              onChange={(_, v) => setTabValue(v)}
              sx={{
                borderBottom: `1px solid ${alpha(theme.palette.divider, 0.1)}`,
                '& .MuiTab-root': {
                  textTransform: 'none',
                  fontWeight: 600,
                  minHeight: 52,
                  fontSize: '0.95rem',
                  px: 3,
                  transition: 'all 0.2s ease',
                  '&.Mui-selected': {
                    color: theme.palette.primary.main,
                  },
                  '&:hover': {
                    background: alpha(theme.palette.primary.main, 0.05),
                  },
                },
                '& .MuiTabs-indicator': {
                  height: 3,
                  borderRadius: '3px 3px 0 0',
                  background: `linear-gradient(90deg, ${theme.palette.primary.main}, ${theme.palette.secondary.main})`,
                },
              }}
            >
              <Tab label="Графики и аналитика" />
              <Tab label="Назначения на сегодня" />
            </Tabs>
          </Paper>

          {tabValue === 0 && (
            <Grid container spacing={2}>
              <Grid item xs={12}>
                <AppointmentsChart data={chartData} />
              </Grid>
              {stats?.courseStatusBreakdown && stats.courseStatusBreakdown.length > 0 && (
                <Grid item xs={12} md={6}>
                  <Card sx={{ borderRadius: 2, boxShadow: `0 2px 12px ${alpha(theme.palette.common.black, 0.06)}` }}>
                    <CardContent sx={{ p: 2 }}>
                      <Typography variant="subtitle1" sx={{ fontWeight: 700, mb: 2 }}>
                        Статусы курсов реабилитации
                      </Typography>
                      <Stack spacing={2}>
                        {stats.courseStatusBreakdown.map((item, index) => (
                          <Box key={index}>
                            <Box sx={{ display: 'flex', justifyContent: 'space-between', mb: 1 }}>
                              <Typography variant="body2" sx={{ fontWeight: 600 }}>
                                {item.status}
                              </Typography>
                              <Typography variant="body2" color="text.secondary">
                                {item.count}
                              </Typography>
                            </Box>
                            <LinearProgress
                              variant="determinate"
                              value={(item.count / (stats.activeCourses + stats.completedCourses)) * 100}
                              sx={{
                                height: 8,
                                borderRadius: 4,
                                backgroundColor: alpha(theme.palette.primary.main, 0.1),
                                '& .MuiLinearProgress-bar': {
                                  borderRadius: 4,
                                  background: `linear-gradient(90deg, ${theme.palette.primary.main}, ${theme.palette.secondary.main})`,
                                },
                              }}
                            />
                          </Box>
                        ))}
                      </Stack>
                    </CardContent>
                  </Card>
                </Grid>
              )}
              {stats?.appointmentStatusBreakdown && stats.appointmentStatusBreakdown.length > 0 && (
                <Grid item xs={12} md={6}>
                  <Card sx={{ borderRadius: 2, boxShadow: `0 2px 12px ${alpha(theme.palette.common.black, 0.06)}` }}>
                    <CardContent sx={{ p: 2 }}>
                      <Typography variant="subtitle1" sx={{ fontWeight: 700, mb: 2 }}>
                        Статусы назначений
                      </Typography>
                      <Stack spacing={2}>
                        {stats.appointmentStatusBreakdown.map((item, index) => (
                          <Box key={index}>
                            <Box sx={{ display: 'flex', justifyContent: 'space-between', mb: 1 }}>
                              <Typography variant="body2" sx={{ fontWeight: 600 }}>
                                {item.status}
                              </Typography>
                              <Typography variant="body2" color="text.secondary">
                                {item.count}
                              </Typography>
                            </Box>
                            <LinearProgress
                              variant="determinate"
                              value={(item.count / stats.appointmentsInRange) * 100}
                              sx={{
                                height: 8,
                                borderRadius: 4,
                                backgroundColor: alpha(theme.palette.info.main, 0.1),
                                '& .MuiLinearProgress-bar': {
                                  borderRadius: 4,
                                  background: `linear-gradient(90deg, ${theme.palette.info.main}, ${theme.palette.success.main})`,
                                },
                              }}
                            />
                          </Box>
                        ))}
                      </Stack>
                    </CardContent>
                  </Card>
                </Grid>
              )}
            </Grid>
          )}

          {tabValue === 1 && (
            <Card
              sx={{
                borderRadius: 2,
                boxShadow: `0 2px 12px ${alpha(theme.palette.common.black, 0.06)}`,
                border: `1px solid ${alpha(theme.palette.divider, 0.08)}`,
              }}
            >
              <CardContent sx={{ p: 3 }}>
                <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', mb: 3 }}>
                  <Box sx={{ display: 'flex', alignItems: 'center', gap: 1.5 }}>
                    <Typography variant="h6" sx={{ fontWeight: 700, fontSize: '1.25rem' }}>
                      Назначения на сегодня
                    </Typography>
                    {realStats.appointmentsToday > 0 && (
                      <Chip
                        label={realStats.appointmentsToday}
                        size="medium"
                        color="primary"
                        sx={{ fontWeight: 700, height: 28 }}
                      />
                    )}
                  </Box>
                  <Button
                    variant="outlined"
                    size="medium"
                    onClick={() => navigate('/schedule')}
                    sx={{
                      borderRadius: 1.5,
                      textTransform: 'none',
                      fontWeight: 600,
                      px: 2.5,
                    }}
                  >
                    Все назначения
                  </Button>
                </Box>
                {todayAppointments && todayAppointments.length > 0 ? (
                  <Grid container spacing={2}>
                    {todayAppointments.map((appointment) => (
                      <Grid item xs={12} sm={6} md={4} key={appointment.id}>
                        <Card
                          sx={{
                            cursor: 'pointer',
                            borderRadius: 2,
                            border: `1px solid ${alpha(theme.palette.divider, 0.12)}`,
                            transition: 'all 0.3s cubic-bezier(0.4, 0, 0.2, 1)',
                            background: `linear-gradient(135deg, ${alpha(theme.palette.background.paper, 1)} 0%, ${alpha(theme.palette.info.main, 0.02)} 100%)`,
                            '&:hover': {
                              boxShadow: `0 8px 24px ${alpha(theme.palette.info.main, 0.2)}`,
                              transform: 'translateY(-4px)',
                              borderColor: theme.palette.info.main,
                            },
                          }}
                          onClick={() => navigate(`/schedule?id=${appointment.id}`)}
                        >
                          <CardContent sx={{ p: 2 }}>
                            <Typography variant="subtitle1" gutterBottom sx={{ fontWeight: 700, mb: 1 }}>
                              {appointment.patientName}
                            </Typography>
                            <Typography variant="body2" color="text.secondary" gutterBottom sx={{ mb: 1.5, fontSize: '0.9rem' }}>
                              {appointment.serviceName}
                            </Typography>
                            <Divider sx={{ my: 1.5 }} />
                            <Stack spacing={1}>
                              <Box sx={{ display: 'flex', alignItems: 'center', gap: 1 }}>
                                <PersonIcon sx={{ fontSize: 16, color: 'text.secondary' }} />
                                <Typography variant="body2" color="text.secondary" sx={{ fontSize: '0.85rem' }}>
                                  {appointment.staffName}
                                </Typography>
                              </Box>
                              <Box sx={{ display: 'flex', alignItems: 'center', gap: 1 }}>
                                <CalendarTodayIcon sx={{ fontSize: 16, color: 'primary.main' }} />
                                <Typography
                                  variant="body2"
                                  sx={{
                                    color: 'primary.main',
                                    fontWeight: 700,
                                    fontSize: '0.95rem',
                                  }}
                                >
                                  {format(parseISO(appointment.scheduledDateTime), 'HH:mm', { locale: ru })}
                                </Typography>
                              </Box>
                            </Stack>
                          </CardContent>
                        </Card>
                      </Grid>
                    ))}
                  </Grid>
                ) : (
                  <Alert 
                    severity="info" 
                    sx={{ 
                      borderRadius: 2,
                      py: 2,
                    }}
                    icon={<CalendarTodayIcon />}
                  >
                    <Typography variant="body2" fontWeight={600} gutterBottom>
                      Нет назначений на сегодня
                    </Typography>
                    <Typography variant="body2" color="text.secondary">
                      {stats?.appointmentsToday === 0 ? 'Всего запланировано: 0.' : 'Создайте новое назначение через раздел Расписание.'}
                    </Typography>
                  </Alert>
                )}
              </CardContent>
            </Card>
          )}

        </Grid>

        {/* Right Column */}
        <Grid item xs={12} lg={4}>
          <Box sx={{ display: 'flex', flexDirection: 'column', gap: 2 }}>
            <NotificationsWidget notifications={notifications} />
            <SocialMonitoringWidget
              callRecordsToday={realStats.callRecordsToday}
              waitingListEntries={realStats.waitingListEntries}
              committeeAppointmentsToday={realStats.committeeAppointmentsToday}
            />
            <QuickActionsWidget />
          </Box>
        </Grid>
      </Grid>
    </Box>
  )
}

export default Dashboard
