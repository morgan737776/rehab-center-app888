import { useState, useMemo, useEffect, useCallback } from 'react'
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
  Button,
  IconButton,
  TextField,
  InputAdornment,
  Chip,
  Dialog,
  DialogTitle,
  DialogContent,
  DialogActions,
  FormControl,
  InputLabel,
  Select,
  MenuItem,
  Pagination,
  Stack,
  Grid,
  Card,
  CardContent,
  Tooltip,
  Alert,
  Autocomplete,
  Divider,
  Tabs,
  Tab,
} from '@mui/material'
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query'
import { LoadingSpinner } from '@/components/common/LoadingSpinner'
import {
  socialMonitoringService,
  CallRecord,
  CallRecordStatus,
  CreateCallRecordDto,
  UpdateCallRecordDto,
} from '@/services/socialMonitoring.service'
import { patientsService, PatientDto } from '@/services/patients.service'
import AddIcon from '@mui/icons-material/Add'
import EditIcon from '@mui/icons-material/Edit'
import DeleteIcon from '@mui/icons-material/Delete'
import SearchIcon from '@mui/icons-material/Search'
import PhoneIcon from '@mui/icons-material/Phone'
import DownloadIcon from '@mui/icons-material/Download'
import RefreshIcon from '@mui/icons-material/Refresh'
import BlockIcon from '@mui/icons-material/Block'
import CheckCircleIcon from '@mui/icons-material/CheckCircle'
import CancelIcon from '@mui/icons-material/Cancel'
import PersonIcon from '@mui/icons-material/Person'
import HistoryIcon from '@mui/icons-material/History'
import VisibilityIcon from '@mui/icons-material/Visibility'
import { format } from 'date-fns'
import { ru } from 'date-fns/locale'
import { DatePicker } from '@mui/x-date-pickers/DatePicker'
import { DateTimePicker } from '@mui/x-date-pickers/DateTimePicker'
import { LocalizationProvider } from '@mui/x-date-pickers/LocalizationProvider'
import { AdapterDateFns } from '@mui/x-date-pickers/AdapterDateFns'
import React from 'react'

const STATUS_COLORS: Record<CallRecordStatus, 'default' | 'primary' | 'success' | 'error' | 'warning'> = {
  [CallRecordStatus.New]: 'default',
  [CallRecordStatus.ScreeningAssigned]: 'primary',
  [CallRecordStatus.ScreeningPassed]: 'success',
  [CallRecordStatus.ScreeningRejected]: 'error',
  [CallRecordStatus.MedicalCommissionAssigned]: 'primary',
  [CallRecordStatus.MedicalCommissionPassed]: 'success',
  [CallRecordStatus.MedicalCommissionRejected]: 'error',
  [CallRecordStatus.Blacklisted]: 'error',
  [CallRecordStatus.Cancelled]: 'warning',
}

const STATUS_LABELS: Record<CallRecordStatus, string> = {
  [CallRecordStatus.New]: 'Новый',
  [CallRecordStatus.ScreeningAssigned]: 'Назначено ОК',
  [CallRecordStatus.ScreeningPassed]: 'Пройдено ОК',
  [CallRecordStatus.ScreeningRejected]: 'Отклонено ОК',
  [CallRecordStatus.MedicalCommissionAssigned]: 'Назначено ВК',
  [CallRecordStatus.MedicalCommissionPassed]: 'Прошёл ВК',
  [CallRecordStatus.MedicalCommissionRejected]: 'Отклонён ВК',
  [CallRecordStatus.Blacklisted]: 'В чёрном списке',
  [CallRecordStatus.Cancelled]: 'Отменено',
}

export const CallRecordsTab = () => {
  const queryClient = useQueryClient()
  const [page, setPage] = useState(1)
  const [pageSize] = useState(20)
  const [search, setSearch] = useState('')
  const [debouncedSearch, setDebouncedSearch] = useState('')
  const [statusFilter, setStatusFilter] = useState<CallRecordStatus | 'all'>('all')
  const [startDate, setStartDate] = useState<Date | null>(null)
  const [endDate, setEndDate] = useState<Date | null>(null)
  const [formOpen, setFormOpen] = useState(false)
  const [editingRecord, setEditingRecord] = useState<CallRecord | null>(null)
  const [deleteConfirmOpen, setDeleteConfirmOpen] = useState(false)
  const [recordToDelete, setRecordToDelete] = useState<CallRecord | null>(null)
  const [historyDialogOpen, setHistoryDialogOpen] = useState(false)
  const [selectedPatientId, setSelectedPatientId] = useState<string | null>(null)
  const [cardDialogOpen, setCardDialogOpen] = useState(false)
  const [selectedRecord, setSelectedRecord] = useState<CallRecord | null>(null)
  const [initialPatient, setInitialPatient] = useState<PatientDto | null>(null)
  const [initialCallRecord, setInitialCallRecord] = useState<CallRecord | null>(null)
  const [wasCardOpenBeforeCreate, setWasCardOpenBeforeCreate] = useState(false) // Флаг, что карточка была открыта до создания

  // Debounce поиска - задержка 500ms для возможности ввода слова целиком
  useEffect(() => {
    const timer = setTimeout(() => {
      setDebouncedSearch(search)
      setPage(1) // Сбрасываем страницу при новом поиске
    }, 500)

    return () => clearTimeout(timer)
  }, [search])

  // Обработчик для немедленного поиска при нажатии Enter
  const handleSearchSubmit = useCallback(() => {
    setDebouncedSearch(search)
    setPage(1)
  }, [search])

  const { data, isLoading, error, refetch } = useQuery({
    queryKey: ['call-records', page, pageSize, debouncedSearch, statusFilter, startDate, endDate],
    queryFn: () =>
      socialMonitoringService.getCallRecords({
        page,
        pageSize,
        search: debouncedSearch || undefined,
        status: statusFilter !== 'all' ? statusFilter : undefined,
        startDate: startDate || undefined,
        endDate: endDate || undefined,
      }),
    keepPreviousData: true,
  })

      const createMutation = useMutation({
      mutationFn: (dto: CreateCallRecordDto) => socialMonitoringService.createCallRecord(dto),
      onSuccess: (data) => {
        console.log('Звонок успешно создан:', data)
        console.log('PatientId созданного звонка:', data?.patientId)
        // Инвалидируем все связанные запросы для обновления истории
        queryClient.invalidateQueries({ queryKey: ['call-records'] })
        queryClient.invalidateQueries({ queryKey: ['call-records-history'] })
        queryClient.invalidateQueries({ queryKey: ['call-records-search'] })
        // Принудительно обновляем список звонков
        refetch()
        setFormOpen(false)
        
        // Если создан звонок из карточки, обновляем историю
        if (selectedRecord) {
          console.log('Обновление истории для selectedRecord:', selectedRecord.patientId)
          // Обновляем историю в зависимости от типа связи
          if (selectedRecord.patientId) {
            queryClient.invalidateQueries({ queryKey: ['call-records-history', selectedRecord.patientId] })
            // Если новый звонок тоже связан с тем же пациентом, обновляем его историю
            if (data?.patientId === selectedRecord.patientId) {
              queryClient.invalidateQueries({ queryKey: ['call-records-history', data.patientId] })
            }
            // Принудительно обновляем через refetch после небольшой задержки
            setTimeout(() => {
              queryClient.refetchQueries({ queryKey: ['call-records-history', selectedRecord.patientId] })
            }, 500)
          } else {
            // Используем оригинальный телефон/ФИО для поиска (без нормализации)
            const searchQuery = selectedRecord.phone || `${selectedRecord.lastName} ${selectedRecord.firstName}`.trim()
            if (searchQuery) {
              queryClient.invalidateQueries({ queryKey: ['call-records-search', searchQuery] })
              setTimeout(() => {
                queryClient.refetchQueries({ queryKey: ['call-records-search', searchQuery] })
              }, 500)
            }
          }
        }
        
        // Если создан звонок с patientId, обновляем историю для этого пациента
        if (data?.patientId) {
          console.log('Обновление истории для нового patientId:', data.patientId)
          queryClient.invalidateQueries({ queryKey: ['call-records-history', data.patientId] })
          setTimeout(() => {
            queryClient.refetchQueries({ queryKey: ['call-records-history', data.patientId] })
          }, 500)
        }
        
        // Если карточка была открыта до создания, переоткрываем её после небольшой задержки
        if (wasCardOpenBeforeCreate && selectedRecord) {
          setTimeout(() => {
            // Обновляем selectedRecord, чтобы получить актуальные данные
            refetch().then(() => {
              // Находим обновленную запись в списке
              setTimeout(() => {
                setCardDialogOpen(true)
                setWasCardOpenBeforeCreate(false)
              }, 300)
            })
          }, 800)
        } else {
          setWasCardOpenBeforeCreate(false)
        }
        
        setInitialPatient(null)
        setInitialCallRecord(null)
      },
      onError: (error: any) => {
        console.error('Ошибка создания записи звонка:', error)
        console.error('Response data:', error.response?.data)
        console.error('Response status:', error.response?.status)
        
        const errorMessage = error.response?.data?.message || 'Ошибка при создании записи звонка'
        const errors = error.response?.data?.errors
        const debugInfo = error.response?.data?.debug
        
        if (errors && Array.isArray(errors) && errors.length > 0) {
          console.error('Детали ошибок валидации:', errors)
          const errorDetails = errors.map((e: any) => `  • ${e.Field || 'Unknown'}: ${e.Error || e.errorMessage || 'Ошибка валидации'}`).join('\n')
          alert(`Ошибка валидации данных:\n\n${errorDetails}`)
        } else {
          let fullMessage = errorMessage
          if (debugInfo) {
            fullMessage += `\n\nОтладочная информация:\n  UserId: ${debugInfo.userId}\n  Всего Staff в БД: ${debugInfo.totalStaffCount}\n  Подсказка: ${debugInfo.suggestion || 'Проверьте настройки'}`
          }
          fullMessage += `\n\nСтатус: ${error.response?.status || 'Unknown'}`
          alert(fullMessage)
        }
      },
    })

  const updateMutation = useMutation({
    mutationFn: ({ id, dto }: { id: string; dto: UpdateCallRecordDto }) =>
      socialMonitoringService.updateCallRecord(id, dto),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['call-records'] })
      setFormOpen(false)
      setEditingRecord(null)
    },
  })

  const deleteMutation = useMutation({
    mutationFn: (id: string) => socialMonitoringService.deleteCallRecord(id),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['call-records'] })
      setDeleteConfirmOpen(false)
      setRecordToDelete(null)
    },
  })

  const handleCreate = () => {
    setEditingRecord(null)
    setFormOpen(true)
  }

  const handleEdit = (record: CallRecord) => {
    setEditingRecord(record)
    setFormOpen(true)
  }

  const handleDelete = (record: CallRecord) => {
    setRecordToDelete(record)
    setDeleteConfirmOpen(true)
  }

  const handleSubmit = (formData: CreateCallRecordDto | UpdateCallRecordDto) => {
    if (editingRecord) {
      updateMutation.mutate({ id: editingRecord.id, dto: formData as UpdateCallRecordDto })
    } else {
      createMutation.mutate(formData as CreateCallRecordDto)
    }
  }

  const handleExport = async (format: 'excel' | 'pdf') => {
    try {
      const blob = await socialMonitoringService.exportCallRecords({
        format,
        startDate: startDate || undefined,
        endDate: endDate || undefined,
        status: statusFilter !== 'all' ? statusFilter : undefined,
      })
      const url = window.URL.createObjectURL(blob)
      const link = document.createElement('a')
      link.href = url
      link.download = `call-records-${format === 'pdf' ? 'pdf' : 'xlsx'}`
      document.body.appendChild(link)
      link.click()
      document.body.removeChild(link)
      window.URL.revokeObjectURL(url)
    } catch (error) {
      console.error('Ошибка экспорта:', error)
    }
  }

  if (isLoading) return <LoadingSpinner />

  if (error) {
    return (
      <Alert severity="error">
        Ошибка при загрузке данных: {error instanceof Error ? error.message : 'Неизвестная ошибка'}
      </Alert>
    )
  }

  const callRecords = data?.data || []
  const totalPages = data?.totalPages || 1

  return (
    <Box>
      {/* Статистика */}
      <Grid container spacing={2} sx={{ mb: 3 }}>
        <Grid item xs={12} sm={6} md={3}>
          <Card>
            <CardContent>
              <Typography variant="body2" color="text.secondary">
                Всего звонков
              </Typography>
              <Typography variant="h4">{data?.totalCount || 0}</Typography>
            </CardContent>
          </Card>
        </Grid>
        <Grid item xs={12} sm={6} md={3}>
          <Card>
            <CardContent>
              <Typography variant="body2" color="text.secondary">
                Новые
              </Typography>
              <Typography variant="h4">
                {callRecords.filter((r) => r.status === CallRecordStatus.New).length}
              </Typography>
            </CardContent>
          </Card>
        </Grid>
        <Grid item xs={12} sm={6} md={3}>
          <Card>
            <CardContent>
              <Typography variant="body2" color="text.secondary">
                Назначено ОК
              </Typography>
              <Typography variant="h4">
                {callRecords.filter((r) => r.status === CallRecordStatus.ScreeningAssigned).length}
              </Typography>
            </CardContent>
          </Card>
        </Grid>
        <Grid item xs={12} sm={6} md={3}>
          <Card>
            <CardContent>
              <Typography variant="body2" color="text.secondary">
                Прошли ВК
              </Typography>
              <Typography variant="h4">
                {callRecords.filter((r) => r.status === CallRecordStatus.MedicalCommissionPassed).length}
              </Typography>
            </CardContent>
          </Card>
        </Grid>
      </Grid>

      {/* Фильтры и действия */}
      <Paper sx={{ p: 2, mb: 2 }}>
        <Stack direction="row" spacing={2} alignItems="center" flexWrap="wrap">
          <TextField
            size="small"
            placeholder="Поиск по ФИО, номеру звонка, телефону..."
            value={search}
            onChange={(e) => setSearch(e.target.value)}
            onKeyDown={(e) => {
              // При нажатии Enter сразу выполняем поиск
              if (e.key === 'Enter') {
                e.preventDefault()
                handleSearchSubmit()
              }
            }}
            InputProps={{
              startAdornment: (
                <InputAdornment position="start">
                  <SearchIcon />
                </InputAdornment>
              ),
            }}
            sx={{ minWidth: 300 }}
          />

          <FormControl size="small" sx={{ minWidth: 200 }}>
            <InputLabel>Статус</InputLabel>
            <Select
              value={statusFilter}
              label="Статус"
              onChange={(e) => setStatusFilter(e.target.value as CallRecordStatus | 'all')}
            >
              <MenuItem value="all">Все</MenuItem>
              {Object.entries(STATUS_LABELS).map(([key, label]) => (
                <MenuItem key={key} value={Number(key)}>
                  {label}
                </MenuItem>
              ))}
            </Select>
          </FormControl>

          <LocalizationProvider dateAdapter={AdapterDateFns} adapterLocale={ru}>
            <DatePicker
              label="С"
              value={startDate}
              onChange={setStartDate}
              slotProps={{ textField: { size: 'small', sx: { minWidth: 150 } } }}
            />
            <DatePicker
              label="По"
              value={endDate}
              onChange={setEndDate}
              slotProps={{ textField: { size: 'small', sx: { minWidth: 150 } } }}
            />
          </LocalizationProvider>

          <Box sx={{ flexGrow: 1 }} />

          <Button
            variant="outlined"
            startIcon={<RefreshIcon />}
            onClick={() => refetch()}
          >
            Обновить
          </Button>
          <Button
            variant="outlined"
            startIcon={<DownloadIcon />}
            onClick={() => handleExport('excel')}
          >
            Excel
          </Button>
          <Button
            variant="contained"
            startIcon={<AddIcon />}
            onClick={handleCreate}
          >
            Новый звонок
          </Button>
        </Stack>
      </Paper>

      {/* Таблица */}
      <TableContainer component={Paper}>
        <Table>
          <TableHead>
            <TableRow>
              <TableCell>№ звонка</TableCell>
              <TableCell>ФИО</TableCell>
              <TableCell>Телефон</TableCell>
              <TableCell>Адрес</TableCell>
              <TableCell>Пациент</TableCell>
              <TableCell>Оператор</TableCell>
              <TableCell>Статус</TableCell>
              <TableCell>Дата звонка</TableCell>
              <TableCell>Действия</TableCell>
            </TableRow>
          </TableHead>
          <TableBody>
            {callRecords.length === 0 ? (
              <TableRow>
                <TableCell colSpan={9} align="center">
                  <Typography variant="body2" color="text.secondary" sx={{ py: 3 }}>
                    Записи звонков не найдены
                  </Typography>
                </TableCell>
              </TableRow>
            ) : (
              callRecords.map((record) => (
                <TableRow key={record.id} hover>
                  <TableCell>
                    <Typography variant="body2" fontWeight="medium">
                      {record.callNumber}
                    </Typography>
                  </TableCell>
                  <TableCell>
                    {[record.lastName, record.firstName, record.middleName].filter(Boolean).join(' ')}
                  </TableCell>
                  <TableCell>{record.phone || '-'}</TableCell>
                  <TableCell>{record.address || '-'}</TableCell>
                  <TableCell>
                    {record.patient ? (
                      <Box sx={{ display: 'flex', alignItems: 'center', gap: 1 }}>
                        <PersonIcon fontSize="small" color="primary" />
                        <Typography variant="body2">
                          {record.patient.fullName || `${record.patient.firstName} ${record.patient.lastName}`}
                        </Typography>
                      </Box>
                    ) : (
                      '-'
                    )}
                  </TableCell>
                  <TableCell>
                    {record.operator
                      ? `${record.operator.firstName} ${record.operator.lastName}`
                      : '-'}
                  </TableCell>
                  <TableCell>
                    <Chip
                      label={STATUS_LABELS[record.status]}
                      color={STATUS_COLORS[record.status]}
                      size="small"
                    />
                  </TableCell>
                  <TableCell>
                    {format(new Date(record.callDateTime), 'dd.MM.yyyy HH:mm', { locale: ru })}
                  </TableCell>
                  <TableCell>
                    <Stack direction="row" spacing={1}>
                      <Tooltip title="Просмотр карточки звонка">
                        <IconButton
                          size="small"
                          color="info"
                          onClick={() => {
                            setSelectedRecord(record)
                            setCardDialogOpen(true)
                          }}
                        >
                          <VisibilityIcon fontSize="small" />
                        </IconButton>
                      </Tooltip>
                      {record.patientId && (
                        <Tooltip title="История звонков пациента">
                          <IconButton
                            size="small"
                            color="primary"
                            onClick={() => {
                              setSelectedPatientId(record.patientId!)
                              setHistoryDialogOpen(true)
                            }}
                          >
                            <HistoryIcon fontSize="small" />
                          </IconButton>
                        </Tooltip>
                      )}
                      <Tooltip title="Редактировать">
                        <IconButton size="small" onClick={() => handleEdit(record)}>
                          <EditIcon fontSize="small" />
                        </IconButton>
                      </Tooltip>
                      <Tooltip title="Удалить">
                        <IconButton size="small" color="error" onClick={() => handleDelete(record)}>
                          <DeleteIcon fontSize="small" />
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

      {/* Диалог истории звонков */}
      <CallHistoryDialog
        open={historyDialogOpen}
        onClose={() => {
          setHistoryDialogOpen(false)
          setSelectedPatientId(null)
        }}
        patientId={selectedPatientId}
      />

      {/* Карточка звонка */}
      <CallRecordCardDialog
        open={cardDialogOpen}
        onClose={() => {
          setCardDialogOpen(false)
          setSelectedRecord(null)
        }}
        record={selectedRecord}
        onAddNewCall={() => {
          if (selectedRecord) {
            // Запоминаем, что карточка была открыта
            setWasCardOpenBeforeCreate(true)
            setCardDialogOpen(false)
            // Предзаполняем данные из текущего звонка
            if (selectedRecord.patientId && selectedRecord.patient) {
              // Если есть привязанный пациент - используем его данные
              setInitialPatient({
                id: selectedRecord.patientId,
                firstName: selectedRecord.patient.firstName || '',
                lastName: selectedRecord.patient.lastName || '',
                middleName: selectedRecord.patient.middleName,
                fullName: selectedRecord.patient.fullName || `${selectedRecord.patient.lastName} ${selectedRecord.patient.firstName}`,
                dateOfBirth: '',
                age: 0,
                gender: 0,
              } as PatientDto)
            } else {
              // Если нет привязанного пациента - предзаполняем данными из звонка
              setInitialPatient(null)
              setInitialCallRecord(selectedRecord) // Передаем данные звонка для предзаполнения
            }
            // Открываем форму создания
            setFormOpen(true)
            setEditingRecord(null)
          }
        }}
        onEdit={() => {
          if (selectedRecord) {
            setCardDialogOpen(false)
            handleEdit(selectedRecord)
          }
        }}
      />

      {/* Пагинация */}
      {totalPages > 1 && (
        <Box sx={{ display: 'flex', justifyContent: 'center', mt: 3 }}>
          <Pagination
            count={totalPages}
            page={page}
            onChange={(_, value) => setPage(value)}
            color="primary"
          />
        </Box>
      )}

      {/* Форма создания/редактирования */}
      <CallRecordFormDialog
        open={formOpen}
        onClose={() => {
          setFormOpen(false)
          setEditingRecord(null)
          setInitialPatient(null)
          setInitialCallRecord(null)
        }}
        onSubmit={handleSubmit}
        editingRecord={editingRecord}
        isSubmitting={createMutation.isLoading || updateMutation.isLoading}
        initialPatient={initialPatient}
        initialCallRecord={initialCallRecord}
      />

      {/* Диалог подтверждения удаления */}
      <Dialog open={deleteConfirmOpen} onClose={() => setDeleteConfirmOpen(false)}>
        <DialogTitle>Подтверждение удаления</DialogTitle>
        <DialogContent>
          <Typography>
            Вы уверены, что хотите удалить запись звонка {recordToDelete?.callNumber}?
          </Typography>
        </DialogContent>
        <DialogActions>
          <Button onClick={() => setDeleteConfirmOpen(false)}>Отмена</Button>
          <Button
            color="error"
            variant="contained"
            onClick={() => recordToDelete && deleteMutation.mutate(recordToDelete.id)}
            disabled={deleteMutation.isLoading}
          >
            Удалить
          </Button>
        </DialogActions>
      </Dialog>
    </Box>
  )
}

// Компонент формы (упрощённая версия, можно расширить)
interface CallRecordFormDialogProps {
  open: boolean
  onClose: () => void
  onSubmit: (data: CreateCallRecordDto | UpdateCallRecordDto) => void
  editingRecord: CallRecord | null
  isSubmitting: boolean
  initialPatient?: PatientDto | null
  initialCallRecord?: CallRecord | null
}

const CallRecordFormDialog = ({
  open,
  onClose,
  onSubmit,
  editingRecord,
  isSubmitting,
  initialPatient,
  initialCallRecord,
}: CallRecordFormDialogProps) => {
  const [formData, setFormData] = useState<CreateCallRecordDto & { dateOfBirth?: Date | null; gender?: number; callDateTime?: Date | null; status?: CallRecordStatus; patientId?: string }>({
    firstName: '',
    lastName: '',
    middleName: '',
    phone: '',
    email: '',
    address: '',
    disabilityInfo: '',
    diseaseInfo: '',
    icd10Code: '',
    notes: '',
    dateOfBirth: null,
    gender: 0,
    callDateTime: null,
    status: CallRecordStatus.New,
    patientId: undefined,
  })
  
  const [selectedPatient, setSelectedPatient] = useState<PatientDto | null>(null)
  const [patientSearchTerm, setPatientSearchTerm] = useState('')
  const [debouncedPatientSearch, setDebouncedPatientSearch] = useState('')
  const [tabValue, setTabValue] = useState(0)
  
  // Debounce для поиска пациентов - задержка 300ms для возможности ввода
  React.useEffect(() => {
    const timer = setTimeout(() => {
      setDebouncedPatientSearch(patientSearchTerm)
    }, 300)

    return () => clearTimeout(timer)
  }, [patientSearchTerm])
  
  // Загрузка списка пациентов для выбора
  // Включаем поиск всегда, чтобы можно было выбрать пациента даже без ввода текста
  const { data: patientsData, isLoading: patientsLoading } = useQuery({
    queryKey: ['patients', 'search', debouncedPatientSearch],
    queryFn: async () => {
      try {
        const result = await patientsService.getAll({ search: debouncedPatientSearch || undefined, page: 1, pageSize: 100 })
        console.log('Загружены пациенты:', result)
        return result
      } catch (error) {
        console.error('Ошибка загрузки пациентов:', error)
        return []
      }
    },
    enabled: open, // Включаем поиск при открытии диалога
    staleTime: 30000, // Кэшируем на 30 секунд
  })
  
  // patientsService.getAll возвращает массив напрямую, не объект с data
  const patients = Array.isArray(patientsData) ? patientsData : []
  
  // Определяем текущий patientId (из формы или из редактируемой записи)
  const currentPatientId = formData.patientId || selectedPatient?.id || editingRecord?.patientId
  
  // Загрузка истории звонков пациента (если есть patientId)
  const { data: callHistory = [] } = useQuery({
    queryKey: ['call-records-history', currentPatientId],
    queryFn: () => socialMonitoringService.getCallRecordsByPatientId(currentPatientId!),
    enabled: !!currentPatientId && open,
  })
  
  // Сброс таба при открытии/закрытии диалога
  React.useEffect(() => {
    if (open) {
      setTabValue(0)
    }
  }, [open])

  // Заполняем форму при редактировании
  React.useEffect(() => {
    if (editingRecord) {
      setFormData({
        firstName: editingRecord.firstName || '',
        lastName: editingRecord.lastName || '',
        middleName: editingRecord.middleName || '',
        phone: editingRecord.phone || '',
        email: editingRecord.email || '',
        address: editingRecord.address || '',
        disabilityInfo: editingRecord.disabilityInfo || '',
        diseaseInfo: editingRecord.diseaseInfo || '',
        icd10Code: editingRecord.icd10Code || '',
        notes: editingRecord.notes || '',
        dateOfBirth: editingRecord.dateOfBirth ? new Date(editingRecord.dateOfBirth) : null,
        gender: (editingRecord as any).gender ?? 0,
        callDateTime: editingRecord.callDateTime ? new Date(editingRecord.callDateTime) : null,
        status: editingRecord.status,
        patientId: editingRecord.patientId,
      })
      
      // Устанавливаем выбранного пациента, если есть
      if (editingRecord.patientId && editingRecord.patient) {
        setSelectedPatient({
          id: editingRecord.patientId,
          firstName: editingRecord.patient.firstName || '',
          lastName: editingRecord.patient.lastName || '',
          middleName: editingRecord.patient.middleName,
          fullName: editingRecord.patient.fullName || `${editingRecord.patient.lastName} ${editingRecord.patient.firstName}`,
          dateOfBirth: '',
          age: 0,
          gender: 0,
        } as PatientDto)
      } else {
        setSelectedPatient(null)
      }
    } else if (initialPatient) {
      // Предзаполнение формы при создании нового звонка для существующего пациента
      setSelectedPatient(initialPatient)
      setFormData((prev) => ({
        ...prev,
        patientId: initialPatient.id,
        firstName: initialPatient.firstName || prev.firstName,
        lastName: initialPatient.lastName || prev.lastName,
        middleName: initialPatient.middleName || prev.middleName,
      }))
    } else if (initialCallRecord) {
      // Предзаполнение формы данными из звонка
      // Важно: сохраняем patientId, если он есть у исходного звонка
      setFormData({
        firstName: initialCallRecord.firstName || '',
        lastName: initialCallRecord.lastName || '',
        middleName: initialCallRecord.middleName || '',
        phone: initialCallRecord.phone || '',
        email: initialCallRecord.email || '',
        address: initialCallRecord.address || '',
        disabilityInfo: initialCallRecord.disabilityInfo || '',
        diseaseInfo: initialCallRecord.diseaseInfo || '',
        icd10Code: initialCallRecord.icd10Code || '',
        notes: '',
        dateOfBirth: initialCallRecord.dateOfBirth ? new Date(initialCallRecord.dateOfBirth) : null,
        gender: (initialCallRecord as any).gender ?? 0,
        callDateTime: new Date(),
        status: CallRecordStatus.New,
        patientId: initialCallRecord.patientId || undefined, // Сохраняем patientId из исходного звонка
      })
      // Если у звонка есть привязанный пациент, устанавливаем его для отображения
      if (initialCallRecord.patientId && initialCallRecord.patient) {
        setSelectedPatient({
          id: initialCallRecord.patientId,
          firstName: initialCallRecord.patient.firstName || '',
          lastName: initialCallRecord.patient.lastName || '',
          middleName: initialCallRecord.patient.middleName,
          fullName: initialCallRecord.patient.fullName || `${initialCallRecord.patient.lastName} ${initialCallRecord.patient.firstName}`,
          dateOfBirth: '',
          age: 0,
          gender: 0,
        } as PatientDto)
      } else {
        setSelectedPatient(null)
      }
      setPatientSearchTerm('')
    } else {
      // Сброс формы при создании
      setFormData({
        firstName: '',
        lastName: '',
        middleName: '',
        phone: '',
        email: '',
        address: '',
        disabilityInfo: '',
        diseaseInfo: '',
        icd10Code: '',
        notes: '',
        dateOfBirth: null,
        gender: 0,
        callDateTime: new Date(),
        status: CallRecordStatus.New,
        patientId: undefined,
      })
      setSelectedPatient(null)
      setPatientSearchTerm('')
    }
  }, [editingRecord, initialPatient, initialCallRecord, open])

  const handleChange = (field: keyof typeof formData) => (
    e: React.ChangeEvent<HTMLInputElement | HTMLTextAreaElement | HTMLSelectElement>
  ) => {
    const value = e.target.value
    setFormData((prev) => ({ ...prev, [field]: value }))
  }

  const handleDateChange = (field: 'dateOfBirth' | 'callDateTime') => (date: Date | null) => {
    setFormData((prev) => ({ ...prev, [field]: date }))
  }

  const handleSubmit = (e: React.FormEvent) => {
    e.preventDefault()
    if (editingRecord) {
      const updateDto: UpdateCallRecordDto = {
        firstName: formData.firstName,
        lastName: formData.lastName,
        middleName: formData.middleName || undefined,
        phone: formData.phone || undefined,
        email: formData.email || undefined,
        address: formData.address || undefined,
        disabilityInfo: formData.disabilityInfo || undefined,
        diseaseInfo: formData.diseaseInfo || undefined,
        icd10Code: formData.icd10Code || undefined,
        notes: formData.notes || undefined,
        status: formData.status!,
        patientId: formData.patientId || undefined,
      }
      // Добавляем дополнительные поля, если они есть в API
      if (formData.dateOfBirth) {
        (updateDto as any).dateOfBirth = formData.dateOfBirth.toISOString()
      }
      if (formData.gender !== undefined) {
        (updateDto as any).gender = formData.gender
      }
      onSubmit(updateDto)
          } else {
        // Валидация обязательных полей перед отправкой
        if (!formData.firstName || !formData.firstName.trim()) {
          alert('Имя обязательно для заполнения')
          return
        }
        if (!formData.lastName || !formData.lastName.trim()) {
          alert('Фамилия обязательна для заполнения')
          return
        }

        const createDto: CreateCallRecordDto = {
          firstName: (formData.firstName || '').trim(),
          lastName: (formData.lastName || '').trim(),
          middleName: formData.middleName?.trim() || undefined,
          phone: formData.phone?.trim() || undefined,
          email: formData.email?.trim() || undefined,
          address: formData.address?.trim() || undefined,
          disabilityInfo: formData.disabilityInfo?.trim() || undefined,
          diseaseInfo: formData.diseaseInfo?.trim() || undefined,
          icd10Code: formData.icd10Code?.trim() || undefined,
          notes: formData.notes?.trim() || undefined,
          dateOfBirth: formData.dateOfBirth ? formData.dateOfBirth.toISOString() : undefined,
          gender: formData.gender !== undefined && formData.gender !== 0 ? formData.gender : undefined,
          callDateTime: formData.callDateTime ? formData.callDateTime.toISOString() : undefined,
          patientId: formData.patientId || selectedPatient?.id || undefined,
        }
        
        console.log('Отправляемые данные (CallRecordsTab):', createDto)
        console.log('formData.patientId:', formData.patientId)
        console.log('selectedPatient?.id:', selectedPatient?.id)
        console.log('Итоговый patientId в DTO:', createDto.patientId)
        onSubmit(createDto)
      }
  }

  return (
    <Dialog 
      open={open} 
      onClose={onClose} 
      maxWidth="md" 
      fullWidth
      PaperProps={{
        sx: {
          maxHeight: '90vh',
          display: 'flex',
          flexDirection: 'column',
        },
      }}
    >
      <form onSubmit={handleSubmit} style={{ display: 'flex', flexDirection: 'column', maxHeight: '90vh' }}>
        <DialogTitle sx={{ flexShrink: 0 }}>
          <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
            <Typography variant="h6">
              {editingRecord ? 'Редактировать запись звонка' : 'Новая запись звонка'}
            </Typography>
            {editingRecord && (
              <Chip
                label={editingRecord.callNumber}
                color="primary"
                size="small"
                sx={{ ml: 2 }}
              />
            )}
          </Box>
        </DialogTitle>
        
        {(currentPatientId || (editingRecord && editingRecord.patientId)) && (
          <Box sx={{ borderBottom: 1, borderColor: 'divider', px: 2 }}>
            <Tabs value={tabValue} onChange={(_, v) => setTabValue(v)}>
              <Tab label="Информация о звонке" />
              <Tab 
                label={
                  <Box sx={{ display: 'flex', alignItems: 'center', gap: 1 }}>
                    <HistoryIcon fontSize="small" />
                    История звонков ({callHistory.length})
                  </Box>
                } 
              />
            </Tabs>
          </Box>
        )}
        
        <DialogContent 
          dividers
          sx={{
            flex: '1 1 auto',
            overflow: 'hidden',
            padding: '0 !important',
            display: 'flex',
            flexDirection: 'column',
            minHeight: 0,
          }}
        >
          {currentPatientId && tabValue === 1 ? (
            // Вкладка истории звонков
            <Box
              sx={{
                flex: 1,
                overflowY: 'auto',
                overflowX: 'hidden',
                padding: '24px',
              }}
            >
              {callHistory.length === 0 ? (
                <Alert severity="info">История звонков пуста</Alert>
              ) : (
                <TableContainer>
                  <Table size="small">
                    <TableHead>
                      <TableRow>
                        <TableCell sx={{ fontWeight: 'bold' }}>№ звонка</TableCell>
                        <TableCell sx={{ fontWeight: 'bold' }}>Дата и время</TableCell>
                        <TableCell sx={{ fontWeight: 'bold' }}>Оператор</TableCell>
                        <TableCell sx={{ fontWeight: 'bold' }}>Статус</TableCell>
                        <TableCell sx={{ fontWeight: 'bold' }}>Телефон</TableCell>
                        <TableCell sx={{ fontWeight: 'bold' }}>Примечания</TableCell>
                      </TableRow>
                    </TableHead>
                    <TableBody>
                      {callHistory.map((record: CallRecord) => (
                        <TableRow 
                          key={record.id} 
                          hover
                          selected={record.id === editingRecord.id}
                          sx={{
                            backgroundColor: record.id === editingRecord.id ? 'action.selected' : 'inherit',
                          }}
                        >
                          <TableCell>
                            <Typography variant="body2" fontWeight="medium">
                              {record.callNumber}
                            </Typography>
                          </TableCell>
                          <TableCell>
                            {format(new Date(record.callDateTime), 'dd.MM.yyyy HH:mm', { locale: ru })}
                          </TableCell>
                          <TableCell>
                            {record.operator
                              ? `${record.operator.firstName} ${record.operator.lastName}`
                              : '-'}
                          </TableCell>
                          <TableCell>
                            <Chip
                              label={STATUS_LABELS[record.status]}
                              color={STATUS_COLORS[record.status]}
                              size="small"
                            />
                          </TableCell>
                          <TableCell>{record.phone || '-'}</TableCell>
                          <TableCell>
                            <Typography
                              variant="body2"
                              sx={{
                                maxWidth: 300,
                                overflow: 'hidden',
                                textOverflow: 'ellipsis',
                                whiteSpace: 'nowrap',
                              }}
                              title={record.notes || ''}
                            >
                              {record.notes || '-'}
                            </Typography>
                          </TableCell>
                        </TableRow>
                      ))}
                    </TableBody>
                  </Table>
                </TableContainer>
              )}
            </Box>
          ) : (
            // Вкладка формы редактирования
            <Box
              sx={{
                flex: 1,
                overflowY: 'auto',
                overflowX: 'hidden',
                padding: '24px',
              }}
            >
              {/* Информация о звонке при редактировании */}
              {editingRecord && (
                <Card sx={{ mb: 3, backgroundColor: 'background.default' }}>
                  <CardContent>
                    <Typography variant="subtitle2" gutterBottom sx={{ fontWeight: 'bold', mb: 2 }}>
                      Информация о звонке
                    </Typography>
                    <Grid container spacing={2}>
                      <Grid item xs={12} sm={6}>
                        <Typography variant="caption" color="text.secondary">
                          Номер звонка
                        </Typography>
                        <Typography variant="body2" fontWeight="medium">
                          {editingRecord.callNumber}
                        </Typography>
                      </Grid>
                      <Grid item xs={12} sm={6}>
                        <Typography variant="caption" color="text.secondary">
                          Дата создания
                        </Typography>
                        <Typography variant="body2">
                          {format(new Date(editingRecord.createdAt), 'dd.MM.yyyy HH:mm', { locale: ru })}
                        </Typography>
                      </Grid>
                      {editingRecord.operator && (
                        <Grid item xs={12} sm={6}>
                          <Typography variant="caption" color="text.secondary">
                            Оператор
                          </Typography>
                          <Typography variant="body2">
                            {editingRecord.operator.firstName} {editingRecord.operator.lastName}
                          </Typography>
                        </Grid>
                      )}
                      <Grid item xs={12} sm={6}>
                        <Typography variant="caption" color="text.secondary">
                          Текущий статус
                        </Typography>
                        <Box>
                          <Chip
                            label={STATUS_LABELS[editingRecord.status]}
                            color={STATUS_COLORS[editingRecord.status]}
                            size="small"
                          />
                        </Box>
                      </Grid>
                    </Grid>
                  </CardContent>
                </Card>
              )}
              
              <Grid container spacing={2}>
              {/* Выбор пациента */}
              <Grid item xs={12}>
                <Autocomplete
                  options={patients}
                  getOptionLabel={(option) => option.fullName || `${option.lastName} ${option.firstName} ${option.middleName || ''}`.trim()}
                  value={selectedPatient}
                  onChange={(_, newValue) => {
                    console.log('Выбран пациент:', newValue)
                    setSelectedPatient(newValue)
                    if (newValue) {
                      // Автозаполнение данных из выбранного пациента
                      setFormData((prev) => {
                        const updated = {
                          ...prev,
                          patientId: newValue.id,
                          // Автозаполнение данных из выбранного пациента
                          firstName: newValue.firstName || prev.firstName,
                          lastName: newValue.lastName || prev.lastName,
                          middleName: newValue.middleName || prev.middleName,
                          phone: newValue.phone || prev.phone,
                          email: newValue.email || prev.email,
                          address: newValue.address || prev.address,
                          dateOfBirth: newValue.dateOfBirth ? new Date(newValue.dateOfBirth) : prev.dateOfBirth,
                          gender: newValue.gender !== undefined ? newValue.gender : prev.gender,
                        }
                        console.log('Обновленный formData после выбора пациента:', updated)
                        return updated
                      })
                    } else {
                      // Если пациент снят, очищаем patientId, но оставляем введенные данные
                      setFormData((prev) => ({
                        ...prev,
                        patientId: undefined,
                      }))
                    }
                  }}
                  onInputChange={(_, newInputValue) => {
                    setPatientSearchTerm(newInputValue)
                  }}
                  loading={patientsLoading}
                  renderInput={(params) => (
                    <TextField
                      {...params}
                      label="Выбрать существующего пациента из ЭМК (опционально)"
                      placeholder="Начните вводить ФИО пациента для поиска..."
                      helperText="При выборе пациента данные автоматически заполнятся в форму"
                      InputProps={{
                        ...params.InputProps,
                        endAdornment: (
                          <>
                            {patientsLoading ? <LoadingSpinner size="small" /> : null}
                            {params.InputProps.endAdornment}
                          </>
                        ),
                      }}
                    />
                  )}
                  renderOption={(props, option) => (
                    <Box component="li" {...props} key={option.id}>
                      <Stack>
                        <Typography variant="body2" fontWeight="medium">
                          {option.fullName || `${option.lastName} ${option.firstName} ${option.middleName || ''}`.trim()}
                        </Typography>
                        {option.phone && (
                          <Typography variant="caption" color="text.secondary">
                            Телефон: {option.phone}
                          </Typography>
                        )}
                        {option.dateOfBirth && (
                          <Typography variant="caption" color="text.secondary">
                            Дата рождения: {format(new Date(option.dateOfBirth), 'dd.MM.yyyy', { locale: ru })}
                          </Typography>
                        )}
                      </Stack>
                    </Box>
                  )}
                  noOptionsText={patientSearchTerm ? "Пациенты не найдены" : "Начните вводить ФИО для поиска"}
                />
              </Grid>
              
              <Grid item xs={12}>
                <Divider sx={{ my: 1 }}>Или заполните данные вручную</Divider>
              </Grid>
              
              <Grid item xs={12} sm={6}>
                <TextField
                  fullWidth
                  label="Фамилия"
                  required
                  value={formData.lastName}
                  onChange={handleChange('lastName')}
                />
              </Grid>
            <Grid item xs={12} sm={6}>
              <TextField
                fullWidth
                label="Имя"
                required
                value={formData.firstName}
                onChange={handleChange('firstName')}
              />
            </Grid>
            <Grid item xs={12} sm={6}>
              <TextField
                fullWidth
                label="Отчество"
                value={formData.middleName}
                onChange={handleChange('middleName')}
              />
            </Grid>
            <Grid item xs={12} sm={6}>
              <LocalizationProvider dateAdapter={AdapterDateFns} adapterLocale={ru}>
                <DatePicker
                  label="Дата рождения"
                  value={formData.dateOfBirth}
                  onChange={handleDateChange('dateOfBirth')}
                  slotProps={{ textField: { fullWidth: true } }}
                />
              </LocalizationProvider>
            </Grid>
            <Grid item xs={12} sm={6}>
              <FormControl fullWidth>
                <InputLabel>Пол</InputLabel>
                <Select
                  value={formData.gender}
                  label="Пол"
                  onChange={(e) => setFormData((prev) => ({ ...prev, gender: Number(e.target.value) }))}
                >
                  <MenuItem value={0}>Мужской</MenuItem>
                  <MenuItem value={1}>Женский</MenuItem>
                </Select>
              </FormControl>
            </Grid>
            <Grid item xs={12} sm={6}>
              <TextField
                fullWidth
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
            <Grid item xs={12} sm={6}>
              <TextField
                fullWidth
                label="Информация об инвалидности"
                value={formData.disabilityInfo}
                onChange={handleChange('disabilityInfo')}
                helperText="Например: Группа инвалидности 3"
              />
            </Grid>
            <Grid item xs={12} sm={6}>
              <TextField
                fullWidth
                label="Код МКБ-10"
                value={formData.icd10Code}
                onChange={handleChange('icd10Code')}
                helperText="Международная классификация болезней"
              />
            </Grid>
            <Grid item xs={12}>
              <TextField
                fullWidth
                label="Информация о заболевании"
                multiline
                rows={3}
                value={formData.diseaseInfo}
                onChange={handleChange('diseaseInfo')}
              />
            </Grid>
            <Grid item xs={12} sm={6}>
              <LocalizationProvider dateAdapter={AdapterDateFns} adapterLocale={ru}>
                <DateTimePicker
                  label="Дата и время звонка"
                  value={formData.callDateTime}
                  onChange={handleDateChange('callDateTime')}
                  slotProps={{ textField: { fullWidth: true } }}
                />
              </LocalizationProvider>
            </Grid>
            {editingRecord && (
              <>
                <Grid item xs={12} sm={6}>
                  <FormControl fullWidth>
                    <InputLabel>Статус</InputLabel>
                    <Select
                      value={formData.status}
                      label="Статус"
                      onChange={(e) => setFormData((prev) => ({ ...prev, status: Number(e.target.value) as CallRecordStatus }))}
                    >
                      {Object.entries(STATUS_LABELS).map(([key, label]) => (
                        <MenuItem key={key} value={Number(key)}>
                          {label}
                        </MenuItem>
                      ))}
                    </Select>
                  </FormControl>
                </Grid>
              </>
            )}
            <Grid item xs={12}>
              <TextField
                fullWidth
                label="Примечания"
                multiline
                rows={4}
                value={formData.notes}
                onChange={handleChange('notes')}
              />
            </Grid>
          </Grid>
          </Box>
          )}
        </DialogContent>
        <DialogActions
          sx={{
            flexShrink: 0,
            borderTop: '1px solid',
            borderColor: 'divider',
            padding: '12px 24px',
            backgroundColor: 'background.paper',
          }}
        >
          <Button onClick={onClose} disabled={isSubmitting}>
            {currentPatientId && tabValue === 1 ? 'Закрыть' : 'Отмена'}
          </Button>
          {!(currentPatientId && tabValue === 1) && (
            <Button type="submit" variant="contained" disabled={isSubmitting}>
              {isSubmitting ? 'Сохранение...' : editingRecord ? 'Сохранить' : 'Создать'}
            </Button>
          )}
        </DialogActions>
      </form>
    </Dialog>
  )
}

// Диалог истории звонков пациента
interface CallHistoryDialogProps {
  open: boolean
  onClose: () => void
  patientId: string | null
}

const CallHistoryDialog = ({ open, onClose, patientId }: CallHistoryDialogProps) => {
  const { data: callRecords = [], isLoading } = useQuery({
    queryKey: ['call-records-history', patientId],
    queryFn: () => socialMonitoringService.getCallRecordsByPatientId(patientId!),
    enabled: open && !!patientId,
  })

  return (
    <Dialog open={open} onClose={onClose} maxWidth="lg" fullWidth>
      <DialogTitle>
        <Box sx={{ display: 'flex', alignItems: 'center', gap: 1 }}>
          <HistoryIcon />
          История звонков пациента
        </Box>
      </DialogTitle>
      <DialogContent dividers>
        {isLoading ? (
          <Box sx={{ display: 'flex', justifyContent: 'center', py: 4 }}>
            <LoadingSpinner />
          </Box>
        ) : callRecords.length === 0 ? (
          <Alert severity="info">История звонков пуста</Alert>
        ) : (
          <TableContainer>
            <Table size="small">
              <TableHead>
                <TableRow>
                  <TableCell sx={{ fontWeight: 'bold' }}>№ звонка</TableCell>
                  <TableCell sx={{ fontWeight: 'bold' }}>Дата и время</TableCell>
                  <TableCell sx={{ fontWeight: 'bold' }}>Оператор</TableCell>
                  <TableCell sx={{ fontWeight: 'bold' }}>Статус</TableCell>
                  <TableCell sx={{ fontWeight: 'bold' }}>Телефон</TableCell>
                  <TableCell sx={{ fontWeight: 'bold' }}>Адрес</TableCell>
                  <TableCell sx={{ fontWeight: 'bold' }}>Примечания</TableCell>
                </TableRow>
              </TableHead>
              <TableBody>
                {callRecords.map((record: CallRecord) => (
                  <TableRow key={record.id} hover>
                    <TableCell>
                      <Typography variant="body2" fontWeight="medium">
                        {record.callNumber}
                      </Typography>
                    </TableCell>
                    <TableCell>
                      {format(new Date(record.callDateTime), 'dd.MM.yyyy HH:mm', { locale: ru })}
                    </TableCell>
                    <TableCell>
                      {record.operator
                        ? `${record.operator.firstName} ${record.operator.lastName}`
                        : '-'}
                    </TableCell>
                    <TableCell>
                      <Chip
                        label={STATUS_LABELS[record.status]}
                        color={STATUS_COLORS[record.status]}
                        size="small"
                      />
                    </TableCell>
                    <TableCell>{record.phone || '-'}</TableCell>
                    <TableCell>{record.address || '-'}</TableCell>
                    <TableCell>
                      <Typography
                        variant="body2"
                        sx={{
                          maxWidth: 300,
                          overflow: 'hidden',
                          textOverflow: 'ellipsis',
                          whiteSpace: 'nowrap',
                        }}
                        title={record.notes || ''}
                      >
                        {record.notes || '-'}
                      </Typography>
                    </TableCell>
                  </TableRow>
                ))}
              </TableBody>
            </Table>
          </TableContainer>
        )}
      </DialogContent>
      <DialogActions>
        <Button onClick={onClose}>Закрыть</Button>
      </DialogActions>
    </Dialog>
  )
}

// Карточка звонка с детальной информацией и историей
interface CallRecordCardDialogProps {
  open: boolean
  onClose: () => void
  record: CallRecord | null
  onAddNewCall: () => void
  onEdit: () => void
}

const CallRecordCardDialog = ({ open, onClose, record, onAddNewCall, onEdit }: CallRecordCardDialogProps) => {
  const [tabValue, setTabValue] = useState(0)
  const queryClient = useQueryClient()

  // Определяем способ загрузки истории: по patientId или по телефону/ФИО
  // Нормализуем телефон для поиска (убираем пробелы, скобки, дефисы для лучшего совпадения)
  const normalizePhone = (phone: string | null | undefined) => {
    if (!phone) return ''
    return phone.replace(/\s|\(|\)|-/g, '')
  }
  const searchQuery = record?.phone 
    ? normalizePhone(record.phone) 
    : (record ? `${record.lastName} ${record.firstName}`.trim() : '')
  
  // Загрузка истории звонков по patientId (если есть)
  const { data: callHistoryByPatient = [], isLoading: historyLoadingByPatient, refetch: refetchHistoryByPatient } = useQuery({
    queryKey: ['call-records-history', record?.patientId],
    queryFn: () => socialMonitoringService.getCallRecordsByPatientId(record!.patientId!),
    enabled: open && !!record && !!record.patientId,
  })

  // Загрузка истории звонков по телефону/ФИО (если нет patientId, но есть телефон или ФИО)
  // Используем оригинальный телефон для поиска, а не нормализованный
  const originalSearchQuery = record?.phone || (record ? `${record.lastName} ${record.firstName}`.trim() : '')
  const { data: callHistoryBySearch = [], isLoading: historyLoadingBySearch, refetch: refetchHistoryBySearch } = useQuery({
    queryKey: ['call-records-search', originalSearchQuery],
    queryFn: async () => {
      console.log('Загрузка истории по поиску:', originalSearchQuery)
      const result = await socialMonitoringService.getCallRecords({ 
        search: originalSearchQuery, // Используем оригинальный запрос для поиска
        page: 1, 
        pageSize: 100 
      })
      console.log('Результат поиска истории:', result)
      return result
    },
    enabled: open && !!record && !record.patientId && !!originalSearchQuery,
    refetchOnWindowFocus: true, // Обновляем при фокусе окна
    refetchOnMount: true, // Обновляем при монтировании
  })

  // Объединяем результаты: приоритет у истории по patientId
  // Фильтруем результаты поиска, чтобы исключить только текущий звонок
  // Если поиск нашел записи по телефону, значит они подходят - не фильтруем строго
  const callHistory = React.useMemo(() => {
    if (record?.patientId) {
      // Если есть patientId, используем историю по пациенту
      const history = (callHistoryByPatient || []).filter((r: CallRecord) => r.id !== record.id)
      console.log('История по patientId (после фильтрации):', history.length, 'записей')
      return history
    } else {
      // Если нет patientId, используем результаты поиска
      // Поиск уже нашел подходящие записи, просто исключаем текущий звонок
      const searchData = callHistoryBySearch?.data || callHistoryBySearch || []
      const history = Array.isArray(searchData) 
        ? searchData.filter((r: CallRecord) => {
            // Исключаем только текущий звонок
            return r.id !== record?.id
          })
        : []
      console.log('История по поиску (после фильтрации):', history.length, 'записей из', searchData.length, 'найденных')
      console.log('Первые 3 записи из истории:', history.slice(0, 3).map(r => ({ id: r.id, phone: r.phone, name: `${r.lastName} ${r.firstName}` })))
      return history
    }
  }, [record, callHistoryByPatient, callHistoryBySearch])
  const historyLoading = record?.patientId ? historyLoadingByPatient : historyLoadingBySearch
  
  // Логирование для отладки
  React.useEffect(() => {
    if (open && record) {
      console.log('CallRecordCardDialog - record.patientId:', record.patientId)
      console.log('CallRecordCardDialog - record.phone:', record.phone)
      console.log('CallRecordCardDialog - originalSearchQuery:', originalSearchQuery)
      console.log('CallRecordCardDialog - callHistoryByPatient:', callHistoryByPatient)
      console.log('CallRecordCardDialog - callHistoryBySearch:', callHistoryBySearch)
      console.log('CallRecordCardDialog - callHistory:', callHistory)
      console.log('CallRecordCardDialog - callHistory length:', callHistory.length)
    }
  }, [open, record, callHistoryByPatient, callHistoryBySearch, callHistory])

  // Сброс таба при открытии/закрытии диалога и обновление истории
  React.useEffect(() => {
    if (open) {
      setTabValue(0)
      console.log('CallRecordCardDialog открыт, обновление истории...')
      // Обновляем историю при открытии карточки через invalidateQueries и refetch
      if (record?.patientId) {
        console.log('Обновление истории по patientId:', record.patientId)
        queryClient.invalidateQueries({ queryKey: ['call-records-history', record.patientId] })
        // Принудительно обновляем данные
        setTimeout(() => {
          refetchHistoryByPatient().then(() => {
            console.log('История по patientId обновлена')
          })
        }, 100)
      } else if (originalSearchQuery) {
        console.log('Обновление истории по поиску:', originalSearchQuery)
        queryClient.invalidateQueries({ queryKey: ['call-records-search', originalSearchQuery] })
        // Принудительно обновляем данные
        setTimeout(() => {
          refetchHistoryBySearch().then(() => {
            console.log('История по поиску обновлена')
          })
        }, 100)
      }
    }
  }, [open, record?.patientId, originalSearchQuery, queryClient, refetchHistoryByPatient, refetchHistoryBySearch])
  
  // Подписка на обновления истории через queryClient (для автоматического обновления после создания)
  React.useEffect(() => {
    if (!open || !record) return
    
    // Создаем подписку на изменения запросов
    const unsubscribe = queryClient.getQueryCache().subscribe((event) => {
      if (event?.type === 'updated' || event?.type === 'added') {
        const queryKey = event.query.queryKey
        // Если обновился запрос истории для текущего record, обновляем данные
        if (record.patientId && queryKey[0] === 'call-records-history' && queryKey[1] === record.patientId) {
          setTimeout(() => {
            refetchHistoryByPatient()
          }, 200)
        } else if (!record.patientId && queryKey[0] === 'call-records-search' && queryKey[1] === originalSearchQuery) {
          setTimeout(() => {
            refetchHistoryBySearch()
          }, 200)
        }
      }
    })
    
    return () => unsubscribe()
  }, [open, record, originalSearchQuery, queryClient, refetchHistoryByPatient, refetchHistoryBySearch])


  if (!record) return null

  return (
    <Dialog open={open} onClose={onClose} maxWidth="lg" fullWidth>
      <DialogTitle>
        <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
          <Box sx={{ display: 'flex', alignItems: 'center', gap: 1 }}>
            <PhoneIcon color="primary" />
            <Typography variant="h6">Карточка звонка</Typography>
            <Chip label={record.callNumber} color="primary" size="small" sx={{ ml: 1 }} />
          </Box>
          <Box sx={{ display: 'flex', gap: 1 }}>
            <Button
              variant="outlined"
              startIcon={<EditIcon />}
              onClick={onEdit}
              size="small"
            >
              Редактировать
            </Button>
            <Button
              variant="contained"
              startIcon={<AddIcon />}
              onClick={onAddNewCall}
              size="small"
              color="success"
            >
              Добавить звонок
            </Button>
          </Box>
        </Box>
      </DialogTitle>

      <Box sx={{ borderBottom: 1, borderColor: 'divider', px: 2 }}>
        <Tabs value={tabValue} onChange={(_, v) => setTabValue(v)}>
          <Tab label="Информация о звонке" />
          <Tab
            label={
              <Box sx={{ display: 'flex', alignItems: 'center', gap: 1 }}>
                <HistoryIcon fontSize="small" />
                История звонков ({callHistory.length})
              </Box>
            }
          />
        </Tabs>
      </Box>

      <DialogContent
        dividers
        sx={{
          maxHeight: '70vh',
          overflow: 'auto',
        }}
      >
        {tabValue === 1 ? (
          // Вкладка истории звонков
          <Box>
            {historyLoading ? (
              <Box sx={{ display: 'flex', justifyContent: 'center', py: 4 }}>
                <LoadingSpinner />
              </Box>
            ) : callHistory.length === 0 ? (
              <Alert severity="info">История звонков пуста</Alert>
            ) : (
              <TableContainer>
                <Table size="small">
                  <TableHead>
                    <TableRow>
                      <TableCell sx={{ fontWeight: 'bold' }}>№ звонка</TableCell>
                      <TableCell sx={{ fontWeight: 'bold' }}>Дата и время</TableCell>
                      <TableCell sx={{ fontWeight: 'bold' }}>Оператор</TableCell>
                      <TableCell sx={{ fontWeight: 'bold' }}>Статус</TableCell>
                      <TableCell sx={{ fontWeight: 'bold' }}>Телефон</TableCell>
                      <TableCell sx={{ fontWeight: 'bold' }}>Адрес</TableCell>
                      <TableCell sx={{ fontWeight: 'bold' }}>Примечания</TableCell>
                    </TableRow>
                  </TableHead>
                  <TableBody>
                    {callHistory.map((historyRecord: CallRecord) => (
                      <TableRow
                        key={historyRecord.id}
                        hover
                        selected={historyRecord.id === record.id}
                        sx={{
                          backgroundColor: historyRecord.id === record.id ? 'action.selected' : 'inherit',
                        }}
                      >
                        <TableCell>
                          <Typography variant="body2" fontWeight="medium">
                            {historyRecord.callNumber}
                          </Typography>
                        </TableCell>
                        <TableCell>
                          {format(new Date(historyRecord.callDateTime), 'dd.MM.yyyy HH:mm', { locale: ru })}
                        </TableCell>
                        <TableCell>
                          {historyRecord.operator
                            ? `${historyRecord.operator.firstName} ${historyRecord.operator.lastName}`
                            : '-'}
                        </TableCell>
                        <TableCell>
                          <Chip
                            label={STATUS_LABELS[historyRecord.status]}
                            color={STATUS_COLORS[historyRecord.status]}
                            size="small"
                          />
                        </TableCell>
                        <TableCell>{historyRecord.phone || '-'}</TableCell>
                        <TableCell>{historyRecord.address || '-'}</TableCell>
                        <TableCell>
                          <Typography
                            variant="body2"
                            sx={{
                              maxWidth: 300,
                              overflow: 'hidden',
                              textOverflow: 'ellipsis',
                              whiteSpace: 'nowrap',
                            }}
                            title={historyRecord.notes || ''}
                          >
                            {historyRecord.notes || '-'}
                          </Typography>
                        </TableCell>
                      </TableRow>
                    ))}
                  </TableBody>
                </Table>
              </TableContainer>
            )}
          </Box>
        ) : (
          // Вкладка информации о звонке
          <Box>
            <Grid container spacing={3}>
              {/* Основная информация */}
              <Grid item xs={12} md={6}>
                <Card variant="outlined">
                  <CardContent>
                    <Typography variant="h6" gutterBottom sx={{ display: 'flex', alignItems: 'center', gap: 1 }}>
                      <PhoneIcon fontSize="small" />
                      Основная информация
                    </Typography>
                    <Divider sx={{ mb: 2 }} />
                    <Grid container spacing={2}>
                      <Grid item xs={12} sm={6}>
                        <Typography variant="caption" color="text.secondary">
                          Номер звонка
                        </Typography>
                        <Typography variant="body1" fontWeight="medium">
                          {record.callNumber}
                        </Typography>
                      </Grid>
                      <Grid item xs={12} sm={6}>
                        <Typography variant="caption" color="text.secondary">
                          Дата и время звонка
                        </Typography>
                        <Typography variant="body1">
                          {format(new Date(record.callDateTime), 'dd.MM.yyyy HH:mm', { locale: ru })}
                        </Typography>
                      </Grid>
                      <Grid item xs={12} sm={6}>
                        <Typography variant="caption" color="text.secondary">
                          Статус
                        </Typography>
                        <Box sx={{ mt: 0.5 }}>
                          <Chip
                            label={STATUS_LABELS[record.status]}
                            color={STATUS_COLORS[record.status]}
                            size="small"
                          />
                        </Box>
                      </Grid>
                      <Grid item xs={12} sm={6}>
                        <Typography variant="caption" color="text.secondary">
                          Оператор
                        </Typography>
                        <Typography variant="body1">
                          {record.operator
                            ? `${record.operator.firstName} ${record.operator.lastName}`
                            : '-'}
                        </Typography>
                      </Grid>
                      <Grid item xs={12}>
                        <Typography variant="caption" color="text.secondary">
                          Дата создания
                        </Typography>
                        <Typography variant="body1">
                          {format(new Date(record.createdAt), 'dd.MM.yyyy HH:mm', { locale: ru })}
                        </Typography>
                      </Grid>
                    </Grid>
                  </CardContent>
                </Card>
              </Grid>

              {/* Персональные данные */}
              <Grid item xs={12} md={6}>
                <Card variant="outlined">
                  <CardContent>
                    <Typography variant="h6" gutterBottom sx={{ display: 'flex', alignItems: 'center', gap: 1 }}>
                      <PersonIcon fontSize="small" />
                      Персональные данные
                    </Typography>
                    <Divider sx={{ mb: 2 }} />
                    <Grid container spacing={2}>
                      <Grid item xs={12}>
                        <Typography variant="caption" color="text.secondary">
                          ФИО
                        </Typography>
                        <Typography variant="body1" fontWeight="medium">
                          {[record.lastName, record.firstName, record.middleName].filter(Boolean).join(' ') || '-'}
                        </Typography>
                      </Grid>
                      {record.patient && (
                        <Grid item xs={12}>
                          <Box sx={{ display: 'flex', alignItems: 'center', gap: 1, mt: 1 }}>
                            <PersonIcon fontSize="small" color="primary" />
                            <Typography variant="body2" color="primary">
                              Привязан к пациенту: {record.patient.fullName || `${record.patient.firstName} ${record.patient.lastName}`}
                            </Typography>
                          </Box>
                        </Grid>
                      )}
                      <Grid item xs={12} sm={6}>
                        <Typography variant="caption" color="text.secondary">
                          Телефон
                        </Typography>
                        <Typography variant="body1">{record.phone || '-'}</Typography>
                      </Grid>
                      <Grid item xs={12} sm={6}>
                        <Typography variant="caption" color="text.secondary">
                          Email
                        </Typography>
                        <Typography variant="body1">{record.email || '-'}</Typography>
                      </Grid>
                      <Grid item xs={12}>
                        <Typography variant="caption" color="text.secondary">
                          Адрес
                        </Typography>
                        <Typography variant="body1">{record.address || '-'}</Typography>
                      </Grid>
                      {record.dateOfBirth && (
                        <Grid item xs={12} sm={6}>
                          <Typography variant="caption" color="text.secondary">
                            Дата рождения
                          </Typography>
                          <Typography variant="body1">
                            {format(new Date(record.dateOfBirth), 'dd.MM.yyyy', { locale: ru })}
                          </Typography>
                        </Grid>
                      )}
                    </Grid>
                  </CardContent>
                </Card>
              </Grid>

              {/* Медицинская информация */}
              {(record.disabilityInfo || record.diseaseInfo || record.icd10Code) && (
                <Grid item xs={12}>
                  <Card variant="outlined">
                    <CardContent>
                      <Typography variant="h6" gutterBottom>
                        Медицинская информация
                      </Typography>
                      <Divider sx={{ mb: 2 }} />
                      <Grid container spacing={2}>
                        {record.disabilityInfo && (
                          <Grid item xs={12} sm={6}>
                            <Typography variant="caption" color="text.secondary">
                              Информация об инвалидности
                            </Typography>
                            <Typography variant="body1">{record.disabilityInfo}</Typography>
                          </Grid>
                        )}
                        {record.icd10Code && (
                          <Grid item xs={12} sm={6}>
                            <Typography variant="caption" color="text.secondary">
                              Код МКБ-10
                            </Typography>
                            <Typography variant="body1">{record.icd10Code}</Typography>
                          </Grid>
                        )}
                        {record.diseaseInfo && (
                          <Grid item xs={12}>
                            <Typography variant="caption" color="text.secondary">
                              Информация о заболевании
                            </Typography>
                            <Typography variant="body1">{record.diseaseInfo}</Typography>
                          </Grid>
                        )}
                      </Grid>
                    </CardContent>
                  </Card>
                </Grid>
              )}

              {/* Примечания */}
              {record.notes && (
                <Grid item xs={12}>
                  <Card variant="outlined">
                    <CardContent>
                      <Typography variant="h6" gutterBottom>
                        Примечания
                      </Typography>
                      <Divider sx={{ mb: 2 }} />
                      <Typography variant="body1" sx={{ whiteSpace: 'pre-wrap' }}>
                        {record.notes}
                      </Typography>
                    </CardContent>
                  </Card>
                </Grid>
              )}
            </Grid>
          </Box>
        )}
      </DialogContent>
      <DialogActions>
        <Button onClick={onClose}>Закрыть</Button>
      </DialogActions>
    </Dialog>
  )
}
