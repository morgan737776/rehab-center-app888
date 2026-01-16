import React, { useState, useMemo } from 'react'
import {
  Box,
  Typography,
  Button,
  Grid,
  Card,
  CardContent,
  Dialog,
  DialogTitle,
  DialogContent,
  DialogActions,
  TextField,
  Stack,
  Chip,
  Table,
  TableBody,
  TableCell,
  TableContainer,
  TableHead,
  TableRow,
  Paper,
  Checkbox,
  FormControlLabel,
  Radio,
  RadioGroup,
  FormControl,
  FormLabel,
  Alert,
  Tabs,
  Tab,
  IconButton,
  Menu,
  MenuItem,
  LinearProgress,
  Select,
  InputLabel,
  Tooltip,
  Divider,
  Autocomplete,
  Badge,
  Switch,
} from '@mui/material'
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query'
import {
  qualityControlService,
  QualityDashboard,
  QualityIndicator,
  QualityIncident,
  QualityIndicatorSummary,
  IncidentAnalytics,
  CreateIndicatorDto,
  CreateIncidentDto,
  UpdateIncidentStatusDto,
  UpdateIndicatorDto,
  QualityIndicatorCategory,
  IncidentType,
  IncidentSeverity,
  IncidentStatus,
} from '@/services/qualityControl.service'
import { api } from '@/services/api'
import { format, subDays, startOfMonth, endOfMonth } from 'date-fns'
import { ru } from 'date-fns/locale'
import {
  Checklist as ChecklistIcon,
  Assignment as AssignmentIcon,
  CheckCircle as CheckCircleIcon,
  PlayArrow as PlayArrowIcon,
  History as HistoryIcon,
  Dashboard as DashboardIcon,
  TrendingUp as TrendingUpIcon,
  Warning as WarningIcon,
  Assessment as AssessmentIcon,
  Settings as SettingsIcon,
  Add as AddIcon,
  Edit as EditIcon,
  Delete as DeleteIcon,
  MoreVert as MoreVertIcon,
  BarChart as BarChartIcon,
  Timeline as TimelineIcon,
  FilterList as FilterListIcon,
  Download as DownloadIcon,
  Refresh as RefreshIcon,
} from '@mui/icons-material'
import { LineChart, Line, BarChart, Bar, PieChart, Pie, Cell, XAxis, YAxis, CartesianGrid, Tooltip as RechartsTooltip, Legend, ResponsiveContainer } from 'recharts'

const COLORS = ['#0088FE', '#00C49F', '#FFBB28', '#FF8042', '#8884d8']

const QualityControlPage = () => {
  const queryClient = useQueryClient()
  const [tabValue, setTabValue] = useState(0)
  const [dateRange, setDateRange] = useState({ start: startOfMonth(new Date()), end: endOfMonth(new Date()) })
  
  // Dialogs
  const [indicatorDialogOpen, setIndicatorDialogOpen] = useState(false)
  const [incidentDialogOpen, setIncidentDialogOpen] = useState(false)
  const [incidentDetailDialogOpen, setIncidentDetailDialogOpen] = useState(false)
  const [checklistDialogOpen, setChecklistDialogOpen] = useState(false)
  const [auditDialogOpen, setAuditDialogOpen] = useState(false)

  // Selected items
  const [selectedIndicator, setSelectedIndicator] = useState<QualityIndicator | null>(null)
  const [selectedIncident, setSelectedIncident] = useState<QualityIncident | null>(null)
  const [selectedChecklist, setSelectedChecklist] = useState<any>(null)

  // Filters
  const [indicatorCategoryFilter, setIndicatorCategoryFilter] = useState<string>('')
  const [incidentTypeFilter, setIncidentTypeFilter] = useState<string>('')
  const [incidentStatusFilter, setIncidentStatusFilter] = useState<string>('')

  // Dashboard data
  const { data: dashboard, isLoading: dashboardLoading } = useQuery<QualityDashboard>({
    queryKey: ['quality-dashboard', dateRange.start, dateRange.end],
    queryFn: () =>
      qualityControlService.getDashboard(
        format(dateRange.start, 'yyyy-MM-dd'),
        format(dateRange.end, 'yyyy-MM-dd')
      ),
  })

  // Indicators
  const { data: indicators = [], isLoading: indicatorsLoading } = useQuery<QualityIndicator[]>({
    queryKey: ['quality-indicators', indicatorCategoryFilter],
    queryFn: () => qualityControlService.getIndicators(indicatorCategoryFilter || undefined),
  })

  // Incidents
  const { data: incidentsData, isLoading: incidentsLoading } = useQuery({
    queryKey: ['quality-incidents', incidentTypeFilter, incidentStatusFilter],
    queryFn: () =>
      qualityControlService.getIncidents({
        type: incidentTypeFilter || undefined,
        status: incidentStatusFilter || undefined,
        page: 1,
        pageSize: 50,
      }),
  })

  // Incident analytics
  const { data: incidentAnalytics } = useQuery<IncidentAnalytics>({
    queryKey: ['incident-analytics', dateRange.start, dateRange.end],
    queryFn: () =>
      qualityControlService.getIncidentAnalytics(
        format(dateRange.start, 'yyyy-MM-dd'),
        format(dateRange.end, 'yyyy-MM-dd')
      ),
  })

  // Checklists (existing)
  const { data: checklists = [] } = useQuery({
    queryKey: ['quality-checklists'],
    queryFn: async () => {
      const response = await api.get('/quality-control/checklists')
      return response.data
    },
  })

  // Mutations
  const createIndicatorMutation = useMutation({
    mutationFn: (dto: CreateIndicatorDto) => qualityControlService.createIndicator(dto),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['quality-indicators'] })
      queryClient.invalidateQueries({ queryKey: ['quality-dashboard'] })
      setIndicatorDialogOpen(false)
      setSelectedIndicator(null)
    },
  })

  const updateIndicatorMutation = useMutation({
    mutationFn: ({ id, dto }: { id: string; dto: UpdateIndicatorDto }) =>
      qualityControlService.updateIndicator(id, dto),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['quality-indicators'] })
      queryClient.invalidateQueries({ queryKey: ['quality-dashboard'] })
      setIndicatorDialogOpen(false)
      setSelectedIndicator(null)
    },
  })

  const deleteIndicatorMutation = useMutation({
    mutationFn: (id: string) => qualityControlService.deleteIndicator(id),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['quality-indicators'] })
      queryClient.invalidateQueries({ queryKey: ['quality-dashboard'] })
    },
  })

  const createIncidentMutation = useMutation({
    mutationFn: (dto: CreateIncidentDto) => qualityControlService.createIncident(dto),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['quality-incidents'] })
      queryClient.invalidateQueries({ queryKey: ['incident-analytics'] })
      setIncidentDialogOpen(false)
    },
  })

  const updateIncidentStatusMutation = useMutation({
    mutationFn: ({ id, dto }: { id: string; dto: UpdateIncidentStatusDto }) =>
      qualityControlService.updateIncidentStatus(id, dto),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['quality-incidents'] })
      queryClient.invalidateQueries({ queryKey: ['incident-analytics'] })
      if (selectedIncident) {
        queryClient.invalidateQueries({ queryKey: ['quality-incident', selectedIncident.id] })
      }
    },
  })

  const calculateIndicatorMutation = useMutation({
    mutationFn: ({ id }: { id: string }) =>
      qualityControlService.calculateIndicator(id, {
        periodStart: format(dateRange.start, 'yyyy-MM-dd'),
        periodEnd: format(dateRange.end, 'yyyy-MM-dd'),
      }),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['quality-indicators'] })
      queryClient.invalidateQueries({ queryKey: ['quality-dashboard'] })
    },
  })

  // Computed values
  const indicatorsOnTarget = useMemo(() => {
    return indicators.filter((i) => i.latestValue?.status === 'OnTarget').length
  }, [indicators])

  const indicatorsBelowTarget = useMemo(() => {
    return indicators.filter((i) => i.latestValue?.status === 'BelowTarget').length
  }, [indicators])

  const filteredIncidents = useMemo(() => {
    return incidentsData?.data || []
  }, [incidentsData])

  if (dashboardLoading) {
    return (
      <Box sx={{ p: 3 }}>
        <LinearProgress />
      </Box>
    )
  }

  return (
    <Box sx={{ p: 3 }}>
      {/* Header */}
      <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', mb: 3 }}>
        <Typography variant="h4">Контроль качества</Typography>
        <Stack direction="row" spacing={2}>
          <Button
            variant="outlined"
            startIcon={<RefreshIcon />}
            onClick={() => {
              queryClient.invalidateQueries({ queryKey: ['quality-dashboard'] })
              queryClient.invalidateQueries({ queryKey: ['quality-indicators'] })
              queryClient.invalidateQueries({ queryKey: ['quality-incidents'] })
            }}
          >
            Обновить
          </Button>
          <Button
            variant="contained"
            startIcon={<AddIcon />}
            onClick={() => setIncidentDialogOpen(true)}
          >
            Создать инцидент
          </Button>
        </Stack>
      </Box>

      {/* Tabs */}
      <Paper sx={{ mb: 3 }}>
        <Tabs value={tabValue} onChange={(_, v) => setTabValue(v)}>
          <Tab icon={<DashboardIcon />} label="Дашборд" />
          <Tab icon={<AssessmentIcon />} label="Показатели качества" />
          <Tab icon={<WarningIcon />} label="Инциденты" />
          <Tab icon={<ChecklistIcon />} label="Чек-листы" />
          <Tab icon={<CheckCircleIcon />} label="Завершенные" />
          <Tab icon={<AssignmentIcon />} label="Аудиты" />
          <Tab icon={<SettingsIcon />} label="Настройки" />
        </Tabs>
      </Paper>

      {/* Dashboard Tab */}
      {tabValue === 0 && dashboard && (
        <Grid container spacing={3}>
          {/* KPI Cards */}
          <Grid item xs={12} md={3}>
            <Card>
              <CardContent>
                <Typography color="textSecondary" gutterBottom>
                  Всего показателей
                </Typography>
                <Typography variant="h4">{dashboard.totalIndicators}</Typography>
                <Chip
                  label={`${dashboard.indicatorsOnTarget} на цели`}
                  color="success"
                  size="small"
                  sx={{ mt: 1 }}
                />
              </CardContent>
            </Card>
          </Grid>

          <Grid item xs={12} md={3}>
            <Card>
              <CardContent>
                <Typography color="textSecondary" gutterBottom>
                  Показатели на цели
                </Typography>
                <Typography variant="h4">{dashboard.indicatorsOnTarget}</Typography>
                <Typography variant="body2" color="textSecondary">
                  {dashboard.totalIndicators > 0
                    ? Math.round((dashboard.indicatorsOnTarget / dashboard.totalIndicators) * 100)
                    : 0}
                  %
                </Typography>
              </CardContent>
            </Card>
          </Grid>

          <Grid item xs={12} md={3}>
            <Card>
              <CardContent>
                <Typography color="textSecondary" gutterBottom>
                  Показатели ниже цели
                </Typography>
                <Typography variant="h4" color="error">
                  {dashboard.indicatorsBelowTarget}
                </Typography>
              </CardContent>
            </Card>
          </Grid>

          <Grid item xs={12} md={3}>
            <Card>
              <CardContent>
                <Typography color="textSecondary" gutterBottom>
                  Открытые инциденты
                </Typography>
                <Typography variant="h4">
                  {dashboard.recentIncidents.filter((i) => i.status === 'New' || i.status === 'InProgress').length}
                </Typography>
              </CardContent>
            </Card>
          </Grid>

          {/* Top Indicators */}
          <Grid item xs={12} md={6}>
            <Card>
              <CardContent>
                <Typography variant="h6" gutterBottom>
                  Топ показатели качества
                </Typography>
                <TableContainer>
                  <Table size="small">
                    <TableHead>
                      <TableRow>
                        <TableCell>Показатель</TableCell>
                        <TableCell align="right">Текущее</TableCell>
                        <TableCell align="right">Цель</TableCell>
                        <TableCell align="center">Статус</TableCell>
                      </TableRow>
                    </TableHead>
                    <TableBody>
                      {dashboard.topIndicators.slice(0, 5).map((indicator) => (
                        <TableRow key={indicator.id}>
                          <TableCell>{indicator.name}</TableCell>
                          <TableCell align="right">{indicator.currentValue?.toFixed(2) || '-'}</TableCell>
                          <TableCell align="right">{indicator.targetValue?.toFixed(2) || '-'}</TableCell>
                          <TableCell align="center">
                            <Chip
                              label={indicator.status === 'OnTarget' ? 'На цели' : 'Ниже цели'}
                              color={indicator.status === 'OnTarget' ? 'success' : 'error'}
                              size="small"
                            />
                          </TableCell>
                        </TableRow>
                      ))}
                    </TableBody>
                  </Table>
                </TableContainer>
              </CardContent>
            </Card>
          </Grid>

          {/* Recent Incidents */}
          <Grid item xs={12} md={6}>
            <Card>
              <CardContent>
                <Typography variant="h6" gutterBottom>
                  Последние инциденты
                </Typography>
                <Stack spacing={1}>
                  {dashboard.recentIncidents.slice(0, 5).map((incident) => (
                    <Box
                      key={incident.id}
                      sx={{
                        p: 1,
                        border: 1,
                        borderColor: 'divider',
                        borderRadius: 1,
                        cursor: 'pointer',
                        '&:hover': { bgcolor: 'action.hover' },
                      }}
                      onClick={() => {
                        qualityControlService.getIncident(incident.id).then((inc) => {
                          setSelectedIncident(inc)
                          setIncidentDetailDialogOpen(true)
                        })
                      }}
                    >
                      <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'start' }}>
                        <Box>
                          <Typography variant="subtitle2">{incident.title}</Typography>
                          <Typography variant="caption" color="textSecondary">
                            {incident.incidentNumber}
                          </Typography>
                        </Box>
                        <Chip
                          label={incident.severity}
                          color={
                            incident.severity === 'Critical'
                              ? 'error'
                              : incident.severity === 'High'
                              ? 'warning'
                              : 'default'
                          }
                          size="small"
                        />
                      </Box>
                    </Box>
                  ))}
                </Stack>
              </CardContent>
            </Card>
          </Grid>

          {/* Incident Analytics Chart */}
          {incidentAnalytics && (
            <Grid item xs={12} md={6}>
              <Card>
                <CardContent>
                  <Typography variant="h6" gutterBottom>
                    Инциденты по категориям
                  </Typography>
                  <ResponsiveContainer width="100%" height={300}>
                    <BarChart data={incidentAnalytics.byCategory}>
                      <CartesianGrid strokeDasharray="3 3" />
                      <XAxis dataKey="category" />
                      <YAxis />
                      <RechartsTooltip />
                      <Legend />
                      <Bar dataKey="count" fill="#8884d8" name="Всего" />
                      <Bar dataKey="criticalCount" fill="#ff4444" name="Критичные" />
                    </BarChart>
                  </ResponsiveContainer>
                </CardContent>
              </Card>
            </Grid>
          )}

          {/* Satisfaction */}
          {dashboard.satisfaction && (
            <Grid item xs={12} md={6}>
              <Card>
                <CardContent>
                  <Typography variant="h6" gutterBottom>
                    Удовлетворенность пациентов
                  </Typography>
                  <Typography variant="h3" color="primary">
                    {dashboard.satisfaction.averageScore?.toFixed(1) || 'Н/Д'}
                  </Typography>
                  <Typography variant="body2" color="textSecondary">
                    На основе {dashboard.satisfaction.totalResponses} ответов
                  </Typography>
                </CardContent>
              </Card>
            </Grid>
          )}
        </Grid>
      )}

      {/* Indicators Tab */}
      {tabValue === 1 && (
        <Box>
          <Stack direction="row" spacing={2} sx={{ mb: 3 }}>
            <Button
              variant="contained"
              startIcon={<AddIcon />}
              onClick={() => {
                setSelectedIndicator(null)
                setIndicatorDialogOpen(true)
              }}
            >
              Создать показатель
            </Button>
            <Select
              value={indicatorCategoryFilter}
              onChange={(e) => setIndicatorCategoryFilter(e.target.value)}
              displayEmpty
              sx={{ minWidth: 200 }}
            >
              <MenuItem value="">Все категории</MenuItem>
              <MenuItem value="Клинический">Клинический</MenuItem>
              <MenuItem value="Процессный">Процессный</MenuItem>
              <MenuItem value="Результативный">Результативный</MenuItem>
              <MenuItem value="Удовлетворенность">Удовлетворенность</MenuItem>
            </Select>
          </Stack>

          <Grid container spacing={3}>
            {indicatorsLoading ? (
            <Grid item xs={12}>
                <LinearProgress />
            </Grid>
            ) : indicators.length === 0 ? (
            <Grid item xs={12}>
                <Alert severity="info">Показатели качества не найдены</Alert>
            </Grid>
          ) : (
              indicators.map((indicator) => (
                <Grid item xs={12} md={6} lg={4} key={indicator.id}>
                <Card>
                  <CardContent>
                    <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'start', mb: 2 }}>
                      <Box>
                          <Typography variant="h6">{indicator.name}</Typography>
                          <Typography variant="caption" color="textSecondary">
                            {indicator.code} • {indicator.category}
                        </Typography>
                      </Box>
                        <Stack direction="row" spacing={0.5}>
                          <IconButton
                            size="small"
                            onClick={() => {
                              setSelectedIndicator(indicator)
                              setIndicatorDialogOpen(true)
                            }}
                          >
                            <EditIcon fontSize="small" />
                          </IconButton>
                          <IconButton
                            size="small"
                            onClick={() => {
                              if (window.confirm(`Удалить показатель "${indicator.name}"?`)) {
                                deleteIndicatorMutation.mutate(indicator.id)
                              }
                            }}
                            color="error"
                            disabled={deleteIndicatorMutation.isPending}
                          >
                            <DeleteIcon fontSize="small" />
                          </IconButton>
                        </Stack>
                    </Box>

                      {indicator.description && (
                      <Typography variant="body2" sx={{ mb: 2 }}>
                          {indicator.description}
                      </Typography>
                    )}

                      <Box sx={{ mb: 2 }}>
                        <Box sx={{ display: 'flex', justifyContent: 'space-between', mb: 1 }}>
                          <Typography variant="body2">Текущее значение:</Typography>
                          <Typography variant="body2" fontWeight="bold">
                            {indicator.latestValue?.value?.toFixed(2) || 'Н/Д'} {indicator.measurementUnit}
                    </Typography>
                        </Box>
                        {indicator.targetValue && (
                          <Box sx={{ display: 'flex', justifyContent: 'space-between', mb: 1 }}>
                            <Typography variant="body2">Целевое значение:</Typography>
                            <Typography variant="body2">{indicator.targetValue} {indicator.measurementUnit}</Typography>
                          </Box>
                        )}
                        {indicator.latestValue && (
                          <LinearProgress
                            variant="determinate"
                            value={
                              indicator.targetValue
                                ? Math.min((indicator.latestValue.value / indicator.targetValue) * 100, 100)
                                : 0
                            }
                            color={indicator.latestValue.status === 'OnTarget' ? 'success' : 'error'}
                            sx={{ mt: 1 }}
                          />
                        )}
                      </Box>

                      <Stack direction="row" spacing={1}>
                        <Chip
                          label={indicator.latestValue?.status === 'OnTarget' ? 'На цели' : 'Ниже цели'}
                          color={indicator.latestValue?.status === 'OnTarget' ? 'success' : 'error'}
                          size="small"
                        />
                        {indicator.isAutoCalculated && (
                          <Chip label="Авто" size="small" variant="outlined" />
                        )}
                      </Stack>

                      <Stack direction="row" spacing={1} sx={{ mt: 2 }}>
                    <Button
                          size="small"
                      startIcon={<PlayArrowIcon />}
                          onClick={() => calculateIndicatorMutation.mutate({ id: indicator.id })}
                          disabled={calculateIndicatorMutation.isPending}
                    >
                          Рассчитать
                    </Button>
                        <Button
                          size="small"
                          startIcon={<TimelineIcon />}
                          onClick={() => {
                            // Navigate to trend view
                            setTabValue(0)
                          }}
                        >
                          Тренд
                        </Button>
                      </Stack>
                  </CardContent>
                </Card>
              </Grid>
            ))
          )}
        </Grid>
        </Box>
      )}

      {/* Incidents Tab */}
      {tabValue === 2 && (
        <Box>
          <Stack direction="row" spacing={2} sx={{ mb: 3 }}>
            <Button variant="contained" startIcon={<AddIcon />} onClick={() => setIncidentDialogOpen(true)}>
              Создать инцидент
            </Button>
            <Select
              value={incidentTypeFilter}
              onChange={(e) => setIncidentTypeFilter(e.target.value)}
              displayEmpty
              sx={{ minWidth: 200 }}
            >
              <MenuItem value="">Все типы</MenuItem>
              <MenuItem value="Жалоба">Жалоба</MenuItem>
              <MenuItem value="Несоответствие">Несоответствие</MenuItem>
              <MenuItem value="Инцидент безопасности">Инцидент безопасности</MenuItem>
              <MenuItem value="Ошибка в лечении">Ошибка в лечении</MenuItem>
              <MenuItem value="Нарушение протокола">Нарушение протокола</MenuItem>
            </Select>
            <Select
              value={incidentStatusFilter}
              onChange={(e) => setIncidentStatusFilter(e.target.value)}
              displayEmpty
              sx={{ minWidth: 200 }}
            >
              <MenuItem value="">Все статусы</MenuItem>
              <MenuItem value="New">Новый</MenuItem>
              <MenuItem value="InProgress">В работе</MenuItem>
              <MenuItem value="Resolved">Решен</MenuItem>
              <MenuItem value="Closed">Закрыт</MenuItem>
            </Select>
          </Stack>

        <TableContainer component={Paper}>
          <Table>
            <TableHead>
              <TableRow>
                  <TableCell>Номер</TableCell>
                  <TableCell>Название</TableCell>
                  <TableCell>Тип</TableCell>
                  <TableCell>Критичность</TableCell>
                  <TableCell>Статус</TableCell>
                <TableCell>Дата</TableCell>
                <TableCell>Действия</TableCell>
              </TableRow>
            </TableHead>
            <TableBody>
                {incidentsLoading ? (
                <TableRow>
                    <TableCell colSpan={7}>
                      <LinearProgress />
                    </TableCell>
                  </TableRow>
                ) : filteredIncidents.length === 0 ? (
                  <TableRow>
                    <TableCell colSpan={7} align="center">
                      <Alert severity="info">Инциденты не найдены</Alert>
                  </TableCell>
                </TableRow>
              ) : (
                  filteredIncidents.map((incident) => (
                    <TableRow
                      key={incident.id}
                      hover
                      sx={{ cursor: 'pointer' }}
                      onClick={() => {
                        qualityControlService.getIncident(incident.id).then((inc) => {
                          setSelectedIncident(inc)
                          setIncidentDetailDialogOpen(true)
                        })
                      }}
                    >
                      <TableCell>{incident.incidentNumber}</TableCell>
                      <TableCell>{incident.title}</TableCell>
                      <TableCell>{incident.type}</TableCell>
                    <TableCell>
                        <Chip
                          label={incident.severity}
                          color={
                            incident.severity === 'Critical'
                              ? 'error'
                              : incident.severity === 'High'
                              ? 'warning'
                              : 'default'
                          }
                          size="small"
                        />
                    </TableCell>
                    <TableCell>
                      <Chip
                          label={
                            incident.status === 'New'
                              ? 'Новый'
                              : incident.status === 'InProgress'
                              ? 'В работе'
                              : incident.status === 'Resolved'
                              ? 'Решен'
                              : incident.status === 'Closed'
                              ? 'Закрыт'
                              : incident.status
                          }
                        color={
                            incident.status === 'Closed' || incident.status === 'Resolved'
                            ? 'success'
                              : incident.status === 'New'
                              ? 'default'
                            : 'warning'
                        }
                        size="small"
                      />
                    </TableCell>
                      <TableCell>{format(new Date(incident.incidentDate), 'dd.MM.yyyy', { locale: ru })}</TableCell>
                      <TableCell onClick={(e) => e.stopPropagation()}>
                        <IconButton
                          size="small"
                          onClick={() => {
                            qualityControlService.getIncident(incident.id).then((inc) => {
                              setSelectedIncident(inc)
                              setIncidentDetailDialogOpen(true)
                            })
                          }}
                        >
                          <HistoryIcon fontSize="small" />
                        </IconButton>
                    </TableCell>
                  </TableRow>
                ))
              )}
            </TableBody>
          </Table>
        </TableContainer>
        </Box>
      )}

      {/* Checklists Tab */}
      {tabValue === 3 && (
        <Grid container spacing={3}>
          {checklists.length === 0 ? (
            <Grid item xs={12}>
              <Alert severity="info">Чек-листы не найдены</Alert>
            </Grid>
          ) : (
            checklists.map((checklist: any) => (
              <Grid item xs={12} md={6} key={checklist.id}>
                <Card>
                  <CardContent>
                    <Typography variant="h6">{checklist.name}</Typography>
                    <Typography variant="body2" color="text.secondary">
                      {checklist.category}
                    </Typography>
                    <Button
                      variant="contained"
                      startIcon={<PlayArrowIcon />}
                      onClick={() => {
                        setSelectedChecklist(checklist)
                        setChecklistDialogOpen(true)
                      }}
                      sx={{ mt: 2 }}
                      fullWidth
                    >
                      Начать заполнение
                    </Button>
                  </CardContent>
                </Card>
              </Grid>
            ))
          )}
        </Grid>
      )}

      {/* Completions Tab */}
      {tabValue === 4 && (
        <Box>
          <Typography variant="h6" gutterBottom>
            Завершенные чек-листы
          </Typography>
          <CompletionsList />
        </Box>
      )}

      {/* Audits Tab */}
      {tabValue === 5 && (
        <Box>
          <Stack direction="row" justifyContent="space-between" alignItems="center" sx={{ mb: 2 }}>
            <Typography variant="h6">Аудиты</Typography>
            <Button variant="contained" startIcon={<AddIcon />} onClick={() => setAuditDialogOpen(true)}>
              Создать аудит
            </Button>
          </Stack>
          <AuditsList />
        </Box>
      )}

      {/* Settings Tab */}
      {tabValue === 6 && (
        <Paper sx={{ p: 3 }}>
          <Typography variant="h6" gutterBottom>
            Настройки контроля качества
          </Typography>
          <Divider sx={{ my: 2 }} />

          <Grid container spacing={3}>
            <Grid item xs={12} md={6}>
              <Card>
                <CardContent>
                  <Typography variant="subtitle1" gutterBottom>
                    Период расчета показателей
                  </Typography>
                  <TextField
                    label="Дней по умолчанию"
                    type="number"
                    defaultValue={30}
                    fullWidth
                    sx={{ mt: 1 }}
                    helperText="Период для автоматического расчета показателей качества"
                  />
                </CardContent>
              </Card>
            </Grid>

            <Grid item xs={12} md={6}>
              <Card>
                <CardContent>
                  <Typography variant="subtitle1" gutterBottom>
                    Уведомления
                  </Typography>
                  <Stack spacing={1} sx={{ mt: 1 }}>
                    <FormControlLabel
                      control={<Switch defaultChecked />}
                      label="Уведомлять о новых инцидентах"
                    />
                    <FormControlLabel
                      control={<Switch defaultChecked />}
                      label="Уведомлять о показателях ниже цели"
                    />
                    <FormControlLabel
                      control={<Switch />}
                      label="Email-уведомления"
                    />
                  </Stack>
                </CardContent>
              </Card>
            </Grid>

            <Grid item xs={12} md={6}>
              <Card>
                <CardContent>
                  <Typography variant="subtitle1" gutterBottom>
                    Автоматический расчет
                  </Typography>
                  <Stack spacing={1} sx={{ mt: 1 }}>
                    <FormControlLabel
                      control={<Switch defaultChecked />}
                      label="Автоматически рассчитывать показатели"
                    />
                    <TextField
                      label="Расписание расчета"
                      defaultValue="0 0 * * *"
                      fullWidth
                      size="small"
                      helperText="Cron-выражение (например: 0 0 * * * для ежедневного расчета в полночь)"
                    />
                  </Stack>
                </CardContent>
              </Card>
            </Grid>

            <Grid item xs={12} md={6}>
              <Card>
                <CardContent>
                  <Typography variant="subtitle1" gutterBottom>
                    Пороговые значения
                  </Typography>
                  <Stack spacing={2} sx={{ mt: 1 }}>
                    <TextField
                      label="Предупреждение при % показателей ниже цели"
                      type="number"
                      defaultValue={20}
                      fullWidth
                      size="small"
                      InputProps={{ endAdornment: '%' }}
                    />
                    <TextField
                      label="Критическое значение при % показателей ниже цели"
                      type="number"
                      defaultValue={40}
                      fullWidth
                      size="small"
                      InputProps={{ endAdornment: '%' }}
                    />
                  </Stack>
                </CardContent>
              </Card>
            </Grid>

            <Grid item xs={12}>
              <Stack direction="row" spacing={2} justifyContent="flex-end">
                <Button variant="outlined" onClick={() => {}}>
                  Сбросить
                </Button>
                <Button variant="contained" onClick={() => {}}>
                  Сохранить настройки
                </Button>
              </Stack>
            </Grid>
          </Grid>
        </Paper>
      )}

      {/* Create/Edit Indicator Dialog */}
      <IndicatorDialog
        open={indicatorDialogOpen}
        onClose={() => {
          setIndicatorDialogOpen(false)
          setSelectedIndicator(null)
        }}
        indicator={selectedIndicator}
        onSubmit={(dto) => {
          if (selectedIndicator) {
            updateIndicatorMutation.mutate({ id: selectedIndicator.id, dto })
          } else {
            createIndicatorMutation.mutate(dto)
          }
        }}
        isLoading={createIndicatorMutation.isPending || updateIndicatorMutation.isPending}
      />

      {/* Create Incident Dialog */}
      <IncidentDialog
        open={incidentDialogOpen}
        onClose={() => setIncidentDialogOpen(false)}
        onSubmit={(dto) => createIncidentMutation.mutate(dto)}
        isLoading={createIncidentMutation.isPending}
      />

      {/* Incident Detail Dialog */}
      {selectedIncident && (
        <IncidentDetailDialog
          open={incidentDetailDialogOpen}
          onClose={() => {
            setIncidentDetailDialogOpen(false)
            setSelectedIncident(null)
          }}
          incident={selectedIncident}
          onUpdateStatus={(dto) =>
            updateIncidentStatusMutation.mutate({ id: selectedIncident.id, dto })
          }
          isLoading={updateIncidentStatusMutation.isPending}
        />
      )}

      {/* Checklist Completion Dialog (existing) */}
      <ChecklistCompletionDialog
        open={checklistDialogOpen}
        onClose={() => {
          setChecklistDialogOpen(false)
          setSelectedChecklist(null)
        }}
        checklist={selectedChecklist}
        onSubmit={async (dto: any) => {
          await api.post(`/quality-control/checklists/${dto.checklistId}/complete`, dto)
          queryClient.invalidateQueries({ queryKey: ['quality-checklists'] })
          queryClient.invalidateQueries({ queryKey: ['quality-completions'] })
        }}
        isLoading={false}
      />

      {/* Create Audit Dialog (existing) */}
      <CreateAuditDialog
        open={auditDialogOpen}
        onClose={() => setAuditDialogOpen(false)}
        onSubmit={async (dto: any) => {
          await api.post('/quality-control/audits', dto)
          queryClient.invalidateQueries({ queryKey: ['quality-audits'] })
        }}
        isLoading={false}
      />
    </Box>
  )
}

// Indicator Dialog Component
interface IndicatorDialogProps {
  open: boolean
  onClose: () => void
  indicator: QualityIndicator | null
  onSubmit: (dto: CreateIndicatorDto) => void
  isLoading: boolean
}

const IndicatorDialog: React.FC<IndicatorDialogProps> = ({ open, onClose, indicator, onSubmit, isLoading }) => {
  const [formData, setFormData] = useState<CreateIndicatorDto>({
    code: indicator?.code || '',
    name: indicator?.name || '',
    description: indicator?.description || '',
    category: indicator?.category || 'Клинический',
    measurementUnit: indicator?.measurementUnit || '%',
    dataSource: indicator?.dataSource || 'Appointments',
    targetValue: indicator?.targetValue,
    minimumAcceptable: indicator?.minimumAcceptable,
    maximumAcceptable: indicator?.maximumAcceptable,
    higherIsBetter: indicator?.higherIsBetter ?? true,
    isActive: indicator?.isActive ?? true,
    isAutoCalculated: indicator?.isAutoCalculated ?? false,
    evaluationPeriodDays: indicator?.evaluationPeriodDays || 30,
    regulatoryReference: indicator?.regulatoryReference,
  })

  React.useEffect(() => {
    if (indicator) {
      setFormData({
        code: indicator.code,
        name: indicator.name,
        description: indicator.description,
        category: indicator.category,
        measurementUnit: indicator.measurementUnit,
        dataSource: indicator.dataSource,
        targetValue: indicator.targetValue,
        minimumAcceptable: indicator.minimumAcceptable,
        maximumAcceptable: indicator.maximumAcceptable,
        higherIsBetter: indicator.higherIsBetter,
        isActive: indicator.isActive,
        isAutoCalculated: indicator.isAutoCalculated,
        evaluationPeriodDays: indicator.evaluationPeriodDays,
        regulatoryReference: indicator.regulatoryReference,
      })
    } else {
      setFormData({
        code: '',
        name: '',
        description: '',
        category: 'Клинический',
        measurementUnit: '%',
        dataSource: 'Appointments',
        higherIsBetter: true,
        isActive: true,
        isAutoCalculated: false,
        evaluationPeriodDays: 30,
      })
    }
  }, [indicator])

  const handleSubmit = () => {
    if (!formData.code || !formData.name || !formData.category) {
      return
    }
    onSubmit(formData)
  }

  return (
    <Dialog open={open} onClose={onClose} maxWidth="md" fullWidth>
      <DialogTitle>{indicator ? 'Редактировать показатель' : 'Создать показатель качества'}</DialogTitle>
      <DialogContent>
        <Stack spacing={2} sx={{ mt: 1 }}>
          <TextField
            label="Код"
            value={formData.code}
            onChange={(e) => setFormData({ ...formData, code: e.target.value })}
            required
            disabled={!!indicator}
          />
          <TextField
            label="Название"
            value={formData.name}
            onChange={(e) => setFormData({ ...formData, name: e.target.value })}
            required
            fullWidth
          />
          <TextField
            label="Описание"
            value={formData.description}
            onChange={(e) => setFormData({ ...formData, description: e.target.value })}
            multiline
            rows={2}
            fullWidth
          />
          <Select
            value={formData.category}
            onChange={(e) => setFormData({ ...formData, category: e.target.value })}
            label="Категория"
            fullWidth
          >
            <MenuItem value="Клинический">Клинический</MenuItem>
            <MenuItem value="Процессный">Процессный</MenuItem>
            <MenuItem value="Результативный">Результативный</MenuItem>
            <MenuItem value="Удовлетворенность">Удовлетворенность</MenuItem>
          </Select>
          <TextField
            label="Единица измерения"
            value={formData.measurementUnit}
            onChange={(e) => setFormData({ ...formData, measurementUnit: e.target.value })}
            fullWidth
          />
          <Select
            value={formData.dataSource}
            onChange={(e) => setFormData({ ...formData, dataSource: e.target.value })}
            label="Источник данных"
            fullWidth
          >
            <MenuItem value="Appointments">Назначения</MenuItem>
            <MenuItem value="Patients">Пациенты</MenuItem>
            <MenuItem value="Courses">Курсы реабилитации</MenuItem>
            <MenuItem value="Incidents">Инциденты</MenuItem>
            <MenuItem value="Satisfaction">Удовлетворенность</MenuItem>
          </Select>
          <TextField
            label="Целевое значение"
            type="number"
            value={formData.targetValue || ''}
            onChange={(e) => setFormData({ ...formData, targetValue: parseFloat(e.target.value) || undefined })}
            fullWidth
          />
          <FormControlLabel
            control={
              <Switch
                checked={formData.higherIsBetter}
                onChange={(e) => setFormData({ ...formData, higherIsBetter: e.target.checked })}
              />
            }
            label="Больше - лучше"
          />
          <FormControlLabel
            control={
              <Switch
                checked={formData.isAutoCalculated}
                onChange={(e) => setFormData({ ...formData, isAutoCalculated: e.target.checked })}
              />
            }
            label="Автоматический расчет"
          />
        </Stack>
      </DialogContent>
      <DialogActions>
        <Button onClick={onClose}>Отмена</Button>
        <Button variant="contained" onClick={handleSubmit} disabled={isLoading}>
          {isLoading ? 'Сохранение...' : indicator ? 'Сохранить' : 'Создать'}
        </Button>
      </DialogActions>
    </Dialog>
  )
}

// Incident Dialog Component
interface IncidentDialogProps {
  open: boolean
  onClose: () => void
  onSubmit: (dto: CreateIncidentDto) => void
  isLoading: boolean
}

const IncidentDialog: React.FC<IncidentDialogProps> = ({ open, onClose, onSubmit, isLoading }) => {
  const [formData, setFormData] = useState<CreateIncidentDto>({
    type: '',
    title: '',
    description: '',
    severity: 'Medium',
    category: '',
  })

  const handleSubmit = () => {
    if (!formData.type || !formData.title || !formData.description) {
      return
    }
    onSubmit(formData)
    setFormData({
      type: '',
      title: '',
      description: '',
      severity: 'Medium',
      category: '',
    })
  }

  return (
    <Dialog open={open} onClose={onClose} maxWidth="sm" fullWidth>
      <DialogTitle>Создать инцидент</DialogTitle>
      <DialogContent>
        <Stack spacing={2} sx={{ mt: 1 }}>
          <Select
            value={formData.type}
            onChange={(e) => setFormData({ ...formData, type: e.target.value })}
            label="Тип инцидента"
            fullWidth
            required
          >
            <MenuItem value="Жалоба">Жалоба</MenuItem>
            <MenuItem value="Несоответствие">Несоответствие</MenuItem>
            <MenuItem value="Инцидент безопасности">Инцидент безопасности</MenuItem>
            <MenuItem value="Ошибка в лечении">Ошибка в лечении</MenuItem>
            <MenuItem value="Нарушение протокола">Нарушение протокола</MenuItem>
          </Select>
          <TextField
            label="Название"
            value={formData.title}
            onChange={(e) => setFormData({ ...formData, title: e.target.value })}
            required
            fullWidth
          />
          <TextField
            label="Описание"
            value={formData.description}
            onChange={(e) => setFormData({ ...formData, description: e.target.value })}
            multiline
            rows={4}
            required
            fullWidth
          />
          <Select
            value={formData.severity}
            onChange={(e) => setFormData({ ...formData, severity: e.target.value })}
            label="Критичность"
            fullWidth
          >
            <MenuItem value="Low">Низкая</MenuItem>
            <MenuItem value="Medium">Средняя</MenuItem>
            <MenuItem value="High">Высокая</MenuItem>
            <MenuItem value="Critical">Критическая</MenuItem>
          </Select>
          <TextField
            label="Категория (необязательно)"
            value={formData.category}
            onChange={(e) => setFormData({ ...formData, category: e.target.value })}
            fullWidth
          />
        </Stack>
      </DialogContent>
      <DialogActions>
        <Button onClick={onClose}>Отмена</Button>
        <Button variant="contained" onClick={handleSubmit} disabled={isLoading}>
          {isLoading ? 'Создание...' : 'Создать'}
        </Button>
      </DialogActions>
    </Dialog>
  )
}

// Incident Detail Dialog Component
interface IncidentDetailDialogProps {
  open: boolean
  onClose: () => void
  incident: QualityIncident
  onUpdateStatus: (dto: UpdateIncidentStatusDto) => void
  isLoading: boolean
}

const IncidentDetailDialog: React.FC<IncidentDetailDialogProps> = ({
  open,
  onClose,
  incident,
  onUpdateStatus,
  isLoading,
}) => {
  const [status, setStatus] = useState(incident.status)
  const [resolution, setResolution] = useState(incident.resolution || '')
  const [comment, setComment] = useState('')

  React.useEffect(() => {
    setStatus(incident.status)
    setResolution(incident.resolution || '')
  }, [incident])

  const handleUpdateStatus = () => {
    onUpdateStatus({
      status,
      resolution: status === 'Resolved' || status === 'Closed' ? resolution : undefined,
      comment,
    })
    setComment('')
  }

  return (
    <Dialog open={open} onClose={onClose} maxWidth="md" fullWidth>
      <DialogTitle>
        <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
          <Box>
            <Typography variant="h6">{incident.title}</Typography>
            <Typography variant="caption" color="textSecondary">
              {incident.incidentNumber}
            </Typography>
          </Box>
          <Chip
            label={incident.severity}
            color={
              incident.severity === 'Critical'
                ? 'error'
                : incident.severity === 'High'
                ? 'warning'
                : 'default'
            }
          />
        </Box>
      </DialogTitle>
      <DialogContent>
        <Stack spacing={2} sx={{ mt: 1 }}>
          <Box>
            <Typography variant="subtitle2" gutterBottom>
              Описание
            </Typography>
            <Typography variant="body2">{incident.description}</Typography>
          </Box>

          <Box>
            <Typography variant="subtitle2" gutterBottom>
              Текущий статус
            </Typography>
            <Select value={status} onChange={(e) => setStatus(e.target.value)} fullWidth>
              <MenuItem value="New">Новый</MenuItem>
              <MenuItem value="InProgress">В работе</MenuItem>
              <MenuItem value="UnderReview">На рассмотрении</MenuItem>
              <MenuItem value="Resolved">Решен</MenuItem>
              <MenuItem value="Closed">Закрыт</MenuItem>
            </Select>
          </Box>

          {(status === 'Resolved' || status === 'Closed') && (
            <TextField
              label="Решение"
              value={resolution}
              onChange={(e) => setResolution(e.target.value)}
              multiline
              rows={3}
              fullWidth
            />
          )}

          <TextField
            label="Комментарий"
            value={comment}
            onChange={(e) => setComment(e.target.value)}
            multiline
            rows={2}
            fullWidth
            placeholder="Добавить комментарий к изменению статуса..."
          />

          <Divider sx={{ my: 2 }} />

          {/* Комментарии */}
          <Box>
            <Typography variant="subtitle2" gutterBottom>
              Комментарии ({incident.comments?.length || 0})
            </Typography>
            <TextField
              label="Добавить комментарий"
              value={comment}
              onChange={(e) => setComment(e.target.value)}
              multiline
              rows={2}
              fullWidth
              sx={{ mb: 2 }}
            />
            <Button
              variant="outlined"
              size="small"
              onClick={() => {
                if (comment.trim()) {
                  qualityControlService.addIncidentComment(incident.id, comment.trim(), true).then(() => {
                    setComment('')
                    queryClient.invalidateQueries({ queryKey: ['quality-incident', incident.id] })
                    qualityControlService.getIncident(incident.id).then((inc) => setSelectedIncident(inc as any))
                  })
                }
              }}
              disabled={!comment.trim()}
            >
              Добавить комментарий
            </Button>
            <Stack spacing={1} sx={{ mt: 2 }}>
              {incident.comments && incident.comments.length > 0 ? (
                incident.comments.map((c) => (
                  <Paper key={c.id} sx={{ p: 2, bgcolor: 'grey.50' }}>
                    <Typography variant="body2">{c.commentText}</Typography>
                    <Typography variant="caption" color="textSecondary">
                      {c.authorStaff?.name || 'Система'} • {format(new Date(c.createdAt), 'dd.MM.yyyy HH:mm', { locale: ru })}
                      {c.isInternal && <Chip label="Внутренний" size="small" sx={{ ml: 1 }} />}
                    </Typography>
                  </Paper>
                ))
              ) : (
                <Typography variant="body2" color="textSecondary">
                  Нет комментариев
                </Typography>
              )}
            </Stack>
          </Box>

          <Divider sx={{ my: 2 }} />

          {/* История изменений */}
          {incident.history && incident.history.length > 0 && (
            <Box>
              <Typography variant="subtitle2" gutterBottom>
                История изменений
              </Typography>
              <Stack spacing={1}>
                {incident.history.map((h) => (
                  <Paper key={h.id} sx={{ p: 1, bgcolor: 'grey.50' }}>
                    <Typography variant="body2">
                      {h.action === 'StatusChanged' && (
                        <>
                          Статус изменен: <strong>{h.oldValue}</strong> → <strong>{h.newValue}</strong>
                        </>
                      )}
                      {h.action !== 'StatusChanged' && h.action}
                    </Typography>
                    <Typography variant="caption" color="textSecondary">
                      {h.changedByStaff?.name || 'Система'} • {format(new Date(h.changedAt), 'dd.MM.yyyy HH:mm', { locale: ru })}
                    </Typography>
                  </Paper>
                ))}
              </Stack>
            </Box>
          )}
        </Stack>
      </DialogContent>
      <DialogActions>
        <Button onClick={onClose}>Закрыть</Button>
        <Button variant="contained" onClick={handleUpdateStatus} disabled={isLoading || status === incident.status}>
          {isLoading ? 'Сохранение...' : 'Обновить статус'}
        </Button>
      </DialogActions>
    </Dialog>
  )
}

// Existing components (ChecklistCompletionDialog, CreateAuditDialog) - keeping them as is
interface ChecklistCompletionDialogProps {
  open: boolean
  onClose: () => void
  checklist: any
  onSubmit: (dto: any) => void
  isLoading: boolean
}

const ChecklistCompletionDialog: React.FC<ChecklistCompletionDialogProps> = ({
  open,
  onClose,
  checklist,
  onSubmit,
  isLoading,
}) => {
  const [answers, setAnswers] = useState<Record<string, any>>({})
  const [notes, setNotes] = useState('')

  React.useEffect(() => {
    if (checklist) {
      setAnswers({})
      setNotes('')
    }
  }, [checklist])

  const handleSubmit = () => {
    if (checklist) {
      onSubmit({
        checklistId: checklist.id,
        items: Object.entries(answers).map(([itemId, value]) => ({
          itemId: itemId,
          checklistItemId: itemId,
          answer: typeof value === 'string' ? value : value === true ? 'Да' : value === false ? 'Нет' : String(value),
          score: typeof value === 'boolean' ? (value ? 1 : 0) : (typeof value === 'string' && value.trim() !== '' ? 1 : 0),
        })),
        notes,
      })
    }
  }

  if (!checklist) return null

  return (
    <Dialog open={open} onClose={onClose} maxWidth="md" fullWidth>
      <DialogTitle>
        <Box sx={{ display: 'flex', alignItems: 'center', gap: 1 }}>
          <ChecklistIcon />
          {checklist.name}
        </Box>
      </DialogTitle>
      <DialogContent>
        <Stack spacing={3} sx={{ mt: 1 }}>
          {checklist.items?.map((item: any) => (
            <Box key={item.id}>
              <Typography variant="subtitle2" gutterBottom>
                {item.question}
                {item.isRequired && <span style={{ color: 'red' }}> *</span>}
              </Typography>
              {item.itemType === 'Boolean' && (
                <FormControlLabel
                  control={
                    <Checkbox
                      checked={answers[item.id] === true}
                      onChange={(e) =>
                        setAnswers({ ...answers, [item.id]: e.target.checked })
                      }
                    />
                  }
                  label="Да"
                />
              )}
              {item.itemType === 'Text' && (
                <TextField
                  fullWidth
                  value={answers[item.id] || ''}
                  onChange={(e) => setAnswers({ ...answers, [item.id]: e.target.value })}
                  multiline
                  rows={2}
                />
              )}
            </Box>
          ))}
          <TextField
            fullWidth
            multiline
            rows={3}
            label="Примечания"
            value={notes}
            onChange={(e) => setNotes(e.target.value)}
          />
        </Stack>
      </DialogContent>
      <DialogActions>
        <Button onClick={onClose}>Отмена</Button>
        <Button
          variant="contained"
          onClick={handleSubmit}
          disabled={isLoading}
          startIcon={<CheckCircleIcon />}
        >
          {isLoading ? 'Сохранение...' : 'Завершить'}
        </Button>
      </DialogActions>
    </Dialog>
  )
}

interface CreateAuditDialogProps {
  open: boolean
  onClose: () => void
  onSubmit: (dto: any) => void
  isLoading: boolean
}

const CreateAuditDialog: React.FC<CreateAuditDialogProps> = ({ open, onClose, onSubmit, isLoading }) => {
  const [formData, setFormData] = useState({
    auditType: '',
    entityType: '',
    entityId: '',
    findings: '',
    result: 'Passed',
  })

  const handleSubmit = () => {
    onSubmit({
      ...formData,
      entityId: formData.entityId && formData.entityId.trim() !== '' ? formData.entityId : undefined,
    })
  }

  return (
    <Dialog open={open} onClose={onClose} maxWidth="sm" fullWidth>
      <DialogTitle>Создать аудит</DialogTitle>
      <DialogContent>
        <Stack spacing={2} sx={{ mt: 1 }}>
          <TextField
            fullWidth
            label="Тип аудита"
            value={formData.auditType}
            onChange={(e) => setFormData({ ...formData, auditType: e.target.value })}
          />
          <TextField
            fullWidth
            label="Тип объекта"
            value={formData.entityType}
            onChange={(e) => setFormData({ ...formData, entityType: e.target.value })}
          />
          <TextField
            fullWidth
            label="ID объекта"
            value={formData.entityId}
            onChange={(e) => setFormData({ ...formData, entityId: e.target.value })}
          />
          <TextField
            fullWidth
            multiline
            rows={3}
            label="Результаты проверки"
            value={formData.findings}
            onChange={(e) => setFormData({ ...formData, findings: e.target.value })}
          />
          <Select
            fullWidth
            label="Результат"
            value={formData.result}
            onChange={(e) => setFormData({ ...formData, result: e.target.value })}
          >
            <MenuItem value="Passed">Пройден</MenuItem>
            <MenuItem value="Failed">Не пройден</MenuItem>
          </Select>
        </Stack>
      </DialogContent>
      <DialogActions>
        <Button onClick={onClose}>Отмена</Button>
        <Button variant="contained" onClick={handleSubmit} disabled={isLoading}>
          {isLoading ? 'Создание...' : 'Создать'}
        </Button>
      </DialogActions>
    </Dialog>
  )
}

// Completions List Component
const CompletionsList: React.FC = () => {
  const [checklistFilter, setChecklistFilter] = useState<string>('')

  const { data: completions = [], isLoading } = useQuery({
    queryKey: ['quality-completions', checklistFilter],
    queryFn: async () => {
      const params: any = {}
      if (checklistFilter) params.checklistId = checklistFilter
      const response = await api.get('/quality-control/completions', { params })
      return response.data
    },
  })

  const { data: checklists = [] } = useQuery({
    queryKey: ['quality-checklists'],
    queryFn: async () => {
      const response = await api.get('/quality-control/checklists')
      return response.data
    },
  })

  if (isLoading) {
    return <LinearProgress />
  }

  return (
    <Box>
      <Stack direction="row" spacing={2} sx={{ mb: 2 }}>
        <Select
          value={checklistFilter}
          onChange={(e) => setChecklistFilter(e.target.value)}
          displayEmpty
          sx={{ minWidth: 250 }}
        >
          <MenuItem value="">Все чек-листы</MenuItem>
          {checklists.map((c: any) => (
            <MenuItem key={c.id} value={c.id}>
              {c.name}
            </MenuItem>
          ))}
        </Select>
      </Stack>

      <TableContainer component={Paper}>
        <Table>
          <TableHead>
            <TableRow>
              <TableCell>Чек-лист</TableCell>
              <TableCell>Категория</TableCell>
              <TableCell>Завершил</TableCell>
              <TableCell>Дата завершения</TableCell>
              <TableCell>Оценка</TableCell>
              <TableCell>Действия</TableCell>
            </TableRow>
          </TableHead>
          <TableBody>
            {completions.length === 0 ? (
              <TableRow>
                <TableCell colSpan={6} align="center">
                  <Alert severity="info">Завершенные чек-листы не найдены</Alert>
                </TableCell>
              </TableRow>
            ) : (
              completions.map((completion: any) => (
                <TableRow key={completion.id}>
                  <TableCell>{completion.checklistName}</TableCell>
                  <TableCell>{completion.category}</TableCell>
                  <TableCell>{completion.completedByName}</TableCell>
                  <TableCell>{format(new Date(completion.completedAt), 'dd.MM.yyyy HH:mm', { locale: ru })}</TableCell>
                  <TableCell>
                    <Chip
                      label={`${completion.score}/${completion.maxScore}`}
                      color={completion.score === completion.maxScore ? 'success' : 'default'}
                      size="small"
                    />
                  </TableCell>
                  <TableCell>
                    <IconButton
                      size="small"
                      onClick={() => {
                        api.get(`/quality-control/completions/${completion.id}`).then((res) => {
                          console.log('Completion details:', res.data)
                        })
                      }}
                    >
                      <HistoryIcon fontSize="small" />
                    </IconButton>
                  </TableCell>
                </TableRow>
              ))
            )}
          </TableBody>
        </Table>
      </TableContainer>
    </Box>
  )
}

// Audits List Component
const AuditsList: React.FC = () => {
  const [auditTypeFilter, setAuditTypeFilter] = useState<string>('')
  const [entityTypeFilter, setEntityTypeFilter] = useState<string>('')

  const { data: audits = [], isLoading } = useQuery({
    queryKey: ['quality-audits', auditTypeFilter, entityTypeFilter],
    queryFn: async () => {
      const params: any = {}
      if (auditTypeFilter) params.auditType = auditTypeFilter
      if (entityTypeFilter) params.entityType = entityTypeFilter
      const response = await api.get('/quality-control/audits', { params })
      return response.data
    },
  })

  if (isLoading) {
    return <LinearProgress />
  }

  return (
    <Box>
      <Stack direction="row" spacing={2} sx={{ mb: 2 }}>
        <Select
          value={auditTypeFilter}
          onChange={(e) => setAuditTypeFilter(e.target.value)}
          displayEmpty
          sx={{ minWidth: 200 }}
        >
          <MenuItem value="">Все типы аудитов</MenuItem>
          <MenuItem value="Internal">Внутренний</MenuItem>
          <MenuItem value="External">Внешний</MenuItem>
          <MenuItem value="Compliance">Соответствие</MenuItem>
        </Select>
        <Select
          value={entityTypeFilter}
          onChange={(e) => setEntityTypeFilter(e.target.value)}
          displayEmpty
          sx={{ minWidth: 200 }}
        >
          <MenuItem value="">Все типы объектов</MenuItem>
          <MenuItem value="Patient">Пациент</MenuItem>
          <MenuItem value="Appointment">Назначение</MenuItem>
          <MenuItem value="Course">Курс реабилитации</MenuItem>
        </Select>
      </Stack>

      <TableContainer component={Paper}>
        <Table>
          <TableHead>
            <TableRow>
              <TableCell>Тип аудита</TableCell>
              <TableCell>Объект</TableCell>
              <TableCell>Провел</TableCell>
              <TableCell>Дата</TableCell>
              <TableCell>Результат</TableCell>
              <TableCell>Действия</TableCell>
            </TableRow>
          </TableHead>
          <TableBody>
            {audits.length === 0 ? (
              <TableRow>
                <TableCell colSpan={6} align="center">
                  <Alert severity="info">Аудиты не найдены</Alert>
                </TableCell>
              </TableRow>
            ) : (
              audits.map((audit: any) => (
                <TableRow key={audit.id}>
                  <TableCell>{audit.auditType}</TableCell>
                  <TableCell>
                    {audit.entityType} {audit.entityId ? `#${audit.entityId}` : ''}
                  </TableCell>
                  <TableCell>{audit.auditedBy}</TableCell>
                  <TableCell>{format(new Date(audit.auditDate), 'dd.MM.yyyy', { locale: ru })}</TableCell>
                  <TableCell>
                    <Chip
                      label={audit.result}
                      color={audit.result === 'Passed' ? 'success' : 'error'}
                      size="small"
                    />
                  </TableCell>
                  <TableCell>
                    <IconButton
                      size="small"
                      onClick={() => {
                        api.get(`/quality-control/audits/${audit.id}`).then((res) => {
                          console.log('Audit details:', res.data)
                        })
                      }}
                    >
                      <HistoryIcon fontSize="small" />
                    </IconButton>
                  </TableCell>
                </TableRow>
              ))
            )}
          </TableBody>
        </Table>
      </TableContainer>
    </Box>
  )
}

export default QualityControlPage
