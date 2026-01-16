import { useState } from 'react'
import { useNavigate } from 'react-router-dom'
import {
  Box,
  Typography,
  Card,
  CardContent,
  Grid,
  Button,
  Chip,
  List,
  ListItem,
  ListItemIcon,
  ListItemText,
  Stack,
  LinearProgress,
  IconButton,
  Tooltip,
  Divider,
  Paper,
  Alert,
} from '@mui/material'
import { useQuery } from '@tanstack/react-query'
import { mobileBrigadesService, MobileBrigadeDto } from '@/services/mobileBrigades.service'
import { mobileVisitsService, MobileVisitDto } from '@/services/mobileVisits.service'
import { mobileRehabStatisticsService } from '@/services/mobileRehabStatistics.service'
import DirectionsCarIcon from '@mui/icons-material/DirectionsCar'
import EventIcon from '@mui/icons-material/Event'
import CheckCircleIcon from '@mui/icons-material/CheckCircle'
import ScheduleIcon from '@mui/icons-material/Schedule'
import RouteIcon from '@mui/icons-material/Route'
import TrendingUpIcon from '@mui/icons-material/TrendingUp'
import AssignmentIcon from '@mui/icons-material/Assignment'
import PersonIcon from '@mui/icons-material/Person'
import AccessTimeIcon from '@mui/icons-material/AccessTime'
import LocationOnIcon from '@mui/icons-material/LocationOn'
import { format, parseISO, isToday, isTomorrow } from 'date-fns'
import { ru } from 'date-fns/locale'
import { LoadingSpinner } from '@/components/common/LoadingSpinner'

const getStatusColor = (status: string) => {
  switch (status?.toLowerCase()) {
    case 'completed':
      return 'success'
    case 'in_progress':
      return 'info'
    case 'scheduled':
      return 'primary'
    case 'cancelled':
      return 'error'
    case 'no_show':
      return 'warning'
    default:
      return 'default'
  }
}

const getStatusLabel = (status: string) => {
  switch (status?.toLowerCase()) {
    case 'completed':
      return 'Завершен'
    case 'in_progress':
      return 'В работе'
    case 'scheduled':
      return 'Запланирован'
    case 'cancelled':
      return 'Отменен'
    case 'no_show':
      return 'Неявка'
    default:
      return status
  }
}

const formatDate = (date: string) => {
  const parsed = parseISO(date)
  if (isToday(parsed)) return `Сегодня ${format(parsed, 'HH:mm', { locale: ru })}`
  if (isTomorrow(parsed)) return `Завтра ${format(parsed, 'HH:mm', { locale: ru })}`
  return format(parsed, 'dd.MM.yyyy HH:mm', { locale: ru })
}

export const MobileRehabWidget = () => {
  const navigate = useNavigate()
  const today = new Date()
  const todayStart = new Date(today.getFullYear(), today.getMonth(), today.getDate())
  const todayEnd = new Date(todayStart)
  todayEnd.setDate(todayEnd.getDate() + 1)

  const { data: brigades = [], isLoading: brigadesLoading } = useQuery<MobileBrigadeDto[]>({
    queryKey: ['mobile-brigades', true],
    queryFn: () => mobileBrigadesService.getAll(true),
    refetchInterval: 30000,
  })

  const { data: todayVisits = [], isLoading: visitsLoading } = useQuery<MobileVisitDto[]>({
    queryKey: ['mobile-visits', 'today'],
    queryFn: () =>
      mobileVisitsService.getAll({
        dateFrom: todayStart.toISOString(),
        dateTo: todayEnd.toISOString(),
      }),
    refetchInterval: 30000,
  })

  const { data: statistics, isLoading: statsLoading } = useQuery({
    queryKey: ['mobile-rehab-stats', 'dashboard'],
    queryFn: async () => {
      try {
        const dateFrom = new Date()
        dateFrom.setDate(dateFrom.getDate() - 7)
        const stats = await mobileRehabStatisticsService.getVisitsStatistics(
          dateFrom.toISOString(),
          new Date().toISOString()
        )
        return stats
      } catch {
        return null
      }
    },
    refetchInterval: 60000,
  })

  const { data: efficiency, isLoading: efficiencyLoading } = useQuery({
    queryKey: ['mobile-rehab-efficiency', 'dashboard'],
    queryFn: async () => {
      try {
        const dateFrom = new Date()
        dateFrom.setDate(dateFrom.getDate() - 7)
        const eff = await mobileRehabStatisticsService.getBrigadesEfficiency(
          dateFrom.toISOString(),
          new Date().toISOString()
        )
        return eff
      } catch {
        return null
      }
    },
  })

  const isLoading = brigadesLoading || visitsLoading || statsLoading

  // Убеждаемся, что данные являются массивами
  const safeBrigades = Array.isArray(brigades) ? brigades : []
  const safeTodayVisits = Array.isArray(todayVisits) ? todayVisits : []

  const activeBrigades = safeBrigades.filter((b) => b.isActive)
  const todayActiveVisits = safeTodayVisits.filter(
    (v) => v.status === 'InProgress' || v.status === 'Scheduled'
  )
  const todayCompletedVisits = safeTodayVisits.filter((v) => v.status === 'Completed')
  const todayPendingVisits = safeTodayVisits.filter((v) => v.status === 'Scheduled')

  const completionRate = statistics?.completionRate
    ? Math.round(statistics.completionRate)
    : safeTodayVisits.length > 0
    ? Math.round((todayCompletedVisits.length / safeTodayVisits.length) * 100)
    : 0

  if (isLoading && !statistics) {
    return <LoadingSpinner />
  }

  return (
    <Card 
      sx={{ 
        height: '100%',
        borderRadius: 2,
        boxShadow: '0 2px 8px rgba(0,0,0,0.06)',
        border: '1px solid',
        borderColor: 'divider',
      }}
    >
      <CardContent sx={{ p: 1.5, '&:last-child': { pb: 1.5 } }}>
        <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', mb: 1.5 }}>
          <Box sx={{ display: 'flex', alignItems: 'center', gap: 0.75 }}>
            <DirectionsCarIcon color="primary" sx={{ fontSize: '1.1rem' }} />
            <Typography variant="subtitle1" sx={{ fontWeight: 700, fontSize: '0.95rem' }}>Мобильная реабилитация</Typography>
          </Box>
          <Button
            variant="outlined"
            size="small"
            onClick={() => navigate('/mobile-brigades')}
            sx={{ fontSize: '0.75rem', px: 1, py: 0.5 }}
          >
            Все бригады
          </Button>
        </Box>

        <Grid container spacing={1} sx={{ mb: 1.5 }}>
          <Grid item xs={12} sm={6} md={3}>
            <Paper variant="outlined" sx={{ p: 1, textAlign: 'center', borderRadius: 1.5 }}>
              <Typography variant="h6" color="primary" sx={{ fontSize: '1.25rem', fontWeight: 700 }}>
                {activeBrigades.length}
              </Typography>
              <Typography variant="caption" color="text.secondary" sx={{ fontSize: '0.7rem' }}>
                Активных бригад
              </Typography>
            </Paper>
          </Grid>
          <Grid item xs={12} sm={6} md={3}>
            <Paper variant="outlined" sx={{ p: 1, textAlign: 'center', borderRadius: 1.5 }}>
              <Typography variant="h6" color="info.main" sx={{ fontSize: '1.25rem', fontWeight: 700 }}>
                {todayActiveVisits.length}
              </Typography>
              <Typography variant="caption" color="text.secondary" sx={{ fontSize: '0.7rem' }}>
                Визитов сегодня
              </Typography>
            </Paper>
          </Grid>
          <Grid item xs={12} sm={6} md={3}>
            <Paper variant="outlined" sx={{ p: 1, textAlign: 'center', borderRadius: 1.5 }}>
              <Typography variant="h6" color="success.main" sx={{ fontSize: '1.25rem', fontWeight: 700 }}>
                {todayCompletedVisits.length}
              </Typography>
              <Typography variant="caption" color="text.secondary" sx={{ fontSize: '0.7rem' }}>
                Завершено
              </Typography>
            </Paper>
          </Grid>
          <Grid item xs={12} sm={6} md={3}>
            <Paper variant="outlined" sx={{ p: 1, textAlign: 'center', borderRadius: 1.5 }}>
              <Typography variant="h6" color="primary" sx={{ fontSize: '1.25rem', fontWeight: 700 }}>
                {completionRate}%
              </Typography>
              <Typography variant="caption" color="text.secondary" sx={{ fontSize: '0.7rem' }}>
                Процент выполнения
              </Typography>
            </Paper>
          </Grid>
        </Grid>

        {/* Статистика за неделю */}
        {statistics && (
          <Box sx={{ mb: 1.5 }}>
            <Typography variant="caption" color="text.secondary" gutterBottom sx={{ fontSize: '0.75rem' }}>
              За последние 7 дней
            </Typography>
            <Grid container spacing={1.5}>
              <Grid item xs={6}>
                <Box>
                  <Typography variant="caption" color="text.secondary" sx={{ fontSize: '0.7rem' }}>
                    Всего визитов
                  </Typography>
                  <Typography variant="subtitle2" sx={{ fontWeight: 700, fontSize: '0.95rem' }}>{statistics.totalVisits || 0}</Typography>
                </Box>
              </Grid>
              <Grid item xs={6}>
                <Box>
                  <Typography variant="caption" color="text.secondary" sx={{ fontSize: '0.7rem' }}>
                    Расстояние (км)
                  </Typography>
                  <Typography variant="subtitle2" sx={{ fontWeight: 700, fontSize: '0.95rem' }}>
                    {statistics.totalDistanceKm ? Math.round(statistics.totalDistanceKm) : 0} км
                  </Typography>
                </Box>
              </Grid>
            </Grid>
          </Box>
        )}

        <Divider sx={{ my: 1 }} />

        {/* Активные бригады */}
        <Box sx={{ mb: 1.5 }}>
          <Typography variant="caption" fontWeight="700" gutterBottom sx={{ fontSize: '0.85rem' }}>
            Активные бригады
          </Typography>
          {activeBrigades.length === 0 ? (
            <Alert severity="info" sx={{ mt: 1, borderRadius: 1.5, py: 0.5 }}>
              Нет активных бригад
            </Alert>
          ) : (
            <List dense sx={{ p: 0 }}>
              {activeBrigades.slice(0, 3).map((brigade) => (
                <ListItem
                  key={brigade.id}
                  sx={{
                    cursor: 'pointer',
                    '&:hover': { bgcolor: 'action.hover' },
                    borderRadius: 1.5,
                    p: 0.75,
                    mb: 0.5,
                  }}
                  onClick={() => navigate(`/mobile-brigades?brigade=${brigade.id}`)}
                >
                  <ListItemIcon sx={{ minWidth: 32 }}>
                    <DirectionsCarIcon color="primary" sx={{ fontSize: '1.1rem' }} />
                  </ListItemIcon>
                  <ListItemText
                    primary={<Typography variant="caption" sx={{ fontWeight: 600, fontSize: '0.8rem' }}>{brigade.name}</Typography>}
                    secondary={
                      <Box component="span" sx={{ display: 'block' }}>
                        <Typography variant="caption" component="span" display="block" sx={{ fontSize: '0.7rem' }}>
                          {brigade.leaderName}
                        </Typography>
                        <Typography variant="caption" component="span" color="text.secondary" sx={{ fontSize: '0.7rem' }}>
                          {brigade.todayAppointments || 0} визитов сегодня
                        </Typography>
                      </Box>
                    }
                    sx={{ m: 0 }}
                  />
                  <Chip
                    label={brigade.isActive ? 'Активна' : 'Неактивна'}
                    size="small"
                    color={brigade.isActive ? 'success' : 'default'}
                    sx={{ height: 18, fontSize: '0.65rem', minHeight: 18 }}
                  />
                </ListItem>
              ))}
            </List>
          )}
        </Box>

        <Divider sx={{ my: 1 }} />

        {/* Сегодняшние визиты */}
        <Box sx={{ mb: 1.5 }}>
          <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', mb: 0.75 }}>
            <Typography variant="caption" fontWeight="700" sx={{ fontSize: '0.85rem' }}>
              Визиты сегодня
            </Typography>
            <Button
              size="small"
              onClick={() => navigate('/mobile-visits')}
              sx={{ textTransform: 'none', fontSize: '0.7rem', px: 1, py: 0.25 }}
            >
              Все визиты
            </Button>
          </Box>
          {todayPendingVisits.length === 0 && todayActiveVisits.length === 0 ? (
            <Alert severity="info" sx={{ mt: 1, borderRadius: 1.5, py: 0.5 }}>
              Нет визитов на сегодня
            </Alert>
          ) : (
            <List dense sx={{ p: 0 }}>
              {[...todayActiveVisits, ...todayPendingVisits].slice(0, 5).map((visit) => (
                <ListItem
                  key={visit.id}
                  sx={{
                    cursor: 'pointer',
                    '&:hover': { bgcolor: 'action.hover' },
                    borderRadius: 1.5,
                    mb: 0.5,
                    p: 0.75,
                  }}
                  onClick={() => navigate(`/mobile-visits?visit=${visit.id}`)}
                >
                  <ListItemIcon sx={{ minWidth: 32 }}>
                    <EventIcon color={getStatusColor(visit.status) as any} sx={{ fontSize: '1.1rem' }} />
                  </ListItemIcon>
                  <ListItemText
                    primary={
                      <Box component="span" sx={{ display: 'flex', alignItems: 'center', gap: 0.75, flexWrap: 'wrap' }}>
                        <Typography variant="caption" component="span" fontWeight="600" sx={{ fontSize: '0.8rem' }}>
                          {visit.patientName}
                        </Typography>
                        <Chip
                          label={getStatusLabel(visit.status)}
                          size="small"
                          color={getStatusColor(visit.status) as any}
                          sx={{ height: 18, fontSize: '0.65rem', minHeight: 18 }}
                        />
                      </Box>
                    }
                    secondary={
                      <Box component="span" sx={{ display: 'block' }}>
                        <Typography variant="caption" component="span" display="block" sx={{ fontSize: '0.7rem' }}>
                          {visit.mobileBrigadeName}
                        </Typography>
                        <Typography variant="caption" component="span" color="text.secondary" sx={{ fontSize: '0.7rem' }}>
                          {formatDate(visit.scheduledDateTime)}
                        </Typography>
                        {visit.address && (
                          <Box component="span" sx={{ display: 'flex', alignItems: 'center', gap: 0.5, mt: 0.25 }}>
                            <LocationOnIcon sx={{ fontSize: '0.7rem' }} />
                            <Typography variant="caption" component="span" color="text.secondary" sx={{ fontSize: '0.7rem' }}>
                              {visit.address}
                            </Typography>
                          </Box>
                        )}
                      </Box>
                    }
                    sx={{ m: 0 }}
                  />
                </ListItem>
              ))}
            </List>
          )}
        </Box>

        <Divider sx={{ my: 1 }} />

        {/* Быстрые действия */}
        <Box>
          <Typography variant="caption" color="text.secondary" gutterBottom sx={{ fontSize: '0.75rem' }}>
            Быстрые действия
          </Typography>
          <Stack direction="row" spacing={0.5} flexWrap="wrap" sx={{ gap: 0.5 }}>
            <Button
              variant="outlined"
              size="small"
              startIcon={<AssignmentIcon sx={{ fontSize: '1rem' }} />}
              onClick={() => navigate('/mobile-visits?create=true')}
              sx={{ fontSize: '0.7rem', px: 1, py: 0.25 }}
            >
              Новый визит
            </Button>
            <Button
              variant="outlined"
              size="small"
              startIcon={<RouteIcon sx={{ fontSize: '1rem' }} />}
              onClick={() => navigate('/route-optimization')}
              sx={{ fontSize: '0.7rem', px: 1, py: 0.25 }}
            >
              Оптимизация
            </Button>
            <Button
              variant="outlined"
              size="small"
              startIcon={<TrendingUpIcon sx={{ fontSize: '1rem' }} />}
              onClick={() => navigate('/mobile-rehab-statistics')}
              sx={{ fontSize: '0.7rem', px: 1, py: 0.25 }}
            >
              Статистика
            </Button>
          </Stack>
        </Box>

        {/* Эффективность бригад */}
        {efficiency && efficiency.length > 0 && (
          <>
            <Divider sx={{ my: 1 }} />
            <Box>
              <Typography variant="caption" color="text.secondary" gutterBottom sx={{ fontSize: '0.75rem' }}>
                Эффективность бригад
              </Typography>
              {efficiency.slice(0, 3).map((brigadeEff: any) => {
                // EfficiencyScore возвращается как значение от 0 до 1, конвертируем в проценты
                const efficiencyScore = (brigadeEff.efficiencyScore || 0) * 100
                const totalVisits = brigadeEff.totalVisits || 0
                const avgVisitsPerDay = brigadeEff.averageVisitsPerDay || 0
                return (
                  <Box key={brigadeEff.brigadeId} sx={{ mb: 1.5 }}>
                    <Box sx={{ display: 'flex', justifyContent: 'space-between', mb: 0.5 }}>
                      <Typography variant="caption" fontWeight="600" sx={{ fontSize: '0.75rem' }}>
                        {brigadeEff.brigadeName}
                      </Typography>
                      <Typography variant="caption" color="text.secondary" sx={{ fontSize: '0.7rem' }}>
                        {efficiencyScore > 0 ? `${Math.round(efficiencyScore)}%` : 'N/A'}
                      </Typography>
                    </Box>
                    <LinearProgress
                      variant="determinate"
                      value={Math.min(100, Math.max(0, efficiencyScore))}
                      sx={{ height: 6, borderRadius: 3 }}
                      color={
                        efficiencyScore >= 80 ? 'success' : efficiencyScore >= 50 ? 'info' : 'warning'
                      }
                    />
                    <Box sx={{ display: 'flex', justifyContent: 'space-between', mt: 0.5 }}>
                      <Typography variant="caption" color="text.secondary" sx={{ fontSize: '0.7rem' }}>
                        {totalVisits} визитов
                      </Typography>
                      {avgVisitsPerDay > 0 && (
                        <Typography variant="caption" color="text.secondary" sx={{ fontSize: '0.7rem' }}>
                          ~{avgVisitsPerDay.toFixed(1)} визитов/день
                        </Typography>
                      )}
                    </Box>
                  </Box>
                )
              })}
            </Box>
          </>
        )}
      </CardContent>
    </Card>
  )
}