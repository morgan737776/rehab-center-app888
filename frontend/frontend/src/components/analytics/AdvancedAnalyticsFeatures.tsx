import React, { useState } from 'react'
import {
  Box,
  Typography,
  Paper,
  Grid,
  Button,
  TextField,
  MenuItem,
  Card,
  CardContent,
  Chip,
  Divider,
  Alert,
  Tabs,
  Tab,
  IconButton,
  Tooltip,
} from '@mui/material'
import { useQuery } from '@tanstack/react-query'
import { reportsAndAnalyticsService } from '@/services/reportsAndAnalytics.service'
import { LoadingSpinner } from '@/components/common/LoadingSpinner'
import {
  LineChart,
  Line,
  BarChart,
  Bar,
  XAxis,
  YAxis,
  CartesianGrid,
  Tooltip as RechartsTooltip,
  Legend,
  ResponsiveContainer,
} from 'recharts'
import TrendingUpIcon from '@mui/icons-material/TrendingUp'
import TrendingDownIcon from '@mui/icons-material/TrendingDown'
import RefreshIcon from '@mui/icons-material/Refresh'
import CompareArrowsIcon from '@mui/icons-material/CompareArrows'
import DownloadIcon from '@mui/icons-material/Download'

interface AdvancedAnalyticsFeaturesProps {
  startDate: Date
  endDate: Date
}

export const AdvancedAnalyticsFeatures: React.FC<AdvancedAnalyticsFeaturesProps> = ({ startDate, endDate }) => {
  const [comparisonTab, setComparisonTab] = useState(0)
  const [period1Start, setPeriod1Start] = useState<string>(
    new Date(Date.now() - 60 * 24 * 60 * 60 * 1000).toISOString().split('T')[0]
  )
  const [period1End, setPeriod1End] = useState<string>(
    new Date(Date.now() - 30 * 24 * 60 * 60 * 1000).toISOString().split('T')[0]
  )
  const [period2Start, setPeriod2Start] = useState<string>(
    new Date(Date.now() - 30 * 24 * 60 * 60 * 1000).toISOString().split('T')[0]
  )
  const [period2End, setPeriod2End] = useState<string>(
    new Date().toISOString().split('T')[0]
  )
  const [metricType, setMetricType] = useState<string>('all')

  // Real-time metrics
  const { data: realTimeData, isLoading: isLoadingRealTime, refetch: refetchRealTime } = useQuery({
    queryKey: ['realtime-metrics'],
    queryFn: () => reportsAndAnalyticsService.getRealTimeMetrics(),
    refetchInterval: 30000, // Обновление каждые 30 секунд
    staleTime: 0,
  })

  // Period comparison
  const { data: comparisonData, isLoading: isLoadingComparison } = useQuery({
    queryKey: ['period-comparison', period1Start, period1End, period2Start, period2End, metricType],
    queryFn: () =>
      reportsAndAnalyticsService.comparePeriods(
        new Date(period1Start),
        new Date(period1End),
        new Date(period2Start),
        new Date(period2End),
        metricType
      ),
    enabled: comparisonTab === 1,
    staleTime: 5 * 60 * 1000,
  })

  const handleExportComparison = async (format: 'excel' | 'pdf' | 'csv') => {
    try {
      // Экспорт данных сравнения
      const data = comparisonData
      const blob = new Blob([JSON.stringify(data, null, 2)], { type: 'application/json' })
      const url = window.URL.createObjectURL(blob)
      const a = document.createElement('a')
      a.href = url
      a.download = `period-comparison-${new Date().toISOString().split('T')[0]}.json`
      document.body.appendChild(a)
      a.click()
      window.URL.revokeObjectURL(url)
      document.body.removeChild(a)
    } catch (error) {
      console.error('Export error:', error)
      alert('Ошибка при экспорте')
    }
  }

  return (
    <Box sx={{ p: 3 }}>
      <Tabs value={comparisonTab} onChange={(_, v) => setComparisonTab(v)} sx={{ mb: 3 }}>
        <Tab label="Real-time метрики" />
        <Tab label="Сравнение периодов" />
      </Tabs>

      {comparisonTab === 0 && (
        <Grid container spacing={3}>
          <Grid item xs={12}>
            <Paper sx={{ p: 3 }}>
              <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', mb: 2 }}>
                <Typography variant="h6">Метрики в реальном времени</Typography>
                <Tooltip title="Обновить">
                  <IconButton onClick={() => refetchRealTime()} size="small">
                    <RefreshIcon />
                  </IconButton>
                </Tooltip>
              </Box>
              {isLoadingRealTime ? (
                <LoadingSpinner />
              ) : realTimeData ? (
                <Grid container spacing={2}>
                  <Grid item xs={12} md={3}>
                    <Card>
                      <CardContent>
                        <Typography variant="caption" color="text.secondary">
                          Назначений сегодня
                        </Typography>
                        <Typography variant="h4">{realTimeData.today?.appointmentsScheduled || 0}</Typography>
                        <Typography variant="caption" color="text.secondary">
                          Завершено: {realTimeData.today?.appointmentsCompleted || 0}
                        </Typography>
                      </CardContent>
                    </Card>
                  </Grid>
                  <Grid item xs={12} md={3}>
                    <Card>
                      <CardContent>
                        <Typography variant="caption" color="text.secondary">
                          В процессе
                        </Typography>
                        <Typography variant="h4" color="primary">
                          {realTimeData.today?.appointmentsInProgress || 0}
                        </Typography>
                      </CardContent>
                    </Card>
                  </Grid>
                  <Grid item xs={12} md={3}>
                    <Card>
                      <CardContent>
                        <Typography variant="caption" color="text.secondary">
                          Занято коек
                        </Typography>
                        <Typography variant="h4">{realTimeData.today?.occupiedBeds || 0}</Typography>
                      </CardContent>
                    </Card>
                  </Grid>
                  <Grid item xs={12} md={3}>
                    <Card>
                      <CardContent>
                        <Typography variant="caption" color="text.secondary">
                          Активных курсов
                        </Typography>
                        <Typography variant="h4" color="success.main">
                          {realTimeData.today?.activeCourses || 0}
                        </Typography>
                      </CardContent>
                    </Card>
                  </Grid>
                  <Grid item xs={12}>
                    <Alert severity="info">
                      Последнее обновление: {realTimeData.timestamp ? new Date(realTimeData.timestamp).toLocaleString('ru-RU') : 'Только что'}
                      {' | '}Обновление каждые 30 секунд
                    </Alert>
                  </Grid>
                </Grid>
              ) : (
                <Alert severity="warning">Нет данных для отображения</Alert>
              )}
            </Paper>
          </Grid>
        </Grid>
      )}

      {comparisonTab === 1 && (
        <Grid container spacing={3}>
          <Grid item xs={12}>
            <Paper sx={{ p: 3 }}>
              <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', mb: 3 }}>
                <Typography variant="h6">
                  <CompareArrowsIcon sx={{ mr: 1, verticalAlign: 'middle' }} />
                  Сравнение периодов
                </Typography>
                <Box sx={{ display: 'flex', gap: 1 }}>
                  <Button
                    variant="outlined"
                    size="small"
                    startIcon={<DownloadIcon />}
                    onClick={() => handleExportComparison('excel')}
                  >
                    Экспорт
                  </Button>
                </Box>
              </Box>

              <Grid container spacing={2} sx={{ mb: 3 }}>
                <Grid item xs={12} md={6}>
                  <Typography variant="subtitle2" gutterBottom>
                    Период 1
                  </Typography>
                  <Box sx={{ display: 'flex', gap: 1 }}>
                    <TextField
                      type="date"
                      label="Начало"
                      value={period1Start}
                      onChange={(e) => setPeriod1Start(e.target.value)}
                      size="small"
                      InputLabelProps={{ shrink: true }}
                    />
                    <TextField
                      type="date"
                      label="Конец"
                      value={period1End}
                      onChange={(e) => setPeriod1End(e.target.value)}
                      size="small"
                      InputLabelProps={{ shrink: true }}
                    />
                  </Box>
                </Grid>
                <Grid item xs={12} md={6}>
                  <Typography variant="subtitle2" gutterBottom>
                    Период 2
                  </Typography>
                  <Box sx={{ display: 'flex', gap: 1 }}>
                    <TextField
                      type="date"
                      label="Начало"
                      value={period2Start}
                      onChange={(e) => setPeriod2Start(e.target.value)}
                      size="small"
                      InputLabelProps={{ shrink: true }}
                    />
                    <TextField
                      type="date"
                      label="Конец"
                      value={period2End}
                      onChange={(e) => setPeriod2End(e.target.value)}
                      size="small"
                      InputLabelProps={{ shrink: true }}
                    />
                  </Box>
                </Grid>
                <Grid item xs={12}>
                  <TextField
                    select
                    label="Тип метрик"
                    value={metricType}
                    onChange={(e) => setMetricType(e.target.value)}
                    size="small"
                    sx={{ minWidth: 200 }}
                  >
                    <MenuItem value="all">Все метрики</MenuItem>
                    <MenuItem value="operational">Операционные</MenuItem>
                    <MenuItem value="clinical">Клинические</MenuItem>
                    <MenuItem value="staff">Персонал</MenuItem>
                  </TextField>
                </Grid>
              </Grid>

              {isLoadingComparison ? (
                <LoadingSpinner />
              ) : comparisonData?.comparison ? (
                <Box>
                  <Typography variant="subtitle1" gutterBottom sx={{ mt: 2 }}>
                    Результаты сравнения
                  </Typography>
                  {Object.entries(comparisonData.comparison).map(([key, value]: [string, any]) => (
                    <Card key={key} sx={{ mt: 2 }}>
                      <CardContent>
                        <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
                          <Typography variant="subtitle2">{key}</Typography>
                          <Chip
                            icon={value.changePercent > 0 ? <TrendingUpIcon /> : <TrendingDownIcon />}
                            label={`${value.changePercent > 0 ? '+' : ''}${value.changePercent.toFixed(2)}%`}
                            color={value.changePercent > 0 ? 'success' : value.changePercent < 0 ? 'error' : 'default'}
                            size="small"
                          />
                        </Box>
                        <Box sx={{ display: 'flex', gap: 2, mt: 1 }}>
                          <Typography variant="body2">
                            Период 1: <strong>{value.period1?.toFixed(2) || value.period1}</strong>
                          </Typography>
                          <Typography variant="body2">
                            Период 2: <strong>{value.period2?.toFixed(2) || value.period2}</strong>
                          </Typography>
                          <Typography variant="body2">
                            Изменение: <strong>{value.change?.toFixed(2) || value.change}</strong>
                          </Typography>
                        </Box>
                      </CardContent>
                    </Card>
                  ))}
                </Box>
              ) : (
                <Alert severity="info">Выберите периоды для сравнения</Alert>
              )}
            </Paper>
          </Grid>
        </Grid>
      )}
    </Box>
  )
}



