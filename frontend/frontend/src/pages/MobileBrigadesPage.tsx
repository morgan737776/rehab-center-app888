import React, { useState } from 'react'
import { useNavigate, useLocation } from 'react-router-dom'
import {
  Box,
  Typography,
  Table,
  TableBody,
  TableCell,
  TableContainer,
  TableHead,
  TableRow,
  Paper,
  Alert,
  Button,
  IconButton,
  Chip,
  Grid,
  Card,
  CardContent,
  Dialog,
  DialogTitle,
  DialogContent,
  DialogActions,
  TextField,
  MenuItem,
  Autocomplete,
  List,
  ListItem,
  ListItemText,
  Divider,
  Tabs,
  Tab,
  Select,
  FormControl,
  InputLabel,
} from '@mui/material'
import { useQuery, useQueryClient } from '@tanstack/react-query'
import { mobileBrigadesService, MobileBrigadeDto, OptimizedRouteDto } from '@/services/mobileBrigades.service'
import { mobileVisitsService } from '@/services/mobileVisits.service'
import { mobileRehabStatisticsService } from '@/services/mobileRehabStatistics.service'
import { staffService } from '@/services/staff.service'
import { rehabilitationCoursesService } from '@/services/rehabilitationCourses.service'
import { LoadingSpinner } from '@/components/common/LoadingSpinner'
import { MobilePatientsList } from '@/components/mobile-rehab/MobilePatientsList'
import { Snackbar, Alert as MuiAlert } from '@mui/material'
import AddIcon from '@mui/icons-material/Add'
import RouteIcon from '@mui/icons-material/Route'
import VisibilityIcon from '@mui/icons-material/Visibility'
import EditIcon from '@mui/icons-material/Edit'
import DirectionsCarIcon from '@mui/icons-material/DirectionsCar'
import EventIcon from '@mui/icons-material/Event'
import BarChartIcon from '@mui/icons-material/BarChart'

interface TabPanelProps {
  children?: React.ReactNode
  index: number
  value: number
}

function TabPanel(props: TabPanelProps) {
  const { children, value, index, ...other } = props
  return (
    <div
      role="tabpanel"
      hidden={value !== index}
      id={`mobile-brigades-tabpanel-${index}`}
      aria-labelledby={`mobile-brigades-tab-${index}`}
      {...other}
    >
      {value === index && <Box sx={{ pt: 3 }}>{children}</Box>}
    </div>
  )
}

const MobileBrigadesPage = () => {
  const navigate = useNavigate()
  const location = useLocation()
  const queryClient = useQueryClient()
  
  // Используем location.state для получения данных о создании визита (если есть)
  const createVisitState = location.state as {
    createVisit?: boolean
    patientId?: string
    courseId?: string
    brigadeId?: string
    address?: string
    latitude?: number
    longitude?: number
  } | null
  const [tabValue, setTabValue] = useState(0)
  const [formOpen, setFormOpen] = useState(false)
  const [routeDialogOpen, setRouteDialogOpen] = useState(false)
  const [selectedBrigadeId, setSelectedBrigadeId] = useState<string | null>(null)
  const [routeDate, setRouteDate] = useState<string>(new Date().toISOString().split('T')[0])
  const [optimizedRoute, setOptimizedRoute] = useState<OptimizedRouteDto | null>(null)
  const [editingBrigade, setEditingBrigade] = useState<MobileBrigadeDto | null>(null)

  // Фильтры для выездов
  const [visitsBrigadeFilter, setVisitsBrigadeFilter] = useState<string>('')
  const [visitsDateFrom, setVisitsDateFrom] = useState<string>(
    new Date(new Date().getFullYear(), new Date().getMonth(), 1).toISOString().split('T')[0]
  )
  const [visitsDateTo, setVisitsDateTo] = useState<string>(new Date().toISOString().split('T')[0])

  // Фильтры для статистики
  const [statsDateFrom, setStatsDateFrom] = useState<string>(
    new Date(new Date().getFullYear(), new Date().getMonth(), 1).toISOString().split('T')[0]
  )
  const [statsDateTo, setStatsDateTo] = useState<string>(new Date().toISOString().split('T')[0])

  const { data: brigades, isLoading, error } = useQuery({
    queryKey: ['mobile-brigades'],
    queryFn: () => mobileBrigadesService.getAll(),
  })

  const { data: staff = [] } = useQuery({
    queryKey: ['staff'],
    queryFn: () => staffService.getAll(undefined, true),
    enabled: formOpen,
  })

  // Выезды
  const { data: visitsData, isLoading: visitsLoading, error: visitsError } = useQuery({
    queryKey: ['mobile-visits', visitsBrigadeFilter, visitsDateFrom, visitsDateTo],
    queryFn: () =>
      mobileVisitsService.getAll({
        brigadeId: visitsBrigadeFilter || undefined,
        dateFrom: visitsDateFrom || undefined,
        dateTo: visitsDateTo || undefined,
      }),
    retry: false,
  })

  // Обеспечиваем, что visits всегда массив
  const visits = Array.isArray(visitsData) ? visitsData : (visitsData?.data && Array.isArray(visitsData.data) ? visitsData.data : [])

  // Статистика выездов
  const { data: visitsStats, isLoading: statsLoading, error: statsError } = useQuery({
    queryKey: ['mobile-rehab-statistics', 'visits', statsDateFrom, statsDateTo],
    queryFn: () =>
      mobileRehabStatisticsService.getVisitsStatistics({
        dateFrom: statsDateFrom || undefined,
        dateTo: statsDateTo || undefined,
      }),
    retry: false,
  })

  // Статистика эффективности
  const { data: efficiencyStats = [], isLoading: efficiencyLoading, error: efficiencyError } = useQuery({
    queryKey: ['mobile-rehab-statistics', 'efficiency', statsDateFrom, statsDateTo],
    queryFn: () =>
      mobileRehabStatisticsService.getBrigadesEfficiency({
        dateFrom: statsDateFrom || undefined,
        dateTo: statsDateTo || undefined,
      }),
    retry: false,
  })

  // Статистика затрат
  const { data: costsStats, isLoading: costsLoading, error: costsError } = useQuery({
    queryKey: ['mobile-rehab-statistics', 'costs', statsDateFrom, statsDateTo],
    queryFn: () =>
      mobileRehabStatisticsService.getCostsStatistics({
        dateFrom: statsDateFrom || undefined,
        dateTo: statsDateTo || undefined,
      }),
    retry: false,
  })

  const [snackbar, setSnackbar] = useState<{ open: boolean; message: string; severity: 'success' | 'error' | 'warning' | 'info' }>({
    open: false,
    message: '',
    severity: 'info',
  })

  const handleCreate = () => {
    setEditingBrigade(null)
    setFormOpen(true)
  }

  const handleOptimizeRoute = async (brigadeId: string) => {
    setSelectedBrigadeId(brigadeId)
    try {
      const route = await mobileBrigadesService.optimizeRoute(brigadeId, new Date(routeDate))
      setOptimizedRoute(route)
      setRouteDialogOpen(true)
    } catch (err: any) {
      const message = err.message || 'Ошибка при оптимизации маршрута'
      setSnackbar({ open: true, message, severity: 'error' })
      console.error('Ошибка оптимизации маршрута:', err)
    }
  }

  const handleFormSuccess = () => {
    queryClient.invalidateQueries({ queryKey: ['mobile-brigades'] })
  }

  if (isLoading) {
    return <LoadingSpinner />
  }

  if (error) {
    return (
      <Alert severity="error">
        Ошибка загрузки данных: {error instanceof Error ? error.message : 'Неизвестная ошибка'}
      </Alert>
    )
  }

  const activeBrigades = brigades?.filter((b) => b.isActive).length || 0
  const totalAppointments = brigades?.reduce((sum, b) => sum + b.todayAppointments, 0) || 0

  return (
    <Box>
      <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', mb: 3 }}>
        <Typography variant="h4">Мобильные бригады</Typography>
        <Button variant="contained" startIcon={<AddIcon />} onClick={handleCreate}>
          Создать бригаду
        </Button>
      </Box>

      {/* Статистика */}
      <Grid container spacing={3} sx={{ mb: 3 }}>
        <Grid item xs={12} sm={4}>
          <Card>
            <CardContent>
              <Typography variant="h6" color="text.secondary">
                Всего бригад
              </Typography>
              <Typography variant="h4">{brigades?.length || 0}</Typography>
            </CardContent>
          </Card>
        </Grid>
        <Grid item xs={12} sm={4}>
          <Card>
            <CardContent>
              <Typography variant="h6" color="text.secondary">
                Активных
              </Typography>
              <Typography variant="h4" color="success.main">
                {activeBrigades}
              </Typography>
            </CardContent>
          </Card>
        </Grid>
        <Grid item xs={12} sm={4}>
          <Card>
            <CardContent>
              <Typography variant="h6" color="text.secondary">
                Назначений сегодня
              </Typography>
              <Typography variant="h4" color="primary.main">
                {totalAppointments}
              </Typography>
            </CardContent>
          </Card>
        </Grid>
      </Grid>

      {/* Табы */}
      <Paper sx={{ mb: 3 }}>
        <Tabs value={tabValue} onChange={(_, v) => setTabValue(v)}>
          <Tab icon={<DirectionsCarIcon />} iconPosition="start" label="Бригады" />
          <Tab icon={<EventIcon />} iconPosition="start" label="Мобильные пациенты" />
          <Tab icon={<EventIcon />} iconPosition="start" label="Выезды" />
          <Tab icon={<RouteIcon />} iconPosition="start" label="Оптимизация маршрутов" />
          <Tab icon={<BarChartIcon />} iconPosition="start" label="Статистика" />
        </Tabs>
      </Paper>

      {/* Таб: Бригады */}
      <TabPanel value={tabValue} index={0}>
        {brigades && brigades.length > 0 ? (
          <TableContainer component={Paper}>
            <Table>
              <TableHead>
                <TableRow>
                  <TableCell>Название</TableCell>
                  <TableCell>Руководитель</TableCell>
                  <TableCell>Транспорт</TableCell>
                  <TableCell>Назначений сегодня</TableCell>
                  <TableCell>Предстоящих</TableCell>
                  <TableCell>Статус</TableCell>
                  <TableCell>Действия</TableCell>
                </TableRow>
              </TableHead>
              <TableBody>
                {brigades.map((brigade) => (
                  <TableRow key={brigade.id} hover>
                    <TableCell>
                      <Box sx={{ display: 'flex', alignItems: 'center', gap: 1 }}>
                        <DirectionsCarIcon color="action" />
                        {brigade.name}
                      </Box>
                    </TableCell>
                    <TableCell>{brigade.leaderName}</TableCell>
                    <TableCell>{brigade.vehicleNumber || '-'}</TableCell>
                    <TableCell>
                      <Chip
                        label={brigade.todayAppointments}
                        color={brigade.todayAppointments > 0 ? 'primary' : 'default'}
                        size="small"
                      />
                    </TableCell>
                    <TableCell>{brigade.upcomingAppointments}</TableCell>
                    <TableCell>
                      <Chip
                        label={brigade.isActive ? 'Активна' : 'Неактивна'}
                        color={brigade.isActive ? 'success' : 'default'}
                        size="small"
                      />
                    </TableCell>
                    <TableCell>
                      <Box sx={{ display: 'flex', gap: 1 }}>
                        <IconButton
                          size="small"
                          onClick={() => navigate(`/mobile-brigades/${brigade.id}`)}
                          title="Просмотр"
                        >
                          <VisibilityIcon fontSize="small" />
                        </IconButton>
                        <IconButton
                          size="small"
                          onClick={() => {
                            setEditingBrigade(brigade)
                            setFormOpen(true)
                          }}
                          title="Редактировать"
                        >
                          <EditIcon fontSize="small" />
                        </IconButton>
                        <IconButton
                          size="small"
                          onClick={() => handleOptimizeRoute(brigade.id)}
                          title="Оптимизировать маршрут"
                          disabled={brigade.todayAppointments === 0}
                        >
                          <RouteIcon fontSize="small" />
                        </IconButton>
                      </Box>
                    </TableCell>
                  </TableRow>
                ))}
              </TableBody>
            </Table>
          </TableContainer>
        ) : (
          <Alert severity="info">Мобильные бригады не найдены. Создайте первую бригаду.</Alert>
        )}
      </TabPanel>

      {/* Таб: Мобильные пациенты */}
      <TabPanel value={tabValue} index={1}>
        <MobilePatientsList
          onSelectPatient={(patient) => {
            // При выборе пациента открываем диалог создания визита
            if (patient.assignedBrigadeId) {
              navigate('/mobile-brigades', {
                state: {
                  createVisit: true,
                  patientId: patient.patientId,
                  courseId: patient.courseId,
                  brigadeId: patient.assignedBrigadeId,
                  address: patient.patientAddress,
                  latitude: patient.patientAddressLatitude,
                  longitude: patient.patientAddressLongitude,
                },
              })
              // Переключаемся на таб выездов
              setTabValue(2)
            }
          }}
        />
      </TabPanel>

      {/* Таб: Выезды */}
      <TabPanel value={tabValue} index={2}>
        <Paper sx={{ p: 2, mb: 2 }}>
          <Grid container spacing={2} alignItems="center">
            <Grid item xs={12} sm={4}>
              <FormControl fullWidth>
                <InputLabel>Бригада</InputLabel>
                <Select
                  value={visitsBrigadeFilter}
                  onChange={(e) => setVisitsBrigadeFilter(e.target.value)}
                  label="Бригада"
                >
                  <MenuItem value="">Все</MenuItem>
                  {brigades?.map((b) => (
                    <MenuItem key={b.id} value={b.id}>
                      {b.name}
                    </MenuItem>
                  ))}
                </Select>
              </FormControl>
            </Grid>
            <Grid item xs={12} sm={4}>
              <TextField
                fullWidth
                label="Дата начала"
                type="date"
                value={visitsDateFrom}
                onChange={(e) => setVisitsDateFrom(e.target.value)}
                InputLabelProps={{ shrink: true }}
              />
            </Grid>
            <Grid item xs={12} sm={4}>
              <TextField
                fullWidth
                label="Дата окончания"
                type="date"
                value={visitsDateTo}
                onChange={(e) => setVisitsDateTo(e.target.value)}
                InputLabelProps={{ shrink: true }}
              />
            </Grid>
          </Grid>
        </Paper>

        {visitsLoading ? (
          <LoadingSpinner />
        ) : visitsError ? (
          <Alert severity="error">
            Ошибка загрузки выездов: {visitsError instanceof Error ? visitsError.message : 'Неизвестная ошибка'}
          </Alert>
        ) : visits.length === 0 ? (
          <Alert severity="info">
            Выезды не найдены. {visitsError ? 'Возможно, требуется применить миграцию базы данных.' : 'Создайте первый выезд.'}
          </Alert>
        ) : (
          <TableContainer component={Paper}>
            <Table>
              <TableHead>
                <TableRow>
                  <TableCell>Пациент</TableCell>
                  <TableCell>Бригада</TableCell>
                  <TableCell>Адрес</TableCell>
                  <TableCell>Дата/Время</TableCell>
                  <TableCell>Статус</TableCell>
                  <TableCell>Действия</TableCell>
                </TableRow>
              </TableHead>
              <TableBody>
                {Array.isArray(visits) ? visits.map((visit) => (
                  <TableRow key={visit.id} hover>
                    <TableCell>{visit.patientName}</TableCell>
                    <TableCell>{visit.mobileBrigadeName}</TableCell>
                    <TableCell>{visit.address}</TableCell>
                    <TableCell>
                      {new Date(visit.scheduledDateTime).toLocaleString('ru-RU')}
                    </TableCell>
                    <TableCell>
                      <Chip
                        label={visit.status}
                        color={
                          visit.status === 'Completed'
                            ? 'success'
                            : visit.status === 'Cancelled'
                              ? 'error'
                              : 'default'
                        }
                        size="small"
                      />
                    </TableCell>
                    <TableCell>
                      <IconButton
                        size="small"
                        onClick={() => navigate(`/mobile-visits/${visit.id}`)}
                        title="Просмотр"
                      >
                        <VisibilityIcon fontSize="small" />
                      </IconButton>
                    </TableCell>
                  </TableRow>
                )) : (
                  <TableRow>
                    <TableCell colSpan={6} align="center">
                      <Typography variant="body2" color="text.secondary">
                        Нет данных для отображения
                      </Typography>
                    </TableCell>
                  </TableRow>
                )}
              </TableBody>
            </Table>
          </TableContainer>
        )}
      </TabPanel>

      {/* Таб: Оптимизация маршрутов */}
      <TabPanel value={tabValue} index={3}>
        <Paper sx={{ p: 2, mb: 2 }}>
          <Grid container spacing={2} alignItems="center">
            <Grid item xs={12} sm={4}>
              <FormControl fullWidth>
                <InputLabel>Бригада</InputLabel>
                <Select
                  value={selectedBrigadeId || ''}
                  onChange={(e) => setSelectedBrigadeId(e.target.value || null)}
                  label="Бригада"
                >
                  <MenuItem value="">Выберите бригаду</MenuItem>
                  {brigades?.map((b) => (
                    <MenuItem key={b.id} value={b.id}>
                      {b.name}
                    </MenuItem>
                  ))}
                </Select>
              </FormControl>
            </Grid>
            <Grid item xs={12} sm={4}>
              <TextField
                fullWidth
                label="Дата маршрута"
                type="date"
                value={routeDate}
                onChange={(e) => setRouteDate(e.target.value)}
                InputLabelProps={{ shrink: true }}
              />
            </Grid>
            <Grid item xs={12} sm={4}>
              <Button
                variant="contained"
                startIcon={<RouteIcon />}
                onClick={() => {
                  if (selectedBrigadeId) {
                    handleOptimizeRoute(selectedBrigadeId)
                  }
                }}
                disabled={!selectedBrigadeId}
                fullWidth
              >
                Оптимизировать маршрут
              </Button>
            </Grid>
          </Grid>
        </Paper>

        <Alert severity="info">
          Выберите бригаду и дату для оптимизации маршрута. Система автоматически рассчитает оптимальный порядок
          визитов.
        </Alert>
      </TabPanel>

      {/* Таб: Статистика */}
      <TabPanel value={tabValue} index={4}>
        <Paper sx={{ p: 2, mb: 2 }}>
          <Grid container spacing={2} alignItems="center">
            <Grid item xs={12} sm={6}>
              <TextField
                fullWidth
                label="Дата начала"
                type="date"
                value={statsDateFrom}
                onChange={(e) => setStatsDateFrom(e.target.value)}
                InputLabelProps={{ shrink: true }}
              />
            </Grid>
            <Grid item xs={12} sm={6}>
              <TextField
                fullWidth
                label="Дата окончания"
                type="date"
                value={statsDateTo}
                onChange={(e) => setStatsDateTo(e.target.value)}
                InputLabelProps={{ shrink: true }}
              />
            </Grid>
          </Grid>
        </Paper>

        {statsLoading || efficiencyLoading || costsLoading ? (
          <LoadingSpinner />
        ) : (
          <>
            {visitsStats ? (
              <Grid container spacing={3} sx={{ mb: 3 }}>
                <Grid item xs={12} md={3}>
                  <Card>
                    <CardContent>
                      <Typography variant="h6" color="text.secondary">
                        Всего выездов
                      </Typography>
                      <Typography variant="h4">{visitsStats.totalVisits}</Typography>
                    </CardContent>
                  </Card>
                </Grid>
                <Grid item xs={12} md={3}>
                  <Card>
                    <CardContent>
                      <Typography variant="h6" color="text.secondary">
                        Завершено
                      </Typography>
                      <Typography variant="h4" color="success.main">
                        {visitsStats.completedVisits}
                      </Typography>
                    </CardContent>
                  </Card>
                </Grid>
                <Grid item xs={12} md={3}>
                  <Card>
                    <CardContent>
                      <Typography variant="h6" color="text.secondary">
                        Процент выполнения
                      </Typography>
                      <Typography variant="h4" color="primary.main">
                        {visitsStats.completionRate.toFixed(1)}%
                      </Typography>
                    </CardContent>
                  </Card>
                </Grid>
                <Grid item xs={12} md={3}>
                  <Card>
                    <CardContent>
                      <Typography variant="h6" color="text.secondary">
                        Общее расстояние
                      </Typography>
                      <Typography variant="h4">{visitsStats.totalDistanceKm.toFixed(1)} км</Typography>
                    </CardContent>
                  </Card>
                </Grid>
              </Grid>
            ) : (
              <Alert severity="warning">
                Статистика недоступна. Возможно, требуется применить миграцию базы данных для создания таблиц
                мобильной реабилитации.
              </Alert>
            )}

            {efficiencyStats && efficiencyStats.length > 0 && (
              <Paper sx={{ p: 2, mb: 2 }}>
                <Typography variant="h6" sx={{ mb: 2 }}>
                  Эффективность бригад
                </Typography>
                <TableContainer>
                  <Table size="small">
                    <TableHead>
                      <TableRow>
                        <TableCell>Бригада</TableCell>
                        <TableCell align="right">Визитов</TableCell>
                        <TableCell align="right">Расстояние (км)</TableCell>
                        <TableCell align="right">Время (мин)</TableCell>
                        <TableCell align="right">Визитов/день</TableCell>
                        <TableCell align="right">Оценка</TableCell>
                      </TableRow>
                    </TableHead>
                    <TableBody>
                      {efficiencyStats.map((stat) => (
                        <TableRow key={stat.brigadeId}>
                          <TableCell>{stat.brigadeName}</TableCell>
                          <TableCell align="right">{stat.totalVisits}</TableCell>
                          <TableCell align="right">{stat.totalDistance.toFixed(1)}</TableCell>
                          <TableCell align="right">{stat.totalDuration}</TableCell>
                          <TableCell align="right">{stat.averageVisitsPerDay.toFixed(1)}</TableCell>
                          <TableCell align="right">
                            <Chip
                              label={(stat.efficiencyScore * 100).toFixed(0) + '%'}
                              color={stat.efficiencyScore > 0.7 ? 'success' : stat.efficiencyScore > 0.4 ? 'warning' : 'default'}
                              size="small"
                            />
                          </TableCell>
                        </TableRow>
                      ))}
                    </TableBody>
                  </Table>
                </TableContainer>
              </Paper>
            )}

            {costsStats && (
              <Paper sx={{ p: 2 }}>
                <Typography variant="h6" sx={{ mb: 2 }}>
                  Статистика затрат
                </Typography>
                <Grid container spacing={2}>
                  <Grid item xs={12} md={3}>
                    <Card>
                      <CardContent>
                        <Typography variant="body2" color="text.secondary">
                          Затраты на топливо
                        </Typography>
                        <Typography variant="h6">{costsStats.fuelCost.toFixed(2)} ₽</Typography>
                      </CardContent>
                    </Card>
                  </Grid>
                  <Grid item xs={12} md={3}>
                    <Card>
                      <CardContent>
                        <Typography variant="body2" color="text.secondary">
                          Затраты на персонал
                        </Typography>
                        <Typography variant="h6">{costsStats.personnelCost.toFixed(2)} ₽</Typography>
                      </CardContent>
                    </Card>
                  </Grid>
                  <Grid item xs={12} md={3}>
                    <Card>
                      <CardContent>
                        <Typography variant="body2" color="text.secondary">
                          Общая стоимость
                        </Typography>
                        <Typography variant="h6" color="primary.main">
                          {costsStats.totalCost.toFixed(2)} ₽
                        </Typography>
                      </CardContent>
                    </Card>
                  </Grid>
                  <Grid item xs={12} md={3}>
                    <Card>
                      <CardContent>
                        <Typography variant="body2" color="text.secondary">
                          Стоимость на визит
                        </Typography>
                        <Typography variant="h6">{costsStats.costPerVisit.toFixed(2)} ₽</Typography>
                      </CardContent>
                    </Card>
                  </Grid>
                </Grid>
              </Paper>
            )}
          </>
        )}
      </TabPanel>

      {/* Форма создания/редактирования */}
      <MobileBrigadeForm
        open={formOpen}
        onClose={() => {
          setFormOpen(false)
          setEditingBrigade(null)
        }}
        onSuccess={handleFormSuccess}
        brigade={editingBrigade}
        staff={staff}
      />

      {/* Диалог оптимизации маршрута */}
      <Dialog open={routeDialogOpen} onClose={() => setRouteDialogOpen(false)} maxWidth="md" fullWidth>
        <DialogTitle>
          Оптимизированный маршрут
          {optimizedRoute && ` (${new Date(optimizedRoute.date).toLocaleDateString('ru-RU')})`}
        </DialogTitle>
        <DialogContent>
          {optimizedRoute && (
            <Box>
              <Grid container spacing={2} sx={{ mb: 2 }}>
                <Grid item xs={6}>
                  <Typography variant="body2" color="text.secondary">
                    Всего назначений
                  </Typography>
                  <Typography variant="h6">{optimizedRoute.totalAppointments}</Typography>
                  {optimizedRoute.totalDistanceKm > 0 && (
                    <Typography variant="body2" color="text.secondary">
                      Общее расстояние: {optimizedRoute.totalDistanceKm.toFixed(1)} км
                    </Typography>
                  )}
                </Grid>
                <Grid item xs={6}>
                  <Typography variant="body2" color="text.secondary">
                    Оценочное время в пути
                  </Typography>
                  <Typography variant="h6">
                    {Math.floor(optimizedRoute.estimatedTotalTravelTimeMinutes / 60)} ч{' '}
                    {optimizedRoute.estimatedTotalTravelTimeMinutes % 60} мин
                  </Typography>
                </Grid>
              </Grid>
              <Divider sx={{ my: 2 }} />
              <List>
                {optimizedRoute.route.map((point, index) => (
                  <React.Fragment key={`${point.id}-${point.type}-${index}`}>
                    <ListItem>
                      <Box sx={{ display: 'flex', alignItems: 'start', width: '100%' }}>
                        <Box
                          sx={{
                            minWidth: 40,
                            height: 40,
                            borderRadius: '50%',
                            bgcolor: point.type === 'Visit' ? 'success.main' : 'primary.main',
                            color: 'white',
                            display: 'flex',
                            alignItems: 'center',
                            justifyContent: 'center',
                            mr: 2,
                            mt: 0.5,
                          }}
                        >
                          {point.order}
                        </Box>
                        <Box sx={{ flexGrow: 1 }}>
                          <ListItemText
                            primary={
                              <Box sx={{ display: 'flex', alignItems: 'center', gap: 1 }}>
                                <Typography variant="subtitle1">{point.patientName}</Typography>
                                <Chip
                                  label={point.type === 'Visit' ? 'Выезд' : 'Назначение'}
                                  size="small"
                                  color={point.type === 'Visit' ? 'success' : 'primary'}
                                  sx={{ height: 20, fontSize: '0.7rem' }}
                                />
                              </Box>
                            }
                            secondary={
                              <>
                                <Typography variant="body2" component="span">
                                  {point.address || 'Адрес не указан'}
                                </Typography>
                                <br />
                                <Typography variant="caption" color="text.secondary">
                                  {new Date(point.scheduledTime).toLocaleString('ru-RU', {
                                    day: '2-digit',
                                    month: '2-digit',
                                    year: 'numeric',
                                    hour: '2-digit',
                                    minute: '2-digit',
                                  })}
                                </Typography>
                                {(point.estimatedTravelTimeMinutes > 0 || point.distanceKm > 0) && (
                                  <>
                                    <br />
                                    <Box sx={{ display: 'flex', gap: 1, mt: 0.5 }}>
                                      {point.estimatedTravelTimeMinutes > 0 && (
                                        <Typography variant="caption" color="warning.main">
                                          Время в пути: ~{point.estimatedTravelTimeMinutes} мин
                                        </Typography>
                                      )}
                                      {point.distanceKm > 0 && (
                                        <Typography variant="caption" color="text.secondary">
                                          • Расстояние: {point.distanceKm.toFixed(1)} км
                                        </Typography>
                                      )}
                                    </Box>
                                  </>
                                )}
                              </>
                            }
                          />
                        </Box>
                      </Box>
                    </ListItem>
                    {index < optimizedRoute.route.length - 1 && <Divider />}
                  </React.Fragment>
                ))}
              </List>
            </Box>
          )}
        </DialogContent>
        <DialogActions>
          <TextField
            type="date"
            label="Дата маршрута"
            value={routeDate}
            onChange={(e) => setRouteDate(e.target.value)}
            size="small"
            sx={{ mr: 'auto' }}
            InputLabelProps={{ shrink: true }}
          />
          <Button onClick={() => setRouteDialogOpen(false)}>Закрыть</Button>
          {selectedBrigadeId && (
            <Button
              variant="contained"
              onClick={() => {
                if (selectedBrigadeId) {
                  handleOptimizeRoute(selectedBrigadeId)
                }
              }}
            >
              Пересчитать
            </Button>
          )}
        </DialogActions>
      </Dialog>

      {/* Snackbar для уведомлений */}
      <Snackbar
        open={snackbar.open}
        autoHideDuration={6000}
        onClose={() => setSnackbar({ ...snackbar, open: false })}
        anchorOrigin={{ vertical: 'bottom', horizontal: 'right' }}
      >
        <MuiAlert
          onClose={() => setSnackbar({ ...snackbar, open: false })}
          severity={snackbar.severity}
          sx={{ width: '100%' }}
        >
          {snackbar.message}
        </MuiAlert>
      </Snackbar>
    </Box>
  )
}

interface MobileBrigadeFormProps {
  open: boolean
  onClose: () => void
  onSuccess: () => void
  brigade: MobileBrigadeDto | null
  staff: any[]
}

const MobileBrigadeForm = ({ open, onClose, onSuccess, brigade, staff }: MobileBrigadeFormProps) => {
  const [formData, setFormData] = useState({
    name: '',
    leaderId: '',
    vehicleNumber: '',
    teamMembersJson: '',
  })
  const [loading, setLoading] = useState(false)
  const [error, setError] = useState<string | null>(null)

  React.useEffect(() => {
    if (open) {
      if (brigade) {
        setFormData({
          name: brigade.name,
          leaderId: brigade.leaderId,
          vehicleNumber: brigade.vehicleNumber || '',
          teamMembersJson: brigade.teamMembersJson || '',
        })
      } else {
        setFormData({
          name: '',
          leaderId: '',
          vehicleNumber: '',
          teamMembersJson: '',
        })
      }
      setError(null)
    }
  }, [open, brigade])

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault()
    setLoading(true)
    setError(null)

    try {
      if (brigade) {
        await mobileBrigadesService.update(brigade.id, formData)
      } else {
        await mobileBrigadesService.create(formData)
      }
      onSuccess()
      onClose()
    } catch (err: any) {
      setError(err.response?.data?.message || err.message || 'Ошибка при сохранении')
    } finally {
      setLoading(false)
    }
  }

  return (
    <Dialog open={open} onClose={onClose} maxWidth="sm" fullWidth>
      <form onSubmit={handleSubmit}>
        <DialogTitle>{brigade ? 'Редактировать бригаду' : 'Создать бригаду'}</DialogTitle>
        <DialogContent dividers>
          {error && (
            <Alert severity="error" sx={{ mb: 2 }}>
              {error}
            </Alert>
          )}

          <Grid container spacing={2} sx={{ mt: 1 }}>
            <Grid item xs={12}>
              <TextField
                fullWidth
                required
                label="Название бригады"
                value={formData.name}
                onChange={(e) => setFormData((prev) => ({ ...prev, name: e.target.value }))}
              />
            </Grid>
            <Grid item xs={12}>
              <Autocomplete
                options={staff}
                getOptionLabel={(option) => `${option.fullName} - ${option.position}`}
                value={staff.find((s) => s.id === formData.leaderId) || null}
                onChange={(_, value) =>
                  setFormData((prev) => ({ ...prev, leaderId: value?.id || '' }))
                }
                renderInput={(params) => (
                  <TextField {...params} required label="Руководитель бригады" />
                )}
              />
            </Grid>
            <Grid item xs={12}>
              <TextField
                fullWidth
                label="Номер транспорта"
                value={formData.vehicleNumber}
                onChange={(e) => setFormData((prev) => ({ ...prev, vehicleNumber: e.target.value }))}
              />
            </Grid>
            <Grid item xs={12}>
              <TextField
                fullWidth
                label="Состав бригады (JSON)"
                multiline
                rows={3}
                value={formData.teamMembersJson}
                onChange={(e) => setFormData((prev) => ({ ...prev, teamMembersJson: e.target.value }))}
                helperText="Формат: [{'name': 'Имя', 'role': 'Роль'}, ...]"
              />
            </Grid>
          </Grid>
        </DialogContent>
        <DialogActions>
          <Button onClick={onClose} disabled={loading}>
            Отмена
          </Button>
          <Button type="submit" variant="contained" disabled={loading}>
            {loading ? 'Сохранение...' : 'Сохранить'}
          </Button>
        </DialogActions>
      </form>
    </Dialog>
  )
}

export default MobileBrigadesPage
