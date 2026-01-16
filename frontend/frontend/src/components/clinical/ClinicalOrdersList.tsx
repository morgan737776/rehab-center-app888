import { useState } from 'react'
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
  Chip,
  IconButton,
  Button,
  Alert,
  Stack,
  Tooltip,
  Dialog,
  DialogTitle,
  DialogContent,
  DialogActions,
  TextField,
  FormControl,
  InputLabel,
  Select,
  MenuItem,
  Grid,
  Autocomplete,
  CircularProgress,
  Tabs,
  Tab,
  Divider,
  Checkbox,
  FormControlLabel,
} from '@mui/material'
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query'
import { LoadingSpinner } from '@/components/common/LoadingSpinner'
import { clinicalOrdersService } from '@/services/clinical/clinicalOrders.service'
import { OrderType, OrderStatus, OrderPriority } from '@/types/clinical.types'
import type { ClinicalOrder, CreateClinicalOrderDto } from '@/types/clinical.types'
import { useAuthStore } from '@/stores/authStore'
import { servicesService } from '@/services/services.service'
import { api } from '@/services/api'
import { drugInteractionService } from '@/services/drugInteraction.service'
import { DrugInteractionWarningDialog } from './DrugInteractionWarningDialog'
import type { DrugInteractionCheckResult } from '@/types/drugInteraction.types'
import { offlineService } from '@/services/offline.service'
import AddIcon from '@mui/icons-material/Add'
import VisibilityIcon from '@mui/icons-material/Visibility'
import EditIcon from '@mui/icons-material/Edit'
import LocalPharmacyIcon from '@mui/icons-material/LocalPharmacy'
import CloseIcon from '@mui/icons-material/Close'
import PrintIcon from '@mui/icons-material/Print'
import CancelIcon from '@mui/icons-material/Cancel'
import { format, parseISO } from 'date-fns'
import { ru } from 'date-fns/locale'

interface ClinicalOrdersListProps {
  encounterId: string
  onSelectOrder?: (order: ClinicalOrder) => void
}

const ORDER_TYPE_LABELS: Record<OrderType, string> = {
  [OrderType.Medication]: 'Лекарство',
  [OrderType.Lab]: 'Лабораторное исследование',
  [OrderType.Procedure]: 'Процедура',
  [OrderType.Imaging]: 'Инструментальное исследование',
  [OrderType.Diet]: 'Диета',
  [OrderType.Regime]: 'Режим',
  [OrderType.Consultation]: 'Консультация',
}

const ORDER_STATUS_LABELS: Record<OrderStatus, string> = {
  [OrderStatus.Ordered]: 'Назначено',
  [OrderStatus.InProgress]: 'Выполняется',
  [OrderStatus.Completed]: 'Выполнено',
  [OrderStatus.Cancelled]: 'Отменено',
  [OrderStatus.Refused]: 'Отказано',
}

const ORDER_PRIORITY_LABELS: Record<OrderPriority, string> = {
  [OrderPriority.Stat]: 'Немедленно',
  [OrderPriority.Urgent]: 'Срочно',
  [OrderPriority.Routine]: 'Планово',
  [OrderPriority.PreOp]: 'Перед операцией',
}

const ORDER_STATUS_COLORS: Record<OrderStatus, 'default' | 'primary' | 'success' | 'error' | 'warning'> = {
  [OrderStatus.Ordered]: 'default',
  [OrderStatus.InProgress]: 'primary',
  [OrderStatus.Completed]: 'success',
  [OrderStatus.Cancelled]: 'error',
  [OrderStatus.Refused]: 'warning',
}

export const ClinicalOrdersList: React.FC<ClinicalOrdersListProps> = ({
  encounterId,
  onSelectOrder,
}) => {
  const [createDialogOpen, setCreateDialogOpen] = useState(false)
  const [viewDialogOpen, setViewDialogOpen] = useState(false)
  const [editDialogOpen, setEditDialogOpen] = useState(false)
  const [cancelDialogOpen, setCancelDialogOpen] = useState(false)
  const [selectedOrder, setSelectedOrder] = useState<ClinicalOrder | null>(null)
  const [cancelReason, setCancelReason] = useState('')
  const [interactionWarningOpen, setInteractionWarningOpen] = useState(false)
  const [detectedInteractions, setDetectedInteractions] = useState<DrugInteractionCheckResult[]>([])
  const [pendingCreateDto, setPendingCreateDto] = useState<CreateClinicalOrderDto | null>(null)
  const { user } = useAuthStore()
  const queryClient = useQueryClient()

  // Форма создания назначения
  const [formData, setFormData] = useState<CreateClinicalOrderDto>({
    encounterId,
    staffId: user?.staffId || '',
    type: OrderType.Medication,
    instructions: '',
    priority: OrderPriority.Routine,
    startDate: new Date().toISOString(),
    autoCreateExecutions: true,
  })

  // Дополнительные поля для лекарств
  const [medicationDetails, setMedicationDetails] = useState({
    dosage: '',
    frequency: '',
    route: '',
    duration: '',
    beforeMeal: false,
    afterMeal: false,
    withFood: false,
  })

  // Поиск drugs и services
  const [drugSearchQuery, setDrugSearchQuery] = useState('')
  const [serviceSearchQuery, setServiceSearchQuery] = useState('')

  const { data: orders, isLoading, error } = useQuery({
    queryKey: ['clinical-orders', encounterId],
    queryFn: () => clinicalOrdersService.getByEncounterId(encounterId),
  })

  // Получение списка услуг
  const { data: services = [] } = useQuery({
    queryKey: ['services'],
    queryFn: () => servicesService.getAll(),
  })

  // Поиск лекарств (через прямой API вызов)
  const { data: drugs = [], isLoading: searchingDrugs } = useQuery({
    queryKey: ['drugs-search', drugSearchQuery],
    queryFn: async () => {
      if (drugSearchQuery.length < 2) return []
      try {
        const response = await api.get<Array<{ id: string; name: string; tradeName?: string; internationalName?: string }>>('/drugs', {
          params: { search: drugSearchQuery, isActive: true }
        })
        return response.data
      } catch {
        return []
      }
    },
    enabled: drugSearchQuery.length >= 2,
  })

  const createMutation = useMutation({
    mutationFn: async (dto: CreateClinicalOrderDto) => {
      // Проверяем, есть ли подключение к интернету
      if (!offlineService.isOnline() && offlineService.isAvailable()) {
        // Если офлайн, добавляем операцию в очередь
        const operationId = await offlineService.enqueueOperation(
          'CREATE_CLINICAL_ORDER',
          { order: dto },
          'normal'
        )
        
        // Возвращаем локальный результат для оптимистичного обновления
        return {
          id: `offline-${operationId}`,
          ...dto,
          status: OrderStatus.Ordered,
          createdAt: new Date().toISOString(),
          encounterId: dto.encounterId,
          staffId: dto.staffId,
          completedExecutions: 0,
          totalExecutions: 0,
          pendingExecutions: 0,
        } as ClinicalOrder
      }
      
      // Если онлайн, выполняем запрос напрямую
      return clinicalOrdersService.create(dto)
    },
    onSuccess: (data) => {
      queryClient.invalidateQueries({ queryKey: ['clinical-orders', encounterId] })
      setCreateDialogOpen(false)
      
      // Показываем уведомление, если операция добавлена в очередь
      if (data.id.startsWith('offline-')) {
        console.log('[ClinicalOrdersList] Операция добавлена в очередь для синхронизации при восстановлении подключения')
      }
      
      // Сброс формы
      setFormData({
        encounterId,
        staffId: user?.staffId || '',
        type: OrderType.Medication,
        instructions: '',
        priority: OrderPriority.Routine,
        startDate: new Date().toISOString(),
        autoCreateExecutions: true,
      })
      setMedicationDetails({
        dosage: '',
        frequency: '',
        route: '',
        duration: '',
        beforeMeal: false,
        afterMeal: false,
        withFood: false,
      })
    },
  })

  const updateMutation = useMutation({
    mutationFn: async ({ id, dto }: { id: string; dto: any }) => {
      // Проверяем, есть ли подключение к интернету
      if (!offlineService.isOnline() && offlineService.isAvailable()) {
        // Если офлайн и это не временная запись, добавляем операцию в очередь
        if (!id.startsWith('offline-')) {
          const operationId = await offlineService.enqueueOperation(
            'UPDATE_CLINICAL_ORDER',
            { orderId: id, order: dto },
            'normal'
          )
          
          // Возвращаем локальный результат для оптимистичного обновления
          return {
            id,
            ...dto,
            updatedAt: new Date().toISOString(),
          } as ClinicalOrder
        }
        
        // Если это временная запись, просто возвращаем обновленные данные
        return { id, ...dto } as ClinicalOrder
      }
      
      // Если онлайн, выполняем запрос напрямую
      return clinicalOrdersService.update(id, dto)
    },
    onSuccess: (data) => {
      queryClient.invalidateQueries({ queryKey: ['clinical-orders', encounterId] })
      setEditDialogOpen(false)
      setSelectedOrder(null)
      
      // Показываем уведомление, если операция добавлена в очередь
      if (data.id && !data.id.startsWith('offline-') && !offlineService.isOnline()) {
        console.log('[ClinicalOrdersList] Операция обновления добавлена в очередь для синхронизации при восстановлении подключения')
      }
    },
  })

  const cancelMutation = useMutation({
    mutationFn: ({ id, reason }: { id: string; reason: string }) => 
      clinicalOrdersService.cancel(id, reason, user?.staffId || ''),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['clinical-orders', encounterId] })
      setCancelDialogOpen(false)
      setSelectedOrder(null)
      setCancelReason('')
    },
  })

  const handleView = async (order: ClinicalOrder) => {
    const fullOrder = await clinicalOrdersService.getById(order.id)
    setSelectedOrder(fullOrder)
    setViewDialogOpen(true)
  }

  const handleEdit = async (order: ClinicalOrder) => {
    if (order.status === OrderStatus.Completed || order.status === OrderStatus.Cancelled) {
      alert('Нельзя редактировать выполненное или отмененное назначение')
      return
    }
    const fullOrder = await clinicalOrdersService.getById(order.id)
    setSelectedOrder(fullOrder)
    setEditDialogOpen(true)
  }

  const handleCancel = (order: ClinicalOrder) => {
    setSelectedOrder(order)
    setCancelDialogOpen(true)
  }

  const handlePrint = () => {
    window.print()
  }

  const handleCreate = async () => {
    if (!user?.staffId) {
      alert('Необходимо быть авторизованным сотрудником')
      return
    }

    const dto: CreateClinicalOrderDto = {
      ...formData,
      staffId: user.staffId,
    }

    // Для лекарств добавляем детали
    if (formData.type === OrderType.Medication) {
      const medDetails = {
        dosage: medicationDetails.dosage,
        frequency: medicationDetails.frequency,
        route: medicationDetails.route,
        duration: medicationDetails.duration,
        beforeMeal: medicationDetails.beforeMeal,
        afterMeal: medicationDetails.afterMeal,
        withFood: medicationDetails.withFood,
      }
      dto.medicationDetails = JSON.stringify(medDetails)
      
      // Формируем инструкции
      let instructions = `${medicationDetails.dosage || ''}`
      if (medicationDetails.frequency) instructions += ` ${medicationDetails.frequency}`
      if (medicationDetails.route) instructions += ` ${medicationDetails.route}`
      if (medicationDetails.duration) instructions += `. Курс: ${medicationDetails.duration}`
      if (medicationDetails.beforeMeal) instructions += '. До еды'
      if (medicationDetails.afterMeal) instructions += '. После еды'
      if (medicationDetails.withFood) instructions += '. Во время еды'
      
      dto.instructions = instructions.trim() || formData.instructions

      // Проверяем взаимодействия лекарств, если указан drugId
      if (dto.drugId) {
        try {
          const interactions = await drugInteractionService.checkInteractionsForNewOrder(
            dto.drugId,
            encounterId,
            encounter?.patientId
          )

          // Если обнаружены взаимодействия, показываем предупреждение
          if (interactions && interactions.length > 0) {
            setDetectedInteractions(interactions)
            setPendingCreateDto(dto)
            setInteractionWarningOpen(true)
            return
          }
        } catch (error) {
          console.error('Ошибка при проверке взаимодействий:', error)
          // Продолжаем создание назначения даже при ошибке проверки
        }
      }
    }

    // Для лабораторных исследований добавляем код
    if (formData.type === OrderType.Lab && !dto.labTestCode) {
      alert('Необходимо указать код лабораторного исследования')
      return
    }

    // Для процедур проверяем serviceId
    if (formData.type === OrderType.Procedure && !dto.serviceId) {
      alert('Необходимо выбрать процедуру')
      return
    }

    if (!dto.instructions || dto.instructions.trim() === '') {
      alert('Необходимо указать инструкции назначения')
      return
    }

    createMutation.mutate(dto)
  }

  const handleConfirmInteractionWarning = () => {
    if (pendingCreateDto) {
      createMutation.mutate(pendingCreateDto)
      setPendingCreateDto(null)
      setInteractionWarningOpen(false)
      setDetectedInteractions([])
    }
  }

  const handleCancelInteractionWarning = () => {
    setPendingCreateDto(null)
    setInteractionWarningOpen(false)
    setDetectedInteractions([])
  }

  if (isLoading) return <LoadingSpinner />

  if (error) {
    return (
      <Alert severity="error">
        Ошибка при загрузке назначений: {error instanceof Error ? error.message : 'Неизвестная ошибка'}
      </Alert>
    )
  }

  const ordersList = orders || []

  return (
    <Box>
      <Stack direction="row" justifyContent="space-between" alignItems="center" sx={{ mb: 2 }}>
        <Typography variant="h6">Назначения</Typography>
        <Button variant="contained" startIcon={<AddIcon />} onClick={() => setCreateDialogOpen(true)}>
          Создать назначение
        </Button>
      </Stack>

      <TableContainer component={Paper}>
        <Table>
          <TableHead>
            <TableRow>
              <TableCell>Тип</TableCell>
              <TableCell>Назначение</TableCell>
              <TableCell>Приоритет</TableCell>
              <TableCell>Статус</TableCell>
              <TableCell>Выполнение</TableCell>
              <TableCell>Действия</TableCell>
            </TableRow>
          </TableHead>
          <TableBody>
            {ordersList.length === 0 ? (
              <TableRow>
                <TableCell colSpan={6} align="center">
                  <Typography variant="body2" color="text.secondary">
                    Назначения не найдены
                  </Typography>
                </TableCell>
              </TableRow>
            ) : (
              ordersList.map((order) => (
                <TableRow key={order.id} hover>
                  <TableCell>
                    <Stack direction="row" alignItems="center" spacing={1}>
                      {order.type === OrderType.Medication && (
                        <LocalPharmacyIcon fontSize="small" color="action" />
                      )}
                      <Typography variant="body2">
                        {ORDER_TYPE_LABELS[order.type] || order.type}
                      </Typography>
                    </Stack>
                  </TableCell>
                  <TableCell>
                    <Box>
                      <Typography variant="body2">
                        {order.drugName || order.serviceName || order.labTestName || order.instructions}
                      </Typography>
                      {order.instructions && (
                        <Typography variant="caption" color="text.secondary">
                          {order.instructions}
                        </Typography>
                      )}
                    </Box>
                  </TableCell>
                  <TableCell>
                    <Chip
                      label={ORDER_PRIORITY_LABELS[order.priority] || order.priority}
                      size="small"
                      color={order.priority === OrderPriority.Stat ? 'error' : 'default'}
                    />
                  </TableCell>
                  <TableCell>
                    <Chip
                      label={ORDER_STATUS_LABELS[order.status] || order.status}
                      color={ORDER_STATUS_COLORS[order.status]}
                      size="small"
                    />
                  </TableCell>
                  <TableCell>
                    <Typography variant="body2">
                      {order.completedExecutions} / {order.totalExecutions}
                    </Typography>
                    {order.pendingExecutions > 0 && (
                      <Typography variant="caption" color="primary">
                        Ожидает: {order.pendingExecutions}
                      </Typography>
                    )}
                  </TableCell>
                  <TableCell>
                    <Stack direction="row" spacing={1}>
                      <Tooltip title="Просмотр">
                        <IconButton
                          size="small"
                          onClick={() => handleView(order)}
                        >
                          <VisibilityIcon />
                        </IconButton>
                      </Tooltip>
                      {order.status !== OrderStatus.Completed && order.status !== OrderStatus.Cancelled && (
                        <>
                          <Tooltip title="Редактировать">
                            <IconButton
                              size="small"
                              onClick={() => handleEdit(order)}
                            >
                              <EditIcon />
                            </IconButton>
                          </Tooltip>
                          <Tooltip title="Отменить">
                            <IconButton
                              size="small"
                              onClick={() => handleCancel(order)}
                              color="error"
                            >
                              <CancelIcon />
                            </IconButton>
                          </Tooltip>
                        </>
                      )}
                      <Tooltip title="Печать">
                        <IconButton
                          size="small"
                          onClick={handlePrint}
                        >
                          <PrintIcon />
                        </IconButton>
                      </Tooltip>
                    </Stack>
                  </TableCell>
                </TableRow>
              ))
            )}
          </TableBody>
        </Table>
      </TableContainer>

      {/* Диалог создания назначения */}
      <Dialog 
        open={createDialogOpen} 
        onClose={() => setCreateDialogOpen(false)} 
        maxWidth="md" 
        fullWidth
        PaperProps={{
          sx: { maxHeight: '90vh' }
        }}
      >
        <DialogTitle>
          <Stack direction="row" justifyContent="space-between" alignItems="center">
            <Typography variant="h6">Создать клиническое назначение</Typography>
            <IconButton onClick={() => setCreateDialogOpen(false)} size="small">
              <CloseIcon />
            </IconButton>
          </Stack>
        </DialogTitle>
        <DialogContent dividers>
          <Stack spacing={3} sx={{ mt: 1 }}>
            {/* Основная информация */}
            <Box>
              <Typography variant="subtitle1" gutterBottom fontWeight="bold">
                Основная информация (Согласно Приказу Минздрава РФ №1030н)
              </Typography>
              <Grid container spacing={2}>
                <Grid item xs={12} md={6}>
                  <FormControl fullWidth required>
                    <InputLabel>Тип назначения</InputLabel>
                    <Select
                      value={formData.type}
                      label="Тип назначения"
                      onChange={(e) => {
                        setFormData(prev => ({ ...prev, type: e.target.value as OrderType }))
                        // Сброс связанных полей при смене типа
                        if (e.target.value !== OrderType.Medication) {
                          setMedicationDetails({
                            dosage: '',
                            frequency: '',
                            route: '',
                            duration: '',
                            beforeMeal: false,
                            afterMeal: false,
                            withFood: false,
                          })
                        }
                      }}
                    >
                      {Object.entries(ORDER_TYPE_LABELS).map(([value, label]) => (
                        <MenuItem key={value} value={parseInt(value)}>
                          {label}
                        </MenuItem>
                      ))}
                    </Select>
                  </FormControl>
                </Grid>
                <Grid item xs={12} md={6}>
                  <FormControl fullWidth required>
                    <InputLabel>Приоритет</InputLabel>
                    <Select
                      value={formData.priority}
                      label="Приоритет"
                      onChange={(e) => setFormData(prev => ({ ...prev, priority: e.target.value as OrderPriority }))}
                    >
                      {Object.entries(ORDER_PRIORITY_LABELS).map(([value, label]) => (
                        <MenuItem key={value} value={parseInt(value)}>
                          {label}
                        </MenuItem>
                      ))}
                    </Select>
                  </FormControl>
                </Grid>
                <Grid item xs={12} md={6}>
                  <TextField
                    fullWidth
                    type="datetime-local"
                    label="Дата начала назначения"
                    value={formData.startDate ? formData.startDate.slice(0, 16) : ''}
                    onChange={(e) => setFormData(prev => ({ ...prev, startDate: e.target.value ? new Date(e.target.value).toISOString() : new Date().toISOString() }))}
                    InputLabelProps={{ shrink: true }}
                    required
                  />
                </Grid>
                <Grid item xs={12} md={6}>
                  <TextField
                    fullWidth
                    type="datetime-local"
                    label="Дата окончания назначения (опционально)"
                    value={formData.endDate ? formData.endDate.slice(0, 16) : ''}
                    onChange={(e) => setFormData(prev => ({ ...prev, endDate: e.target.value ? new Date(e.target.value).toISOString() : undefined }))}
                    InputLabelProps={{ shrink: true }}
                  />
                </Grid>
              </Grid>
            </Box>

            <Divider />

            {/* Назначение лекарства */}
            {formData.type === OrderType.Medication && (
              <Box>
                <Typography variant="subtitle1" gutterBottom fontWeight="bold">
                  Лекарственное назначение
                </Typography>
                <Stack spacing={2}>
                  <TextField
                    fullWidth
                    label="Название препарата"
                    value={drugSearchQuery}
                    onChange={(e) => setDrugSearchQuery(e.target.value)}
                    placeholder="Введите название препарата"
                    helperText="Введите торговое или международное название препарата"
                  />
                  {drugs.length > 0 && (
                    <Autocomplete
                      options={drugs}
                      getOptionLabel={(option) => option.name || (option as any).tradeName || ''}
                      loading={searchingDrugs}
                      onChange={(_, value) => {
                        if (value && (value as any).id) {
                          setFormData(prev => ({ ...prev, drugId: (value as any).id }))
                        }
                      }}
                      renderInput={(params) => (
                        <TextField
                          {...params}
                          label="Выберите препарат из справочника (опционально)"
                          InputProps={{
                            ...params.InputProps,
                            endAdornment: (
                              <>
                                {searchingDrugs ? <CircularProgress size={20} /> : null}
                                {params.InputProps.endAdornment}
                              </>
                            ),
                          }}
                        />
                      )}
                    />
                  )}
                  <Grid container spacing={2}>
                    <Grid item xs={12} md={6}>
                      <TextField
                        fullWidth
                        label="Дозировка"
                        value={medicationDetails.dosage}
                        onChange={(e) => setMedicationDetails(prev => ({ ...prev, dosage: e.target.value }))}
                        placeholder="Например: 500 мг"
                        required
                        helperText="Укажите дозировку препарата"
                      />
                    </Grid>
                    <Grid item xs={12} md={6}>
                      <TextField
                        fullWidth
                        label="Частота приема"
                        value={medicationDetails.frequency}
                        onChange={(e) => setMedicationDetails(prev => ({ ...prev, frequency: e.target.value }))}
                        placeholder="Например: 2 раза в день"
                        required
                        helperText="Частота и способ приема"
                      />
                    </Grid>
                    <Grid item xs={12} md={6}>
                      <TextField
                        fullWidth
                        label="Путь введения"
                        value={medicationDetails.route}
                        onChange={(e) => setMedicationDetails(prev => ({ ...prev, route: e.target.value }))}
                        placeholder="Например: per os, в/м, в/в"
                        helperText="Способ введения препарата"
                      />
                    </Grid>
                    <Grid item xs={12} md={6}>
                      <TextField
                        fullWidth
                        label="Курс лечения"
                        value={medicationDetails.duration}
                        onChange={(e) => setMedicationDetails(prev => ({ ...prev, duration: e.target.value }))}
                        placeholder="Например: 7 дней, 2 недели"
                        helperText="Продолжительность курса лечения"
                      />
                    </Grid>
                    <Grid item xs={12}>
                      <Stack direction="row" spacing={2}>
                        <FormControlLabel
                          control={
                            <Checkbox
                              checked={medicationDetails.beforeMeal}
                              onChange={(e) => setMedicationDetails(prev => ({ ...prev, beforeMeal: e.target.checked }))}
                            />
                          }
                          label="До еды"
                        />
                        <FormControlLabel
                          control={
                            <Checkbox
                              checked={medicationDetails.afterMeal}
                              onChange={(e) => setMedicationDetails(prev => ({ ...prev, afterMeal: e.target.checked }))}
                            />
                          }
                          label="После еды"
                        />
                        <FormControlLabel
                          control={
                            <Checkbox
                              checked={medicationDetails.withFood}
                              onChange={(e) => setMedicationDetails(prev => ({ ...prev, withFood: e.target.checked }))}
                            />
                          }
                          label="Во время еды"
                        />
                      </Stack>
                    </Grid>
                  </Grid>
                </Stack>
              </Box>
            )}

            {/* Назначение процедуры */}
            {formData.type === OrderType.Procedure && (
              <Box>
                <Typography variant="subtitle1" gutterBottom fontWeight="bold">
                  Назначение процедуры
                </Typography>
                <Autocomplete
                  options={services}
                  getOptionLabel={(option) => option.name || ''}
                  onChange={(_, value) => {
                    if (value) {
                      setFormData(prev => ({ ...prev, serviceId: value.id }))
                    }
                  }}
                  renderInput={(params) => (
                    <TextField
                      {...params}
                      label="Выберите процедуру"
                      placeholder="Введите название процедуры"
                      required
                    />
                  )}
                />
              </Box>
            )}

            {/* Назначение лабораторного исследования */}
            {formData.type === OrderType.Lab && (
              <Box>
                <Typography variant="subtitle1" gutterBottom fontWeight="bold">
                  Назначение лабораторного исследования
                </Typography>
                <Grid container spacing={2}>
                  <Grid item xs={12} md={6}>
                    <TextField
                      fullWidth
                      label="Код исследования"
                      value={formData.labTestCode || ''}
                      onChange={(e) => setFormData(prev => ({ ...prev, labTestCode: e.target.value }))}
                      placeholder="Например: ОАК, БХ, ИФА"
                      required
                      helperText="Код лабораторного исследования"
                    />
                  </Grid>
                  <Grid item xs={12} md={6}>
                    <TextField
                      fullWidth
                      label="Название исследования"
                      value={formData.labTestName || ''}
                      onChange={(e) => setFormData(prev => ({ ...prev, labTestName: e.target.value }))}
                      placeholder="Например: Общий анализ крови"
                      required
                      helperText="Полное название исследования"
                    />
                  </Grid>
                </Grid>
              </Box>
            )}

            {/* Назначение инструментального исследования */}
            {formData.type === OrderType.Imaging && (
              <Box>
                <Typography variant="subtitle1" gutterBottom fontWeight="bold">
                  Назначение инструментального исследования
                </Typography>
                <TextField
                  fullWidth
                  label="Название исследования"
                  value={formData.labTestName || ''}
                  onChange={(e) => setFormData(prev => ({ ...prev, labTestName: e.target.value }))}
                  placeholder="Например: УЗИ брюшной полости, ЭКГ"
                  required
                  helperText="Укажите вид инструментального исследования"
                />
              </Box>
            )}

            <Divider />

            {/* Инструкции */}
            <Box>
              <Typography variant="subtitle1" gutterBottom fontWeight="bold">
                Инструкции назначения
              </Typography>
              <TextField
                fullWidth
                multiline
                rows={4}
                label="Подробные инструкции назначения"
                value={formData.instructions}
                onChange={(e) => setFormData(prev => ({ ...prev, instructions: e.target.value }))}
                required
                helperText="Для лекарств заполняется автоматически на основе введенных данных. Дополнительные указания можно добавить здесь."
              />
            </Box>

            <Divider />

            {/* Автоматическое создание выполнений */}
            <Box>
              <Typography variant="subtitle1" gutterBottom fontWeight="bold">
                Параметры выполнения (для медсестер)
              </Typography>
              <FormControlLabel
                control={
                  <Checkbox
                    checked={formData.autoCreateExecutions ?? true}
                    onChange={(e) => setFormData(prev => ({ ...prev, autoCreateExecutions: e.target.checked }))}
                  />
                }
                label="Автоматически создавать выполнение назначения для медсестер"
              />
              {formData.autoCreateExecutions && (
                <Grid container spacing={2} sx={{ mt: 1 }}>
                  <Grid item xs={12} md={6}>
                    <TextField
                      fullWidth
                      type="datetime-local"
                      label="Дата первого выполнения"
                      value={formData.firstExecutionDate ? formData.firstExecutionDate.slice(0, 16) : ''}
                      onChange={(e) => setFormData(prev => ({ ...prev, firstExecutionDate: e.target.value ? new Date(e.target.value).toISOString() : undefined }))}
                      InputLabelProps={{ shrink: true }}
                    />
                  </Grid>
                  <Grid item xs={12} md={6}>
                    <TextField
                      fullWidth
                      type="number"
                      label="Частота (дней)"
                      value={formData.frequencyDays || ''}
                      onChange={(e) => setFormData(prev => ({ ...prev, frequencyDays: e.target.value ? parseInt(e.target.value) : undefined }))}
                      helperText="Периодичность выполнения назначения (в днях)"
                    />
                  </Grid>
                  <Grid item xs={12}>
                    <TextField
                      fullWidth
                      label="Шаблон частоты"
                      value={formData.frequencyPattern || ''}
                      onChange={(e) => setFormData(prev => ({ ...prev, frequencyPattern: e.target.value }))}
                      placeholder="Например: daily, twice_daily, every_8_hours"
                      helperText="Шаблон частоты выполнения (для лекарств: daily, twice_daily, every_8_hours и т.д.)"
                    />
                  </Grid>
                </Grid>
              )}
            </Box>
          </Stack>
        </DialogContent>
        <DialogActions sx={{ px: 3, pb: 2 }}>
          <Button onClick={() => setCreateDialogOpen(false)}>Отмена</Button>
          <Button
            variant="contained"
            onClick={handleCreate}
            disabled={createMutation.isPending || !formData.instructions || !user?.staffId}
            startIcon={createMutation.isPending ? <CircularProgress size={16} /> : <AddIcon />}
          >
            {createMutation.isPending ? 'Создание...' : 'Создать назначение'}
          </Button>
        </DialogActions>
      </Dialog>

      {/* Диалог просмотра назначения */}
      <Dialog
        open={viewDialogOpen}
        onClose={() => {
          setViewDialogOpen(false)
          setSelectedOrder(null)
        }}
        maxWidth="md"
        fullWidth
      >
        <DialogTitle>
          <Stack direction="row" justifyContent="space-between" alignItems="center">
            <Typography variant="h6">Просмотр назначения</Typography>
            <Stack direction="row" spacing={1}>
              <Button
                variant="outlined"
                size="small"
                startIcon={<PrintIcon />}
                onClick={handlePrint}
              >
                Печать
              </Button>
              <IconButton
                size="small"
                onClick={() => {
                  setViewDialogOpen(false)
                  setSelectedOrder(null)
                }}
              >
                <CloseIcon />
              </IconButton>
            </Stack>
          </Stack>
        </DialogTitle>
        <DialogContent dividers>
          {selectedOrder && (
            <Stack spacing={2}>
              <Box>
                <Typography variant="subtitle2" color="text.secondary">Тип назначения</Typography>
                <Typography variant="body1">{ORDER_TYPE_LABELS[selectedOrder.type]}</Typography>
              </Box>
              <Box>
                <Typography variant="subtitle2" color="text.secondary">Назначение</Typography>
                <Typography variant="body1">{selectedOrder.instructions}</Typography>
              </Box>
              {selectedOrder.drugName && (
                <Box>
                  <Typography variant="subtitle2" color="text.secondary">Препарат</Typography>
                  <Typography variant="body1">{selectedOrder.drugName}</Typography>
                </Box>
              )}
              {selectedOrder.serviceName && (
                <Box>
                  <Typography variant="subtitle2" color="text.secondary">Процедура</Typography>
                  <Typography variant="body1">{selectedOrder.serviceName}</Typography>
                </Box>
              )}
              <Box>
                <Typography variant="subtitle2" color="text.secondary">Приоритет</Typography>
                <Chip
                  label={ORDER_PRIORITY_LABELS[selectedOrder.priority]}
                  size="small"
                  color={selectedOrder.priority === OrderPriority.Stat ? 'error' : 'default'}
                />
              </Box>
              <Box>
                <Typography variant="subtitle2" color="text.secondary">Статус</Typography>
                <Chip
                  label={ORDER_STATUS_LABELS[selectedOrder.status]}
                  color={ORDER_STATUS_COLORS[selectedOrder.status]}
                  size="small"
                />
              </Box>
              <Box>
                <Typography variant="subtitle2" color="text.secondary">Выполнение</Typography>
                <Typography variant="body1">
                  {selectedOrder.completedExecutions} / {selectedOrder.totalExecutions}
                </Typography>
              </Box>
              {selectedOrder.startDate && (
                <Box>
                  <Typography variant="subtitle2" color="text.secondary">Дата начала</Typography>
                  <Typography variant="body1">
                    {format(parseISO(selectedOrder.startDate), 'dd.MM.yyyy HH:mm', { locale: ru })}
                  </Typography>
                </Box>
              )}
            </Stack>
          )}
        </DialogContent>
        <DialogActions>
          <Button onClick={() => {
            setViewDialogOpen(false)
            setSelectedOrder(null)
          }}>
            Закрыть
          </Button>
        </DialogActions>
      </Dialog>

      {/* Диалог редактирования назначения */}
      <Dialog
        open={editDialogOpen}
        onClose={() => {
          setEditDialogOpen(false)
          setSelectedOrder(null)
        }}
        maxWidth="md"
        fullWidth
      >
        <DialogTitle>
          <Stack direction="row" justifyContent="space-between" alignItems="center">
            <Typography variant="h6">Редактирование назначения</Typography>
            <IconButton
              size="small"
              onClick={() => {
                setEditDialogOpen(false)
                setSelectedOrder(null)
              }}
            >
              <CloseIcon />
            </IconButton>
          </Stack>
        </DialogTitle>
        <DialogContent dividers>
          {selectedOrder && (
            <Stack spacing={2}>
              <TextField
                fullWidth
                label="Инструкции назначения"
                multiline
                rows={4}
                value={selectedOrder.instructions}
                onChange={(e) => setSelectedOrder(prev => prev ? { ...prev, instructions: e.target.value } : null)}
              />
            </Stack>
          )}
        </DialogContent>
        <DialogActions>
          <Button onClick={() => {
            setEditDialogOpen(false)
            setSelectedOrder(null)
          }}>
            Отмена
          </Button>
          <Button
            variant="contained"
            onClick={() => {
              if (selectedOrder) {
                updateMutation.mutate({
                  id: selectedOrder.id,
                  dto: {
                    instructions: selectedOrder.instructions,
                  }
                })
              }
            }}
            disabled={updateMutation.isPending}
          >
            Сохранить
          </Button>
        </DialogActions>
      </Dialog>

      {/* Диалог отмены назначения */}
      <Dialog
        open={cancelDialogOpen}
        onClose={() => {
          setCancelDialogOpen(false)
          setSelectedOrder(null)
          setCancelReason('')
        }}
        maxWidth="sm"
        fullWidth
      >
        <DialogTitle>Отменить назначение</DialogTitle>
        <DialogContent>
          <TextField
            fullWidth
            multiline
            rows={3}
            label="Причина отмены"
            value={cancelReason}
            onChange={(e) => setCancelReason(e.target.value)}
            required
            sx={{ mt: 2 }}
          />
        </DialogContent>
        <DialogActions>
          <Button onClick={() => {
            setCancelDialogOpen(false)
            setSelectedOrder(null)
            setCancelReason('')
          }}>
            Отмена
          </Button>
          <Button
            variant="contained"
            color="error"
            onClick={() => {
              if (selectedOrder && cancelReason) {
                cancelMutation.mutate({
                  id: selectedOrder.id,
                  reason: cancelReason
                })
              }
            }}
            disabled={cancelMutation.isPending || !cancelReason}
          >
            Отменить назначение
          </Button>
        </DialogActions>
      </Dialog>

      {/* Диалог предупреждения о лекарственных взаимодействиях */}
      <DrugInteractionWarningDialog
        open={interactionWarningOpen}
        interactions={detectedInteractions}
        onClose={handleCancelInteractionWarning}
        onConfirm={handleConfirmInteractionWarning}
        onCancel={handleCancelInteractionWarning}
      />
    </Box>
  )
}

