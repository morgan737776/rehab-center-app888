import React, { useState } from 'react'
import {
  Box,
  Typography,
  Table,
  TableBody,
  TableCell,
  TableContainer,
  TableHead,
  TableRow,
  Paper,
  Chip,
  IconButton,
  Button,
  Dialog,
  DialogTitle,
  DialogContent,
  DialogActions,
  MenuItem,
  TextField,
  FormControl,
  InputLabel,
  Select,
  Alert,
  Grid,
  Card,
  CardContent,
} from '@mui/material'
import { useQuery, useQueryClient } from '@tanstack/react-query'
import { useNavigate } from 'react-router-dom'
import { rehabilitationCoursesService, MobilePatientDto } from '@/services/rehabilitationCourses.service'
import { mobileBrigadesService } from '@/services/mobileBrigades.service'
import { mobileVisitsService } from '@/services/mobileVisits.service'
import { PatientEMKSelector } from './PatientEMKSelector'
import { LoadingSpinner } from '@/components/common/LoadingSpinner'
import AddIcon from '@mui/icons-material/Add'
import VisibilityIcon from '@mui/icons-material/Visibility'
import AssignmentIcon from '@mui/icons-material/Assignment'
import LocationOnIcon from '@mui/icons-material/LocationOn'
import PhoneIcon from '@mui/icons-material/Phone'
import EventIcon from '@mui/icons-material/Event'
import CheckCircleIcon from '@mui/icons-material/CheckCircle'

interface MobilePatientsListProps {
  onSelectPatient?: (patient: MobilePatientDto) => void
  selectedBrigadeId?: string
}

export const MobilePatientsList: React.FC<MobilePatientsListProps> = ({
  onSelectPatient,
  selectedBrigadeId,
}) => {
  const navigate = useNavigate()
  const queryClient = useQueryClient()
  const [brigadeFilter, setBrigadeFilter] = useState<string>(selectedBrigadeId || '')
  const [hasBrigadeFilter, setHasBrigadeFilter] = useState<string>('')
  const [assignBrigadeDialog, setAssignBrigadeDialog] = useState<MobilePatientDto | null>(null)
  const [selectedBrigadeIdForAssign, setSelectedBrigadeIdForAssign] = useState<string>('')
  const [createVisitDialog, setCreateVisitDialog] = useState<MobilePatientDto | null>(null)

  const { data: mobilePatients = [], isLoading } = useQuery({
    queryKey: ['mobile-patients', brigadeFilter || undefined, hasBrigadeFilter || undefined],
    queryFn: () =>
      rehabilitationCoursesService.getMobilePatients({
        brigadeId: brigadeFilter || undefined,
        hasBrigade: hasBrigadeFilter === 'yes' ? true : hasBrigadeFilter === 'no' ? false : undefined,
      }),
  })

  const { data: brigades = [] } = useQuery({
    queryKey: ['mobile-brigades'],
    queryFn: () => mobileBrigadesService.getAll(),
    enabled: assignBrigadeDialog !== null,
  })

  const handleAssignBrigade = async () => {
    if (!assignBrigadeDialog) return

    try {
      await rehabilitationCoursesService.assignBrigade(
        assignBrigadeDialog.courseId,
        selectedBrigadeIdForAssign || undefined
      )
      queryClient.invalidateQueries({ queryKey: ['mobile-patients'] })
      queryClient.invalidateQueries({ queryKey: ['mobile-brigades'] })
      setAssignBrigadeDialog(null)
      setSelectedBrigadeIdForAssign('')
    } catch (error: any) {
      console.error('Ошибка назначения бригады:', error)
      alert('Ошибка назначения бригады: ' + (error.response?.data?.message || error.message))
    }
  }

  const handleCreateVisit = (patient: MobilePatientDto) => {
    // Переход на страницу создания визита с предзаполненными данными
    navigate('/mobile-brigades', {
      state: {
        createVisit: true,
        patientId: patient.patientId,
        courseId: patient.courseId,
        brigadeId: patient.assignedBrigadeId,
        address: patient.patientAddress,
        latitude: patient.patientAddressLatitude,
        longitude: patient.patientAddressLongitude,
      },
    })
  }

  const getStatusColor = (status: string): 'default' | 'primary' | 'success' | 'warning' | 'error' => {
    switch (status) {
      case 'Active':
        return 'success'
      case 'Completed':
        return 'primary'
      case 'Cancelled':
        return 'error'
      case 'Planned':
        return 'warning'
      default:
        return 'default'
    }
  }

  if (isLoading) return <LoadingSpinner />

  return (
    <Box>
      <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', mb: 2 }}>
        <Typography variant="h5">Пациенты с мобильными курсами реабилитации</Typography>
      </Box>

      {/* Фильтры */}
      <Paper sx={{ p: 2, mb: 2 }}>
        <Grid container spacing={2}>
          <Grid item xs={12} sm={4}>
            <FormControl fullWidth>
              <InputLabel>Бригада</InputLabel>
              <Select
                value={brigadeFilter}
                onChange={(e) => setBrigadeFilter(e.target.value)}
                label="Бригада"
              >
                <MenuItem value="">Все</MenuItem>
                {brigades.map((b) => (
                  <MenuItem key={b.id} value={b.id}>
                    {b.name}
                  </MenuItem>
                ))}
              </Select>
            </FormControl>
          </Grid>
          <Grid item xs={12} sm={4}>
            <FormControl fullWidth>
              <InputLabel>Назначена бригада</InputLabel>
              <Select
                value={hasBrigadeFilter}
                onChange={(e) => setHasBrigadeFilter(e.target.value)}
                label="Назначена бригада"
              >
                <MenuItem value="">Все</MenuItem>
                <MenuItem value="yes">Да</MenuItem>
                <MenuItem value="no">Нет</MenuItem>
              </Select>
            </FormControl>
          </Grid>
        </Grid>
      </Paper>

      {/* Статистика */}
      <Grid container spacing={2} sx={{ mb: 2 }}>
        <Grid item xs={12} md={3}>
          <Card>
            <CardContent>
              <Typography variant="body2" color="text.secondary">
                Всего пациентов
              </Typography>
              <Typography variant="h4">{mobilePatients.length}</Typography>
            </CardContent>
          </Card>
        </Grid>
        <Grid item xs={12} md={3}>
          <Card>
            <CardContent>
              <Typography variant="body2" color="text.secondary">
                С назначенной бригадой
              </Typography>
              <Typography variant="h4" color="success.main">
                {mobilePatients.filter((p) => p.assignedBrigadeId).length}
              </Typography>
            </CardContent>
          </Card>
        </Grid>
        <Grid item xs={12} md={3}>
          <Card>
            <CardContent>
              <Typography variant="body2" color="text.secondary">
                Всего визитов
              </Typography>
              <Typography variant="h4">
                {mobilePatients.reduce((sum, p) => sum + p.mobileVisitsCount, 0)}
              </Typography>
            </CardContent>
          </Card>
        </Grid>
        <Grid item xs={12} md={3}>
          <Card>
            <CardContent>
              <Typography variant="body2" color="text.secondary">
                Завершено визитов
              </Typography>
              <Typography variant="h4" color="primary.main">
                {mobilePatients.reduce((sum, p) => sum + p.completedVisitsCount, 0)}
              </Typography>
            </CardContent>
          </Card>
        </Grid>
      </Grid>

      {/* Список пациентов */}
      {mobilePatients.length === 0 ? (
        <Alert severity="info">
          Пациенты с мобильными курсами не найдены. Создайте курс реабилитации с типом "Мобильная".
        </Alert>
      ) : (
        <TableContainer component={Paper}>
          <Table>
            <TableHead>
              <TableRow>
                <TableCell>Пациент</TableCell>
                <TableCell>Адрес</TableCell>
                <TableCell>Статус курса</TableCell>
                <TableCell>Бригада</TableCell>
                <TableCell>Визиты</TableCell>
                <TableCell>Следующий визит</TableCell>
                <TableCell>Действия</TableCell>
              </TableRow>
            </TableHead>
            <TableBody>
              {mobilePatients.map((patient) => (
                <TableRow key={patient.courseId} hover>
                  <TableCell>
                    <Box>
                      <Typography variant="body2" fontWeight="bold">
                        {patient.patientName}
                      </Typography>
                      {patient.patientPhone && (
                        <Typography variant="caption" color="text.secondary" sx={{ display: 'flex', alignItems: 'center', gap: 0.5 }}>
                          <PhoneIcon fontSize="inherit" />
                          {patient.patientPhone}
                        </Typography>
                      )}
                    </Box>
                  </TableCell>
                  <TableCell>
                    {patient.patientAddress ? (
                      <Typography variant="body2" sx={{ display: 'flex', alignItems: 'center', gap: 0.5 }}>
                        <LocationOnIcon fontSize="small" />
                        {patient.patientAddress}
                      </Typography>
                    ) : (
                      <Typography variant="body2" color="text.secondary">Не указан</Typography>
                    )}
                  </TableCell>
                  <TableCell>
                    <Chip
                      label={patient.courseStatus}
                      color={getStatusColor(patient.courseStatus)}
                      size="small"
                    />
                  </TableCell>
                  <TableCell>
                    {patient.assignedBrigadeName ? (
                      <Chip label={patient.assignedBrigadeName} color="primary" size="small" />
                    ) : (
                      <Button
                        size="small"
                        variant="outlined"
                        startIcon={<AssignmentIcon />}
                        onClick={() => {
                          setAssignBrigadeDialog(patient)
                          setSelectedBrigadeIdForAssign('')
                        }}
                      >
                        Назначить
                      </Button>
                    )}
                  </TableCell>
                  <TableCell>
                    <Box>
                      <Typography variant="body2">
                        Всего: {patient.mobileVisitsCount} | Завершено: {patient.completedVisitsCount}
                      </Typography>
                    </Box>
                  </TableCell>
                  <TableCell>
                    {patient.nextVisitDate ? (
                      <Typography variant="body2" sx={{ display: 'flex', alignItems: 'center', gap: 0.5 }}>
                        <EventIcon fontSize="small" />
                        {new Date(patient.nextVisitDate).toLocaleDateString('ru-RU')}
                      </Typography>
                    ) : (
                      <Typography variant="body2" color="text.secondary">Нет запланированных</Typography>
                    )}
                  </TableCell>
                  <TableCell>
                    <Box sx={{ display: 'flex', gap: 1 }}>
                      {patient.assignedBrigadeId && (
                        <IconButton
                          size="small"
                          color="primary"
                          onClick={() => handleCreateVisit(patient)}
                          title="Создать визит"
                        >
                          <AddIcon />
                        </IconButton>
                      )}
                      <IconButton
                        size="small"
                        onClick={() => navigate(`/patients/${patient.patientId}`)}
                        title="Просмотр карточки"
                      >
                        <VisibilityIcon />
                      </IconButton>
                    </Box>
                  </TableCell>
                </TableRow>
              ))}
            </TableBody>
          </Table>
        </TableContainer>
      )}

      {/* Диалог назначения бригады */}
      <Dialog open={!!assignBrigadeDialog} onClose={() => setAssignBrigadeDialog(null)} maxWidth="sm" fullWidth>
        <DialogTitle>Назначить бригаду на курс</DialogTitle>
        <DialogContent>
          {assignBrigadeDialog && (
            <Box sx={{ mt: 2 }}>
              <Typography variant="body1" sx={{ mb: 2 }}>
                Пациент: <strong>{assignBrigadeDialog.patientName}</strong>
              </Typography>
              <FormControl fullWidth>
                <InputLabel>Мобильная бригада</InputLabel>
                <Select
                  value={selectedBrigadeIdForAssign}
                  onChange={(e) => setSelectedBrigadeIdForAssign(e.target.value)}
                  label="Мобильная бригада"
                >
                  <MenuItem value="">Не назначать</MenuItem>
                  {brigades
                    .filter((b) => b.isActive)
                    .map((b) => (
                      <MenuItem key={b.id} value={b.id}>
                        {b.name} ({b.leaderName})
                      </MenuItem>
                    ))}
                </Select>
              </FormControl>
            </Box>
          )}
        </DialogContent>
        <DialogActions>
          <Button onClick={() => setAssignBrigadeDialog(null)}>Отмена</Button>
          <Button variant="contained" onClick={handleAssignBrigade}>
            Назначить
          </Button>
        </DialogActions>
      </Dialog>
    </Box>
  )
}






