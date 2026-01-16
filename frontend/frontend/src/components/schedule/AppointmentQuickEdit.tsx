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
  Chip,
  IconButton,
  Divider,
  Alert,
  FormControl,
  InputLabel,
  Select,
  Autocomplete,
} from '@mui/material'
import { useState, useEffect } from 'react'
import { appointmentsService, AppointmentDto } from '@/services/appointments.service'
import { staffService } from '@/services/staff.service'
import { servicesService } from '@/services/services.service'
import { resourcesService } from '@/services/resources.service'
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query'
import {
  createOptimisticUpdate,
  rollbackOptimisticUpdate,
} from '@/utils/optimisticUpdates'
import { useModalKeyboardShortcuts } from '@/utils/keyboardShortcuts'
import EditIcon from '@mui/icons-material/Edit'
import DeleteIcon from '@mui/icons-material/Delete'
import CheckIcon from '@mui/icons-material/Check'
import CloseIcon from '@mui/icons-material/Close'
import { format } from 'date-fns'

interface AppointmentQuickEditProps {
  open: boolean
  appointment: AppointmentDto
  onClose: () => void
  onUpdate: () => void
  onDelete: () => void
}

export const AppointmentQuickEdit = ({
  open,
  appointment,
  onClose,
  onUpdate,
  onDelete,
}: AppointmentQuickEditProps) => {
  const queryClient = useQueryClient()
  const [editMode, setEditMode] = useState(false)
  const [formData, setFormData] = useState({
    scheduledDateTime: appointment.scheduledDateTime,
    durationMinutes: appointment.durationMinutes,
    status: appointment.status,
    notes: appointment.notes || '',
    staffId: appointment.staffId,
    serviceId: appointment.serviceId,
    resourceId: appointment.resourceId || '',
  })

  const { data: staff = [] } = useQuery({
    queryKey: ['staff', 'for-schedule'],
    queryFn: () => staffService.getAll(undefined, true, undefined, true), // excludeFromSchedule = true
  })

  const { data: services = [] } = useQuery({
    queryKey: ['services'],
    queryFn: () => servicesService.getAll(),
  })

  const { data: resources = [] } = useQuery({
    queryKey: ['resources'],
    queryFn: () => resourcesService.getAll(),
  })

  useEffect(() => {
    if (open) {
      setFormData({
        scheduledDateTime: appointment.scheduledDateTime,
        durationMinutes: appointment.durationMinutes,
        status: appointment.status,
        notes: appointment.notes || '',
        staffId: appointment.staffId,
        serviceId: appointment.serviceId,
        resourceId: appointment.resourceId || '',
      })
      setEditMode(false)
    }
  }, [open, appointment])

  const updateMutation = useMutation({
    mutationFn: async (data: any) => {
      return await appointmentsService.update(appointment.id, {
        scheduledDateTime: data.scheduledDateTime,
        durationMinutes: data.durationMinutes,
        status: data.status,
        notes: data.notes,
        staffId: data.staffId,
        serviceId: data.serviceId,
        resourceId: data.resourceId || undefined,
      })
    },
    onMutate: async (data) => {
      // Оптимистичное обновление - обновляем кэш сразу
      const queryKey = ['appointments', appointment.id]
      await queryClient.cancelQueries({ queryKey })
      
      const previousAppointment = queryClient.getQueryData<AppointmentDto>(queryKey)
      
      if (previousAppointment) {
        queryClient.setQueryData<AppointmentDto>(queryKey, {
          ...previousAppointment,
          ...data,
        })
      }
      
      // Также обновляем список назначений
      const appointmentsQueryKey = ['appointments']
      await queryClient.cancelQueries({ queryKey: appointmentsQueryKey })
      
      const previousAppointments = queryClient.getQueryData<AppointmentDto[]>(appointmentsQueryKey) || []
      queryClient.setQueryData<AppointmentDto[]>(
        appointmentsQueryKey,
        previousAppointments.map(apt =>
          apt.id === appointment.id ? { ...apt, ...data } : apt
        )
      )
      
      return { previousAppointment, previousAppointments }
    },
    onError: (err, data, context) => {
      // Rollback при ошибке
      if (context?.previousAppointment) {
        queryClient.setQueryData(['appointments', appointment.id], context.previousAppointment)
      }
      if (context?.previousAppointments) {
        queryClient.setQueryData(['appointments'], context.previousAppointments)
      }
    },
    onSuccess: () => {
      onUpdate()
      // Инвалидируем кэш для получения актуальных данных
      queryClient.invalidateQueries({ queryKey: ['appointments'] })
    },
  })

  const cancelMutation = useMutation({
    mutationFn: async (reason: string) => {
      return await appointmentsService.cancel(appointment.id, reason)
    },
    onSuccess: () => {
      onUpdate()
    },
  })

  const deleteMutation = useMutation({
    mutationFn: async () => {
      return await appointmentsService.delete(appointment.id)
    },
    onSuccess: () => {
      onDelete()
    },
  })

  // Горячие клавиши для сохранения
  useModalKeyboardShortcuts(
    onClose,
    () => {
      if (editMode) {
        handleSave()
      }
    }
  )

  const handleSave = () => {
    updateMutation.mutate(formData)
    setEditMode(false)
  }

  const handleCancelAppointment = () => {
    const reason = prompt('Причина отмены:')
    if (reason) {
      cancelMutation.mutate(reason)
    }
  }

  const handleDelete = () => {
    if (window.confirm('Вы уверены, что хотите удалить это назначение?')) {
      deleteMutation.mutate()
    }
  }

  return (
    <Dialog open={open} onClose={onClose} maxWidth="md" fullWidth>
      <DialogTitle>
        <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
          <Typography variant="h6">Назначение</Typography>
          {!editMode && (
            <Box>
              <IconButton size="small" onClick={() => setEditMode(true)} color="primary">
                <EditIcon />
              </IconButton>
              <IconButton size="small" onClick={handleDelete} color="error">
                <DeleteIcon />
              </IconButton>
            </Box>
          )}
        </Box>
      </DialogTitle>
      <DialogContent dividers>
        {editMode ? (
          <Grid container spacing={2}>
            <Grid item xs={12} sm={6}>
              <TextField
                fullWidth
                label="Дата и время"
                type="datetime-local"
                value={formData.scheduledDateTime.slice(0, 16)}
                onChange={(e) =>
                  setFormData((prev) => ({
                    ...prev,
                    scheduledDateTime: new Date(e.target.value).toISOString(),
                  }))
                }
                InputLabelProps={{ shrink: true }}
              />
            </Grid>
            <Grid item xs={12} sm={6}>
              <TextField
                fullWidth
                label="Длительность (минут)"
                type="number"
                value={formData.durationMinutes}
                onChange={(e) =>
                  setFormData((prev) => ({
                    ...prev,
                    durationMinutes: parseInt(e.target.value) || 30,
                  }))
                }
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
                  <MenuItem value="Scheduled">Запланировано</MenuItem>
                  <MenuItem value="InProgress">В процессе</MenuItem>
                  <MenuItem value="Completed">Завершено</MenuItem>
                  <MenuItem value="Cancelled">Отменено</MenuItem>
                  <MenuItem value="NoShow">Неявка</MenuItem>
                </Select>
              </FormControl>
            </Grid>
            <Grid item xs={12} sm={6}>
              <FormControl fullWidth>
                <InputLabel>Специалист</InputLabel>
                <Select
                  value={formData.staffId}
                  label="Специалист"
                  onChange={(e) => setFormData((prev) => ({ ...prev, staffId: e.target.value }))}
                >
                  {staff.map((s) => (
                    <MenuItem key={s.id} value={s.id}>
                      {s.fullName || `${s.firstName || ''} ${s.lastName || ''}`.trim() || 'Не указано'} - {s.position || 'Без должности'}
                    </MenuItem>
                  ))}
                </Select>
              </FormControl>
            </Grid>
            <Grid item xs={12} sm={6}>
              <FormControl fullWidth>
                <InputLabel>Услуга</InputLabel>
                <Select
                  value={formData.serviceId}
                  label="Услуга"
                  onChange={(e) => setFormData((prev) => ({ ...prev, serviceId: e.target.value }))}
                >
                  {services.map((s) => (
                    <MenuItem key={s.id} value={s.id}>
                      {s.name}
                    </MenuItem>
                  ))}
                </Select>
              </FormControl>
            </Grid>
            <Grid item xs={12} sm={6}>
              <Autocomplete
                options={resources}
                getOptionLabel={(option) => option.name}
                value={resources.find((r) => r.id === formData.resourceId) || null}
                onChange={(_, value) =>
                  setFormData((prev) => ({ ...prev, resourceId: value?.id || '' }))
                }
                renderInput={(params) => <TextField {...params} label="Ресурс (опционально)" />}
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
        ) : (
          <Box>
            <Grid container spacing={2}>
              <Grid item xs={12} sm={6}>
                <Typography variant="caption" color="text.secondary">
                  Пациент
                </Typography>
                <Typography variant="body1" fontWeight="bold">
                  {appointment.patientName}
                </Typography>
              </Grid>
              <Grid item xs={12} sm={6}>
                <Typography variant="caption" color="text.secondary">
                  Специалист
                </Typography>
                <Typography variant="body1" fontWeight="bold">
                  {appointment.staffName}
                </Typography>
              </Grid>
              <Grid item xs={12} sm={6}>
                <Typography variant="caption" color="text.secondary">
                  Услуга
                </Typography>
                <Typography variant="body1">{appointment.serviceName}</Typography>
              </Grid>
              <Grid item xs={12} sm={6}>
                <Typography variant="caption" color="text.secondary">
                  Ресурс
                </Typography>
                <Typography variant="body1">{appointment.resourceName || 'Не указан'}</Typography>
              </Grid>
              <Grid item xs={12} sm={6}>
                <Typography variant="caption" color="text.secondary">
                  Дата и время
                </Typography>
                <Typography variant="body1">
                  {format(new Date(appointment.scheduledDateTime), 'dd.MM.yyyy HH:mm')}
                </Typography>
              </Grid>
              <Grid item xs={12} sm={6}>
                <Typography variant="caption" color="text.secondary">
                  Длительность
                </Typography>
                <Typography variant="body1">{appointment.durationMinutes} минут</Typography>
              </Grid>
              <Grid item xs={12} sm={6}>
                <Typography variant="caption" color="text.secondary">
                  Статус
                </Typography>
                <Box sx={{ mt: 0.5 }}>
                  <Chip
                    label={appointment.status}
                    size="small"
                    color={
                      appointment.status === 'Completed'
                        ? 'success'
                        : appointment.status === 'Cancelled'
                        ? 'error'
                        : appointment.status === 'InProgress'
                        ? 'warning'
                        : 'primary'
                    }
                  />
                </Box>
              </Grid>
              {appointment.notes && (
                <Grid item xs={12}>
                  <Typography variant="caption" color="text.secondary">
                    Примечания
                  </Typography>
                  <Typography variant="body2" sx={{ mt: 0.5 }}>
                    {appointment.notes}
                  </Typography>
                </Grid>
              )}
            </Grid>
          </Box>
        )}

        {updateMutation.isError && (
          <Alert severity="error" sx={{ mt: 2 }}>
            Ошибка обновления: {updateMutation.error instanceof Error ? updateMutation.error.message : 'Неизвестная ошибка'}
          </Alert>
        )}
      </DialogContent>
      <DialogActions>
        {editMode ? (
          <>
            <Button onClick={() => setEditMode(false)} disabled={updateMutation.isPending}>
              Отмена
            </Button>
            <Button
              onClick={handleSave}
              variant="contained"
              startIcon={<CheckIcon />}
              disabled={updateMutation.isPending}
            >
              Сохранить
            </Button>
          </>
        ) : (
          <>
            <Button onClick={handleCancelAppointment} color="warning" disabled={appointment.status === 'Cancelled'}>
              Отменить назначение
            </Button>
            <Button onClick={onClose} variant="contained">
              Закрыть
            </Button>
          </>
        )}
      </DialogActions>
    </Dialog>
  )
}

