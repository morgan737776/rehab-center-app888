import React from 'react'
import {
  Box,
  Typography,
  Paper,
  Grid,
  Card,
  CardContent,
  Button,
  Alert,
} from '@mui/material'
import { useQuery } from '@tanstack/react-query'
import { reportsAndAnalyticsService } from '@/services/reportsAndAnalytics.service'
import { LoadingSpinner } from '@/components/common/LoadingSpinner'
import {
  BarChart,
  Bar,
  PieChart,
  Pie,
  XAxis,
  YAxis,
  CartesianGrid,
  Tooltip,
  Legend,
  ResponsiveContainer,
  Cell,
} from 'recharts'
import DownloadIcon from '@mui/icons-material/Download'

const COLORS = ['#0088FE', '#00C49F', '#FFBB28', '#FF8042', '#8884d8', '#82CA9D']

interface ClinicalOutcomesProps {
  startDate: Date
  endDate: Date
}

export const ClinicalOutcomes: React.FC<ClinicalOutcomesProps> = ({ startDate, endDate }) => {
  // ICF Progress Tracker
  const { data: icfData, isLoading: isLoadingICF } = useQuery({
    queryKey: ['icf-progress-tracker', startDate, endDate],
    queryFn: () => reportsAndAnalyticsService.getICFProgressTracker(startDate, endDate),
    staleTime: 5 * 60 * 1000,
  })

  // Goal Achievement Rate
  const { data: goalData, isLoading: isLoadingGoals } = useQuery({
    queryKey: ['goal-achievement-rate', startDate, endDate],
    queryFn: () => reportsAndAnalyticsService.getGoalAchievementRate(startDate, endDate),
    staleTime: 5 * 60 * 1000,
  })

  // Length of Stay by Diagnosis
  const { data: losData, isLoading: isLoadingLOS } = useQuery({
    queryKey: ['length-of-stay-by-diagnosis', startDate, endDate],
    queryFn: () => reportsAndAnalyticsService.getLengthOfStayByDiagnosis(startDate, endDate),
    staleTime: 5 * 60 * 1000,
  })

  const handleExport = async (format: 'excel' | 'pdf' | 'csv', reportType: string = 'clinical') => {
    try {
      let blob: Blob
      let fileName: string
      const dateStr = new Date().toISOString().split('T')[0]
      
      if (format === 'csv') {
        blob = await reportsAndAnalyticsService.exportToCsv(reportType, startDate, endDate)
        fileName = `clinical-${dateStr}.csv`
      } else {
        blob = await reportsAndAnalyticsService.exportReport(reportType, startDate, endDate, format)
        fileName = `clinical-${dateStr}.${format === 'pdf' ? 'pdf' : 'xlsx'}`
      }
      
      const url = window.URL.createObjectURL(blob)
      const a = document.createElement('a')
      a.href = url
      a.download = fileName
      document.body.appendChild(a)
      a.click()
      window.URL.revokeObjectURL(url)
      document.body.removeChild(a)
    } catch (error) {
      console.error('Export error:', error)
      alert('Ошибка при экспорте отчета')
    }
  }

  if (isLoadingICF || isLoadingGoals || isLoadingLOS) {
    return <LoadingSpinner />
  }

  return (
    <Box sx={{ p: 3 }}>
      <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', mb: 3 }}>
        <Typography variant="h5" fontWeight="bold">
          Клинические результаты
        </Typography>
        <Box sx={{ display: 'flex', gap: 1 }}>
          <Button
            variant="outlined"
            size="small"
            startIcon={<DownloadIcon />}
            onClick={() => handleExport('excel', 'clinical')}
          >
            Excel
          </Button>
          <Button
            variant="outlined"
            size="small"
            startIcon={<DownloadIcon />}
            onClick={() => handleExport('pdf', 'clinical')}
          >
            PDF
          </Button>
          <Button
            variant="outlined"
            size="small"
            startIcon={<DownloadIcon />}
            onClick={() => handleExport('csv', 'clinical')}
          >
            CSV
          </Button>
        </Box>
      </Box>

      <Grid container spacing={3}>
        {/* ICF Progress Tracker */}
        <Grid item xs={12}>
          <Paper sx={{ p: 3 }}>
            <Typography variant="h6" sx={{ mb: 2 }}>
              Трекер прогресса МКФ по категориям
            </Typography>
            {icfData?.byCategory && (
              <ResponsiveContainer width="100%" height={300}>
                <BarChart data={icfData.byCategory}>
                  <CartesianGrid strokeDasharray="3 3" />
                  <XAxis dataKey="CategoryName" />
                  <YAxis domain={[0, 4]} />
                  <Tooltip />
                  <Legend />
                  <Bar dataKey="AverageInitial" fill="#8884d8" name="Начальная оценка" />
                  <Bar dataKey="AverageTarget" fill="#82CA9D" name="Целевая оценка" />
                  {icfData.byCategory.some((c: any) => c.AverageCurrent !== null) && (
                    <Bar dataKey="AverageCurrent" fill="#FF8042" name="Текущая оценка" />
                  )}
                </BarChart>
              </ResponsiveContainer>
            )}
            {icfData?.summary && (
              <Box sx={{ mt: 2 }}>
                <Typography variant="body2">
                  Всего целей: <strong>{icfData.summary.totalGoals}</strong> | 
                  Достигнуто: <strong>{icfData.summary.achievedGoals}</strong> | 
                  Процент достижения: <strong>{icfData.summary.overallAchievementRate}%</strong>
                </Typography>
                {icfData.summary.averageImprovement && (
                  <Typography variant="body2" color="success.main">
                    Среднее улучшение: <strong>+{icfData.summary.averageImprovement}</strong> балла
                  </Typography>
                )}
              </Box>
            )}
          </Paper>
        </Grid>

        {/* Goal Achievement Rate */}
        <Grid item xs={12} md={6}>
          <Paper sx={{ p: 3 }}>
            <Typography variant="h6" sx={{ mb: 2 }}>
              Процент достижения целей
            </Typography>
            {goalData?.byGoalType && (
              <ResponsiveContainer width="100%" height={250}>
                <PieChart>
                  <Pie
                    data={goalData.byGoalType}
                    dataKey="AchievementRate"
                    nameKey="GoalType"
                    cx="50%"
                    cy="50%"
                    outerRadius={80}
                    label
                  >
                    {goalData.byGoalType.map((entry: any, index: number) => (
                      <Cell key={`cell-${index}`} fill={COLORS[index % COLORS.length]} />
                    ))}
                  </Pie>
                  <Tooltip />
                  <Legend />
                </PieChart>
              </ResponsiveContainer>
            )}
            {goalData?.summary && (
              <Box sx={{ mt: 2 }}>
                <Alert severity={goalData.summary.overallAchievementRate >= 70 ? 'success' : 'warning'}>
                  Общий процент достижения: <strong>{goalData.summary.overallAchievementRate}%</strong>
                </Alert>
              </Box>
            )}
          </Paper>
        </Grid>

        {/* Length of Stay by Diagnosis */}
        <Grid item xs={12} md={6}>
          <Paper sx={{ p: 3 }}>
            <Typography variant="h6" sx={{ mb: 2 }}>
              Средняя длительность пребывания по диагнозам
            </Typography>
            {losData?.byDiagnosis && losData.byDiagnosis.length > 0 && (
              <ResponsiveContainer width="100%" height={300}>
                <BarChart
                  data={losData.byDiagnosis.slice(0, 10)}
                  layout="vertical"
                >
                  <CartesianGrid strokeDasharray="3 3" />
                  <XAxis type="number" />
                  <YAxis dataKey="Diagnosis" type="category" width={200} />
                  <Tooltip />
                  <Legend />
                  <Bar dataKey="AverageLengthOfStay" fill="#8884d8" name="Средняя длительность (дни)" />
                </BarChart>
              </ResponsiveContainer>
            )}
            {losData && (
              <Box sx={{ mt: 2 }}>
                <Typography variant="body2">
                  Общая средняя длительность: <strong>{losData.overallAverageLengthOfStay}</strong> дней
                </Typography>
                <Typography variant="body2" color="text.secondary">
                  Всего курсов: {losData.totalCourses}
                </Typography>
              </Box>
            )}
          </Paper>
        </Grid>
      </Grid>
    </Box>
  )
}

