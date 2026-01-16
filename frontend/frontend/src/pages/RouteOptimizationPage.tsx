import React, { useState } from 'react'
import { useNavigate } from 'react-router-dom'
import {
  Box,
  Typography,
  Paper,
  Button,
  Grid,
  Card,
  CardContent,
  TextField,
  Alert,
  Table,
  TableBody,
  TableCell,
  TableContainer,
  TableHead,
  TableRow,
  Chip,
  Dialog,
  DialogTitle,
  DialogContent,
  DialogActions,
  IconButton,
  MenuItem,
} from '@mui/material'
import { useQuery, useQueryClient } from '@tanstack/react-query'
import { routeOptimizationService, RouteOptimizationDto } from '@/services/routeOptimization.service'
import { mobileBrigadesService } from '@/services/mobileBrigades.service'
import { mobileVisitsService } from '@/services/mobileVisits.service'
import { lazy, Suspense } from 'react'
import { LoadingSpinner } from '@/components/common/LoadingSpinner'

const MapView = lazy(() => import('@/components/mobile-rehab/MapView').then(m => ({ default: m.MapView })))
import RouteIcon from '@mui/icons-material/Route'
import PlayArrowIcon from '@mui/icons-material/PlayArrow'
import VisibilityIcon from '@mui/icons-material/Visibility'
import CheckCircleIcon from '@mui/icons-material/CheckCircle'
import OptimizeIcon from '@mui/icons-material/Tune'

const RouteOptimizationPage = () => {
  const navigate = useNavigate()
  const queryClient = useQueryClient()
  const [selectedBrigadeId, setSelectedBrigadeId] = useState<string>('')
  const [optimizationDate, setOptimizationDate] = useState<string>(
    new Date().toISOString().split('T')[0]
  )
  const [detailDialogOpen, setDetailDialogOpen] = useState(false)
  const [selectedOptimization, setSelectedOptimization] = useState<RouteOptimizationDto | null>(null)

  const { data: brigades = [] } = useQuery({
    queryKey: ['mobile-brigades'],
    queryFn: () => mobileBrigadesService.getAll(true),
  })

  const { data: visits = [] } = useQuery({
    queryKey: ['mobile-visits', selectedBrigadeId, optimizationDate],
    queryFn: () =>
      mobileVisitsService.getAll({
        brigadeId: selectedBrigadeId || undefined,
        dateFrom: optimizationDate,
        dateTo: optimizationDate,
      }),
    enabled: !!selectedBrigadeId && !!optimizationDate,
  })

  const { data: optimizations = [] } = useQuery<RouteOptimizationDto[]>({
    queryKey: ['route-optimizations', selectedBrigadeId],
    queryFn: () => routeOptimizationService.getOptimizations(selectedBrigadeId),
    enabled: !!selectedBrigadeId,
  })

  const { data: optimizationDetail } = useQuery({
    queryKey: ['route-optimization', selectedOptimization?.id],
    queryFn: () => routeOptimizationService.getOptimization(selectedOptimization!.id),
    enabled: !!selectedOptimization && detailDialogOpen,
  })

  const handleOptimize = async () => {
    if (!selectedBrigadeId || !optimizationDate) {
      alert('Выберите бригаду и дату')
      return
    }

    try {
      await routeOptimizationService.optimizeRouteForDay(
        selectedBrigadeId,
        new Date(optimizationDate)
      )
      queryClient.invalidateQueries({ queryKey: ['route-optimizations', selectedBrigadeId] })
      alert('Маршрут оптимизирован!')
    } catch (error) {
      console.error('Ошибка оптимизации:', error)
      alert('Ошибка оптимизации маршрута')
    }
  }

  const handleViewDetails = (optimization: RouteOptimizationDto) => {
    setSelectedOptimization(optimization)
    setDetailDialogOpen(true)
  }

  const handleApplyOptimization = async (id: string) => {
    try {
      await routeOptimizationService.applyOptimization(id)
      queryClient.invalidateQueries({ queryKey: ['route-optimizations', selectedBrigadeId] })
      queryClient.invalidateQueries({ queryKey: ['mobile-visits', selectedBrigadeId] })
      alert('Оптимизация применена!')
    } catch (error) {
      console.error('Ошибка применения оптимизации:', error)
      alert('Ошибка применения оптимизации')
    }
  }

  const getStatusColor = (status: string) => {
    switch (status) {
      case 'Optimized':
        return 'success'
      case 'Applied':
        return 'info'
      case 'Pending':
        return 'warning'
      case 'Failed':
        return 'error'
      default:
        return 'default'
    }
  }

  return (
    <Box>
      <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', mb: 3 }}>
        <Typography variant="h4">Оптимизация маршрутов</Typography>
        <Button
          variant="contained"
          startIcon={<OptimizeIcon />}
          onClick={handleOptimize}
          disabled={!selectedBrigadeId || !optimizationDate}
        >
          Оптимизировать маршрут
        </Button>
      </Box>

      {/* Фильтры */}
      <Paper sx={{ p: 2, mb: 3 }}>
        <Grid container spacing={2}>
          <Grid item xs={12} sm={6}>
            <TextField
              select
              fullWidth
              label="Мобильная бригада"
              value={selectedBrigadeId}
              onChange={(e) => setSelectedBrigadeId(e.target.value)}
            >
              {brigades.map((brigade) => (
                <MenuItem key={brigade.id} value={brigade.id}>
                  {brigade.name}
                </MenuItem>
              ))}
            </TextField>
          </Grid>
          <Grid item xs={12} sm={6}>
            <TextField
              fullWidth
              label="Дата"
              type="date"
              value={optimizationDate}
              onChange={(e) => setOptimizationDate(e.target.value)}
              InputLabelProps={{ shrink: true }}
            />
          </Grid>
        </Grid>
      </Paper>

      {/* Информация о визитах */}
      {selectedBrigadeId && visits.length > 0 && (
        <Paper sx={{ p: 2, mb: 3 }}>
          <Typography variant="h6" gutterBottom>
            Визиты на выбранную дату
          </Typography>
          <Typography variant="body2" color="text.secondary">
            Найдено визитов: {visits.length}
          </Typography>
          {visits.length >= 2 && (
            <Alert severity="info" sx={{ mt: 2 }}>
              Для оптимизации маршрута требуется минимум 2 визита. Найдено: {visits.length}
            </Alert>
          )}
        </Paper>
      )}

      {/* История оптимизаций */}
      {selectedBrigadeId && (
        <Paper sx={{ p: 2 }}>
          <Typography variant="h6" gutterBottom>
            История оптимизаций
          </Typography>
          {optimizations.length > 0 ? (
            <TableContainer>
              <Table>
                <TableHead>
                  <TableRow>
                    <TableCell>Дата оптимизации</TableCell>
                    <TableCell>Дата маршрута</TableCell>
                    <TableCell>Расстояние (км)</TableCell>
                    <TableCell>Время (мин)</TableCell>
                    <TableCell>Стоимость</TableCell>
                    <TableCell>Визитов</TableCell>
                    <TableCell>Статус</TableCell>
                    <TableCell>Эффективность</TableCell>
                    <TableCell>Действия</TableCell>
                  </TableRow>
                </TableHead>
                <TableBody>
                  {optimizations.map((opt) => (
                    <TableRow key={opt.id}>
                      <TableCell>
                        {new Date(opt.optimizationDate).toLocaleDateString('ru-RU')}
                      </TableCell>
                      <TableCell>
                        {new Date(opt.scheduledDate).toLocaleDateString('ru-RU')}
                      </TableCell>
                      <TableCell>{opt.totalDistanceKm.toFixed(1)}</TableCell>
                      <TableCell>{opt.totalDurationMinutes}</TableCell>
                      <TableCell>{opt.estimatedCost} ₽</TableCell>
                      <TableCell>{opt.visitsCount}</TableCell>
                      <TableCell>
                        <Chip
                          label={opt.status}
                          color={getStatusColor(opt.status)}
                          size="small"
                        />
                      </TableCell>
                      <TableCell>
                        {opt.efficiencyScore
                          ? `${(opt.efficiencyScore * 100).toFixed(0)}%`
                          : '-'}
                      </TableCell>
                      <TableCell>
                        <IconButton
                          size="small"
                          onClick={() => handleViewDetails(opt)}
                        >
                          <VisibilityIcon />
                        </IconButton>
                        {opt.status === 'Optimized' && (
                          <IconButton
                            size="small"
                            onClick={() => handleApplyOptimization(opt.id)}
                            color="primary"
                          >
                            <PlayArrowIcon />
                          </IconButton>
                        )}
                      </TableCell>
                    </TableRow>
                  ))}
                </TableBody>
              </Table>
            </TableContainer>
          ) : (
            <Alert severity="info">
              Нет оптимизаций для выбранной бригады
            </Alert>
          )}
        </Paper>
      )}

      {/* Диалог деталей оптимизации */}
      <Dialog
        open={detailDialogOpen}
        onClose={() => setDetailDialogOpen(false)}
        maxWidth="md"
        fullWidth
      >
        <DialogTitle>Детали оптимизации маршрута</DialogTitle>
        <DialogContent>
          {optimizationDetail && (
            <Box sx={{ mt: 2 }}>
              <Grid container spacing={2} sx={{ mb: 3 }}>
                <Grid item xs={6}>
                  <Typography variant="subtitle2" color="text.secondary">
                    Расстояние
                  </Typography>
                  <Typography variant="h6">
                    {optimizationDetail.totalDistanceKm.toFixed(1)} км
                  </Typography>
                </Grid>
                <Grid item xs={6}>
                  <Typography variant="subtitle2" color="text.secondary">
                    Время в пути
                  </Typography>
                  <Typography variant="h6">
                    {optimizationDetail.totalDurationMinutes} мин
                  </Typography>
                </Grid>
                <Grid item xs={6}>
                  <Typography variant="subtitle2" color="text.secondary">
                    Стоимость
                  </Typography>
                  <Typography variant="h6">{optimizationDetail.estimatedCost} ₽</Typography>
                </Grid>
                <Grid item xs={6}>
                  <Typography variant="subtitle2" color="text.secondary">
                    Эффективность
                  </Typography>
                  <Typography variant="h6">
                    {optimizationDetail.efficiencyScore
                      ? `${(optimizationDetail.efficiencyScore * 100).toFixed(0)}%`
                      : '-'}
                  </Typography>
                </Grid>
              </Grid>

              {optimizationDetail.optimizedRoute && optimizationDetail.optimizedRoute.length > 0 && (
                <Box sx={{ mb: 3 }}>
                  <Typography variant="h6" gutterBottom>
                    Оптимизированный маршрут
                  </Typography>
                  <TableContainer>
                    <Table size="small">
                      <TableHead>
                        <TableRow>
                          <TableCell>№</TableCell>
                          <TableCell>Адрес</TableCell>
                          <TableCell>Время</TableCell>
                        </TableRow>
                      </TableHead>
                      <TableBody>
                        {optimizationDetail.optimizedRoute.map((point: any, index: number) => (
                          <TableRow key={point.id || index}>
                            <TableCell>{index + 1}</TableCell>
                            <TableCell>{point.address}</TableCell>
                            <TableCell>
                              {new Date(point.scheduledDateTime).toLocaleTimeString('ru-RU')}
                            </TableCell>
                          </TableRow>
                        ))}
                      </TableBody>
                    </Table>
                  </TableContainer>
                </Box>
              )}

              {/* Карта с маршрутом */}
              {optimizationDetail.optimizedRoute &&
                optimizationDetail.optimizedRoute.length > 0 && (
                  <Box sx={{ mb: 3 }}>
                    <Suspense fallback={<LoadingSpinner />}>
                      <MapView
                        center={{
                          lat: optimizationDetail.optimizedRoute[0].latitude,
                          lon: optimizationDetail.optimizedRoute[0].longitude,
                        }}
                        markers={optimizationDetail.optimizedRoute.map((point: any, index: number) => ({
                          id: point.id || index.toString(),
                          lat: point.latitude,
                          lon: point.longitude,
                          label: `${index + 1}. ${point.address}`,
                          color: index === 0 ? 'success' : 'primary',
                        }))}
                        route={optimizationDetail.optimizedRoute.map((point: any) => ({
                          lat: point.latitude,
                          lon: point.longitude,
                        }))}
                        height={400}
                      />
                    </Suspense>
                  </Box>
                )}

              {optimizationDetail.status === 'Optimized' && (
                <Alert severity="info" sx={{ mb: 2 }}>
                  Оптимизация готова к применению. Нажмите "Применить" для обновления порядка
                  визитов.
                </Alert>
              )}
            </Box>
          )}
        </DialogContent>
        <DialogActions>
          <Button onClick={() => setDetailDialogOpen(false)}>Закрыть</Button>
          {optimizationDetail?.status === 'Optimized' && (
            <Button
              variant="contained"
              startIcon={<CheckCircleIcon />}
              onClick={() => {
                if (optimizationDetail) {
                  handleApplyOptimization(optimizationDetail.id)
                  setDetailDialogOpen(false)
                }
              }}
            >
              Применить
            </Button>
          )}
        </DialogActions>
      </Dialog>
    </Box>
  )
}

export default RouteOptimizationPage






