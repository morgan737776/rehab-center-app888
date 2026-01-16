import { useState, useMemo } from 'react'
import {
  Dialog,
  DialogTitle,
  DialogContent,
  DialogActions,
  Button,
  Grid,
  TextField,
  MenuItem,
  Checkbox,
  FormControlLabel,
  FormGroup,
  Alert,
  Box,
  Typography,
  Paper,
  Divider,
  Stack,
} from '@mui/material'
import { useQuery } from '@tanstack/react-query'
import { patientsService, PatientDto } from '@/services/patients.service'
import { staffService } from '@/services/staff.service'
import { servicesService } from '@/services/services.service'
import { appointmentsService, CreateAppointmentWithResourcesDto } from '@/services/appointments.service'
import { RRule } from 'rrule'
import { format } from 'date-fns'
import { ru } from 'date-fns/locale'

interface SeriesTemplateDialogProps {
  open: boolean
  onClose: () => void
  onSuccess: () => void
}

export const SeriesTemplateDialog = ({ open, onClose, onSuccess }: SeriesTemplateDialogProps) => {
  const { data: patients = [] } = useQuery({ queryKey: ['patients'], queryFn: () => patientsService.getAll() })
  const { data: staff = [] } = useQuery({ 
    queryKey: ['staff', 'for-schedule'], 
    queryFn: () => staffService.getAll(undefined, true, undefined, true) // excludeFromSchedule = true
  })
  const { data: services = [] } = useQuery({ queryKey: ['services'], queryFn: () => servicesService.getAll() })

  const [error, setError] = useState<string | null>(null)
  const [loading, setLoading] = useState(false)
  const [form, setForm] = useState({
    patientId: '',
    staffId: '',
    serviceId: '',
    formType: 0,
    startDate: new Date().toISOString().slice(0, 10),
    time: '10:00',
    durationMinutes: 60,
    // RRULE параметры
    frequency: 'weekly' as 'daily' | 'weekly' | 'monthly' | 'yearly',
    interval: 1,
    weekdays: [1, 3, 5] as number[], // Пн, Ср, Пт
    endType: 'count' as 'count' | 'date', // Завершение по количеству или дате
    occurrences: 6,
    endDate: '',
  })

  const toggleWeekday = (d: number) => {
    setForm((prev) => {
      const has = prev.weekdays.includes(d)
      return { ...prev, weekdays: has ? prev.weekdays.filter((x) => x !== d) : [...prev.weekdays, d] }
    })
  }

  // Генерация RRULE строки
  const generateRRULE = (): string => {
    const start = new Date(`${form.startDate}T${form.time}:00`)
    
    let freq: RRule.Frequency
    switch (form.frequency) {
      case 'daily':
        freq = RRule.DAILY
        break
      case 'weekly':
        freq = RRule.WEEKLY
        break
      case 'monthly':
        freq = RRule.MONTHLY
        break
      case 'yearly':
        freq = RRule.YEARLY
        break
      default:
        freq = RRule.WEEKLY
    }

    const options: Partial<RRule.Options> = {
      freq,
      dtstart: start,
      interval: form.interval,
    }

    // Для еженедельного повторения добавляем дни недели
    if (form.frequency === 'weekly' && form.weekdays.length > 0) {
      // Конвертируем дни недели: 1=Пн -> RRule.MO, 2=Вт -> RRule.TU, и т.д.
      const dayMap: Record<number, number> = {
        1: RRule.MO,
        2: RRule.TU,
        3: RRule.WE,
        4: RRule.TH,
        5: RRule.FR,
        6: RRule.SA,
        7: RRule.SU,
      }
      options.byweekday = form.weekdays.map((d) => dayMap[d])
    }

    // Установка окончания
    if (form.endType === 'count') {
      options.count = form.occurrences
    } else if (form.endType === 'date' && form.endDate) {
      options.until = new Date(`${form.endDate}T23:59:59`)
    }

    const rule = new RRule(options)
    return rule.toString()
  }

  // Предпросмотр дат серии
  const previewDates = useMemo(() => {
    try {
      const rruleStr = generateRRULE()
      const rule = RRule.fromString(rruleStr)
      const dates = rule.all((date, i) => i < 20) // Показываем первые 20 дат
      return dates.map((date) => format(date, 'dd.MM.yyyy HH:mm', { locale: ru }))
    } catch (e) {
      return []
    }
  }, [form])

  const handleCreate = async () => {
    try {
      setError(null)
      setLoading(true)
      
      if (!form.patientId || !form.staffId || !form.serviceId) {
        setError('Выберите пациента, специалиста и услугу')
        setLoading(false)
        return
      }

      const start = new Date(`${form.startDate}T${form.time}:00`)
      const rruleStr = generateRRULE()

      // Создаем одно назначение с RRULE
      const dto: CreateAppointmentWithResourcesDto = {
        patientId: form.patientId,
        serviceId: form.serviceId,
        staffId: form.staffId,
        formType: form.formType,
        scheduledDateTime: start.toISOString(),
        durationMinutes: form.durationMinutes,
        resources: [],
        recurrenceRule: rruleStr,
        recurrenceEndDate: form.endType === 'date' && form.endDate ? new Date(`${form.endDate}T23:59:59`).toISOString() : undefined,
        recurrenceCount: form.endType === 'count' ? form.occurrences : undefined,
      }

      await appointmentsService.createWithResources(dto)
      
      onSuccess()
      onClose()
      setForm({
        patientId: '',
        staffId: '',
        serviceId: '',
        formType: 0,
        startDate: new Date().toISOString().slice(0, 10),
        time: '10:00',
        durationMinutes: 60,
        frequency: 'weekly',
        interval: 1,
        weekdays: [1, 3, 5],
        endType: 'count',
        occurrences: 6,
        endDate: '',
      })
    } catch (e: any) {
      setError(e?.response?.data?.message || e?.message || 'Ошибка создания серии')
    } finally {
      setLoading(false)
    }
  }

  return (
    <Dialog open={open} onClose={onClose} maxWidth="md" fullWidth>
      <DialogTitle>Создать серию назначений</DialogTitle>
      <DialogContent dividers>
        {error && <Alert severity="error" sx={{ mb: 2 }}>{error}</Alert>}
        <Grid container spacing={2}>
          <Grid item xs={12} sm={6}>
            <TextField
              select
              fullWidth
              label="Пациент"
              value={form.patientId}
              onChange={(e) => setForm((p) => ({ ...p, patientId: e.target.value }))}
            >
              {patients.map((p: PatientDto) => (
                <MenuItem key={p.id} value={p.id}>{p.fullName}</MenuItem>
              ))}
            </TextField>
          </Grid>
          <Grid item xs={12} sm={6}>
            <TextField
              select
              fullWidth
              label="Специалист"
              value={form.staffId}
              onChange={(e) => setForm((p) => ({ ...p, staffId: e.target.value }))}
            >
              {staff.map((s: any) => (
                <MenuItem key={s.id} value={s.id}>{s.fullName || `${s.firstName || ''} ${s.lastName || ''}`.trim()}</MenuItem>
              ))}
            </TextField>
          </Grid>
          <Grid item xs={12} sm={6}>
            <TextField
              select
              fullWidth
              label="Услуга"
              value={form.serviceId}
              onChange={(e) => setForm((p) => ({ ...p, serviceId: e.target.value }))}
            >
              {services.map((s: any) => (
                <MenuItem key={s.id} value={s.id}>{s.name}</MenuItem>
              ))}
            </TextField>
          </Grid>
          <Grid item xs={12} sm={6}>
            <TextField
              select
              fullWidth
              label="Форма"
              value={form.formType}
              onChange={(e) => setForm((p) => ({ ...p, formType: Number(e.target.value) }))}
            >
              <MenuItem value={0}>Амбулаторная</MenuItem>
              <MenuItem value={1}>Стационарная</MenuItem>
              <MenuItem value={2}>Мобильная</MenuItem>
            </TextField>
          </Grid>
          <Grid item xs={12} sm={4}>
            <TextField
              fullWidth
              label="Дата начала"
              type="date"
              value={form.startDate}
              onChange={(e) => setForm((p) => ({ ...p, startDate: e.target.value }))}
              InputLabelProps={{ shrink: true }}
            />
          </Grid>
          <Grid item xs={12} sm={4}>
            <TextField
              fullWidth
              label="Время"
              type="time"
              value={form.time}
              onChange={(e) => setForm((p) => ({ ...p, time: e.target.value }))}
              InputLabelProps={{ shrink: true }}
            />
          </Grid>
          <Grid item xs={12} sm={4}>
            <TextField
              fullWidth
              label="Длительность (мин)"
              type="number"
              value={form.durationMinutes}
              onChange={(e) => setForm((p) => ({ ...p, durationMinutes: parseInt(e.target.value) || 60 }))}
            />
          </Grid>
          <Grid item xs={12} sm={4}>
            <TextField
              select
              fullWidth
              label="Частота"
              value={form.frequency}
              onChange={(e) => setForm((p) => ({ ...p, frequency: e.target.value as any }))}
            >
              <MenuItem value="daily">Ежедневно</MenuItem>
              <MenuItem value="weekly">Еженедельно</MenuItem>
              <MenuItem value="monthly">Ежемесячно</MenuItem>
              <MenuItem value="yearly">Ежегодно</MenuItem>
            </TextField>
          </Grid>
          <Grid item xs={12} sm={4}>
            <TextField
              fullWidth
              label="Интервал"
              type="number"
              helperText={
                form.frequency === 'daily' ? 'каждые N дней' :
                form.frequency === 'weekly' ? 'каждые N недель' :
                form.frequency === 'monthly' ? 'каждые N месяцев' :
                'каждые N лет'
              }
              value={form.interval}
              onChange={(e) => setForm((p) => ({ ...p, interval: Math.max(1, parseInt(e.target.value) || 1) }))}
            />
          </Grid>
          <Grid item xs={12} sm={4}>
            <TextField
              select
              fullWidth
              label="Завершение"
              value={form.endType}
              onChange={(e) => setForm((p) => ({ ...p, endType: e.target.value as 'count' | 'date' }))}
            >
              <MenuItem value="count">По количеству</MenuItem>
              <MenuItem value="date">По дате</MenuItem>
            </TextField>
          </Grid>
          {form.endType === 'count' ? (
            <Grid item xs={12} sm={6}>
              <TextField
                fullWidth
                label="Количество повторений"
                type="number"
                value={form.occurrences}
                onChange={(e) => setForm((p) => ({ ...p, occurrences: Math.max(1, parseInt(e.target.value) || 1) }))}
              />
            </Grid>
          ) : (
            <Grid item xs={12} sm={6}>
              <TextField
                fullWidth
                label="Дата окончания"
                type="date"
                value={form.endDate}
                onChange={(e) => setForm((p) => ({ ...p, endDate: e.target.value }))}
                InputLabelProps={{ shrink: true }}
              />
            </Grid>
          )}
          {form.frequency === 'weekly' && (
            <Grid item xs={12}>
              <Typography variant="subtitle2" gutterBottom>
                Дни недели:
              </Typography>
              <FormGroup row>
                {['Пн','Вт','Ср','Чт','Пт','Сб','Вс'].map((d, idx) => {
                  const val = idx + 1
                  return (
                    <FormControlLabel
                      key={val}
                      control={<Checkbox checked={form.weekdays.includes(val)} onChange={() => toggleWeekday(val)} />}
                      label={d}
                    />
                  )
                })}
              </FormGroup>
            </Grid>
          )}
          
          {/* Предпросмотр дат */}
          {previewDates.length > 0 && (
            <Grid item xs={12}>
              <Divider sx={{ my: 2 }} />
              <Typography variant="subtitle2" gutterBottom>
                Предпросмотр дат серии (первые 20):
              </Typography>
              <Paper sx={{ p: 2, maxHeight: 200, overflow: 'auto', bgcolor: 'grey.50' }}>
                <Stack spacing={0.5}>
                  {previewDates.map((date, idx) => (
                    <Typography key={idx} variant="body2">
                      {idx + 1}. {date}
                    </Typography>
                  ))}
                  {previewDates.length === 20 && (
                    <Typography variant="caption" color="text.secondary" sx={{ mt: 1 }}>
                      ... и далее по правилу повторения
                    </Typography>
                  )}
                </Stack>
              </Paper>
            </Grid>
          )}
        </Grid>
      </DialogContent>
      <DialogActions>
        <Button onClick={onClose} disabled={loading}>Отмена</Button>
        <Button onClick={handleCreate} variant="contained" disabled={loading}>
          {loading ? 'Создание...' : 'Создать серию'}
        </Button>
      </DialogActions>
    </Dialog>
  )
}


