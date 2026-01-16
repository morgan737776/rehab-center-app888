import { useState, useEffect } from 'react'
import {
  Dialog,
  DialogTitle,
  DialogContent,
  DialogActions,
  Button,
  TextField,
  Grid,
  FormControl,
  InputLabel,
  Select,
  MenuItem,
  Autocomplete,
  Checkbox,
  FormControlLabel,
  Switch,
  Alert,
} from '@mui/material'
import { useQuery } from '@tanstack/react-query'
import { roomsService, CreateRoomDto, UpdateRoomDto, RoomDto } from '@/services/rooms.service'
import { staffService } from '@/services/staff.service'
import { equipmentService } from '@/services/equipment.service'
import { ResourceAvailabilityStatus } from '@/services/resources.service'

interface RoomFormProps {
  open: boolean
  onClose: () => void
  onSuccess: () => void
  roomId?: string
}

export const RoomForm = ({ open, onClose, onSuccess, roomId }: RoomFormProps) => {
  const [formData, setFormData] = useState<CreateRoomDto>({
    name: '',
    number: '',
    description: '',
    floor: '',
    building: '',
    location: '',
    capacity: 1,
    area: undefined,
    primaryStaffId: undefined,
    staffIds: [],
    equipmentIds: [],
  })
  const [isActive, setIsActive] = useState(true)
  const [availabilityStatus, setAvailabilityStatus] = useState<number>(1)
  const [loading, setLoading] = useState(false)
  const [error, setError] = useState<string | null>(null)

  const { data: room, isLoading: isLoadingRoom } = useQuery({
    queryKey: ['rooms', roomId],
    queryFn: () => (roomId ? roomsService.getById(roomId) : null),
    enabled: !!roomId && open,
  })

  const { data: staff = [] } = useQuery({
    queryKey: ['staff'],
    queryFn: () => staffService.getAll(),
    enabled: open,
  })

  const { data: equipment = [] } = useQuery({
    queryKey: ['equipment'],
    queryFn: () => equipmentService.getAll({ isActive: true }),
    enabled: open,
  })

  useEffect(() => {
    if (room) {
      setFormData({
        name: room.name,
        number: room.number || '',
        description: room.description || '',
        floor: room.floor || '',
        building: room.building || '',
        location: room.location || '',
        capacity: room.capacity,
        area: room.area || undefined,
        primaryStaffId: room.primaryStaffId,
        staffIds: room.staff.map((s) => s.staffId),
        equipmentIds: room.equipment.map((e) => e.equipmentId),
      })
      setIsActive(room.isActive)
      setAvailabilityStatus(room.availabilityStatus)
    } else if (open) {
      // Сброс формы при открытии для создания
      setFormData({
        name: '',
        number: '',
        description: '',
        floor: '',
        building: '',
        location: '',
        capacity: 1,
        area: undefined,
        primaryStaffId: undefined,
        staffIds: [],
        equipmentIds: [],
      })
      setIsActive(true)
      setAvailabilityStatus(1)
    }
  }, [room, open])

  const handleSubmit = async () => {
    setError(null)
    setLoading(true)

    try {
      if (roomId) {
        const updateDto: UpdateRoomDto = {
          name: formData.name,
          number: formData.number || undefined,
          description: formData.description || undefined,
          floor: formData.floor || undefined,
          building: formData.building || undefined,
          location: formData.location || undefined,
          capacity: formData.capacity,
          area: formData.area,
          isActive,
          availabilityStatus,
          primaryStaffId: formData.primaryStaffId,
        }
        await roomsService.update(roomId, updateDto)

        // Обновление связей с сотрудниками и оборудованием
        const currentStaffIds = room?.staff.map((s) => s.staffId) || []
        const currentEquipmentIds = room?.equipment.map((e) => e.equipmentId) || []

        // Добавление новых сотрудников
        for (const staffId of formData.staffIds || []) {
          if (!currentStaffIds.includes(staffId)) {
            await roomsService.assignStaff(roomId, staffId, {
              isPrimary: staffId === formData.primaryStaffId,
            })
          }
        }

        // Удаление убранных сотрудников
        for (const staffId of currentStaffIds) {
          if (!formData.staffIds?.includes(staffId)) {
            await roomsService.unassignStaff(roomId, staffId)
          }
        }

        // Добавление нового оборудования
        for (const equipmentId of formData.equipmentIds || []) {
          if (!currentEquipmentIds.includes(equipmentId)) {
            await roomsService.installEquipment(roomId, equipmentId)
          }
        }

        // Удаление убранного оборудования
        for (const equipmentId of currentEquipmentIds) {
          if (!formData.equipmentIds?.includes(equipmentId)) {
            await roomsService.removeEquipment(roomId, equipmentId)
          }
        }
      } else {
        await roomsService.create(formData)
      }

      onSuccess()
    } catch (err: any) {
      setError(err.response?.data?.message || 'Ошибка при сохранении кабинета')
    } finally {
      setLoading(false)
    }
  }

  if (isLoadingRoom) {
    return null
  }

  return (
    <Dialog open={open} onClose={onClose} maxWidth="md" fullWidth>
      <DialogTitle>{roomId ? 'Редактировать кабинет' : 'Создать кабинет'}</DialogTitle>
      <DialogContent>
        {error && (
          <Alert severity="error" sx={{ mb: 2 }}>
            {error}
          </Alert>
        )}

        <Grid container spacing={2} sx={{ mt: 1 }}>
          <Grid item xs={12} sm={6}>
            <TextField
              fullWidth
              label="Название кабинета *"
              value={formData.name}
              onChange={(e) => setFormData({ ...formData, name: e.target.value })}
              required
            />
          </Grid>
          <Grid item xs={12} sm={6}>
            <TextField
              fullWidth
              label="Номер кабинета"
              value={formData.number}
              onChange={(e) => setFormData({ ...formData, number: e.target.value })}
            />
          </Grid>
          <Grid item xs={12}>
            <TextField
              fullWidth
              label="Описание"
              value={formData.description}
              onChange={(e) => setFormData({ ...formData, description: e.target.value })}
              multiline
              rows={3}
            />
          </Grid>
          <Grid item xs={12} sm={4}>
            <TextField
              fullWidth
              label="Здание"
              value={formData.building}
              onChange={(e) => setFormData({ ...formData, building: e.target.value })}
            />
          </Grid>
          <Grid item xs={12} sm={4}>
            <TextField
              fullWidth
              label="Этаж"
              value={formData.floor}
              onChange={(e) => setFormData({ ...formData, floor: e.target.value })}
            />
          </Grid>
          <Grid item xs={12} sm={4}>
            <TextField
              fullWidth
              label="Расположение"
              value={formData.location}
              onChange={(e) => setFormData({ ...formData, location: e.target.value })}
            />
          </Grid>
          <Grid item xs={12} sm={6}>
            <TextField
              fullWidth
              type="number"
              label="Вместимость (чел.) *"
              value={formData.capacity}
              onChange={(e) => setFormData({ ...formData, capacity: parseInt(e.target.value) || 1 })}
              required
              inputProps={{ min: 1 }}
            />
          </Grid>
          <Grid item xs={12} sm={6}>
            <TextField
              fullWidth
              type="number"
              label="Площадь (м²)"
              value={formData.area || ''}
              onChange={(e) => setFormData({ ...formData, area: e.target.value ? parseFloat(e.target.value) : undefined })}
              inputProps={{ min: 0, step: 0.1 }}
            />
          </Grid>
          {roomId && (
            <>
              <Grid item xs={12} sm={6}>
                <FormControlLabel
                  control={<Switch checked={isActive} onChange={(e) => setIsActive(e.target.checked)} />}
                  label="Активен"
                />
              </Grid>
              <Grid item xs={12} sm={6}>
                <FormControl fullWidth>
                  <InputLabel>Статус доступности</InputLabel>
                  <Select
                    value={availabilityStatus}
                    onChange={(e) => setAvailabilityStatus(e.target.value as number)}
                    label="Статус доступности"
                  >
                    <MenuItem value={1}>Доступен</MenuItem>
                    <MenuItem value={2}>В использовании</MenuItem>
                    <MenuItem value={3}>На обслуживании</MenuItem>
                    <MenuItem value={4}>Недоступен</MenuItem>
                  </Select>
                </FormControl>
              </Grid>
            </>
          )}
          <Grid item xs={12}>
            <Autocomplete
              options={staff}
              getOptionLabel={(option) => option.fullName || `${option.lastName} ${option.firstName}`}
              value={staff.find((s) => s.id === formData.primaryStaffId) || null}
              onChange={(_, value) => setFormData({ ...formData, primaryStaffId: value?.id })}
              renderInput={(params) => (
                <TextField {...params} label="Основной сотрудник" />
              )}
            />
          </Grid>
          <Grid item xs={12}>
            <Autocomplete
              multiple
              options={staff}
              getOptionLabel={(option) => option.fullName || `${option.lastName} ${option.firstName}`}
              value={staff.filter((s) => formData.staffIds?.includes(s.id))}
              onChange={(_, value) => setFormData({ ...formData, staffIds: value.map((s) => s.id) })}
              renderInput={(params) => (
                <TextField {...params} label="Сотрудники кабинета" />
              )}
              renderOption={(props, option, { selected }) => (
                <li {...props}>
                  <Checkbox checked={selected} />
                  {option.fullName || `${option.lastName} ${option.firstName}`}
                </li>
              )}
            />
          </Grid>
          <Grid item xs={12}>
            <Autocomplete
              multiple
              options={equipment}
              getOptionLabel={(option) => `${option.name}${option.model ? ` (${option.model})` : ''}`}
              value={equipment.filter((e) => formData.equipmentIds?.includes(e.id))}
              onChange={(_, value) => setFormData({ ...formData, equipmentIds: value.map((e) => e.id) })}
              renderInput={(params) => (
                <TextField {...params} label="Оборудование в кабинете" />
              )}
              renderOption={(props, option, { selected }) => (
                <li {...props}>
                  <Checkbox checked={selected} />
                  {option.name} {option.model && `(${option.model})`}
                </li>
              )}
            />
          </Grid>
        </Grid>
      </DialogContent>
      <DialogActions>
        <Button onClick={onClose}>Отмена</Button>
        <Button variant="contained" onClick={handleSubmit} disabled={loading || !formData.name}>
          {loading ? 'Сохранение...' : roomId ? 'Сохранить' : 'Создать'}
        </Button>
      </DialogActions>
    </Dialog>
  )
}

