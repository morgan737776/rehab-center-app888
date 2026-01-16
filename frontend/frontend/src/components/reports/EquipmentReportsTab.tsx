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
import { api } from '@/services/api'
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
  LineChart,
  Line,
} from 'recharts'
import PrecisionManufacturingIcon from '@mui/icons-material/PrecisionManufacturing'
import BuildIcon from '@mui/icons-material/Build'
import CheckCircleIcon from '@mui/icons-material/CheckCircle'
import WarningIcon from '@mui/icons-material/Warning'

interface EquipmentReportsTabProps {
  startDate: string
  endDate: string
}

const COLORS = ['#0088FE', '#00C49F', '#FFBB28', '#FF8042', '#8884d8']

export const EquipmentReportsTab = ({ startDate, endDate }: EquipmentReportsTabProps) => {
  const { data: equipmentStats, isLoading: isLoadingStats } = useQuery({
    queryKey: ['reports-equipment-statistics', startDate, endDate],
    queryFn: () => reportsService.getEquipmentStatistics(new Date(startDate), new Date(endDate)),
  })

  const { data: resources, isLoading: isLoadingResources } = useQuery({
    queryKey: ['resources'],
    queryFn: async () => {
      try {
        const response = await api.get('/resources')
        return response.data
      } catch {
        return []
      }
    },
  })

  if (isLoadingStats || isLoadingResources) {
    return <LoadingSpinner />
  }

  const totalEquipment = resources?.length || 0
  const availableEquipment = resources?.filter((r: any) => r.status === 'Available').length || 0
  const inUseEquipment = resources?.filter((r: any) => r.status === 'InUse').length || 0
  const maintenanceEquipment = resources?.filter((r: any) => r.status === 'Maintenance').length || 0

  const utilizationRate = totalEquipment > 0 ? (inUseEquipment / totalEquipment) * 100 : 0
  const safeUtilizationRate = isNaN(utilizationRate) || !isFinite(utilizationRate) ? 0 : Math.max(0, Math.min(100, utilizationRate))

  // Данные для графиков
  const equipmentByType = (resources || []).reduce((acc: any, resource: any) => {
    if (!acc[resource.type]) {
      acc[resource.type] = { type: resource.type, total: 0, inUse: 0, maintenance: 0 }
    }
    acc[resource.type].total += 1
    if (resource.status === 'InUse') acc[resource.type].inUse += 1
    if (resource.status === 'Maintenance') acc[resource.type].maintenance += 1
    return acc
  }, {})

  const equipmentTypeData = Object.values(equipmentByType)

  const statusData = [
    { name: 'Доступно', value: availableEquipment },
    { name: 'Используется', value: inUseEquipment },
    { name: 'На обслуживании', value: maintenanceEquipment },
  ]

  return (
    <Box>
      <Typography variant="h5" gutterBottom sx={{ mb: 3 }}>
        Отчет по оборудованию
      </Typography>

      {/* Ключевые показатели */}
      <Grid container spacing={3} sx={{ mb: 4 }}>
        <Grid item xs={12} sm={6} md={3}>
          <Card>
            <CardContent>
              <Box sx={{ display: 'flex', alignItems: 'center', mb: 1 }}>
                <PrecisionManufacturingIcon sx={{ mr: 1, color: 'primary.main' }} />
                <Typography variant="body2" color="text.secondary">
                  Всего оборудования
                </Typography>
              </Box>
              <Typography variant="h4">{totalEquipment}</Typography>
              <Typography variant="caption" color="text.secondary">
                Единиц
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
                  Доступно
                </Typography>
              </Box>
              <Typography variant="h4">{availableEquipment}</Typography>
              <Box sx={{ mt: 1 }}>
                <LinearProgress
                  variant="determinate"
                  value={totalEquipment > 0 ? Math.max(0, Math.min(100, (availableEquipment / totalEquipment) * 100)) : 0}
                  color="success"
                  sx={{ height: 8, borderRadius: 4 }}
                />
              </Box>
            </CardContent>
          </Card>
        </Grid>

        <Grid item xs={12} sm={6} md={3}>
          <Card>
            <CardContent>
              <Box sx={{ display: 'flex', alignItems: 'center', mb: 1 }}>
                <BuildIcon sx={{ mr: 1, color: 'info.main' }} />
                <Typography variant="body2" color="text.secondary">
                  Используется
                </Typography>
              </Box>
              <Typography variant="h4">{inUseEquipment}</Typography>
              <Box sx={{ mt: 1 }}>
                <LinearProgress
                  variant="determinate"
                  value={safeUtilizationRate}
                  color={safeUtilizationRate > 80 ? 'warning' : 'primary'}
                  sx={{ height: 8, borderRadius: 4 }}
                />
                <Typography variant="caption" color="text.secondary" sx={{ mt: 0.5 }}>
                  {safeUtilizationRate.toFixed(1)}%
                </Typography>
              </Box>
            </CardContent>
          </Card>
        </Grid>

        <Grid item xs={12} sm={6} md={3}>
          <Card>
            <CardContent>
              <Box sx={{ display: 'flex', alignItems: 'center', mb: 1 }}>
                <WarningIcon sx={{ mr: 1, color: 'warning.main' }} />
                <Typography variant="body2" color="text.secondary">
                  На обслуживании
                </Typography>
              </Box>
              <Typography variant="h4">{maintenanceEquipment}</Typography>
              <Typography variant="caption" color="text.secondary">
                {totalEquipment > 0 ? ((maintenanceEquipment / totalEquipment) * 100).toFixed(1) : 0}% от общего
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
              Оборудование по типам
            </Typography>
            <ResponsiveContainer width="100%" height={400}>
              <BarChart data={equipmentTypeData}>
                <CartesianGrid strokeDasharray="3 3" />
                <XAxis dataKey="type" />
                <YAxis />
                <Tooltip />
                <Legend />
                <Bar dataKey="total" fill="#8884d8" name="Всего" />
                <Bar dataKey="inUse" fill="#82ca9d" name="Используется" />
                <Bar dataKey="maintenance" fill="#ffc658" name="На обслуживании" />
              </BarChart>
            </ResponsiveContainer>
          </Paper>
        </Grid>

        <Grid item xs={12} md={4}>
          <Paper sx={{ p: 2 }}>
            <Typography variant="h6" gutterBottom>
              Статус оборудования
            </Typography>
            <ResponsiveContainer width="100%" height={400}>
              <PieChart>
                <Pie
                  data={statusData}
                  cx="50%"
                  cy="50%"
                  labelLine={false}
                  label={({ name, value }) => `${name}: ${value}`}
                  outerRadius={100}
                  fill="#8884d8"
                  dataKey="value"
                >
                  {statusData.map((entry, index) => (
                    <Cell key={`cell-${index}`} fill={COLORS[index % COLORS.length]} />
                  ))}
                </Pie>
                <Tooltip />
              </PieChart>
            </ResponsiveContainer>
          </Paper>
        </Grid>

        {equipmentStats?.usageOverTime && (
          <Grid item xs={12}>
            <Paper sx={{ p: 2 }}>
              <Typography variant="h6" gutterBottom>
                Использование оборудования во времени
              </Typography>
              <ResponsiveContainer width="100%" height={300}>
                <LineChart data={equipmentStats.usageOverTime}>
                  <CartesianGrid strokeDasharray="3 3" />
                  <XAxis dataKey="date" />
                  <YAxis />
                  <Tooltip />
                  <Legend />
                  <Line
                    type="monotone"
                    dataKey="inUse"
                    stroke="#82ca9d"
                    name="Используется"
                    strokeWidth={2}
                  />
                  <Line
                    type="monotone"
                    dataKey="available"
                    stroke="#8884d8"
                    name="Доступно"
                    strokeWidth={2}
                  />
                  <Line
                    type="monotone"
                    dataKey="maintenance"
                    stroke="#ffc658"
                    name="На обслуживании"
                    strokeWidth={2}
                  />
                </LineChart>
              </ResponsiveContainer>
            </Paper>
          </Grid>
        )}
      </Grid>

      {/* Таблицы */}
      <Grid container spacing={3}>
        <Grid item xs={12}>
          <Paper>
            <Box sx={{ p: 2 }}>
              <Typography variant="h6">Детальная информация по оборудованию</Typography>
            </Box>
            <TableContainer>
              <Table>
                <TableHead>
                  <TableRow>
                    <TableCell>Название</TableCell>
                    <TableCell>Тип</TableCell>
                    <TableCell>Статус</TableCell>
                    <TableCell>Местоположение</TableCell>
                    <TableCell align="right">Использований за период</TableCell>
                    <TableCell align="right">Часов использования</TableCell>
                    <TableCell align="right">Процент использования</TableCell>
                  </TableRow>
                </TableHead>
                <TableBody>
                  {(resources || []).map((resource: any) => {
                    const usage = equipmentStats?.equipmentUsage?.find(
                      (u: any) => u.resourceId === resource.id
                    )
                    const usagePercentage = usage?.usagePercentage ?? 0
                    const safeUsagePercentage = isNaN(usagePercentage) || !isFinite(usagePercentage) ? 0 : Math.max(0, Math.min(100, usagePercentage))

                    return (
                      <TableRow key={resource.id}>
                        <TableCell>
                          <Typography variant="subtitle2" fontWeight="medium">
                            {resource.name}
                          </Typography>
                        </TableCell>
                        <TableCell>{resource.type}</TableCell>
                        <TableCell>
                          <Chip
                            label={
                              resource.status === 'Available'
                                ? 'Доступно'
                                : resource.status === 'InUse'
                                ? 'Используется'
                                : 'На обслуживании'
                            }
                            color={
                              resource.status === 'Available'
                                ? 'success'
                                : resource.status === 'InUse'
                                ? 'info'
                                : 'warning'
                            }
                            size="small"
                          />
                        </TableCell>
                        <TableCell>{resource.location || '-'}</TableCell>
                        <TableCell align="right">{usage?.usageCount || 0}</TableCell>
                        <TableCell align="right">{usage?.totalHours?.toFixed(1) || 0}</TableCell>
                        <TableCell align="right">
                          <Box sx={{ display: 'flex', alignItems: 'center', justifyContent: 'flex-end', gap: 1 }}>
                            <Typography variant="body2">
                              {safeUsagePercentage.toFixed(1)}%
                            </Typography>
                            <LinearProgress
                              variant="determinate"
                              value={safeUsagePercentage}
                              color={
                                safeUsagePercentage > 80
                                  ? 'success'
                                  : safeUsagePercentage > 50
                                  ? 'primary'
                                  : 'primary'
                              }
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
        </Grid>

        {equipmentStats?.maintenanceSchedule && equipmentStats.maintenanceSchedule.length > 0 && (
          <Grid item xs={12}>
            <Paper sx={{ p: 2 }}>
              <Typography variant="h6" gutterBottom>
                График обслуживания
              </Typography>
              <TableContainer>
                <Table size="small">
                  <TableHead>
                    <TableRow>
                      <TableCell>Оборудование</TableCell>
                      <TableCell>Последнее обслуживание</TableCell>
                      <TableCell>Следующее обслуживание</TableCell>
                      <TableCell>Статус</TableCell>
                    </TableRow>
                  </TableHead>
                  <TableBody>
                    {equipmentStats.maintenanceSchedule.map((item: any) => (
                      <TableRow key={item.resourceId}>
                        <TableCell>{item.resourceName}</TableCell>
                        <TableCell>
                          {item.lastMaintenance
                            ? new Date(item.lastMaintenance).toLocaleDateString('ru-RU')
                            : 'Не проводилось'}
                        </TableCell>
                        <TableCell>
                          {item.nextMaintenance
                            ? new Date(item.nextMaintenance).toLocaleDateString('ru-RU')
                            : 'Не запланировано'}
                        </TableCell>
                        <TableCell>
                          <Chip
                            label={item.status}
                            color={
                              item.status === 'Overdue'
                                ? 'error'
                                : item.status === 'Due Soon'
                                ? 'warning'
                                : 'success'
                            }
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
    </Box>
  )
}

