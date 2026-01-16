import { Box, Typography, Alert, Button, Dialog, DialogContent, DialogTitle, DialogActions, Paper, Chip, IconButton, Tooltip, Menu, MenuItem, TextField, InputAdornment, FormControl, InputLabel, Select, Checkbox, FormControlLabel, Divider, Stack, Card, CardContent, Grid } from '@mui/material'
import { useState, useMemo, useCallback } from 'react'
import { DndProvider } from 'react-dnd'
import { HTML5Backend } from 'react-dnd-html5-backend'
import { useQuery, useQueryClient } from '@tanstack/react-query'
import { useOptimisticMutation, createOptimisticListUpdate } from '@/hooks/useOptimisticMutation'
import { PageErrorBoundary } from '@/components/common/PageErrorBoundary'
import { appointmentsService, AppointmentDto } from '@/services/appointments.service'
import { useStaffList, usePatientsList, useServicesList, useResourcesList } from '@/hooks/useReferenceData'
import { LoadingSpinner } from '@/components/common/LoadingSpinner'
import { EnhancedScheduleCalendar } from '@/components/calendar/EnhancedScheduleCalendar'
import { FullCalendarSchedule } from '@/components/calendar/FullCalendarSchedule'
import { ExcelScheduleTable } from '@/components/calendar/ExcelScheduleTable'
import { AppointmentForm } from '@/components/forms/AppointmentForm'
import { AppointmentQuickEdit } from '@/components/schedule/AppointmentQuickEdit'
import { ScheduleFilters as ScheduleFiltersComponent } from '@/components/schedule/ScheduleFilters'
import { ScheduleStats } from '@/components/schedule/ScheduleStats'
import { SavedFilters } from '@/components/schedule/SavedFilters'
import { AppointmentDetailsDrawer } from '@/components/schedule/AppointmentDetailsDrawer'
import { ScheduleDashboard } from '@/components/schedule/ScheduleDashboard'
import { ScheduleWorkloadDashboard } from '@/components/schedule/ScheduleWorkloadDashboard'
import { SeriesTemplateDialog } from '@/components/schedule/SeriesTemplateDialog'
import { PrintScheduleDialog, PrintOptions } from '@/components/schedule/PrintScheduleDialog'
import { PrintScheduleView } from '@/components/schedule/PrintScheduleView'
import ResourceCalendarView from '@/components/schedule/ResourceCalendarView'
import { ResourceType } from '@/services/resourcesSchedule.service'
import { EnhancedStaffScheduleView } from '@/components/schedule/EnhancedStaffScheduleView'
import { EnhancedPatientScheduleView } from '@/components/schedule/EnhancedPatientScheduleView'
import AddIcon from '@mui/icons-material/Add'
import SearchIcon from '@mui/icons-material/Search'
import FilterListIcon from '@mui/icons-material/FilterList'
import ViewWeekIcon from '@mui/icons-material/ViewWeek'
import ViewDayIcon from '@mui/icons-material/ViewDay'
import CalendarMonthIcon from '@mui/icons-material/CalendarMonth'
import PeopleIcon from '@mui/icons-material/People'
import TableChartIcon from '@mui/icons-material/TableChart'
import CalendarViewMonthIcon from '@mui/icons-material/CalendarViewMonth'
import MeetingRoomIcon from '@mui/icons-material/MeetingRoom'
import DownloadIcon from '@mui/icons-material/Download'
import RefreshIcon from '@mui/icons-material/Refresh'
import MoreVertIcon from '@mui/icons-material/MoreVert'
import ContentCopyIcon from '@mui/icons-material/ContentCopy'
import DoneIcon from '@mui/icons-material/Done'
import PlayArrowIcon from '@mui/icons-material/PlayArrow'
import DeleteIcon from '@mui/icons-material/Delete'
import CancelIcon from '@mui/icons-material/Cancel'
import PrintIcon from '@mui/icons-material/Print'
import TrendingUpIcon from '@mui/icons-material/TrendingUp'
import { staffService } from '@/services/staff.service'
import { servicesService } from '@/services/services.service'
import { resourcesService } from '@/services/resources.service'
import { patientsService } from '@/services/patients.service'
import { format } from 'date-fns'
import { ru } from 'date-fns/locale'
import { useScheduleUpdates } from '@/hooks/useSignalR'
import { ScheduleView, AppointmentStatusFilter, ScheduleFilters } from '@/types/schedule'

const SchedulePage = () => {
  const queryClient = useQueryClient()
  const [view, setView] = useState<ScheduleView>('week')
  const [currentDate, setCurrentDate] = useState(new Date())
  
  // Real-time обновления расписания через SignalR
  useScheduleUpdates(currentDate)
  const [formOpen, setFormOpen] = useState(false)
  const [quickEditOpen, setQuickEditOpen] = useState(false)
  const [selectedAppointment, setSelectedAppointment] = useState<AppointmentDto | null>(null)
  const [detailsDrawerOpen, setDetailsDrawerOpen] = useState(false)
  const [selectedDate, setSelectedDate] = useState<Date | null>(null)
  const [selectedHour, setSelectedHour] = useState<number | null>(null)
  const [selectedIds, setSelectedIds] = useState<Set<string>>(new Set())
  const [contextAnchor, setContextAnchor] = useState<null | HTMLElement>(null)
  const [contextAppointment, setContextAppointment] = useState<AppointmentDto | null>(null)
  const [filters, setFilters] = useState<ScheduleFilters>({
    staffIds: [],
    patientIds: [],
    serviceIds: [],
    resourceIds: [],
    status: 'all',
    searchQuery: '',
    showCompleted: true,
    showCancelled: false,
  })
  const [filtersOpen, setFiltersOpen] = useState(false)
  const [seriesOpen, setSeriesOpen] = useState(false)
  const [printDialogOpen, setPrintDialogOpen] = useState(false)
  const [printOptions, setPrintOptions] = useState<PrintOptions | null>(null)
  const [workStartHour, setWorkStartHour] = useState(9)
  const [workEndHour, setWorkEndHour] = useState(18)
  const [showWorkloadDashboard, setShowWorkloadDashboard] = useState(false)
  const [displayMode, setDisplayMode] = useState<'calendar' | 'table'>('table')

  // Загрузка справочников с оптимизированным кэшированием
  // Исключаем системных администраторов и сотрудников, исключенных из расписания
  const { data: staff = [] } = useStaffList(true, true, true) // activeOnly=true, excludeAdmins=true, excludeFromSchedule=true
  const { data: patients = [] } = usePatientsList()
  const { data: services = [] } = useServicesList()
  const { data: resources = [] } = useResourcesList()

  // Расчет диапазона дат
  const getDateRange = useCallback(() => {
    let start: Date
    let end: Date

    switch (view) {
      case 'day':
        // День - как в месяце, используем currentDate как базовую дату
        start = new Date(currentDate.getFullYear(), currentDate.getMonth(), currentDate.getDate(), 0, 0, 0, 0)
        end = new Date(currentDate.getFullYear(), currentDate.getMonth(), currentDate.getDate(), 23, 59, 59, 999)
        break
      case 'week':
        // Неделя - как в месяце, используем currentDate как базовую дату
        // Находим понедельник недели, в которой находится currentDate
        const dayOfWeek = currentDate.getDay() === 0 ? 7 : currentDate.getDay() // Воскресенье = 7
        const mondayOffset = dayOfWeek - 1 // Смещение до понедельника
        const mondayDate = new Date(currentDate)
        mondayDate.setDate(currentDate.getDate() - mondayOffset)
        start = new Date(mondayDate.getFullYear(), mondayDate.getMonth(), mondayDate.getDate(), 0, 0, 0, 0)
        const sundayDate = new Date(mondayDate)
        sundayDate.setDate(mondayDate.getDate() + 6)
        end = new Date(sundayDate.getFullYear(), sundayDate.getMonth(), sundayDate.getDate(), 23, 59, 59, 999)
        break
      case 'month':
        start = new Date(currentDate.getFullYear(), currentDate.getMonth(), 1, 0, 0, 0, 0)
        end = new Date(currentDate.getFullYear(), currentDate.getMonth() + 1, 0, 23, 59, 59, 999)
        break
      case 'staff':
      case 'resources':
        start = new Date(currentDate)
        start.setHours(0, 0, 0, 0)
        end = new Date(start)
        end.setDate(start.getDate() + 6)
        end.setHours(23, 59, 59, 999)
        break
      default:
        // По умолчанию - день
        start = new Date(currentDate.getFullYear(), currentDate.getMonth(), currentDate.getDate(), 0, 0, 0, 0)
        end = new Date(currentDate.getFullYear(), currentDate.getMonth(), currentDate.getDate(), 23, 59, 59, 999)
        break
    }

    return { start, end }
  }, [view, currentDate])

  const { start, end } = getDateRange()

  // Загрузка назначений
  const { data: appointments = [], isLoading, error, refetch } = useQuery({
    queryKey: ['appointments', view, start.toISOString(), end.toISOString()],
    queryFn: () => appointmentsService.getAll(start, end),
    refetchInterval: 30000, // Обновление каждые 30 секунд
  })

  const safeAppointments: AppointmentDto[] = Array.isArray(appointments) ? appointments : []

  // Фильтрация назначений
  const filteredAppointments = useMemo(() => {
    let filtered = [...safeAppointments]

    // Фильтр по статусу
    if (filters.status !== 'all') {
      filtered = filtered.filter((apt) => {
        const status = apt.status.toLowerCase()
        switch (filters.status) {
          case 'scheduled':
            return status === 'scheduled'
          case 'inProgress':
            return status === 'inprogress'
          case 'completed':
            return status === 'completed'
          case 'cancelled':
            return status === 'cancelled'
          default:
            return true
        }
      })
    }

    // Показать/скрыть завершенные
    if (!filters.showCompleted) {
      filtered = filtered.filter((apt) => apt.status.toLowerCase() !== 'completed')
    }

    // Показать/скрыть отмененные
    if (!filters.showCancelled) {
      filtered = filtered.filter((apt) => apt.status.toLowerCase() !== 'cancelled')
    }

    // Фильтр по персоналу
    if (filters.staffIds.length > 0) {
      filtered = filtered.filter((apt) => filters.staffIds.includes(apt.staffId))
    }

    // Фильтр по пациентам
    if (filters.patientIds.length > 0) {
      filtered = filtered.filter((apt) => filters.patientIds.includes(apt.patientId))
    }

    // Фильтр по услугам
    if (filters.serviceIds.length > 0) {
      filtered = filtered.filter((apt) => filters.serviceIds.includes(apt.serviceId))
    }

    // Фильтр по ресурсам
    if (filters.resourceIds.length > 0) {
      filtered = filtered.filter((apt) => filters.resourceIds.includes(apt.resourceId || ''))
    }

    // Поиск по тексту
    if (filters.searchQuery.trim()) {
      const query = filters.searchQuery.toLowerCase()
      filtered = filtered.filter(
        (apt) =>
          apt.patientName.toLowerCase().includes(query) ||
          apt.staffName.toLowerCase().includes(query) ||
          apt.serviceName.toLowerCase().includes(query) ||
          (apt.resourceName && apt.resourceName.toLowerCase().includes(query)) ||
          (apt.notes && apt.notes.toLowerCase().includes(query))
      )
    }

    return filtered
  }, [safeAppointments, filters])

  // Определение конфликтов
  const conflictIds = useMemo(() => {
    const conflicts = new Set<string>()
    const byDate = new Map<string, AppointmentDto[]>()
    
    filteredAppointments.forEach((a) => {
      const key = new Date(a.scheduledDateTime).toDateString()
      if (!byDate.has(key)) byDate.set(key, [])
      byDate.get(key)!.push(a)
    })
    
    const overlaps = (a: AppointmentDto, b: AppointmentDto) => {
      const aStart = new Date(a.scheduledDateTime).getTime()
      const aEnd = new Date(a.endTime).getTime()
      const bStart = new Date(b.scheduledDateTime).getTime()
      const bEnd = new Date(b.endTime).getTime()
      return aStart < bEnd && bStart < aEnd
    }
    
    byDate.forEach((list) => {
      // По сотруднику
      const byStaff = new Map<string, AppointmentDto[]>()
      list.forEach((a) => {
        if (!byStaff.has(a.staffId)) byStaff.set(a.staffId, [])
        byStaff.get(a.staffId)!.push(a)
      })
      byStaff.forEach((arr) => {
        arr.sort((x, y) => new Date(x.scheduledDateTime).getTime() - new Date(y.scheduledDateTime).getTime())
        for (let i = 0; i < arr.length; i++) {
          for (let j = i + 1; j < arr.length; j++) {
            if (overlaps(arr[i], arr[j])) {
              conflicts.add(arr[i].id)
              conflicts.add(arr[j].id)
            } else if (new Date(arr[j].scheduledDateTime).getTime() >= new Date(arr[i].endTime).getTime()) {
              break
            }
          }
        }
      })
    })
    
    return conflicts
  }, [filteredAppointments])

  // Статистика
  const stats = useMemo(() => {
    const total = filteredAppointments.length
    const scheduled = filteredAppointments.filter((a) => a.status.toLowerCase() === 'scheduled').length
    const inProgress = filteredAppointments.filter((a) => a.status.toLowerCase() === 'inprogress').length
    const completed = filteredAppointments.filter((a) => a.status.toLowerCase() === 'completed').length
    const cancelled = filteredAppointments.filter((a) => a.status.toLowerCase() === 'cancelled').length

    return { total, scheduled, inProgress, completed, cancelled }
  }, [filteredAppointments])

  // Обработчики
  const handleCreateAppointment = (date?: Date, hour?: number) => {
    setSelectedDate(date || currentDate)
    setSelectedHour(hour || null)
    setFormOpen(true)
  }

  const handleAppointmentClick = (appointment: AppointmentDto) => {
    setSelectedAppointment(appointment)
    setDetailsDrawerOpen(true)
  }

  const handleEditFromDrawer = (appointment: AppointmentDto) => {
    setDetailsDrawerOpen(false)
    setSelectedAppointment(appointment)
    setQuickEditOpen(true)
  }

  // Optimistic mutations для назначений
  const appointmentsListUpdate = createOptimisticListUpdate<AppointmentDto>(
    ['appointments', view, start.toISOString(), end.toISOString()],
    queryClient
  )

  const deleteAppointmentMutation = useOptimisticMutation({
    mutationFn: async (appointmentId: string) => {
      await appointmentsService.delete(appointmentId)
    },
    invalidateQueries: ['appointments'],
    onOptimisticUpdate: (appointmentId: string) => {
      return appointmentsListUpdate.removeItem(appointmentId, (item) => item.id)
    },
    successMessage: 'Назначение успешно удалено',
    errorMessage: (error: any) => {
      return error.response?.data?.message || error.message || 'Ошибка при удалении назначения'
    },
  })

  const handleDeleteFromDrawer = async (appointment: AppointmentDto) => {
    if (window.confirm(`Вы уверены, что хотите удалить назначение?`)) {
      deleteAppointmentMutation.mutate(appointment.id, {
        onSuccess: () => {
          setDetailsDrawerOpen(false)
          setSelectedAppointment(null)
        },
      })
    }
  }

  const handleAppointmentContext = (e: React.MouseEvent, appointment: AppointmentDto) => {
    setContextAnchor(e.currentTarget as HTMLElement)
    setContextAppointment(appointment)
    if (!selectedIds.has(appointment.id)) {
      setSelectedIds(new Set([appointment.id]))
    }
  }

  const handleToggleSelect = (id: string) => {
    setSelectedIds((prev) => {
      const next = new Set(prev)
      if (next.has(id)) next.delete(id)
      else next.add(id)
      return next
    })
  }

  const handleAppointmentUpdate = () => {
    queryClient.invalidateQueries({ queryKey: ['appointments'] })
    setQuickEditOpen(false)
    setSelectedAppointment(null)
  }

  const bulkUpdateStatus = async (status: 'Scheduled' | 'InProgress' | 'Completed' | 'Cancelled') => {
    const list = safeAppointments.filter((a) => selectedIds.has(a.id))
    for (const a of list) {
      if (status === 'Cancelled') {
        // Используем optimistic mutation для отмены
        updateAppointmentMutation.mutate({
          appointmentId: a.id,
          updates: { status: 'Cancelled' },
        })
      } else {
        updateAppointmentMutation.mutate({
          appointmentId: a.id,
          updates: { status },
        })
      }
    }
    setContextAnchor(null)
    setContextAppointment(null)
    setSelectedIds(new Set())
  }

  const bulkDelete = async () => {
    if (!window.confirm('Удалить выбранные назначения?')) return
    const list = safeAppointments.filter((a) => selectedIds.has(a.id))
    // Используем optimistic mutation для каждого удаления
    for (const a of list) {
      deleteAppointmentMutation.mutate(a.id)
    }
    setContextAnchor(null)
    setContextAppointment(null)
    setSelectedIds(new Set())
  }

  const updateAppointmentMutation = useOptimisticMutation({
    mutationFn: async ({ appointmentId, updates }: { appointmentId: string; updates: any }) => {
      await appointmentsService.update(appointmentId, updates)
    },
    invalidateQueries: ['appointments'],
    onOptimisticUpdate: ({ appointmentId, updates }) => {
      return () => {
        queryClient.setQueryData<AppointmentDto[]>(
          ['appointments', view, start.toISOString(), end.toISOString()],
          (old = []) =>
            old.map((apt) =>
              apt.id === appointmentId
                ? {
                    ...apt,
                    ...updates,
                    scheduledDateTime: updates.scheduledDateTime || apt.scheduledDateTime,
                    staffId: updates.staffId || apt.staffId,
                  }
                : apt
            )
        )
      }
    },
    successMessage: 'Назначение обновлено',
    errorMessage: (error: any) => {
      return error.response?.data?.message || error.message || 'Ошибка при обновлении назначения'
    },
  })

  const handleAppointmentDrag = async (appointmentId: string, newDate: Date, newStaffId?: string) => {
    const appointment = safeAppointments.find((a) => a.id === appointmentId)
    if (!appointment) return

    updateAppointmentMutation.mutate({
      appointmentId,
      updates: {
        scheduledDateTime: newDate.toISOString(),
        ...(newStaffId && { staffId: newStaffId }),
      },
    })
  }

  const createAppointmentMutation = useOptimisticMutation({
    mutationFn: async (data: any) => {
      return await appointmentsService.create(data)
    },
    invalidateQueries: ['appointments'],
    onOptimisticUpdate: (data) => {
      // Оптимистично добавляем новое назначение в список
      return () => {
        queryClient.setQueryData<AppointmentDto[]>(
          ['appointments', view, start.toISOString(), end.toISOString()],
          (old = []) => {
            // Создаем временное назначение для отображения
            const tempAppointment: AppointmentDto = {
              id: `temp-${Date.now()}`,
              patientId: data.patientId,
              patientName: patients.find((p) => p.id === data.patientId)?.fullName || 'Новый пациент',
              staffId: data.staffId,
              staffName: staff.find((s) => s.id === data.staffId)?.fullName || 'Новый сотрудник',
              serviceId: data.serviceId,
              serviceName: services.find((s) => s.id === data.serviceId)?.name || 'Новая услуга',
              scheduledDateTime: data.scheduledDateTime,
              endTime: new Date(new Date(data.scheduledDateTime).getTime() + data.durationMinutes * 60000).toISOString(),
              durationMinutes: data.durationMinutes,
              status: 'Scheduled',
              formType: data.formType,
              notes: data.notes,
            }
            return [...old, tempAppointment]
          }
        )
      }
    },
    successMessage: 'Назначение успешно создано',
    errorMessage: (error: any) => {
      return error.response?.data?.message || error.message || 'Ошибка при создании назначения'
    },
  })

  const handleFormSuccess = () => {
    // Оптимистичное обновление уже выполнено в createAppointmentMutation
    queryClient.invalidateQueries({ queryKey: ['appointments'] })
    setFormOpen(false)
    setSelectedDate(null)
    setSelectedHour(null)
  }

  const handleExportSchedule = () => {
    // Проверка на пустой массив
    if (!filteredAppointments || filteredAppointments.length === 0) {
      alert('Нет данных для экспорта')
      return
    }

    const data = filteredAppointments.map((apt) => ({
      Дата: format(new Date(apt.scheduledDateTime), 'dd.MM.yyyy HH:mm', { locale: ru }),
      Пациент: apt.patientName,
      Специалист: apt.staffName,
      Услуга: apt.serviceName,
      Ресурс: apt.resourceName || '-',
      Статус: apt.status,
      Длительность: `${apt.durationMinutes} мин`,
    }))

    if (data.length === 0 || !data[0]) {
      alert('Нет данных для экспорта')
      return
    }

    const csv = [
      Object.keys(data[0]).join(','),
      ...data.map((row) => Object.values(row).join(',')),
    ].join('\n')

    const blob = new Blob([csv], { type: 'text/csv;charset=utf-8;' })
    const link = document.createElement('a')
    link.href = URL.createObjectURL(blob)
    link.download = `schedule_${format(new Date(), 'yyyy-MM-dd')}.csv`
    link.click()
    URL.revokeObjectURL(link.href)
  }

  const handleExportICS = () => {
    const lines: string[] = []
    lines.push('BEGIN:VCALENDAR')
    lines.push('VERSION:2.0')
    lines.push('PRODID:-//RehabCenter//Schedule//RU')
    filteredAppointments.forEach((apt) => {
      const dtStart = new Date(apt.scheduledDateTime)
      const dtEnd = new Date(apt.endTime)
      const fmt = (d: Date) =>
        d.toISOString().replace(/[-:]/g, '').split('.')[0] + 'Z'
      const uid = apt.id + '@rehabcenter'
      lines.push('BEGIN:VEVENT')
      lines.push(`UID:${uid}`)
      lines.push(`DTSTAMP:${fmt(new Date())}`)
      lines.push(`DTSTART:${fmt(dtStart)}`)
      lines.push(`DTEND:${fmt(dtEnd)}`)
      lines.push(`SUMMARY:${apt.patientName} — ${apt.serviceName}`)
      lines.push(`DESCRIPTION:Специалист: ${apt.staffName}\\nСтатус: ${apt.status}`)
      lines.push('END:VEVENT')
    })
    lines.push('END:VCALENDAR')
    const blob = new Blob([lines.join('\r\n')], { type: 'text/calendar;charset=utf-8;' })
    const link = document.createElement('a')
    link.href = URL.createObjectURL(blob)
    link.download = `schedule_${format(new Date(), 'yyyy-MM-dd')}.ics`
    link.click()
    URL.revokeObjectURL(link.href)
  }

  const handlePrint = () => {
    setPrintDialogOpen(true)
  }

  const handlePrintExecute = async (options: PrintOptions) => {
    setPrintOptions(options)
    setPrintDialogOpen(false)
    
    if (options.exportToPDF) {
      // Экспорт в PDF
      setTimeout(async () => {
        try {
          const { jsPDF } = await import('jspdf')
          const doc = new jsPDF({
            orientation: options.orientation === 'landscape' ? 'landscape' : 'portrait',
            unit: 'cm',
            format: options.pageSize.toLowerCase(),
          })

          // Получаем HTML содержимое
          const printElement = document.querySelector('.print-content') || document.body
          const htmlContent = printElement.innerHTML

          // Используем html2canvas для конвертации (если доступен) или простой текст
          // Для простоты используем текстовый экспорт
          doc.setFontSize(16)
          doc.text(options.title || 'Расписание назначений', 
            options.margins.left, 
            options.margins.top)
          
          let yPos = options.margins.top + 1
          doc.setFontSize(12)
          
          filteredAppointments.forEach((apt, idx) => {
            if (yPos > doc.internal.pageSize.height - options.margins.bottom - 2) {
              doc.addPage()
              yPos = options.margins.top
            }
            
            const dateStr = format(new Date(apt.scheduledDateTime), 'dd.MM.yyyy HH:mm', { locale: ru })
            doc.text(`${dateStr} - ${apt.patientName} / ${apt.staffName}`, 
              options.margins.left, yPos)
            yPos += 0.7
          })

          const fileName = `schedule_${format(new Date(), 'yyyy-MM-dd')}.pdf`
          doc.save(fileName)
          
          setPrintOptions(null)
        } catch (error) {
          console.error('Ошибка экспорта в PDF:', error)
          alert('Не удалось экспортировать в PDF. Используйте обычную печать.')
          // Fallback на обычную печать
          setTimeout(() => {
            window.print()
            setTimeout(() => {
              setPrintOptions(null)
            }, 1000)
          }, 100)
        }
      }, 200)
    } else {
      // Обычная печать
      setTimeout(() => {
        // Применяем стили страницы через инлайн стили
        const style = document.createElement('style')
        const marginStr = `${options.margins.top}cm ${options.margins.right}cm ${options.margins.bottom}cm ${options.margins.left}cm`
        style.textContent = `
          @page {
            size: ${options.pageSize} ${options.orientation};
            margin: ${marginStr};
          }
        `
        document.head.appendChild(style)
        
        window.print()
        
        setTimeout(() => {
          if (document.head.contains(style)) {
            document.head.removeChild(style)
          }
          setPrintOptions(null)
        }, 1000)
      }, 200)
    }
  }

  // Если открыта печать, показываем печатную версию
  if (printOptions) {
    return (
      <Box
        sx={{
          '@media print': {
            '& .no-print': {
              display: 'none',
            },
            '@page': {
              margin: '1cm',
            },
          },
        }}
      >
        <PrintScheduleView
          appointments={filteredAppointments}
          options={printOptions}
          staff={staff}
          patients={patients}
        />
      </Box>
    )
  }

  const clearFilters = () => {
    setFilters({
      staffIds: [],
      patientIds: [],
      serviceIds: [],
      resourceIds: [],
      status: 'all',
      searchQuery: '',
      showCompleted: true,
      showCancelled: false,
    })
  }

  const hasActiveFilters =
    filters.staffIds.length > 0 ||
    filters.patientIds.length > 0 ||
    filters.serviceIds.length > 0 ||
    filters.resourceIds.length > 0 ||
    filters.status !== 'all' ||
    filters.searchQuery.trim() !== '' ||
    !filters.showCompleted ||
    filters.showCancelled

  return (
    <PageErrorBoundary pageName="Расписание">
      {isLoading ? (
        <LoadingSpinner />
      ) : error ? (
        <Alert severity="error">
          Ошибка загрузки данных: {error instanceof Error ? error.message : 'Неизвестная ошибка'}
        </Alert>
      ) : (
        <DndProvider backend={HTML5Backend}>
      <Box
        sx={{
          '& *': {
            transition: 'all 0.2s ease-in-out',
          },
          '& .schedule-transition': {
            transition: 'all 0.3s cubic-bezier(0.4, 0, 0.2, 1)',
          },
        }}
      >
      {/* Заголовок и действия */}
      <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', mb: 3, flexWrap: 'wrap', gap: 2 }}>
        <Typography variant="h4">Расписание</Typography>
        <Box sx={{ display: 'flex', gap: 1, flexWrap: 'wrap' }}>
          <Button
            variant="outlined"
            startIcon={<RefreshIcon />}
            onClick={() => refetch()}
            size="small"
          >
            Обновить
          </Button>
          <Button
            variant="outlined"
            startIcon={<PrintIcon />}
            onClick={handlePrint}
            size="small"
          >
            Печать
          </Button>
          <Button
            variant="outlined"
            startIcon={<DownloadIcon />}
            onClick={handleExportSchedule}
            size="small"
          >
            Экспорт
          </Button>
          <Button variant="outlined" onClick={handleExportICS} size="small">Экспорт ICS</Button>
          <Button
            variant="contained"
            startIcon={<AddIcon />}
            onClick={() => handleCreateAppointment()}
          >
            Создать назначение
          </Button>
          <Button variant="contained" color="secondary" onClick={() => setSeriesOpen(true)}>
            Создать серию
          </Button>
        </Box>
      </Box>

      {/* Статистика */}
      <ScheduleStats stats={stats} />

      {/* Дашборд аналитики загруженности */}
      {showWorkloadDashboard ? (
        <Box sx={{ mb: 3 }}>
          <ScheduleWorkloadDashboard
            appointments={filteredAppointments}
            staff={staff.map((s) => ({ id: s.id, name: s.name, fullName: s.fullName }))}
            currentDate={currentDate}
          />
        </Box>
      ) : null}

      {/* Кнопка переключения дашборда */}
      <Box sx={{ mb: 2, display: 'flex', justifyContent: 'flex-end' }}>
        <Button
          variant={showWorkloadDashboard ? 'contained' : 'outlined'}
          onClick={() => setShowWorkloadDashboard(!showWorkloadDashboard)}
          size="small"
          startIcon={<TrendingUpIcon />}
        >
          {showWorkloadDashboard ? 'Скрыть аналитику загруженности' : 'Показать аналитику загруженности'}
        </Button>
      </Box>

      {/* Панель инструментов */}
      <Paper sx={{ p: 2, mb: 3 }}>
        <Stack direction="row" spacing={2} alignItems="center" flexWrap="wrap">
          {/* Поиск */}
          <TextField
            size="small"
            placeholder="Поиск по пациенту, специалисту, услуге..."
            value={filters.searchQuery}
            onChange={(e) => setFilters((prev) => ({ ...prev, searchQuery: e.target.value }))}
            InputProps={{
              startAdornment: (
                <InputAdornment position="start">
                  <SearchIcon />
                </InputAdornment>
              ),
            }}
            sx={{ minWidth: 300, flexGrow: 1 }}
          />

          {/* Режим отображения */}
          <Box sx={{ display: 'flex', gap: 0.5, borderRight: '1px solid', borderColor: 'divider', pr: 1, mr: 1 }}>
            <Tooltip title="Календарь">
              <IconButton
                size="small"
                color={displayMode === 'calendar' ? 'primary' : 'default'}
                onClick={() => setDisplayMode('calendar')}
              >
                <CalendarViewMonthIcon />
              </IconButton>
            </Tooltip>
            <Tooltip title="Таблица Excel (старая)">
              <IconButton
                size="small"
                color={displayMode === 'table' ? 'primary' : 'default'}
                onClick={() => setDisplayMode('table')}
              >
                <TableChartIcon />
              </IconButton>
            </Tooltip>
          </Box>

          {/* Представления */}
          <Box sx={{ display: 'flex', gap: 0.5 }}>
            <Tooltip title="День">
              <IconButton
                size="small"
                color={view === 'day' ? 'primary' : 'default'}
                onClick={() => setView('day')}
              >
                <ViewDayIcon />
              </IconButton>
            </Tooltip>
            <Tooltip title="Неделя">
              <IconButton
                size="small"
                color={view === 'week' ? 'primary' : 'default'}
                onClick={() => setView('week')}
              >
                <ViewWeekIcon />
              </IconButton>
            </Tooltip>
            <Tooltip title="Месяц">
              <IconButton
                size="small"
                color={view === 'month' ? 'primary' : 'default'}
                onClick={() => setView('month')}
              >
                <CalendarMonthIcon />
              </IconButton>
            </Tooltip>
            <Tooltip title="По персоналу">
              <IconButton
                size="small"
                color={view === 'staff' ? 'primary' : 'default'}
                onClick={() => setView('staff')}
              >
                <PeopleIcon />
              </IconButton>
            </Tooltip>
            <Tooltip title="По ресурсам">
              <IconButton
                size="small"
                color={view === 'resources' ? 'primary' : 'default'}
                onClick={() => setView('resources')}
              >
                <MeetingRoomIcon />
              </IconButton>
            </Tooltip>
          </Box>

          {/* Фильтры */}
          <Button
            variant={hasActiveFilters ? 'contained' : 'outlined'}
            startIcon={<FilterListIcon />}
            onClick={() => setFiltersOpen(!filtersOpen)}
            size="small"
          >
            Фильтры
            {hasActiveFilters && (
              <Chip
                label={Object.values(filters).flat().filter((v) => v !== '' && v !== false && v !== 'all').length}
                size="small"
                sx={{ ml: 1, height: 20, minWidth: 20 }}
              />
            )}
          </Button>

          {/* Сохраненные фильтры */}
          <SavedFilters
            filters={filters}
            onApplyFilter={setFilters}
            onSaveFilter={(name) => {
              console.log('Фильтр сохранен:', name)
            }}
          />
          {/* Рабочее время */}
          <TextField
            size="small"
            label="Начало"
            type="number"
            value={workStartHour}
            onChange={(e) => setWorkStartHour(Math.max(0, Math.min(23, parseInt(e.target.value) || 9)))}
            sx={{ width: 100 }}
          />
          <TextField
            size="small"
            label="Конец"
            type="number"
            value={workEndHour}
            onChange={(e) => setWorkEndHour(Math.max(1, Math.min(24, parseInt(e.target.value) || 18)))}
            sx={{ width: 100 }}
          />
        </Stack>

        {/* Панель фильтров */}
        {filtersOpen && (
          <Box sx={{ mt: 2, pt: 2, borderTop: 1, borderColor: 'divider' }}>
            <ScheduleFiltersComponent
              filters={filters}
              onFiltersChange={setFilters}
              onClearFilters={clearFilters}
              staff={staff}
              patients={patients}
              services={services}
              resources={resources}
            />
          </Box>
        )}
      </Paper>

      {/* Календарь */}
      {view === 'resources' ? (
        <ResourceCalendarView
          date={currentDate}
          resourceTypes={[ResourceType.Staff, ResourceType.Room, ResourceType.Equipment]}
          onResourceClick={(resourceId) => {
            // Можно открыть детали ресурса или фильтровать по нему
            setFilters((prev) => ({
              ...prev,
              resourceIds: prev.resourceIds.includes(resourceId)
                ? prev.resourceIds.filter((id) => id !== resourceId)
                : [...prev.resourceIds, resourceId],
            }))
          }}
          onAppointmentClick={(appointmentId) => {
            const appointment = safeAppointments.find((a) => a.id === appointmentId)
            if (appointment) {
              handleAppointmentClick(appointment)
            }
          }}
          selectedResourceIds={filters.resourceIds}
        />
      ) : displayMode === 'table' ? (
        // Табличное представление Excel (старое)
        <ExcelScheduleTable
          appointments={filteredAppointments}
          view={view}
          currentDate={currentDate}
          staff={staff}
          workStartHour={workStartHour}
          workEndHour={workEndHour}
          onAppointmentClick={handleAppointmentClick}
          selectedIds={selectedIds}
          conflictIds={conflictIds}
        />
      ) : filters.staffIds.length === 1 && filters.patientIds.length === 0 ? (
        // Enhanced Staff Schedule View - автоматически при выборе одного сотрудника
        <EnhancedStaffScheduleView
          staffId={filters.staffIds[0]}
          staffName={
            (() => {
              const s = staff.find((s) => s.id === filters.staffIds[0])
              return s?.fullName || (s?.firstName && s?.lastName ? `${s.firstName} ${s.lastName}`.trim() : s?.name) || 'Неизвестный сотрудник'
            })()
          }
          workStartHour={workStartHour}
          workEndHour={workEndHour}
          slotDuration={30}
          onTimeSlotClick={handleCreateAppointment}
          onCreateAppointment={handleCreateAppointment}
        />
      ) : filters.patientIds.length === 1 && filters.staffIds.length === 0 ? (
        // Enhanced Patient Schedule View - автоматически при выборе одного пациента
        <EnhancedPatientScheduleView
          patientId={filters.patientIds[0]}
          patientName={
            (() => {
              const p = patients.find((p) => p.id === filters.patientIds[0])
              return p?.fullName || (p?.firstName && p?.lastName ? `${p.firstName} ${p.lastName}`.trim() : p?.name) || 'Неизвестный пациент'
            })()
          }
          onCreateAppointment={handleCreateAppointment}
        />
      ) : (
      <FullCalendarSchedule
        appointments={filteredAppointments}
        view={view}
        currentDate={currentDate}
        onDateChange={setCurrentDate}
        onViewChange={setView}
        onAppointmentClick={handleAppointmentClick}
        onAppointmentContext={handleAppointmentContext}
        onTimeSlotClick={handleCreateAppointment}
        onAppointmentDrag={handleAppointmentDrag}
        onAppointmentResize={async (appointmentId: string, newDate: Date, newEndTime: Date) => {
          const appointment = safeAppointments.find((a) => a.id === appointmentId)
          if (!appointment) return

          const durationMinutes = Math.round((newEndTime.getTime() - newDate.getTime()) / 60000)
          updateAppointmentMutation.mutate({
            appointmentId,
            updates: {
              scheduledDateTime: newDate.toISOString(),
              durationMinutes,
            },
          })
        }}
        staff={staff}
        resources={resources}
        selectedIds={selectedIds}
        onToggleSelect={handleToggleSelect}
        workStartHour={workStartHour}
        workEndHour={workEndHour}
      />
      )}

      {/* Форма создания назначения */}
      <AppointmentForm
        open={formOpen}
        onClose={() => {
          setFormOpen(false)
          setSelectedDate(null)
          setSelectedHour(null)
        }}
        onSuccess={() => {
          // Оптимистичное обновление уже выполнено через createAppointmentMutation
          handleFormSuccess()
        }}
        onCreateAppointment={(data) => {
          // Вызываем optimistic mutation перед закрытием формы
          createAppointmentMutation.mutate(data, {
            onSuccess: () => {
              handleFormSuccess()
            },
          })
        }}
        initialDate={selectedDate || undefined}
        initialHour={selectedHour || undefined}
        patientId={filters.patientIds.length === 1 ? filters.patientIds[0] : undefined}
        staffId={filters.staffIds.length === 1 ? filters.staffIds[0] : undefined}
        quickCreate={filters.staffIds.length === 1 || filters.patientIds.length === 1}
      />

      {/* Быстрое редактирование */}
      {selectedAppointment && (
        <AppointmentQuickEdit
          open={quickEditOpen}
          appointment={selectedAppointment}
          onClose={() => {
            setQuickEditOpen(false)
            setSelectedAppointment(null)
          }}
          onUpdate={handleAppointmentUpdate}
          onDelete={() => {
            queryClient.invalidateQueries({ queryKey: ['appointments'] })
            setQuickEditOpen(false)
            setSelectedAppointment(null)
          }}
        />
        )}
      {/* Контекстное меню по правому клику */}
      <Menu
        anchorEl={contextAnchor}
        open={Boolean(contextAnchor)}
        onClose={() => {
          setContextAnchor(null)
          setContextAppointment(null)
        }}
      >
        <MenuItem onClick={() => bulkUpdateStatus('InProgress')}>
          <PlayArrowIcon fontSize="small" style={{ marginRight: 8 }} />
          Начать
        </MenuItem>
        <MenuItem onClick={() => bulkUpdateStatus('Completed')}>
          <DoneIcon fontSize="small" style={{ marginRight: 8 }} />
          Завершить
        </MenuItem>
        <MenuItem onClick={() => bulkUpdateStatus('Cancelled')}>
          <CancelIcon fontSize="small" style={{ marginRight: 8 }} />
          Отменить
        </MenuItem>
        <Divider />
        <MenuItem onClick={bulkDelete} sx={{ color: 'error.main' }}>
          <DeleteIcon fontSize="small" style={{ marginRight: 8 }} />
          Удалить
        </MenuItem>
      </Menu>
      <SeriesTemplateDialog
        open={seriesOpen}
        onClose={() => setSeriesOpen(false)}
        onSuccess={() => {
          setSeriesOpen(false)
          queryClient.invalidateQueries({ queryKey: ['appointments'] })
        }}
      />
      <PrintScheduleDialog
        open={printDialogOpen}
        onClose={() => setPrintDialogOpen(false)}
        onPrint={handlePrintExecute}
        appointments={filteredAppointments}
        staff={staff}
        patients={patients}
        currentDate={currentDate}
        currentView={view}
        currentFilters={{
          staffIds: filters.staffIds,
          patientIds: filters.patientIds,
          serviceIds: filters.serviceIds,
          resourceIds: filters.resourceIds,
          status: filters.status,
          searchQuery: filters.searchQuery,
        }}
      />

      {/* Боковая панель с деталями */}
      <AppointmentDetailsDrawer
        open={detailsDrawerOpen}
        appointment={selectedAppointment}
        onClose={() => {
          setDetailsDrawerOpen(false)
          setSelectedAppointment(null)
        }}
        onEdit={handleEditFromDrawer}
        onDelete={handleDeleteFromDrawer}
      />
        </Box>
        </DndProvider>
      )}
    </PageErrorBoundary>
  )
}

export default SchedulePage
