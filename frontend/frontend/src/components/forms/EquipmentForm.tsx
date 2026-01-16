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
import { equipmentService, CreateEquipmentDto, UpdateEquipmentDto, EquipmentDto, EquipmentStatus } from '@/services/equipment.service'
import { roomsService } from '@/services/rooms.service'
import { staffService } from '@/services/staff.service'

interface EquipmentFormProps {
  open: boolean
  onClose: () => void
  onSuccess: () => void
  equipmentId?: string
}

export const EquipmentForm = ({ open, onClose, onSuccess, equipmentId }: EquipmentFormProps) => {
  const [formData, setFormData] = useState<CreateEquipmentDto>({
    name: '',
    model: '',
    serialNumber: '',
    manufacturer: '',
    description: '',
    purchaseDate: undefined,
    lastMaintenanceDate: undefined,
    nextMaintenanceDate: undefined,
    warrantyExpiryDate: undefined,
    status: EquipmentStatus.Available,
    location: '',
    roomId: undefined,
    roomIds: [],
    staffIds: [],
  })
  const [isActive, setIsActive] = useState(true)
  const [loading, setLoading] = useState(false)
  const [error, setError] = useState<string | null>(null)

  const { data: equipment, isLoading: isLoadingEquipment } = useQuery({
    queryKey: ['equipment', equipmentId],
    queryFn: () => (equipmentId ? equipmentService.getById(equipmentId) : null),
    enabled: !!equipmentId && open,
  })

  const { data: rooms = [] } = useQuery({
    queryKey: ['rooms'],
    queryFn: () => roomsService.getAll({ isActive: true }),
    enabled: open,
  })

  const { data: staff = [] } = useQuery({
    queryKey: ['staff'],
    queryFn: () => staffService.getAll(),
    enabled: open,
  })

  useEffect(() => {
    if (equipment) {
      setFormData({
        name: equipment.name,
        model: equipment.model || '',
        serialNumber: equipment.serialNumber || '',
        manufacturer: equipment.manufacturer || '',
        description: equipment.description || '',
        purchaseDate: equipment.purchaseDate,
        lastMaintenanceDate: equipment.lastMaintenanceDate,
        nextMaintenanceDate: equipment.nextMaintenanceDate,
        warrantyExpiryDate: equipment.warrantyExpiryDate,
        status: equipment.status,
        location: equipment.location || '',
        roomId: equipment.roomId,
        roomIds: equipment.rooms?.map((r) => r.roomId) || [],
        staffIds: equipment.staff?.map((s) => s.staffId) || [],
      })
      setIsActive(equipment.isActive)
    } else if (open) {
      // Сброс формы при открытии для создания
      setFormData({
        name: '',
        model: '',
        serialNumber: '',
        manufacturer: '',
        description: '',
        purchaseDate: undefined,
        lastMaintenanceDate: undefined,
        nextMaintenanceDate: undefined,
        warrantyExpiryDate: undefined,
        status: EquipmentStatus.Available,
        location: '',
        roomId: undefined,
        roomIds: [],
        staffIds: [],
      })
      setIsActive(true)
    }
  }, [equipment, open])

  const handleSubmit = async () => {
    setError(null)
    setLoading(true)

    try {
      if (equipmentId) {
        const updateDto: UpdateEquipmentDto = {
          name: formData.name,
          model: formData.model || undefined,
          serialNumber: formData.serialNumber || undefined,
          manufacturer: formData.manufacturer || undefined,
          description: formData.description || undefined,
          purchaseDate: formData.purchaseDate,
          lastMaintenanceDate: formData.lastMaintenanceDate,
          nextMaintenanceDate: formData.nextMaintenanceDate,
          warrantyExpiryDate: formData.warrantyExpiryDate,
          status: formData.status,
          isActive,
          location: formData.location || undefined,
          roomId: formData.roomId,
        }
        await equipmentService.update(equipmentId, updateDto)

        // Обновление связей с кабинетами и сотрудниками
        const currentRoomIds = equipment?.rooms?.map((r) => r.roomId) || []
        const currentStaffIds = equipment?.staff?.map((s) => s.staffId) || []

        // Добавление новых кабинетов
        for (const roomId of formData.roomIds || []) {
          if (!currentRoomIds.includes(roomId)) {
            await roomsService.installEquipment(roomId, equipmentId)
          }
        }

        // Удаление убранных кабинетов
        for (const roomId of currentRoomIds) {
          if (!formData.roomIds?.includes(roomId)) {
            await roomsService.removeEquipment(roomId, equipmentId)
          }
        }

        // Добавление новых сотрудников
        for (const staffId of formData.staffIds || []) {
          if (!currentStaffIds.includes(staffId)) {
            await equipmentService.assignStaff(equipmentId, staffId)
          }
        }

        // Удаление убранных сотрудников
        for (const staffId of currentStaffIds) {
          if (!formData.staffIds?.includes(staffId)) {
            await equipmentService.unassignStaff(equipmentId, staffId)
          }
        }
      } else {
        await equipmentService.create(formData)
      }

      onSuccess()
    } catch (err: any) {
      setError(err.response?.data?.message || 'Ошибка при сохранении оборудования')
    } finally {
      setLoading(false)
    }
  }

  if (isLoadingEquipment) {
    return null
  }

  return (
    <Dialog open={open} onClose={onClose} maxWidth="md" fullWidth>
      <DialogTitle>{equipmentId ? 'Редактировать оборудование' : 'Создать оборудование'}</DialogTitle>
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
              label="Название оборудования *"
              value={formData.name}
              onChange={(e) => setFormData({ ...formData, name: e.target.value })}
              required
            />
          </Grid>
          <Grid item xs={12} sm={6}>
            <TextField
              fullWidth
              label="Модель"
              value={formData.model}
              onChange={(e) => setFormData({ ...formData, model: e.target.value })}
            />
          </Grid>
          <Grid item xs={12} sm={6}>
            <TextField
              fullWidth
              label="Серийный номер"
              value={formData.serialNumber}
              onChange={(e) => setFormData({ ...formData, serialNumber: e.target.value })}
            />
          </Grid>
          <Grid item xs={12} sm={6}>
            <TextField
              fullWidth
              label="Производитель"
              value={formData.manufacturer}
              onChange={(e) => setFormData({ ...formData, manufacturer: e.target.value })}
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
          <Grid item xs={12} sm={6}>
            <TextField
              fullWidth
              type="date"
              label="Дата покупки"
              value={formData.purchaseDate ? formData.purchaseDate.split('T')[0] : ''}
              onChange={(e) => setFormData({ ...formData, purchaseDate: e.target.value ? new Date(e.target.value).toISOString() : undefined })}
              InputLabelProps={{ shrink: true }}
            />
          </Grid>
          <Grid item xs={12} sm={6}>
            <TextField
              fullWidth
              type="date"
              label="Дата окончания гарантии"
              value={formData.warrantyExpiryDate ? formData.warrantyExpiryDate.split('T')[0] : ''}
              onChange={(e) => setFormData({ ...formData, warrantyExpiryDate: e.target.value ? new Date(e.target.value).toISOString() : undefined })}
              InputLabelProps={{ shrink: true }}
            />
          </Grid>
          <Grid item xs={12} sm={6}>
            <TextField
              fullWidth
              type="date"
              label="Последнее обслуживание"
              value={formData.lastMaintenanceDate ? formData.lastMaintenanceDate.split('T')[0] : ''}
              onChange={(e) => setFormData({ ...formData, lastMaintenanceDate: e.target.value ? new Date(e.target.value).toISOString() : undefined })}
              InputLabelProps={{ shrink: true }}
            />
          </Grid>
          <Grid item xs={12} sm={6}>
            <TextField
              fullWidth
              type="date"
              label="Следующее обслуживание"
              value={formData.nextMaintenanceDate ? formData.nextMaintenanceDate.split('T')[0] : ''}
              onChange={(e) => setFormData({ ...formData, nextMaintenanceDate: e.target.value ? new Date(e.target.value).toISOString() : undefined })}
              InputLabelProps={{ shrink: true }}
            />
          </Grid>
          <Grid item xs={12} sm={6}>
            <FormControl fullWidth>
              <InputLabel>Статус</InputLabel>
              <Select
                value={formData.status}
                onChange={(e) => setFormData({ ...formData, status: e.target.value as EquipmentStatus })}
                label="Статус"
              >
                <MenuItem value={EquipmentStatus.Available}>Доступно</MenuItem>
                <MenuItem value={EquipmentStatus.InUse}>В использовании</MenuItem>
                <MenuItem value={EquipmentStatus.Maintenance}>На обслуживании</MenuItem>
                <MenuItem value={EquipmentStatus.Unavailable}>Недоступно</MenuItem>
              </Select>
            </FormControl>
          </Grid>
          {equipmentId && (
            <Grid item xs={12} sm={6}>
              <FormControlLabel
                control={<Switch checked={isActive} onChange={(e) => setIsActive(e.target.checked)} />}
                label="Активно"
              />
            </Grid>
          )}
          <Grid item xs={12} sm={6}>
            <TextField
              fullWidth
              label="Расположение"
              value={formData.location}
              onChange={(e) => setFormData({ ...formData, location: e.target.value })}
            />
          </Grid>
          <Grid item xs={12} sm={6}>
            <Autocomplete
              options={rooms}
              getOptionLabel={(option) => `${option.name}${option.number ? ` (${option.number})` : ''}`}
              value={rooms.find((r) => r.id === formData.roomId) || null}
              onChange={(_, value) => setFormData({ ...formData, roomId: value?.id })}
              renderInput={(params) => (
                <TextField {...params} label="Текущее расположение (кабинет)" />
              )}
            />
          </Grid>
          <Grid item xs={12}>
            <Autocomplete
              multiple
              options={rooms}
              getOptionLabel={(option) => `${option.name}${option.number ? ` (${option.number})` : ''}`}
              value={rooms.filter((r) => formData.roomIds?.includes(r.id))}
              onChange={(_, value) => setFormData({ ...formData, roomIds: value.map((r) => r.id) })}
              renderInput={(params) => (
                <TextField {...params} label="Кабинеты, где установлено оборудование" />
              )}
              renderOption={(props, option, { selected }) => (
                <li {...props}>
                  <Checkbox checked={selected} />
                  {option.name} {option.number && `(${option.number})`}
                </li>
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
                <TextField {...params} label="Ответственные сотрудники" />
              )}
              renderOption={(props, option, { selected }) => (
                <li {...props}>
                  <Checkbox checked={selected} />
                  {option.fullName || `${option.lastName} ${option.firstName}`}
                </li>
              )}
            />
          </Grid>
        </Grid>
      </DialogContent>
      <DialogActions>
        <Button onClick={onClose}>Отмена</Button>
        <Button variant="contained" onClick={handleSubmit} disabled={loading || !formData.name}>
          {loading ? 'Сохранение...' : equipmentId ? 'Сохранить' : 'Создать'}
        </Button>
      </DialogActions>
    </Dialog>
  )
}

