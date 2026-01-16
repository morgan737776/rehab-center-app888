import { useState, useEffect } from 'react'
import {
  Box,
  Typography,
  Table,
  TableBody,
  TableCell,
  TableContainer,
  TableHead,
  TableRow,
  Paper,
  Alert,
  Button,
  IconButton,
  Chip,
  Dialog,
  DialogTitle,
  DialogContent,
  DialogActions,
  TextField,
  Grid,
  MenuItem,
  FormControl,
  InputLabel,
  Select,
  Skeleton,
  FormControlLabel,
  Switch,
} from '@mui/material'
import { useQuery, useQueryClient } from '@tanstack/react-query'
import {
  servicesService,
  ServiceDto,
  CreateServiceDto,
  ServiceCategory,
  ServiceType,
} from '@/services/services.service'
import { api } from '@/services/api'
import { useOptimisticMutation, createOptimisticListUpdate } from '@/hooks/useOptimisticMutation'
import { LoadingSpinner } from '@/components/common/LoadingSpinner'
import { TableSkeleton } from '@/components/common/TableSkeleton'
import { EmptyState } from '@/components/common/EmptyState'
import AddIcon from '@mui/icons-material/Add'
import EditIcon from '@mui/icons-material/Edit'
import DeleteIcon from '@mui/icons-material/Delete'
import MedicalServicesIcon from '@mui/icons-material/MedicalServices'

const ServicesPage = () => {
  const [formOpen, setFormOpen] = useState(false)
  const [editingService, setEditingService] = useState<ServiceDto | null>(null)
  const [categoryFilter, setCategoryFilter] = useState<string>('')
  const queryClient = useQueryClient()

  const { data: services, isLoading, refetch: refetchServices } = useQuery({
    queryKey: ['services'],
    queryFn: () => servicesService.getAll(),
    staleTime: 0, // Данные считаются устаревшими сразу (для быстрого обновления после удаления)
    refetchInterval: false, // Отключаем автоматическое обновление (обновляем только при необходимости)
    refetchOnWindowFocus: true, // Обновление при возврате фокуса на окно
    refetchOnMount: true, // Обновление при монтировании компонента
  })

  const { data: categories } = useQuery({
    queryKey: ['service-categories'],
    queryFn: () => servicesService.getCategories(),
  })

  const filteredServices = services?.filter(
    (s) => {
      // Фильтруем удаленные услуги (если есть поле isDeleted)
      if ((s as any).isDeleted === true) return false
      // Фильтруем по категории
      return !categoryFilter || s.category === categoryFilter || s.categoryValue?.toString() === categoryFilter
    }
  )

  const getCategoryDisplayName = (category: string) => {
    const categoryMap: Record<string, string> = {
      Consultation: 'Консультации',
      Procedure: 'Процедуры',
      Diagnostics: 'Диагностика',
      Rehab: 'Реабилитация',
    }
    return categoryMap[category] || category
  }

  const handleCreate = () => {
    setEditingService(null)
    setFormOpen(true)
  }

  const handleEdit = (service: ServiceDto) => {
    setEditingService(service)
    setFormOpen(true)
  }

  const handleSubmit = async (data: CreateServiceDto) => {
    try {
      if (editingService) {
        await servicesService.update(editingService.id, data)
      } else {
        await servicesService.create(data)
      }
      queryClient.invalidateQueries({ queryKey: ['services'] })
      setFormOpen(false)
      setEditingService(null)
    } catch (error: any) {
      console.error('Error saving service:', error)
      if (error.response?.status === 401 || error.response?.status === 403) {
        alert('У вас нет прав для редактирования услуг. Требуется роль администратора.')
      } else if (error.response?.status === 404) {
        alert('Услуга не найдена.')
      } else {
        alert('Ошибка при сохранении услуги: ' + (error.message || 'Неизвестная ошибка'))
      }
    }
  }

  const listUpdate = createOptimisticListUpdate<ServiceDto>(['services'], queryClient)

  const deleteServiceMutation = useOptimisticMutation({
    mutationFn: (id: string) => servicesService.delete(id),
    invalidateQueries: ['services', 'service-categories', 'reference-data'],
    onOptimisticUpdate: (id: string) => {
      // Мгновенно удаляем из списка - принудительно обновляем все связанные кэши
      let previousData: ServiceDto[] | undefined
      
      queryClient.setQueryData<ServiceDto[]>(['services'], (old = []) => {
        previousData = old
        const filtered = old.filter(item => item.id !== id)
        console.log('[ServicesPage] Optimistic update: removed service', id, 'from', old.length, 'to', filtered.length)
        return filtered
      })
      
      // Также обновляем другие кэши
      queryClient.setQueryData<ServiceDto[]>(['services', 'all'], (old = []) => {
        if (!old) return old
        return old.filter(item => item.id !== id)
      })
      
      // Rollback функция - возвращаем данные обратно (только если это не 404)
      return () => {
        console.log('[ServicesPage] Rollback: restoring service', id)
        if (previousData) {
          queryClient.setQueryData<ServiceDto[]>(['services'], previousData)
        }
      }
    },
    successMessage: 'Услуга успешно удалена',
    errorMessage: (error: any) => {
      // Для 404 не показываем ошибку, так как услуга уже удалена (идемпотентная операция)
      if (error.response?.status === 404) {
        return null // Не показываем сообщение об ошибке для 404
      }
      if (error.response?.status === 401 || error.response?.status === 403) {
        return 'У вас нет прав для удаления услуг. Требуется роль администратора.'
      }
      return error.response?.data?.message || error.message || 'Ошибка при удалении услуги'
    },
    onSuccess: async () => {
      // Принудительно обновляем список после успешного удаления
      console.log('[ServicesPage] Success: refreshing services list')
      // Инвалидируем все связанные кэши (это заставит React Query перезагрузить данные)
      await queryClient.invalidateQueries({ queryKey: ['services'], exact: false })
      await queryClient.invalidateQueries({ queryKey: ['service-categories'], exact: false })
      await queryClient.invalidateQueries({ queryKey: ['reference-data'], exact: false })
      await queryClient.invalidateQueries({ queryKey: ['staff-services'], exact: false })
      // Принудительно перезагружаем данные
      await refetchServices()
    },
    onError: async (error: any, variables, context: any) => {
      // При ошибке 404 (услуга уже удалена) обновление уже обработано в useOptimisticMutation
      // Но все равно обновляем список, чтобы убедиться, что данные актуальны
      if (error.response?.status === 404) {
        console.log('[ServicesPage] 404 Error: service already deleted, refreshing list')
        // Инвалидируем все связанные кэши (это заставит React Query перезагрузить данные)
        await queryClient.invalidateQueries({ queryKey: ['services'], exact: false })
        await queryClient.invalidateQueries({ queryKey: ['service-categories'], exact: false })
        await queryClient.invalidateQueries({ queryKey: ['reference-data'], exact: false })
        await queryClient.invalidateQueries({ queryKey: ['staff-services'], exact: false })
        // Принудительно перезагружаем данные
        await refetchServices()
      }
    },
  })

  const handleDelete = async (id: string) => {
    if (window.confirm('Вы уверены, что хотите удалить эту услугу?')) {
      // Сразу удаляем из UI для мгновенной обратной связи
      queryClient.setQueryData<ServiceDto[]>(['services'], (old = []) => {
        const filtered = old.filter(item => item.id !== id)
        console.log('[ServicesPage] handleDelete: immediately removing service', id, 'from', old.length, 'to', filtered.length)
        return filtered
      })
      
      // Также обновляем другие кэши, где могут быть услуги
      queryClient.setQueryData<ServiceDto[]>(['services', 'all'], (old = []) => {
        if (!old) return old
        return old.filter(item => item.id !== id)
      })
      
      try {
        await deleteServiceMutation.mutateAsync(id)
        // Список автоматически обновится через onSuccess в мутации
      } catch (error: any) {
        // Ошибка уже обработана в useOptimisticMutation
        // Если услуга уже удалена (404), принудительно обновляем список
        if (error.response?.status === 404) {
          console.log('[ServicesPage] handleDelete catch 404: refreshing list')
          // Услуга уже удалена - инвалидируем все кэши и загружаем заново
          await queryClient.invalidateQueries({ queryKey: ['services'], exact: false })
          await queryClient.invalidateQueries({ queryKey: ['service-categories'], exact: false })
          await queryClient.invalidateQueries({ queryKey: ['reference-data'], exact: false })
          await queryClient.invalidateQueries({ queryKey: ['staff-services'], exact: false })
          // Принудительно перезагружаем данные
          await refetchServices()
        }
      }
    }
  }

  if (isLoading) {
    return (
      <Box>
        <Box sx={{ mb: 3 }}>
          <Skeleton variant="rectangular" width={200} height={40} sx={{ borderRadius: 2, mb: 2 }} />
          <TableSkeleton rows={10} columns={7} />
        </Box>
      </Box>
    )
  }

  return (
    <Box>
      <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', mb: 3 }}>
        <Typography variant="h4">
          Услуги
        </Typography>
        <Button variant="contained" startIcon={<AddIcon />} onClick={handleCreate}>
          Добавить услугу
        </Button>
      </Box>

      {categories && categories.length > 0 && (
        <Box sx={{ mb: 2 }}>
          <FormControl size="small" sx={{ minWidth: 200 }}>
            <InputLabel>Категория</InputLabel>
            <Select
              value={categoryFilter}
              label="Категория"
              onChange={(e) => setCategoryFilter(e.target.value)}
            >
              <MenuItem value="">Все категории</MenuItem>
              {categories?.map((cat) => (
                <MenuItem key={cat.value} value={cat.value.toString()}>
                  {cat.displayName}
                </MenuItem>
              ))}
            </Select>
          </FormControl>
        </Box>
      )}

      {filteredServices && filteredServices.length > 0 ? (
        <TableContainer component={Paper}>
          <Table>
            <TableHead>
              <TableRow>
                <TableCell>Код</TableCell>
                <TableCell>Название</TableCell>
                <TableCell>Категория</TableCell>
                <TableCell>Тип услуги</TableCell>
                <TableCell>Платно</TableCell>
                <TableCell>Длительность (мин)</TableCell>
                <TableCell>Квалификация</TableCell>
                <TableCell>Цена</TableCell>
                <TableCell>Статус</TableCell>
                <TableCell>Действия</TableCell>
              </TableRow>
            </TableHead>
            <TableBody>
              {filteredServices.map((service) => (
                <TableRow key={service.id} hover>
                  <TableCell>
                    {service.code ? (
                      <Chip label={service.code} size="small" variant="outlined" />
                    ) : (
                      '-'
                    )}
                  </TableCell>
                  <TableCell>
                    <Box sx={{ display: 'flex', alignItems: 'center', gap: 1 }}>
                      {service.color && (
                        <Box
                          sx={{
                            width: 16,
                            height: 16,
                            borderRadius: '50%',
                            backgroundColor: service.color,
                            border: '1px solid #ccc',
                          }}
                        />
                      )}
                      <MedicalServicesIcon color="action" />
                      {service.name}
                    </Box>
                  </TableCell>
                  <TableCell>
                    <Chip
                      label={getCategoryDisplayName(service.category)}
                      size="small"
                      color="primary"
                      variant="outlined"
                    />
                  </TableCell>
                  <TableCell>
                    <Chip
                      label={service.serviceType === 'Social' || service.serviceTypeValue === 2 ? 'Социальная' : 'Медицинская'}
                      size="small"
                      color={service.serviceType === 'Social' || service.serviceTypeValue === 2 ? 'secondary' : 'primary'}
                      variant="filled"
                    />
                  </TableCell>
                  <TableCell>
                    <Chip
                      label={service.isPaid ? 'Платно' : 'Бесплатно'}
                      size="small"
                      color={service.isPaid ? 'warning' : 'success'}
                      variant="outlined"
                    />
                  </TableCell>
                  <TableCell>{service.durationMinutes}</TableCell>
                  <TableCell>{service.requiredQualification || '-'}</TableCell>
                  <TableCell>
                    {service.price ? `${service.price.toLocaleString('ru-RU')} ₽` : '-'}
                  </TableCell>
                  <TableCell>
                    <Chip
                      label={service.isActive ? 'Активна' : 'Неактивна'}
                      color={service.isActive ? 'success' : 'default'}
                      size="small"
                    />
                  </TableCell>
                  <TableCell>
                    <Box sx={{ display: 'flex', gap: 1 }}>
                      <IconButton size="small" onClick={() => handleEdit(service)}>
                        <EditIcon fontSize="small" />
                      </IconButton>
                      <IconButton size="small" onClick={() => handleDelete(service.id)}>
                        <DeleteIcon fontSize="small" />
                      </IconButton>
                    </Box>
                  </TableCell>
                </TableRow>
              ))}
            </TableBody>
          </Table>
        </TableContainer>
      ) : (
        <Paper sx={{ mt: 2, overflow: 'hidden' }}>
          <EmptyState
            illustrationType="services"
            title={categoryFilter ? 'Услуги не найдены' : 'Нет услуг'}
            description={
              categoryFilter
                ? 'Попробуйте изменить параметры фильтрации'
                : 'Начните работу, добавив первую услугу в систему'
            }
            action={
              categoryFilter ? (
                <Button variant="outlined" onClick={() => setCategoryFilter('')}>
                  Сбросить фильтр
                </Button>
              ) : (
                <Button variant="contained" startIcon={<AddIcon />} onClick={handleCreate}>
                  Добавить услугу
                </Button>
              )
            }
            size="medium"
          />
        </Paper>
      )}

      <ServiceForm
        open={formOpen}
        onClose={() => {
          setFormOpen(false)
          setEditingService(null)
        }}
        onSave={handleSubmit}
        service={editingService}
      />
    </Box>
  )
}

interface ServiceFormProps {
  open: boolean
  onClose: () => void
  onSave: (data: CreateServiceDto) => Promise<void>
  service: ServiceDto | null
}

const ServiceForm = ({ open, onClose, onSave, service }: ServiceFormProps) => {
  const [formData, setFormData] = useState<CreateServiceDto>({
    code: '',
    name: '',
    category: ServiceCategory.Procedure,
    description: '',
    durationMinutes: 30,
    requiredQualification: '',
    price: undefined,
    color: undefined,
    serviceType: ServiceType.Medical,
    isPaid: false,
  })
  const [loading, setLoading] = useState(false)

  const { data: categories } = useQuery({
    queryKey: ['service-categories'],
    queryFn: () => servicesService.getCategories(),
  })

  useEffect(() => {
    if (service) {
      setFormData({
        code: service.code || '',
        name: service.name,
        category:
          service.categoryValue !== undefined
            ? (service.categoryValue as ServiceCategory)
            : ServiceCategory.Procedure,
        description: service.description || '',
        durationMinutes: service.durationMinutes,
        requiredQualification: service.requiredQualification || '',
        price: service.price,
        color: service.color,
        serviceType:
          service.serviceTypeValue !== undefined
            ? (service.serviceTypeValue as ServiceType)
            : ServiceType.Medical,
        isPaid: service.isPaid ?? false,
      })
    } else {
      setFormData({
        code: '',
        name: '',
        category: ServiceCategory.Procedure,
        description: '',
        durationMinutes: 30,
        requiredQualification: '',
        price: undefined,
        color: undefined,
        serviceType: ServiceType.Medical,
        isPaid: false,
      })
    }
  }, [service, open])

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault()
    setLoading(true)
    try {
      await onSave(formData)
    } finally {
      setLoading(false)
    }
  }

  return (
    <Dialog open={open} onClose={onClose} maxWidth="sm" fullWidth>
      <form onSubmit={handleSubmit}>
        <DialogTitle>{service ? 'Редактировать услугу' : 'Добавить услугу'}</DialogTitle>
        <DialogContent dividers>
          <Grid container spacing={2} sx={{ mt: 1 }}>
            <Grid item xs={12} sm={6}>
              <TextField
                fullWidth
                label="Код услуги"
                placeholder="Например: MASSAGE_CHILD"
                value={formData.code}
                onChange={(e) => setFormData((prev) => ({ ...prev, code: e.target.value.toUpperCase() }))}
                helperText="Автоматически сгенерируется, если не указан"
              />
            </Grid>
            <Grid item xs={12} sm={6}>
              <TextField
                fullWidth
                label="Цвет (HEX)"
                placeholder="#FF5733"
                value={formData.color || ''}
                onChange={(e) => setFormData((prev) => ({ ...prev, color: e.target.value }))}
                InputProps={{
                  startAdornment: formData.color ? (
                    <Box
                      sx={{
                        width: 24,
                        height: 24,
                        borderRadius: '50%',
                        backgroundColor: formData.color,
                        border: '1px solid #ccc',
                        mr: 1,
                      }}
                    />
                  ) : null,
                }}
              />
            </Grid>
            <Grid item xs={12}>
              <TextField
                fullWidth
                required
                label="Название услуги"
                value={formData.name}
                onChange={(e) => setFormData((prev) => ({ ...prev, name: e.target.value }))}
              />
            </Grid>
            <Grid item xs={12} sm={6}>
              <FormControl fullWidth required>
                <InputLabel>Категория</InputLabel>
                <Select
                  value={formData.category}
                  label="Категория"
                  onChange={(e) =>
                    setFormData((prev) => ({
                      ...prev,
                      category: e.target.value as ServiceCategory,
                    }))
                  }
                >
                  {categories?.map((cat) => (
                    <MenuItem key={cat.value} value={cat.value}>
                      {cat.displayName}
                    </MenuItem>
                  ))}
                </Select>
              </FormControl>
            </Grid>
            <Grid item xs={12} sm={6}>
              <FormControl fullWidth required>
                <InputLabel>Тип услуги</InputLabel>
                <Select
                  value={formData.serviceType || ServiceType.Medical}
                  label="Тип услуги"
                  onChange={(e) =>
                    setFormData((prev) => ({
                      ...prev,
                      serviceType: e.target.value as ServiceType,
                    }))
                  }
                >
                  <MenuItem value={ServiceType.Medical}>Медицинская услуга</MenuItem>
                  <MenuItem value={ServiceType.Social}>Социальная услуга</MenuItem>
                </Select>
              </FormControl>
            </Grid>
            <Grid item xs={12} sm={6}>
              <FormControlLabel
                control={
                  <Switch
                    checked={formData.isPaid || false}
                    onChange={(e) =>
                      setFormData((prev) => ({
                        ...prev,
                        isPaid: e.target.checked,
                      }))
                    }
                  />
                }
                label="Платная услуга"
              />
            </Grid>
            <Grid item xs={12} sm={6}>
              <TextField
                fullWidth
                required
                type="number"
                label="Длительность (мин)"
                value={formData.durationMinutes}
                onChange={(e) =>
                  setFormData((prev) => ({ ...prev, durationMinutes: parseInt(e.target.value) }))
                }
              />
            </Grid>
            <Grid item xs={12}>
              <TextField
                fullWidth
                label="Описание"
                multiline
                rows={3}
                value={formData.description}
                onChange={(e) => setFormData((prev) => ({ ...prev, description: e.target.value }))}
              />
            </Grid>
            <Grid item xs={12} sm={6}>
              <TextField
                fullWidth
                label="Требуемая квалификация"
                value={formData.requiredQualification}
                onChange={(e) =>
                  setFormData((prev) => ({ ...prev, requiredQualification: e.target.value }))
                }
              />
            </Grid>
            <Grid item xs={12} sm={6}>
              <TextField
                fullWidth
                type="number"
                label="Цена (₽)"
                value={formData.price ?? ''}
                onChange={(e) =>
                  setFormData((prev) => ({
                    ...prev,
                    price: e.target.value ? parseFloat(e.target.value) : undefined,
                  }))
                }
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

export default ServicesPage
