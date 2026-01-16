import React, { useState } from 'react'
import {
  Box,
  Typography,
  Button,
  Table,
  TableBody,
  TableCell,
  TableContainer,
  TableHead,
  TableRow,
  Paper,
  Chip,
  IconButton,
  Grid,
  Card,
  CardContent,
  Dialog,
  DialogTitle,
  DialogContent,
  DialogActions,
  TextField,
  MenuItem,
  Alert,
  Tabs,
  Tab,
} from '@mui/material'
import { useQuery, useQueryClient } from '@tanstack/react-query'
import { useNavigate } from 'react-router-dom'
import { mobileVisitsService, MobileVisitDto, CreateMobileVisitDto } from '@/services/mobileVisits.service'
import { mobileBrigadesService } from '@/services/mobileBrigades.service'
import { patientsService } from '@/services/patients.service'
import { LoadingSpinner } from '@/components/common/LoadingSpinner'
import { MapView } from '@/components/mobile-rehab/MapView'
import AddIcon from '@mui/icons-material/Add'
import VisibilityIcon from '@mui/icons-material/Visibility'
import EditIcon from '@mui/icons-material/Edit'
import LocationOnIcon from '@mui/icons-material/LocationOn'
import AccessTimeIcon from '@mui/icons-material/AccessTime'
import FilterListIcon from '@mui/icons-material/FilterList'

interface TabPanelProps {
  children?: React.ReactNode
  index: number
  value: number
}

function TabPanel(props: TabPanelProps) {
  const { children, value, index, ...other } = props

  return (
    <div role="tabpanel" hidden={value !== index} {...other}>
      {value === index && <Box sx={{ p: 3 }}>{children}</Box>}
    </div>
  )
}

const MobileVisitsPage = () => {
  const navigate = useNavigate()
  const queryClient = useQueryClient()
  const [tabValue, setTabValue] = useState(0)
  const [formOpen, setFormOpen] = useState(false)
  const [detailDialogOpen, setDetailDialogOpen] = useState(false)
  const [selectedVisitId, setSelectedVisitId] = useState<string | null>(null)
  const [filters, setFilters] = useState<{
    brigadeId?: string
    patientId?: string
    dateFrom?: string
    dateTo?: string
  }>({})

  const [formData, setFormData] = useState<CreateMobileVisitDto>({
    mobileBrigadeId: '',
    patientId: '',
    address: '',
    latitude: 0,
    longitude: 0,
    scheduledDateTime: new Date().toISOString(),
  })

  const { data: visits, isLoading, error } = useQuery({
    queryKey: ['mobile-visits', filters],
    queryFn: () => mobileVisitsService.getAll(filters),
  })

  const { data: brigades = [] } = useQuery({
    queryKey: ['mobile-brigades'],
    queryFn: () => mobileBrigadesService.getAll(),
    enabled: formOpen,
  })

  const { data: patients = [] } = useQuery({
    queryKey: ['patients'],
    queryFn: () => patientsService.getAll(),
    enabled: formOpen,
  })

  const { data: visitDetail } = useQuery({
    queryKey: ['mobile-visits', selectedVisitId],
    queryFn: () => mobileVisitsService.getById(selectedVisitId!),
    enabled: !!selectedVisitId && detailDialogOpen,
  })

  const statusColors: Record<string, 'default' | 'primary' | 'success' | 'warning' | 'error'> = {
    Scheduled: 'primary',
    InRoute: 'info',
    Arrived: 'warning',
    InProgress: 'warning',
    Completed: 'success',
    Cancelled: 'error',
    NoShow: 'error',
  }

  const handleTabChange = (_: React.SyntheticEvent, newValue: number) => {
    setTabValue(newValue)
    // Фильтрация по статусу
    if (newValue === 0) {
      // Все
      setFilters((prev) => {
        const { status, ...rest } = prev as any
        return rest
      })
    } else if (newValue === 1) {
      // Запланированные
      setFilters((prev) => ({ ...prev, status: 'Scheduled' }))
    } else if (newValue === 2) {
      // В пути
      setFilters((prev) => ({ ...prev, status: 'InRoute' }))
    } else if (newValue === 3) {
      // Завершенные
      setFilters((prev) => ({ ...prev, status: 'Completed' }))
    }
  }

  const handleCreate = () => {
    setFormData({
      mobileBrigadeId: '',
      patientId: '',
      address: '',
      latitude: 0,
      longitude: 0,
      scheduledDateTime: new Date().toISOString(),
    })
    setFormOpen(true)
  }

  const handleSubmit = async () => {
    try {
      await mobileVisitsService.create(formData)
      queryClient.invalidateQueries({ queryKey: ['mobile-visits'] })
      setFormOpen(false)
    } catch (err) {
      console.error('Ошибка создания визита:', err)
    }
  }

  const handleViewDetails = (id: string) => {
    setSelectedVisitId(id)
    setDetailDialogOpen(true)
  }

  if (isLoading) {
    return <LoadingSpinner />
  }

  if (error) {
    return (
      <Alert severity="error">
        Ошибка загрузки данных: {error instanceof Error ? error.message : 'Неизвестная ошибка'}
      </Alert>
    )
  }

  const scheduledVisits = visits?.filter((v) => v.status === 'Scheduled').length || 0
  const inProgressVisits = visits?.filter((v) => ['InRoute', 'Arrived', 'InProgress'].includes(v.status)).length || 0
  const completedVisits = visits?.filter((v) => v.status === 'Completed').length || 0

  return (
    <Box>
      <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', mb: 3 }}>
        <Typography variant="h4">Выезды мобильных бригад</Typography>
        <Button variant="contained" startIcon={<AddIcon />} onClick={handleCreate}>
          Создать визит
        </Button>
      </Box>

      {/* Статистика */}
      <Grid container spacing={3} sx={{ mb: 3 }}>
        <Grid item xs={12} sm={4}>
          <Card>
            <CardContent>
              <Typography variant="h6" color="text.secondary">
                Запланировано
              </Typography>
              <Typography variant="h4" color="primary.main">
                {scheduledVisits}
              </Typography>
            </CardContent>
          </Card>
        </Grid>
        <Grid item xs={12} sm={4}>
          <Card>
            <CardContent>
              <Typography variant="h6" color="text.secondary">
                В процессе
              </Typography>
              <Typography variant="h4" color="warning.main">
                {inProgressVisits}
              </Typography>
            </CardContent>
          </Card>
        </Grid>
        <Grid item xs={12} sm={4}>
          <Card>
            <CardContent>
              <Typography variant="h6" color="text.secondary">
                Завершено
              </Typography>
              <Typography variant="h4" color="success.main">
                {completedVisits}
              </Typography>
            </CardContent>
          </Card>
        </Grid>
      </Grid>

      {/* Табы */}
      <Paper sx={{ mb: 3 }}>
        <Tabs value={tabValue} onChange={handleTabChange}>
          <Tab label="Все" />
          <Tab label="Запланированные" />
          <Tab label="В пути" />
          <Tab label="Завершенные" />
        </Tabs>
      </Paper>

      {/* Таблица визитов */}
      <TableContainer component={Paper}>
        <Table>
          <TableHead>
            <TableRow>
              <TableCell>Дата</TableCell>
              <TableCell>Бригада</TableCell>
              <TableCell>Пациент</TableCell>
              <TableCell>Адрес</TableCell>
              <TableCell>Статус</TableCell>
              <TableCell>Расстояние</TableCell>
              <TableCell>Действия</TableCell>
            </TableRow>
          </TableHead>
          <TableBody>
            {visits && visits.length > 0 ? (
              visits.map((visit) => (
                <TableRow key={visit.id}>
                  <TableCell>
                    {new Date(visit.scheduledDateTime).toLocaleString('ru-RU')}
                  </TableCell>
                  <TableCell>{visit.mobileBrigadeName}</TableCell>
                  <TableCell>{visit.patientName}</TableCell>
                  <TableCell>
                    <Box sx={{ display: 'flex', alignItems: 'center', gap: 0.5 }}>
                      <LocationOnIcon fontSize="small" color="action" />
                      {visit.address}
                    </Box>
                  </TableCell>
                  <TableCell>
                    <Chip
                      label={visit.status}
                      color={statusColors[visit.status] || 'default'}
                      size="small"
                    />
                  </TableCell>
                  <TableCell>
                    {visit.distanceKm ? `${visit.distanceKm.toFixed(1)} км` : '-'}
                  </TableCell>
                  <TableCell>
                    <IconButton size="small" onClick={() => handleViewDetails(visit.id)}>
                      <VisibilityIcon />
                    </IconButton>
                    {visit.hasReport && (
                      <IconButton
                        size="small"
                        onClick={() => navigate(`/mobile-visits/${visit.id}/report`)}
                        color="primary"
                      >
                        <EditIcon />
                      </IconButton>
                    )}
                  </TableCell>
                </TableRow>
              ))
            ) : (
              <TableRow>
                <TableCell colSpan={7} align="center">
                  Нет данных
                </TableCell>
              </TableRow>
            )}
          </TableBody>
        </Table>
      </TableContainer>

      {/* Диалог создания визита */}
      <Dialog open={formOpen} onClose={() => setFormOpen(false)} maxWidth="md" fullWidth>
        <DialogTitle>Создать визит</DialogTitle>
        <DialogContent>
          <Grid container spacing={2} sx={{ mt: 1 }}>
            <Grid item xs={12}>
              <TextField
                select
                fullWidth
                label="Мобильная бригада"
                value={formData.mobileBrigadeId}
                onChange={(e) => setFormData({ ...formData, mobileBrigadeId: e.target.value })}
                required
              >
                {brigades.map((brigade) => (
                  <MenuItem key={brigade.id} value={brigade.id}>
                    {brigade.name}
                  </MenuItem>
                ))}
              </TextField>
            </Grid>
            <Grid item xs={12}>
              <TextField
                select
                fullWidth
                label="Пациент"
                value={formData.patientId}
                onChange={(e) => setFormData({ ...formData, patientId: e.target.value })}
                required
              >
                {patients.map((patient) => (
                  <MenuItem key={patient.id} value={patient.id}>
                    {patient.fullName}
                  </MenuItem>
                ))}
              </TextField>
            </Grid>
            <Grid item xs={12}>
              <TextField
                fullWidth
                label="Адрес"
                value={formData.address}
                onChange={(e) => setFormData({ ...formData, address: e.target.value })}
                required
              />
            </Grid>
            <Grid item xs={6}>
              <TextField
                fullWidth
                label="Широта"
                type="number"
                value={formData.latitude}
                onChange={(e) =>
                  setFormData({ ...formData, latitude: parseFloat(e.target.value) })
                }
                required
              />
            </Grid>
            <Grid item xs={6}>
              <TextField
                fullWidth
                label="Долгота"
                type="number"
                value={formData.longitude}
                onChange={(e) =>
                  setFormData({ ...formData, longitude: parseFloat(e.target.value) })
                }
                required
              />
            </Grid>
            <Grid item xs={12}>
              <TextField
                fullWidth
                label="Дата и время"
                type="datetime-local"
                value={formData.scheduledDateTime.slice(0, 16)}
                onChange={(e) =>
                  setFormData({ ...formData, scheduledDateTime: new Date(e.target.value).toISOString() })
                }
                required
                InputLabelProps={{ shrink: true }}
              />
            </Grid>
          </Grid>
        </DialogContent>
        <DialogActions>
          <Button onClick={() => setFormOpen(false)}>Отмена</Button>
          <Button variant="contained" onClick={handleSubmit}>
            Создать
          </Button>
        </DialogActions>
      </Dialog>

      {/* Диалог деталей визита */}
      <Dialog open={detailDialogOpen} onClose={() => setDetailDialogOpen(false)} maxWidth="lg" fullWidth>
        <DialogTitle>Детали визита</DialogTitle>
        <DialogContent>
          {visitDetail && (
            <Box sx={{ mt: 2 }}>
              <Grid container spacing={2}>
                <Grid item xs={12} sm={6}>
                  <Typography variant="subtitle2" color="text.secondary">
                    Бригада
                  </Typography>
                  <Typography>{visitDetail.mobileBrigadeName}</Typography>
                </Grid>
                <Grid item xs={12} sm={6}>
                  <Typography variant="subtitle2" color="text.secondary">
                    Пациент
                  </Typography>
                  <Typography>{visitDetail.patientName}</Typography>
                </Grid>
                <Grid item xs={12}>
                  <Typography variant="subtitle2" color="text.secondary">
                    Адрес
                  </Typography>
                  <Typography>{visitDetail.address}</Typography>
                </Grid>
                <Grid item xs={12} sm={6}>
                  <Typography variant="subtitle2" color="text.secondary">
                    Статус
                  </Typography>
                  <Chip
                    label={visitDetail.status}
                    color={statusColors[visitDetail.status] || 'default'}
                    size="small"
                  />
                </Grid>
                <Grid item xs={12} sm={6}>
                  <Typography variant="subtitle2" color="text.secondary">
                    Расстояние
                  </Typography>
                  <Typography>
                    {visitDetail.distanceKm ? `${visitDetail.distanceKm.toFixed(1)} км` : '-'}
                  </Typography>
                </Grid>
                {visitDetail.visitServices && visitDetail.visitServices.length > 0 && (
                  <Grid item xs={12}>
                    <Typography variant="subtitle2" color="text.secondary">
                      Услуги
                    </Typography>
                    {visitDetail.visitServices.map((service) => (
                      <Typography key={service.id}>
                        {service.serviceName} ({service.durationMinutes} мин)
                      </Typography>
                    ))}
                  </Grid>
                )}
                {visitDetail.latitude && visitDetail.longitude && (
                  <Grid item xs={12}>
                    <Typography variant="subtitle2" color="text.secondary" gutterBottom>
                      Расположение
                    </Typography>
                    <MapView
                      center={{ lat: visitDetail.latitude, lon: visitDetail.longitude }}
                      markers={[
                        {
                          id: visitDetail.id,
                          lat: visitDetail.latitude,
                          lon: visitDetail.longitude,
                          label: visitDetail.address,
                          color: 'primary',
                        },
                      ]}
                      height={300}
                      showControls={false}
                    />
                  </Grid>
                )}
                <Grid item xs={12}>
                  <Box sx={{ display: 'flex', gap: 1, justifyContent: 'flex-end' }}>
                    {visitDetail.hasReport ? (
                      <Button
                        variant="outlined"
                        onClick={() => {
                          navigate(`/mobile-visits/${visitDetail.id}/report`)
                          setDetailDialogOpen(false)
                        }}
                      >
                        Просмотреть отчет
                      </Button>
                    ) : (
                      <Button
                        variant="contained"
                        onClick={() => {
                          navigate(`/mobile-visits/${visitDetail.id}/report`)
                          setDetailDialogOpen(false)
                        }}
                      >
                        Создать отчет
                      </Button>
                    )}
                  </Box>
                </Grid>
              </Grid>
            </Box>
          )}
        </DialogContent>
        <DialogActions>
          <Button onClick={() => setDetailDialogOpen(false)}>Закрыть</Button>
        </DialogActions>
      </Dialog>
    </Box>
  )
}

export default MobileVisitsPage

