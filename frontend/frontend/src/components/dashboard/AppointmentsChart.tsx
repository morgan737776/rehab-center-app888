import { Card, CardContent, Typography, Box, ButtonGroup, Button, Stack, Chip } from '@mui/material'
import { useState } from 'react'
import { LineChart, Line, XAxis, YAxis, CartesianGrid, Tooltip, Legend, ResponsiveContainer, BarChart, Bar, AreaChart, Area } from 'recharts'
import TrendingUpIcon from '@mui/icons-material/TrendingUp'
import BarChartIcon from '@mui/icons-material/BarChart'
import ShowChartIcon from '@mui/icons-material/ShowChart'

interface AppointmentsChartProps {
  data: Array<{
    date: string
    scheduled: number
    completed: number
    cancelled: number
  }>
}

type ChartType = 'line' | 'bar' | 'area'

export const AppointmentsChart = ({ data }: AppointmentsChartProps) => {
  const [chartType, setChartType] = useState<ChartType>('line')

  const totalScheduled = data.reduce((sum, d) => sum + d.scheduled, 0)
  const totalCompleted = data.reduce((sum, d) => sum + d.completed, 0)
  const totalCancelled = data.reduce((sum, d) => sum + d.cancelled, 0)
  const completionRate = totalScheduled > 0 ? ((totalCompleted / totalScheduled) * 100).toFixed(1) : '0'

  return (
    <Card
      sx={{
        borderRadius: 2,
        boxShadow: '0 2px 8px rgba(0,0,0,0.06)',
        border: '1px solid',
        borderColor: 'divider',
        overflow: 'hidden',
      }}
    >
      <CardContent sx={{ p: 1.5, '&:last-child': { pb: 1.5 } }}>
        <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', mb: 1.5, flexWrap: 'wrap', gap: 1 }}>
          <Box>
            <Typography variant="subtitle1" sx={{ fontWeight: 700, mb: 0.75, fontSize: '0.95rem' }}>
              Динамика назначений
            </Typography>
            <Stack direction="row" spacing={0.5} sx={{ flexWrap: 'wrap', gap: 0.5 }}>
              <Chip 
                label={`Всего: ${totalScheduled}`} 
                size="small" 
                color="primary"
                sx={{ height: 20, fontSize: '0.7rem', minHeight: 20 }}
              />
              <Chip 
                label={`Завершено: ${totalCompleted}`} 
                size="small" 
                color="success"
                sx={{ height: 20, fontSize: '0.7rem', minHeight: 20 }}
              />
              <Chip 
                label={`Отменено: ${totalCancelled}`} 
                size="small" 
                color="error"
                sx={{ height: 20, fontSize: '0.7rem', minHeight: 20 }}
              />
              <Chip 
                label={`Успешность: ${completionRate}%`} 
                size="small" 
                color="info"
                sx={{ height: 20, fontSize: '0.7rem', minHeight: 20 }}
              />
            </Stack>
          </Box>
          <ButtonGroup variant="outlined" size="small" sx={{ height: 28 }}>
            <Button
              variant={chartType === 'line' ? 'contained' : 'outlined'}
              onClick={() => setChartType('line')}
              startIcon={<ShowChartIcon sx={{ fontSize: '1rem' }} />}
              sx={{ fontSize: '0.75rem', px: 1, py: 0.5 }}
            >
              Линия
            </Button>
            <Button
              variant={chartType === 'bar' ? 'contained' : 'outlined'}
              onClick={() => setChartType('bar')}
              startIcon={<BarChartIcon sx={{ fontSize: '1rem' }} />}
              sx={{ fontSize: '0.75rem', px: 1, py: 0.5 }}
            >
              Столбцы
            </Button>
            <Button
              variant={chartType === 'area' ? 'contained' : 'outlined'}
              onClick={() => setChartType('area')}
              startIcon={<TrendingUpIcon sx={{ fontSize: '1rem' }} />}
              sx={{ fontSize: '0.75rem', px: 1, py: 0.5 }}
            >
              Область
            </Button>
          </ButtonGroup>
        </Box>
        <ResponsiveContainer width="100%" height={250}>
          {chartType === 'line' ? (
            <LineChart data={data} margin={{ top: 5, right: 20, left: 0, bottom: 5 }}>
              <CartesianGrid strokeDasharray="3 3" stroke="#e0e0e0" />
              <XAxis dataKey="date" stroke="#666" />
              <YAxis stroke="#666" />
              <Tooltip
                contentStyle={{
                  backgroundColor: 'rgba(255, 255, 255, 0.95)',
                  border: '1px solid #e0e0e0',
                  borderRadius: 8,
                  boxShadow: '0 4px 12px rgba(0,0,0,0.1)',
                }}
              />
              <Legend />
              <Line
                type="monotone"
                dataKey="scheduled"
                stroke="#2563eb"
                strokeWidth={2}
                name="Запланировано"
                dot={{ fill: '#2563eb', r: 3 }}
                activeDot={{ r: 5 }}
              />
              <Line
                type="monotone"
                dataKey="completed"
                stroke="#10b981"
                strokeWidth={2}
                name="Завершено"
                dot={{ fill: '#10b981', r: 3 }}
                activeDot={{ r: 5 }}
              />
              <Line
                type="monotone"
                dataKey="cancelled"
                stroke="#ef4444"
                strokeWidth={2}
                name="Отменено"
                dot={{ fill: '#ef4444', r: 3 }}
                activeDot={{ r: 5 }}
              />
            </LineChart>
          ) : chartType === 'bar' ? (
            <BarChart data={data} margin={{ top: 5, right: 20, left: 0, bottom: 5 }}>
              <CartesianGrid strokeDasharray="3 3" stroke="#e0e0e0" />
              <XAxis dataKey="date" stroke="#666" />
              <YAxis stroke="#666" />
              <Tooltip
                contentStyle={{
                  backgroundColor: 'rgba(255, 255, 255, 0.95)',
                  border: '1px solid #e0e0e0',
                  borderRadius: 8,
                  boxShadow: '0 4px 12px rgba(0,0,0,0.1)',
                }}
              />
              <Legend />
              <Bar dataKey="scheduled" fill="#2563eb" name="Запланировано" radius={[4, 4, 0, 0]} />
              <Bar dataKey="completed" fill="#10b981" name="Завершено" radius={[4, 4, 0, 0]} />
              <Bar dataKey="cancelled" fill="#ef4444" name="Отменено" radius={[4, 4, 0, 0]} />
            </BarChart>
          ) : (
            <AreaChart data={data} margin={{ top: 5, right: 20, left: 0, bottom: 5 }}>
              <defs>
                <linearGradient id="colorScheduled" x1="0" y1="0" x2="0" y2="1">
                  <stop offset="5%" stopColor="#2563eb" stopOpacity={0.8} />
                  <stop offset="95%" stopColor="#2563eb" stopOpacity={0} />
                </linearGradient>
                <linearGradient id="colorCompleted" x1="0" y1="0" x2="0" y2="1">
                  <stop offset="5%" stopColor="#10b981" stopOpacity={0.8} />
                  <stop offset="95%" stopColor="#10b981" stopOpacity={0} />
                </linearGradient>
                <linearGradient id="colorCancelled" x1="0" y1="0" x2="0" y2="1">
                  <stop offset="5%" stopColor="#ef4444" stopOpacity={0.8} />
                  <stop offset="95%" stopColor="#ef4444" stopOpacity={0} />
                </linearGradient>
              </defs>
              <CartesianGrid strokeDasharray="3 3" stroke="#e0e0e0" />
              <XAxis dataKey="date" stroke="#666" />
              <YAxis stroke="#666" />
              <Tooltip
                contentStyle={{
                  backgroundColor: 'rgba(255, 255, 255, 0.95)',
                  border: '1px solid #e0e0e0',
                  borderRadius: 8,
                  boxShadow: '0 4px 12px rgba(0,0,0,0.1)',
                }}
              />
              <Legend />
              <Area
                type="monotone"
                dataKey="scheduled"
                stroke="#2563eb"
                fillOpacity={1}
                fill="url(#colorScheduled)"
                name="Запланировано"
              />
              <Area
                type="monotone"
                dataKey="completed"
                stroke="#10b981"
                fillOpacity={1}
                fill="url(#colorCompleted)"
                name="Завершено"
              />
              <Area
                type="monotone"
                dataKey="cancelled"
                stroke="#ef4444"
                fillOpacity={1}
                fill="url(#colorCancelled)"
                name="Отменено"
              />
            </AreaChart>
          )}
        </ResponsiveContainer>
      </CardContent>
    </Card>
  )
}
