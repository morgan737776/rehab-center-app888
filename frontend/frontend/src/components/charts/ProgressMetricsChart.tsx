import { Box, Typography, Paper } from '@mui/material'
import { LineChart, Line, BarChart, Bar, XAxis, YAxis, CartesianGrid, Tooltip, Legend, ResponsiveContainer } from 'recharts'


interface MetricData {
  id: string
  measurementDate: string
  metricType: string
  vasScore?: number
  sixMinuteWalkDistance?: number
  barthelIndex?: number
  fimScore?: number
  isBaseline: boolean
  isEndline: boolean
}

interface ProgressMetricsChartProps {
  metrics: MetricData[]
  metricType: 'vas' | '6mwt' | 'barthel' | 'fim'
}

export const ProgressMetricsChart = ({ metrics, metricType }: ProgressMetricsChartProps) => {
  const filteredMetrics = metrics
    .filter((m) => {
      switch (metricType) {
        case 'vas':
          return m.vasScore != null
        case '6mwt':
          return m.sixMinuteWalkDistance != null
        case 'barthel':
          return m.barthelIndex != null
        case 'fim':
          return m.fimScore != null
        default:
          return false
      }
    })
    .sort((a, b) => new Date(a.measurementDate).getTime() - new Date(b.measurementDate).getTime())

  if (filteredMetrics.length === 0) {
    return (
      <Paper sx={{ p: 3, textAlign: 'center' }}>
        <Typography color="text.secondary">Нет данных для построения графика</Typography>
      </Paper>
    )
  }

  const getMetricValue = (metric: MetricData): number => {
    switch (metricType) {
      case 'vas':
        return metric.vasScore ?? 0
      case '6mwt':
        return metric.sixMinuteWalkDistance ?? 0
      case 'barthel':
        return metric.barthelIndex ?? 0
      case 'fim':
        return metric.fimScore ?? 0
      default:
        return 0
    }
  }

  const getMetricLabel = (): string => {
    switch (metricType) {
      case 'vas':
        return 'VAS (0-10)'
      case '6mwt':
        return '6MWT (метры)'
      case 'barthel':
        return 'Индекс Бартел (0-100)'
      case 'fim':
        return 'FIM (18-126)'
      default:
        return ''
    }
  }

  const chartData = filteredMetrics.map((m) => ({
    date: new Date(m.measurementDate).toLocaleDateString('ru-RU', {
      day: '2-digit',
      month: '2-digit',
    }),
    value: getMetricValue(m),
    isBaseline: m.isBaseline,
    isEndline: m.isEndline,
    fullDate: m.measurementDate,
  }))

  const isBarChart = metricType === '6mwt' || metricType === 'barthel' || metricType === 'fim'

  const yAxisDomain = [
    metricType === 'fim' ? 18 : metricType === 'vas' ? 0 : metricType === 'barthel' ? 0 : 0,
    metricType === 'vas' ? 10 : metricType === 'barthel' ? 100 : metricType === 'fim' ? 126 : undefined,
  ]

  const CustomTooltip = ({ active, payload }: any) => {
    if (active && payload && payload.length) {
      const data = payload[0].payload
      return (
        <Paper sx={{ p: 1, bgcolor: 'background.paper', boxShadow: 3 }}>
          <Typography variant="body2">
            <strong>{getMetricLabel()}:</strong> {payload[0].value}
          </Typography>
          <Typography variant="caption" color="text.secondary">
            Дата: {data.fullDate ? new Date(data.fullDate).toLocaleDateString('ru-RU') : ''}
          </Typography>
          {data.isBaseline && (
            <Typography variant="caption" color="primary" display="block">
              Базовая метрика
            </Typography>
          )}
          {data.isEndline && (
            <Typography variant="caption" color="success.main" display="block">
              Конечная метрика
            </Typography>
          )}
        </Paper>
      )
    }
    return null
  }

  const ChartComponent = isBarChart ? BarChart : LineChart

  return (
    <Paper sx={{ p: 2 }}>
      <Typography variant="h6" gutterBottom>
        {getMetricLabel()}
      </Typography>
      <ResponsiveContainer width="100%" height={300}>
        <ChartComponent data={chartData}>
          <CartesianGrid strokeDasharray="3 3" />
          <XAxis dataKey="date" />
          <YAxis domain={yAxisDomain} />
          <Tooltip content={<CustomTooltip />} />
          <Legend />
          {isBarChart ? (
            <Bar dataKey="value" fill="#8884d8" name={getMetricLabel()} />
          ) : (
            <Line
              type="monotone"
              dataKey="value"
              stroke="#8884d8"
              strokeWidth={2}
              dot={{ r: 6 }}
              activeDot={{ r: 8 }}
              name={getMetricLabel()}
            />
          )}
        </ChartComponent>
      </ResponsiveContainer>
    </Paper>
  )
}

