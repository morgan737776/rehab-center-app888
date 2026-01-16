import { useState, useMemo, useEffect } from 'react'
import {
  Dialog,
  DialogTitle,
  DialogContent,
  DialogActions,
  Button,
  FormControl,
  InputLabel,
  Select,
  MenuItem,
  TextField,
  Box,
  Typography,
  Divider,
  RadioGroup,
  FormControlLabel,
  Radio,
  FormLabel,
  Checkbox,
  Grid,
  Chip,
  Autocomplete,
  Tabs,
  Tab,
  Slider,
} from '@mui/material'
import { DatePicker } from '@mui/x-date-pickers'
import { LocalizationProvider } from '@mui/x-date-pickers/LocalizationProvider'
import { AdapterDateFns } from '@mui/x-date-pickers/AdapterDateFns'
import { ru } from 'date-fns/locale'
import PrintIcon from '@mui/icons-material/Print'
import { AppointmentDto } from '@/services/appointments.service'

export type PrintScope = 'day' | 'week' | 'month' | 'patient' | 'staff'
export type PrintLayout = 'detailed' | 'compact' | 'table'

interface PrintScheduleDialogProps {
  open: boolean
  onClose: () => void
  onPrint: (options: PrintOptions) => void
  appointments: AppointmentDto[]
  staff?: any[]
  patients?: any[]
  currentDate: Date
  currentView: 'day' | 'week' | 'month' | 'staff' | 'resources'
  // Текущие фильтры со страницы
  currentFilters?: {
    staffIds?: string[]
    patientIds?: string[]
    serviceIds?: string[]
    resourceIds?: string[]
    status?: string
    searchQuery?: string
  }
}

export interface PrintOptions {
  scope: PrintScope
  layout: PrintLayout
  patientId?: string
  staffId?: string
  startDate: Date
  endDate: Date
  includeCompleted: boolean
  includeCancelled: boolean
  showNotes: boolean
  showResources: boolean
  groupBy: 'time' | 'staff' | 'patient' | 'service'
  title?: string
  // Новые опции для расширенной печати
  pageSize: 'A4' | 'Letter' | 'Legal'
  orientation: 'portrait' | 'landscape'
  margins: {
    top: number
    right: number
    bottom: number
    left: number
  }
  showHeader: boolean
  showFooter: boolean
  headerText?: string
  footerText?: string
  showPageNumbers: boolean
  showDateRange: boolean
  showStatistics: boolean
  fontSize: 'small' | 'medium' | 'large'
  colorMode: 'color' | 'grayscale' | 'bw'
  exportToPDF: boolean
}

export const PrintScheduleDialog = ({
  open,
  onClose,
  onPrint,
  appointments,
  staff = [],
  patients = [],
  currentDate,
  currentView,
  currentFilters,
}: PrintScheduleDialogProps) => {
  // Автоматически определяем область печати на основе текущих фильтров
  const getInitialScope = (): PrintScope => {
    if (currentFilters?.staffIds?.length === 1 && !currentFilters?.patientIds?.length) {
      return 'staff'
    }
    if (currentFilters?.patientIds?.length === 1 && !currentFilters?.staffIds?.length) {
      return 'patient'
    }
    return currentView === 'day' ? 'day' : currentView === 'week' ? 'week' : 'month'
  }

  const [scope, setScope] = useState<PrintScope>(getInitialScope())
  const [layout, setLayout] = useState<PrintLayout>('table')
  const [selectedPatientId, setSelectedPatientId] = useState<string>(
    currentFilters?.patientIds?.[0] || ''
  )
  const [selectedStaffId, setSelectedStaffId] = useState<string>(
    currentFilters?.staffIds?.[0] || ''
  )
  const [searchStaffQuery, setSearchStaffQuery] = useState('')
  const [searchPatientQuery, setSearchPatientQuery] = useState('')
  const [startDate, setStartDate] = useState<Date>(currentDate)
  const [endDate, setEndDate] = useState<Date>(currentDate)
  const [includeCompleted, setIncludeCompleted] = useState(true)
  const [includeCancelled, setIncludeCancelled] = useState(false)
  const [showNotes, setShowNotes] = useState(true)
  const [showResources, setShowResources] = useState(true)
  const [groupBy, setGroupBy] = useState<'time' | 'staff' | 'patient' | 'service'>('time')
  const [title, setTitle] = useState('')
  const [pageSize, setPageSize] = useState<'A4' | 'Letter' | 'Legal'>('A4')
  const [orientation, setOrientation] = useState<'portrait' | 'landscape'>('portrait')
  const [margins, setMargins] = useState({ top: 1.5, right: 1.5, bottom: 1.5, left: 1.5 })
  const [showHeader, setShowHeader] = useState(true)
  const [showFooter, setShowFooter] = useState(true)
  const [headerText, setHeaderText] = useState('')
  const [footerText, setFooterText] = useState('')
  const [showPageNumbers, setShowPageNumbers] = useState(true)
  const [showDateRange, setShowDateRange] = useState(true)
  const [showStatistics, setShowStatistics] = useState(true)
  const [fontSize, setFontSize] = useState<'small' | 'medium' | 'large'>('medium')
  const [colorMode, setColorMode] = useState<'color' | 'grayscale' | 'bw'>('color')
  const [exportToPDF, setExportToPDF] = useState(false)
  const [activeTab, setActiveTab] = useState(0)

  const handlePrint = () => {
    const options: PrintOptions = {
      scope,
      layout,
      patientId: scope === 'patient' ? selectedPatientId : undefined,
      staffId: scope === 'staff' ? selectedStaffId : undefined,
      startDate,
      endDate,
      includeCompleted,
      includeCancelled,
      showNotes,
      showResources,
      groupBy,
      title: title || undefined,
      pageSize,
      orientation,
      margins,
      showHeader,
      showFooter,
      headerText: headerText || undefined,
      footerText: footerText || undefined,
      showPageNumbers,
      showDateRange,
      showStatistics,
      fontSize,
      colorMode,
      exportToPDF,
    }
    onPrint(options)
  }

  const updateDateRange = (newScope: PrintScope) => {
    const today = new Date()
    let newStart = new Date(today)
    let newEnd = new Date(today)

    switch (newScope) {
      case 'day':
        newStart.setHours(0, 0, 0, 0)
        newEnd.setHours(23, 59, 59, 999)
        break
      case 'week':
        const weekStart = today.getDate() - today.getDay() + 1
        newStart.setDate(weekStart)
        newStart.setHours(0, 0, 0, 0)
        newEnd.setDate(newStart.getDate() + 6)
        newEnd.setHours(23, 59, 59, 999)
        break
      case 'month':
        newStart.setDate(1)
        newStart.setHours(0, 0, 0, 0)
        newEnd.setMonth(newEnd.getMonth() + 1)
        newEnd.setDate(0)
        newEnd.setHours(23, 59, 59, 999)
        break
    }

    setStartDate(newStart)
    setEndDate(newEnd)
  }

  const handleScopeChange = (newScope: PrintScope) => {
    setScope(newScope)
    updateDateRange(newScope)
    
    // Автоматически заполняем выбранного сотрудника/пациента из текущих фильтров
    if (newScope === 'staff' && currentFilters?.staffIds?.[0] && !selectedStaffId) {
      setSelectedStaffId(currentFilters.staffIds[0])
    }
    if (newScope === 'patient' && currentFilters?.patientIds?.[0] && !selectedPatientId) {
      setSelectedPatientId(currentFilters.patientIds[0])
    }
  }

  // Фильтрация списков сотрудников и пациентов
  const filteredStaff = useMemo(() => {
    if (!searchStaffQuery.trim()) return staff
    const query = searchStaffQuery.toLowerCase()
    return staff.filter((s) => {
      const fullName = s.fullName || `${s.lastName || ''} ${s.firstName || ''} ${s.middleName || ''}`.trim()
      const position = s.position || ''
      return (
        fullName.toLowerCase().includes(query) ||
        position.toLowerCase().includes(query) ||
        (s.firstName && s.firstName.toLowerCase().includes(query)) ||
        (s.lastName && s.lastName.toLowerCase().includes(query))
      )
    })
  }, [staff, searchStaffQuery])

  const filteredPatients = useMemo(() => {
    if (!searchPatientQuery.trim()) return patients
    const query = searchPatientQuery.toLowerCase()
    return patients.filter((p) => {
      const fullName = p.fullName || `${p.lastName || ''} ${p.firstName || ''} ${p.middleName || ''}`.trim()
      return (
        fullName.toLowerCase().includes(query) ||
        (p.firstName && p.firstName.toLowerCase().includes(query)) ||
        (p.lastName && p.lastName.toLowerCase().includes(query)) ||
        (p.phoneNumber && p.phoneNumber.includes(query))
      )
    })
  }, [patients, searchPatientQuery])

  // Автоматически применяем фильтры при открытии диалога
  useEffect(() => {
    if (open) {
      // Автоматически выбираем область печати на основе фильтров
      let initialScope: PrintScope = currentView === 'day' ? 'day' : currentView === 'week' ? 'week' : 'month'
      if (currentFilters?.staffIds?.length === 1 && !currentFilters?.patientIds?.length) {
        initialScope = 'staff'
      } else if (currentFilters?.patientIds?.length === 1 && !currentFilters?.staffIds?.length) {
        initialScope = 'patient'
      }
      
      setScope(initialScope)
      
      // Автоматически заполняем выбранного сотрудника/пациента
      if (initialScope === 'staff' && currentFilters?.staffIds?.[0]) {
        setSelectedStaffId(currentFilters.staffIds[0])
      }
      if (initialScope === 'patient' && currentFilters?.patientIds?.[0]) {
        setSelectedPatientId(currentFilters.patientIds[0])
      }
      
      // Обновляем диапазон дат для выбранной области
      const today = new Date()
      let newStart = new Date(today)
      let newEnd = new Date(today)

      switch (initialScope) {
        case 'day':
          newStart.setHours(0, 0, 0, 0)
          newEnd.setHours(23, 59, 59, 999)
          break
        case 'week':
          const weekStart = today.getDate() - today.getDay() + 1
          newStart.setDate(weekStart)
          newStart.setHours(0, 0, 0, 0)
          newEnd.setDate(newStart.getDate() + 6)
          newEnd.setHours(23, 59, 59, 999)
          break
        case 'month':
          newStart.setDate(1)
          newStart.setHours(0, 0, 0, 0)
          newEnd.setMonth(newEnd.getMonth() + 1)
          newEnd.setDate(0)
          newEnd.setHours(23, 59, 59, 999)
          break
      }

      setStartDate(newStart)
      setEndDate(newEnd)
    }
  }, [open, currentFilters, currentView])

  return (
    <Dialog open={open} onClose={onClose} maxWidth="md" fullWidth>
      <DialogTitle>
        <Box sx={{ display: 'flex', alignItems: 'center', gap: 1 }}>
          <PrintIcon />
          <Typography variant="h6">Печать расписания</Typography>
        </Box>
      </DialogTitle>
      <DialogContent dividers>
        <Tabs value={activeTab} onChange={(_, v) => setActiveTab(v)} sx={{ mb: 2 }}>
          <Tab label="Основные" />
          <Tab label="Настройки страницы" />
          <Tab label="Дополнительно" />
        </Tabs>

        {/* Вкладка 1: Основные настройки */}
        {activeTab === 0 && (
        <Grid container spacing={3}>
          {/* Область печати */}
          <Grid item xs={12}>
            <FormControl fullWidth>
              <FormLabel component="legend">Область печати</FormLabel>
              <RadioGroup
                row
                value={scope}
                onChange={(e) => handleScopeChange(e.target.value as PrintScope)}
              >
                <FormControlLabel value="day" control={<Radio />} label="День" />
                <FormControlLabel value="week" control={<Radio />} label="Неделя" />
                <FormControlLabel value="month" control={<Radio />} label="Месяц" />
                <FormControlLabel value="patient" control={<Radio />} label="По пациенту" />
                <FormControlLabel value="staff" control={<Radio />} label="По сотруднику" />
              </RadioGroup>
            </FormControl>
          </Grid>

          {/* Выбор пациента */}
          {scope === 'patient' && (
            <Grid item xs={12}>
              <Box sx={{ mb: 1 }}>
                <Typography variant="body2" color="text.secondary" gutterBottom>
                  {currentFilters?.patientIds?.length === 1 && currentFilters.patientIds[0] === selectedPatientId
                    ? '✓ Используется текущий фильтр'
                    : 'Выберите пациента для печати расписания'}
                </Typography>
              </Box>
              <Autocomplete
                options={filteredPatients}
                getOptionLabel={(option) => {
                  const fullName = option.fullName || `${option.lastName || ''} ${option.firstName || ''} ${option.middleName || ''}`.trim()
                  return fullName || 'Не указано'
                }}
                value={patients.find((p) => p.id === selectedPatientId) || null}
                onChange={(_, value) => setSelectedPatientId(value?.id || '')}
                onInputChange={(_, newValue) => setSearchPatientQuery(newValue)}
                filterOptions={(x) => x} // Отключаем встроенную фильтрацию, используем свою
                renderInput={(params) => (
                  <TextField
                    {...params}
                    label="Выберите пациента"
                    placeholder="Начните вводить имя для поиска..."
                    required
                    InputProps={{
                      ...params.InputProps,
                      startAdornment: currentFilters?.patientIds?.includes(selectedPatientId) ? (
                        <Chip
                          size="small"
                          label="Из фильтров"
                          color="primary"
                          sx={{ mr: 1 }}
                        />
                      ) : null,
                    }}
                  />
                )}
                renderOption={(props, option) => {
                  const fullName = option.fullName || `${option.lastName || ''} ${option.firstName || ''} ${option.middleName || ''}`.trim()
                  const isFromFilters = currentFilters?.patientIds?.includes(option.id)
                  return (
                    <Box component="li" {...props} key={option.id}>
                      <Box sx={{ display: 'flex', alignItems: 'center', width: '100%' }}>
                        {isFromFilters && (
                          <Chip
                            size="small"
                            label="Текущий"
                            color="primary"
                            sx={{ mr: 1, height: 20 }}
                          />
                        )}
                        <Typography variant="body2">{fullName || 'Не указано'}</Typography>
                        {option.phoneNumber && (
                          <Typography variant="caption" color="text.secondary" sx={{ ml: 'auto' }}>
                            {option.phoneNumber}
                          </Typography>
                        )}
                      </Box>
                    </Box>
                  )
                }}
                noOptionsText="Пациенты не найдены"
                loadingText="Загрузка..."
              />
              {currentFilters?.patientIds?.length === 1 && (
                <Box sx={{ mt: 1 }}>
                  <Button
                    size="small"
                    variant="outlined"
                    onClick={() => {
                      setSelectedPatientId(currentFilters.patientIds![0])
                    }}
                  >
                    Использовать текущий фильтр
                  </Button>
                </Box>
              )}
            </Grid>
          )}

          {/* Выбор сотрудника */}
          {scope === 'staff' && (
            <Grid item xs={12}>
              <Box sx={{ mb: 1 }}>
                <Typography variant="body2" color="text.secondary" gutterBottom>
                  {currentFilters?.staffIds?.length === 1 && currentFilters.staffIds[0] === selectedStaffId
                    ? '✓ Используется текущий фильтр'
                    : 'Выберите сотрудника для печати расписания'}
                </Typography>
              </Box>
              <Autocomplete
                options={filteredStaff}
                getOptionLabel={(option) => {
                  const fullName = option.fullName || `${option.lastName || ''} ${option.firstName || ''} ${option.middleName || ''}`.trim()
                  return fullName || 'Не указано'
                }}
                value={staff.find((s) => s.id === selectedStaffId) || null}
                onChange={(_, value) => setSelectedStaffId(value?.id || '')}
                onInputChange={(_, newValue) => setSearchStaffQuery(newValue)}
                filterOptions={(x) => x} // Отключаем встроенную фильтрацию, используем свою
                renderInput={(params) => (
                  <TextField
                    {...params}
                    label="Выберите сотрудника"
                    placeholder="Начните вводить имя для поиска..."
                    required
                    InputProps={{
                      ...params.InputProps,
                      startAdornment: currentFilters?.staffIds?.includes(selectedStaffId) ? (
                        <Chip
                          size="small"
                          label="Из фильтров"
                          color="primary"
                          sx={{ mr: 1 }}
                        />
                      ) : null,
                    }}
                  />
                )}
                renderOption={(props, option) => {
                  const fullName = option.fullName || `${option.lastName || ''} ${option.firstName || ''} ${option.middleName || ''}`.trim()
                  const isFromFilters = currentFilters?.staffIds?.includes(option.id)
                  return (
                    <Box component="li" {...props} key={option.id}>
                      <Box sx={{ display: 'flex', flexDirection: 'column', alignItems: 'flex-start', width: '100%' }}>
                        <Box sx={{ display: 'flex', alignItems: 'center', width: '100%' }}>
                          {isFromFilters && (
                            <Chip
                              size="small"
                              label="Текущий"
                              color="primary"
                              sx={{ mr: 1, height: 20 }}
                            />
                          )}
                          <Typography variant="body2">{fullName || 'Не указано'}</Typography>
                        </Box>
                        {option.position && (
                          <Typography variant="caption" color="text.secondary" sx={{ ml: isFromFilters ? 5 : 0 }}>
                            {option.position}
                          </Typography>
                        )}
                      </Box>
                    </Box>
                  )
                }}
                noOptionsText="Сотрудники не найдены"
                loadingText="Загрузка..."
              />
              {currentFilters?.staffIds?.length === 1 && (
                <Box sx={{ mt: 1 }}>
                  <Button
                    size="small"
                    variant="outlined"
                    onClick={() => {
                      setSelectedStaffId(currentFilters.staffIds![0])
                    }}
                  >
                    Использовать текущий фильтр
                  </Button>
                </Box>
              )}
            </Grid>
          )}

          {/* Диапазон дат */}
          {scope !== 'patient' && scope !== 'staff' && (
            <Grid item xs={12} sm={6}>
              <LocalizationProvider dateAdapter={AdapterDateFns} adapterLocale={ru}>
                <DatePicker
                  label="Начало периода"
                  value={startDate}
                  onChange={(newValue) => newValue && setStartDate(newValue)}
                  slotProps={{ textField: { fullWidth: true, size: 'small' } }}
                />
              </LocalizationProvider>
            </Grid>
          )}

          {scope !== 'patient' && scope !== 'staff' && (
            <Grid item xs={12} sm={6}>
              <LocalizationProvider dateAdapter={AdapterDateFns} adapterLocale={ru}>
                <DatePicker
                  label="Конец периода"
                  value={endDate}
                  onChange={(newValue) => newValue && setEndDate(newValue)}
                  slotProps={{ textField: { fullWidth: true, size: 'small' } }}
                />
              </LocalizationProvider>
            </Grid>
          )}

          {/* Диапазон дат для пациента/сотрудника */}
          {(scope === 'patient' || scope === 'staff') && (
            <>
              <Grid item xs={12} sm={6}>
                <LocalizationProvider dateAdapter={AdapterDateFns} adapterLocale={ru}>
                  <DatePicker
                    label="Начало периода"
                    value={startDate}
                    onChange={(newValue) => newValue && setStartDate(newValue)}
                    renderInput={(params) => <TextField {...params} fullWidth />}
                  />
                </LocalizationProvider>
              </Grid>
              <Grid item xs={12} sm={6}>
                <LocalizationProvider dateAdapter={AdapterDateFns} adapterLocale={ru}>
                  <DatePicker
                    label="Конец периода"
                    value={endDate}
                    onChange={(newValue) => newValue && setEndDate(newValue)}
                    renderInput={(params) => <TextField {...params} fullWidth />}
                  />
                </LocalizationProvider>
              </Grid>
            </>
          )}

          <Grid item xs={12}>
            <Divider />
          </Grid>

          {/* Макет печати */}
          <Grid item xs={12}>
            <FormControl fullWidth>
              <FormLabel component="legend">Макет печати</FormLabel>
              <RadioGroup
                row
                value={layout}
                onChange={(e) => setLayout(e.target.value as PrintLayout)}
              >
                <FormControlLabel value="detailed" control={<Radio />} label="Детальный" />
                <FormControlLabel value="compact" control={<Radio />} label="Компактный (календарь)" />
                <FormControlLabel value="table" control={<Radio />} label="Таблица" />
              </RadioGroup>
            </FormControl>
          </Grid>

          {/* Группировка */}
          <Grid item xs={12}>
            <FormControl fullWidth>
              <InputLabel>Группировка</InputLabel>
              <Select
                value={groupBy}
                onChange={(e) => setGroupBy(e.target.value as any)}
                label="Группировка"
              >
                <MenuItem value="time">По времени</MenuItem>
                <MenuItem value="staff">По сотруднику</MenuItem>
                <MenuItem value="patient">По пациенту</MenuItem>
                <MenuItem value="service">По услуге</MenuItem>
              </Select>
            </FormControl>
          </Grid>

          {/* Дополнительные опции */}
          <Grid item xs={12}>
            <Divider />
          </Grid>

          <Grid item xs={12}>
            <Typography variant="subtitle2" gutterBottom>
              Дополнительные опции
            </Typography>
            <Box sx={{ display: 'flex', flexDirection: 'column', gap: 1 }}>
              <FormControlLabel
                control={
                  <Checkbox
                    checked={includeCompleted}
                    onChange={(e) => setIncludeCompleted(e.target.checked)}
                  />
                }
                label="Включить завершенные назначения"
              />
              <FormControlLabel
                control={
                  <Checkbox
                    checked={includeCancelled}
                    onChange={(e) => setIncludeCancelled(e.target.checked)}
                  />
                }
                label="Включить отмененные назначения"
              />
              <FormControlLabel
                control={
                  <Checkbox
                    checked={showNotes}
                    onChange={(e) => setShowNotes(e.target.checked)}
                  />
                }
                label="Показать заметки"
              />
              <FormControlLabel
                control={
                  <Checkbox
                    checked={showResources}
                    onChange={(e) => setShowResources(e.target.checked)}
                  />
                }
                label="Показать ресурсы"
              />
            </Box>
          </Grid>

          {/* Заголовок */}
          <Grid item xs={12}>
            <TextField
              fullWidth
              label="Заголовок документа (необязательно)"
              value={title}
              onChange={(e) => setTitle(e.target.value)}
              placeholder="Например: Расписание на ноябрь 2025"
            />
          </Grid>

          {/* Предпросмотр статистики */}
          <Grid item xs={12}>
            <Divider />
            <Box sx={{ mt: 2 }}>
              <Typography variant="subtitle2" gutterBottom>
                Предпросмотр
              </Typography>
              <Box sx={{ display: 'flex', gap: 1, flexWrap: 'wrap' }}>
                <Chip
                  label={`Назначений: ${appointments.length}`}
                  color="primary"
                  size="small"
                />
                <Chip
                  label={`Период: ${startDate.toLocaleDateString('ru-RU')} - ${endDate.toLocaleDateString('ru-RU')}`}
                  size="small"
                />
                {scope === 'patient' && selectedPatientId && (
                  <Chip
                    label={`Пациент: ${patients.find((p) => p.id === selectedPatientId)?.fullName || 'Не выбран'}`}
                    size="small"
                  />
                )}
                {scope === 'staff' && selectedStaffId && (
                  <Chip
                    label={`Сотрудник: ${staff.find((s) => s.id === selectedStaffId)?.fullName || 'Не выбран'}`}
                    size="small"
                  />
                )}
              </Box>
            </Box>
          </Grid>
        </Grid>
        )}

        {/* Вкладка 2: Настройки страницы */}
        {activeTab === 1 && (
        <Grid container spacing={3}>
          <Grid item xs={12} sm={6}>
            <FormControl fullWidth>
              <InputLabel>Формат страницы</InputLabel>
              <Select
                value={pageSize}
                onChange={(e) => setPageSize(e.target.value as any)}
                label="Формат страницы"
              >
                <MenuItem value="A4">A4</MenuItem>
                <MenuItem value="Letter">Letter</MenuItem>
                <MenuItem value="Legal">Legal</MenuItem>
              </Select>
            </FormControl>
          </Grid>

          <Grid item xs={12} sm={6}>
            <FormControl fullWidth>
              <FormLabel component="legend">Ориентация</FormLabel>
              <RadioGroup
                row
                value={orientation}
                onChange={(e) => setOrientation(e.target.value as any)}
              >
                <FormControlLabel value="portrait" control={<Radio />} label="Книжная" />
                <FormControlLabel value="landscape" control={<Radio />} label="Альбомная" />
              </RadioGroup>
            </FormControl>
          </Grid>

          <Grid item xs={12}>
            <Divider />
            <Typography variant="subtitle2" gutterBottom sx={{ mt: 2 }}>
              Поля (см)
            </Typography>
          </Grid>

          <Grid item xs={12} sm={6}>
            <Typography variant="body2" gutterBottom>Верхнее: {margins.top} см</Typography>
            <Slider
              value={margins.top}
              onChange={(_, v) => setMargins({ ...margins, top: v as number })}
              min={0.5}
              max={3}
              step={0.1}
              marks
            />
          </Grid>

          <Grid item xs={12} sm={6}>
            <Typography variant="body2" gutterBottom>Нижнее: {margins.bottom} см</Typography>
            <Slider
              value={margins.bottom}
              onChange={(_, v) => setMargins({ ...margins, bottom: v as number })}
              min={0.5}
              max={3}
              step={0.1}
              marks
            />
          </Grid>

          <Grid item xs={12} sm={6}>
            <Typography variant="body2" gutterBottom>Левое: {margins.left} см</Typography>
            <Slider
              value={margins.left}
              onChange={(_, v) => setMargins({ ...margins, left: v as number })}
              min={0.5}
              max={3}
              step={0.1}
              marks
            />
          </Grid>

          <Grid item xs={12} sm={6}>
            <Typography variant="body2" gutterBottom>Правое: {margins.right} см</Typography>
            <Slider
              value={margins.right}
              onChange={(_, v) => setMargins({ ...margins, right: v as number })}
              min={0.5}
              max={3}
              step={0.1}
              marks
            />
          </Grid>

          <Grid item xs={12}>
            <Divider />
          </Grid>

          <Grid item xs={12} sm={6}>
            <FormControl fullWidth>
              <InputLabel>Размер шрифта</InputLabel>
              <Select
                value={fontSize}
                onChange={(e) => setFontSize(e.target.value as any)}
                label="Размер шрифта"
              >
                <MenuItem value="small">Малый</MenuItem>
                <MenuItem value="medium">Средний</MenuItem>
                <MenuItem value="large">Большой</MenuItem>
              </Select>
            </FormControl>
          </Grid>

          <Grid item xs={12} sm={6}>
            <FormControl fullWidth>
              <InputLabel>Цветовой режим</InputLabel>
              <Select
                value={colorMode}
                onChange={(e) => setColorMode(e.target.value as any)}
                label="Цветовой режим"
              >
                <MenuItem value="color">Цветной</MenuItem>
                <MenuItem value="grayscale">Оттенки серого</MenuItem>
                <MenuItem value="bw">Черно-белый</MenuItem>
              </Select>
            </FormControl>
          </Grid>
        </Grid>
        )}

        {/* Вкладка 3: Дополнительно */}
        {activeTab === 2 && (
        <Grid container spacing={3}>
          <Grid item xs={12}>
            <Typography variant="subtitle2" gutterBottom>
              Колонтитулы
            </Typography>
            <Box sx={{ display: 'flex', flexDirection: 'column', gap: 2 }}>
              <FormControlLabel
                control={
                  <Checkbox
                    checked={showHeader}
                    onChange={(e) => setShowHeader(e.target.checked)}
                  />
                }
                label="Показать верхний колонтитул"
              />
              {showHeader && (
                <TextField
                  fullWidth
                  label="Текст верхнего колонтитула"
                  value={headerText}
                  onChange={(e) => setHeaderText(e.target.value)}
                  placeholder="Например: Реабилитационный центр"
                  size="small"
                />
              )}

              <FormControlLabel
                control={
                  <Checkbox
                    checked={showFooter}
                    onChange={(e) => setShowFooter(e.target.checked)}
                  />
                }
                label="Показать нижний колонтитул"
              />
              {showFooter && (
                <TextField
                  fullWidth
                  label="Текст нижнего колонтитула"
                  value={footerText}
                  onChange={(e) => setFooterText(e.target.value)}
                  placeholder="Например: Конфиденциально"
                  size="small"
                />
              )}

              <FormControlLabel
                control={
                  <Checkbox
                    checked={showPageNumbers}
                    onChange={(e) => setShowPageNumbers(e.target.checked)}
                  />
                }
                label="Показать номера страниц"
              />
            </Box>
          </Grid>

          <Grid item xs={12}>
            <Divider />
          </Grid>

          <Grid item xs={12}>
            <Typography variant="subtitle2" gutterBottom>
              Отображаемые элементы
            </Typography>
            <Box sx={{ display: 'flex', flexDirection: 'column', gap: 1 }}>
              <FormControlLabel
                control={
                  <Checkbox
                    checked={showDateRange}
                    onChange={(e) => setShowDateRange(e.target.checked)}
                  />
                }
                label="Показать диапазон дат"
              />
              <FormControlLabel
                control={
                  <Checkbox
                    checked={showStatistics}
                    onChange={(e) => setShowStatistics(e.target.checked)}
                  />
                }
                label="Показать статистику"
              />
              <FormControlLabel
                control={
                  <Checkbox
                    checked={includeCompleted}
                    onChange={(e) => setIncludeCompleted(e.target.checked)}
                  />
                }
                label="Включить завершенные назначения"
              />
              <FormControlLabel
                control={
                  <Checkbox
                    checked={includeCancelled}
                    onChange={(e) => setIncludeCancelled(e.target.checked)}
                  />
                }
                label="Включить отмененные назначения"
              />
              <FormControlLabel
                control={
                  <Checkbox
                    checked={showNotes}
                    onChange={(e) => setShowNotes(e.target.checked)}
                  />
                }
                label="Показать заметки"
              />
              <FormControlLabel
                control={
                  <Checkbox
                    checked={showResources}
                    onChange={(e) => setShowResources(e.target.checked)}
                  />
                }
                label="Показать ресурсы"
              />
            </Box>
          </Grid>

          <Grid item xs={12}>
            <Divider />
          </Grid>

          <Grid item xs={12}>
            <FormControlLabel
              control={
                <Checkbox
                  checked={exportToPDF}
                  onChange={(e) => setExportToPDF(e.target.checked)}
                />
              }
              label="Экспортировать в PDF вместо печати"
            />
          </Grid>
        </Grid>
        )}
      </DialogContent>
      <DialogActions>
        <Button onClick={onClose}>Отмена</Button>
        <Button
          variant="contained"
          startIcon={<PrintIcon />}
          onClick={handlePrint}
          disabled={
            (scope === 'patient' && !selectedPatientId) ||
            (scope === 'staff' && !selectedStaffId)
          }
        >
          {exportToPDF ? 'Экспорт в PDF' : 'Печать'}
        </Button>
      </DialogActions>
    </Dialog>
  )
}

