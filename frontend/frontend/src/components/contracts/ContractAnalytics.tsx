import { useQuery } from '@tanstack/react-query'
import {
  Box,
  Grid,
  Paper,
  Typography,
  Card,
  CardContent,
  Chip,
  Stack,
  Divider,
} from '@mui/material'
import {
  PieChart,
  Pie,
  Cell,
  BarChart,
  Bar,
  LineChart,
  Line,
  ComposedChart,
  Area,
  XAxis,
  YAxis,
  CartesianGrid,
  Tooltip,
  Legend,
  ResponsiveContainer,
} from 'recharts'
import { contractsService } from '@/services/contracts.service'
import { ContractType, ReferralSourceLabels, DisabilityGroupLabels } from '@/types/contracts'
import { LoadingSpinner } from '../common/LoadingSpinner'
import { Alert } from '@mui/material'
import TrendingUpIcon from '@mui/icons-material/TrendingUp'
import TrendingDownIcon from '@mui/icons-material/TrendingDown'
import React, { useMemo } from 'react'

const COLORS = ['#0088FE', '#00C49F', '#FFBB28', '#FF8042', '#8884d8', '#82CA9D', '#FF6B6B', '#4ECDC4']

interface ContractAnalyticsProps {
  contractType: ContractType
}

export const ContractAnalytics: React.FC<ContractAnalyticsProps> = ({ contractType }) => {
  const { data, isLoading, error } = useQuery({
    queryKey: ['contracts-analytics', contractType],
    queryFn: () => contractsService.getAnalytics(contractType),
    staleTime: 5 * 60 * 1000,
  })

  // Подготовка данных для графиков (должен быть до вычисления метрик)
  const monthlyData = useMemo(() => {
    if (!data) return []
    const trendEntries = Object.entries(data.monthlyTrend).sort(([a], [b]) => a.localeCompare(b))
    const coursesEntries = data.monthlyCourses ? Object.entries(data.monthlyCourses) : []
    const coursesMap = new Map(coursesEntries)
    
    return trendEntries
      .map(([key, value]) => ({
        month: key,
        договоры: value,
        курсы: coursesMap.get(key) || 0,
      }))
      .slice(-12) // Последние 12 месяцев
  }, [data])

  // Вычисляемые метрики
  const metrics = useMemo(() => {
    if (!data) return null

    const { summary } = data
    
    // Среднее количество договоров в месяц
    const avgPerMonth = monthlyData.length > 0
      ? Math.round(monthlyData.reduce((sum, item) => sum + item.договоры, 0) / monthlyData.length)
      : 0

    // Процент первичных курсов
    const primaryPercent = summary.totalCourses > 0
      ? Math.round((summary.primaryCourses / summary.totalCourses) * 100)
      : 0

    // Процент повторных курсов
    const repeatPercent = summary.totalCourses > 0
      ? Math.round((summary.repeatCourses / summary.totalCourses) * 100)
      : 0

    // Тренд (сравнение последних двух месяцев)
    let trend = 0
    if (monthlyData.length >= 2) {
      const lastMonth = monthlyData[monthlyData.length - 1].договоры
      const prevMonth = monthlyData[monthlyData.length - 2].договоры
      if (prevMonth > 0) {
        trend = Math.round(((lastMonth - prevMonth) / prevMonth) * 100)
      }
    }

    return {
      avgPerMonth,
      primaryPercent,
      repeatPercent,
      trend,
    }
  }, [data, monthlyData])

  if (isLoading) {
    return <LoadingSpinner />
  }

  if (error) {
    return (
      <Alert severity="error">
        Ошибка при загрузке аналитики: {(error as Error).message}
      </Alert>
    )
  }

  if (!data) {
    return null
  }

  const { summary } = data

  const referralData = Object.entries(data.referralSourceDistribution)
    .map(([key, value]) => ({
      name: ReferralSourceLabels[key as keyof typeof ReferralSourceLabels] || key,
      value,
    }))
    .sort((a, b) => b.value - a.value)

  const disabilityData = Object.entries(data.disabilityGroupDistribution)
    .map(([key, value]) => ({
      name: DisabilityGroupLabels[key as keyof typeof DisabilityGroupLabels] || key,
      value,
    }))
    .sort((a, b) => b.value - a.value)

  return (
    <Box sx={{ mb: 3 }}>
      {/* Компактные метрики в одну строку */}
      <Grid container spacing={1.5} sx={{ mb: 2 }}>
        <Grid item xs={6} sm={4} md={2.4}>
          <Card sx={{ height: '100%', background: 'linear-gradient(135deg, #667eea 0%, #764ba2 100%)' }}>
            <CardContent sx={{ p: 1.5, '&:last-child': { pb: 1.5 } }}>
              <Typography variant="caption" color="rgba(255,255,255,0.8)" sx={{ display: 'block', mb: 0.5 }}>
                Договоров
              </Typography>
              <Typography variant="h5" sx={{ color: 'white', fontWeight: 'bold', lineHeight: 1.2 }}>
                {summary.totalContracts}
              </Typography>
            </CardContent>
          </Card>
        </Grid>
        <Grid item xs={6} sm={4} md={2.4}>
          <Card sx={{ height: '100%', background: 'linear-gradient(135deg, #f093fb 0%, #f5576c 100%)' }}>
            <CardContent sx={{ p: 1.5, '&:last-child': { pb: 1.5 } }}>
              <Typography variant="caption" color="rgba(255,255,255,0.8)" sx={{ display: 'block', mb: 0.5 }}>
                Всего курсов
              </Typography>
              <Typography variant="h5" sx={{ color: 'white', fontWeight: 'bold', lineHeight: 1.2 }}>
                {summary.totalCourses}
              </Typography>
            </CardContent>
          </Card>
        </Grid>
        <Grid item xs={6} sm={4} md={2.4}>
          <Card sx={{ height: '100%', background: 'linear-gradient(135deg, #4facfe 0%, #00f2fe 100%)' }}>
            <CardContent sx={{ p: 1.5, '&:last-child': { pb: 1.5 } }}>
              <Typography variant="caption" color="rgba(255,255,255,0.8)" sx={{ display: 'block', mb: 0.5 }}>
                Первичных
              </Typography>
              <Typography variant="h5" sx={{ color: 'white', fontWeight: 'bold', lineHeight: 1.2 }}>
                {summary.primaryCourses}
                <Typography component="span" variant="caption" sx={{ ml: 0.5, opacity: 0.9 }}>
                  ({metrics?.primaryPercent}%)
                </Typography>
              </Typography>
            </CardContent>
          </Card>
        </Grid>
        <Grid item xs={6} sm={4} md={2.4}>
          <Card sx={{ height: '100%', background: 'linear-gradient(135deg, #fa709a 0%, #fee140 100%)' }}>
            <CardContent sx={{ p: 1.5, '&:last-child': { pb: 1.5 } }}>
              <Typography variant="caption" color="rgba(255,255,255,0.8)" sx={{ display: 'block', mb: 0.5 }}>
                Повторных
              </Typography>
              <Typography variant="h5" sx={{ color: 'white', fontWeight: 'bold', lineHeight: 1.2 }}>
                {summary.repeatCourses}
                <Typography component="span" variant="caption" sx={{ ml: 0.5, opacity: 0.9 }}>
                  ({metrics?.repeatPercent}%)
                </Typography>
              </Typography>
            </CardContent>
          </Card>
        </Grid>
        <Grid item xs={12} sm={4} md={2.4}>
          <Card sx={{ height: '100%', background: 'linear-gradient(135deg, #30cfd0 0%, #330867 100%)' }}>
            <CardContent sx={{ p: 1.5, '&:last-child': { pb: 1.5 } }}>
              <Typography variant="caption" color="rgba(255,255,255,0.8)" sx={{ display: 'block', mb: 0.5 }}>
                Среднее/мес
              </Typography>
              <Typography variant="h5" sx={{ color: 'white', fontWeight: 'bold', lineHeight: 1.2 }}>
                {metrics?.avgPerMonth || 0}
                {metrics && metrics.trend !== 0 && (
                  <Box component="span" sx={{ ml: 0.5, display: 'inline-flex', alignItems: 'center' }}>
                    {metrics.trend > 0 ? (
                      <TrendingUpIcon sx={{ fontSize: 16, opacity: 0.9 }} />
                    ) : (
                      <TrendingDownIcon sx={{ fontSize: 16, opacity: 0.9 }} />
                    )}
                    <Typography component="span" variant="caption" sx={{ ml: 0.25, opacity: 0.9 }}>
                      {Math.abs(metrics.trend)}%
                    </Typography>
                  </Box>
                )}
              </Typography>
            </CardContent>
          </Card>
        </Grid>
      </Grid>

      {/* Компактные графики в две колонки */}
      <Grid container spacing={1.5}>
        {/* Комбинированный график динамики */}
        {monthlyData.length > 0 && (
          <Grid item xs={12} md={8}>
            <Paper sx={{ p: 1.5, height: '100%' }}>
              <Typography variant="subtitle2" fontWeight="bold" gutterBottom sx={{ mb: 1 }}>
                Динамика договоров и курсов
              </Typography>
              <ResponsiveContainer width="100%" height={220}>
                <ComposedChart data={monthlyData}>
                  <CartesianGrid strokeDasharray="3 3" stroke="#f0f0f0" />
                  <XAxis 
                    dataKey="month" 
                    tick={{ fontSize: 10 }}
                    angle={-45}
                    textAnchor="end"
                    height={60}
                  />
                  <YAxis yAxisId="left" tick={{ fontSize: 10 }} />
                  <YAxis yAxisId="right" orientation="right" tick={{ fontSize: 10 }} />
                  <Tooltip 
                    formatter={(value: number, name: string) => [
                      name === 'договоры' ? `${value} договоров` : `${value} курсов`,
                      name === 'договоры' ? 'Договоры' : 'Курсы'
                    ]}
                    labelStyle={{ fontSize: 11 }}
                    contentStyle={{ fontSize: 11 }}
                  />
                  <Legend wrapperStyle={{ fontSize: 11, paddingTop: 10 }} />
                  <Area
                    yAxisId="left"
                    type="monotone"
                    dataKey="договоры"
                    fill="#0088FE"
                    fillOpacity={0.3}
                    stroke="#0088FE"
                    strokeWidth={2}
                    name="Договоры"
                  />
                  <Bar
                    yAxisId="right"
                    dataKey="курсы"
                    fill="#00C49F"
                    name="Курсы"
                    radius={[4, 4, 0, 0]}
                  />
                </ComposedChart>
              </ResponsiveContainer>
            </Paper>
          </Grid>
        )}

        {/* Распределение по источникам */}
        {referralData.length > 0 && (
          <Grid item xs={12} md={4}>
            <Paper sx={{ p: 1.5, height: '100%' }}>
              <Typography variant="subtitle2" fontWeight="bold" gutterBottom sx={{ mb: 1 }}>
                Источники направления
              </Typography>
              <ResponsiveContainer width="100%" height={220}>
                <PieChart>
                  <Pie
                    data={referralData}
                    cx="50%"
                    cy="50%"
                    labelLine={false}
                    label={({ name, percent }) => percent > 0.05 ? `${(percent * 100).toFixed(0)}%` : ''}
                    outerRadius={70}
                    innerRadius={30}
                    fill="#8884d8"
                    dataKey="value"
                  >
                    {referralData.map((_, index) => (
                      <Cell key={`cell-${index}`} fill={COLORS[index % COLORS.length]} />
                    ))}
                  </Pie>
                  <Tooltip formatter={(value: number) => `${value} договоров`} />
                </PieChart>
              </ResponsiveContainer>
              <Box sx={{ mt: 1, display: 'flex', flexWrap: 'wrap', gap: 0.5, justifyContent: 'center' }}>
                {referralData.map((item, index) => (
                  <Chip
                    key={item.name}
                    label={`${item.name}: ${item.value}`}
                    size="small"
                    sx={{
                      bgcolor: COLORS[index % COLORS.length],
                      color: 'white',
                      fontSize: '0.7rem',
                      height: 20,
                    }}
                  />
                ))}
              </Box>
            </Paper>
          </Grid>
        )}

        {/* Распределение по группам инвалидности */}
        {disabilityData.length > 0 && (
          <Grid item xs={12} md={4}>
            <Paper sx={{ p: 1.5, height: '100%' }}>
              <Typography variant="subtitle2" fontWeight="bold" gutterBottom sx={{ mb: 1 }}>
                Группы инвалидности
              </Typography>
              <ResponsiveContainer width="100%" height={180}>
                <BarChart
                  data={disabilityData}
                  layout="vertical"
                  margin={{ top: 5, right: 10, left: 10, bottom: 5 }}
                >
                  <CartesianGrid strokeDasharray="3 3" stroke="#f0f0f0" />
                  <XAxis type="number" tick={{ fontSize: 10 }} />
                  <YAxis dataKey="name" type="category" tick={{ fontSize: 10 }} width={60} />
                  <Tooltip formatter={(value: number) => `${value} чел.`} />
                  <Bar dataKey="value" fill="#8884d8" radius={[0, 4, 4, 0]} />
                </BarChart>
              </ResponsiveContainer>
            </Paper>
          </Grid>
        )}

        {/* Распределение по типам договоров (если есть данные) */}
        {Object.keys(data.typeDistribution).length > 0 && (
          <Grid item xs={12} md={4}>
            <Paper sx={{ p: 1.5, height: '100%' }}>
              <Typography variant="subtitle2" fontWeight="bold" gutterBottom sx={{ mb: 1 }}>
                Распределение по типам
              </Typography>
              <Stack spacing={1}>
                {Object.entries(data.typeDistribution)
                  .sort(([, a], [, b]) => b - a)
                  .map(([key, value], index) => {
                    const total = Object.values(data.typeDistribution).reduce((sum, v) => sum + v, 0)
                    const percent = total > 0 ? Math.round((value / total) * 100) : 0
                    return (
                      <Box key={key}>
                        <Box sx={{ display: 'flex', justifyContent: 'space-between', mb: 0.5 }}>
                          <Typography variant="caption" fontWeight="medium">
                            {key}
                          </Typography>
                          <Typography variant="caption" color="text.secondary">
                            {value} ({percent}%)
                          </Typography>
                        </Box>
                        <Box
                          sx={{
                            height: 6,
                            bgcolor: 'grey.200',
                            borderRadius: 1,
                            overflow: 'hidden',
                          }}
                        >
                          <Box
                            sx={{
                              height: '100%',
                              width: `${percent}%`,
                              bgcolor: COLORS[index % COLORS.length],
                              transition: 'width 0.3s',
                            }}
                          />
                        </Box>
                      </Box>
                    )
                  })}
              </Stack>
            </Paper>
          </Grid>
        )}

        {/* Статистика по курсам */}
        <Grid item xs={12} md={4}>
          <Paper sx={{ p: 1.5, height: '100%' }}>
            <Typography variant="subtitle2" fontWeight="bold" gutterBottom sx={{ mb: 1 }}>
              Статистика курсов
            </Typography>
            <Stack spacing={1.5}>
              <Box>
                <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', mb: 0.5 }}>
                  <Typography variant="caption" color="text.secondary">
                    Первичные курсы
                  </Typography>
                  <Chip
                    label={`${summary.primaryCourses} (${metrics?.primaryPercent || 0}%)`}
                    size="small"
                    color="info"
                    sx={{ fontSize: '0.7rem', height: 22 }}
                  />
                </Box>
                <Box
                  sx={{
                    height: 8,
                    bgcolor: 'info.light',
                    borderRadius: 1,
                    overflow: 'hidden',
                  }}
                >
                  <Box
                    sx={{
                      height: '100%',
                      width: `${metrics?.primaryPercent || 0}%`,
                      bgcolor: 'info.main',
                      transition: 'width 0.3s',
                    }}
                  />
                </Box>
              </Box>
              <Divider />
              <Box>
                <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', mb: 0.5 }}>
                  <Typography variant="caption" color="text.secondary">
                    Повторные курсы
                  </Typography>
                  <Chip
                    label={`${summary.repeatCourses} (${metrics?.repeatPercent || 0}%)`}
                    size="small"
                    color="warning"
                    sx={{ fontSize: '0.7rem', height: 22 }}
                  />
                </Box>
                <Box
                  sx={{
                    height: 8,
                    bgcolor: 'warning.light',
                    borderRadius: 1,
                    overflow: 'hidden',
                  }}
                >
                  <Box
                    sx={{
                      height: '100%',
                      width: `${metrics?.repeatPercent || 0}%`,
                      bgcolor: 'warning.main',
                      transition: 'width 0.3s',
                    }}
                  />
                </Box>
              </Box>
              <Divider />
              <Box sx={{ pt: 0.5 }}>
                <Typography variant="caption" color="text.secondary" sx={{ display: 'block', mb: 0.5 }}>
                  Среднее количество договоров в месяц
                </Typography>
                <Typography variant="h6" color="primary">
                  {metrics?.avgPerMonth || 0}
                </Typography>
              </Box>
            </Stack>
          </Paper>
        </Grid>
      </Grid>
    </Box>
  )
}
