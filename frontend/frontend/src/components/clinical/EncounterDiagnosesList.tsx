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
  Alert,
  Stack,
  Tooltip,
  Dialog,
  DialogTitle,
  DialogContent,
  DialogActions,
  TextField,
  FormControl,
  InputLabel,
  Select,
  MenuItem,
  Autocomplete,
  CircularProgress,
} from '@mui/material'
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query'
import { LoadingSpinner } from '@/components/common/LoadingSpinner'
import { encounterDiagnosesService } from '@/services/clinical/encounterDiagnoses.service'
import { DiagnosisType, DiagnosisStatus } from '@/types/clinical.types'
import type { EncounterDiagnosis, CreateEncounterDiagnosisDto } from '@/types/clinical.types'
import { icd10Service } from '@/services/icd10.service'
import AddIcon from '@mui/icons-material/Add'
import EditIcon from '@mui/icons-material/Edit'
import DeleteIcon from '@mui/icons-material/Delete'
import StarIcon from '@mui/icons-material/Star'
import StarBorderIcon from '@mui/icons-material/StarBorder'
import FormControlLabel from '@mui/material/FormControlLabel'
import Checkbox from '@mui/material/Checkbox'
import { format, parseISO } from 'date-fns'
import { ru } from 'date-fns/locale'

interface EncounterDiagnosesListProps {
  encounterId: string
  onSelectDiagnosis?: (diagnosis: EncounterDiagnosis) => void
}

const DIAGNOSIS_TYPE_LABELS: Record<DiagnosisType, string> = {
  [DiagnosisType.Main]: 'Основной',
  [DiagnosisType.Complication]: 'Осложнение',
  [DiagnosisType.Concomitant]: 'Сопутствующий',
}

const DIAGNOSIS_STATUS_LABELS: Record<DiagnosisStatus, string> = {
  [DiagnosisStatus.Preliminary]: 'Предварительный',
  [DiagnosisStatus.Confirmed]: 'Подтвержденный',
  [DiagnosisStatus.RuledOut]: 'Исключен',
}

const DIAGNOSIS_STATUS_COLORS: Record<DiagnosisStatus, 'default' | 'primary' | 'success' | 'error' | 'warning'> = {
  [DiagnosisStatus.Preliminary]: 'warning',
  [DiagnosisStatus.Confirmed]: 'success',
  [DiagnosisStatus.RuledOut]: 'error',
}

export const EncounterDiagnosesList: React.FC<EncounterDiagnosesListProps> = ({
  encounterId,
  onSelectDiagnosis,
}) => {
  const [createDialogOpen, setCreateDialogOpen] = useState(false)
  const [formData, setFormData] = useState<CreateEncounterDiagnosisDto>({
    encounterId,
    patientId: '', // Будет заполнено из encounter
    icd10Code: '',
    icd10Description: '',
    description: '',
    type: DiagnosisType.Main,
    status: DiagnosisStatus.Preliminary,
    isPrimary: false,
    // ⭐ ПРОБЛЕМНЫЙ СПИСОК (Problem List Management v4.1)
    addToProblemList: false,
    parentDiagnosisId: undefined,
  })
  const [icd10SearchQuery, setIcd10SearchQuery] = useState('')
  const queryClient = useQueryClient()

  const { data: diagnoses, isLoading, error } = useQuery({
    queryKey: ['encounter-diagnoses', encounterId],
    queryFn: () => encounterDiagnosesService.getByEncounterId(encounterId),
  })

  const { data: icd10Codes = [], isLoading: searchingICD10 } = useQuery({
    queryKey: ['icd10-search', icd10SearchQuery],
    queryFn: async () => {
      if (icd10SearchQuery.length < 1) {
        // Если запрос пустой, загружаем первые 50 популярных кодов
        const codes = await icd10Service.search(undefined, 50)
        return codes.map(item => ({ code: item.code, description: item.description }))
      }
      const codes = await icd10Service.search(icd10SearchQuery, 50)
      return codes.map(item => ({ code: item.code, description: item.description }))
    },
    enabled: createDialogOpen, // Загружаем только когда диалог открыт
    staleTime: 5 * 60 * 1000, // Кэш на 5 минут
  })

  const createMutation = useMutation({
    mutationFn: (dto: CreateEncounterDiagnosisDto) => encounterDiagnosesService.create(dto),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['encounter-diagnoses', encounterId] })
      setCreateDialogOpen(false)
      setFormData({
        encounterId,
        patientId: formData.patientId || '',
        icd10Code: '',
        icd10Description: '',
        description: '',
        type: DiagnosisType.Main,
        status: DiagnosisStatus.Preliminary,
        isPrimary: false,
        addToProblemList: false,
        parentDiagnosisId: undefined,
      })
    },
  })

  const deleteMutation = useMutation({
    mutationFn: (id: string) => encounterDiagnosesService.delete(id),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['encounter-diagnoses', encounterId] })
    },
  })

  const setPrimaryMutation = useMutation({
    mutationFn: (id: string) => encounterDiagnosesService.setPrimary(id),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['encounter-diagnoses', encounterId] })
    },
  })

  const handleCreate = () => {
    createMutation.mutate(formData)
  }

  if (isLoading) return <LoadingSpinner />

  if (error) {
    return (
      <Alert severity="error">
        Ошибка при загрузке диагнозов: {error instanceof Error ? error.message : 'Неизвестная ошибка'}
      </Alert>
    )
  }

  const diagnosesList = diagnoses || []

  return (
    <Box>
      <Stack direction="row" justifyContent="space-between" alignItems="center" sx={{ mb: 2 }}>
        <Typography variant="h6">Диагнозы</Typography>
        <Button variant="contained" startIcon={<AddIcon />} onClick={() => setCreateDialogOpen(true)}>
          Добавить диагноз
        </Button>
      </Stack>

      <TableContainer component={Paper}>
        <Table>
          <TableHead>
            <TableRow>
              <TableCell width={50}>Основной</TableCell>
              <TableCell>Код МКБ-10</TableCell>
              <TableCell>Описание</TableCell>
              <TableCell>Тип</TableCell>
              <TableCell>Статус</TableCell>
              <TableCell>Дата установления</TableCell>
              <TableCell>Действия</TableCell>
            </TableRow>
          </TableHead>
          <TableBody>
            {diagnosesList.length === 0 ? (
              <TableRow>
                <TableCell colSpan={7} align="center">
                  <Typography variant="body2" color="text.secondary">
                    Диагнозы не найдены
                  </Typography>
                </TableCell>
              </TableRow>
            ) : (
              diagnosesList.map((diagnosis) => (
                <TableRow key={diagnosis.id} hover>
                  <TableCell>
                    {diagnosis.isPrimary ? (
                      <Tooltip title="Основной диагноз">
                        <StarIcon color="primary" />
                      </Tooltip>
                    ) : (
                      <Tooltip title="Установить как основной">
                        <IconButton
                          size="small"
                          onClick={() => setPrimaryMutation.mutate(diagnosis.id)}
                          disabled={setPrimaryMutation.isPending}
                        >
                          <StarBorderIcon />
                        </IconButton>
                      </Tooltip>
                    )}
                  </TableCell>
                  <TableCell>
                    <Typography variant="body2" fontWeight="bold">
                      {diagnosis.icd10Code}
                    </Typography>
                    {diagnosis.icd10Description && (
                      <Typography variant="caption" color="text.secondary" display="block">
                        {diagnosis.icd10Description}
                      </Typography>
                    )}
                  </TableCell>
                  <TableCell>
                    <Typography variant="body2">{diagnosis.description}</Typography>
                  </TableCell>
                  <TableCell>
                    <Chip
                      label={DIAGNOSIS_TYPE_LABELS[diagnosis.type] || diagnosis.type}
                      size="small"
                      variant="outlined"
                    />
                  </TableCell>
                  <TableCell>
                    <Chip
                      label={DIAGNOSIS_STATUS_LABELS[diagnosis.status] || diagnosis.status}
                      color={DIAGNOSIS_STATUS_COLORS[diagnosis.status]}
                      size="small"
                    />
                  </TableCell>
                  <TableCell>
                    {format(parseISO(diagnosis.diagnosedDate), 'dd.MM.yyyy', { locale: ru })}
                  </TableCell>
                  <TableCell>
                    <Stack direction="row" spacing={1}>
                      {onSelectDiagnosis && (
                        <Tooltip title="Редактировать">
                          <IconButton
                            size="small"
                            onClick={() => onSelectDiagnosis(diagnosis)}
                          >
                            <EditIcon />
                          </IconButton>
                        </Tooltip>
                      )}
                      <Tooltip title="Удалить">
                        <IconButton
                          size="small"
                          color="error"
                          onClick={() => deleteMutation.mutate(diagnosis.id)}
                          disabled={deleteMutation.isPending}
                        >
                          <DeleteIcon />
                        </IconButton>
                      </Tooltip>
                    </Stack>
                  </TableCell>
                </TableRow>
              ))
            )}
          </TableBody>
        </Table>
      </TableContainer>

      {/* Диалог создания диагноза */}
      <Dialog open={createDialogOpen} onClose={() => setCreateDialogOpen(false)} maxWidth="sm" fullWidth>
        <DialogTitle>Добавить диагноз</DialogTitle>
        <DialogContent>
          <Stack spacing={2} sx={{ mt: 1 }}>
            <Autocomplete
              options={icd10Codes}
              getOptionLabel={(option) => `${option.code} - ${option.description}`}
              loading={searchingICD10}
              onInputChange={(_, value) => setIcd10SearchQuery(value)}
              onChange={(_, value) => {
                if (value) {
                  setFormData(prev => ({ ...prev, icd10Code: value.code, description: value.description || prev.description }))
                }
              }}
              renderInput={(params) => (
                <TextField
                  {...params}
                  label="Поиск по МКБ-10"
                  placeholder="Введите код или название"
                  InputProps={{
                    ...params.InputProps,
                    endAdornment: (
                      <>
                        {searchingICD10 ? <CircularProgress size={20} /> : null}
                        {params.InputProps.endAdornment}
                      </>
                    ),
                  }}
                />
              )}
            />

            <TextField
              fullWidth
              label="Код МКБ-10"
              value={formData.icd10Code}
              onChange={(e) => setFormData(prev => ({ ...prev, icd10Code: e.target.value }))}
              placeholder="Например: M54.5"
              required
            />

            <TextField
              fullWidth
              label="Описание диагноза"
              multiline
              rows={3}
              value={formData.description}
              onChange={(e) => setFormData(prev => ({ ...prev, description: e.target.value }))}
              required
            />

            <FormControl fullWidth>
              <InputLabel>Тип диагноза</InputLabel>
              <Select
                value={formData.type}
                label="Тип диагноза"
                onChange={(e) => setFormData(prev => ({ ...prev, type: e.target.value as DiagnosisType }))}
              >
                {Object.entries(DIAGNOSIS_TYPE_LABELS).map(([value, label]) => (
                  <MenuItem key={value} value={parseInt(value)}>
                    {label}
                  </MenuItem>
                ))}
              </Select>
            </FormControl>

            <FormControl fullWidth>
              <InputLabel>Статус</InputLabel>
              <Select
                value={formData.status}
                label="Статус"
                onChange={(e) => setFormData(prev => ({ ...prev, status: e.target.value as DiagnosisStatus }))}
              >
                {Object.entries(DIAGNOSIS_STATUS_LABELS).map(([value, label]) => (
                  <MenuItem key={value} value={parseInt(value)}>
                    {label}
                  </MenuItem>
                ))}
              </Select>
            </FormControl>

            {/* ⭐ ПРОБЛЕМНЫЙ СПИСОК (Problem List Management v4.1) */}
            <FormControlLabel
              control={
                <Checkbox
                  checked={formData.addToProblemList || false}
                  onChange={(e) => setFormData(prev => ({ ...prev, addToProblemList: e.target.checked }))}
                />
              }
              label="Добавить в список хронических проблем"
            />
          </Stack>
        </DialogContent>
        <DialogActions>
          <Button onClick={() => setCreateDialogOpen(false)}>Отмена</Button>
          <Button
            variant="contained"
            onClick={handleCreate}
            disabled={createMutation.isPending || !formData.icd10Code || !formData.description}
          >
            {createMutation.isPending ? 'Создание...' : 'Создать'}
          </Button>
        </DialogActions>
      </Dialog>
    </Box>
  )
}

