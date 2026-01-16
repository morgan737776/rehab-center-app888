import React, { useState } from 'react'
import {
  Box,
  Typography,
  Paper,
  Tabs,
  Tab,
  Button,
  Grid,
  Card,
  CardContent,
  Dialog,
  DialogTitle,
  DialogContent,
  DialogActions,
  FormControl,
  InputLabel,
  Select,
  MenuItem,
  TextField,
  InputAdornment,
  Alert,
  Chip,
  Stack,
  IconButton,
  Tooltip,
  Divider,
  Table,
  TableBody,
  TableCell,
  TableContainer,
  TableHead,
  TableRow,
  Avatar,
  ListItemText,
  ListItem,
  ListItemAvatar,
} from '@mui/material'
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query'
import { LoadingSpinner } from '@/components/common/LoadingSpinner'
import {
  socialMonitoringService,
  CommitteeType,
  CommitteeFloor,
  CommitteeAppointment,
  CommitteeAppointmentStatus,
  TimeSlot,
  BookCommitteeDto,
  CallRecord,
} from '@/services/socialMonitoring.service'
import AddIcon from '@mui/icons-material/Add'
import ViewDayIcon from '@mui/icons-material/ViewDay'
import ViewWeekIcon from '@mui/icons-material/ViewWeek'
import CalendarViewMonthIcon from '@mui/icons-material/CalendarViewMonth'
import TableChartIcon from '@mui/icons-material/TableChart'
import PersonIcon from '@mui/icons-material/Person'
import PhoneIcon from '@mui/icons-material/Phone'
import CalendarTodayIcon from '@mui/icons-material/CalendarToday'
import InfoIcon from '@mui/icons-material/Info'
import EditIcon from '@mui/icons-material/Edit'
import DeleteIcon from '@mui/icons-material/Delete'
import SearchIcon from '@mui/icons-material/Search'
import { format, startOfWeek, endOfWeek, startOfMonth, endOfMonth, eachDayOfInterval, isSameDay, isToday, parseISO, addDays, subDays } from 'date-fns'
import { ru } from 'date-fns/locale'
import { DatePicker } from '@mui/x-date-pickers/DatePicker'
import { DateTimePicker } from '@mui/x-date-pickers/DateTimePicker'
import { LocalizationProvider } from '@mui/x-date-pickers/LocalizationProvider'
import { AdapterDateFns } from '@mui/x-date-pickers/AdapterDateFns'
import Autocomplete from '@mui/material/Autocomplete'

interface TabPanelProps {
  children?: React.ReactNode
  index: number
  value: number
}

function TabPanel(props: TabPanelProps) {
  const { children, value, index, ...other } = props
  return (
    <div
      role="tabpanel"
      hidden={value !== index}
      id={`schedule-tabpanel-${index}`}
      aria-labelledby={`schedule-tab-${index}`}
      {...other}
    >
      {value === index && <Box sx={{ pt: 3 }}>{children}</Box>}
    </div>
  )
}

type ViewMode = 'table' | 'day' | 'week' | 'month' | 'slots'

export const CommitteeScheduleTab = () => {
  const queryClient = useQueryClient()
  const [page] = useState(1)
  const [tabValue, setTabValue] = useState(0) // 0 = Screening, 1 = MedicalCommission
  const [floorTab, setFloorTab] = useState(0) // 0 = Commission1, 1 = Commission2, 2 = Commission3
  const [selectedDate, setSelectedDate] = useState<Date>(new Date())
  const [viewMode, setViewMode] = useState<ViewMode>('table')
  const [searchTerm, setSearchTerm] = useState('')
  const [statusFilter, setStatusFilter] = useState<CommitteeAppointmentStatus | 'all'>('all')
  const [bookDialogOpen, setBookDialogOpen] = useState(false)
  const [viewDialogOpen, setViewDialogOpen] = useState(false)
  const [editDialogOpen, setEditDialogOpen] = useState(false)
  const [selectedSlot, setSelectedSlot] = useState<TimeSlot | null>(null)
  const [selectedAppointment, setSelectedAppointment] = useState<CommitteeAppointment | null>(null)
  const [selectedCallRecord, setSelectedCallRecord] = useState<CallRecord | null>(null)
  const [customDateTime, setCustomDateTime] = useState<Date | null>(null)
  const [useCustomDateTime, setUseCustomDateTime] = useState(false)

  const committeeType = tabValue === 0 ? CommitteeType.Screening : CommitteeType.MedicalCommission
  const floor = floorTab === 0 ? CommitteeFloor.Commission1 : floorTab === 1 ? CommitteeFloor.Commission2 : CommitteeFloor.Commission3

  // Получение расписания для календарных видов
  const { data: schedule, isLoading: isLoadingSchedule } = useQuery({
    queryKey: ['committee-schedule', committeeType, floor, viewMode, selectedDate],
    queryFn: () => {
      let startDate: Date
      let endDate: Date

      if (viewMode === 'table') {
        // Для таблицы загружаем данные за месяц для удобства
        startDate = startOfMonth(selectedDate)
        endDate = endOfMonth(selectedDate)
      } else if (viewMode === 'day') {
        startDate = new Date(selectedDate)
        startDate.setHours(0, 0, 0, 0)
        endDate = new Date(selectedDate)
        endDate.setHours(23, 59, 59, 999)
      } else if (viewMode === 'week') {
        startDate = startOfWeek(selectedDate, { weekStartsOn: 1 })
        endDate = endOfWeek(selectedDate, { weekStartsOn: 1 })
      } else if (viewMode === 'month') {
        startDate = startOfMonth(selectedDate)
        endDate = endOfMonth(selectedDate)
      } else {
        return Promise.resolve([])
      }

      return socialMonitoringService.getSchedule({
        committeeType,
        floor,
        startDate,
        endDate,
      })
    },
    enabled: viewMode !== 'slots',
  })

  // Получение слотов для режима слотов
  const { data: slots, isLoading: isLoadingSlots } = useQuery({
    queryKey: ['committee-slots', committeeType, floor, selectedDate],
    queryFn: () =>
      socialMonitoringService.getAvailableSlots(committeeType, floor, selectedDate),
    enabled: viewMode === 'slots' && !!selectedDate,
  })

  // Получение списка звонков для выбора
  const { data: callRecordsData } = useQuery({
    queryKey: ['call-records-for-booking', page],
    queryFn: () =>
      socialMonitoringService.getCallRecords({
        page: 1,
        pageSize: 100,
        search: '',
      }),
  })

  const callRecords = callRecordsData?.data || []

  // Фильтрация данных для таблицы
  const filteredSchedule = React.useMemo(() => {
    if (!schedule) return []
    
    let filtered = [...schedule]
    
    // Фильтр по статусу
    if (statusFilter !== 'all') {
      filtered = filtered.filter(apt => apt.status === statusFilter)
    }
    
    // Фильтр по поиску
    if (searchTerm) {
      const searchLower = searchTerm.toLowerCase()
      filtered = filtered.filter(apt => {
        const name = getPersonName(apt).toLowerCase()
        const phone = getPersonPhone(apt).toLowerCase()
        const callNumber = apt.callRecord?.callNumber?.toLowerCase() || ''
        return name.includes(searchLower) || phone.includes(searchLower) || callNumber.includes(searchLower)
      })
    }
    
    // Сортировка по дате
    return filtered.sort((a, b) => 
      new Date(a.scheduledDateTime).getTime() - new Date(b.scheduledDateTime).getTime()
    )
  }, [schedule, statusFilter, searchTerm])

  const bookMutation = useMutation({
    mutationFn: (dto: BookCommitteeDto) => {
      if (committeeType === CommitteeType.Screening) {
        return socialMonitoringService.bookScreening(dto)
      } else {
        return socialMonitoringService.bookMedicalCommission(dto)
      }
    },
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['committee-slots'] })
      queryClient.invalidateQueries({ queryKey: ['committee-schedule'] })
      queryClient.invalidateQueries({ queryKey: ['call-records'] })
      handleCloseDialog()
    },
  })

  const updateMutation = useMutation({
    mutationFn: ({ id, dto }: { id: string; dto: socialMonitoringService.UpdateCommitteeAppointmentDto }) =>
      socialMonitoringService.updateAppointment(id, dto),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['committee-slots'] })
      queryClient.invalidateQueries({ queryKey: ['committee-schedule'] })
      queryClient.invalidateQueries({ queryKey: ['call-records'] })
      setEditDialogOpen(false)
      setViewDialogOpen(false)
    },
  })

  const handleBookSlot = (slot: TimeSlot) => {
    if (!slot.isAvailable) {
      if (slot.existingAppointment) {
        setSelectedAppointment(slot.existingAppointment)
        setViewDialogOpen(true)
      }
      return
    }
    setSelectedSlot(slot)
    setUseCustomDateTime(false)
    setCustomDateTime(null)
    setBookDialogOpen(true)
  }

  const handleCreateCustomBooking = () => {
    setSelectedSlot(null)
    setUseCustomDateTime(true)
    setCustomDateTime(new Date())
    setBookDialogOpen(true)
  }

  const handleConfirmBooking = () => {
    if (!selectedCallRecord) return

    let scheduledDateTime: string

    if (useCustomDateTime && customDateTime) {
      scheduledDateTime = customDateTime.toISOString()
    } else if (selectedSlot) {
      scheduledDateTime = selectedSlot.startTime
    } else {
      return
    }

    const dto: BookCommitteeDto = {
      callRecordId: selectedCallRecord.id,
      floor,
      scheduledDateTime,
    }

    bookMutation.mutate(dto)
  }

  const handleCloseDialog = () => {
    setBookDialogOpen(false)
    setViewDialogOpen(false)
    setSelectedSlot(null)
    setSelectedAppointment(null)
    setSelectedCallRecord(null)
    setCustomDateTime(null)
    setUseCustomDateTime(false)
  }

  // Получить имя человека из записи
  const getPersonName = (appointment: CommitteeAppointment | undefined): string => {
    if (!appointment) return ''
    if (appointment.patient?.fullName) return appointment.patient.fullName
    if (appointment.callRecord) {
      return `${appointment.callRecord.lastName} ${appointment.callRecord.firstName} ${appointment.callRecord.middleName || ''}`.trim()
    }
    return 'Не указано'
  }

  // Получить телефон из записи
  const getPersonPhone = (appointment: CommitteeAppointment | undefined): string => {
    if (!appointment) return ''
    if (appointment.callRecord?.phone) return appointment.callRecord.phone
    return ''
  }

  // Рендер табличного вида (основной)
  const renderTableView = () => {
    return (
      <Box>
        {/* Фильтры и поиск */}
        <Stack direction="row" spacing={2} sx={{ mb: 2 }} alignItems="center" flexWrap="wrap">
          <TextField
            size="small"
            placeholder="Поиск по ФИО, телефону, номеру звонка..."
            value={searchTerm}
            onChange={(e) => setSearchTerm(e.target.value)}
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
              onChange={(e) => setStatusFilter(e.target.value as CommitteeAppointmentStatus | 'all')}
            >
              <MenuItem value="all">Все</MenuItem>
              <MenuItem value={CommitteeAppointmentStatus.Scheduled}>Запланировано</MenuItem>
              <MenuItem value={CommitteeAppointmentStatus.InProgress}>В процессе</MenuItem>
              <MenuItem value={CommitteeAppointmentStatus.Completed}>Завершено</MenuItem>
              <MenuItem value={CommitteeAppointmentStatus.Cancelled}>Отменено</MenuItem>
              <MenuItem value={CommitteeAppointmentStatus.NoShow}>Не явился</MenuItem>
            </Select>
          </FormControl>
          <Box sx={{ flexGrow: 1 }} />
          <Typography variant="body2" color="text.secondary">
            Всего записей: {filteredSchedule.length}
          </Typography>
        </Stack>

        {/* Таблица */}
        <TableContainer>
          <Table stickyHeader>
            <TableHead>
              <TableRow>
                <TableCell sx={{ fontWeight: 'bold', minWidth: 120 }}>Дата и время</TableCell>
                <TableCell sx={{ fontWeight: 'bold', minWidth: 200 }}>Пациент</TableCell>
                <TableCell sx={{ fontWeight: 'bold', minWidth: 150 }}>Телефон</TableCell>
                <TableCell sx={{ fontWeight: 'bold', minWidth: 120 }}>Номер звонка</TableCell>
                <TableCell sx={{ fontWeight: 'bold', minWidth: 100 }}>Комиссия</TableCell>
                <TableCell sx={{ fontWeight: 'bold', minWidth: 120 }}>Статус</TableCell>
                <TableCell sx={{ fontWeight: 'bold', minWidth: 100 }}>Результат</TableCell>
                <TableCell sx={{ fontWeight: 'bold', minWidth: 150 }}>Действия</TableCell>
              </TableRow>
            </TableHead>
            <TableBody>
              {isLoadingSchedule ? (
                <TableRow>
                  <TableCell colSpan={8} align="center" sx={{ py: 4 }}>
                    <LoadingSpinner />
                  </TableCell>
                </TableRow>
              ) : filteredSchedule.length === 0 ? (
                <TableRow>
                  <TableCell colSpan={8} align="center" sx={{ py: 4 }}>
                    <Typography color="text.secondary">
                      {searchTerm || statusFilter !== 'all' ? 'Записи не найдены' : 'Нет записей на выбранный период'}
                    </Typography>
                  </TableCell>
                </TableRow>
              ) : (
                filteredSchedule.map((appointment) => (
                  <TableRow key={appointment.id} hover>
                    <TableCell>
                      <Typography variant="body2" fontWeight="medium">
                        {format(parseISO(appointment.scheduledDateTime), 'dd.MM.yyyy', { locale: ru })}
                      </Typography>
                      <Typography variant="caption" color="text.secondary">
                        {format(parseISO(appointment.scheduledDateTime), 'HH:mm', { locale: ru })}
                      </Typography>
                    </TableCell>
                    <TableCell>
                      <Stack direction="row" alignItems="center" spacing={1}>
                        <Avatar sx={{ width: 32, height: 32, bgcolor: 'primary.main' }}>
                          {getPersonName(appointment).charAt(0).toUpperCase()}
                        </Avatar>
                        <Box>
                          <Typography variant="body2" fontWeight="medium">
                            {getPersonName(appointment)}
                          </Typography>
                          {appointment.patient && (
                            <Chip
                              label="ЭМК"
                              size="small"
                              color="success"
                              sx={{ height: 18, fontSize: '0.65rem', mt: 0.5 }}
                            />
                          )}
                        </Box>
                      </Stack>
                    </TableCell>
                    <TableCell>
                      {getPersonPhone(appointment) ? (
                        <Stack direction="row" alignItems="center" spacing={0.5}>
                          <PhoneIcon fontSize="small" color="action" />
                          <Typography variant="body2">{getPersonPhone(appointment)}</Typography>
                        </Stack>
                      ) : (
                        <Typography variant="body2" color="text.secondary">-</Typography>
                      )}
                    </TableCell>
                    <TableCell>
                      {appointment.callRecord?.callNumber ? (
                        <Typography variant="body2">{appointment.callRecord.callNumber}</Typography>
                      ) : (
                        <Typography variant="body2" color="text.secondary">-</Typography>
                      )}
                    </TableCell>
                    <TableCell>
                      <Chip
                        label={
                          appointment.floor === CommitteeFloor.Commission1
                            ? '1 комиссия'
                            : appointment.floor === CommitteeFloor.Commission2
                            ? '2 комиссия'
                            : '3 комиссия'
                        }
                        size="small"
                        color="info"
                      />
                    </TableCell>
                    <TableCell>
                      <Chip
                        label={
                          appointment.status === CommitteeAppointmentStatus.Scheduled
                            ? 'Запланировано'
                            : appointment.status === CommitteeAppointmentStatus.InProgress
                            ? 'В процессе'
                            : appointment.status === CommitteeAppointmentStatus.Completed
                            ? 'Завершено'
                            : appointment.status === CommitteeAppointmentStatus.Cancelled
                            ? 'Отменено'
                            : 'Не явился'
                        }
                        size="small"
                        color={
                          appointment.status === CommitteeAppointmentStatus.Scheduled
                            ? 'primary'
                            : appointment.status === CommitteeAppointmentStatus.InProgress
                            ? 'warning'
                            : appointment.status === CommitteeAppointmentStatus.Completed
                            ? 'success'
                            : appointment.status === CommitteeAppointmentStatus.Cancelled
                            ? 'error'
                            : 'default'
                        }
                      />
                    </TableCell>
                    <TableCell>
                      {appointment.isPassed !== null && (
                        <Chip
                          label={appointment.isPassed ? 'Прошёл' : 'Отклонён'}
                          size="small"
                          color={appointment.isPassed ? 'success' : 'error'}
                        />
                      )}
                      {appointment.isPassed === null && appointment.status === CommitteeAppointmentStatus.Completed && (
                        <Typography variant="caption" color="text.secondary">
                          Не указано
                        </Typography>
                      )}
                    </TableCell>
                    <TableCell>
                      <Stack direction="row" spacing={0.5}>
                        <Tooltip title="Просмотр">
                          <IconButton
                            size="small"
                            color="info"
                            onClick={() => {
                              setSelectedAppointment(appointment)
                              setViewDialogOpen(true)
                            }}
                          >
                            <InfoIcon fontSize="small" />
                          </IconButton>
                        </Tooltip>
                        <Tooltip title="Редактировать">
                          <IconButton
                            size="small"
                            color="primary"
                            onClick={() => {
                              setSelectedAppointment(appointment)
                              setEditDialogOpen(true)
                            }}
                          >
                            <EditIcon fontSize="small" />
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
      </Box>
    )
  }

  // Рендер вида "День"
  const renderDayView = () => {
    const dayAppointments = schedule?.filter((apt) =>
      isSameDay(parseISO(apt.scheduledDateTime), selectedDate)
    ) || []

    const hours = Array.from({ length: 24 }, (_, i) => i)

    return (
      <Paper sx={{ p: 2 }}>
        <Typography variant="h6" gutterBottom>
          {format(selectedDate, 'dd MMMM yyyy', { locale: ru })}
        </Typography>
        <TableContainer>
          <Table size="small">
            <TableHead>
              <TableRow>
                <TableCell sx={{ width: 100 }}>Время</TableCell>
                <TableCell>Пациент</TableCell>
                <TableCell>Контакт</TableCell>
                <TableCell>Статус</TableCell>
                <TableCell>Действия</TableCell>
              </TableRow>
            </TableHead>
            <TableBody>
              {dayAppointments.length === 0 ? (
                <TableRow>
                  <TableCell colSpan={5} align="center" sx={{ py: 4 }}>
                    <Typography color="text.secondary">Нет записей на этот день</Typography>
                  </TableCell>
                </TableRow>
              ) : (
                dayAppointments
                  .sort((a, b) => 
                    new Date(a.scheduledDateTime).getTime() - new Date(b.scheduledDateTime).getTime()
                  )
                  .map((appointment) => (
                    <TableRow key={appointment.id} hover>
                      <TableCell>
                        <Typography variant="body2" fontWeight="bold">
                          {format(parseISO(appointment.scheduledDateTime), 'HH:mm', { locale: ru })}
                        </Typography>
                      </TableCell>
                      <TableCell>
                        <Stack direction="row" alignItems="center" spacing={1}>
                          <Avatar sx={{ width: 32, height: 32, bgcolor: 'primary.main' }}>
                            {getPersonName(appointment).charAt(0).toUpperCase()}
                          </Avatar>
                          <Box>
                            <Typography variant="body2" fontWeight="medium">
                              {getPersonName(appointment)}
                            </Typography>
                            {appointment.callRecord?.callNumber && (
                              <Typography variant="caption" color="text.secondary">
                                {appointment.callRecord.callNumber}
                              </Typography>
                            )}
                          </Box>
                        </Stack>
                      </TableCell>
                      <TableCell>
                        {getPersonPhone(appointment) && (
                          <Stack direction="row" alignItems="center" spacing={0.5}>
                            <PhoneIcon fontSize="small" color="action" />
                            <Typography variant="body2">{getPersonPhone(appointment)}</Typography>
                          </Stack>
                        )}
                      </TableCell>
                      <TableCell>
                        <Chip
                          label={
                            appointment.status === 0
                              ? 'Запланировано'
                              : appointment.status === 1
                              ? 'В процессе'
                              : appointment.status === 2
                              ? 'Завершено'
                              : appointment.status === 3
                              ? 'Отменено'
                              : 'Не явился'
                          }
                          size="small"
                          color={
                            appointment.status === 0
                              ? 'primary'
                              : appointment.status === 1
                              ? 'warning'
                              : appointment.status === 2
                              ? 'success'
                              : appointment.status === 3
                              ? 'error'
                              : 'default'
                          }
                        />
                      </TableCell>
                      <TableCell>
                        <IconButton
                          size="small"
                          onClick={() => {
                            setSelectedAppointment(appointment)
                            setViewDialogOpen(true)
                          }}
                        >
                          <InfoIcon fontSize="small" />
                        </IconButton>
                      </TableCell>
                    </TableRow>
                  ))
              )}
            </TableBody>
          </Table>
        </TableContainer>
      </Paper>
    )
  }

  // Рендер вида "Неделя"
  const renderWeekView = () => {
    const weekStart = startOfWeek(selectedDate, { weekStartsOn: 1 })
    const weekEnd = endOfWeek(selectedDate, { weekStartsOn: 1 })
    const weekDays = eachDayOfInterval({ start: weekStart, end: weekEnd })

    const hours = Array.from({ length: 12 }, (_, i) => i + 8) // С 8 до 19

    return (
      <Paper sx={{ p: 2 }}>
        <Typography variant="h6" gutterBottom>
          Неделя {format(weekStart, 'dd MMM', { locale: ru })} - {format(weekEnd, 'dd MMM yyyy', { locale: ru })}
        </Typography>
        <TableContainer>
          <Table size="small" stickyHeader>
            <TableHead>
              <TableRow>
                <TableCell sx={{ width: 80 }}>Время</TableCell>
                {weekDays.map((day) => (
                  <TableCell key={day.toISOString()} align="center" sx={{ minWidth: 150 }}>
                    <Stack alignItems="center">
                      <Typography variant="body2" fontWeight="bold">
                        {format(day, 'EEE', { locale: ru })}
                      </Typography>
                      <Typography
                        variant="caption"
                        color={isToday(day) ? 'primary' : 'text.secondary'}
                      >
                        {format(day, 'dd.MM')}
                      </Typography>
                    </Stack>
                  </TableCell>
                ))}
              </TableRow>
            </TableHead>
            <TableBody>
              {hours.map((hour) => (
                <TableRow key={hour}>
                  <TableCell sx={{ fontWeight: 'bold' }}>
                    {hour}:00
                  </TableCell>
                  {weekDays.map((day) => {
                    const dayAppointments = schedule?.filter(
                      (apt) =>
                        isSameDay(parseISO(apt.scheduledDateTime), day) &&
                        parseISO(apt.scheduledDateTime).getHours() === hour
                    ) || []

                    return (
                      <TableCell key={day.toISOString()} sx={{ p: 0.5, verticalAlign: 'top' }}>
                        <Stack spacing={0.5}>
                          {dayAppointments.map((appointment) => (
                            <Card
                              key={appointment.id}
                              sx={{
                                cursor: 'pointer',
                                bgcolor: appointment.status === 0 ? 'primary.light' : appointment.status === 2 ? 'success.light' : 'warning.light',
                                '&:hover': { boxShadow: 2 },
                              }}
                              onClick={() => {
                                setSelectedAppointment(appointment)
                                setViewDialogOpen(true)
                              }}
                              onDoubleClick={() => {
                                setSelectedAppointment(appointment)
                                setEditDialogOpen(true)
                              }}
                            >
                              <CardContent sx={{ p: 1, '&:last-child': { pb: 1 } }}>
                                <Typography variant="caption" fontWeight="bold" display="block">
                                  {format(parseISO(appointment.scheduledDateTime), 'HH:mm')}
                                </Typography>
                                <Typography variant="caption" noWrap display="block">
                                  {getPersonName(appointment).split(' ')[0]} {getPersonName(appointment).split(' ')[1]}
                                </Typography>
                              </CardContent>
                            </Card>
                          ))}
                        </Stack>
                      </TableCell>
                    )
                  })}
                </TableRow>
              ))}
            </TableBody>
          </Table>
        </TableContainer>
      </Paper>
    )
  }

  // Рендер вида "Месяц"
  const renderMonthView = () => {
    const monthStart = startOfMonth(selectedDate)
    const monthEnd = endOfMonth(selectedDate)
    const monthDays = eachDayOfInterval({ start: monthStart, end: monthEnd })

    // Получить первый день недели месяца
    const firstDayOfWeek = monthStart.getDay() === 0 ? 6 : monthStart.getDay() - 1

    // Создать массив дней для отображения (включая пустые ячейки в начале)
    const calendarDays: (Date | null)[] = [
      ...Array(firstDayOfWeek).fill(null),
      ...monthDays,
    ]

    const weekDays = ['Пн', 'Вт', 'Ср', 'Чт', 'Пт', 'Сб', 'Вс']

    return (
      <Paper sx={{ p: 2 }}>
        <Typography variant="h6" gutterBottom>
          {format(selectedDate, 'LLLL yyyy', { locale: ru })}
        </Typography>
        <Grid container>
          {/* Заголовки дней недели */}
          {weekDays.map((day) => (
            <Grid item xs key={day} sx={{ textAlign: 'center', py: 1, borderBottom: 1, borderColor: 'divider' }}>
              <Typography variant="body2" fontWeight="bold">
                {day}
              </Typography>
            </Grid>
          ))}

          {/* Дни месяца */}
          {calendarDays.map((day, index) => {
            if (!day) {
              return <Grid item xs key={`empty-${index}`} sx={{ minHeight: 100, border: 1, borderColor: 'divider' }} />
            }

            const dayAppointments = schedule?.filter((apt) =>
              isSameDay(parseISO(apt.scheduledDateTime), day)
            ) || []

            return (
              <Grid
                item
                xs
                key={day.toISOString()}
                sx={{
                  minHeight: 100,
                  border: 1,
                  borderColor: 'divider',
                  p: 0.5,
                  bgcolor: isToday(day) ? 'action.selected' : 'background.paper',
                }}
              >
                <Typography
                  variant="caption"
                  color={isToday(day) ? 'primary' : 'text.secondary'}
                  fontWeight={isToday(day) ? 'bold' : 'normal'}
                >
                  {format(day, 'd')}
                </Typography>
                <Stack spacing={0.25} sx={{ mt: 0.5 }}>
                  {dayAppointments.slice(0, 3).map((appointment) => (
                    <Chip
                      key={appointment.id}
                      label={`${format(parseISO(appointment.scheduledDateTime), 'HH:mm')} ${getPersonName(appointment).split(' ')[0]}`}
                      size="small"
                      sx={{
                        fontSize: '0.65rem',
                        height: 20,
                        cursor: 'pointer',
                        borderLeft: `3px solid ${
                          appointment.status === 0
                            ? '#1976d2'
                            : appointment.status === 2
                            ? '#2e7d32'
                            : '#ed6c02'
                        }`,
                      }}
                      onClick={() => {
                        setSelectedAppointment(appointment)
                        setViewDialogOpen(true)
                      }}
                      onDoubleClick={() => {
                        setSelectedAppointment(appointment)
                        setEditDialogOpen(true)
                      }}
                    />
                  ))}
                  {dayAppointments.length > 3 && (
                    <Typography variant="caption" color="text.secondary">
                      +{dayAppointments.length - 3} еще
                    </Typography>
                  )}
                </Stack>
              </Grid>
            )
          })}
        </Grid>
      </Paper>
    )
  }

  // Рендер вида "Слоты"
  const renderSlotsView = () => {
    return (
      <Grid container spacing={2}>
        {slots?.map((slot, index) => {
          const personName = slot.existingAppointment ? getPersonName(slot.existingAppointment) : ''
          const personPhone = slot.existingAppointment ? getPersonPhone(slot.existingAppointment) : ''

          return (
            <Grid item xs={12} sm={6} md={4} lg={3} key={index}>
              <Card
                sx={{
                  cursor: 'pointer',
                  opacity: slot.isAvailable ? 1 : 0.8,
                  bgcolor: slot.isAvailable ? 'background.paper' : 'grey.100',
                  border: slot.isAvailable ? 1 : 2,
                  borderColor: slot.isAvailable ? 'divider' : 'warning.main',
                  '&:hover': { boxShadow: 4 },
                }}
                onClick={() => handleBookSlot(slot)}
              >
                <CardContent>
                  <Stack spacing={1}>
                    <Stack direction="row" justifyContent="space-between" alignItems="center">
                      <Typography variant="body1" fontWeight="bold">
                        {format(new Date(slot.startTime), 'HH:mm', { locale: ru })}
                      </Typography>
                      <Chip
                        label={slot.isAvailable ? 'Свободно' : 'Занято'}
                        color={slot.isAvailable ? 'success' : 'warning'}
                        size="small"
                      />
                    </Stack>
                    {slot.existingAppointment && (
                      <Box>
                        <Stack direction="row" alignItems="center" spacing={1} sx={{ mb: 0.5 }}>
                          <PersonIcon fontSize="small" color="action" />
                          <Typography variant="body2" fontWeight="medium" noWrap>
                            {personName}
                          </Typography>
                        </Stack>
                        {personPhone && (
                          <Stack direction="row" alignItems="center" spacing={1}>
                            <PhoneIcon fontSize="small" color="action" />
                            <Typography variant="caption" color="text.secondary">
                              {personPhone}
                            </Typography>
                          </Stack>
                        )}
                        {slot.existingAppointment.callRecord?.callNumber && (
                          <Typography variant="caption" color="text.secondary" display="block">
                            {slot.existingAppointment.callRecord.callNumber}
                          </Typography>
                        )}
                      </Box>
                    )}
                  </Stack>
                </CardContent>
              </Card>
            </Grid>
          )
        })}
      </Grid>
    )
  }

  if ((viewMode === 'slots' && isLoadingSlots) || (viewMode !== 'slots' && isLoadingSchedule))
    return <LoadingSpinner />

  return (
    <Box>
      {/* Шапка с контролами */}
      <Paper sx={{ p: 2, mb: 2 }}>
        <Stack spacing={2}>
          <Stack direction="row" spacing={2} alignItems="center" flexWrap="wrap">
            <Typography variant="h6">Расписание комиссий</Typography>
            <Box sx={{ flexGrow: 1 }} />
            <Stack direction="row" spacing={1}>
              <Tooltip title="Таблица">
                <IconButton
                  size="small"
                  color={viewMode === 'table' ? 'primary' : 'default'}
                  onClick={() => setViewMode('table')}
                >
                  <TableChartIcon />
                </IconButton>
              </Tooltip>
              <Tooltip title="День">
                <IconButton
                  size="small"
                  color={viewMode === 'day' ? 'primary' : 'default'}
                  onClick={() => setViewMode('day')}
                >
                  <ViewDayIcon />
                </IconButton>
              </Tooltip>
              <Tooltip title="Неделя">
                <IconButton
                  size="small"
                  color={viewMode === 'week' ? 'primary' : 'default'}
                  onClick={() => setViewMode('week')}
                >
                  <ViewWeekIcon />
                </IconButton>
              </Tooltip>
              <Tooltip title="Месяц">
                <IconButton
                  size="small"
                  color={viewMode === 'month' ? 'primary' : 'default'}
                  onClick={() => setViewMode('month')}
                >
                  <CalendarViewMonthIcon />
                </IconButton>
              </Tooltip>
              <Tooltip title="Слоты">
                <IconButton
                  size="small"
                  color={viewMode === 'slots' ? 'primary' : 'default'}
                  onClick={() => setViewMode('slots')}
                >
                  <CalendarTodayIcon />
                </IconButton>
              </Tooltip>
            </Stack>
            <LocalizationProvider dateAdapter={AdapterDateFns} adapterLocale={ru}>
              <DatePicker
                label="Выберите дату"
                value={selectedDate}
                onChange={(date) => date && setSelectedDate(date)}
                slotProps={{ textField: { size: 'small', sx: { width: 200 } } }}
              />
            </LocalizationProvider>
            {viewMode !== 'month' && (
              <Stack direction="row" spacing={1}>
                <IconButton
                  size="small"
                  onClick={() => setSelectedDate(viewMode === 'day' ? subDays(selectedDate, 1) : subDays(selectedDate, 7))}
                >
                  ←
                </IconButton>
                <Button size="small" onClick={() => setSelectedDate(new Date())}>
                  Сегодня
                </Button>
                <IconButton
                  size="small"
                  onClick={() => setSelectedDate(viewMode === 'day' ? addDays(selectedDate, 1) : addDays(selectedDate, 7))}
                >
                  →
                </IconButton>
              </Stack>
            )}
            <Button variant="contained" startIcon={<AddIcon />} onClick={handleCreateCustomBooking}>
              Создать запись
            </Button>
          </Stack>

          {/* Табы типа комиссии и комиссий */}
          <Stack direction="row" spacing={2}>
            <Tabs value={tabValue} onChange={(_, v) => setTabValue(v)}>
              <Tab label="Отборочная комиссия (ОК)" />
              <Tab label="Врачебная комиссия (ВК)" />
            </Tabs>
            <Divider orientation="vertical" flexItem />
            <Tabs value={floorTab} onChange={(_, v) => setFloorTab(v)}>
              <Tab label="1 комиссия" />
              <Tab label="2 комиссия" />
              <Tab label="3 комиссия" />
            </Tabs>
          </Stack>
        </Stack>
      </Paper>

      {/* Основной контент */}
      <Paper sx={{ p: 2 }}>
        {viewMode === 'table' && renderTableView()}
        {viewMode === 'day' && renderDayView()}
        {viewMode === 'week' && renderWeekView()}
        {viewMode === 'month' && renderMonthView()}
        {viewMode === 'slots' && renderSlotsView()}
      </Paper>

      {/* Диалог записи */}
      <Dialog open={bookDialogOpen} onClose={handleCloseDialog} maxWidth="sm" fullWidth>
        <DialogTitle>
          Запись на {tabValue === 0 ? 'отборочную' : 'врачебную'} комиссию
        </DialogTitle>
        <DialogContent>
          <Box sx={{ pt: 2 }}>
            <Stack spacing={3}>
              {/* Выбор записи звонка */}
              <Autocomplete
                options={callRecords}
                getOptionLabel={(option) =>
                  `${option.callNumber} - ${option.lastName} ${option.firstName}${
                    option.middleName ? ' ' + option.middleName : ''
                  } ${option.phone ? '(' + option.phone + ')' : ''}`
                }
                value={selectedCallRecord}
                onChange={(_, newValue) => setSelectedCallRecord(newValue)}
                renderInput={(params) => (
                  <TextField
                    {...params}
                    label="Выберите запись звонка"
                    required
                    helperText="Начните вводить ФИО или номер звонка для поиска"
                  />
                )}
                renderOption={(props, option) => (
                  <Box component="li" {...props} key={option.id}>
                    <Stack>
                      <Typography variant="body2" fontWeight="bold">
                        {option.callNumber} - {option.lastName} {option.firstName}{' '}
                        {option.middleName || ''}
                      </Typography>
                      <Typography variant="caption" color="text.secondary">
                        {option.phone || 'Телефон не указан'} |{' '}
                        {format(new Date(option.callDateTime), 'dd.MM.yyyy', { locale: ru })}
                      </Typography>
                    </Stack>
                  </Box>
                )}
                filterOptions={(options, { inputValue }) => {
                  const searchLower = inputValue.toLowerCase()
                  return options.filter(
                    (option) =>
                      option.callNumber.toLowerCase().includes(searchLower) ||
                      option.lastName.toLowerCase().includes(searchLower) ||
                      option.firstName.toLowerCase().includes(searchLower) ||
                      (option.middleName || '').toLowerCase().includes(searchLower) ||
                      (option.phone || '').includes(searchLower)
                  )
                }}
                noOptionsText="Записи не найдены"
              />

              {/* Выбор времени */}
              {selectedSlot ? (
                <Alert severity="info">
                  Выбранный слот: {format(new Date(selectedSlot.startTime), 'dd.MM.yyyy HH:mm', { locale: ru })}
                  <br />
                  <Button
                    size="small"
                    onClick={() => {
                      setSelectedSlot(null)
                      setUseCustomDateTime(true)
                      setCustomDateTime(new Date(selectedSlot.startTime))
                    }}
                    sx={{ mt: 1 }}
                  >
                    Изменить время
                  </Button>
                </Alert>
              ) : (
                <LocalizationProvider dateAdapter={AdapterDateFns} adapterLocale={ru}>
                  <DateTimePicker
                    label="Дата и время комиссии"
                    value={customDateTime}
                    onChange={(date) => setCustomDateTime(date)}
                    minDateTime={new Date()}
                    slotProps={{
                      textField: {
                        fullWidth: true,
                        required: true,
                      },
                    }}
                  />
                </LocalizationProvider>
              )}

              {/* Информация о выбранной записи */}
              {selectedCallRecord && (
                <Paper sx={{ p: 2, bgcolor: 'grey.50' }}>
                  <Typography variant="subtitle2" gutterBottom>
                    Информация о записи:
                  </Typography>
                  <Stack spacing={0.5}>
                    <Typography variant="body2">
                      <strong>ФИО:</strong> {selectedCallRecord.lastName} {selectedCallRecord.firstName}{' '}
                      {selectedCallRecord.middleName || ''}
                    </Typography>
                    {selectedCallRecord.phone && (
                      <Typography variant="body2">
                        <strong>Телефон:</strong> {selectedCallRecord.phone}
                      </Typography>
                    )}
                    {selectedCallRecord.address && (
                      <Typography variant="body2">
                        <strong>Адрес:</strong> {selectedCallRecord.address}
                      </Typography>
                    )}
                    <Typography variant="body2">
                      <strong>Дата звонка:</strong>{' '}
                      {format(new Date(selectedCallRecord.callDateTime), 'dd.MM.yyyy HH:mm', { locale: ru })}
                    </Typography>
                    {selectedCallRecord.notes && (
                      <Typography variant="body2">
                        <strong>Примечания:</strong> {selectedCallRecord.notes}
                      </Typography>
                    )}
                  </Stack>
                </Paper>
              )}
            </Stack>
          </Box>
        </DialogContent>
        <DialogActions>
          <Button onClick={handleCloseDialog}>Отмена</Button>
          <Button
            variant="contained"
            onClick={handleConfirmBooking}
            disabled={!selectedCallRecord || (!selectedSlot && !customDateTime) || bookMutation.isLoading}
          >
            {bookMutation.isLoading ? 'Сохранение...' : 'Записать'}
          </Button>
        </DialogActions>
      </Dialog>

      {/* Диалог просмотра записи */}
      <Dialog open={viewDialogOpen} onClose={handleCloseDialog} maxWidth="md" fullWidth>
        <DialogTitle>
          Информация о записи на комиссию
        </DialogTitle>
        <DialogContent>
          {selectedAppointment && (
            <Stack spacing={2} sx={{ pt: 2 }}>
              <Paper sx={{ p: 2, bgcolor: 'grey.50' }}>
                <Typography variant="subtitle2" gutterBottom>
                  Время и статус:
                </Typography>
                <Stack spacing={1}>
                  <Typography variant="body2">
                    <strong>Дата и время:</strong>{' '}
                    {format(parseISO(selectedAppointment.scheduledDateTime), 'dd.MM.yyyy HH:mm', { locale: ru })}
                  </Typography>
                  <Typography variant="body2">
                    <strong>Тип комиссии:</strong>{' '}
                    {selectedAppointment.committeeType === CommitteeType.Screening ? 'Отборочная (ОК)' : 'Врачебная (ВК)'}
                  </Typography>
                  <Typography variant="body2">
                    <strong>Комиссия:</strong> {selectedAppointment.floor === CommitteeFloor.Commission1 ? '1 комиссия' : selectedAppointment.floor === CommitteeFloor.Commission2 ? '2 комиссия' : '3 комиссия'}
                  </Typography>
                  <Chip
                    label={
                      selectedAppointment.status === 0
                        ? 'Запланировано'
                        : selectedAppointment.status === 1
                        ? 'В процессе'
                        : selectedAppointment.status === 2
                        ? 'Завершено'
                        : selectedAppointment.status === 3
                        ? 'Отменено'
                        : 'Не явился'
                    }
                    size="small"
                    color={
                      selectedAppointment.status === 0
                        ? 'primary'
                        : selectedAppointment.status === 1
                        ? 'warning'
                        : selectedAppointment.status === 2
                        ? 'success'
                        : selectedAppointment.status === 3
                        ? 'error'
                        : 'default'
                    }
                    sx={{ width: 'fit-content' }}
                  />
                      {/* Предложение создать ЭМК после успешной ОК */}
                      {selectedAppointment.committeeType === CommitteeType.Screening &&
                        selectedAppointment.status === CommitteeAppointmentStatus.Completed &&
                        selectedAppointment.isPassed === true &&
                        !selectedAppointment.patient && selectedAppointment.callRecord && (
                          <Stack direction="row" spacing={1} sx={{ pt: 1 }}>
                            <Button
                              size="small"
                              variant="contained"
                              onClick={async () => {
                                try {
                                  await socialMonitoringService.createPatientFromCall(selectedAppointment.callRecord!.id)
                                  // Обновляем данные
                                  queryClient.invalidateQueries({ queryKey: ['committee-schedule'] })
                                  queryClient.invalidateQueries({ queryKey: ['call-records'] })
                                } catch (e) {
                                  // no-op; можно показать snackbar
                                }
                              }}
                            >
                              Создать ЭМК из звонка
                            </Button>
                          </Stack>
                        )}
                </Stack>
              </Paper>

              {selectedAppointment.callRecord && (
                <Paper sx={{ p: 2, bgcolor: 'grey.50' }}>
                  <Typography variant="subtitle2" gutterBottom>
                    Информация о пациенте:
                  </Typography>
                  <Stack spacing={1}>
                    <Typography variant="body2">
                      <strong>ФИО:</strong> {selectedAppointment.callRecord.lastName}{' '}
                      {selectedAppointment.callRecord.firstName} {selectedAppointment.callRecord.middleName || ''}
                    </Typography>
                    {selectedAppointment.callRecord.phone && (
                      <Typography variant="body2">
                        <strong>Телефон:</strong> {selectedAppointment.callRecord.phone}
                      </Typography>
                    )}
                    {selectedAppointment.callRecord.email && (
                      <Typography variant="body2">
                        <strong>Email:</strong> {selectedAppointment.callRecord.email}
                      </Typography>
                    )}
                    {selectedAppointment.callRecord.address && (
                      <Typography variant="body2">
                        <strong>Адрес:</strong> {selectedAppointment.callRecord.address}
                      </Typography>
                    )}
                    <Typography variant="body2">
                      <strong>Номер звонка:</strong> {selectedAppointment.callRecord.callNumber}
                    </Typography>
                    {selectedAppointment.callRecord.notes && (
                      <Typography variant="body2">
                        <strong>Примечания:</strong> {selectedAppointment.callRecord.notes}
                      </Typography>
                    )}
                  </Stack>
                </Paper>
              )}

              {selectedAppointment.isPassed !== null && (
                <Paper sx={{ p: 2, bgcolor: selectedAppointment.isPassed ? 'success.light' : 'error.light' }}>
                  <Typography variant="subtitle2" gutterBottom>
                    Результат комиссии:
                  </Typography>
                  <Stack spacing={1}>
                    <Typography variant="body2">
                      <strong>Результат:</strong>{' '}
                      {selectedAppointment.isPassed ? '✅ Прошёл комиссию' : '❌ Отклонён'}
                    </Typography>
                    {selectedAppointment.resultNotes && (
                      <Typography variant="body2">
                        <strong>Примечания:</strong> {selectedAppointment.resultNotes}
                      </Typography>
                    )}
                    {selectedAppointment.resultDate && (
                      <Typography variant="body2">
                        <strong>Дата результата:</strong>{' '}
                        {format(parseISO(selectedAppointment.resultDate), 'dd.MM.yyyy', { locale: ru })}
                      </Typography>
                    )}
                  </Stack>
                </Paper>
              )}
            </Stack>
          )}
        </DialogContent>
        <DialogActions>
          <Button onClick={handleCloseDialog}>Закрыть</Button>
          <Button variant="contained" onClick={() => { setViewDialogOpen(false); setEditDialogOpen(true); }}>
            Редактировать
          </Button>
        </DialogActions>
      </Dialog>

      {/* Диалог редактирования записи */}
      <Dialog open={editDialogOpen} onClose={() => setEditDialogOpen(false)} maxWidth="md" fullWidth>
        <DialogTitle>Редактировать запись на комиссию</DialogTitle>
        <DialogContent>
          {selectedAppointment && (
            <EditAppointmentForm
              appointment={selectedAppointment}
              callRecords={callRecords}
              onSubmit={(dto) => updateMutation.mutate({ id: selectedAppointment.id, dto })}
              onCancel={() => setEditDialogOpen(false)}
              isSubmitting={updateMutation.isLoading}
            />
          )}
        </DialogContent>
      </Dialog>
    </Box>
  )
}

// Компонент формы редактирования записи на комиссию
interface EditAppointmentFormProps {
  appointment: CommitteeAppointment
  callRecords: CallRecord[]
  onSubmit: (dto: socialMonitoringService.UpdateCommitteeAppointmentDto) => void
  onCancel: () => void
  isSubmitting: boolean
}

const EditAppointmentForm = ({ appointment, callRecords, onSubmit, onCancel, isSubmitting }: EditAppointmentFormProps) => {
  const [formData, setFormData] = useState<socialMonitoringService.UpdateCommitteeAppointmentDto>({
    callRecordId: appointment.callRecordId,
    patientId: appointment.patientId,
    committeeType: appointment.committeeType,
    floor: appointment.floor,
    scheduledDateTime: appointment.scheduledDateTime,
    status: appointment.status,
    isPassed: appointment.isPassed,
    resultNotes: appointment.resultNotes,
    resultDate: appointment.resultDate,
  })

  const selectedCallRecord = callRecords.find(cr => cr.id === formData.callRecordId)

  const handleSubmit = (e: React.FormEvent) => {
    e.preventDefault()
    onSubmit(formData)
  }

  return (
    <form onSubmit={handleSubmit}>
      <Stack spacing={3} sx={{ pt: 2 }}>
        <Autocomplete
          options={callRecords}
          getOptionLabel={(option) =>
            `${option.callNumber} - ${option.lastName} ${option.firstName}${option.middleName ? ' ' + option.middleName : ''} ${option.phone ? '(' + option.phone + ')' : ''}`
          }
          value={selectedCallRecord || null}
          onChange={(_, newValue) => setFormData(prev => ({ ...prev, callRecordId: newValue?.id }))}
          renderInput={(params) => (
            <TextField {...params} label="Запись звонка" required />
          )}
        />

        <FormControl fullWidth>
          <InputLabel>Тип комиссии</InputLabel>
          <Select
            value={formData.committeeType}
            label="Тип комиссии"
            onChange={(e) => setFormData(prev => ({ ...prev, committeeType: Number(e.target.value) as CommitteeType }))}
          >
            <MenuItem value={CommitteeType.Screening}>Отборочная комиссия (ОК)</MenuItem>
            <MenuItem value={CommitteeType.MedicalCommission}>Врачебная комиссия (ВК)</MenuItem>
          </Select>
        </FormControl>

        <FormControl fullWidth>
          <InputLabel>Комиссия</InputLabel>
          <Select
            value={formData.floor}
            label="Комиссия"
            onChange={(e) => setFormData(prev => ({ ...prev, floor: Number(e.target.value) as CommitteeFloor }))}
          >
            <MenuItem value={CommitteeFloor.Commission1}>1 комиссия</MenuItem>
            <MenuItem value={CommitteeFloor.Commission2}>2 комиссия</MenuItem>
            <MenuItem value={CommitteeFloor.Commission3}>3 комиссия</MenuItem>
          </Select>
        </FormControl>

        <LocalizationProvider dateAdapter={AdapterDateFns} adapterLocale={ru}>
          <DateTimePicker
            label="Дата и время"
            value={formData.scheduledDateTime ? new Date(formData.scheduledDateTime) : null}
            onChange={(date) => setFormData(prev => ({ ...prev, scheduledDateTime: date?.toISOString() }))}
            slotProps={{ textField: { fullWidth: true, required: true } }}
          />
        </LocalizationProvider>

        <FormControl fullWidth>
          <InputLabel>Статус</InputLabel>
          <Select
            value={formData.status}
            label="Статус"
            onChange={(e) => setFormData(prev => ({ ...prev, status: Number(e.target.value) as CommitteeAppointmentStatus }))}
          >
            <MenuItem value={0}>Запланировано</MenuItem>
            <MenuItem value={1}>В процессе</MenuItem>
            <MenuItem value={2}>Завершено</MenuItem>
            <MenuItem value={3}>Отменено</MenuItem>
            <MenuItem value={4}>Не явился</MenuItem>
          </Select>
        </FormControl>

        {formData.status === 2 && (
          <>
            <FormControl fullWidth>
              <InputLabel>Результат</InputLabel>
              <Select
                value={formData.isPassed === true ? 'passed' : formData.isPassed === false ? 'rejected' : ''}
                label="Результат"
                onChange={(e) => setFormData(prev => ({ 
                  ...prev, 
                  isPassed: e.target.value === 'passed' ? true : e.target.value === 'rejected' ? false : undefined 
                }))}
              >
                <MenuItem value="">Не указано</MenuItem>
                <MenuItem value="passed">Прошёл</MenuItem>
                <MenuItem value="rejected">Отклонён</MenuItem>
              </Select>
            </FormControl>

            <TextField
              fullWidth
              label="Примечания к результату"
              multiline
              rows={3}
              value={formData.resultNotes || ''}
              onChange={(e) => setFormData(prev => ({ ...prev, resultNotes: e.target.value }))}
            />

            <LocalizationProvider dateAdapter={AdapterDateFns} adapterLocale={ru}>
              <DatePicker
                label="Дата результата"
                value={formData.resultDate ? new Date(formData.resultDate) : null}
                onChange={(date) => setFormData(prev => ({ ...prev, resultDate: date?.toISOString() }))}
                slotProps={{ textField: { fullWidth: true } }}
              />
            </LocalizationProvider>
          </>
        )}
      </Stack>
      <DialogActions sx={{ mt: 3 }}>
        <Button onClick={onCancel}>Отмена</Button>
        <Button type="submit" variant="contained" disabled={isSubmitting}>
          {isSubmitting ? 'Сохранение...' : 'Сохранить'}
        </Button>
      </DialogActions>
    </form>
  )
}
