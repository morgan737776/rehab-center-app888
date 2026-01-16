import React, { useState, useMemo } from 'react'
import {
  Box,
  Typography,
  Paper,
  Stack,
  Chip,
  IconButton,
  Button,
  Dialog,
  DialogTitle,
  DialogContent,
  DialogActions,
  TextField,
  Grid,
  Card,
  CardContent,
  Alert,
  CircularProgress,
  Fab,
  Tooltip,
  InputAdornment,
  ToggleButton,
  ToggleButtonGroup,
  Toolbar,
} from '@mui/material'
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query'
import { useNavigate } from 'react-router-dom'
import { format, parseISO, isToday } from 'date-fns'
import { ru } from 'date-fns/locale'
import { patientsService } from '@/services/patients.service'
import { encountersService } from '@/services/clinical/encounters.service'
import { SwipeablePatientCard } from '@/components/ward/SwipeablePatientCard'
import { QuickVitalsDialog } from '@/components/ward/QuickVitalsDialog'
import { ObservationDiaryDialog } from '@/components/ward/ObservationDiaryDialog'
import { ObservationDiaryHistory } from '@/components/ward/ObservationDiaryHistory'
import { useSnackbar } from 'notistack'
import FilterListIcon from '@mui/icons-material/FilterList'
import RefreshIcon from '@mui/icons-material/Refresh'
import PersonIcon from '@mui/icons-material/Person'
import LocalHospitalIcon from '@mui/icons-material/LocalHospital'
import SearchIcon from '@mui/icons-material/Search'
import ViewListIcon from '@mui/icons-material/ViewList'
import ViewModuleIcon from '@mui/icons-material/ViewModule'
import type { PatientDto } from '@/types/patients.types'
import type { EncounterDto } from '@/types/clinical.types'
import { EncounterStatus } from '@/types/clinical.types'

type ViewMode = 'list' | 'grid'

/**
 * ⭐ РЕЖИМ ОБХОД (Ward Round Mode v4.1)
 * Упрощенный мобильный интерфейс для обходов врачей
 */
export const WardRoundPage: React.FC = () => {
  const navigate = useNavigate()
  const queryClient = useQueryClient()
  const { enqueueSnackbar } = useSnackbar()

  const [filter, setFilter] = useState<'all' | 'stable' | 'requires_examination'>('all')
  const [viewMode, setViewMode] = useState<ViewMode>('list')
  const [searchQuery, setSearchQuery] = useState('')
  const [selectedPatient, setSelectedPatient] = useState<PatientDto | null>(null)
  const [vitalsDialogOpen, setVitalsDialogOpen] = useState(false)
  const [quickVitalsPatient, setQuickVitalsPatient] = useState<PatientDto | null>(null)
  const [observationDiaryDialogOpen, setObservationDiaryDialogOpen] = useState(false)
  const [observationDiaryPatient, setObservationDiaryPatient] = useState<PatientDto | null>(null)
  const [observationDiaryHistoryOpen, setObservationDiaryHistoryOpen] = useState(false)
  const [observationDiaryHistoryPatient, setObservationDiaryHistoryPatient] = useState<PatientDto | null>(null)

  // Загрузка пациентов с активными случаями обслуживания
  const { data: patients, isLoading: patientsLoading, refetch: refetchPatients, error: patientsError } = useQuery({
    queryKey: ['ward-round-patients', filter],
    queryFn: async () => {
      // Получаем всех пациентов
      const allPatients = await patientsService.getAll()
      
      if (!allPatients || allPatients.length === 0) {
        console.log('[WardRound] No patients found')
        return []
      }
      
      // Для каждого пациента получаем активные случаи обслуживания
      const patientsWithEncounters = await Promise.all(
        allPatients.map(async (patient) => {
          try {
            const encounters = await encountersService.getByPatientId(patient.id)
            
            // Фильтруем активные случаи: InProgress (2) или Scheduled (1) для обходов
            // Статус может быть числом (enum) или строкой
            const activeEncounters = encounters.filter((e) => {
              const status = e.status
              // Проверяем как число (enum) и как строку
              return (
                status === EncounterStatus.InProgress ||
                status === EncounterStatus.Scheduled ||
                status === 2 || // InProgress
                status === 1 || // Scheduled
                status === 'InProgress' ||
                status === 'Scheduled' ||
                String(status).toLowerCase() === 'inprogress' ||
                String(status).toLowerCase() === 'scheduled'
              )
            })
            
            return { patient, activeEncounters }
          } catch (error) {
            console.warn(`[WardRound] Failed to load encounters for patient ${patient.id}:`, error)
            return { patient, activeEncounters: [] }
          }
        })
      )

      // Фильтруем пациентов с активными случаями
      const filtered = patientsWithEncounters
        .filter((p) => p.activeEncounters.length > 0)
        .map((p) => p.patient)
      
      console.log(`[WardRound] Found ${filtered.length} patients with active encounters out of ${allPatients.length} total`)
      return filtered
    },
    retry: 2,
    staleTime: 30000, // 30 секунд
  })

  // Загрузка статусов пациентов из sessionStorage
  const getPatientStatus = (patientId: string): 'stable' | 'requires_examination' | null => {
    try {
      const stored = sessionStorage.getItem(`ward-round-status-${patientId}`)
      if (stored === 'stable' || stored === 'requires_examination') {
        return stored
      }
    } catch (error) {
      console.warn('[WardRound] Failed to read patient status from sessionStorage:', error)
    }
    return null
  }

  // Сохранение статуса пациента в sessionStorage
  const setPatientStatus = (patientId: string, status: 'stable' | 'requires_examination') => {
    try {
      sessionStorage.setItem(`ward-round-status-${patientId}`, status)
    } catch (error) {
      console.warn('[WardRound] Failed to save patient status to sessionStorage:', error)
    }
  }

  // Мутация для обновления статуса пациента
  const updatePatientStatusMutation = useMutation({
    mutationFn: async ({ patientId, status }: { patientId: string; status: 'stable' | 'requires_examination' }) => {
      // Сохраняем статус в sessionStorage
      setPatientStatus(patientId, status)
      return { patientId, status }
    },
    onSuccess: (data) => {
      queryClient.invalidateQueries({ queryKey: ['ward-round-patients'] })
      enqueueSnackbar(
        data.status === 'stable' ? 'Пациент отмечен как стабилен' : 'Требуется осмотр',
        { variant: 'success' }
      )
    },
    onError: (error: any) => {
      enqueueSnackbar(error.response?.data?.error || 'Ошибка при обновлении статуса', { variant: 'error' })
    },
  })

  // Фильтрация пациентов по статусу и поисковому запросу
  const filteredPatients = useMemo(() => {
    if (!patients) return []
    
    let filtered = [...patients]
    
    // Поиск по имени, фамилии, отчеству, телефону, СНИЛС, полису
    if (searchQuery.trim()) {
      const query = searchQuery.toLowerCase().trim()
      filtered = filtered.filter((patient) => {
        const fullName = `${patient.lastName || ''} ${patient.firstName || ''} ${patient.middleName || ''}`.toLowerCase()
        const phone = patient.phone?.toLowerCase() || ''
        const snils = patient.snils?.toLowerCase() || ''
        const medicalPolicy = patient.medicalPolicy?.toLowerCase() || ''
        
        return (
          fullName.includes(query) ||
          phone.includes(query) ||
          snils.includes(query) ||
          medicalPolicy.includes(query)
        )
      })
    }
    
    // Фильтрация по статусу (stable/requires_examination)
    if (filter !== 'all') {
      filtered = filtered.filter((patient) => {
        const status = getPatientStatus(patient.id)
        if (filter === 'stable') {
          return status === 'stable'
        } else if (filter === 'requires_examination') {
          return status === 'requires_examination'
        }
        return true
      })
    }
    
    return filtered
  }, [patients, filter, searchQuery])

  const handleSwipeRight = (patient: PatientDto) => {
    updatePatientStatusMutation.mutate({ patientId: patient.id, status: 'stable' })
  }

  const handleSwipeLeft = (patient: PatientDto) => {
    updatePatientStatusMutation.mutate({ patientId: patient.id, status: 'requires_examination' })
  }

  const handleQuickVitals = (patient: PatientDto) => {
    setQuickVitalsPatient(patient)
    setVitalsDialogOpen(true)
  }

  const handleObservationDiary = (patient: PatientDto) => {
    setObservationDiaryPatient(patient)
    setObservationDiaryDialogOpen(true)
  }

  const handleObservationDiaryHistory = (patient: PatientDto) => {
    setObservationDiaryHistoryPatient(patient)
    setObservationDiaryHistoryOpen(true)
  }

  const handleOpenPatient = (patient: PatientDto) => {
    navigate(`/patients/${patient.id}`)
  }

  if (patientsLoading) {
    return (
      <Box sx={{ display: 'flex', justifyContent: 'center', alignItems: 'center', minHeight: '50vh' }}>
        <CircularProgress />
      </Box>
    )
  }

  if (patientsError) {
    return (
      <Box sx={{ p: 2 }}>
        <Alert severity="error" sx={{ mb: 2 }}>
          Ошибка при загрузке данных: {patientsError instanceof Error ? patientsError.message : 'Неизвестная ошибка'}
        </Alert>
        <Button variant="contained" onClick={() => refetchPatients()}>
          Повторить попытку
        </Button>
      </Box>
    )
  }

  return (
    <Box sx={{ p: { xs: 2, sm: 3 }, maxWidth: '100%', mx: 'auto', height: '100%', overflow: 'auto' }}>
      {/* Заголовок (упрощенный для вкладки) */}
      <Stack direction="row" spacing={2} alignItems="center" sx={{ mb: 2 }}>
        <Typography variant="h6" fontWeight="bold" sx={{ flexGrow: 1 }}>
          Режим обхода
        </Typography>
        <Tooltip title="Обновить список">
          <IconButton onClick={() => refetchPatients()}>
            <RefreshIcon />
          </IconButton>
        </Tooltip>
        <Chip
          label={`${filteredPatients.length} пациентов`}
          color="primary"
          variant="outlined"
        />
      </Stack>

      {/* Панель поиска и переключения вида */}
      <Toolbar
        variant="dense"
        sx={{
          px: { xs: 1, sm: 2 },
          py: 1,
          minHeight: 'auto !important',
          bgcolor: 'background.paper',
          borderRadius: 1,
          mb: 2,
          gap: 2,
          flexWrap: 'wrap',
        }}
      >
        <TextField
          placeholder="Поиск пациента по ФИО, телефону, СНИЛС..."
          size="small"
          value={searchQuery}
          onChange={(e) => setSearchQuery(e.target.value)}
          InputProps={{
            startAdornment: (
              <InputAdornment position="start">
                <SearchIcon fontSize="small" />
              </InputAdornment>
            ),
          }}
          sx={{
            flexGrow: 1,
            minWidth: { xs: '100%', sm: '300px' },
          }}
        />
        <ToggleButtonGroup
          value={viewMode}
          exclusive
          onChange={(_, newMode) => {
            if (newMode !== null) {
              setViewMode(newMode)
            }
          }}
          size="small"
        >
          <ToggleButton value="list" aria-label="список">
            <ViewListIcon fontSize="small" sx={{ mr: 0.5 }} />
            Список
          </ToggleButton>
          <ToggleButton value="grid" aria-label="плитка">
            <ViewModuleIcon fontSize="small" sx={{ mr: 0.5 }} />
            Плитка
          </ToggleButton>
        </ToggleButtonGroup>
        <Chip
          label={`Найдено: ${filteredPatients.length}`}
          size="small"
          color="primary"
          variant="outlined"
        />
      </Toolbar>

      {/* Фильтры по статусу */}
      <Stack direction="row" spacing={1} sx={{ mb: 2, overflowX: 'auto', pb: 1 }}>
        <Chip
          label="Все"
          onClick={() => setFilter('all')}
          color={filter === 'all' ? 'primary' : 'default'}
          variant={filter === 'all' ? 'filled' : 'outlined'}
        />
        <Chip
          label="Стабильные"
          onClick={() => setFilter('stable')}
          color={filter === 'stable' ? 'primary' : 'default'}
          variant={filter === 'stable' ? 'filled' : 'outlined'}
        />
        <Chip
          label="Требуется осмотр"
          onClick={() => setFilter('requires_examination')}
          color={filter === 'requires_examination' ? 'primary' : 'default'}
          variant={filter === 'requires_examination' ? 'filled' : 'outlined'}
        />
      </Stack>

      {/* Список пациентов */}
      {filteredPatients.length === 0 ? (
        <Alert severity="info" sx={{ mt: 2 }}>
          <Typography variant="body2" sx={{ mb: 1 }}>
            {searchQuery.trim() 
              ? 'Пациенты, соответствующие поисковому запросу, не найдены'
              : 'Нет пациентов для отображения'}
          </Typography>
          {!searchQuery.trim() && (
            <Typography variant="caption" color="text.secondary">
              Для отображения в режиме обхода пациенты должны иметь активные случаи обслуживания (статус: "Запланирован" или "В процессе").
            </Typography>
          )}
          <Button 
            size="small" 
            onClick={() => refetchPatients()} 
            sx={{ mt: 1 }}
          >
            Обновить список
          </Button>
        </Alert>
      ) : viewMode === 'list' ? (
        /* Отображение в виде списка */
        <Stack spacing={2}>
          {filteredPatients.map((patient) => (
            <SwipeablePatientCard
              key={patient.id}
              patient={patient}
              onSwipeRight={() => handleSwipeRight(patient)}
              onSwipeLeft={() => handleSwipeLeft(patient)}
              onQuickVitals={() => handleQuickVitals(patient)}
              onObservationDiary={() => handleObservationDiary(patient)}
              onObservationDiaryHistory={() => handleObservationDiaryHistory(patient)}
              onOpen={() => handleOpenPatient(patient)}
              status={getPatientStatus(patient.id)}
            />
          ))}
        </Stack>
      ) : (
        /* Отображение в виде плитки */
        <Grid container spacing={2}>
          {filteredPatients.map((patient) => (
            <Grid item xs={12} sm={6} md={4} lg={3} key={patient.id}>
              <SwipeablePatientCard
                patient={patient}
                onSwipeRight={() => handleSwipeRight(patient)}
                onSwipeLeft={() => handleSwipeLeft(patient)}
                onQuickVitals={() => handleQuickVitals(patient)}
                onObservationDiary={() => handleObservationDiary(patient)}
                onObservationDiaryHistory={() => handleObservationDiaryHistory(patient)}
                onOpen={() => handleOpenPatient(patient)}
                compact={true}
                status={getPatientStatus(patient.id)}
              />
            </Grid>
          ))}
        </Grid>
      )}

      {/* Диалог быстрого ввода жизненных показателей */}
      {quickVitalsPatient && (
        <QuickVitalsDialog
          open={vitalsDialogOpen}
          onClose={() => {
            setVitalsDialogOpen(false)
            setQuickVitalsPatient(null)
          }}
          patient={quickVitalsPatient}
        />
      )}

      {/* Диалог дневника наблюдения */}
      {observationDiaryPatient && (
        <ObservationDiaryDialog
          open={observationDiaryDialogOpen}
          onClose={() => {
            setObservationDiaryDialogOpen(false)
            setObservationDiaryPatient(null)
          }}
          patient={observationDiaryPatient}
        />
      )}

      {/* Диалог истории дневников наблюдения */}
      {observationDiaryHistoryPatient && (
        <ObservationDiaryHistory
          open={observationDiaryHistoryOpen}
          onClose={() => {
            setObservationDiaryHistoryOpen(false)
            setObservationDiaryHistoryPatient(null)
          }}
          patient={observationDiaryHistoryPatient}
        />
      )}
    </Box>
  )
}

