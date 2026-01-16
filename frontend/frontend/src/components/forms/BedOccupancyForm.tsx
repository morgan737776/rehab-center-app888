import { useState, useEffect } from 'react'
import {
  Dialog,
  DialogTitle,
  DialogContent,
  DialogActions,
  Button,
  TextField,
  Grid,
  Box,
  Typography,
  Alert,
  Autocomplete,
} from '@mui/material'
import { api } from '@/services/api'
import { patientsService } from '@/services/patients.service'
import { useQuery } from '@tanstack/react-query'

interface BedOccupancyFormProps {
  open: boolean
  onClose: () => void
  onSuccess: () => void | Promise<void>
  bedId: string
  mode: 'admit' | 'discharge'
  currentPatientId?: string
  currentPatientName?: string
}

export const BedOccupancyForm = ({
  open,
  onClose,
  onSuccess,
  bedId,
  mode,
  currentPatientId,
  currentPatientName,
}: BedOccupancyFormProps) => {
  const [formData, setFormData] = useState({
    patientId: '',
    admissionDate: new Date().toISOString().split('T')[0],
    plannedDischargeDate: '',
    admissionReason: '',
    dischargeDate: new Date().toISOString().split('T')[0],
    dischargeReason: '',
  })
  const [loading, setLoading] = useState(false)
  const [error, setError] = useState<string | null>(null)

  const { data: patients = [] } = useQuery({
    queryKey: ['patients'],
    queryFn: () => patientsService.getAll(),
    enabled: mode === 'admit',
  })

  useEffect(() => {
    if (open) {
      if (mode === 'admit') {
        setFormData({
          patientId: '',
          admissionDate: new Date().toISOString().split('T')[0],
          plannedDischargeDate: '',
          admissionReason: '',
          dischargeDate: '',
          dischargeReason: '',
        })
      } else {
        setFormData({
          patientId: currentPatientId || '',
          admissionDate: '',
          plannedDischargeDate: '',
          admissionReason: '',
          dischargeDate: new Date().toISOString().split('T')[0],
          dischargeReason: '',
        })
      }
      setError(null)
    }
  }, [open, mode, currentPatientId])

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault()
    
    // Валидация
    if (mode === 'admit' && !formData.patientId) {
      setError('Необходимо выбрать пациента')
      return
    }

    setLoading(true)
    setError(null)

    try {
      if (mode === 'admit') {
        const requestData = {
          patientId: formData.patientId,
          admissionDate: formData.admissionDate ? new Date(formData.admissionDate).toISOString() : undefined,
          plannedDischargeDate: formData.plannedDischargeDate
            ? new Date(formData.plannedDischargeDate).toISOString()
            : undefined,
          admissionReason: formData.admissionReason || undefined,
        }
        console.log('Заселение пациента:', { bedId, formData, requestData })
        
        // Проверка валидности patientId (должен быть GUID)
        if (!formData.patientId || formData.patientId.trim() === '') {
          setError('Необходимо выбрать пациента')
          setLoading(false)
          return
        }
        
        // Проверка формата GUID
        const guidRegex = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i
        if (!guidRegex.test(formData.patientId)) {
          console.error('Некорректный формат patientId:', formData.patientId)
          setError('Некорректный идентификатор пациента. Попробуйте выбрать пациента снова.')
          setLoading(false)
          return
        }
        
        console.log('Отправка запроса:', { bedId, requestData })
        const response = await api.post(`/beds/${bedId}/admit`, requestData)
        console.log('Ответ при заселении:', response.data)
      } else {
        console.log('Выписка пациента:', { bedId, currentPatientId, formData })
        const response = await api.post(`/beds/${bedId}/discharge`, {
          patientId: currentPatientId || undefined,
          dischargeDate: formData.dischargeDate ? new Date(formData.dischargeDate).toISOString() : undefined,
          dischargeReason: formData.dischargeReason || undefined,
        })
        console.log('Ответ при выписке:', response.data)
      }

      // Ждем немного, чтобы убедиться, что данные сохранились в БД
      await new Promise(resolve => setTimeout(resolve, 100))
      
      // Вызываем onSuccess и ждем его выполнения
      await Promise.resolve(onSuccess())
      onClose()
    } catch (err: any) {
      console.error('Ошибка при заселении/выписке:', err)
      console.error('Детали ошибки:', {
        status: err.response?.status,
        data: err.response?.data,
        message: err.message,
        fullResponse: err.response
      })
      
      // Выводим полные детали ошибки в консоль
      if (err.response?.data) {
        console.error('Полные детали ответа сервера:', JSON.stringify(err.response.data, null, 2))
      }
      
      const errorMessage = err.response?.data?.message 
        || err.response?.data?.error 
        || (err.response?.data?.errors ? JSON.stringify(err.response.data.errors) : null)
        || err.message 
        || 'Ошибка при сохранении'
      setError(errorMessage)
    } finally {
      setLoading(false)
    }
  }

  return (
    <Dialog open={open} onClose={onClose} maxWidth="sm" fullWidth>
      <form onSubmit={handleSubmit}>
        <DialogTitle>
          {mode === 'admit' ? 'Заселить пациента' : 'Выписать пациента'}
        </DialogTitle>
        <DialogContent dividers>
          {error && (
            <Alert severity="error" sx={{ mb: 2 }}>
              {error}
            </Alert>
          )}

          {mode === 'admit' ? (
            <Grid container spacing={2} sx={{ mt: 1 }}>
              <Grid item xs={12}>
                <Autocomplete
                  options={patients}
                  getOptionLabel={(option) => option?.fullName || ''}
                  value={patients.find((p) => p.id === formData.patientId) || null}
                  onChange={(_, value) => {
                    console.log('Выбран пациент:', value)
                    const patientId = value?.id || ''
                    console.log('Установлен patientId:', patientId)
                    setFormData((prev) => {
                      const newData = { ...prev, patientId }
                      console.log('Новые данные формы:', newData)
                      return newData
                    })
                  }}
                  isOptionEqualToValue={(option, value) => option.id === value.id}
                  renderInput={(params) => (
                    <TextField {...params} required label="Пациент" />
                  )}
                />
              </Grid>
              <Grid item xs={12} sm={6}>
                <TextField
                  fullWidth
                  required
                  label="Дата заселения"
                  type="date"
                  value={formData.admissionDate}
                  onChange={(e) => setFormData((prev) => ({ ...prev, admissionDate: e.target.value }))}
                  InputLabelProps={{ shrink: true }}
                />
              </Grid>
              <Grid item xs={12} sm={6}>
                <TextField
                  fullWidth
                  label="Плановая дата выписки"
                  type="date"
                  value={formData.plannedDischargeDate}
                  onChange={(e) =>
                    setFormData((prev) => ({ ...prev, plannedDischargeDate: e.target.value }))
                  }
                  InputLabelProps={{ shrink: true }}
                />
              </Grid>
              <Grid item xs={12}>
                <TextField
                  fullWidth
                  label="Причина заселения"
                  multiline
                  rows={3}
                  value={formData.admissionReason}
                  onChange={(e) => setFormData((prev) => ({ ...prev, admissionReason: e.target.value }))}
                />
              </Grid>
            </Grid>
          ) : (
            <Grid container spacing={2} sx={{ mt: 1 }}>
              <Grid item xs={12}>
                <Typography variant="body1">
                  <strong>Пациент:</strong> {currentPatientName || 'Не указан'}
                </Typography>
              </Grid>
              <Grid item xs={12}>
                <TextField
                  fullWidth
                  required
                  label="Дата выписки"
                  type="date"
                  value={formData.dischargeDate}
                  onChange={(e) => setFormData((prev) => ({ ...prev, dischargeDate: e.target.value }))}
                  InputLabelProps={{ shrink: true }}
                />
              </Grid>
              <Grid item xs={12}>
                <TextField
                  fullWidth
                  label="Причина выписки"
                  multiline
                  rows={3}
                  value={formData.dischargeReason}
                  onChange={(e) => setFormData((prev) => ({ ...prev, dischargeReason: e.target.value }))}
                />
              </Grid>
            </Grid>
          )}
        </DialogContent>
        <DialogActions>
          <Button onClick={onClose} disabled={loading}>
            Отмена
          </Button>
          <Button type="submit" variant="contained" disabled={loading}>
            {loading ? 'Сохранение...' : mode === 'admit' ? 'Заселить' : 'Выписать'}
          </Button>
        </DialogActions>
      </form>
    </Dialog>
  )
}


