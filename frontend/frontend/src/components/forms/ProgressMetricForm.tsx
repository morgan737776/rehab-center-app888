import { useState } from 'react'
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
  Checkbox,
  FormControlLabel,
} from '@mui/material'
import { api } from '@/services/api'

interface ProgressMetricFormProps {
  open: boolean
  onClose: () => void
  onSuccess: () => void
  patientId: string
  courseId?: string
}

interface FormData {
  metricType: string
  measurementDate: string
  vasScore?: number
  sixMinuteWalkDistance?: number
  barthelIndex?: number
  fimScore?: number
  isBaseline: boolean
  isEndline: boolean
  notes: string
}

export const ProgressMetricForm = ({
  open,
  onClose,
  onSuccess,
  patientId,
  courseId,
}: ProgressMetricFormProps) => {
  const [formData, setFormData] = useState<FormData>({
    metricType: 'Общая оценка',
    measurementDate: new Date().toISOString().split('T')[0],
    vasScore: undefined,
    sixMinuteWalkDistance: undefined,
    barthelIndex: undefined,
    fimScore: undefined,
    isBaseline: false,
    isEndline: false,
    notes: '',
  })
  const [loading, setLoading] = useState(false)
  const [error, setError] = useState<string | null>(null)

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault()
    setLoading(true)
    setError(null)

    try {
      await api.post(`/patients/${patientId}/metrics`, {
        courseId: courseId || null,
        metricType: formData.metricType,
        measurementDate: formData.measurementDate,
        vasScore: formData.vasScore || null,
        sixMinuteWalkDistance: formData.sixMinuteWalkDistance || null,
        barthelIndex: formData.barthelIndex || null,
        fimScore: formData.fimScore || null,
        isBaseline: formData.isBaseline,
        isEndline: formData.isEndline,
        notes: formData.notes || undefined,
      })
      onSuccess()
      onClose()
      setFormData({
        metricType: 'Общая оценка',
        measurementDate: new Date().toISOString().split('T')[0],
        vasScore: undefined,
        sixMinuteWalkDistance: undefined,
        barthelIndex: undefined,
        fimScore: undefined,
        isBaseline: false,
        isEndline: false,
        notes: '',
      })
    } catch (err: any) {
      setError(err.response?.data?.message || err.message || 'Ошибка при сохранении')
    } finally {
      setLoading(false)
    }
  }

  return (
    <Dialog open={open} onClose={onClose} maxWidth="md" fullWidth>
      <form onSubmit={handleSubmit}>
        <DialogTitle>Добавить метрику прогресса</DialogTitle>
        <DialogContent dividers>
          {error && (
            <Box sx={{ mb: 2 }}>
              <Typography color="error">{error}</Typography>
            </Box>
          )}

          <Grid container spacing={2} sx={{ mt: 1 }}>
            <Grid item xs={12} sm={6}>
              <TextField
                fullWidth
                required
                select
                label="Тип метрики"
                value={formData.metricType}
                onChange={(e) => setFormData((prev) => ({ ...prev, metricType: e.target.value }))}
              >
                <MenuItem value="Общая оценка">Общая оценка</MenuItem>
                <MenuItem value="VAS">VAS (Визуальная аналоговая шкала)</MenuItem>
                <MenuItem value="6MWT">6MWT (Тест 6-минутной ходьбы)</MenuItem>
                <MenuItem value="Бартел">Индекс Бартел</MenuItem>
                <MenuItem value="FIM">FIM (Функциональная независимость)</MenuItem>
              </TextField>
            </Grid>
            <Grid item xs={12} sm={6}>
              <TextField
                fullWidth
                required
                label="Дата измерения"
                type="date"
                value={formData.measurementDate}
                onChange={(e) => setFormData((prev) => ({ ...prev, measurementDate: e.target.value }))}
                InputLabelProps={{ shrink: true }}
              />
            </Grid>
            <Grid item xs={12} sm={6}>
              <TextField
                fullWidth
                label="VAS (0-10)"
                type="number"
                inputProps={{ min: 0, max: 10, step: 0.1 }}
                value={formData.vasScore ?? ''}
                onChange={(e) =>
                  setFormData((prev) => ({
                    ...prev,
                    vasScore: e.target.value ? parseFloat(e.target.value) : undefined,
                  }))
                }
              />
            </Grid>
            <Grid item xs={12} sm={6}>
              <TextField
                fullWidth
                label="6MWT (метры)"
                type="number"
                inputProps={{ min: 0 }}
                value={formData.sixMinuteWalkDistance ?? ''}
                onChange={(e) =>
                  setFormData((prev) => ({
                    ...prev,
                    sixMinuteWalkDistance: e.target.value ? parseFloat(e.target.value) : undefined,
                  }))
                }
              />
            </Grid>
            <Grid item xs={12} sm={6}>
              <TextField
                fullWidth
                label="Индекс Бартел (0-100)"
                type="number"
                inputProps={{ min: 0, max: 100 }}
                value={formData.barthelIndex ?? ''}
                onChange={(e) =>
                  setFormData((prev) => ({
                    ...prev,
                    barthelIndex: e.target.value ? parseInt(e.target.value) : undefined,
                  }))
                }
              />
            </Grid>
            <Grid item xs={12} sm={6}>
              <TextField
                fullWidth
                label="FIM (18-126)"
                type="number"
                inputProps={{ min: 18, max: 126 }}
                value={formData.fimScore ?? ''}
                onChange={(e) =>
                  setFormData((prev) => ({
                    ...prev,
                    fimScore: e.target.value ? parseInt(e.target.value) : undefined,
                  }))
                }
              />
            </Grid>
            <Grid item xs={12}>
              <Box sx={{ display: 'flex', gap: 2 }}>
                <FormControlLabel
                  control={
                    <Checkbox
                      checked={formData.isBaseline}
                      onChange={(e) => setFormData((prev) => ({ ...prev, isBaseline: e.target.checked }))}
                    />
                  }
                  label="Базовая метрика"
                />
                <FormControlLabel
                  control={
                    <Checkbox
                      checked={formData.isEndline}
                      onChange={(e) => setFormData((prev) => ({ ...prev, isEndline: e.target.checked }))}
                    />
                  }
                  label="Конечная метрика"
                />
              </Box>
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


