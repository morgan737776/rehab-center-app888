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
  LineChart,
  Line,
} from 'recharts'
import PeopleIcon from '@mui/icons-material/People'
import AssignmentIcon from '@mui/icons-material/Assignment'
import TrendingUpIcon from '@mui/icons-material/TrendingUp'
import CheckCircleIcon from '@mui/icons-material/CheckCircle'

interface PatientsReportsTabProps {
  startDate: string
  endDate: string
}

export const PatientsReportsTab = ({ startDate, endDate }: PatientsReportsTabProps) => {
  const { data: patientProgress, isLoading: isLoadingProgress } = useQuery({
    queryKey: ['reports-patient-progress', startDate, endDate],
    queryFn: () => reportsAndAnalyticsService.getPatientProgress(undefined, new Date(startDate), new Date(endDate)),
  })

  const { data: programEffectiveness, isLoading: isLoadingPrograms } = useQuery({
    queryKey: ['reports-program-effectiveness', startDate, endDate],
    queryFn: () => reportsAndAnalyticsService.getProgramEffectiveness(new Date(startDate), new Date(endDate)),
  })

  const { data: riskPatients, isLoading: isLoadingRisk } = useQuery({
    queryKey: ['reports-risk-patients'],
    queryFn: () => reportsAndAnalyticsService.getRiskPatients(),
  })

  const { data: patientsStats, isLoading: isLoadingStats } = useQuery({
    queryKey: ['reports-patients-statistics', startDate, endDate],
    queryFn: () => reportsAndAnalyticsService.getPatientsStatistics(new Date(startDate), new Date(endDate)),
  })

  const { data: detailedPatientWorkload, isLoading: isLoadingDetailedWorkload } = useQuery({
    queryKey: ['reports-patient-workload-detailed', startDate, endDate],
    queryFn: () => reportsAndAnalyticsService.getDetailedPatientWorkloadAnalytics(new Date(startDate), new Date(endDate)),
    staleTime: 5 * 60 * 1000,
  })

  const { data: patientActivityComparison, isLoading: isLoadingActivityComparison } = useQuery({
    queryKey: ['reports-patient-activity-comparison', startDate, endDate],
    queryFn: () => reportsAndAnalyticsService.getPatientActivityComparison(new Date(startDate), new Date(endDate)),
    staleTime: 5 * 60 * 1000,
  })

  if (isLoadingProgress || isLoadingPrograms || isLoadingRisk || isLoadingStats) {
    return <LoadingSpinner />
  }

  const totalPatients = patientsStats?.totalPatients || 0
  const activeCourses = patientsStats?.activeCourses || 0
  const completedCourses = patientsStats?.completedCourses || 0
  const patientsWithMetrics = patientProgress?.filter(p => p.totalMetrics > 0).length || 0

  return (
    <Box>
      <Typography variant="h5" gutterBottom sx={{ mb: 3 }}>
        Отчет по пациентам
      </Typography>

      {/* Ключевые показатели */}
      <Grid container spacing={3} sx={{ mb: 4 }}>
        <Grid item xs={12} sm={6} md={3}>
          <Card>
            <CardContent>
              <Box sx={{ display: 'flex', alignItems: 'center', mb: 1 }}>
                <PeopleIcon sx={{ mr: 1, color: 'primary.main' }} />
                <Typography variant="body2" color="text.secondary">
                  Всего пациентов
                </Typography>
              </Box>
              <Typography variant="h4">{totalPatients}</Typography>
              <Typography variant="caption" color="text.secondary">
                В системе
              </Typography>
            </CardContent>
          </Card>
        </Grid>

        <Grid item xs={12} sm={6} md={3}>
          <Card>
            <CardContent>
              <Box sx={{ display: 'flex', alignItems: 'center', mb: 1 }}>
                <AssignmentIcon sx={{ mr: 1, color: 'info.main' }} />
                <Typography variant="body2" color="text.secondary">
                  Активных курсов
                </Typography>
              </Box>
              <Typography variant="h4">{activeCourses}</Typography>
              <Typography variant="caption" color="text.secondary">
                На текущий момент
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
                  Завершено курсов
                </Typography>
              </Box>
              <Typography variant="h4">{completedCourses}</Typography>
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
                <TrendingUpIcon sx={{ mr: 1, color: 'warning.main' }} />
                <Typography variant="body2" color="text.secondary">
                  С метриками прогресса
                </Typography>
              </Box>
              <Typography variant="h4">{patientsWithMetrics}</Typography>
              <Typography variant="caption" color="text.secondary">
                {totalPatients > 0 ? Math.round((patientsWithMetrics / totalPatients) * 100) : 0}% от общего числа
              </Typography>
            </CardContent>
          </Card>
        </Grid>
      </Grid>

      {/* Графики */}
      {programEffectiveness && programEffectiveness.length > 0 && (
        <Grid container spacing={3} sx={{ mb: 3 }}>
          <Grid item xs={12}>
            <Paper sx={{ p: 2 }}>
              <Typography variant="h6" gutterBottom>
                Эффективность программ реабилитации
              </Typography>
              <ResponsiveContainer width="100%" height={400}>
                <BarChart data={programEffectiveness}>
                  <CartesianGrid strokeDasharray="3 3" />
                  <XAxis dataKey="programName" angle={-45} textAnchor="end" height={120} />
                  <YAxis />
                  <Tooltip />
                  <Legend />
                  <Bar dataKey="totalCourses" fill="#8884d8" name="Всего курсов" />
                  <Bar dataKey="completedCourses" fill="#82ca9d" name="Завершено" />
                  <Bar dataKey="activeCourses" fill="#ffc658" name="Активно" />
                  <Bar dataKey="averageImprovement" fill="#ff8042" name="Среднее улучшение (%)" />
                </BarChart>
              </ResponsiveContainer>
            </Paper>
          </Grid>
        </Grid>
      )}

      {/* Таблицы */}
      <Grid container spacing={3}>
        {programEffectiveness && programEffectiveness.length > 0 && (
          <Grid item xs={12} md={6}>
            <Paper>
              <Box sx={{ p: 2 }}>
                <Typography variant="h6">Эффективность программ</Typography>
              </Box>
              <TableContainer>
                <Table size="small">
                  <TableHead>
                    <TableRow>
                      <TableCell>Программа</TableCell>
                      <TableCell align="right">Всего</TableCell>
                      <TableCell align="right">Завершено</TableCell>
                      <TableCell align="right">Улучшение (%)</TableCell>
                    </TableRow>
                  </TableHead>
                  <TableBody>
                    {programEffectiveness.map((program: any) => (
                      <TableRow key={program.programId || program.programName}>
                        <TableCell>{program.programName}</TableCell>
                        <TableCell align="right">{program.totalCourses}</TableCell>
                        <TableCell align="right">
                          <Chip
                            label={program.completedCourses}
                            color="success"
                            size="small"
                          />
                        </TableCell>
                        <TableCell align="right">
                          {Math.round(program.averageImprovement || 0)}%
                        </TableCell>
                      </TableRow>
                    ))}
                  </TableBody>
                </Table>
              </TableContainer>
            </Paper>
          </Grid>
        )}

        {riskPatients && Array.isArray(riskPatients) && riskPatients.length > 0 && (
          <Grid item xs={12} md={6}>
            <Paper>
              <Box sx={{ p: 2 }}>
                <Typography variant="h6" color="error">
                  Пациенты с высоким риском
                </Typography>
              </Box>
              <TableContainer>
                <Table size="small">
                  <TableHead>
                    <TableRow>
                      <TableCell>Пациент</TableCell>
                      <TableCell align="right">Риск</TableCell>
                      <TableCell align="right">Уровень</TableCell>
                    </TableRow>
                  </TableHead>
                  <TableBody>
                    {riskPatients.slice(0, 10).map((patient: any) => (
                      <TableRow key={patient.courseId}>
                        <TableCell>{patient.patientName}</TableCell>
                        <TableCell align="right">
                          <Chip
                            label={`${Math.round(patient.riskScore || 0)}%`}
                            color={patient.riskScore > 70 ? 'error' : patient.riskScore > 40 ? 'warning' : 'primary'}
                            size="small"
                          />
                        </TableCell>
                        <TableCell align="right">
                          <Chip
                            label={patient.riskLevel || 'Низкий'}
                            color={patient.riskLevel === 'Высокий' ? 'error' : patient.riskLevel === 'Средний' ? 'warning' : 'primary'}
                            size="small"
                          />
                        </TableCell>
                      </TableRow>
                    ))}
                  </TableBody>
                </Table>
              </TableContainer>
            </Paper>
          </Grid>
        )}
      </Grid>

      {/* Прогресс пациентов */}
      {patientProgress && patientProgress.length > 0 && (
        <Paper sx={{ mt: 3 }}>
          <Box sx={{ p: 2 }}>
            <Typography variant="h6">Прогресс пациентов</Typography>
          </Box>
          <TableContainer>
            <Table>
              <TableHead>
                <TableRow>
                  <TableCell>Пациент</TableCell>
                  <TableCell align="right">Всего метрик</TableCell>
                  <TableCell align="right">Базовые</TableCell>
                  <TableCell align="right">Конечные</TableCell>
                  <TableCell align="right">Статус</TableCell>
                </TableRow>
              </TableHead>
              <TableBody>
                {patientProgress.slice(0, 20).map((patient) => (
                  <TableRow key={patient.patientId}>
                    <TableCell>{patient.patientName}</TableCell>
                    <TableCell align="right">{patient.totalMetrics}</TableCell>
                    <TableCell align="right">{patient.baselineMetrics?.length || 0}</TableCell>
                    <TableCell align="right">{patient.endlineMetrics?.length || 0}</TableCell>
                    <TableCell align="right">
                      {patient.baselineMetrics?.length > 0 && patient.endlineMetrics?.length > 0 ? (
                        <Chip label="Полный набор" color="success" size="small" />
                      ) : (
                        <Chip label="Неполный" color="warning" size="small" />
                      )}
                    </TableCell>
                  </TableRow>
                ))}
              </TableBody>
            </Table>
          </TableContainer>
        </Paper>
      )}

      {/* Расширенная аналитика активности пациентов */}
      <Grid container spacing={3} sx={{ mt: 2 }}>
        <Grid item xs={12}>
          <Typography variant="h6" gutterBottom>
            Расширенная аналитика активности пациентов
          </Typography>
        </Grid>

        {isLoadingDetailedWorkload ? (
          <Grid item xs={12}>
            <LoadingSpinner />
          </Grid>
        ) : detailedPatientWorkload ? (
          <>

          {/* Активность по дням недели */}
          {detailedPatientWorkload.patientAnalytics && detailedPatientWorkload.patientAnalytics.length > 0 && (
            <>
              <Grid item xs={12} md={6}>
                <Card>
                  <CardContent>
                    <Typography variant="h6" gutterBottom>
                      Активность по дням недели
                    </Typography>
                    <ResponsiveContainer width="100%" height={300}>
                      <BarChart
                        data={detailedPatientWorkload.patientAnalytics[0]?.activityByDayOfWeek || []}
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

              {/* Активность по часам */}
              <Grid item xs={12} md={6}>
                <Card>
                  <CardContent>
                    <Typography variant="h6" gutterBottom>
                      Активность по часам дня
                    </Typography>
                    <ResponsiveContainer width="100%" height={300}>
                      <BarChart
                        data={detailedPatientWorkload.patientAnalytics[0]?.activityByHour || []}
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

              {/* Активность по услугам */}
              <Grid item xs={12}>
                <Card>
                  <CardContent>
                    <Typography variant="h6" gutterBottom>
                      Активность по типам услуг
                    </Typography>
                    <ResponsiveContainer width="100%" height={400}>
                      <BarChart
                        data={(detailedPatientWorkload.patientAnalytics[0]?.activityByService || []).slice(0, 10)}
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
          {detailedPatientWorkload.overallStatistics && (
            <Grid item xs={12}>
              <Card>
                <CardContent>
                  <Typography variant="h6" gutterBottom>
                    Общая статистика активности
                  </Typography>
                  <Grid container spacing={2}>
                    <Grid item xs={12} sm={6} md={3}>
                      <Typography variant="body2" color="text.secondary">
                        Всего пациентов
                      </Typography>
                      <Typography variant="h5">
                        {detailedPatientWorkload.overallStatistics.totalPatients || 0}
                      </Typography>
                    </Grid>
                    <Grid item xs={12} sm={6} md={3}>
                      <Typography variant="body2" color="text.secondary">
                        Средняя частота посещений
                      </Typography>
                      <Typography variant="h5">
                        {detailedPatientWorkload.overallStatistics.averageVisitFrequency?.toFixed(2) || 0} в день
                      </Typography>
                    </Grid>
                    <Grid item xs={12} sm={6} md={3}>
                      <Typography variant="body2" color="text.secondary">
                        Средний процент выполнения
                      </Typography>
                      <Typography variant="h5">
                        {detailedPatientWorkload.overallStatistics.averageCompletionRate?.toFixed(1) || 0}%
                      </Typography>
                    </Grid>
                    <Grid item xs={12} sm={6} md={3}>
                      <Typography variant="body2" color="text.secondary">
                        Средний процент неявок
                      </Typography>
                      <Typography variant="h5">
                        {detailedPatientWorkload.overallStatistics.averageNoShowRate?.toFixed(1) || 0}%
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

      {/* Сравнительная аналитика активности пациентов */}
      <Grid container spacing={3} sx={{ mt: 2 }}>
        <Grid item xs={12}>
          <Typography variant="h6" gutterBottom>
            Сравнительная аналитика активности пациентов
          </Typography>
        </Grid>

        {isLoadingActivityComparison ? (
          <Grid item xs={12}>
            <LoadingSpinner />
          </Grid>
        ) : patientActivityComparison ? (
          <>

          {/* Топ-10 самых активных */}
          {patientActivityComparison.rankings?.mostActive && (
            <Grid item xs={12} md={6}>
              <Card>
                <CardContent>
                  <Typography variant="h6" gutterBottom>
                    Топ-10 самых активных
                  </Typography>
                  <TableContainer>
                    <Table size="small">
                      <TableHead>
                        <TableRow>
                          <TableCell>Пациент</TableCell>
                          <TableCell align="right">Назначений</TableCell>
                        </TableRow>
                      </TableHead>
                      <TableBody>
                        {patientActivityComparison.rankings.mostActive.map((patient: any, index: number) => (
                          <TableRow key={patient.patientId}>
                            <TableCell>
                              {index + 1}. {patient.patientName}
                            </TableCell>
                            <TableCell align="right">{patient.totalAppointments}</TableCell>
                          </TableRow>
                        ))}
                      </TableBody>
                    </Table>
                  </TableContainer>
                </CardContent>
              </Card>
            </Grid>
          )}

          {/* Топ-10 самых надежных */}
          {patientActivityComparison.rankings?.mostReliable && (
            <Grid item xs={12} md={6}>
              <Card>
                <CardContent>
                  <Typography variant="h6" gutterBottom>
                    Топ-10 самых надежных
                  </Typography>
                  <TableContainer>
                    <Table size="small">
                      <TableHead>
                        <TableRow>
                          <TableCell>Пациент</TableCell>
                          <TableCell align="right">% выполнения</TableCell>
                        </TableRow>
                      </TableHead>
                      <TableBody>
                        {patientActivityComparison.rankings.mostReliable.map((patient: any, index: number) => (
                          <TableRow key={patient.patientId}>
                            <TableCell>
                              {index + 1}. {patient.patientName}
                            </TableCell>
                            <TableCell align="right">{patient.completionRate?.toFixed(1)}%</TableCell>
                          </TableRow>
                        ))}
                      </TableBody>
                    </Table>
                  </TableContainer>
                </CardContent>
              </Card>
            </Grid>
          )}

          {/* Пациенты с высоким риском неявки */}
          {patientActivityComparison.rankings?.highNoShowRisk && (
            <Grid item xs={12}>
              <Card>
                <CardContent>
                  <Typography variant="h6" gutterBottom color="warning.main">
                    Пациенты с высоким риском неявки
                  </Typography>
                  <TableContainer>
                    <Table size="small">
                      <TableHead>
                        <TableRow>
                          <TableCell>Пациент</TableCell>
                          <TableCell align="right">% неявок</TableCell>
                          <TableCell align="right">Всего неявок</TableCell>
                        </TableRow>
                      </TableHead>
                      <TableBody>
                        {patientActivityComparison.rankings.highNoShowRisk.map((patient: any, index: number) => (
                          <TableRow key={patient.patientId}>
                            <TableCell>
                              {index + 1}. {patient.patientName}
                            </TableCell>
                            <TableCell align="right">{patient.noShowRate?.toFixed(1)}%</TableCell>
                            <TableCell align="right">{patient.noShowAppointments || 0}</TableCell>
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

