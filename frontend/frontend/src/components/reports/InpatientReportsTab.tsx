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
import BedIcon from '@mui/icons-material/Bed'
import HotelIcon from '@mui/icons-material/Hotel'
import AccessTimeIcon from '@mui/icons-material/AccessTime'
import TrendingUpIcon from '@mui/icons-material/TrendingUp'

interface InpatientReportsTabProps {
  startDate: string
  endDate: string
}

const COLORS = ['#0088FE', '#00C49F', '#FFBB28', '#FF8042', '#8884d8']

export const InpatientReportsTab = ({ startDate, endDate }: InpatientReportsTabProps) => {
  const { data: bedStats, isLoading: isLoadingBedStats } = useQuery({
    queryKey: ['reports-bed-statistics', startDate, endDate],
    queryFn: () => reportsService.getBedStatistics(new Date(startDate), new Date(endDate)),
  })

  const { data: detailedStats, isLoading: isLoadingDetailed } = useQuery({
    queryKey: ['reports-inpatient-detailed', startDate, endDate],
    queryFn: () => reportsService.getDetailedBedStatistics(new Date(startDate), new Date(endDate)),
    enabled: !!bedStats,
  })

  if (isLoadingBedStats || isLoadingDetailed) {
    return <LoadingSpinner />
  }

  if (!bedStats) {
    return (
      <Box>
        <Alert severity="info">Нет данных для отображения</Alert>
      </Box>
    )
  }

  // Подготовка данных для графиков
  const wardData = bedStats.byWard.map((ward) => ({
    name: ward.wardName,
    admissions: ward.totalAdmissions,
    avgStay: Math.round(ward.averageLengthOfStay * 10) / 10,
  }))

  const pieData = bedStats.byWard.map((ward) => ({
    name: ward.wardName,
    value: ward.totalAdmissions,
  }))

  const totalBeds = bedStats.byWard.length > 0 
    ? bedStats.byWard.reduce((sum, w) => sum + (detailedStats?.bedsByWard?.find((b: any) => b.wardName === w.wardName)?.totalBeds || 0), 0)
    : 0

  const occupancyRate = totalBeds > 0 ? (bedStats.currentOccupancy / totalBeds) * 100 : 0
  const safeOccupancyRate = isNaN(occupancyRate) || !isFinite(occupancyRate) ? 0 : Math.max(0, Math.min(100, occupancyRate))

  return (
    <Box>
      <Typography variant="h5" gutterBottom sx={{ mb: 3 }}>
        Отчет по стационару
      </Typography>

      {/* Ключевые показатели */}
      <Grid container spacing={3} sx={{ mb: 4 }}>
        <Grid item xs={12} sm={6} md={3}>
          <Card>
            <CardContent>
              <Box sx={{ display: 'flex', alignItems: 'center', mb: 1 }}>
                <HotelIcon sx={{ mr: 1, color: 'primary.main' }} />
                <Typography variant="body2" color="text.secondary">
                  Всего заселений
                </Typography>
              </Box>
              <Typography variant="h4">{bedStats.totalAdmissions}</Typography>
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
                <BedIcon sx={{ mr: 1, color: 'success.main' }} />
                <Typography variant="body2" color="text.secondary">
                  Текущая занятость
                </Typography>
              </Box>
              <Typography variant="h4">{bedStats.currentOccupancy}</Typography>
              <Box sx={{ mt: 1 }}>
                <LinearProgress
                  variant="determinate"
                  value={safeOccupancyRate}
                  color={safeOccupancyRate > 85 ? 'error' : safeOccupancyRate > 70 ? 'warning' : 'success'}
                  sx={{ height: 8, borderRadius: 4 }}
                />
                <Typography variant="caption" color="text.secondary" sx={{ mt: 0.5 }}>
                  {safeOccupancyRate.toFixed(1)}% занято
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
                  Средний срок пребывания
                </Typography>
              </Box>
              <Typography variant="h4">
                {Math.round(bedStats.averageLengthOfStay * 10) / 10}
              </Typography>
              <Typography variant="caption" color="text.secondary">
                дней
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
                  Оборот коек
                </Typography>
              </Box>
              <Typography variant="h4">
                {Math.round(bedStats.bedTurnover * 10) / 10}
              </Typography>
              <Typography variant="caption" color="text.secondary">
                раз за период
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
              Заселения по палатам
            </Typography>
            <ResponsiveContainer width="100%" height={300}>
              <BarChart data={wardData}>
                <CartesianGrid strokeDasharray="3 3" />
                <XAxis dataKey="name" />
                <YAxis />
                <Tooltip />
                <Legend />
                <Bar dataKey="admissions" fill="#8884d8" name="Заселения" />
              </BarChart>
            </ResponsiveContainer>
          </Paper>
        </Grid>

        <Grid item xs={12} md={4}>
          <Paper sx={{ p: 2 }}>
            <Typography variant="h6" gutterBottom>
              Распределение по палатам
            </Typography>
            <ResponsiveContainer width="100%" height={300}>
              <PieChart>
                <Pie
                  data={pieData}
                  cx="50%"
                  cy="50%"
                  labelLine={false}
                  label={({ name, percent }) => `${name}: ${(percent * 100).toFixed(0)}%`}
                  outerRadius={80}
                  fill="#8884d8"
                  dataKey="value"
                >
                  {pieData.map((entry, index) => (
                    <Cell key={`cell-${index}`} fill={COLORS[index % COLORS.length]} />
                  ))}
                </Pie>
                <Tooltip />
              </PieChart>
            </ResponsiveContainer>
          </Paper>
        </Grid>

        {detailedStats?.dailyOccupancy && (
          <Grid item xs={12}>
            <Paper sx={{ p: 2 }}>
              <Typography variant="h6" gutterBottom>
                Динамика занятости
              </Typography>
              <ResponsiveContainer width="100%" height={300}>
                <LineChart data={detailedStats.dailyOccupancy}>
                  <CartesianGrid strokeDasharray="3 3" />
                  <XAxis dataKey="date" />
                  <YAxis />
                  <Tooltip />
                  <Legend />
                  <Line
                    type="monotone"
                    dataKey="occupied"
                    stroke="#8884d8"
                    name="Занято коек"
                    strokeWidth={2}
                  />
                  <Line
                    type="monotone"
                    dataKey="available"
                    stroke="#82ca9d"
                    name="Свободно коек"
                    strokeWidth={2}
                  />
                </LineChart>
              </ResponsiveContainer>
            </Paper>
          </Grid>
        )}
      </Grid>

      {/* Детальная таблица */}
      <Paper sx={{ mt: 3 }}>
        <Box sx={{ p: 2 }}>
          <Typography variant="h6">Статистика по палатам</Typography>
        </Box>
        <TableContainer>
          <Table>
            <TableHead>
              <TableRow>
                <TableCell>Палата</TableCell>
                <TableCell align="right">Всего коек</TableCell>
                <TableCell align="right">Занято</TableCell>
                <TableCell align="right">Свободно</TableCell>
                <TableCell align="right">Заселений</TableCell>
                <TableCell align="right">Средний срок пребывания (дней)</TableCell>
                <TableCell align="right">Оборот коек</TableCell>
                <TableCell align="right">Процент занятости</TableCell>
              </TableRow>
            </TableHead>
            <TableBody>
              {bedStats.byWard.map((ward) => {
                const wardDetails = detailedStats?.bedsByWard?.find(
                  (w: any) => w.wardName === ward.wardName
                )
                const totalBeds = wardDetails?.totalBeds || 0
                const occupied = wardDetails?.occupied || 0
                const available = totalBeds - occupied
                const occupancyRate = totalBeds > 0 ? (occupied / totalBeds) * 100 : 0
                const safeWardOccupancyRate = isNaN(occupancyRate) || !isFinite(occupancyRate) ? 0 : Math.max(0, Math.min(100, occupancyRate))

                return (
                  <TableRow key={ward.wardName}>
                    <TableCell>
                      <Typography variant="subtitle2" fontWeight="medium">
                        {ward.wardName}
                      </Typography>
                    </TableCell>
                    <TableCell align="right">{totalBeds}</TableCell>
                    <TableCell align="right">
                      <Chip
                        label={occupied}
                        color={occupied > 0 ? 'success' : 'primary'}
                        size="small"
                      />
                    </TableCell>
                    <TableCell align="right">
                      <Chip label={available} color="primary" size="small" />
                    </TableCell>
                    <TableCell align="right">{ward.totalAdmissions}</TableCell>
                    <TableCell align="right">
                      {Math.round(ward.averageLengthOfStay * 10) / 10}
                    </TableCell>
                    <TableCell align="right">
                      {wardDetails?.turnover?.toFixed(1) || '0.0'}
                    </TableCell>
                    <TableCell align="right">
                      <Box sx={{ display: 'flex', alignItems: 'center', justifyContent: 'flex-end', gap: 1 }}>
                        <Typography variant="body2">
                          {safeWardOccupancyRate.toFixed(1)}%
                        </Typography>
                        <LinearProgress
                          variant="determinate"
                          value={safeWardOccupancyRate}
                          color={safeWardOccupancyRate > 85 ? 'error' : safeWardOccupancyRate > 70 ? 'warning' : 'success'}
                          sx={{ width: 60, height: 6, borderRadius: 3 }}
                        />
                      </Box>
                    </TableCell>
                  </TableRow>
                )
              })}
            </TableBody>
          </Table>
        </TableContainer>
      </Paper>

      {/* Дополнительная информация */}
      {detailedStats && (
        <Grid container spacing={3} sx={{ mt: 2 }}>
          {detailedStats.dischargeReasons && (
            <Grid item xs={12} md={6}>
              <Paper sx={{ p: 2 }}>
                <Typography variant="h6" gutterBottom>
                  Причины выписки
                </Typography>
                <TableContainer>
                  <Table size="small">
                    <TableHead>
                      <TableRow>
                        <TableCell>Причина</TableCell>
                        <TableCell align="right">Количество</TableCell>
                      </TableRow>
                    </TableHead>
                    <TableBody>
                      {detailedStats.dischargeReasons.map((item: any) => (
                        <TableRow key={item.reason}>
                          <TableCell>{item.reason}</TableCell>
                          <TableCell align="right">{item.count}</TableCell>
                        </TableRow>
                      ))}
                    </TableBody>
                  </Table>
                </TableContainer>
              </Paper>
            </Grid>
          )}

          {detailedStats.lengthOfStayDistribution && (
            <Grid item xs={12} md={6}>
              <Paper sx={{ p: 2 }}>
                <Typography variant="h6" gutterBottom>
                  Распределение сроков пребывания
                </Typography>
                <TableContainer>
                  <Table size="small">
                    <TableHead>
                      <TableRow>
                        <TableCell>Период</TableCell>
                        <TableCell align="right">Количество пациентов</TableCell>
                      </TableRow>
                    </TableHead>
                    <TableBody>
                      {detailedStats.lengthOfStayDistribution.map((item: any) => (
                        <TableRow key={item.range}>
                          <TableCell>{item.range}</TableCell>
                          <TableCell align="right">{item.count}</TableCell>
                        </TableRow>
                      ))}
                    </TableBody>
                  </Table>
                </TableContainer>
              </Paper>
            </Grid>
          )}
        </Grid>
      )}
    </Box>
  )
}

