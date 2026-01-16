import { useState, useEffect, useMemo } from 'react'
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
  Alert,
  Autocomplete,
  IconButton,
  Tooltip,
  Chip,
  List,
  ListItem,
  ListItemText,
  Checkbox,
} from '@mui/material'
import { appointmentsService, CreateAppointmentDto, ConflictCheckDto, SuggestedSlot } from '@/services/appointments.service'
import { patientsService } from '@/services/patients.service'
import { staffService } from '@/services/staff.service'
import { servicesService } from '@/services/services.service'
import { resourcesService } from '@/services/resources.service'
import { roomsService } from '@/services/rooms.service'
import { equipmentService } from '@/services/equipment.service'
import { useQuery } from '@tanstack/react-query'
import { SuggestedSlotsDialog } from '@/components/schedule/SuggestedSlotsDialog'
import AccessTimeIcon from '@mui/icons-material/AccessTime'
import WarningIcon from '@mui/icons-material/Warning'
import CheckCircleIcon from '@mui/icons-material/CheckCircle'
import { format } from 'date-fns'
import { ru } from 'date-fns/locale'

interface AppointmentFormProps {
  open: boolean
  onClose: () => void
  onSuccess: () => void
  onCreateAppointment?: (data: CreateAppointmentDto) => void // Оптимистичное создание
  initialDate?: Date
  initialHour?: number
  initialMinute?: number
  patientId?: string
  staffId?: string
  serviceId?: string
  quickCreate?: boolean // Режим быстрого создания - только обязательные поля
}

export const AppointmentForm = ({
  open,
  onClose,
  onSuccess,
  onCreateAppointment,
  initialDate,
  initialHour,
  initialMinute,
  patientId,
  staffId,
  serviceId,
  quickCreate = false,
}: AppointmentFormProps) => {
  const [formData, setFormData] = useState<CreateAppointmentDto>({
    patientId: '',
    serviceId: '',
    staffId: '',
    staffMembers: [], // Множественные сотрудники
    resourceId: undefined,
    roomId: undefined,
    equipmentIds: [],
    formType: 0,
    scheduledDateTime: '',
    durationMinutes: 30,
    notes: '',
  })
  const [selectedStaffMembers, setSelectedStaffMembers] = useState<Array<{ id: string; name: string }>>([])
  const [loading, setLoading] = useState(false)
  const [checkingConflicts, setCheckingConflicts] = useState(false)
  const [error, setError] = useState<string | null>(null)
  const [staffError, setStaffError] = useState<string | null>(null)
  const [conflicts, setConflicts] = useState<ConflictCheckDto | null>(null)
  const [suggestedSlots, setSuggestedSlots] = useState<SuggestedSlot[]>([])
  const [loadingSlots, setLoadingSlots] = useState(false)
  const [slotsDialogOpen, setSlotsDialogOpen] = useState(false)

  // Загрузка данных
  const { data: patients = [] } = useQuery({
    queryKey: ['patients'],
    queryFn: () => patientsService.getAll(),
  })

  const { data: staff = [] } = useQuery({
    queryKey: ['staff', 'for-schedule'],
    queryFn: () => staffService.getAll(undefined, true, undefined, true), // excludeFromSchedule = true
  })

  const { data: services = [] } = useQuery({
    queryKey: ['services', 'all'],
    queryFn: () => servicesService.getAll(undefined, true),
  })

  // Загружаем сотрудников, которые могут выполнить выбранную услугу
  const { data: availableStaffForService = [] } = useQuery({
    queryKey: ['staff-for-service', formData.serviceId],
    queryFn: async () => {
      if (!formData.serviceId) return []
      // Получаем всех сотрудников, которые могут выполнить эту услугу (исключая тех, кто исключен из расписания)
      const allStaff = await staffService.getAll(undefined, true, undefined, true) // excludeFromSchedule = true
      // Фильтруем по услуге через API
      try {
        const serviceStaff = await Promise.all(
          allStaff.map(async (s) => {
            try {
              const staffServices = await servicesService.getByStaff(s.id, true)
              return staffServices.some((ss) => ss.serviceId === formData.serviceId) ? s : null
            } catch {
              return null
            }
          })
        )
        return serviceStaff.filter((s): s is NonNullable<typeof s> => s !== null)
      } catch {
        // Если ошибка, возвращаем всех сотрудников
        return allStaff
      }
    },
    enabled: !!formData.serviceId && open,
  })

  // Загружаем кабинеты, где можно выполнить выбранную услугу
  const { data: availableRoomsForService = [] } = useQuery({
    queryKey: ['rooms-for-service', formData.serviceId],
    queryFn: async () => {
      if (!formData.serviceId) return []
      try {
        // Используем фильтр по serviceId через API
        const allRooms = await roomsService.getAll({ isActive: true })
        // В реальности нужно использовать API с фильтром по serviceId
        // Пока возвращаем все кабинеты, фильтрация будет на клиенте
        return allRooms
      } catch {
        return []
      }
    },
    enabled: !!formData.serviceId && open,
  })

  const { data: resources = [] } = useQuery({
    queryKey: ['resources'],
    queryFn: () => resourcesService.getAll(),
  })

  const { data: rooms = [] } = useQuery({
    queryKey: ['rooms'],
    queryFn: () => roomsService.getAll({ isActive: true }),
    enabled: open,
  })

  const { data: equipment = [] } = useQuery({
    queryKey: ['equipment'],
    queryFn: () => equipmentService.getAll({ isActive: true, status: 1 }), // Только доступное оборудование
    enabled: open,
  })

  // Фильтруем сотрудников по выбранной услуге
  const filteredStaff = useMemo(() => {
    if (!formData.serviceId) {
      // Если услуга не выбрана, но есть переданный staffId, показываем только его
      if (staffId) {
        const staffMember = staff.find((s) => s.id === staffId)
        return staffMember ? [staffMember] : staff
      }
      return staff
    }
    
    // Если есть загруженные сотрудники для услуги, используем их
    let result = availableStaffForService.length > 0 ? availableStaffForService : staff
    
    // Важно: если есть переданный staffId и он не в списке, добавляем его
    if (staffId) {
      const staffMember = staff.find((s) => s.id === staffId)
      if (staffMember && !result.some((s) => s.id === staffId)) {
        result = [staffMember, ...result]
      }
    }
    
    // Также добавляем уже выбранного сотрудника, если он не в списке
    if (formData.staffId) {
      const selectedStaffMember = staff.find((s) => s.id === formData.staffId)
      if (selectedStaffMember && !result.some((s) => s.id === formData.staffId)) {
        result = [selectedStaffMember, ...result]
      }
    }
    
    return result
  }, [staff, formData.serviceId, formData.staffId, availableStaffForService, staffId])

  // Фильтруем кабинеты по выбранной услуге и сотруднику
  const availableRooms = useMemo(() => {
    let filtered = rooms

    // Фильтруем по выбранному сотруднику (приоритет)
    if (formData.staffId) {
      const staffRooms = filtered.filter(
        (r) =>
          r.primaryStaffId === formData.staffId ||
          (r.staff && r.staff.some((s) => s.staffId === formData.staffId))
      )
      // Если есть кабинеты у сотрудника, используем их
      if (staffRooms.length > 0) {
        filtered = staffRooms
      }
    }

    // Затем фильтруем по услуге (если есть данные и еще не отфильтровано по сотруднику)
    if (formData.serviceId && availableRoomsForService.length > 0) {
      const serviceRoomIds = new Set(availableRoomsForService.map((r) => r.id))
      // Пересекаем с уже отфильтрованными по сотруднику
      filtered = filtered.filter((r) => serviceRoomIds.has(r.id))
      // Если после фильтрации пусто, показываем все кабинеты сотрудника (или все, если сотрудник не выбран)
      if (filtered.length === 0 && formData.staffId) {
        const staffRooms = rooms.filter(
          (r) =>
            r.primaryStaffId === formData.staffId ||
            (r.staff && r.staff.some((s) => s.staffId === formData.staffId))
        )
        if (staffRooms.length > 0) {
          filtered = staffRooms
        } else {
          filtered = rooms // Fallback: показываем все кабинеты
        }
      }
    }

    return filtered
  }, [rooms, formData.serviceId, formData.staffId, availableRoomsForService])

  // Фильтруем оборудование по выбранному кабинету и сотруднику
  const availableEquipment = useMemo(() => {
    let filtered = equipment

    // Если выбран кабинет, фильтруем по нему
    if (formData.roomId) {
      const selectedRoom = rooms.find((r) => r.id === formData.roomId)
      if (selectedRoom) {
        // Оборудование в этом кабинете
        const roomEquipmentIds = new Set(
          selectedRoom.equipment?.map((re) => re.equipmentId) || []
        )
        filtered = filtered.filter(
          (e) => e.roomId === formData.roomId || roomEquipmentIds.has(e.id)
        )
      }
    } else if (formData.staffId) {
      // Если кабинет не выбран, но есть сотрудник, показываем оборудование из его кабинетов
      const staffRooms = rooms.filter(
        (r) =>
          r.primaryStaffId === formData.staffId ||
          (r.staff && r.staff.some((s) => s.staffId === formData.staffId))
      )
      const staffRoomIds = new Set(staffRooms.map((r) => r.id))
      const staffEquipmentIds = new Set(
        staffRooms.flatMap((r) => r.equipment?.map((e) => e.equipmentId) || [])
      )
      filtered = filtered.filter(
        (e) => (e.roomId && staffRoomIds.has(e.roomId)) || staffEquipmentIds.has(e.id)
      )
      // Если не найдено оборудование в кабинетах сотрудника, показываем все доступное
      if (filtered.length === 0) {
        filtered = equipment.filter((e) => e.status === 1) // Только доступное
      }
    } else {
      // Если ни кабинет, ни сотрудник не выбраны, показываем все доступное оборудование
      filtered = equipment.filter((e) => e.status === 1)
    }

    return filtered
  }, [equipment, rooms, formData.roomId, formData.staffId])

  useEffect(() => {
    if (open) {
      const defaultDate = initialDate || new Date()
      if (initialHour !== undefined) {
        defaultDate.setHours(initialHour, initialMinute || 0, 0, 0)
      }
      
      const initialStaffId = staffId || ''
      
      setFormData({
        patientId: patientId || '',
        staffId: initialStaffId,
        serviceId: serviceId || '',
        resourceId: undefined,
        roomId: undefined,
        equipmentIds: [],
        formType: 0,
        scheduledDateTime: defaultDate.toISOString().slice(0, 16),
        durationMinutes: 30,
        notes: '',
        staffMembers: initialStaffId ? [{
          staffId: initialStaffId,
          role: 'Primary',
          isPrimary: true,
        }] : [],
      })
      
      // Устанавливаем выбранных сотрудников, если есть staffId
      if (initialStaffId) {
        const staffMember = staff.find((s) => s.id === initialStaffId)
        if (staffMember) {
          setSelectedStaffMembers([{ id: staffMember.id, name: staffMember.fullName }])
        }
      } else {
        setSelectedStaffMembers([])
      }
      
      setError(null)
      setStaffError(null)
      setConflicts(null)
    } else {
      // Сбрасываем форму при закрытии
      setFormData({
        patientId: '',
        serviceId: '',
        staffId: '',
        staffMembers: [],
        resourceId: undefined,
        roomId: undefined,
        equipmentIds: [],
        formType: 0,
        scheduledDateTime: '',
        durationMinutes: 30,
        notes: '',
      })
      setSelectedStaffMembers([])
    }
  }, [open, initialDate, initialHour, initialMinute, patientId, staffId, serviceId, staff])

  // Синхронизируем selectedStaffMembers с formData.staffId
  useEffect(() => {
    if (!open) return
    
    if (formData.staffId) {
      // Используем staffId для поиска, избегая зависимости от массивов
      const staffMember = staff.find((s) => s.id === formData.staffId)
      if (staffMember) {
        setSelectedStaffMembers((prev) => {
          // Обновляем только если нужно
          const currentId = prev[0]?.id
          if (currentId !== formData.staffId) {
            return [{ id: staffMember.id, name: staffMember.fullName }]
          }
          return prev
        })
      }
    } else if (!formData.staffMembers?.length) {
      // Очищаем только если staffId и staffMembers оба пусты
      setSelectedStaffMembers((prev) => {
        if (prev.length > 0) return []
        return prev
      })
    }
  }, [open, formData.staffId, formData.staffMembers?.length, staff.length])

  const handleCheckConflicts = async () => {
    if (!formData.staffId || !formData.scheduledDateTime) return

    setCheckingConflicts(true)
    try {
      const conflictData = await appointmentsService.checkConflicts(
        formData.staffId,
        formData.scheduledDateTime,
        formData.durationMinutes,
        formData.resourceId
      )
      setConflicts(conflictData)
    } catch (err) {
      console.error('Ошибка проверки конфликтов:', err)
    } finally {
      setCheckingConflicts(false)
    }
  }

  useEffect(() => {
    if (formData.staffId && formData.scheduledDateTime && formData.durationMinutes) {
      const timer = setTimeout(() => {
        handleCheckConflicts()
      }, 1000)
      return () => clearTimeout(timer)
    }
  }, [formData.staffId, formData.scheduledDateTime, formData.durationMinutes, formData.resourceId])

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault()
    setLoading(true)
    setError(null)
    setStaffError(null)

    // Валидация обязательных полей
    // Проверяем как formData.staffId, так и formData.staffMembers, так как они могут быть установлены через props
    const hasStaff = formData.staffId || (formData.staffMembers && formData.staffMembers.length > 0) || selectedStaffMembers.length > 0
    if (!hasStaff) {
      setStaffError('Выберите хотя бы одного специалиста')
      setLoading(false)
      return
    }

    if (!formData.patientId) {
      setError('Выберите пациента')
      setLoading(false)
      return
    }

    if (!formData.serviceId) {
      setError('Выберите услугу')
      setLoading(false)
      return
    }

    try {
      if (conflicts && (conflicts.staffConflicts.length > 0 || conflicts.resourceConflicts.length > 0)) {
        setError('Обнаружены конфликты расписания. Проверьте детали.')
        setLoading(false)
        return
      }

      // Если передан onCreateAppointment, используем его для optimistic update
      if (onCreateAppointment) {
        onCreateAppointment(formData)
        onClose()
      } else {
        // Иначе используем стандартный подход
        await appointmentsService.create(formData)
        onSuccess()
        onClose()
      }
    } catch (err: any) {
      setError(err.response?.data?.message || err.message || 'Ошибка при создании назначения')
    } finally {
      setLoading(false)
    }
  }

  const selectedService = services.find((s) => s.id === formData.serviceId)
  const selectedStaff = staff.find((s) => s.id === formData.staffId)

  const handleGetSuggestions = async () => {
    if (!formData.staffId || !formData.serviceId) {
      setError('Выберите специалиста и услугу для получения предложений')
      return
    }

    setLoadingSlots(true)
    try {
      const slots = await appointmentsService.suggestSlots({
        staffId: formData.staffId,
        serviceId: formData.serviceId,
        preferredDate: formData.scheduledDateTime ? new Date(formData.scheduledDateTime) : undefined,
        durationMinutes: formData.durationMinutes,
        daysAhead: 7,
        maxSuggestions: 10,
      })
      setSuggestedSlots(slots)
      setSlotsDialogOpen(true)
    } catch (err) {
      console.error('Ошибка получения предложений:', err)
      setError('Не удалось получить предложения времени')
    } finally {
      setLoadingSlots(false)
    }
  }

  const handleSelectSlot = (slot: SuggestedSlot) => {
    setFormData((prev) => ({
      ...prev,
      staffId: slot.staffId,
      scheduledDateTime: new Date(slot.dateTime).toISOString().slice(0, 16),
    }))
    setSlotsDialogOpen(false)
  }

  return (
    <Dialog open={open} onClose={onClose} maxWidth="md" fullWidth>
      <form onSubmit={handleSubmit}>
        <DialogTitle>Создать назначение</DialogTitle>
        <DialogContent dividers>
          {error && (
            <Alert severity="error" sx={{ mb: 2 }}>
              {error}
            </Alert>
          )}

          {conflicts && (conflicts.staffConflicts.length > 0 || conflicts.resourceConflicts.length > 0) && (
            <Alert 
              severity="error" 
              sx={{ 
                mb: 2,
                border: '2px solid',
                borderColor: 'error.main',
                backgroundColor: 'error.light',
                '& .MuiAlert-icon': {
                  color: 'error.main',
                },
              }}
              icon={<WarningIcon />}
            >
              <Typography variant="subtitle2" fontWeight="bold" gutterBottom>
                ⚠️ Обнаружены конфликты расписания!
              </Typography>
              {conflicts.staffConflicts.length > 0 && (
                <Box sx={{ mt: 1 }}>
                  <Chip 
                    label={`Конфликты сотрудника: ${conflicts.staffConflicts.length}`}
                    color="error"
                    size="small"
                    sx={{ mb: 1 }}
                  />
                  <List dense>
                    {conflicts.staffConflicts.map((c: any) => (
                      <ListItem key={c.id} sx={{ py: 0.5 }}>
                        <ListItemText
                          primary={
                            <Box sx={{ display: 'flex', alignItems: 'center', gap: 1 }}>
                              <WarningIcon sx={{ fontSize: 16, color: 'error.main' }} />
                              <Typography variant="body2">
                                {c.patientName}
                              </Typography>
                            </Box>
                          }
                          secondary={
                            <Typography variant="caption" color="text.secondary">
                              {format(new Date(c.scheduledDateTime), 'dd MMMM yyyy, HH:mm', { locale: ru })}
                              {' • '}
                              {c.durationMinutes} мин
                            </Typography>
                          }
                        />
                      </ListItem>
                    ))}
                  </List>
                </Box>
              )}
              {conflicts.resourceConflicts.length > 0 && (
                <Box sx={{ mt: 1 }}>
                  <Chip 
                    label={`Конфликты ресурса: ${conflicts.resourceConflicts.length}`}
                    color="error"
                    size="small"
                    sx={{ mb: 1 }}
                  />
                  <List dense>
                    {conflicts.resourceConflicts.map((c: any) => (
                      <ListItem key={c.id} sx={{ py: 0.5 }}>
                        <ListItemText
                          primary={
                            <Box sx={{ display: 'flex', alignItems: 'center', gap: 1 }}>
                              <WarningIcon sx={{ fontSize: 16, color: 'error.main' }} />
                              <Typography variant="body2">
                                {c.patientName}
                              </Typography>
                            </Box>
                          }
                          secondary={
                            <Typography variant="caption" color="text.secondary">
                              {format(new Date(c.scheduledDateTime), 'dd MMMM yyyy, HH:mm', { locale: ru })}
                              {' • '}
                              {c.durationMinutes} мин
                            </Typography>
                          }
                        />
                      </ListItem>
                    ))}
                  </List>
                </Box>
              )}
              <Box sx={{ mt: 2 }}>
                <Button
                  variant="outlined"
                  size="small"
                  startIcon={<AccessTimeIcon />}
                  onClick={handleGetSuggestions}
                  disabled={loadingSlots || !formData.staffId || !formData.serviceId}
                >
                  {loadingSlots ? 'Загрузка...' : 'Найти свободное время'}
                </Button>
              </Box>
            </Alert>
          )}

          {conflicts && conflicts.staffConflicts.length === 0 && conflicts.resourceConflicts.length === 0 && (
            <Alert severity="success" sx={{ mb: 2 }} icon={<CheckCircleIcon />}>
              <Typography variant="body2">✓ Конфликтов не обнаружено</Typography>
            </Alert>
          )}

          <Grid container spacing={2} sx={{ mt: 1 }}>
            <Grid item xs={12} sm={6}>
              <Autocomplete
                options={patients}
                getOptionLabel={(option) => option.fullName}
                value={patients.find((p) => p.id === formData.patientId) || null}
                onChange={(_, value) =>
                  setFormData((prev) => ({ ...prev, patientId: value?.id || '' }))
                }
                renderInput={(params) => (
                  <TextField {...params} required label="Пациент" />
                )}
              />
            </Grid>
            <Grid item xs={12} sm={6}>
              <TextField
                fullWidth
                required
                select
                label="Форма реабилитации"
                value={formData.formType}
                onChange={(e) => setFormData((prev) => ({ ...prev, formType: Number(e.target.value) }))}
              >
                <MenuItem value={0}>Нестационарная</MenuItem>
                <MenuItem value={1}>Стационарная</MenuItem>
                <MenuItem value={2}>Мобильная</MenuItem>
              </TextField>
            </Grid>
            <Grid item xs={12} sm={6}>
              <Autocomplete
                multiple
                options={filteredStaff}
                getOptionLabel={(option) => `${option.fullName} - ${option.position}`}
                isOptionEqualToValue={(option, value) => option.id === value.id}
                value={filteredStaff.filter((staff) => {
                  // Проверяем selectedStaffMembers
                  if (selectedStaffMembers.some((sm) => sm.id === staff.id)) {
                    return true
                  }
                  // Если selectedStaffMembers пуст, проверяем formData.staffId
                  if (selectedStaffMembers.length === 0 && formData.staffId === staff.id) {
                    return true
                  }
                  // Проверяем formData.staffMembers
                  if (formData.staffMembers && formData.staffMembers.some((sm) => sm.staffId === staff.id)) {
                    return true
                  }
                  return false
                })}
                onChange={(_, value) => {
                  // Сбрасываем ошибку при изменении значения
                  setStaffError(null)
                  
                  // Обновляем selectedStaffMembers для синхронизации
                  const staffList = value.map((v) => ({ id: v.id, name: v.fullName }))
                  setSelectedStaffMembers(staffList)
                  // Устанавливаем основного сотрудника (первого в списке) для обратной совместимости
                  const primaryStaffId = value.length > 0 ? value[0].id : ''
                  setFormData((prev) => ({
                    ...prev,
                    staffId: primaryStaffId,
                    staffMembers: value.map((v, index) => ({
                      staffId: v.id,
                      role: index === 0 ? 'Primary' : 'Secondary',
                      isPrimary: index === 0,
                    })),
                    // Сбрасываем кабинет при смене сотрудника
                    roomId: undefined,
                    equipmentIds: [],
                  }))
                }}
                disabled={!formData.serviceId}
                renderInput={(params) => {
                  // Определяем, есть ли выбранный специалист
                  const hasSelectedStaff = selectedStaffMembers.length > 0 || 
                                          formData.staffId || 
                                          (formData.staffMembers && formData.staffMembers.length > 0)
                  
                  return (
                    <TextField
                      {...params}
                      label="Специалист(ы) *"
                      error={!!staffError || (!hasSelectedStaff && formData.serviceId)}
                      helperText={
                        staffError
                          ? staffError
                          : !hasSelectedStaff && formData.serviceId
                          ? 'Выберите хотя бы одного специалиста'
                          : !formData.serviceId
                          ? 'Сначала выберите услугу'
                          : filteredStaff.length === 0
                          ? 'Нет доступных специалистов для этой услуги'
                          : `Выберите одного или нескольких специалистов (для групповых занятий, комиссий)`
                      }
                      placeholder={selectedStaffMembers.length === 0 && !formData.staffId ? 'Выберите специалиста...' : ''}
                    />
                  )
                }}
                renderTags={(value, getTagProps) =>
                  value.map((option, index) => (
                    <Chip
                      {...getTagProps({ index })}
                      key={option.id}
                      label={index === 0 ? `${option.fullName} (Основной)` : option.fullName}
                      color={index === 0 ? 'primary' : 'default'}
                      size="small"
                    />
                  ))
                }
              />
            </Grid>
            <Grid item xs={12}>
              <Autocomplete
                options={services}
                getOptionLabel={(option) => `${option.name} (${option.durationMinutes} мин)`}
                value={services.find((s) => s.id === formData.serviceId) || null}
                onChange={(_, value) => {
                  setFormData((prev) => {
                    const newServiceId = value?.id || ''
                    // Сохраняем сотрудника, если он был передан через props (из расписания сотрудника)
                    // В этом случае сотрудник уже выбран и должен остаться даже при смене услуги
                    const keepStaffFromProps = staffId && prev.staffId === staffId
                    
                    return {
                      ...prev,
                      serviceId: newServiceId,
                      durationMinutes: value?.durationMinutes || prev.durationMinutes,
                      // Сохраняем сотрудника, если он был передан через props
                      // Если он не может выполнить эту услугу, это будет видно в filteredStaff
                      staffId: keepStaffFromProps ? prev.staffId : '',
                      roomId: undefined, // Всегда сбрасываем кабинет при смене услуги
                      equipmentIds: [],
                    }
                  })
                }}
                renderOption={(props, option) => (
                  <Box component="li" {...props} key={option.id}>
                    <Box sx={{ display: 'flex', alignItems: 'center', gap: 1, width: '100%' }}>
                      {option.color && (
                        <Box
                          sx={{
                            width: 16,
                            height: 16,
                            borderRadius: '50%',
                            backgroundColor: option.color,
                            border: '1px solid #ccc',
                            flexShrink: 0,
                          }}
                        />
                      )}
                      <Box sx={{ flexGrow: 1 }}>
                        <Typography variant="body2">{option.name}</Typography>
                        {option.code && (
                          <Typography variant="caption" color="text.secondary">
                            {option.code}
                          </Typography>
                        )}
                      </Box>
                      <Typography variant="body2" color="text.secondary">
                        {option.durationMinutes} мин
                      </Typography>
                    </Box>
                  </Box>
                )}
                renderInput={(params) => (
                  <TextField 
                    {...params} 
                    required 
                    label="Услуга" 
                    helperText="Выберите услугу - система автоматически отфильтрует доступных специалистов и кабинеты"
                  />
                )}
              />
            </Grid>
            <Grid item xs={12} sm={6}>
              <TextField
                fullWidth
                required
                label="Дата и время"
                type="datetime-local"
                value={formData.scheduledDateTime}
                onChange={(e) => setFormData((prev) => ({ ...prev, scheduledDateTime: e.target.value }))}
                InputLabelProps={{ shrink: true }}
                InputProps={{
                  endAdornment: formData.staffId && formData.serviceId && (
                    <Tooltip title="Получить предложения времени">
                      <IconButton
                        edge="end"
                        onClick={handleGetSuggestions}
                        disabled={loadingSlots}
                        size="small"
                      >
                        <AccessTimeIcon />
                      </IconButton>
                    </Tooltip>
                  ),
                }}
                helperText={formData.staffId && formData.serviceId && "Нажмите на иконку часов для получения предложений"}
              />
            </Grid>
            <Grid item xs={12} sm={6}>
              <TextField
                fullWidth
                required
                label="Длительность (минут)"
                type="number"
                value={formData.durationMinutes}
                onChange={(e) =>
                  setFormData((prev) => ({ ...prev, durationMinutes: parseInt(e.target.value) || 30 }))
                }
                helperText={selectedService && `Рекомендуется: ${selectedService.durationMinutes} мин`}
              />
            </Grid>
            <Grid item xs={12} sm={6}>
              <Autocomplete
                options={availableRooms}
                getOptionLabel={(option) => `${option.name}${option.number ? ` (${option.number})` : ''}`}
                value={availableRooms.find((r) => r.id === formData.roomId) || null}
                onChange={(_, value) => {
                  setFormData((prev) => ({
                    ...prev,
                    roomId: value?.id,
                    // Сбрасываем оборудование при смене кабинета
                    equipmentIds: value ? prev.equipmentIds?.filter((eid) => {
                      const selectedRoom = rooms.find((r) => r.id === value.id)
                      return selectedRoom?.equipment.some((re) => re.equipmentId === eid)
                    }) : [],
                  }))
                }}
                renderInput={(params) => (
                  <TextField 
                    {...params} 
                    label="Кабинет (опционально)" 
                    helperText={
                      !formData.serviceId
                        ? 'Сначала выберите услугу'
                        : !formData.staffId
                        ? 'Сначала выберите специалиста'
                        : availableRooms.length === 0
                        ? 'Нет доступных кабинетов для этой услуги'
                        : `${availableRooms.length} кабинет(ов) доступен(ы)`
                    }
                  />
                )}
                disabled={!formData.serviceId || !formData.staffId}
              />
            </Grid>
            <Grid item xs={12} sm={6}>
              <Autocomplete
                multiple
                options={availableEquipment}
                getOptionLabel={(option) => `${option.name}${option.model ? ` (${option.model})` : ''}`}
                value={equipment.filter((e) => formData.equipmentIds?.includes(e.id))}
                onChange={(_, value) =>
                  setFormData((prev) => ({ ...prev, equipmentIds: value.map((e) => e.id) }))
                }
                renderInput={(params) => (
                  <TextField 
                    {...params} 
                    label="Оборудование (опционально)" 
                    helperText={
                      !formData.serviceId
                        ? 'Сначала выберите услугу'
                        : !formData.staffId
                        ? 'Сначала выберите специалиста'
                        : availableEquipment.length === 0
                        ? 'Нет доступного оборудования'
                        : `${availableEquipment.length} единиц оборудования доступно`
                    }
                  />
                )}
                renderOption={(props, option, { selected }) => (
                  <Box component="li" {...props} key={option.id}>
                    <Checkbox checked={selected} />
                    {option.name} {option.model && `(${option.model})`}
                  </Box>
                )}
                disabled={!formData.serviceId || !formData.staffId}
              />
            </Grid>
            <Grid item xs={12} sm={6}>
              <Autocomplete
                options={resources}
                getOptionLabel={(option) => `${option.name} (${option.type})`}
                value={resources.find((r) => r.id === formData.resourceId) || null}
                onChange={(_, value) =>
                  setFormData((prev) => ({ ...prev, resourceId: value?.id }))
                }
                renderInput={(params) => (
                  <TextField {...params} label="Дополнительный ресурс (опционально)" />
                )}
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
        </DialogContent>
        <DialogActions>
          <Button onClick={onClose} disabled={loading}>
            Отмена
          </Button>
          <Button
            type="submit"
            variant="contained"
            disabled={loading || checkingConflicts || (conflicts && (conflicts.staffConflicts.length > 0 || conflicts.resourceConflicts.length > 0))}
          >
            {loading ? 'Создание...' : 'Создать назначение'}
          </Button>
        </DialogActions>
      </form>

      <SuggestedSlotsDialog
        open={slotsDialogOpen}
        onClose={() => setSlotsDialogOpen(false)}
        slots={suggestedSlots}
        loading={loadingSlots}
        onSelectSlot={handleSelectSlot}
        staffName={selectedStaff?.fullName}
      />
    </Dialog>
  )
}



