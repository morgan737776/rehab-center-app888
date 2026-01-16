import React from 'react'
import {
  Box,
  Typography,
  Paper,
  Grid,
  Button,
  Table,
  TableBody,
  TableCell,
  TableContainer,
  TableHead,
  TableRow,
  Chip,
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
  Cell,
} from 'recharts'
import DownloadIcon from '@mui/icons-material/Download'

const COLORS = ['#0088FE', '#00C49F', '#FFBB28', '#FF8042', '#8884d8']

interface StaffPerformanceProps {
  startDate: Date
  endDate: Date
}

export const StaffPerformance: React.FC<StaffPerformanceProps> = ({ startDate, endDate }) => {
  // Burnout Indicator
  const { data: burnoutData, isLoading: isLoadingBurnout } = useQuery({
    queryKey: ['burnout-indicator', startDate, endDate],
    queryFn: () => reportsAndAnalyticsService.getBurnoutIndicator(startDate, endDate),
    staleTime: 5 * 60 * 1000,
  })

  // Staff Productivity
  const { data: productivityData, isLoading: isLoadingProductivity } = useQuery({
    queryKey: ['staff-productivity', startDate, endDate],
    queryFn: () => reportsAndAnalyticsService.getStaffProductivity(startDate, endDate),
    staleTime: 5 * 60 * 1000,
  })

  const handleExport = async (format: 'excel' | 'pdf' | 'csv', reportType: string = 'staff') => {
    try {
      let blob: Blob
      let fileName: string
      const dateStr = new Date().toISOString().split('T')[0]
      
      if (format === 'csv') {
        blob = await reportsAndAnalyticsService.exportToCsv(reportType, startDate, endDate)
        fileName = `staff-${dateStr}.csv`
      } else {
        blob = await reportsAndAnalyticsService.exportReport(reportType, startDate, endDate, format)
        fileName = `staff-${dateStr}.${format === 'pdf' ? 'pdf' : 'xlsx'}`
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

  const getRiskColor = (risk: string) => {
    switch (risk) {
      case 'Критический':
        return 'error'
      case 'Высокий':
        return 'warning'
      case 'Средний':
        return 'info'
      default:
        return 'success'
    }
  }

  if (isLoadingBurnout || isLoadingProductivity) {
    return <LoadingSpinner />
  }

  return (
    <Box sx={{ p: 3 }}>
      <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', mb: 3 }}>
        <Typography variant="h5" fontWeight="bold">
          Эффективность персонала
        </Typography>
        <Box sx={{ display: 'flex', gap: 1 }}>
          <Button
            variant="outlined"
            size="small"
            startIcon={<DownloadIcon />}
            onClick={() => handleExport('excel', 'productivity')}
          >
            Excel
          </Button>
          <Button
            variant="outlined"
            size="small"
            startIcon={<DownloadIcon />}
            onClick={() => handleExport('pdf', 'burnout-indicator')}
          >
            PDF
          </Button>
          <Button
            variant="outlined"
            size="small"
            startIcon={<DownloadIcon />}
            onClick={() => handleExport('csv', 'productivity')}
          >
            CSV
          </Button>
        </Box>
      </Box>

      <Grid container spacing={3}>
        {/* Burnout Indicator */}
        <Grid item xs={12}>
          <Paper sx={{ p: 3 }}>
            <Typography variant="h6" sx={{ mb: 2 }}>
              Индикатор выгорания персонала (Heatmap загрузки)
            </Typography>
            {burnoutData?.staffWorkload && (
              <ResponsiveContainer width="100%" height={400}>
                <BarChart
                  data={burnoutData.staffWorkload.slice(0, 20)}
                  layout="vertical"
                >
                  <CartesianGrid strokeDasharray="3 3" />
                  <XAxis type="number" domain={[0, 100]} />
                  <YAxis dataKey="StaffName" type="category" width={150} />
                  <Tooltip />
                  <Legend />
                  <Bar dataKey="UtilizationRate" name="Загрузка (%)">
                    {burnoutData.staffWorkload.slice(0, 20).map((entry: any, index: number) => {
                      const color = entry.UtilizationRate >= 90 ? '#FF6B6B' :
                                   entry.UtilizationRate >= 75 ? '#FFA500' :
                                   entry.UtilizationRate >= 60 ? '#FFD700' :
                                   entry.UtilizationRate >= 40 ? '#90EE90' : '#87CEEB'
                      return <Cell key={`cell-${index}`} fill={color} />
                    })}
                  </Bar>
                </BarChart>
              </ResponsiveContainer>
            )}
            {burnoutData?.summary && (
              <Box sx={{ mt: 2 }}>
                <Typography variant="body2">
                  Всего персонала: <strong>{burnoutData.summary.totalStaff}</strong> | 
                  Высокий риск: <strong style={{ color: '#FF6B6B' }}>{burnoutData.summary.highRiskCount}</strong> | 
                  Средний риск: <strong style={{ color: '#FFA500' }}>{burnoutData.summary.mediumRiskCount}</strong> | 
                  Низкий риск: <strong style={{ color: '#90EE90' }}>{burnoutData.summary.lowRiskCount}</strong>
                </Typography>
                <Typography variant="body2" sx={{ mt: 1 }}>
                  Средняя загрузка: <strong>{burnoutData.summary.averageUtilizationRate}%</strong>
                </Typography>
              </Box>
            )}
          </Paper>
        </Grid>

        {/* Productivity */}
        <Grid item xs={12}>
          <Paper sx={{ p: 3 }}>
            <Typography variant="h6" sx={{ mb: 2 }}>
              Продуктивность персонала
            </Typography>
            {productivityData?.productivity && (
              <ResponsiveContainer width="100%" height={300}>
                <BarChart data={productivityData.productivity.slice(0, 15)}>
                  <CartesianGrid strokeDasharray="3 3" />
                  <XAxis dataKey="StaffName" angle={-45} textAnchor="end" height={100} />
                  <YAxis />
                  <Tooltip />
                  <Legend />
                  <Bar dataKey="ProceduresPerShift" fill="#8884d8" name="Процедур на смену" />
                </BarChart>
              </ResponsiveContainer>
            )}
            {productivityData?.summary && (
              <Box sx={{ mt: 2 }}>
                <Typography variant="body2">
                  Средняя продуктивность: <strong>{productivityData.summary.averageProceduresPerShift}</strong> процедур на смену
                </Typography>
                <Typography variant="body2" color="text.secondary">
                  Активных сотрудников: {productivityData.summary.activeStaff} | 
                  Всего процедур: {productivityData.summary.totalProcedures}
                </Typography>
              </Box>
            )}
          </Paper>
        </Grid>

        {/* Staff Workload Table */}
        {burnoutData?.staffWorkload && (
          <Grid item xs={12}>
            <Paper sx={{ p: 3 }}>
              <Typography variant="h6" sx={{ mb: 2 }}>
                Детальная информация о загрузке персонала
              </Typography>
              <TableContainer>
                <Table size="small">
                  <TableHead>
                    <TableRow>
                      <TableCell>Сотрудник</TableCell>
                      <TableCell>Должность</TableCell>
                      <TableCell>Загружено часов</TableCell>
                      <TableCell>Доступно часов</TableCell>
                      <TableCell>Загрузка (%)</TableCell>
                      <TableCell>Риск выгорания</TableCell>
                      <TableCell>Назначений</TableCell>
                    </TableRow>
                  </TableHead>
                  <TableBody>
                    {burnoutData.staffWorkload.slice(0, 20).map((staff: any) => (
                      <TableRow key={staff.staffId}>
                        <TableCell>{staff.staffName}</TableCell>
                        <TableCell>{staff.position}</TableCell>
                        <TableCell>{staff.totalBookedHours}</TableCell>
                        <TableCell>{staff.availableHours}</TableCell>
                        <TableCell>
                          <strong>{staff.utilizationRate}%</strong>
                        </TableCell>
                        <TableCell>
                          <Chip
                            label={staff.burnoutRisk}
                            color={getRiskColor(staff.burnoutRisk) as any}
                            size="small"
                          />
                        </TableCell>
                        <TableCell>{staff.appointmentCount}</TableCell>
                      </TableRow>
                    ))}
                  </TableBody>
                </Table>
              </TableContainer>
            </Paper>
          </Grid>
        )}
      </Grid>
    </Box>
  )
}

