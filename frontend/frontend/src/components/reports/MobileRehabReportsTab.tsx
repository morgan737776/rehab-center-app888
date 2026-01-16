import React from 'react'
import {
  Box,
  Typography,
  Grid,
  Card,
  CardContent,
  Table,
  TableBody,
  TableCell,
  TableContainer,
  TableHead,
  TableRow,
  Paper,
  Chip,
  LinearProgress,
  Alert,
} from '@mui/material'
import { useQuery } from '@tanstack/react-query'
import { reportsService } from '@/services/reports.service'
import { mobileRehabStatisticsService } from '@/services/mobileRehabStatistics.service'
import { LoadingSpinner } from '@/components/common/LoadingSpinner'
import {
  BarChart,
  Bar,
  XAxis,
  YAxis,
  CartesianGrid,
  Tooltip,
  Legend,
  ResponsiveContainer,
  LineChart,
  Line,
  PieChart,
  Pie,
  Cell,
} from 'recharts'
import LocalHospitalIcon from '@mui/icons-material/LocalHospital'
import DirectionsCarIcon from '@mui/icons-material/DirectionsCar'
import CheckCircleIcon from '@mui/icons-material/CheckCircle'
import AccessTimeIcon from '@mui/icons-material/AccessTime'

interface MobileRehabReportsTabProps {
  startDate: string
  endDate: string
}

const COLORS = ['#0088FE', '#00C49F', '#FFBB28', '#FF8042', '#8884d8']

export const MobileRehabReportsTab = ({ startDate, endDate }: MobileRehabReportsTabProps) => {
  const { data: visitsStats, isLoading: isLoadingVisits } = useQuery({
    queryKey: ['mobile-rehab-visits-statistics', startDate, endDate],
    queryFn: () =>
      mobileRehabStatisticsService.getVisitsStatistics({
        dateFrom: startDate,
        dateTo: endDate,
      }),
  })

  const { data: brigadesEfficiency, isLoading: isLoadingEfficiency } = useQuery({
    queryKey: ['mobile-rehab-brigades-efficiency', startDate, endDate],
    queryFn: () =>
      mobileRehabStatisticsService.getBrigadesEfficiency({
        dateFrom: startDate,
        dateTo: endDate,
      }),
  })

  const { data: costsStats, isLoading: isLoadingCosts } = useQuery({
    queryKey: ['mobile-rehab-costs-statistics', startDate, endDate],
    queryFn: () =>
      mobileRehabStatisticsService.getCostsStatistics({
        dateFrom: startDate,
        dateTo: endDate,
      }),
  })

  if (isLoadingVisits || isLoadingEfficiency || isLoadingCosts) {
    return <LoadingSpinner />
  }

  if (!visitsStats || !brigadesEfficiency || !costsStats) {
    return (
      <Box>
        <Alert severity="info">Нет данных для отображения</Alert>
      </Box>
    )
  }

  // Подготовка данных для графиков
  const visitsByDay = visitsStats?.visitsByDay || []
  const visitsByBrigade = visitsStats?.statisticsByBrigade || []
  const efficiencyData = (Array.isArray(brigadesEfficiency) ? brigadesEfficiency : []) || []

  const totalVisits = visitsStats?.totalVisits || 0
  const completedVisits = visitsStats?.completedVisits || 0
  const completionRate = totalVisits > 0 ? (completedVisits / totalVisits) * 100 : 0
  const safeCompletionRate = isNaN(completionRate) || !isFinite(completionRate) ? 0 : Math.max(0, Math.min(100, completionRate))

  return (
    <Box>
      <Typography variant="h5" gutterBottom sx={{ mb: 3 }}>
        Отчет по мобильной реабилитации
      </Typography>

      {/* Ключевые показатели */}
      <Grid container spacing={3} sx={{ mb: 4 }}>
        <Grid item xs={12} sm={6} md={3}>
          <Card>
            <CardContent>
              <Box sx={{ display: 'flex', alignItems: 'center', mb: 1 }}>
                <LocalHospitalIcon sx={{ mr: 1, color: 'primary.main' }} />
                <Typography variant="body2" color="text.secondary">
                  Всего выездов
                </Typography>
              </Box>
              <Typography variant="h4">{totalVisits}</Typography>
              <Typography variant="caption" color="text.secondary">
                За период
              </Typography>
            </CardContent>
          </Card>
        </Grid>

        <Grid item xs={12} sm={6} md={3}>
          <Card>
            <CardContent>
              <Box sx={{ display: 'flex', alignItems: 'center', mb: 1 }}>
                <CheckCircleIcon sx={{ mr: 1, color: 'success.main' }} />
                <Typography variant="body2" color="text.secondary">
                  Завершено
                </Typography>
              </Box>
              <Typography variant="h4">{completedVisits}</Typography>
              <Box sx={{ mt: 1 }}>
                <LinearProgress
                  variant="determinate"
                  value={safeCompletionRate}
                  color="success"
                  sx={{ height: 8, borderRadius: 4 }}
                />
                <Typography variant="caption" color="text.secondary" sx={{ mt: 0.5 }}>
                  {safeCompletionRate.toFixed(1)}%
                </Typography>
              </Box>
            </CardContent>
          </Card>
        </Grid>

        <Grid item xs={12} sm={6} md={3}>
          <Card>
            <CardContent>
              <Box sx={{ display: 'flex', alignItems: 'center', mb: 1 }}>
                <DirectionsCarIcon sx={{ mr: 1, color: 'info.main' }} />
                <Typography variant="body2" color="text.secondary">
                  Всего пройдено
                </Typography>
              </Box>
              <Typography variant="h4">
                {costsStats?.totalDistanceKm?.toFixed(1) || '0'}
              </Typography>
              <Typography variant="caption" color="text.secondary">
                км
              </Typography>
            </CardContent>
          </Card>
        </Grid>

        <Grid item xs={12} sm={6} md={3}>
          <Card>
            <CardContent>
              <Box sx={{ display: 'flex', alignItems: 'center', mb: 1 }}>
                <AccessTimeIcon sx={{ mr: 1, color: 'warning.main' }} />
                <Typography variant="body2" color="text.secondary">
                  Среднее время выезда
                </Typography>
              </Box>
              <Typography variant="h4">
                {visitsStats?.averageDurationMinutes ? Math.round(visitsStats.averageDurationMinutes) : 0}
              </Typography>
              <Typography variant="caption" color="text.secondary">
                минут
              </Typography>
            </CardContent>
          </Card>
        </Grid>
      </Grid>

      {/* Графики */}
      <Grid container spacing={3} sx={{ mb: 3 }}>
        <Grid item xs={12} md={8}>
          <Paper sx={{ p: 2 }}>
            <Typography variant="h6" gutterBottom>
              Выезды по дням
            </Typography>
            <ResponsiveContainer width="100%" height={300}>
              <LineChart data={visitsByDay}>
                <CartesianGrid strokeDasharray="3 3" />
                <XAxis dataKey="date" />
                <YAxis />
                <Tooltip />
                <Legend />
                <Line
                  type="monotone"
                  dataKey="count"
                  stroke="#8884d8"
                  name="Количество выездов"
                  strokeWidth={2}
                />
              </LineChart>
            </ResponsiveContainer>
          </Paper>
        </Grid>

        <Grid item xs={12} md={4}>
          <Paper sx={{ p: 2 }}>
            <Typography variant="h6" gutterBottom>
              Выезды по статусам
            </Typography>
            <ResponsiveContainer width="100%" height={300}>
              <PieChart>
                <Pie
                  data={[
                    { name: 'Завершено', value: completedVisits },
                    { name: 'Отменено', value: visitsStats?.cancelledVisits || 0 },
                    { name: 'Запланировано', value: totalVisits - completedVisits - (visitsStats?.cancelledVisits || 0) },
                  ]}
                  cx="50%"
                  cy="50%"
                  labelLine={false}
                  label={({ name, value }) => `${name}: ${value}`}
                  outerRadius={80}
                  fill="#8884d8"
                  dataKey="value"
                >
                  {[0, 1, 2].map((index) => (
                    <Cell key={`cell-${index}`} fill={COLORS[index % COLORS.length]} />
                  ))}
                </Pie>
                <Tooltip />
              </PieChart>
            </ResponsiveContainer>
          </Paper>
        </Grid>

        <Grid item xs={12}>
          <Paper sx={{ p: 2 }}>
            <Typography variant="h6" gutterBottom>
              Эффективность бригад
            </Typography>
            <ResponsiveContainer width="100%" height={400}>
              <BarChart data={efficiencyData}>
                <CartesianGrid strokeDasharray="3 3" />
                <XAxis dataKey="brigadeName" angle={-45} textAnchor="end" height={120} />
                <YAxis />
                <Tooltip />
                <Legend />
                <Bar dataKey="totalVisits" fill="#8884d8" name="Всего выездов" />
                <Bar dataKey="totalDistance" fill="#ff8042" name="Пройдено (км)" />
                <Bar dataKey="efficiencyScore" fill="#82ca9d" name="Оценка эффективности" />
              </BarChart>
            </ResponsiveContainer>
          </Paper>
        </Grid>
      </Grid>

      {/* Таблицы */}
      <Grid container spacing={3}>
        <Grid item xs={12} md={6}>
          <Paper>
            <Box sx={{ p: 2 }}>
              <Typography variant="h6">Статистика по бригадам</Typography>
            </Box>
            <TableContainer>
              <Table size="small">
                <TableHead>
                  <TableRow>
                    <TableCell>Бригада</TableCell>
                    <TableCell align="right">Всего</TableCell>
                    <TableCell align="right">Завершено</TableCell>
                    <TableCell align="right">Эффективность</TableCell>
                  </TableRow>
                </TableHead>
                <TableBody>
                  {visitsByBrigade.map((item: any) => (
                    <TableRow key={item.brigadeId}>
                      <TableCell>{item.brigadeName}</TableCell>
                      <TableCell align="right">{item.totalVisits}</TableCell>
                      <TableCell align="right">
                        <Chip
                          label={item.completedVisits}
                          color="success"
                          size="small"
                        />
                      </TableCell>
                      <TableCell align="right">
                        {item.totalVisits > 0
                          ? ((item.completedVisits / item.totalVisits) * 100).toFixed(1)
                          : 0}
                        %
                      </TableCell>
                    </TableRow>
                  ))}
                </TableBody>
              </Table>
            </TableContainer>
          </Paper>
        </Grid>

        <Grid item xs={12} md={6}>
          <Paper>
            <Box sx={{ p: 2 }}>
              <Typography variant="h6">Расходы и затраты</Typography>
            </Box>
            <TableContainer>
              <Table size="small">
                <TableHead>
                  <TableRow>
                    <TableCell>Показатель</TableCell>
                    <TableCell align="right">Значение</TableCell>
                  </TableRow>
                </TableHead>
                <TableBody>
                  <TableRow>
                    <TableCell>Общие затраты</TableCell>
                    <TableCell align="right">{costsStats?.totalCost || 0} ₽</TableCell>
                  </TableRow>
                  <TableRow>
                    <TableCell>Средняя стоимость выезда</TableCell>
                    <TableCell align="right">
                      {totalVisits > 0 && costsStats?.costPerVisit
                        ? Math.round(costsStats.costPerVisit)
                        : totalVisits > 0 && costsStats?.totalCost
                        ? Math.round(costsStats.totalCost / totalVisits)
                        : 0}{' '}
                      ₽
                    </TableCell>
                  </TableRow>
                  <TableRow>
                    <TableCell>Общий пробег</TableCell>
                    <TableCell align="right">{costsStats?.totalDistanceKm?.toFixed(1) || 0} км</TableCell>
                  </TableRow>
                  <TableRow>
                    <TableCell>Средний пробег на выезд</TableCell>
                    <TableCell align="right">
                      {totalVisits > 0 && costsStats?.totalDistanceKm
                        ? (costsStats.totalDistanceKm / totalVisits).toFixed(1)
                        : 0}{' '}
                      км
                    </TableCell>
                  </TableRow>
                </TableBody>
              </Table>
            </TableContainer>
          </Paper>
        </Grid>
      </Grid>
    </Box>
  )
}

