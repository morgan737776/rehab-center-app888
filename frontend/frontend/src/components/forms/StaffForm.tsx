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
  Divider,
  FormControlLabel,
  Checkbox,
  FormControl,
  InputLabel,
  Select,
  Chip,
  OutlinedInput,
} from '@mui/material'
import { useQuery } from '@tanstack/react-query'
import { staffService, StaffDetailDto } from '@/services/staff.service'
import { roomsService, RoomDto } from '@/services/rooms.service'
import { equipmentService, EquipmentDto } from '@/services/equipment.service'

interface StaffFormProps {
  open: boolean
  onClose: () => void
  onSuccess: () => void
  staffId?: string
}

interface FormData {
  firstName: string
  lastName: string
  middleName: string
  dateOfBirth: string
  gender: number
  phone: string
  email: string
  address: string
  position: string
  specialization: string
  qualifications: string
  medicalLicense: string
  licenseExpiryDate: string
  hireDate: string
  workScheduleJson: string
  isActive: boolean
  excludeFromSchedule: boolean
  roomIds: string[]
  equipmentIds: string[]
  primaryRoomId: string
}

export const StaffForm = ({ open, onClose, onSuccess, staffId }: StaffFormProps) => {
  const [formData, setFormData] = useState<FormData>({
    firstName: '',
    lastName: '',
    middleName: '',
    dateOfBirth: '',
    gender: 0,
    phone: '',
    email: '',
    address: '',
    position: '',
    specialization: '',
    qualifications: '',
    medicalLicense: '',
    licenseExpiryDate: '',
    hireDate: new Date().toISOString().split('T')[0],
    workScheduleJson: '',
    isActive: true,
    excludeFromSchedule: false,
    roomIds: [],
    equipmentIds: [],
    primaryRoomId: '',
  })
  const [loading, setLoading] = useState(false)
  const [error, setError] = useState<string | null>(null)

  const isEdit = !!staffId

  // Загрузка списков кабинетов и оборудования
  const { data: rooms = [] } = useQuery<RoomDto[]>({
    queryKey: ['rooms', 'active'],
    queryFn: () => roomsService.getAll({ isActive: true }),
    enabled: open,
  })

  const { data: equipment = [] } = useQuery<EquipmentDto[]>({
    queryKey: ['equipment', 'active'],
    queryFn: () => equipmentService.getAll({ isActive: true }),
    enabled: open,
  })

  useEffect(() => {
    if (open && staffId) {
      staffService
        .getById(staffId)
        .then((staff: StaffDetailDto) => {
          // Нормализуем значение должности, если оно не соответствует допустимым значениям
          const validPositions = ['Врач', 'Реабилитолог', 'Медсестра', 'Специалист ЛФК', 'Массажист', 'Психолог', 'Регистратор', 'Администратор', 'Сотрудник']
          const normalizedPosition = staff.position && validPositions.includes(staff.position) 
            ? staff.position 
            : staff.position || ''
          
          setFormData({
            firstName: staff.firstName || '',
            lastName: staff.lastName || '',
            middleName: staff.middleName || '',
            dateOfBirth: staff.dateOfBirth ? staff.dateOfBirth.split('T')[0] : '',
            gender: staff.gender ?? 0,
            phone: staff.phone || '',
            email: staff.email || '',
            address: staff.address || '',
            position: normalizedPosition,
            specialization: staff.specialization || '',
            qualifications: staff.qualifications || '',
            medicalLicense: staff.medicalLicense || '',
            licenseExpiryDate: staff.licenseExpiryDate ? staff.licenseExpiryDate.split('T')[0] : '',
            hireDate: staff.hireDate ? staff.hireDate.split('T')[0] : new Date().toISOString().split('T')[0],
            workScheduleJson: staff.workScheduleJson || '',
            isActive: staff.isActive ?? true,
            excludeFromSchedule: staff.excludeFromSchedule ?? false,
            roomIds: staff.rooms?.map((r) => r.roomId) || [],
            equipmentIds: staff.equipment?.map((e) => e.equipmentId) || [],
            primaryRoomId: staff.rooms?.find((r) => r.isPrimary)?.roomId || '',
          })
        })
        .catch((err) => {
          console.error('Ошибка загрузки данных сотрудника:', err)
          setError(err.message || 'Ошибка при загрузке данных сотрудника')
        })
    } else if (open) {
      setFormData({
        firstName: '',
        lastName: '',
        middleName: '',
        dateOfBirth: '',
        gender: 0,
        phone: '',
        email: '',
        address: '',
        position: '',
        specialization: '',
        qualifications: '',
        medicalLicense: '',
        licenseExpiryDate: '',
        hireDate: new Date().toISOString().split('T')[0],
        workScheduleJson: '',
        isActive: true,
        excludeFromSchedule: false,
        roomIds: [],
        equipmentIds: [],
        primaryRoomId: '',
      })
      setError(null)
    }
  }, [open, staffId])

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault()
    setLoading(true)
    setError(null)

    try {
      const data: any = {
        firstName: formData.firstName,
        lastName: formData.lastName,
        phone: formData.phone,
        position: formData.position,
        isActive: formData.isActive,
        excludeFromSchedule: formData.excludeFromSchedule,
      }
      
      // При редактировании отправляем все поля, включая пустые строки
      if (isEdit) {
        // Обязательные поля
        data.hireDate = formData.hireDate
        // Опциональные поля - отправляем как есть (включая пустые строки)
        data.middleName = formData.middleName
        data.email = formData.email
        data.address = formData.address
        data.specialization = formData.specialization
        data.qualifications = formData.qualifications
        data.medicalLicense = formData.medicalLicense
        data.licenseExpiryDate = formData.licenseExpiryDate || null
        data.workScheduleJson = formData.workScheduleJson
        data.excludeFromSchedule = formData.excludeFromSchedule
        // Связи с кабинетами и оборудованием
        data.roomIds = formData.roomIds
        data.equipmentIds = formData.equipmentIds
        if (formData.primaryRoomId) {
          data.primaryRoomId = formData.primaryRoomId
        }
      } else {
        // При создании отправляем только заполненные поля
        data.dateOfBirth = formData.dateOfBirth
        data.gender = formData.gender
        data.hireDate = formData.hireDate
        if (formData.middleName) data.middleName = formData.middleName
        if (formData.email) data.email = formData.email
        if (formData.address) data.address = formData.address
        if (formData.specialization) data.specialization = formData.specialization
        if (formData.qualifications) data.qualifications = formData.qualifications
        if (formData.medicalLicense) data.medicalLicense = formData.medicalLicense
        if (formData.licenseExpiryDate) data.licenseExpiryDate = formData.licenseExpiryDate
        if (formData.workScheduleJson) data.workScheduleJson = formData.workScheduleJson
        if (formData.roomIds.length > 0) {
          data.roomIds = formData.roomIds
          if (formData.primaryRoomId) {
            data.primaryRoomId = formData.primaryRoomId
          }
        }
        if (formData.equipmentIds.length > 0) {
          data.equipmentIds = formData.equipmentIds
        }
      }

      if (isEdit && staffId) {
        await staffService.update(staffId, data)
      } else {
        await staffService.create(data)
      }

      onSuccess()
      onClose()
    } catch (err: any) {
      // Обработка конфликта версий (409)
      if (err.response?.status === 409) {
        setError('Ресурс был изменен другим пользователем. Пожалуйста, обновите страницу и попробуйте снова.')
      } else {
        setError(err.response?.data?.message || err.message || 'Ошибка при сохранении')
      }
    } finally {
      setLoading(false)
    }
  }

  const handleChange = (field: keyof FormData) => (
    e: React.ChangeEvent<HTMLInputElement | HTMLTextAreaElement>
  ) => {
    const value = e.target.type === 'checkbox' ? (e.target as HTMLInputElement).checked : e.target.value
    setFormData((prev) => ({
      ...prev,
      [field]: value,
    }))
  }

  const handleRoomChange = (roomIds: string[]) => {
    setFormData((prev) => ({
      ...prev,
      roomIds,
      // Если основной кабинет не в списке, сбрасываем его
      primaryRoomId: prev.primaryRoomId && roomIds.includes(prev.primaryRoomId) ? prev.primaryRoomId : '',
    }))
  }

  const handleEquipmentChange = (equipmentIds: string[]) => {
    setFormData((prev) => ({
      ...prev,
      equipmentIds,
    }))
  }

  return (
    <Dialog open={open} onClose={onClose} maxWidth="md" fullWidth>
      <form onSubmit={handleSubmit}>
        <DialogTitle>{isEdit ? 'Редактировать сотрудника' : 'Добавить сотрудника'}</DialogTitle>
        <DialogContent dividers>
          {error && (
            <Box sx={{ mb: 2 }}>
              <Typography color="error">{error}</Typography>
            </Box>
          )}

          <Typography variant="h6" gutterBottom sx={{ mt: 1 }}>
            Персональные данные
          </Typography>
          <Grid container spacing={2}>
            <Grid item xs={12} sm={4}>
              <TextField
                fullWidth
                required
                label="Фамилия"
                value={formData.lastName}
                onChange={handleChange('lastName')}
              />
            </Grid>
            <Grid item xs={12} sm={4}>
              <TextField
                fullWidth
                required
                label="Имя"
                value={formData.firstName}
                onChange={handleChange('firstName')}
              />
            </Grid>
            <Grid item xs={12} sm={4}>
              <TextField
                fullWidth
                label="Отчество"
                value={formData.middleName}
                onChange={handleChange('middleName')}
              />
            </Grid>
            <Grid item xs={12} sm={4}>
              <TextField
                fullWidth
                required
                label="Дата рождения"
                type="date"
                value={formData.dateOfBirth}
                onChange={handleChange('dateOfBirth')}
                InputLabelProps={{ shrink: true }}
              />
            </Grid>
            <Grid item xs={12} sm={4}>
              <TextField
                fullWidth
                required
                select
                label="Пол"
                value={formData.gender}
                onChange={(e) => setFormData((prev) => ({ ...prev, gender: Number(e.target.value) }))}
              >
                <MenuItem value={0}>Мужской</MenuItem>
                <MenuItem value={1}>Женский</MenuItem>
              </TextField>
            </Grid>
          </Grid>

          <Divider sx={{ my: 3 }} />

          <Typography variant="h6" gutterBottom>
            Контактная информация
          </Typography>
          <Grid container spacing={2}>
            <Grid item xs={12} sm={6}>
              <TextField
                fullWidth
                required
                label="Телефон"
                value={formData.phone}
                onChange={handleChange('phone')}
              />
            </Grid>
            <Grid item xs={12} sm={6}>
              <TextField
                fullWidth
                label="Email"
                type="email"
                value={formData.email}
                onChange={handleChange('email')}
              />
            </Grid>
            <Grid item xs={12}>
              <TextField
                fullWidth
                label="Адрес"
                multiline
                rows={2}
                value={formData.address}
                onChange={handleChange('address')}
              />
            </Grid>
          </Grid>

          <Divider sx={{ my: 3 }} />

          <Typography variant="h6" gutterBottom>
            Профессиональные данные
          </Typography>
          <Grid container spacing={2}>
            <Grid item xs={12} sm={6}>
              <TextField
                fullWidth
                required
                label="Должность"
                value={formData.position}
                onChange={handleChange('position')}
                select
                error={!!(formData.position && !['Врач', 'Реабилитолог', 'Медсестра', 'Специалист ЛФК', 'Массажист', 'Психолог', 'Регистратор', 'Администратор', 'Сотрудник'].includes(formData.position))}
                helperText={formData.position && !['Врач', 'Реабилитолог', 'Медсестра', 'Специалист ЛФК', 'Массажист', 'Психолог', 'Регистратор', 'Администратор', 'Сотрудник'].includes(formData.position) ? 'Выберите должность из списка' : ''}
              >
                <MenuItem value="Врач">Врач</MenuItem>
                <MenuItem value="Реабилитолог">Реабилитолог</MenuItem>
                <MenuItem value="Медсестра">Медсестра</MenuItem>
                <MenuItem value="Специалист ЛФК">Специалист ЛФК</MenuItem>
                <MenuItem value="Массажист">Массажист</MenuItem>
                <MenuItem value="Психолог">Психолог</MenuItem>
                <MenuItem value="Регистратор">Регистратор</MenuItem>
                <MenuItem value="Администратор">Администратор</MenuItem>
                <MenuItem value="Сотрудник">Сотрудник</MenuItem>
              </TextField>
            </Grid>
            <Grid item xs={12} sm={6}>
              <TextField
                fullWidth
                label="Специализация"
                value={formData.specialization}
                onChange={handleChange('specialization')}
                placeholder="Например: Неврология, Ортопедия"
              />
            </Grid>
            <Grid item xs={12}>
              <TextField
                fullWidth
                label="Квалификации и образование"
                multiline
                rows={3}
                value={formData.qualifications}
                onChange={handleChange('qualifications')}
                placeholder="Опишите образование, квалификации, курсы повышения квалификации"
              />
            </Grid>
            <Grid item xs={12} sm={6}>
              <TextField
                fullWidth
                label="Медицинская лицензия"
                value={formData.medicalLicense}
                onChange={handleChange('medicalLicense')}
              />
            </Grid>
            <Grid item xs={12} sm={6}>
              <TextField
                fullWidth
                label="Дата окончания лицензии"
                type="date"
                value={formData.licenseExpiryDate}
                onChange={handleChange('licenseExpiryDate')}
                InputLabelProps={{ shrink: true }}
              />
            </Grid>
            <Grid item xs={12} sm={6}>
              <TextField
                fullWidth
                required
                label="Дата приема на работу"
                type="date"
                value={formData.hireDate}
                onChange={handleChange('hireDate')}
                InputLabelProps={{ shrink: true }}
              />
            </Grid>
            <Grid item xs={12} sm={6}>
              <FormControlLabel
                control={
                  <Checkbox
                    checked={formData.isActive}
                    onChange={(e) => setFormData((prev) => ({ ...prev, isActive: e.target.checked }))}
                  />
                }
                label="Активен"
              />
            </Grid>
            <Grid item xs={12} sm={6}>
              <FormControlLabel
                control={
                  <Checkbox
                    checked={formData.excludeFromSchedule}
                    onChange={(e) => setFormData((prev) => ({ ...prev, excludeFromSchedule: e.target.checked }))}
                  />
                }
                label="Исключить из расписания"
              />
              <Typography variant="caption" color="text.secondary" sx={{ ml: 4, display: 'block', mt: -1 }}>
                Сотрудник не будет отображаться в списках при создании назначений
              </Typography>
            </Grid>
          </Grid>

          <Divider sx={{ my: 3 }} />

          <Typography variant="h6" gutterBottom>
            Кабинеты
          </Typography>
          <Grid container spacing={2}>
            <Grid item xs={12}>
              <FormControl fullWidth>
                <InputLabel>Кабинеты</InputLabel>
                <Select
                  multiple
                  value={formData.roomIds}
                  onChange={(e) => handleRoomChange(e.target.value as string[])}
                  input={<OutlinedInput label="Кабинеты" />}
                  renderValue={(selected) => (
                    <Box sx={{ display: 'flex', flexWrap: 'wrap', gap: 0.5 }}>
                      {selected.map((roomId) => {
                        const room = rooms.find((r) => r.id === roomId)
                        return (
                          <Chip
                            key={roomId}
                            label={room ? `${room.name}${room.number ? ` (${room.number})` : ''}` : roomId}
                            size="small"
                          />
                        )
                      })}
                    </Box>
                  )}
                >
                  {rooms.map((room) => (
                    <MenuItem key={room.id} value={room.id}>
                      {room.name}
                      {room.number && ` (${room.number})`}
                    </MenuItem>
                  ))}
                </Select>
              </FormControl>
            </Grid>
            {formData.roomIds.length > 0 && (
              <Grid item xs={12}>
                <FormControl fullWidth>
                  <InputLabel>Основной кабинет</InputLabel>
                  <Select
                    value={formData.primaryRoomId}
                    onChange={(e) => setFormData((prev) => ({ ...prev, primaryRoomId: e.target.value }))}
                    label="Основной кабинет"
                  >
                    {formData.roomIds.map((roomId) => {
                      const room = rooms.find((r) => r.id === roomId)
                      return (
                        <MenuItem key={roomId} value={roomId}>
                          {room ? `${room.name}${room.number ? ` (${room.number})` : ''}` : roomId}
                        </MenuItem>
                      )
                    })}
                  </Select>
                </FormControl>
              </Grid>
            )}
          </Grid>

          <Divider sx={{ my: 3 }} />

          <Typography variant="h6" gutterBottom>
            Оборудование
          </Typography>
          <Grid container spacing={2}>
            <Grid item xs={12}>
              <FormControl fullWidth>
                <InputLabel>Оборудование</InputLabel>
                <Select
                  multiple
                  value={formData.equipmentIds}
                  onChange={(e) => handleEquipmentChange(e.target.value as string[])}
                  input={<OutlinedInput label="Оборудование" />}
                  renderValue={(selected) => (
                    <Box sx={{ display: 'flex', flexWrap: 'wrap', gap: 0.5 }}>
                      {selected.map((equipmentId) => {
                        const eq = equipment.find((e) => e.id === equipmentId)
                        return (
                          <Chip
                            key={equipmentId}
                            label={eq ? `${eq.name}${eq.model ? ` (${eq.model})` : ''}` : equipmentId}
                            size="small"
                          />
                        )
                      })}
                    </Box>
                  )}
                >
                  {equipment.map((eq) => (
                    <MenuItem key={eq.id} value={eq.id}>
                      {eq.name}
                      {eq.model && ` (${eq.model})`}
                    </MenuItem>
                  ))}
                </Select>
              </FormControl>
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

