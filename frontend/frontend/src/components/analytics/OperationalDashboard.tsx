import React, { useState } from 'react'
import {
  Box,
  Typography,
  Paper,
  Grid,
  Card,
  CardContent,
  TextField,
  MenuItem,
  Button,
  Alert,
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
  Tooltip,
  Legend,
  ResponsiveContainer,
  Cell,
} from 'recharts'
import DownloadIcon from '@mui/icons-material/Download'
import RefreshIcon from '@mui/icons-material/Refresh'
import { AdvancedAnalyticsFeatures } from './AdvancedAnalyticsFeatures'

const COLORS = ['#0088FE', '#00C49F', '#FFBB28', '#FF8042', '#8884d8']

interface OperationalDashboardProps {
  startDate: Date
  endDate: Date
}

export const OperationalDashboard: React.FC<OperationalDashboardProps> = ({ startDate, endDate }) => {
  const [days, setDays] = useState(30)
  const [noShowPeriod, setNoShowPeriod] = useState<'week' | 'month'>('week')

  // Bed Occupancy Trend
  const { data: bedOccupancyData, isLoading: isLoadingBedOccupancy } = useQuery({
    queryKey: ['bed-occupancy-trend', days],
    queryFn: () => reportsAndAnalyticsService.getBedOccupancyTrend(days),
    staleTime: 5 * 60 * 1000,
  })

  // Waitlist Conversion
  const { data: waitlistData, isLoading: isLoadingWaitlist } = useQuery({
    queryKey: ['waitlist-conversion', startDate, endDate],
    queryFn: () => reportsAndAnalyticsService.getWaitlistConversion(startDate, endDate),
    staleTime: 5 * 60 * 1000,
  })

  // No-Show Rate
  const { data: noShowData, isLoading: isLoadingNoShow } = useQuery({
    queryKey: ['no-show-rate', startDate, endDate, noShowPeriod],
    queryFn: () => reportsAndAnalyticsService.getNoShowRate(startDate, endDate, noShowPeriod),
    staleTime: 5 * 60 * 1000,
  })

  const handleExport = async (format: 'excel' | 'pdf' | 'csv', reportType: string = 'operational') => {
    try {
      let blob: Blob
      let fileName: string
      const dateStr = new Date().toISOString().split('T')[0]
      
      if (format === 'csv') {
        const response = await fetch(
          `/api/reports-analytics/export/${reportType}/csv?startDate=${startDate.toISOString()}&endDate=${endDate.toISOString()}`,
          {
            headers: {
              'Authorization': `Bearer ${localStorage.getItem('accessToken')}`
            }
          }
        )
        blob = await response.blob()
        fileName = `operational-${dateStr}.csv`
      } else {
        blob = await reportsAndAnalyticsService.exportReport(reportType, startDate, endDate, format)
        fileName = `operational-${dateStr}.${format === 'pdf' ? 'pdf' : 'xlsx'}`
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

  if (isLoadingBedOccupancy || isLoadingWaitlist || isLoadingNoShow) {
    return <LoadingSpinner />
  }

  return (
    <Box sx={{ p: 3 }}>
        <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', mb: 3 }}>
        <Typography variant="h5" fontWeight="bold">
          Операционный дашборд
        </Typography>
        <Box sx={{ display: 'flex', gap: 1 }}>
          <Button
            variant="outlined"
            size="small"
            startIcon={<DownloadIcon />}
            onClick={() => handleExport('excel', 'operational')}
          >
            Excel
          </Button>
          <Button
            variant="outlined"
            size="small"
            startIcon={<DownloadIcon />}
            onClick={() => handleExport('pdf', 'operational')}
          >
            PDF
          </Button>
          <Button
            variant="outlined"
            size="small"
            startIcon={<DownloadIcon />}
            onClick={() => handleExport('csv', 'operational')}
          >
            CSV
          </Button>
        </Box>
      </Box>

      <Grid container spacing={3}>
        {/* Bed Occupancy Trend */}
        <Grid item xs={12}>
          <Paper sx={{ p: 3 }}>
            <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', mb: 2 }}>
              <Typography variant="h6">Динамика загрузки коек</Typography>
              <TextField
                select
                size="small"
                value={days}
                onChange={(e) => setDays(Number(e.target.value))}
                sx={{ minWidth: 120 }}
              >
                <MenuItem value={7}>7 дней</MenuItem>
                <MenuItem value={30}>30 дней</MenuItem>
                <MenuItem value={90}>90 дней</MenuItem>
              </TextField>
            </Box>
            {bedOccupancyData?.trend && (
              <ResponsiveContainer width="100%" height={300}>
                <LineChart data={bedOccupancyData.trend}>
                  <CartesianGrid strokeDasharray="3 3" />
                  <XAxis dataKey="Date" />
                  <YAxis domain={[0, 100]} />
                  <Tooltip />
                  <Legend />
                  <Line
                    type="monotone"
                    dataKey="OccupancyRate"
                    stroke="#8884d8"
                    strokeWidth={2}
                    name="Загрузка (%)"
                  />
                </LineChart>
              </ResponsiveContainer>
            )}
            {bedOccupancyData && (
              <Box sx={{ mt: 2, display: 'flex', gap: 2 }}>
                <Typography variant="body2">
                  Всего коек: <strong>{bedOccupancyData.totalBeds}</strong>
                </Typography>
                <Typography variant="body2">
                  Средняя загрузка: <strong>
                    {Math.round(
                      bedOccupancyData.trend.reduce((sum: number, item: any) => sum + item.OccupancyRate, 0) /
                        bedOccupancyData.trend.length
                    )}%
                  </strong>
                </Typography>
              </Box>
            )}
          </Paper>
        </Grid>

        {/* Waitlist Conversion Funnel */}
        <Grid item xs={12} md={6}>
          <Paper sx={{ p: 3 }}>
            <Typography variant="h6" sx={{ mb: 2 }}>
              Воронка конверсии
            </Typography>
            {waitlistData?.funnel && (
              <ResponsiveContainer width="100%" height={250}>
                <BarChart data={waitlistData.funnel} layout="vertical">
                  <CartesianGrid strokeDasharray="3 3" />
                  <XAxis type="number" domain={[0, 100]} />
                  <YAxis dataKey="Stage" type="category" width={120} />
                  <Tooltip />
                  <Bar dataKey="Percentage" fill="#8884d8" />
                </BarChart>
              </ResponsiveContainer>
            )}
            {waitlistData && (
              <Box sx={{ mt: 2 }}>
                <Typography variant="body2">
                  Общая конверсия: <strong>{waitlistData.conversionRates?.overallConversion}%</strong>
                </Typography>
                <Typography variant="body2" color="text.secondary">
                  Направления → Лист ожидания: {waitlistData.conversionRates?.referralToWaitlist}%
                </Typography>
                <Typography variant="body2" color="text.secondary">
                  Лист ожидания → Госпитализация: {waitlistData.conversionRates?.waitlistToAdmission}%
                </Typography>
              </Box>
            )}
          </Paper>
        </Grid>

        {/* No-Show Rate */}
        <Grid item xs={12} md={6}>
          <Paper sx={{ p: 3 }}>
            <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', mb: 2 }}>
              <Typography variant="h6">Процент пропущенных назначений</Typography>
              <TextField
                select
                size="small"
                value={noShowPeriod}
                onChange={(e) => setNoShowPeriod(e.target.value as 'week' | 'month')}
                sx={{ minWidth: 120 }}
              >
                <MenuItem value="week">По неделям</MenuItem>
                <MenuItem value="month">По месяцам</MenuItem>
              </TextField>
            </Box>
            {noShowData?.trend && (
              <ResponsiveContainer width="100%" height={250}>
                <BarChart data={noShowData.trend}>
                  <CartesianGrid strokeDasharray="3 3" />
                  <XAxis dataKey="Period" />
                  <YAxis domain={[0, 100]} />
                  <Tooltip />
                  <Legend />
                  <Bar dataKey="NoShowRate" fill="#FF8042" name="Процент пропусков (%)" />
                </BarChart>
              </ResponsiveContainer>
            )}
            {noShowData?.summary && (
              <Box sx={{ mt: 2 }}>
                <Alert severity={noShowData.summary.noShowRate > 20 ? 'warning' : 'info'}>
                  Общий процент пропусков: <strong>{noShowData.summary.noShowRate}%</strong>
                </Alert>
                <Typography variant="body2" sx={{ mt: 1 }}>
                  Всего назначений: {noShowData.summary.totalAppointments} | 
                  Завершено: {noShowData.summary.completed} | 
                  Отменено: {noShowData.summary.cancelled} | 
                  Не явились: {noShowData.summary.noShow}
                </Typography>
              </Box>
            )}
          </Paper>
        </Grid>

        {/* Advanced Features */}
        <Grid item xs={12}>
          <AdvancedAnalyticsFeatures startDate={startDate} endDate={endDate} />
        </Grid>
      </Grid>
    </Box>
  )
}

