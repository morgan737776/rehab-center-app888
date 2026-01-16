import {
  Dialog,
  DialogTitle,
  DialogContent,
  DialogActions,
  Button,
  TextField,
  Grid,
  Alert,
  Box,
  Typography,
} from '@mui/material'
import { useState, useEffect } from 'react'
import { useQueryClient } from '@tanstack/react-query'
import { api } from '@/services/api'
import { bedsService } from '@/services/beds.service'

interface WardSettingsDialogProps {
  open: boolean
  onClose: () => void
  onSuccess: () => void
  wardId: string | null
}

export const WardSettingsDialog = ({ open, onClose, onSuccess, wardId }: WardSettingsDialogProps) => {
  const queryClient = useQueryClient()
  const [formData, setFormData] = useState({
    name: '',
    description: '',
    capacity: 1,
    floor: '',
    building: '',
    isActive: true,
  })
  const [loading, setLoading] = useState(false)
  const [error, setError] = useState<string | null>(null)

  // Загружаем данные палаты при открытии
  useEffect(() => {
    if (open && wardId) {
      setLoading(true)
      bedsService.getWards()
        .then(wards => {
          const ward = wards.find(w => w.id === wardId)
          if (ward) {
            setFormData({
              name: ward.name || '',
              description: ward.description || '',
              capacity: ward.capacity || 1,
              floor: ward.floor || '',
              building: ward.building || '',
              isActive: true,
            })
          }
        })
        .catch(err => {
          console.error('Ошибка загрузки палаты:', err)
        })
        .finally(() => {
          setLoading(false)
        })
    } else if (open && !wardId) {
      // Новая палата
      setFormData({
        name: '',
        description: '',
        capacity: 1,
        floor: '',
        building: '',
        isActive: true,
      })
    }
    setError(null)
  }, [open, wardId])

  const handleSubmit = async () => {
    // Простая валидация
    if (!formData.name.trim()) {
      setError('Название палаты обязательно')
      return
    }

    if (formData.capacity < 1) {
      setError('Вместимость должна быть не менее 1')
      return
    }

    setLoading(true)
    setError(null)

    try {
      if (wardId) {
        // Обновление существующей палаты
        await api.put(`/beds/wards/${wardId}`, {
          name: formData.name,
          description: formData.description,
          capacity: formData.capacity,
          floor: formData.floor,
          building: formData.building,
          isActive: formData.isActive,
        })
      } else {
        // Создание новой палаты - сервер автоматически создаст койки
        await api.post('/beds/wards', {
          name: formData.name,
          description: formData.description,
          capacity: formData.capacity,
          floor: formData.floor,
          building: formData.building,
          isActive: formData.isActive,
        })
      }

      // Обновляем данные
      await queryClient.invalidateQueries({ queryKey: ['beds-wards'] })
      await queryClient.refetchQueries({ queryKey: ['beds-wards'] })
      
      onSuccess()
      onClose()
    } catch (err: any) {
      console.error('Ошибка сохранения палаты:', err)
      setError(err.response?.data?.message || 'Ошибка сохранения палаты')
    } finally {
      setLoading(false)
    }
  }

  return (
    <Dialog open={open} onClose={onClose} maxWidth="sm" fullWidth>
      <DialogTitle>
        {wardId ? 'Настройки палаты' : 'Создание новой палаты'}
      </DialogTitle>
      <DialogContent dividers>
        {error && (
          <Alert severity="error" sx={{ mb: 2 }}>
            {error}
          </Alert>
        )}

        <Grid container spacing={2} sx={{ mt: 1 }}>
          <Grid item xs={12}>
            <TextField
              fullWidth
              required
              label="Название палаты"
              value={formData.name}
              onChange={(e) => setFormData(prev => ({ ...prev, name: e.target.value }))}
              disabled={loading}
            />
          </Grid>

          <Grid item xs={12}>
            <TextField
              fullWidth
              label="Описание"
              multiline
              rows={2}
              value={formData.description}
              onChange={(e) => setFormData(prev => ({ ...prev, description: e.target.value }))}
              disabled={loading}
            />
          </Grid>

          <Grid item xs={12} sm={6}>
            <TextField
              fullWidth
              required
              label="Вместимость (количество коек)"
              type="number"
              inputProps={{ min: 1 }}
              value={formData.capacity}
              onChange={(e) => setFormData(prev => ({ ...prev, capacity: Math.max(1, parseInt(e.target.value) || 1) }))}
              disabled={loading}
              helperText="При создании палаты автоматически создадутся все койки"
            />
          </Grid>

          <Grid item xs={12} sm={6}>
            <TextField
              fullWidth
              label="Этаж"
              value={formData.floor}
              onChange={(e) => setFormData(prev => ({ ...prev, floor: e.target.value }))}
              disabled={loading}
            />
          </Grid>

          <Grid item xs={12}>
            <TextField
              fullWidth
              label="Здание/Корпус"
              value={formData.building}
              onChange={(e) => setFormData(prev => ({ ...prev, building: e.target.value }))}
              disabled={loading}
            />
          </Grid>
        </Grid>
      </DialogContent>
      <DialogActions>
        {wardId && (
          <Button
            onClick={async () => {
              if (!confirm(`Вы уверены, что хотите удалить палату "${formData.name}"? Все свободные койки будут удалены. Палату с занятыми койками удалить нельзя.`)) {
                return
              }
              try {
                setLoading(true)
                setError(null)
                await bedsService.deleteWard(wardId)
                await queryClient.invalidateQueries({ queryKey: ['beds-wards'] })
                await queryClient.refetchQueries({ queryKey: ['beds-wards'] })
                onSuccess()
                onClose()
              } catch (err: any) {
                console.error('Ошибка удаления палаты:', err)
                setError(err.response?.data?.message || 'Ошибка удаления палаты')
              } finally {
                setLoading(false)
              }
            }}
            color="error"
            disabled={loading}
            sx={{ mr: 'auto' }}
          >
            Удалить палату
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
