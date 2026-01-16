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
import { reportsAndAnalyticsService } from '@/services/reportsAndAnalytics.service'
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
  PieChart,
  Pie,
  Cell,
  RadarChart,
  PolarGrid,
  PolarAngleAxis,
  PolarRadiusAxis,
  Radar,
} from 'recharts'
import MedicalServicesIcon from '@mui/icons-material/MedicalServices'
import AccessTimeIcon from '@mui/icons-material/AccessTime'
import CheckCircleIcon from '@mui/icons-material/CheckCircle'
import CancelIcon from '@mui/icons-material/Cancel'

interface StaffReportsTabProps {
  startDate: string
  endDate: string
}

const COLORS = ['#0088FE', '#00C49F', '#FFBB28', '#FF8042', '#8884d8']

export const StaffReportsTab = ({ startDate, endDate }: StaffReportsTabProps) => {
  const { data: staffWorkload, isLoading: isLoadingWorkload } = useQuery({
    queryKey: ['reports-staff-workload', startDate, endDate],
    queryFn: () => reportsAndAnalyticsService.getStaffWorkload(new Date(startDate), new Date(endDate)),
  })

  const { data: detailedStats, isLoading: isLoadingDetailed } = useQuery({
    queryKey: ['reports-staff-detailed', startDate, endDate],
    queryFn: () => reportsAndAnalyticsService.getDetailedStaffStatistics(new Date(startDate), new Date(endDate)),
  })

  const { data: detailedWorkloadAnalytics, isLoading: isLoadingDetailedWorkload } = useQuery({
    queryKey: ['reports-staff-workload-detailed', startDate, endDate],
    queryFn: () => reportsAndAnalyticsService.getDetailedStaffWorkloadAnalytics(new Date(startDate), new Date(endDate)),
    staleTime: 5 * 60 * 1000,
  })

  const { data: workloadComparison, isLoading: isLoadingComparison } = useQuery({
    queryKey: ['reports-staff-workload-comparison', startDate, endDate],
    queryFn: () => reportsAndAnalyticsService.getStaffWorkloadComparison(new Date(startDate), new Date(endDate)),
    staleTime: 5 * 60 * 1000,
  })

  if (isLoadingWorkload || isLoadingDetailed) {
    return <LoadingSpinner />
  }

  // Подготовка данных для графиков
  const chartData = (staffWorkload || [])
    .slice(0, 10)
    .map((staff) => ({
      name: staff.staffName.length > 15 ? staff.staffName.substring(0, 15) + '...' : staff.staffName,
      fullName: staff.staffName,
      total: staff.totalAppointments,
      completed: staff.completedAppointments,
      noShow: staff.noShowCount,
      hours: Math.round(staff.totalHours * 10) / 10,
      completionRate: staff.totalAppointments > 0
        ? Math.round((staff.completedAppointments / staff.totalAppointments) * 100)
        : 0,
    }))

  const totalAppointments = (staffWorkload || []).reduce((sum, s) => sum + s.totalAppointments, 0)
  const totalCompleted = (staffWorkload || []).reduce((sum, s) => sum + s.completedAppointments, 0)
  const totalHours = (staffWorkload || []).reduce((sum, s) => sum + s.totalHours, 0)
  const totalNoShow = (staffWorkload || []).reduce((sum, s) => sum + s.noShowCount, 0)
  const overallCompletionRate = totalAppointments > 0 ? (totalCompleted / totalAppointments) * 100 : 0
  const safeOverallCompletionRate = isNaN(overallCompletionRate) || !isFinite(overallCompletionRate) ? 0 : Math.max(0, Math.min(100, overallCompletionRate))

  const positionDistribution = (staffWorkload || []).reduce((acc: any, staff) => {
    if (!acc[staff.position]) {
      acc[staff.position] = { position: staff.position, count: 0, appointments: 0 }
    }
    acc[staff.position].count += 1
    acc[staff.position].appointments += staff.totalAppointments
    return acc
  }, {})

  const positionData = Object.values(positionDistribution)

  return (
    <Box>
      <Typography variant="h5" gutterBottom sx={{ mb: 3 }}>
        Отчет по сотрудникам
      </Typography>

      {/* Ключевые показатели */}
      <Grid container spacing={3} sx={{ mb: 4 }}>
        <Grid item xs={12} sm={6} md={3}>
          <Card>
            <CardContent>
              <Box sx={{ display: 'flex', alignItems: 'center', mb: 1 }}>
                <MedicalServicesIcon sx={{ mr: 1, color: 'primary.main' }} />
                <Typography variant="body2" color="text.secondary">
                  Всего назначений
                </Typography>
              </Box>
              <Typography variant="h4">{totalAppointments}</Typography>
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
                  Выполнено
                </Typography>
              </Box>
              <Typography variant="h4">{totalCompleted}</Typography>
              <Box sx={{ mt: 1 }}>
                <LinearProgress
                  variant="determinate"
                  value={safeOverallCompletionRate}
                  color={safeOverallCompletionRate > 80 ? 'success' : safeOverallCompletionRate > 60 ? 'warning' : 'error'}
                  sx={{ height: 8, borderRadius: 4 }}
                />
                <Typography variant="caption" color="text.secondary" sx={{ mt: 0.5 }}>
                  {safeOverallCompletionRate.toFixed(1)}%
                </Typography>
              </Box>
            </CardContent>
          </Card>
        </Grid>

        <Grid item xs={12} sm={6} md={3}>
          <Card>
            <CardContent>
              <Box sx={{ display: 'flex', alignItems: 'center', mb: 1 }}>
                <AccessTimeIcon sx={{ mr: 1, color: 'info.main' }} />
                <Typography variant="body2" color="text.secondary">
                  Всего отработано часов
                </Typography>
              </Box>
              <Typography variant="h4">{Math.round(totalHours * 10) / 10}</Typography>
              <Typography variant="caption" color="text.secondary">
                Среднее: {(staffWorkload || []).length > 0 ? Math.round((totalHours / (staffWorkload || []).length) * 10) / 10 : 0} ч/сотрудник
              </Typography>
            </CardContent>
          </Card>
        </Grid>

        <Grid item xs={12} sm={6} md={3}>
          <Card>
            <CardContent>
              <Box sx={{ display: 'flex', alignItems: 'center', mb: 1 }}>
                <CancelIcon sx={{ mr: 1, color: 'warning.main' }} />
                <Typography variant="body2" color="text.secondary">
                  Неявки
                </Typography>
              </Box>
              <Typography variant="h4">{totalNoShow}</Typography>
              <Typography variant="caption" color="text.secondary">
                {totalAppointments > 0 ? ((totalNoShow / totalAppointments) * 100).toFixed(1) : 0}% от общего числа
              </Typography>
            </CardContent>
          </Card>
        </Grid>
      </Grid>

      {/* Графики */}
      {(staffWorkload || []).length > 0 ? (
        <Grid container spacing={3} sx={{ mb: 3 }}>
          <Grid item xs={12} md={8}>
            <Paper sx={{ p: 2 }}>
              <Typography variant="h6" gutterBottom>
                Загрузка персонала
              </Typography>
              <ResponsiveContainer width="100%" height={400}>
                <BarChart data={chartData} margin={{ top: 20, right: 30, left: 20, bottom: 60 }}>
                <CartesianGrid strokeDasharray="3 3" strokeOpacity={0.1} />
                <XAxis dataKey="name" angle={-45} textAnchor="end" height={120} tick={{ fontSize: 12 }} />
                <YAxis tick={{ fontSize: 12 }} />
                <Tooltip
                  contentStyle={{
                    backgroundColor: 'rgba(255, 255, 255, 0.95)',
                    border: '1px solid #e0e0e0',
                    borderRadius: 8,
                    boxShadow: '0 4px 12px rgba(0,0,0,0.1)',
                    padding: '12px',
                  }}
                  animationDuration={200}
                />
                <Legend wrapperStyle={{ paddingTop: 20 }} />
                <Bar dataKey="total" fill="#8884d8" name="Всего назначений" radius={[8, 8, 0, 0]} animationDuration={800} />
                <Bar dataKey="completed" fill="#82ca9d" name="Выполнено" radius={[8, 8, 0, 0]} animationDuration={800} />
                <Bar dataKey="noShow" fill="#ffc658" name="Неявки" radius={[8, 8, 0, 0]} animationDuration={800} />
              </BarChart>
            </ResponsiveContainer>
          </Paper>
        </Grid>

        <Grid item xs={12} md={4}>
          <Paper sx={{ p: 2 }}>
            <Typography variant="h6" gutterBottom>
              Распределение по должностям
            </Typography>
            <ResponsiveContainer width="100%" height={400}>
              <PieChart>
                <Pie
                  data={positionData}
                  cx="50%"
                  cy="50%"
                  labelLine={false}
                  label={({ position, count, percent }) => `${position}: ${(percent * 100).toFixed(0)}%`}
                  outerRadius={100}
                  fill="#8884d8"
                  dataKey="count"
                  animationBegin={0}
                  animationDuration={800}
                  animationEasing="ease-out"
                >
                  {positionData.map((entry: any, index: number) => (
                    <Cell key={`cell-${index}`} fill={COLORS[index % COLORS.length]} />
                  ))}
                </Pie>
                <Tooltip
                  contentStyle={{
                    backgroundColor: 'rgba(255, 255, 255, 0.95)',
                    border: '1px solid #e0e0e0',
                    borderRadius: 8,
                    boxShadow: '0 4px 12px rgba(0,0,0,0.1)',
                    padding: '12px',
                  }}
                  formatter={(value: any, name: string, props: any) => [
                    `${value} (${((value / positionData.reduce((sum: number, item: any) => sum + item.count, 0)) * 100).toFixed(1)}%)`,
                    name,
                  ]}
                />
              </PieChart>
            </ResponsiveContainer>
          </Paper>
        </Grid>

        <Grid item xs={12}>
          <Paper sx={{ p: 2 }}>
            <Typography variant="h6" gutterBottom>
              Отработанные часы по сотрудникам
            </Typography>
            <ResponsiveContainer width="100%" height={300}>
              <BarChart data={chartData}>
                <CartesianGrid strokeDasharray="3 3" />
                <XAxis dataKey="name" angle={-45} textAnchor="end" height={120} />
                <YAxis />
                <Tooltip />
                <Legend />
                <Bar dataKey="hours" fill="#0088FE" name="Отработано часов" />
              </BarChart>
            </ResponsiveContainer>
          </Paper>
        </Grid>
        </Grid>
      ) : (
        <Grid container spacing={3} sx={{ mb: 3 }}>
          <Grid item xs={12}>
            <Alert severity="info">
              Нет данных о загруженности персонала за выбранный период. Выберите другой период или проверьте наличие назначений.
            </Alert>
          </Grid>
        </Grid>
      )}

      {/* Детальная таблица */}
      <Paper>
        <Box sx={{ p: 2 }}>
          <Typography variant="h6">Детальная статистика по сотрудникам</Typography>
        </Box>
        <TableContainer>
          <Table>
            <TableHead>
              <TableRow>
                <TableCell>Сотрудник</TableCell>
                <TableCell>Должность</TableCell>
                <TableCell align="right">Всего назначений</TableCell>
                <TableCell align="right">Выполнено</TableCell>
                <TableCell align="right">Неявки</TableCell>
                <TableCell align="right">Отработано часов</TableCell>
                <TableCell align="right">Процент выполнения</TableCell>
                <TableCell align="right">Средняя загрузка</TableCell>
              </TableRow>
            </TableHead>
            <TableBody>
              {(staffWorkload || []).length === 0 ? (
                <TableRow>
                  <TableCell colSpan={8} align="center">
                    <Alert severity="info">Нет данных о загруженности персонала за выбранный период</Alert>
                  </TableCell>
                </TableRow>
              ) : (
                (staffWorkload || []).map((staff) => {
                  const completionRate =
                    staff.totalAppointments > 0
                      ? (staff.completedAppointments / staff.totalAppointments) * 100
                      : 0
                  const safeCompletionRate = isNaN(completionRate) || !isFinite(completionRate) ? 0 : Math.max(0, Math.min(100, completionRate))

                  return (
                    <TableRow key={staff.staffId}>
                      <TableCell>
                        <Typography variant="subtitle2" fontWeight="medium">
                          {staff.staffName}
                        </Typography>
                      </TableCell>
                      <TableCell>{staff.position}</TableCell>
                      <TableCell align="right">{staff.totalAppointments}</TableCell>
                      <TableCell align="right">
                        <Chip
                          label={staff.completedAppointments}
                          color="success"
                          size="small"
                        />
                      </TableCell>
                      <TableCell align="right">
                        <Chip
                          label={staff.noShowCount}
                          color={staff.noShowCount > 0 ? 'warning' : 'primary'}
                          size="small"
                        />
                      </TableCell>
                      <TableCell align="right">
                        {Math.round(staff.totalHours * 10) / 10}
                      </TableCell>
                      <TableCell align="right">
                        <Box sx={{ display: 'flex', alignItems: 'center', justifyContent: 'flex-end', gap: 1 }}>
                          <Typography variant="body2">
                            {safeCompletionRate.toFixed(1)}%
                          </Typography>
                          <LinearProgress
                            variant="determinate"
                            value={safeCompletionRate}
                            color={safeCompletionRate > 80 ? 'success' : safeCompletionRate > 60 ? 'warning' : 'error'}
                            sx={{ width: 60, height: 6, borderRadius: 3 }}
                          />
                        </Box>
                      </TableCell>
                      <TableCell align="right">
                        <Chip
                          label={
                            staff.totalHours > 160
                              ? 'Высокая'
                              : staff.totalHours > 120
                              ? 'Средняя'
                              : 'Низкая'
                          }
                          color={staff.totalHours > 160 ? 'error' : staff.totalHours > 120 ? 'warning' : 'primary'}
                          size="small"
                        />
                      </TableCell>
                    </TableRow>
                  )
                })
              )}
            </TableBody>
          </Table>
        </TableContainer>
      </Paper>

      {/* Дополнительная статистика */}
      {detailedStats && (
        <Grid container spacing={3} sx={{ mt: 2 }}>
          {detailedStats.scheduleUtilization && (
            <Grid item xs={12} md={6}>
              <Paper sx={{ p: 2 }}>
                <Typography variant="h6" gutterBottom>
                  Использование расписания
                </Typography>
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
                        <TableCell>Средняя загрузка расписания</TableCell>
                        <TableCell align="right">
                          {detailedStats.scheduleUtilization.averageUtilization?.toFixed(1) || 0}%
                        </TableCell>
                      </TableRow>
                      <TableRow>
                        <TableCell>Пиковая загрузка</TableCell>
                        <TableCell align="right">
                          {detailedStats.scheduleUtilization.peakUtilization?.toFixed(1) || 0}%
                        </TableCell>
                      </TableRow>
                    </TableBody>
                  </Table>
                </TableContainer>
              </Paper>
            </Grid>
          )}

          {detailedStats.performanceMetrics && (
            <Grid item xs={12} md={6}>
              <Paper sx={{ p: 2 }}>
                <Typography variant="h6" gutterBottom>
                  Метрики производительности
                </Typography>
                <TableContainer>
                  <Table size="small">
                    <TableHead>
                      <TableRow>
                        <TableCell>Метрика</TableCell>
                        <TableCell align="right">Значение</TableCell>
                      </TableRow>
                    </TableHead>
                    <TableBody>
                      <TableRow>
                        <TableCell>Средняя продолжительность процедуры</TableCell>
                        <TableCell align="right">
                          {detailedStats.performanceMetrics.averageProcedureDuration || 0} мин
                        </TableCell>
                      </TableRow>
                      <TableRow>
                        <TableCell>Процент вовремя</TableCell>
                        <TableCell align="right">
                          {detailedStats.performanceMetrics.onTimePercentage?.toFixed(1) || 0}%
                        </TableCell>
                      </TableRow>
                    </TableBody>
                  </Table>
                </TableContainer>
              </Paper>
            </Grid>
          )}
        </Grid>
      )}

      {/* Расширенная аналитика загруженности */}
      <Grid container spacing={3} sx={{ mt: 2 }}>
        <Grid item xs={12}>
          <Typography variant="h6" gutterBottom>
            Расширенная аналитика загруженности специалистов
          </Typography>
        </Grid>

        {isLoadingDetailedWorkload ? (
          <Grid item xs={12}>
            <LoadingSpinner />
          </Grid>
        ) : detailedWorkloadAnalytics ? (
          <>
            {/* Загруженность по дням недели */}
            {detailedWorkloadAnalytics.staffAnalytics && detailedWorkloadAnalytics.staffAnalytics.length > 0 && (
              <>
                <Grid item xs={12} md={6}>
                  <Card>
                    <CardContent>
                      <Typography variant="h6" gutterBottom>
                        Загруженность по дням недели
                      </Typography>
                      <ResponsiveContainer width="100%" height={300}>
                        <BarChart
                          data={detailedWorkloadAnalytics.staffAnalytics[0]?.workloadByDayOfWeek || []}
                        >
                        <CartesianGrid strokeDasharray="3 3" />
                        <XAxis dataKey="dayOfWeek" />
                        <YAxis />
                        <Tooltip />
                        <Legend />
                        <Bar dataKey="appointmentCount" fill="#8884d8" name="Назначений" />
                        <Bar dataKey="totalHours" fill="#82ca9d" name="Часов" />
                        </BarChart>
                      </ResponsiveContainer>
                    </CardContent>
                </Card>
              </Grid>

              {/* Загруженность по часам */}
              <Grid item xs={12} md={6}>
                <Card>
                  <CardContent>
                    <Typography variant="h6" gutterBottom>
                      Загруженность по часам дня
                    </Typography>
                    <ResponsiveContainer width="100%" height={300}>
                      <BarChart
                        data={detailedWorkloadAnalytics.staffAnalytics[0]?.workloadByHour || []}
                      >
                        <CartesianGrid strokeDasharray="3 3" />
                        <XAxis dataKey="hour" />
                        <YAxis />
                        <Tooltip />
                        <Legend />
                        <Bar dataKey="appointmentCount" fill="#0088FE" name="Назначений" />
                      </BarChart>
                      </ResponsiveContainer>
                    </CardContent>
                </Card>
              </Grid>

              {/* Загруженность по услугам */}
              <Grid item xs={12}>
                <Card>
                  <CardContent>
                    <Typography variant="h6" gutterBottom>
                      Загруженность по типам услуг
                    </Typography>
                    <ResponsiveContainer width="100%" height={400}>
                      <BarChart
                        data={(detailedWorkloadAnalytics.staffAnalytics[0]?.workloadByService || []).slice(0, 10)}
                      >
                        <CartesianGrid strokeDasharray="3 3" />
                        <XAxis
                          dataKey="serviceName"
                          angle={-45}
                          textAnchor="end"
                          height={120}
                          tick={{ fontSize: 11 }}
                        />
                        <YAxis />
                        <Tooltip />
                        <Legend />
                        <Bar dataKey="appointmentCount" fill="#FF8042" name="Назначений" />
                        <Bar dataKey="totalHours" fill="#00C49F" name="Часов" />
                      </BarChart>
                      </ResponsiveContainer>
                    </CardContent>
                </Card>
              </Grid>
              </>
            )}

            {/* Общая статистика */}
            {detailedWorkloadAnalytics.overallStatistics && (
              <Grid item xs={12}>
                <Card>
                  <CardContent>
                    <Typography variant="h6" gutterBottom>
                    Общая статистика
                  </Typography>
                  <Grid container spacing={2}>
                    <Grid item xs={12} sm={6} md={3}>
                      <Typography variant="body2" color="text.secondary">
                        Всего специалистов
                      </Typography>
                      <Typography variant="h5">
                        {detailedWorkloadAnalytics.overallStatistics.totalStaff || 0}
                      </Typography>
                    </Grid>
                    <Grid item xs={12} sm={6} md={3}>
                      <Typography variant="body2" color="text.secondary">
                        Средняя загруженность
                      </Typography>
                      <Typography variant="h5">
                        {detailedWorkloadAnalytics.overallStatistics.averageUtilizationRate?.toFixed(1) || 0}%
                      </Typography>
                    </Grid>
                    <Grid item xs={12} sm={6} md={3}>
                      <Typography variant="body2" color="text.secondary">
                        Средний процент выполнения
                      </Typography>
                      <Typography variant="h5">
                        {detailedWorkloadAnalytics.overallStatistics.averageCompletionRate?.toFixed(1) || 0}%
                      </Typography>
                    </Grid>
                    <Grid item xs={12} sm={6} md={3}>
                      <Typography variant="body2" color="text.secondary">
                        Всего часов работы
                      </Typography>
                      <Typography variant="h5">
                        {detailedWorkloadAnalytics.overallStatistics.totalWorkHours?.toFixed(1) || 0}
                      </Typography>
                    </Grid>
                  </Grid>
                </CardContent>
              </Card>
              </Grid>
            )}
          </>
        ) : (
          <Grid item xs={12}>
            <Alert severity="info">Нет данных расширенной аналитики для отображения</Alert>
          </Grid>
        )}
      </Grid>

      {/* Сравнительная аналитика */}
      <Grid container spacing={3} sx={{ mt: 2 }}>
        <Grid item xs={12}>
          <Typography variant="h6" gutterBottom>
            Сравнительная аналитика загруженности
          </Typography>
        </Grid>

        {isLoadingComparison ? (
          <Grid item xs={12}>
            <LoadingSpinner />
          </Grid>
        ) : workloadComparison ? (
          <>
            {/* Топ-5 самых загруженных */}
            {workloadComparison.rankings?.mostBusy && (
              <Grid item xs={12} md={4}>
                <Card>
                <CardContent>
                  <Typography variant="h6" gutterBottom>
                    Топ-5 самых загруженных
                  </Typography>
                  <TableContainer>
                    <Table size="small">
                      <TableHead>
                        <TableRow>
                          <TableCell>Специалист</TableCell>
                          <TableCell align="right">Назначений</TableCell>
                        </TableRow>
                      </TableHead>
                      <TableBody>
                        {workloadComparison.rankings.mostBusy.map((staff: any, index: number) => (
                          <TableRow key={staff.staffId}>
                            <TableCell>
                              {index + 1}. {staff.staffName}
                            </TableCell>
                            <TableCell align="right">{staff.totalAppointments}</TableCell>
                          </TableRow>
                        ))}
                      </TableBody>
                    </Table>
                  </TableContainer>
                </CardContent>
              </Card>
              </Grid>
            )}

            {/* Топ-5 самых эффективных */}
            {workloadComparison.rankings?.mostEfficient && (
              <Grid item xs={12} md={4}>
                <Card>
                  <CardContent>
                    <Typography variant="h6" gutterBottom>
                    Топ-5 самых эффективных
                  </Typography>
                  <TableContainer>
                    <Table size="small">
                      <TableHead>
                        <TableRow>
                          <TableCell>Специалист</TableCell>
                          <TableCell align="right">% выполнения</TableCell>
                        </TableRow>
                      </TableHead>
                      <TableBody>
                        {workloadComparison.rankings.mostEfficient.map((staff: any, index: number) => (
                          <TableRow key={staff.staffId}>
                            <TableCell>
                              {index + 1}. {staff.staffName}
                            </TableCell>
                            <TableCell align="right">{staff.completionRate?.toFixed(1)}%</TableCell>
                          </TableRow>
                        ))}
                      </TableBody>
                    </Table>
                  </TableContainer>
                </CardContent>
              </Card>
              </Grid>
            )}

            {/* Топ-5 самых надежных */}
            {workloadComparison.rankings?.mostReliable && (
              <Grid item xs={12} md={4}>
                <Card>
                  <CardContent>
                    <Typography variant="h6" gutterBottom>
                    Топ-5 самых надежных
                  </Typography>
                  <TableContainer>
                    <Table size="small">
                      <TableHead>
                        <TableRow>
                          <TableCell>Специалист</TableCell>
                          <TableCell align="right">Назначений/день</TableCell>
                        </TableRow>
                      </TableHead>
                      <TableBody>
                        {workloadComparison.rankings.mostReliable.map((staff: any, index: number) => (
                          <TableRow key={staff.staffId}>
                            <TableCell>
                              {index + 1}. {staff.staffName}
                            </TableCell>
                            <TableCell align="right">
                              {staff.averageAppointmentsPerDay?.toFixed(1)}
                            </TableCell>
                          </TableRow>
                        ))}
                      </TableBody>
                    </Table>
                  </TableContainer>
                </CardContent>
              </Card>
              </Grid>
            )}
          </>
        ) : (
          <Grid item xs={12}>
            <Alert severity="info">Нет данных сравнительной аналитики для отображения</Alert>
          </Grid>
        )}
      </Grid>
    </Box>
  )
}

