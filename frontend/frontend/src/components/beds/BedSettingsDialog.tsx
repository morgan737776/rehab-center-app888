import {
  Dialog,
  DialogTitle,
  DialogContent,
  DialogActions,
  Button,
  TextField,
  FormControl,
  InputLabel,
  Select,
  MenuItem,
  Grid,
  Alert,
  Typography,
} from '@mui/material'
import { useState, useEffect } from 'react'
import { useQuery, useQueryClient } from '@tanstack/react-query'
import { api } from '@/services/api'
import { bedsService } from '@/services/beds.service'
import DeleteIcon from '@mui/icons-material/Delete'

interface BedSettingsDialogProps {
  open: boolean
  onClose: () => void
  onSuccess: () => void
  bedId: string | null
}

export const BedSettingsDialog = ({ open, onClose, onSuccess, bedId }: BedSettingsDialogProps) => {
  const queryClient = useQueryClient()
  const [formData, setFormData] = useState({
    bedNumber: '',
    status: 'Available',
    notes: '',
    wardId: '',
  })
  const [hasCurrentOccupancy, setHasCurrentOccupancy] = useState(false)
  const [loading, setLoading] = useState(false)
  const [error, setError] = useState<string | null>(null)

  const { data: wards = [] } = useQuery({
    queryKey: ['beds-wards'],
    queryFn: () => bedsService.getWards(),
  })

  useEffect(() => {
    if (open && bedId) {
      // Загрузка данных койки
      setLoading(true)
      setError(null)
      bedsService
        .getBed(bedId)
        .then((bed) => {
          setFormData({
            bedNumber: bed.bedNumber || '',
            status: bed.status || 'Available',
            notes: bed.notes || '',
            wardId: bed.wardId || '',
          })
          setHasCurrentOccupancy(!!bed.currentOccupancy)
        })
        .catch((err: any) => {
          console.error('Ошибка загрузки койки:', err)
          setError(err.response?.data?.message || 'Ошибка загрузки данных койки')
        })
        .finally(() => {
          setLoading(false)
        })
    } else if (open && !bedId) {
      // Создание новой койки
      setFormData({
        bedNumber: '',
        status: 'Available',
        notes: '',
        wardId: wards[0]?.id || '',
      })
      setHasCurrentOccupancy(false)
      setError(null)
    }
  }, [open, bedId, wards])

  const handleSubmit = async () => {
    if (!formData.bedNumber.trim()) {
      setError('Номер койки обязателен')
      return
    }

    if (!formData.wardId) {
      setError('Необходимо выбрать палату')
      return
    }

    // Подсказка пользователю до отправки
    if (hasCurrentOccupancy && formData.status === 'Available') {
      setError('Койка занята пациентом. Сначала выпишите пациента, затем меняйте статус на "Свободна".')
      return
    }

    setLoading(true)
    setError(null)

    try {
      // Подготовка данных для отправки
      const submitData: any = {
        bedNumber: formData.bedNumber.trim(),
        statusString: formData.status, // Отправляем как строку
        notes: formData.notes || undefined,
        wardId: formData.wardId,
      }

      if (bedId) {
        // Обновление
        const resp = await bedsService.updateBed(bedId, submitData)
        // Если бэкенд не применил статус из-за ограничений — покажем понятное уведомление
        if (resp?.status && resp.status !== formData.status) {
          setError(
            hasCurrentOccupancy && formData.status === 'Available'
              ? 'Статус не изменён: койка занята. Выпишите пациента, затем установите "Свободна".'
              : 'Статус не был изменён из-за ограничений. Проверьте занятость койки.'
          )
        }
      } else {
        // Создание
        await bedsService.createBed(submitData)
      }
      queryClient.invalidateQueries({ queryKey: ['beds-wards'] })
      onSuccess()
      onClose()
    } catch (err: any) {
      console.error('Ошибка сохранения койки:', err)
      const errorMessage = err.response?.data?.message || err.message || 'Ошибка сохранения койки'
      setError(errorMessage)
    } finally {
      setLoading(false)
    }
  }

  return (
    <Dialog open={open} onClose={onClose} maxWidth="sm" fullWidth>
      <DialogTitle>{bedId ? 'Настройки койки' : 'Создание новой койки'}</DialogTitle>
      <DialogContent dividers>
        {error && (
          <Alert severity="error" sx={{ mb: 2 }}>
            {error}
          </Alert>
        )}

        <Grid container spacing={2} sx={{ mt: 1 }}>
          <Grid item xs={12}>
            <FormControl fullWidth required>
              <InputLabel>Палата</InputLabel>
              <Select
                value={formData.wardId}
                label="Палата"
                onChange={(e) => setFormData((prev) => ({ ...prev, wardId: e.target.value }))}
              >
                {wards.map((ward) => (
                  <MenuItem key={ward.id} value={ward.id}>
                    {ward.name}
                  </MenuItem>
                ))}
              </Select>
            </FormControl>
          </Grid>

          <Grid item xs={12} sm={6}>
            <TextField
              fullWidth
              required
              label="Номер койки"
              value={formData.bedNumber}
              onChange={(e) => setFormData((prev) => ({ ...prev, bedNumber: e.target.value }))}
            />
          </Grid>

          <Grid item xs={12} sm={6}>
            <FormControl fullWidth>
              <InputLabel>Статус</InputLabel>
              <Select
                value={formData.status}
                label="Статус"
                onChange={(e) => setFormData((prev) => ({ ...prev, status: e.target.value }))}
              >
                <MenuItem value="Available" disabled={hasCurrentOccupancy}>Свободна</MenuItem>
                <MenuItem value="Occupied">Занята</MenuItem>
                <MenuItem value="Maintenance">На обслуживании</MenuItem>
                <MenuItem value="Reserved">Зарезервирована</MenuItem>
              </Select>
              {hasCurrentOccupancy && (
                <Typography variant="caption" color="text.secondary" sx={{ mt: 0.5 }}>
                  Пациент в койке: измените статус через выписку/перевод.
                </Typography>
              )}
            </FormControl>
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
        {bedId && (
          <Button
            onClick={async () => {
              if (!confirm('Вы уверены, что хотите удалить эту койку? Это действие нельзя отменить.')) return
              setLoading(true)
              setError(null)
              try {
                await bedsService.deleteBed(bedId)
                queryClient.invalidateQueries({ queryKey: ['beds-wards'] })
                onSuccess()
                onClose()
              } catch (err: any) {
                setError(err.response?.data?.message || 'Ошибка удаления койки')
              } finally {
                setLoading(false)
              }
            }}
            color="error"
            disabled={loading}
            startIcon={<DeleteIcon />}
            sx={{ mr: 'auto' }}
          >
            Удалить
          </Button>
        )}
        <Button onClick={onClose} disabled={loading}>
          Отмена
        </Button>
        <Button onClick={handleSubmit} variant="contained" disabled={loading}>
          {loading ? 'Сохранение...' : 'Сохранить'}
        </Button>
      </DialogActions>
    </Dialog>
  )
}


