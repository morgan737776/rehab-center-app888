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
} from '@mui/material'
import { staffService } from '@/services/staff.service'

interface AbsenceFormProps {
  open: boolean
  onClose: () => void
  onSuccess: () => void
  staffId: string
}

interface FormData {
  startDate: string
  endDate: string
  absenceType: string
  reason: string
}

export const AbsenceForm = ({ open, onClose, onSuccess, staffId }: AbsenceFormProps) => {
  const [formData, setFormData] = useState<FormData>({
    startDate: new Date().toISOString().split('T')[0],
    endDate: new Date().toISOString().split('T')[0],
    absenceType: 'Vacation',
    reason: '',
  })
  const [loading, setLoading] = useState(false)
  const [error, setError] = useState<string | null>(null)

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault()
    setLoading(true)
    setError(null)

    try {
      await staffService.addAbsence(staffId, {
        startDate: formData.startDate,
        endDate: formData.endDate,
        absenceType: formData.absenceType,
        reason: formData.reason || undefined,
      })

      onSuccess()
      onClose()
      setFormData({
        startDate: new Date().toISOString().split('T')[0],
        endDate: '',
        absenceType: 'Vacation',
        reason: '',
      })
    } catch (err: any) {
      setError(err.response?.data?.message || err.message || 'Ошибка при сохранении')
    } finally {
      setLoading(false)
    }
  }

  return (
    <Dialog open={open} onClose={onClose} maxWidth="sm" fullWidth>
      <form onSubmit={handleSubmit}>
        <DialogTitle>Добавить отсутствие</DialogTitle>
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
                label="Тип отсутствия"
                value={formData.absenceType}
                onChange={(e) => setFormData((prev) => ({ ...prev, absenceType: e.target.value }))}
              >
                <MenuItem value="Vacation">Отпуск</MenuItem>
                <MenuItem value="SickLeave">Больничный</MenuItem>
                <MenuItem value="Other">Другое</MenuItem>
              </TextField>
            </Grid>
            <Grid item xs={12} sm={6}>
              <TextField
                fullWidth
                required
                label="Дата начала"
                type="date"
                value={formData.startDate}
                onChange={(e) => setFormData((prev) => ({ ...prev, startDate: e.target.value }))}
                InputLabelProps={{ shrink: true }}
              />
            </Grid>
            <Grid item xs={12} sm={6}>
              <TextField
                fullWidth
                required
                label="Дата окончания"
                type="date"
                value={formData.endDate}
                onChange={(e) => setFormData((prev) => ({ ...prev, endDate: e.target.value }))}
                InputLabelProps={{ shrink: true }}
              />
            </Grid>
            <Grid item xs={12}>
              <TextField
                fullWidth
                label="Причина"
                multiline
                rows={3}
                value={formData.reason}
                onChange={(e) => setFormData((prev) => ({ ...prev, reason: e.target.value }))}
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


