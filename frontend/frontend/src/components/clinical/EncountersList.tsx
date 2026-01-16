import { useState } from 'react'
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
  TextField,
  FormControl,
  InputLabel,
  Select,
  MenuItem,
  Alert,
  Stack,
  Card,
  CardContent,
  Tooltip,
} from '@mui/material'
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query'
import { LoadingSpinner } from '@/components/common/LoadingSpinner'
import { encountersService } from '@/services/clinical/encounters.service'
import {
  EncounterType,
  EncounterStatus,
  EncounterClass,
} from '@/types/clinical.types'
import type {
  Encounter,
  CreateEncounterDto,
} from '@/types/clinical.types'
import AddIcon from '@mui/icons-material/Add'
import EditIcon from '@mui/icons-material/Edit'
import VisibilityIcon from '@mui/icons-material/Visibility'
import PlayArrowIcon from '@mui/icons-material/PlayArrow'
import StopIcon from '@mui/icons-material/Stop'
import CheckCircleIcon from '@mui/icons-material/CheckCircle'
import CancelIcon from '@mui/icons-material/Cancel'
import { format, parseISO } from 'date-fns'
import { ru } from 'date-fns/locale'

interface EncountersListProps {
  patientId?: string
  staffId?: string
  showActiveOnly?: boolean
  onSelectEncounter?: (encounter: Encounter) => void
}

const ENCOUNTER_TYPE_LABELS: Record<EncounterType, string> = {
  [EncounterType.Visit]: 'Амбулаторный прием',
  [EncounterType.Hospitalization]: 'Госпитализация',
  [EncounterType.HomeCall]: 'Выезд на дом',
  [EncounterType.Emergency]: 'Неотложная помощь',
  [EncounterType.Consultation]: 'Консультация',
}

const ENCOUNTER_STATUS_LABELS: Record<EncounterStatus, string> = {
  [EncounterStatus.Scheduled]: 'Запланирован',
  [EncounterStatus.InProgress]: 'В процессе',
  [EncounterStatus.Completed]: 'Завершен',
  [EncounterStatus.Signed]: 'Подписан',
  [EncounterStatus.Cancelled]: 'Отменен',
}

const ENCOUNTER_STATUS_COLORS: Record<EncounterStatus, 'default' | 'primary' | 'success' | 'error' | 'warning'> = {
  [EncounterStatus.Scheduled]: 'default',
  [EncounterStatus.InProgress]: 'primary',
  [EncounterStatus.Completed]: 'success',
  [EncounterStatus.Signed]: 'success',
  [EncounterStatus.Cancelled]: 'error',
}

export const EncountersList: React.FC<EncountersListProps> = ({
  patientId,
  staffId,
  showActiveOnly = false,
  onSelectEncounter,
}) => {
  const queryClient = useQueryClient()
  const [createDialogOpen, setCreateDialogOpen] = useState(false)
  const [selectedEncounter, setSelectedEncounter] = useState<Encounter | null>(null)

  // Получаем список случаев обслуживания
  const { data: encounters, isLoading, error } = useQuery({
    queryKey: ['encounters', patientId, staffId, showActiveOnly],
    queryFn: async () => {
      if (patientId) {
        return encountersService.getByPatientId(patientId)
      }
      if (staffId && showActiveOnly) {
        return encountersService.getActiveByStaffId(staffId)
      }
      // Если нет фильтров, загружаем все случаи (с ограничением для производительности)
      return encountersService.getAll({ limit: 100 })
    },
    enabled: true, // Всегда включен, так как есть метод getAll()
  })

  // Создание нового случая обслуживания
  const createMutation = useMutation({
    mutationFn: (dto: CreateEncounterDto) => encountersService.create(dto),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['encounters'] })
      setCreateDialogOpen(false)
    },
  })

  // Начать случай обслуживания
  const startMutation = useMutation({
    mutationFn: (id: string) => encountersService.start(id),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['encounters'] })
    },
  })

  // Завершить случай обслуживания
  const completeMutation = useMutation({
    mutationFn: (id: string) => encountersService.complete(id),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['encounters'] })
    },
  })

  // Подписать случай обслуживания
  const signMutation = useMutation({
    mutationFn: (id: string) => encountersService.sign(id),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['encounters'] })
    },
  })

  if (isLoading) return <LoadingSpinner />

  if (error) {
    return (
      <Alert severity="error">
        Ошибка при загрузке случаев обслуживания: {error instanceof Error ? error.message : 'Неизвестная ошибка'}
      </Alert>
    )
  }

  const encountersList = encounters || []

  return (
    <Box>
      <Paper sx={{ p: 2, mb: 2 }}>
        <Stack direction="row" justifyContent="space-between" alignItems="center" sx={{ mb: 2 }}>
          <Typography variant="h6">Случаи обслуживания</Typography>
          {patientId && (
            <Button
              variant="contained"
              startIcon={<AddIcon />}
              onClick={() => setCreateDialogOpen(true)}
            >
              Создать случай обслуживания
            </Button>
          )}
        </Stack>

        <TableContainer>
          <Table>
            <TableHead>
              <TableRow>
                <TableCell>Дата начала</TableCell>
                <TableCell>Пациент</TableCell>
                <TableCell>Врач</TableCell>
                <TableCell>Тип</TableCell>
                <TableCell>Статус</TableCell>
                <TableCell>Длительность</TableCell>
                <TableCell>Действия</TableCell>
              </TableRow>
            </TableHead>
            <TableBody>
              {encountersList.length === 0 ? (
                <TableRow>
                  <TableCell colSpan={7} align="center">
                    <Typography variant="body2" color="text.secondary">
                      Случаи обслуживания не найдены
                    </Typography>
                  </TableCell>
                </TableRow>
              ) : (
                encountersList.map((encounter) => (
                  <TableRow key={encounter.id} hover>
                    <TableCell>
                      {format(parseISO(encounter.startTime), 'dd.MM.yyyy HH:mm', { locale: ru })}
                    </TableCell>
                    <TableCell>{encounter.patientName || '-'}</TableCell>
                    <TableCell>{encounter.staffName || '-'}</TableCell>
                    <TableCell>{ENCOUNTER_TYPE_LABELS[encounter.type] || encounter.type}</TableCell>
                    <TableCell>
                      <Chip
                        label={ENCOUNTER_STATUS_LABELS[encounter.status] || encounter.status}
                        color={ENCOUNTER_STATUS_COLORS[encounter.status]}
                        size="small"
                      />
                    </TableCell>
                    <TableCell>
                      {encounter.duration
                        ? `${Math.floor(parseInt(encounter.duration) / 60)} мин`
                        : '-'}
                    </TableCell>
                    <TableCell>
                      <Stack direction="row" spacing={1}>
                        {onSelectEncounter && (
                          <Tooltip title="Открыть">
                            <IconButton
                              size="small"
                              onClick={() => {
                                setSelectedEncounter(encounter)
                                onSelectEncounter(encounter)
                              }}
                            >
                              <VisibilityIcon />
                            </IconButton>
                          </Tooltip>
                        )}
                        {encounter.status === EncounterStatus.Scheduled && (
                          <Tooltip title="Начать">
                            <IconButton
                              size="small"
                              color="primary"
                              onClick={() => startMutation.mutate(encounter.id)}
                            >
                              <PlayArrowIcon />
                            </IconButton>
                          </Tooltip>
                        )}
                        {encounter.status === EncounterStatus.InProgress && (
                          <Tooltip title="Завершить">
                            <IconButton
                              size="small"
                              color="success"
                              onClick={() => completeMutation.mutate(encounter.id)}
                            >
                              <StopIcon />
                            </IconButton>
                          </Tooltip>
                        )}
                        {encounter.status === EncounterStatus.Completed && (
                          <Tooltip title="Подписать">
                            <IconButton
                              size="small"
                              color="success"
                              onClick={() => signMutation.mutate(encounter.id)}
                            >
                              <CheckCircleIcon />
                            </IconButton>
                          </Tooltip>
                        )}
                      </Stack>
                    </TableCell>
                  </TableRow>
                ))
              )}
            </TableBody>
          </Table>
        </TableContainer>
      </Paper>

      {/* Диалог создания случая обслуживания */}
      <CreateEncounterDialog
        open={createDialogOpen}
        onClose={() => setCreateDialogOpen(false)}
        patientId={patientId!}
        onCreate={(dto) => createMutation.mutate(dto)}
        isLoading={createMutation.isPending}
      />
    </Box>
  )
}

interface CreateEncounterDialogProps {
  open: boolean
  onClose: () => void
  patientId: string
  onCreate: (dto: CreateEncounterDto) => void
  isLoading: boolean
}

const CreateEncounterDialog: React.FC<CreateEncounterDialogProps> = ({
  open,
  onClose,
  patientId,
  onCreate,
  isLoading,
}) => {
  const [formData, setFormData] = useState<CreateEncounterDto>({
    patientId,
    type: EncounterType.Visit,
    class: EncounterClass.Ambulatory,
    startTime: new Date().toISOString(),
    chiefComplaint: '',
  })

  const handleSubmit = () => {
    onCreate(formData)
  }

  return (
    <Dialog open={open} onClose={onClose} maxWidth="sm" fullWidth>
      <DialogTitle>Создать случай обслуживания</DialogTitle>
      <DialogContent>
        <Stack spacing={2} sx={{ mt: 1 }}>
          <FormControl fullWidth>
            <InputLabel>Тип случая</InputLabel>
            <Select
              value={formData.type}
              label="Тип случая"
              onChange={(e) => setFormData({ ...formData, type: parseInt(e.target.value) as EncounterType })}
            >
              {Object.entries(ENCOUNTER_TYPE_LABELS).map(([value, label]) => (
                <MenuItem key={value} value={parseInt(value)}>
                  {label}
                </MenuItem>
              ))}
            </Select>
          </FormControl>

          <TextField
            fullWidth
            label="Причина обращения"
            multiline
            rows={3}
            value={formData.chiefComplaint}
            onChange={(e) => setFormData({ ...formData, chiefComplaint: e.target.value })}
          />
        </Stack>
      </DialogContent>
      <DialogActions>
        <Button onClick={onClose}>Отмена</Button>
        <Button
          variant="contained"
          onClick={handleSubmit}
          disabled={isLoading}
        >
          Создать
        </Button>
      </DialogActions>
    </Dialog>
  )
}

