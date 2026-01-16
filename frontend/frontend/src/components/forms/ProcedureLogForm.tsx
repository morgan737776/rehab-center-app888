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
  Divider,
} from '@mui/material'
import { procedureLogsService, CreateProcedureLogDto, ProcedureLogDto } from '@/services/procedureLogs.service'
import { AppointmentDto } from '@/services/appointments.service'

interface ProcedureLogFormProps {
  open: boolean
  onClose: () => void
  onSuccess: () => void
  appointment?: AppointmentDto
  log?: ProcedureLogDto
  readOnly?: boolean
}

export const ProcedureLogForm = ({
  open,
  onClose,
  onSuccess,
  appointment,
  log,
  readOnly = false,
}: ProcedureLogFormProps) => {
  const [formData, setFormData] = useState<CreateProcedureLogDto>({
    appointmentId: '',
    completedDateTime: '',
    actualDurationMinutes: 30,
    observations: '',
    patientResponse: '',
    recommendations: '',
    nextActions: '',
    sessionMetricsJson: '',
  })
  const [loading, setLoading] = useState(false)
  const [error, setError] = useState<string | null>(null)

  useEffect(() => {
    if (open) {
      if (log) {
        // Режим просмотра/редактирования существующего лога
        setFormData({
          appointmentId: log.appointmentId,
          completedDateTime: log.completedDateTime,
          actualDurationMinutes: log.actualDurationMinutes,
          observations: log.observations || '',
          patientResponse: log.patientResponse || '',
          recommendations: log.recommendations || '',
          nextActions: log.nextActions || '',
          sessionMetricsJson: log.sessionMetricsJson || '',
        })
      } else if (appointment) {
        // Создание нового лога для назначения
        const now = new Date()
        setFormData({
          appointmentId: appointment.id,
          completedDateTime: now.toISOString(),
          actualDurationMinutes: appointment.durationMinutes,
          observations: '',
          patientResponse: '',
          recommendations: '',
          nextActions: '',
          sessionMetricsJson: '',
        })
      }
      setError(null)
    }
  }, [open, appointment, log])

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault()
    if (readOnly) {
      onClose()
      return
    }

    setLoading(true)
    setError(null)

    try {
      if (log) {
        await procedureLogsService.update(log.id, formData)
      } else if (appointment) {
        await procedureLogsService.create({
          ...formData,
          completedDateTime: formData.completedDateTime || new Date().toISOString(),
        })
      }
      onSuccess()
      onClose()
    } catch (err: any) {
      setError(err.response?.data?.message || err.message || 'Ошибка при сохранении')
    } finally {
      setLoading(false)
    }
  }

  return (
    <Dialog open={open} onClose={onClose} maxWidth="md" fullWidth>
      <form onSubmit={handleSubmit}>
        <DialogTitle>
          {readOnly ? 'Детали процедуры' : log ? 'Редактировать запись' : 'Отметить выполнение процедуры'}
        </DialogTitle>
        <DialogContent dividers>
          {error && (
            <Alert severity="error" sx={{ mb: 2 }}>
              {error}
            </Alert>
          )}

          {appointment && (
            <Box sx={{ mb: 2 }}>
              <Typography variant="subtitle1" gutterBottom>
                Информация о назначении:
              </Typography>
              <Grid container spacing={2}>
                <Grid item xs={12} sm={6}>
                  <Typography variant="body2" color="text.secondary">
                    Пациент
                  </Typography>
                  <Typography variant="body1">{appointment.patientName}</Typography>
                </Grid>
                <Grid item xs={12} sm={6}>
                  <Typography variant="body2" color="text.secondary">
                    Услуга
                  </Typography>
                  <Typography variant="body1">{appointment.serviceName}</Typography>
                </Grid>
                <Grid item xs={12} sm={6}>
                  <Typography variant="body2" color="text.secondary">
                    Запланированное время
                  </Typography>
                  <Typography variant="body1">
                    {new Date(appointment.scheduledDateTime).toLocaleString('ru-RU')}
                  </Typography>
                </Grid>
                <Grid item xs={12} sm={6}>
                  <Typography variant="body2" color="text.secondary">
                    Запланированная длительность
                  </Typography>
                  <Typography variant="body1">{appointment.durationMinutes} мин</Typography>
                </Grid>
              </Grid>
              <Divider sx={{ my: 2 }} />
            </Box>
          )}

          <Grid container spacing={2}>
            <Grid item xs={12} sm={6}>
              <TextField
                fullWidth
                required={!readOnly}
                label="Дата и время выполнения"
                type="datetime-local"
                value={formData.completedDateTime ? formData.completedDateTime.slice(0, 16) : ''}
                onChange={(e) =>
                  setFormData((prev) => ({
                    ...prev,
                    completedDateTime: e.target.value ? new Date(e.target.value).toISOString() : '',
                  }))
                }
                InputLabelProps={{ shrink: true }}
                disabled={readOnly}
              />
            </Grid>
            <Grid item xs={12} sm={6}>
              <TextField
                fullWidth
                required={!readOnly}
                type="number"
                label="Фактическая длительность (мин)"
                value={formData.actualDurationMinutes}
                onChange={(e) =>
                  setFormData((prev) => ({
                    ...prev,
                    actualDurationMinutes: parseInt(e.target.value) || 0,
                  }))
                }
                disabled={readOnly}
              />
            </Grid>
            <Grid item xs={12}>
              <TextField
                fullWidth
                label="Наблюдения и результаты"
                multiline
                rows={4}
                value={formData.observations}
                onChange={(e) => setFormData((prev) => ({ ...prev, observations: e.target.value }))}
                placeholder="Опишите проведенную процедуру, результаты, изменения состояния пациента"
                disabled={readOnly}
              />
            </Grid>
            <Grid item xs={12}>
              <TextField
                fullWidth
                label="Реакция пациента"
                multiline
                rows={2}
                value={formData.patientResponse}
                onChange={(e) => setFormData((prev) => ({ ...prev, patientResponse: e.target.value }))}
                placeholder="Как пациент перенес процедуру, жалобы, комментарии"
                disabled={readOnly}
              />
            </Grid>
            <Grid item xs={12}>
              <TextField
                fullWidth
                label="Рекомендации"
                multiline
                rows={2}
                value={formData.recommendations}
                onChange={(e) => setFormData((prev) => ({ ...prev, recommendations: e.target.value }))}
                placeholder="Рекомендации по дальнейшему лечению"
                disabled={readOnly}
              />
            </Grid>
            <Grid item xs={12}>
              <TextField
                fullWidth
                label="Следующие действия"
                multiline
                rows={2}
                value={formData.nextActions}
                onChange={(e) => setFormData((prev) => ({ ...prev, nextActions: e.target.value }))}
                placeholder="Что нужно сделать далее (дополнительные процедуры, консультации и т.д.)"
                disabled={readOnly}
              />
            </Grid>
          </Grid>
        </DialogContent>
        <DialogActions>
          <Button onClick={onClose} disabled={loading}>
            {readOnly ? 'Закрыть' : 'Отмена'}
          </Button>
          {!readOnly && (
            <Button type="submit" variant="contained" disabled={loading}>
              {loading ? 'Сохранение...' : log ? 'Сохранить' : 'Создать запись'}
            </Button>
          )}
        </DialogActions>
      </form>
    </Dialog>
  )
}


