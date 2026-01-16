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
  Checkbox,
  FormControlLabel,
  IconButton,
  Paper,
  Divider,
} from '@mui/material'
import AddIcon from '@mui/icons-material/Add'
import DeleteIcon from '@mui/icons-material/Delete'
import { staffService } from '@/services/staff.service'

interface WorkScheduleFormProps {
  open: boolean
  onClose: () => void
  onSuccess: () => void
  staffId: string
  currentSchedule?: string
}

interface DaySchedule {
  dayOfWeek: number // 0 = Monday, 6 = Sunday
  dayName: string
  isWorking: boolean
  timeSlots: TimeSlot[]
}

interface TimeSlot {
  startTime: string // "HH:mm" format
  endTime: string // "HH:mm" format
}

const DAYS_OF_WEEK = [
  { value: 0, label: 'Понедельник' },
  { value: 1, label: 'Вторник' },
  { value: 2, label: 'Среда' },
  { value: 3, label: 'Четверг' },
  { value: 4, label: 'Пятница' },
  { value: 5, label: 'Суббота' },
  { value: 6, label: 'Воскресенье' },
]

export const WorkScheduleForm = ({
  open,
  onClose,
  onSuccess,
  staffId,
  currentSchedule,
}: WorkScheduleFormProps) => {
  const [schedules, setSchedules] = useState<DaySchedule[]>([])
  const [loading, setLoading] = useState(false)
  const [error, setError] = useState<string | null>(null)

  useEffect(() => {
    if (open) {
      // Инициализируем график
      if (currentSchedule) {
        try {
          const parsed = JSON.parse(currentSchedule)
          const days = parsed.days || []
          const newSchedules = DAYS_OF_WEEK.map((day) => {
            const dayData = days.find((d: any) => d.dayOfWeek === day.value)
            return {
              dayOfWeek: day.value,
              dayName: day.label,
              isWorking: dayData?.isWorking ?? false,
              timeSlots: dayData?.timeSlots || [{ startTime: '09:00', endTime: '18:00' }],
            }
          })
          setSchedules(newSchedules)
        } catch (e) {
          // Если ошибка парсинга, создаем пустой график
          initializeEmptySchedule()
        }
      } else {
        initializeEmptySchedule()
      }
    }
  }, [open, currentSchedule])

  const initializeEmptySchedule = () => {
    const newSchedules = DAYS_OF_WEEK.map((day) => ({
      dayOfWeek: day.value,
      dayName: day.label,
      isWorking: day.value < 5, // Пн-Пт рабочие по умолчанию
      timeSlots: [{ startTime: '09:00', endTime: '18:00' }],
    }))
    setSchedules(newSchedules)
  }

  const handleDayToggle = (dayIndex: number) => {
    setSchedules((prev) =>
      prev.map((schedule, index) =>
        index === dayIndex ? { ...schedule, isWorking: !schedule.isWorking } : schedule
      )
    )
  }

  const handleAddTimeSlot = (dayIndex: number) => {
    setSchedules((prev) =>
      prev.map((schedule, index) =>
        index === dayIndex
          ? {
              ...schedule,
              timeSlots: [...schedule.timeSlots, { startTime: '09:00', endTime: '18:00' }],
            }
          : schedule
      )
    )
  }

  const handleRemoveTimeSlot = (dayIndex: number, slotIndex: number) => {
    setSchedules((prev) =>
      prev.map((schedule, index) =>
        index === dayIndex
          ? {
              ...schedule,
              timeSlots: schedule.timeSlots.filter((_, i) => i !== slotIndex),
            }
          : schedule
      )
    )
  }

  const handleTimeSlotChange = (
    dayIndex: number,
    slotIndex: number,
    field: 'startTime' | 'endTime',
    value: string
  ) => {
    setSchedules((prev) =>
      prev.map((schedule, index) =>
        index === dayIndex
          ? {
              ...schedule,
              timeSlots: schedule.timeSlots.map((slot, i) =>
                i === slotIndex ? { ...slot, [field]: value } : slot
              ),
            }
          : schedule
      )
    )
  }

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault()
    setLoading(true)
    setError(null)

    try {
      // Валидация
      for (const schedule of schedules) {
        if (schedule.isWorking && schedule.timeSlots.length === 0) {
          setError(`Для ${schedule.dayName} необходимо указать хотя бы один временной слот`)
          setLoading(false)
          return
        }

        for (const slot of schedule.timeSlots) {
          if (slot.startTime >= slot.endTime) {
            setError(`В ${schedule.dayName} время начала должно быть меньше времени окончания`)
            setLoading(false)
            return
          }
        }
      }

      const workScheduleJson = JSON.stringify({
        days: schedules.map((s) => ({
          dayOfWeek: s.dayOfWeek,
          isWorking: s.isWorking,
          timeSlots: s.isWorking ? s.timeSlots : [],
        })),
      })

      await staffService.update(staffId, { workScheduleJson })

      onSuccess()
      onClose()
    } catch (err: any) {
      setError(err.response?.data?.message || err.message || 'Ошибка при сохранении графика')
    } finally {
      setLoading(false)
    }
  }

  return (
    <Dialog open={open} onClose={onClose} maxWidth="md" fullWidth>
      <form onSubmit={handleSubmit}>
        <DialogTitle>Настройка графика работы</DialogTitle>
        <DialogContent dividers>
          {error && (
            <Box sx={{ mb: 2 }}>
              <Typography color="error">{error}</Typography>
            </Box>
          )}

          <Grid container spacing={2} sx={{ mt: 1 }}>
            {schedules.map((schedule, dayIndex) => (
              <Grid item xs={12} key={schedule.dayOfWeek}>
                <Paper sx={{ p: 2 }}>
                  <Box sx={{ display: 'flex', alignItems: 'center', mb: 2 }}>
                    <FormControlLabel
                      control={
                        <Checkbox
                          checked={schedule.isWorking}
                          onChange={() => handleDayToggle(dayIndex)}
                        />
                      }
                      label={<Typography variant="h6">{schedule.dayName}</Typography>}
                    />
                  </Box>

                  {schedule.isWorking && (
                    <Box>
                      {schedule.timeSlots.map((slot, slotIndex) => (
                        <Box
                          key={slotIndex}
                          sx={{
                            display: 'flex',
                            alignItems: 'center',
                            gap: 2,
                            mb: 2,
                          }}
                        >
                          <TextField
                            label="Начало"
                            type="time"
                            value={slot.startTime}
                            onChange={(e) =>
                              handleTimeSlotChange(dayIndex, slotIndex, 'startTime', e.target.value)
                            }
                            InputLabelProps={{ shrink: true }}
                            required
                          />
                          <TextField
                            label="Окончание"
                            type="time"
                            value={slot.endTime}
                            onChange={(e) =>
                              handleTimeSlotChange(dayIndex, slotIndex, 'endTime', e.target.value)
                            }
                            InputLabelProps={{ shrink: true }}
                            required
                          />
                          {schedule.timeSlots.length > 1 && (
                            <IconButton
                              color="error"
                              onClick={() => handleRemoveTimeSlot(dayIndex, slotIndex)}
                            >
                              <DeleteIcon />
                            </IconButton>
                          )}
                        </Box>
                      ))}
                      <Button
                        startIcon={<AddIcon />}
                        onClick={() => handleAddTimeSlot(dayIndex)}
                        size="small"
                        variant="outlined"
                      >
                        Добавить временной слот
                      </Button>
                    </Box>
                  )}
                </Paper>
              </Grid>
            ))}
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









































