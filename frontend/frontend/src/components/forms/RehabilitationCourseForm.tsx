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
  FormControl,
  InputLabel,
  Select,
  Alert,
} from '@mui/material'
import { useQuery } from '@tanstack/react-query'
import { 
  CreateCourseDto, 
  UpdateCourseDto,
  RehabilitationCourseDto,
  rehabilitationCoursesService, 
  RehabFormType,
  CourseStatus 
} from '@/services/rehabilitationCourses.service'
import { mobileBrigadesService } from '@/services/mobileBrigades.service'

interface RehabilitationCourseFormProps {
  open: boolean
  onClose: () => void
  onSuccess: () => void
  patientId: string
  course?: RehabilitationCourseDto | null // Для редактирования
}

interface FormData {
  formType: RehabFormType | ''
  status: CourseStatus | ''
  startDate: string
  plannedEndDate: string
  endDate: string
  diagnosis: string
  treatmentPlan: string
  goals: string
  outcomeNotes: string
  recommendations: string
  assignedMobileBrigadeId: string
}

export const RehabilitationCourseForm = ({
  open,
  onClose,
  onSuccess,
  patientId,
  course = null,
}: RehabilitationCourseFormProps) => {
  const isEditMode = !!course
  const [formData, setFormData] = useState<FormData>({
    formType: '',
    status: '',
    startDate: new Date().toISOString().split('T')[0],
    plannedEndDate: '',
    endDate: '',
    diagnosis: '',
    treatmentPlan: '',
    goals: '',
    outcomeNotes: '',
    recommendations: '',
    assignedMobileBrigadeId: '',
  })
  const [loading, setLoading] = useState(false)
  const [error, setError] = useState<string | null>(null)

  // Загружаем бригады, если выбран тип "Мобильная"
  const { data: brigades = [] } = useQuery({
    queryKey: ['mobile-brigades'],
    queryFn: () => mobileBrigadesService.getAll(),
    enabled: formData.formType === 'Mobile' || (isEditMode && course?.formType === 'Mobile'),
  })

  // Заполняем форму при открытии для редактирования
  useEffect(() => {
    if (open && course) {
      setFormData({
        formType: course.formType,
        status: course.status,
        startDate: new Date(course.startDate).toISOString().split('T')[0],
        plannedEndDate: course.plannedEndDate ? new Date(course.plannedEndDate).toISOString().split('T')[0] : '',
        endDate: course.endDate ? new Date(course.endDate).toISOString().split('T')[0] : '',
        diagnosis: course.diagnosis || '',
        treatmentPlan: course.treatmentPlan || '',
        goals: course.goals || '',
        outcomeNotes: course.outcomeNotes || '',
        recommendations: course.recommendations || '',
        assignedMobileBrigadeId: course.assignedMobileBrigadeId || '',
      })
    } else if (open && !course) {
      // Сбрасываем форму при создании нового курса
      setFormData({
        formType: '',
        status: '',
        startDate: new Date().toISOString().split('T')[0],
        plannedEndDate: '',
        endDate: '',
        diagnosis: '',
        treatmentPlan: '',
        goals: '',
        outcomeNotes: '',
        recommendations: '',
        assignedMobileBrigadeId: '',
      })
    }
  }, [open, course])

  useEffect(() => {
    // При изменении типа формы сбрасываем назначенную бригаду
    if (formData.formType !== 'Mobile') {
      setFormData((prev) => ({ ...prev, assignedMobileBrigadeId: '' }))
    }
  }, [formData.formType])

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault()
    setLoading(true)
    setError(null)

    // Валидация
    if (!formData.formType) {
      setError('Необходимо выбрать форму реабилитации')
      setLoading(false)
      return
    }

    if (!formData.startDate) {
      setError('Необходимо указать дату начала курса')
      setLoading(false)
      return
    }

    try {
      // Преобразуем даты в ISO формат с временем
      const startDateISO = formData.startDate 
        ? new Date(formData.startDate + 'T00:00:00Z').toISOString()
        : new Date().toISOString()
      
      const plannedEndDateISO = formData.plannedEndDate 
        ? new Date(formData.plannedEndDate + 'T00:00:00Z').toISOString()
        : undefined

      const endDateISO = formData.endDate 
        ? new Date(formData.endDate + 'T00:00:00Z').toISOString()
        : undefined

      if (isEditMode && course) {
        // Редактирование курса
        const updateData: UpdateCourseDto = {
          formType: formData.formType as RehabFormType,
          status: formData.status as CourseStatus,
          startDate: startDateISO,
          plannedEndDate: plannedEndDateISO || undefined,
          endDate: endDateISO || undefined,
          diagnosis: formData.diagnosis || undefined,
          treatmentPlan: formData.treatmentPlan || undefined,
          goals: formData.goals || undefined,
          outcomeNotes: formData.outcomeNotes || undefined,
          recommendations: formData.recommendations || undefined,
          assignedMobileBrigadeId: formData.formType === 'Mobile' && formData.assignedMobileBrigadeId 
            ? (formData.assignedMobileBrigadeId || undefined)
            : undefined,
        }

        console.log('Обновление курса:', course.id, updateData)
        await rehabilitationCoursesService.update(course.id, updateData)
      } else {
        // Создание нового курса
        const data: CreateCourseDto = {
          patientId,
          formType: formData.formType as RehabFormType,
          startDate: startDateISO,
          plannedEndDate: plannedEndDateISO,
          diagnosis: formData.diagnosis || undefined,
          treatmentPlan: formData.treatmentPlan || undefined,
          goals: formData.goals || undefined,
          assignedMobileBrigadeId: formData.formType === 'Mobile' && formData.assignedMobileBrigadeId ? formData.assignedMobileBrigadeId : undefined,
        }

        console.log('Отправка данных курса:', data)
        await rehabilitationCoursesService.create(data)
      }
      
      onSuccess()
      onClose()
      setFormData({
        formType: '',
        status: '',
        startDate: new Date().toISOString().split('T')[0],
        plannedEndDate: '',
        endDate: '',
        diagnosis: '',
        treatmentPlan: '',
        goals: '',
        outcomeNotes: '',
        recommendations: '',
        assignedMobileBrigadeId: '',
      })
    } catch (err: any) {
      const errorMessage = err.response?.data?.message || 
                          (err.response?.data?.errors ? JSON.stringify(err.response.data.errors) : null) ||
                          err.message || 
                          (isEditMode ? 'Ошибка при обновлении курса' : 'Ошибка при создании курса')
      console.error('Детали ошибки:', {
        message: errorMessage,
        status: err.response?.status,
        data: err.response?.data
      })
      setError(errorMessage)
    } finally {
      setLoading(false)
    }
  }

  return (
    <Dialog open={open} onClose={onClose} maxWidth="md" fullWidth>
      <form onSubmit={handleSubmit}>
        <DialogTitle>{isEditMode ? 'Редактировать курс реабилитации' : 'Создать курс реабилитации'}</DialogTitle>
        <DialogContent dividers>
          {error && (
            <Box sx={{ mb: 2 }}>
              <Typography color="error">{error}</Typography>
            </Box>
          )}

          <Grid container spacing={2} sx={{ mt: 1 }}>
            <Grid item xs={12} sm={6}>
              <FormControl fullWidth required>
                <InputLabel>Форма реабилитации</InputLabel>
                <Select
                  value={formData.formType}
                  label="Форма реабилитации"
                  onChange={(e) => setFormData((prev) => ({ ...prev, formType: e.target.value as RehabFormType | '' }))}
                >
                  <MenuItem value="Outpatient">Амбулаторная</MenuItem>
                  <MenuItem value="Inpatient">Стационарная</MenuItem>
                  <MenuItem value="Mobile">Мобильная</MenuItem>
                </Select>
              </FormControl>
            </Grid>
            {formData.formType === 'Mobile' && (
              <Grid item xs={12} sm={6}>
                <FormControl fullWidth>
                  <InputLabel>Назначить мобильную бригаду (необязательно)</InputLabel>
                  <Select
                    value={formData.assignedMobileBrigadeId}
                    label="Назначить мобильную бригаду (необязательно)"
                    onChange={(e) => setFormData((prev) => ({ ...prev, assignedMobileBrigadeId: e.target.value }))}
                  >
                    <MenuItem value="">Не назначать сейчас</MenuItem>
                    {brigades
                      .filter((b) => b.isActive)
                      .map((b) => (
                        <MenuItem key={b.id} value={b.id}>
                          {b.name} ({b.leaderName})
                        </MenuItem>
                      ))}
                  </Select>
                </FormControl>
                {formData.formType === 'Mobile' && (
                  <Alert severity="info" sx={{ mt: 1 }}>
                    Пациент будет автоматически добавлен в модуль мобильных бригад. Бригаду можно назначить позже.
                  </Alert>
                )}
              </Grid>
            )}
            {isEditMode && (
              <Grid item xs={12} sm={6}>
                <FormControl fullWidth>
                  <InputLabel>Статус курса</InputLabel>
                  <Select
                    value={formData.status}
                    label="Статус курса"
                    onChange={(e) => setFormData((prev) => ({ ...prev, status: e.target.value as CourseStatus | '' }))}
                  >
                    <MenuItem value="Planned">Запланирован</MenuItem>
                    <MenuItem value="Active">Активен</MenuItem>
                    <MenuItem value="Completed">Завершен</MenuItem>
                    <MenuItem value="Cancelled">Отменен</MenuItem>
                    <MenuItem value="OnHold">Приостановлен</MenuItem>
                  </Select>
                </FormControl>
              </Grid>
            )}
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
                label="Планируемая дата окончания"
                type="date"
                value={formData.plannedEndDate}
                onChange={(e) => setFormData((prev) => ({ ...prev, plannedEndDate: e.target.value }))}
                InputLabelProps={{ shrink: true }}
              />
            </Grid>
            {isEditMode && (
              <Grid item xs={12} sm={6}>
                <TextField
                  fullWidth
                  label="Дата окончания"
                  type="date"
                  value={formData.endDate}
                  onChange={(e) => setFormData((prev) => ({ ...prev, endDate: e.target.value }))}
                  InputLabelProps={{ shrink: true }}
                />
              </Grid>
            )}
            <Grid item xs={12}>
              <TextField
                fullWidth
                label="Диагноз"
                multiline
                rows={2}
                value={formData.diagnosis}
                onChange={(e) => setFormData((prev) => ({ ...prev, diagnosis: e.target.value }))}
              />
            </Grid>
            <Grid item xs={12}>
              <TextField
                fullWidth
                label="План лечения"
                multiline
                rows={4}
                value={formData.treatmentPlan}
                onChange={(e) => setFormData((prev) => ({ ...prev, treatmentPlan: e.target.value }))}
              />
            </Grid>
            <Grid item xs={12}>
              <TextField
                fullWidth
                label="Цели реабилитации (ICF-цели)"
                multiline
                rows={4}
                value={formData.goals}
                onChange={(e) => setFormData((prev) => ({ ...prev, goals: e.target.value }))}
                placeholder="Опишите цели реабилитации согласно классификации МКФ"
              />
            </Grid>
            {isEditMode && (
              <>
                <Grid item xs={12}>
                  <TextField
                    fullWidth
                    label="Результаты реабилитации"
                    multiline
                    rows={3}
                    value={formData.outcomeNotes}
                    onChange={(e) => setFormData((prev) => ({ ...prev, outcomeNotes: e.target.value }))}
                    placeholder="Опишите результаты реабилитации"
                  />
                </Grid>
                <Grid item xs={12}>
                  <TextField
                    fullWidth
                    label="Рекомендации"
                    multiline
                    rows={3}
                    value={formData.recommendations}
                    onChange={(e) => setFormData((prev) => ({ ...prev, recommendations: e.target.value }))}
                    placeholder="Дальнейшие рекомендации для пациента"
                  />
                </Grid>
              </>
            )}
          </Grid>
        </DialogContent>
        <DialogActions>
          <Button onClick={onClose} disabled={loading}>
            Отмена
          </Button>
          <Button type="submit" variant="contained" disabled={loading}>
            {loading ? (isEditMode ? 'Сохранение...' : 'Создание...') : (isEditMode ? 'Сохранить изменения' : 'Создать курс')}
          </Button>
        </DialogActions>
      </form>
    </Dialog>
  )
}


