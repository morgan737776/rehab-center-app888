import { useState } from 'react'
import {
  Box,
  Typography,
  Button,
  Card,
  CardContent,
  Chip,
  Dialog,
  DialogTitle,
  DialogContent,
  DialogActions,
  TextField,
  Grid,
  Alert,
  IconButton,
  Stack,
  Paper,
  Divider,
  Select,
  MenuItem,
  FormControl,
  InputLabel,
  Autocomplete,
} from '@mui/material'
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query'
import {
  medicalHistoryService,
  MedicalHistoryEntryDto,
  CreateMedicalHistoryEntryDto,
  UpdateMedicalHistoryEntryDto,
} from '@/services/medicalHistory.service'
import { LoadingSpinner } from '@/components/common/LoadingSpinner'
import AddIcon from '@mui/icons-material/Add'
import EditIcon from '@mui/icons-material/Edit'
import DeleteIcon from '@mui/icons-material/Delete'
import HistoryIcon from '@mui/icons-material/History'
import { format, parseISO } from 'date-fns'
import { ru } from 'date-fns/locale'

interface MedicalHistoryTimelineProps {
  patientId: string
}

const ENTRY_TYPES = [
  { value: 'diagnosis', label: 'Диагноз' },
  { value: 'appointment', label: 'Назначение' },
  { value: 'procedure', label: 'Процедура' },
  { value: 'medication', label: 'Лекарство' },
  { value: 'lab_result', label: 'Лабораторный результат' },
  { value: 'hospitalization', label: 'Госпитализация' },
  { value: 'discharge', label: 'Выписка' },
  { value: 'progress_note', label: 'Заметка о прогрессе' },
  { value: 'observation', label: 'Наблюдение' },
  { value: 'file_upload', label: 'Загрузка файла' },
]

const ENTRY_ICONS: Record<string, string> = {
  diagnosis: '🏥',
  appointment: '📅',
  procedure: '⚕️',
  medication: '💊',
  lab_result: '🧪',
  hospitalization: '🏥',
  discharge: '✅',
  progress_note: '📝',
  observation: '👁️',
  file_upload: '📄',
}

export const MedicalHistoryTimeline = ({ patientId }: MedicalHistoryTimelineProps) => {
  const queryClient = useQueryClient()
  const [formOpen, setFormOpen] = useState(false)
  const [editEntry, setEditEntry] = useState<MedicalHistoryEntryDto | null>(null)
  const [filters, setFilters] = useState({
    entryType: '',
    category: '',
    startDate: '',
    endDate: '',
    page: 1,
    pageSize: 50,
  })
  const [formData, setFormData] = useState<CreateMedicalHistoryEntryDto>({
    patientId,
    entryType: 'progress_note',
    title: '',
    description: '',
    category: '',
    tags: [],
  })

  const { data: historyData, isLoading } = useQuery({
    queryKey: ['medical-history', patientId, filters],
    queryFn: () =>
      medicalHistoryService.getByPatient(patientId, {
        entryType: filters.entryType || undefined,
        category: filters.category || undefined,
        startDate: filters.startDate || undefined,
        endDate: filters.endDate || undefined,
        page: filters.page,
        pageSize: filters.pageSize,
      }),
  })

  const { data: timelineData } = useQuery({
    queryKey: ['medical-history-timeline', patientId, filters.startDate, filters.endDate],
    queryFn: () =>
      medicalHistoryService.getTimeline(
        patientId,
        filters.startDate || undefined,
        filters.endDate || undefined
      ),
    enabled: !filters.entryType && !filters.category, // Timeline view when no filters
  })

  const createMutation = useMutation({
    mutationFn: (dto: CreateMedicalHistoryEntryDto) => medicalHistoryService.create(dto),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['medical-history', patientId] })
      queryClient.invalidateQueries({ queryKey: ['medical-history-timeline', patientId] })
      setFormOpen(false)
      setFormData({
        patientId,
        entryType: 'progress_note',
        title: '',
        description: '',
        category: '',
        tags: [],
      })
      alert('Запись успешно добавлена')
    },
    onError: (error: any) => {
      alert(error.response?.data?.message || 'Ошибка добавления записи')
    },
  })

  const updateMutation = useMutation({
    mutationFn: ({ id, dto }: { id: string; dto: UpdateMedicalHistoryEntryDto }) =>
      medicalHistoryService.update(id, dto),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['medical-history', patientId] })
      queryClient.invalidateQueries({ queryKey: ['medical-history-timeline', patientId] })
      setFormOpen(false)
      setEditEntry(null)
      alert('Запись успешно обновлена')
    },
    onError: (error: any) => {
      alert(error.response?.data?.message || 'Ошибка обновления записи')
    },
  })

  const deleteMutation = useMutation({
    mutationFn: (id: string) => medicalHistoryService.delete(id),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['medical-history', patientId] })
      queryClient.invalidateQueries({ queryKey: ['medical-history-timeline', patientId] })
      alert('Запись удалена')
    },
    onError: (error: any) => {
      alert(error.response?.data?.message || 'Ошибка удаления')
    },
  })

  const handleAdd = () => {
    setEditEntry(null)
    setFormData({
      patientId,
      entryType: 'progress_note',
      title: '',
      description: '',
      category: '',
      tags: [],
    })
    setFormOpen(true)
  }

  const handleEdit = (entry: MedicalHistoryEntryDto) => {
    setEditEntry(entry)
    setFormData({
      patientId,
      entryType: entry.entryType,
      title: entry.title,
      description: entry.description || '',
      category: entry.category || '',
      tags: entry.tags || [],
      entryDate: entry.entryDate,
    })
    setFormOpen(true)
  }

  const handleSave = () => {
    if (editEntry) {
      updateMutation.mutate({ id: editEntry.id, dto: formData })
    } else {
      createMutation.mutate(formData)
    }
  }

  const getEntryTypeColor = (type: string): 'primary' | 'secondary' | 'success' | 'warning' | 'error' | 'info' => {
    switch (type) {
      case 'diagnosis':
        return 'error'
      case 'hospitalization':
        return 'warning'
      case 'discharge':
        return 'success'
      case 'medication':
        return 'info'
      default:
        return 'primary'
    }
  }

  if (isLoading) {
    return <LoadingSpinner />
  }

  const entries = historyData?.items || []
  const timeline = timelineData || []

  return (
    <Box>
      <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', mb: 2 }}>
        <Box sx={{ display: 'flex', alignItems: 'center', gap: 1 }}>
          <HistoryIcon />
          <Typography variant="h6">История болезни</Typography>
        </Box>
        <Button variant="contained" startIcon={<AddIcon />} onClick={handleAdd} size="small">
          Добавить запись
        </Button>
      </Box>

      {/* Filters */}
      <Paper sx={{ p: 2, mb: 2 }}>
        <Grid container spacing={2}>
          <Grid item xs={12} sm={6} md={3}>
            <FormControl fullWidth size="small">
              <InputLabel>Тип записи</InputLabel>
              <Select
                value={filters.entryType}
                label="Тип записи"
                onChange={(e) => setFilters({ ...filters, entryType: e.target.value, page: 1 })}
              >
                <MenuItem value="">Все типы</MenuItem>
                {ENTRY_TYPES.map((type) => (
                  <MenuItem key={type.value} value={type.value}>
                    {type.label}
                  </MenuItem>
                ))}
              </Select>
            </FormControl>
          </Grid>
          <Grid item xs={12} sm={6} md={3}>
            <TextField
              fullWidth
              size="small"
              label="С даты"
              type="date"
              value={filters.startDate}
              onChange={(e) => setFilters({ ...filters, startDate: e.target.value, page: 1 })}
              InputLabelProps={{ shrink: true }}
            />
          </Grid>
          <Grid item xs={12} sm={6} md={3}>
            <TextField
              fullWidth
              size="small"
              label="До даты"
              type="date"
              value={filters.endDate}
              onChange={(e) => setFilters({ ...filters, endDate: e.target.value, page: 1 })}
              InputLabelProps={{ shrink: true }}
            />
          </Grid>
          <Grid item xs={12} sm={6} md={3}>
            <TextField
              fullWidth
              size="small"
              label="Категория"
              value={filters.category}
              onChange={(e) => setFilters({ ...filters, category: e.target.value, page: 1 })}
            />
          </Grid>
        </Grid>
      </Paper>

      {entries.length === 0 ? (
        <Alert severity="info">Записи в истории болезни отсутствуют</Alert>
      ) : (
        <Box>
          {/* Timeline view */}
          {!filters.entryType && !filters.category && timeline.length > 0 && (
            <Box>
              {timeline.map((day) => (
                <Card key={day.date} sx={{ mb: 2 }}>
                  <CardContent>
                    <Typography variant="h6" gutterBottom>
                      {format(parseISO(day.date), 'EEEE, d MMMM yyyy', { locale: ru })}
                    </Typography>
                    <Divider sx={{ mb: 2 }} />
                    <Stack spacing={2}>
                      {day.entries.map((entry) => (
                        <Paper key={entry.id} variant="outlined" sx={{ p: 2 }}>
                          <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'start', mb: 1 }}>
                            <Box sx={{ display: 'flex', alignItems: 'center', gap: 1 }}>
                              <Typography variant="h5">{ENTRY_ICONS[entry.entryType] || '📋'}</Typography>
                              <Box>
                                <Chip
                                  label={ENTRY_TYPES.find((t) => t.value === entry.entryType)?.label || entry.entryType}
                                  color={getEntryTypeColor(entry.entryType)}
                                  size="small"
                                  sx={{ mr: 1 }}
                                />
                                <Typography variant="subtitle1" fontWeight="medium">
                                  {entry.title}
                                </Typography>
                              </Box>
                            </Box>
                            <Stack direction="row" spacing={0.5}>
                              <IconButton size="small" onClick={() => handleEdit(entry)}>
                                <EditIcon fontSize="small" />
                              </IconButton>
                              <IconButton
                                size="small"
                                color="error"
                                onClick={() => {
                                  if (confirm('Удалить запись?')) {
                                    deleteMutation.mutate(entry.id)
                                  }
                                }}
                              >
                                <DeleteIcon fontSize="small" />
                              </IconButton>
                            </Stack>
                          </Box>
                          {entry.description && (
                            <Typography variant="body2" color="text.secondary" sx={{ mt: 1 }}>
                              {entry.description}
                            </Typography>
                          )}
                          {entry.createdBy && (
                            <Typography variant="caption" color="text.secondary" sx={{ mt: 1, display: 'block' }}>
                              Автор: {entry.createdBy}
                            </Typography>
                          )}
                          {entry.tags && entry.tags.length > 0 && (
                            <Stack direction="row" spacing={0.5} sx={{ mt: 1 }}>
                              {entry.tags.map((tag, idx) => (
                                <Chip key={idx} label={tag} size="small" variant="outlined" />
                              ))}
                            </Stack>
                          )}
                        </Paper>
                      ))}
                    </Stack>
                  </CardContent>
                </Card>
              ))}
            </Box>
          )}

          {/* List view when filters are applied */}
          {(filters.entryType || filters.category) && (
            <Stack spacing={2}>
              {entries.map((entry) => (
                <Card key={entry.id}>
                  <CardContent>
                    <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'start' }}>
                      <Box sx={{ flexGrow: 1 }}>
                        <Box sx={{ display: 'flex', alignItems: 'center', gap: 1, mb: 1 }}>
                          <Chip
                            label={ENTRY_TYPES.find((t) => t.value === entry.entryType)?.label || entry.entryType}
                            color={getEntryTypeColor(entry.entryType)}
                            size="small"
                          />
                          <Typography variant="subtitle1" fontWeight="medium">
                            {entry.title}
                          </Typography>
                          <Typography variant="caption" color="text.secondary">
                            {format(parseISO(entry.entryDate), 'dd.MM.yyyy HH:mm', { locale: ru })}
                          </Typography>
                        </Box>
                        {entry.description && (
                          <Typography variant="body2" color="text.secondary" sx={{ mt: 1 }}>
                            {entry.description}
                          </Typography>
                        )}
                        {entry.createdBy && (
                          <Typography variant="caption" color="text.secondary" sx={{ mt: 1, display: 'block' }}>
                            Автор: {entry.createdBy}
                          </Typography>
                        )}
                      </Box>
                      <Stack direction="row" spacing={0.5}>
                        <IconButton size="small" onClick={() => handleEdit(entry)}>
                          <EditIcon fontSize="small" />
                        </IconButton>
                        <IconButton
                          size="small"
                          color="error"
                          onClick={() => {
                            if (confirm('Удалить запись?')) {
                              deleteMutation.mutate(entry.id)
                            }
                          }}
                        >
                          <DeleteIcon fontSize="small" />
                        </IconButton>
                      </Stack>
                    </Box>
                  </CardContent>
                </Card>
              ))}
            </Stack>
          )}
        </Box>
      )}

      {/* Dialog */}
      <Dialog open={formOpen} onClose={() => setFormOpen(false)} maxWidth="md" fullWidth>
        <DialogTitle>{editEntry ? 'Редактирование записи' : 'Добавление записи'}</DialogTitle>
        <DialogContent>
          <Grid container spacing={2} sx={{ mt: 1 }}>
            <Grid item xs={12} sm={6}>
              <FormControl fullWidth size="small">
                <InputLabel>Тип записи</InputLabel>
                <Select
                  value={formData.entryType}
                  label="Тип записи"
                  onChange={(e) => setFormData({ ...formData, entryType: e.target.value })}
                >
                  {ENTRY_TYPES.map((type) => (
                    <MenuItem key={type.value} value={type.value}>
                      {type.label}
                    </MenuItem>
                  ))}
                </Select>
              </FormControl>
            </Grid>
            <Grid item xs={12} sm={6}>
              <TextField
                fullWidth
                size="small"
                label="Дата записи"
                type="datetime-local"
                value={formData.entryDate ? formData.entryDate.replace('Z', '').slice(0, 16) : ''}
                onChange={(e) =>
                  setFormData({ ...formData, entryDate: e.target.value ? new Date(e.target.value).toISOString() : undefined })
                }
                InputLabelProps={{ shrink: true }}
              />
            </Grid>
            <Grid item xs={12}>
              <TextField
                fullWidth
                required
                label="Название"
                value={formData.title}
                onChange={(e) => setFormData({ ...formData, title: e.target.value })}
                size="small"
              />
            </Grid>
            <Grid item xs={12}>
              <TextField
                fullWidth
                label="Описание"
                multiline
                rows={4}
                value={formData.description || ''}
                onChange={(e) => setFormData({ ...formData, description: e.target.value })}
                size="small"
              />
            </Grid>
            <Grid item xs={12} sm={6}>
              <TextField
                fullWidth
                label="Категория"
                value={formData.category || ''}
                onChange={(e) => setFormData({ ...formData, category: e.target.value })}
                size="small"
              />
            </Grid>
            <Grid item xs={12} sm={6}>
              <Autocomplete
                multiple
                freeSolo
                options={[]}
                value={formData.tags || []}
                onChange={(_, newValue) => setFormData({ ...formData, tags: newValue })}
                renderInput={(params) => <TextField {...params} label="Теги" size="small" />}
              />
            </Grid>
          </Grid>
        </DialogContent>
        <DialogActions>
          <Button onClick={() => setFormOpen(false)}>Отмена</Button>
          <Button
            variant="contained"
            onClick={handleSave}
            disabled={createMutation.isPending || updateMutation.isPending || !formData.title}
          >
            {editEntry ? 'Сохранить' : 'Добавить'}
          </Button>
        </DialogActions>
      </Dialog>
    </Box>
  )
}


