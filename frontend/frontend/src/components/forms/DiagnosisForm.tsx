import { useState, useEffect } from 'react'
import {
  Dialog,
  DialogTitle,
  DialogContent,
  DialogActions,
  Button,
  TextField,
  Grid,
  MenuItem,
  Box,
  Typography,
  Autocomplete,
  CircularProgress,
} from '@mui/material'
import { api } from '@/services/api'
import { icd10Service, ICD10CodeDto } from '@/services/icd10.service'
import { useQuery } from '@tanstack/react-query'

interface DiagnosisFormProps {
  open: boolean
  onClose: () => void
  onSuccess: () => void
  patientId: string
  diagnosisId?: string
  initialData?: {
    icd10Code: string
    icd10Description: string
    diagnosisType: string
    diagnosisDate: string
    notes: string
    icd10ReferenceId?: string
  }
}

interface FormData {
  icd10Code: string
  icd10Description: string
  diagnosisType: string
  diagnosisDate: string
  notes: string
}

export const DiagnosisForm = ({ open, onClose, onSuccess, patientId, diagnosisId, initialData }: DiagnosisFormProps) => {
  const isEditMode = !!diagnosisId && !!initialData
  
  const [formData, setFormData] = useState<FormData>({
    icd10Code: '',
    icd10Description: '',
    diagnosisType: 'Основной',
    diagnosisDate: new Date().toISOString().split('T')[0],
    notes: '',
  })
  const [loading, setLoading] = useState(false)
  const [error, setError] = useState<string | null>(null)
  const [searchQuery, setSearchQuery] = useState('')
  const [selectedICD10, setSelectedICD10] = useState<ICD10CodeDto | null>(null)

  const { data: icd10Results = [], isLoading: searchingICD10 } = useQuery({
    queryKey: ['icd10-search', searchQuery],
    queryFn: () => icd10Service.search(searchQuery, 20),
    enabled: open && searchQuery.length >= 2,
  })

  // Загружаем ICD10 по ID, если есть initialData с icd10ReferenceId
  const { data: initialICD10 } = useQuery({
    queryKey: ['icd10-by-id', initialData?.icd10ReferenceId],
    queryFn: async () => {
      if (!initialData?.icd10ReferenceId) return null
      const codes = await icd10Service.search('', 10000)
      return codes.find(c => c.id === initialData.icd10ReferenceId) || null
    },
    enabled: !!initialData?.icd10ReferenceId && open,
  })

  useEffect(() => {
    if (initialICD10 && !selectedICD10) {
      setSelectedICD10(initialICD10)
    }
  }, [initialICD10, selectedICD10])

  useEffect(() => {
    if (selectedICD10 && !isEditMode) {
      // Только в режиме создания обновляем форму при выборе из справочника
      setFormData((prev) => ({
        ...prev,
        icd10Code: selectedICD10.code,
        icd10Description: selectedICD10.description,
      }))
    }
  }, [selectedICD10, isEditMode])

  // Сброс и заполнение формы при открытии/закрытии
  useEffect(() => {
    if (open) {
      if (isEditMode && initialData) {
        // Режим редактирования - заполняем форму данными
        console.log('=== DiagnosisForm: Filling form with initialData ===')
        console.log('initialData:', JSON.stringify(initialData, null, 2))
        console.log('isEditMode:', isEditMode)
        console.log('diagnosisId:', diagnosisId)
        
        // Нормализуем данные - проверяем оба варианта именования
        const normalizedData = {
          icd10Code: initialData.icd10Code || initialData.ICD10Code || '',
          icd10Description: initialData.icd10Description || initialData.ICD10Description || '',
          diagnosisType: initialData.diagnosisType || initialData.DiagnosisType || 'Основной',
          diagnosisDate: initialData.diagnosisDate || initialData.DiagnosisDate || new Date().toISOString().split('T')[0],
          notes: initialData.notes || initialData.Notes || '',
        }
        
        // Обрабатываем дату
        let dateStr = normalizedData.diagnosisDate
        if (dateStr) {
          if (dateStr.includes('T')) {
            dateStr = dateStr.split('T')[0]
          } else if (dateStr.includes(' ')) {
            dateStr = dateStr.split(' ')[0]
          } else if (dateStr.includes('/')) {
            // Формат DD/MM/YYYY или MM/DD/YYYY
            const parts = dateStr.split('/')
            if (parts.length === 3) {
              dateStr = `${parts[2]}-${parts[1].padStart(2, '0')}-${parts[0].padStart(2, '0')}`
            }
          }
        } else {
          dateStr = new Date().toISOString().split('T')[0]
        }
        
        const formDataToSet = {
          icd10Code: normalizedData.icd10Code,
          icd10Description: normalizedData.icd10Description,
          diagnosisType: normalizedData.diagnosisType,
          diagnosisDate: dateStr,
          notes: normalizedData.notes,
        }
        
        console.log('Normalized data:', normalizedData)
        console.log('Setting formData to:', formDataToSet)
        setFormData(formDataToSet)
        
        // Если есть icd10ReferenceId, загружаем справочник
        const refId = initialData.icd10ReferenceId || initialData.ICD10ReferenceId
        if (refId) {
          console.log('Has icd10ReferenceId:', refId)
          // Будет загружено через useQuery выше
        }
      } else {
        // Режим создания - сбрасываем форму
        console.log('=== DiagnosisForm: Creating new diagnosis ===')
        setFormData({
          icd10Code: '',
          icd10Description: '',
          diagnosisType: 'Основной',
          diagnosisDate: new Date().toISOString().split('T')[0],
          notes: '',
        })
        setSelectedICD10(null)
      }
      setError(null)
    } else {
      // Закрытие формы - полный сброс
      setFormData({
        icd10Code: '',
        icd10Description: '',
        diagnosisType: 'Основной',
        diagnosisDate: new Date().toISOString().split('T')[0],
        notes: '',
      })
      setSelectedICD10(null)
      setSearchQuery('')
      setError(null)
    }
  }, [open, isEditMode, initialData, diagnosisId])

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault()
    setLoading(true)
    setError(null)

    try {
      const payload = {
        icd10Code: formData.icd10Code,
        icd10Description: formData.icd10Description,
        icd10ReferenceId: selectedICD10?.id, // Передаем ID из справочника для связи
        diagnosisType: formData.diagnosisType,
        diagnosisDate: formData.diagnosisDate,
        notes: formData.notes || undefined,
      }

      if (isEditMode && diagnosisId) {
        await api.put(`/patients/${patientId}/diagnoses/${diagnosisId}`, payload)
      } else {
        await api.post(`/patients/${patientId}/diagnoses`, payload)
      }
      
      onSuccess()
      onClose()
      setFormData({
        icd10Code: '',
        icd10Description: '',
        diagnosisType: 'Основной',
        diagnosisDate: new Date().toISOString().split('T')[0],
        notes: '',
      })
      setSelectedICD10(null)
    } catch (err: any) {
      setError(err.response?.data?.message || err.message || 'Ошибка при сохранении')
    } finally {
      setLoading(false)
    }
  }

  return (
    <Dialog open={open} onClose={onClose} maxWidth="sm" fullWidth>
      <form onSubmit={handleSubmit}>
        <DialogTitle>{isEditMode ? 'Редактировать диагноз' : 'Добавить диагноз'}</DialogTitle>
        <DialogContent dividers>
          {error && (
            <Box sx={{ mb: 2 }}>
              <Typography color="error">{error}</Typography>
            </Box>
          )}

          <Grid container spacing={2} sx={{ mt: 1 }}>
            <Grid item xs={12}>
              <Autocomplete
                options={icd10Results}
                getOptionLabel={(option) => `${option.code} - ${option.description}`}
                loading={searchingICD10}
                onInputChange={(_, value) => setSearchQuery(value)}
                onChange={(_, value) => setSelectedICD10(value)}
                value={selectedICD10}
                renderInput={(params) => (
                  <TextField
                    {...params}
                    required
                    label="Поиск по МКБ-10"
                    placeholder="Введите код или название диагноза"
                    InputProps={{
                      ...params.InputProps,
                      endAdornment: (
                        <>
                          {searchingICD10 ? <CircularProgress color="inherit" size={20} /> : null}
                          {params.InputProps.endAdornment}
                        </>
                      ),
                    }}
                  />
                )}
              />
            </Grid>
            <Grid item xs={12}>
              <TextField
                fullWidth
                required
                label="Код МКБ-10"
                value={formData.icd10Code}
                onChange={(e) => setFormData((prev) => ({ ...prev, icd10Code: e.target.value }))}
                placeholder="Например: M54.5"
              />
            </Grid>
            <Grid item xs={12}>
              <TextField
                fullWidth
                required
                label="Диагноз"
                multiline
                rows={2}
                value={formData.icd10Description}
                onChange={(e) => setFormData((prev) => ({ ...prev, icd10Description: e.target.value }))}
              />
            </Grid>
            <Grid item xs={12} sm={6}>
              <TextField
                fullWidth
                required
                select
                label="Тип диагноза"
                value={formData.diagnosisType}
                onChange={(e) => setFormData((prev) => ({ ...prev, diagnosisType: e.target.value }))}
              >
                <MenuItem value="Основной">Основной</MenuItem>
                <MenuItem value="Сопутствующий">Сопутствующий</MenuItem>
                <MenuItem value="Осложнение">Осложнение</MenuItem>
              </TextField>
            </Grid>
            <Grid item xs={12} sm={6}>
              <TextField
                fullWidth
                required
                label="Дата диагноза"
                type="date"
                value={formData.diagnosisDate}
                onChange={(e) => setFormData((prev) => ({ ...prev, diagnosisDate: e.target.value }))}
                InputLabelProps={{ shrink: true }}
              />
            </Grid>
            <Grid item xs={12}>
              <TextField
                fullWidth
                label="Примечания"
                multiline
                rows={3}
                value={formData.notes}
                onChange={(e) => setFormData((prev) => ({ ...prev, notes: e.target.value }))}
              />
            </Grid>
          </Grid>
        </DialogContent>
        <DialogActions>
          <Button onClick={onClose} disabled={loading}>
            Отмена
          </Button>
          <Button type="submit" variant="contained" disabled={loading}>
            {loading ? 'Сохранение...' : 'Сохранить'}
          </Button>
        </DialogActions>
      </form>
    </Dialog>
  )
}

