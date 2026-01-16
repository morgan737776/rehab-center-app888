import React, { useState } from 'react'
import {
  Box,
  Typography,
  Paper,
  Grid,
  Card,
  CardContent,
  TextField,
  Button,
  Table,
  TableBody,
  TableCell,
  TableContainer,
  TableHead,
  TableRow,
  Chip,
  Select,
  MenuItem,
  FormControl,
  InputLabel,
} from '@mui/material'
import { useQuery } from '@tanstack/react-query'
import { LoadingSpinner } from '@/components/common/LoadingSpinner'
import DateRangeIcon from '@mui/icons-material/DateRange'
import { api } from '@/services/api'

interface VisitsStatistics {
  totalVisits: number
  completedVisits: number
  cancelledVisits: number
  completionRate: number
  totalDistanceKm: number
  totalDurationMinutes: number
  averageDurationMinutes: number
  visitsByDay: Array<{
    date: string
    count: number
    completed: number
    totalDistance: number
  }>
  statisticsByBrigade: Array<{
    brigadeId: string
    brigadeName: string
    totalVisits: number
    completedVisits: number
    totalDistance: number
    averageDuration: number
  }>
}

interface BrigadeEfficiency {
  brigadeId: string
  brigadeName: string
  totalVisits: number
  totalDistance: number
  totalDuration: number
  averageVisitsPerDay: number
  efficiencyScore: number
}

interface ServicesStatistics {
  serviceId: string
  serviceName: string
  count: number
  totalDuration: number
  averageDuration: number
}

interface CostsStatistics {
  totalDistanceKm: number
  fuelCost: number
  personnelCost: number
  totalCost: number
  costPerVisit: number
}

const MobileRehabStatisticsPage = () => {
  const [dateFrom, setDateFrom] = useState<string>(
    new Date(new Date().getFullYear(), new Date().getMonth(), 1).toISOString().split('T')[0]
  )
  const [dateTo, setDateTo] = useState<string>(new Date().toISOString().split('T')[0])
  const [selectedBrigade, setSelectedBrigade] = useState<string>('')

  const { data: visitsStats, isLoading: visitsLoading } = useQuery<VisitsStatistics>({
    queryKey: ['mobile-rehab-statistics', 'visits', dateFrom, dateTo, selectedBrigade],
    queryFn: async () => {
      const params = new URLSearchParams()
      if (dateFrom) params.append('dateFrom', dateFrom)
      if (dateTo) params.append('dateTo', dateTo)
      if (selectedBrigade) params.append('brigadeId', selectedBrigade)
      const response = await api.get(`/mobile-rehab-statistics/visits?${params.toString()}`)
      return response.data
    },
  })

  const { data: efficiencyStats, isLoading: efficiencyLoading } = useQuery<BrigadeEfficiency[]>({
    queryKey: ['mobile-rehab-statistics', 'efficiency', dateFrom, dateTo],
    queryFn: async () => {
      const params = new URLSearchParams()
      if (dateFrom) params.append('dateFrom', dateFrom)
      if (dateTo) params.append('dateTo', dateTo)
      const response = await api.get(`/mobile-rehab-statistics/brigades/efficiency?${params.toString()}`)
      return response.data
    },
  })

  const { data: servicesStats, isLoading: servicesLoading } = useQuery<ServicesStatistics[]>({
    queryKey: ['mobile-rehab-statistics', 'services', dateFrom, dateTo],
    queryFn: async () => {
      const params = new URLSearchParams()
      if (dateFrom) params.append('dateFrom', dateFrom)
      if (dateTo) params.append('dateTo', dateTo)
      const response = await api.get(`/mobile-rehab-statistics/services?${params.toString()}`)
      return response.data
    },
  })

  const { data: costsStats, isLoading: costsLoading } = useQuery<CostsStatistics>({
    queryKey: ['mobile-rehab-statistics', 'costs', dateFrom, dateTo],
    queryFn: async () => {
      const params = new URLSearchParams()
      if (dateFrom) params.append('dateFrom', dateFrom)
      if (dateTo) params.append('dateTo', dateTo)
      const response = await api.get(`/mobile-rehab-statistics/costs?${params.toString()}`)
      return response.data
    },
  })

  if (visitsLoading || efficiencyLoading || servicesLoading || costsLoading) {
    return <LoadingSpinner />
  }

  return (
    <Box>
      <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', mb: 3 }}>
        <Typography variant="h4">Статистика мобильной реабилитации</Typography>
        <DateRangeIcon color="action" />
      </Box>

      {/* Фильтры */}
      <Paper sx={{ p: 2, mb: 3 }}>
        <Grid container spacing={2} alignItems="center">
          <Grid item xs={12} sm={3}>
            <TextField
              fullWidth
              label="Дата начала"
              type="date"
              value={dateFrom}
              onChange={(e) => setDateFrom(e.target.value)}
              InputLabelProps={{ shrink: true }}
            />
          </Grid>
          <Grid item xs={12} sm={3}>
            <TextField
              fullWidth
              label="Дата окончания"
              type="date"
              value={dateTo}
              onChange={(e) => setDateTo(e.target.value)}
              InputLabelProps={{ shrink: true }}
            />
          </Grid>
          <Grid item xs={12} sm={3}>
            <TextField
              fullWidth
              label="Бригада"
              value={selectedBrigade}
              onChange={(e) => setSelectedBrigade(e.target.value)}
              placeholder="Все бригады"
            />
          </Grid>
          <Grid item xs={12} sm={3}>
            <Button
              variant="outlined"
              fullWidth
              onClick={() => {
                setDateFrom('')
                setDateTo('')
                setSelectedBrigade('')
              }}
            >
              Сбросить
            </Button>
          </Grid>
        </Grid>
      </Paper>

      {/* Основная статистика */}
      {visitsStats && (
        <Grid container spacing={3} sx={{ mb: 3 }}>
          <Grid item xs={12} sm={6} md={3}>
            <Card>
              <CardContent>
                <Typography variant="h6" color="text.secondary">
                  Всего визитов
                </Typography>
                <Typography variant="h4">{visitsStats.totalVisits}</Typography>
              </CardContent>
            </Card>
          </Grid>
          <Grid item xs={12} sm={6} md={3}>
            <Card>
              <CardContent>
                <Typography variant="h6" color="text.secondary">
                  Завершено
                </Typography>
                <Typography variant="h4" color="success.main">
                  {visitsStats.completedVisits}
                </Typography>
                <Typography variant="caption" color="text.secondary">
                  {visitsStats.completionRate.toFixed(1)}% выполнения
                </Typography>
              </CardContent>
            </Card>
          </Grid>
          <Grid item xs={12} sm={6} md={3}>
            <Card>
              <CardContent>
                <Typography variant="h6" color="text.secondary">
                  Общее расстояние
                </Typography>
                <Typography variant="h4" color="primary.main">
                  {visitsStats.totalDistanceKm.toFixed(1)} км
                </Typography>
              </CardContent>
            </Card>
          </Grid>
          <Grid item xs={12} sm={6} md={3}>
            <Card>
              <CardContent>
                <Typography variant="h6" color="text.secondary">
                  Среднее время
                </Typography>
                <Typography variant="h4" color="info.main">
                  {visitsStats.averageDurationMinutes.toFixed(0)} мин
                </Typography>
              </CardContent>
            </Card>
          </Grid>
        </Grid>
      )}

      {/* Статистика по бригадам */}
      {visitsStats && visitsStats.statisticsByBrigade && visitsStats.statisticsByBrigade.length > 0 && (
        <Paper sx={{ p: 2, mb: 3 }}>
          <Typography variant="h6" gutterBottom>
            Статистика по бригадам
          </Typography>
          <TableContainer>
            <Table>
              <TableHead>
                <TableRow>
                  <TableCell>Бригада</TableCell>
                  <TableCell align="right">Всего визитов</TableCell>
                  <TableCell align="right">Завершено</TableCell>
                  <TableCell align="right">Расстояние (км)</TableCell>
                  <TableCell align="right">Ср. время (мин)</TableCell>
                </TableRow>
              </TableHead>
              <TableBody>
                {visitsStats.statisticsByBrigade.map((stat) => (
                  <TableRow key={stat.brigadeId}>
                    <TableCell>{stat.brigadeName}</TableCell>
                    <TableCell align="right">{stat.totalVisits}</TableCell>
                    <TableCell align="right">{stat.completedVisits}</TableCell>
                    <TableCell align="right">{stat.totalDistance.toFixed(1)}</TableCell>
                    <TableCell align="right">{stat.averageDuration.toFixed(0)}</TableCell>
                  </TableRow>
                ))}
              </TableBody>
            </Table>
          </TableContainer>
        </Paper>
      )}

      {/* Эффективность бригад */}
      {efficiencyStats && efficiencyStats.length > 0 && (
        <Paper sx={{ p: 2, mb: 3 }}>
          <Typography variant="h6" gutterBottom>
            Эффективность бригад
          </Typography>
          <TableContainer>
            <Table>
              <TableHead>
                <TableRow>
                  <TableCell>Бригада</TableCell>
                  <TableCell align="right">Визитов</TableCell>
                  <TableCell align="right">Расстояние (км)</TableCell>
                  <TableCell align="right">Ср. визитов/день</TableCell>
                  <TableCell align="right">Оценка</TableCell>
                </TableRow>
              </TableHead>
              <TableBody>
                {efficiencyStats.map((stat) => (
                  <TableRow key={stat.brigadeId}>
                    <TableCell>{stat.brigadeName}</TableCell>
                    <TableCell align="right">{stat.totalVisits}</TableCell>
                    <TableCell align="right">{stat.totalDistance.toFixed(1)}</TableCell>
                    <TableCell align="right">{stat.averageVisitsPerDay.toFixed(1)}</TableCell>
                    <TableCell align="right">
                      <Chip
                        label={(stat.efficiencyScore * 100).toFixed(0) + '%'}
                        color={stat.efficiencyScore > 0.7 ? 'success' : stat.efficiencyScore > 0.4 ? 'warning' : 'error'}
                        size="small"
                      />
                    </TableCell>
                  </TableRow>
                ))}
              </TableBody>
            </Table>
          </TableContainer>
        </Paper>
      )}

      {/* Затраты */}
      {costsStats && (
        <Paper sx={{ p: 2, mb: 3 }}>
          <Typography variant="h6" gutterBottom>
            Статистика затрат
          </Typography>
          <Grid container spacing={3}>
            <Grid item xs={12} sm={3}>
              <Card variant="outlined">
                <CardContent>
                  <Typography variant="subtitle2" color="text.secondary">
                    Топливо
                  </Typography>
                  <Typography variant="h5">{costsStats.fuelCost.toFixed(0)} ₽</Typography>
                </CardContent>
              </Card>
            </Grid>
            <Grid item xs={12} sm={3}>
              <Card variant="outlined">
                <CardContent>
                  <Typography variant="subtitle2" color="text.secondary">
                    Персонал
                  </Typography>
                  <Typography variant="h5">{costsStats.personnelCost.toFixed(0)} ₽</Typography>
                </CardContent>
              </Card>
            </Grid>
            <Grid item xs={12} sm={3}>
              <Card variant="outlined">
                <CardContent>
                  <Typography variant="subtitle2" color="text.secondary">
                    Всего
                  </Typography>
                  <Typography variant="h5" color="primary.main">
                    {costsStats.totalCost.toFixed(0)} ₽
                  </Typography>
                </CardContent>
              </Card>
            </Grid>
            <Grid item xs={12} sm={3}>
              <Card variant="outlined">
                <CardContent>
                  <Typography variant="subtitle2" color="text.secondary">
                    На визит
                  </Typography>
                  <Typography variant="h5" color="secondary.main">
                    {costsStats.costPerVisit.toFixed(0)} ₽
                  </Typography>
                </CardContent>
              </Card>
            </Grid>
          </Grid>
        </Paper>
      )}

      {/* Статистика по услугам */}
      {servicesStats && servicesStats.length > 0 && (
        <Paper sx={{ p: 2 }}>
          <Typography variant="h6" gutterBottom>
            Статистика по услугам
          </Typography>
          <TableContainer>
            <Table>
              <TableHead>
                <TableRow>
                  <TableCell>Услуга</TableCell>
                  <TableCell align="right">Количество</TableCell>
                  <TableCell align="right">Общее время (мин)</TableCell>
                  <TableCell align="right">Среднее время (мин)</TableCell>
                </TableRow>
              </TableHead>
              <TableBody>
                {servicesStats.map((stat) => (
                  <TableRow key={stat.serviceId}>
                    <TableCell>{stat.serviceName}</TableCell>
                    <TableCell align="right">{stat.count}</TableCell>
                    <TableCell align="right">{stat.totalDuration}</TableCell>
                    <TableCell align="right">{stat.averageDuration.toFixed(1)}</TableCell>
                  </TableRow>
                ))}
              </TableBody>
            </Table>
          </TableContainer>
        </Paper>
      )}
    </Box>
  )
}

export default MobileRehabStatisticsPage






