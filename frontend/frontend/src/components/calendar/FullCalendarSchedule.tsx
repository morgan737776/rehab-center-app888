import { useMemo, useRef, useEffect } from 'react'
import FullCalendar from '@fullcalendar/react'
import dayGridPlugin from '@fullcalendar/daygrid'
import timeGridPlugin from '@fullcalendar/timegrid'
import interactionPlugin from '@fullcalendar/interaction'
import rrulePlugin from '@fullcalendar/rrule'
import { EventInput, DateSelectArg, EventClickArg, EventDropArg, EventResizeArg } from '@fullcalendar/core'

// Пытаемся импортировать плагин для ресурсного представления (опционально)
// Временно отключено из-за проблем с разрешением модулей в Vite
let resourceTimeGridPlugin: any = null
// TODO: Исправить импорт после обновления конфигурации Vite
// import resourceTimeGridPlugin from '@fullcalendar/resource-timegrid'
// CSS для FullCalendar (импортируются автоматически через пакеты, но можем добавить явно при необходимости)
import { AppointmentDto } from '@/services/appointments.service'
import { ScheduleView } from '@/types/schedule'
import { format } from 'date-fns'
import { Box, Paper, Typography, IconButton, Chip, Divider } from '@mui/material'
import ChevronLeftIcon from '@mui/icons-material/ChevronLeft'
import ChevronRightIcon from '@mui/icons-material/ChevronRight'
import TodayIcon from '@mui/icons-material/Today'
import AccessTimeIcon from '@mui/icons-material/AccessTime'
import CheckCircleIcon from '@mui/icons-material/CheckCircle'
import CancelIcon from '@mui/icons-material/Cancel'
import WarningAmberIcon from '@mui/icons-material/WarningAmber'
import LocalHospitalIcon from '@mui/icons-material/LocalHospital'
import MedicalServicesIcon from '@mui/icons-material/MedicalServices'
import DirectionsCarFilledIcon from '@mui/icons-material/DirectionsCarFilled'

interface FullCalendarScheduleProps {
  appointments: AppointmentDto[]
  view: ScheduleView
  currentDate: Date
  onDateChange: (date: Date) => void
  onViewChange: (view: ScheduleView) => void
  onAppointmentClick?: (appointment: AppointmentDto) => void
  onAppointmentContext?: (event: React.MouseEvent, appointment: AppointmentDto) => void
  onTimeSlotClick?: (date: Date, hour: number) => void
  onAppointmentDrag?: (appointmentId: string, newDate: Date, newStaffId?: string) => void
  onAppointmentResize?: (appointmentId: string, newDate: Date, newEndTime: Date) => void
  staff?: any[]
  resources?: any[]
  selectedIds?: Set<string>
  onToggleSelect?: (appointmentId: string) => void
  workStartHour?: number
  workEndHour?: number
}

// Функции для определения цветов согласно требованиям ЭТАПА 1
// Scheduled=Blue, InProgress=Orange, Completed=Green, Cancelled=Gray
const getStatusColorHex = (status: string, formType: number): string => {
  const s = status.toLowerCase()
  
  // Приоритет статуса над типом услуги
  if (s === 'inprogress') return '#ff9800' // Orange - В работе
  if (s === 'completed') return '#4caf50' // Green - Завершено
  if (s === 'cancelled') return '#9e9e9e' // Gray - Отменено (изменено с красного)
  if (s === 'noshow') return '#9e9e9e' // Gray - Не явился
  
  // Scheduled - всегда синий, независимо от типа услуги
  if (s === 'scheduled') {
    return '#1976d2' // Blue - Запланировано (унифицированный цвет)
  }
  
  return '#757575' // Gray по умолчанию
}

// Преобразование AppointmentDto в формат FullCalendar EventInput
const appointmentToEvent = (apt: AppointmentDto, conflictIds: Set<string>, selectedIds: Set<string>): EventInput => {
  const start = new Date(apt.scheduledDateTime)
  const end = new Date(apt.endTime)
  const backgroundColor = getStatusColorHex(apt.status, apt.formType)
  // Улучшенная визуализация конфликтов: красная пунктирная рамка
  const borderColor = conflictIds.has(apt.id) 
    ? '#f44336' // Красный для конфликтов
    : selectedIds.has(apt.id) 
      ? '#2196f3' // Синий для выбранных
      : backgroundColor
  const borderWidth = conflictIds.has(apt.id) ? 3 : 1 // Толще для конфликтов
  const borderStyle = conflictIds.has(apt.id) ? 'dashed' : 'solid' // Пунктир для конфликтов
  
  // Формируем заголовок события с полной информацией
  const timeStr = `${format(start, 'HH:mm')}–${format(end, 'HH:mm')}`
  // Показываем: время, полное ФИО пациента, полное ФИО специалиста, название процедуры
  const title = `${timeStr} ${apt.patientName} | ${apt.staffName} | ${apt.serviceName}`
  
  const event: EventInput = {
    id: apt.id,
    title,
    start: start.toISOString(),
    end: end.toISOString(),
    backgroundColor,
    borderColor,
    borderWidth,
    borderStyle,
    textColor: apt.status.toLowerCase() === 'cancelled' ? '#666666' : '#ffffff', // Темный текст для серых отмененных
    extendedProps: {
      appointment: apt,
      status: apt.status,
      formType: apt.formType,
      patientName: apt.patientName,
      staffName: apt.staffName,
      serviceName: apt.serviceName,
      resourceName: apt.resourceName,
      durationMinutes: apt.durationMinutes,
      hasConflict: conflictIds.has(apt.id),
      isSelected: selectedIds.has(apt.id),
    },
    classNames: conflictIds.has(apt.id) 
      ? ['appointment-conflict', 'appointment-conflict-animated'] 
      : selectedIds.has(apt.id) 
        ? ['appointment-selected'] 
        : [],
  }
  
  // Добавляем поддержку RRULE для повторяющихся назначений
  // FullCalendar rrule плагин принимает RRULE строку напрямую
  if (apt.recurrenceRule) {
    // Используем RRULE строку напрямую, FullCalendar rrule плагин обработает её
    event.rrule = apt.recurrenceRule
    
    // Если указана дата окончания, добавляем UNTIL
    if (apt.recurrenceEndDate) {
      const untilDate = new Date(apt.recurrenceEndDate)
      const untilStr = untilDate.toISOString().replace(/[-:]/g, '').split('.')[0] + 'Z'
      event.rrule = event.rrule.replace(/UNTIL=[^;]+/i, '') + `;UNTIL=${untilStr}`
    }
    
    // Если указано количество повторений, добавляем COUNT
    if (apt.recurrenceCount && !apt.recurrenceEndDate) {
      event.rrule = event.rrule.replace(/COUNT=\d+/i, '') + `;COUNT=${apt.recurrenceCount}`
    }
  }
  
  return event
}

// Определение конфликтов (из старого компонента)
const detectConflicts = (appointments: AppointmentDto[]): Set<string> => {
  const conflicts = new Set<string>()
  const byDate = new Map<string, AppointmentDto[]>()
  
  appointments.forEach((a) => {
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
    
    // По ресурсу
    const byResource = new Map<string, AppointmentDto[]>()
    list.forEach((a) => {
      if (a.resourceId) {
        if (!byResource.has(a.resourceId)) byResource.set(a.resourceId, [])
        byResource.get(a.resourceId)!.push(a)
      }
    })
    byResource.forEach((arr) => {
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
}

export const FullCalendarSchedule = ({
  appointments,
  view,
  currentDate,
  onDateChange,
  onViewChange,
  onAppointmentClick,
  onAppointmentContext,
  onTimeSlotClick,
  onAppointmentDrag,
  onAppointmentResize,
  staff = [],
  resources = [],
  selectedIds = new Set<string>(),
  onToggleSelect,
  workStartHour = 9,
  workEndHour = 18,
}: FullCalendarScheduleProps) => {
  const calendarRef = useRef<any>(null)
  
  // Определение конфликтов
  const conflictIds = useMemo(() => detectConflicts(appointments), [appointments])
  
  // Преобразование назначений в события FullCalendar
  const events = useMemo(() => {
    const mappedEvents = appointments.map((apt) => appointmentToEvent(apt, conflictIds, selectedIds))
    
    // Для staff view добавляем resourceId для группировки по сотрудникам
    if (view === 'staff' && staff.length > 0) {
      return mappedEvents.map((event) => {
        const apt = event.extendedProps?.appointment as AppointmentDto
        if (apt?.staffId) {
          // Добавляем resourceId для группировки по сотрудникам
          return {
            ...event,
            resourceId: apt.staffId,
            resourceEditable: false,
          }
        }
        return event
      })
    }
    
    return mappedEvents
  }, [appointments, conflictIds, selectedIds, view, staff])
  
  // Подготовка ресурсов для staff view
  const calendarResources = useMemo(() => {
    if (view === 'staff' && staff.length > 0) {
      return staff
        .filter((s) => s.isActive !== false && !s.excludeFromSchedule)
        .map((s) => ({
          id: s.id,
          title: s.fullName || s.name || `Сотрудник ${s.id}`,
          eventColor: '#1976d2',
        }))
    }
    return undefined
  }, [view, staff])
  
  // Маппинг представлений
  const getFullCalendarView = (view: ScheduleView): string => {
    switch (view) {
      case 'day':
        return 'timeGridDay'
      case 'week':
        return 'timeGridWeek'
      case 'month':
        return 'dayGridMonth'
      case 'staff':
        // Используем ресурсное представление, если плагин установлен, иначе обычное недельное
        return resourceTimeGridPlugin ? 'resourceTimeGridWeek' : 'timeGridWeek'
      case 'resources':
        return 'timeGridWeek'
      default:
        return 'timeGridWeek'
    }
  }
  
  // Обработчик изменения представления
  const handleViewChange = (viewName: string) => {
    switch (viewName) {
      case 'timeGridDay':
        onViewChange('day')
        break
      case 'timeGridWeek':
        onViewChange('week')
        break
      case 'dayGridMonth':
        onViewChange('month')
        break
      case 'resourceTimeGridWeek':
      case 'resourceTimeGridDay':
        onViewChange('staff')
        break
      default:
        onViewChange('week')
    }
  }
  
  // Обработчик клика по событию
  const handleEventClick = (clickInfo: EventClickArg) => {
    const appointment = clickInfo.event.extendedProps.appointment as AppointmentDto
    if (clickInfo.jsEvent.ctrlKey || clickInfo.jsEvent.metaKey) {
      onToggleSelect?.(appointment.id)
    } else {
      onAppointmentClick?.(appointment)
    }
  }
  
  // Обработчик контекстного меню (через клик с правой кнопкой мыши)
  useEffect(() => {
    if (!onAppointmentContext) return

    const handleContextMenu = (e: MouseEvent) => {
      const target = e.target as HTMLElement
      const eventElement = target.closest('.fc-event')
      if (!eventElement) return
      
      e.preventDefault()
      
      // Получаем ID события через API календаря
      const calendarApi = calendarRef.current?.getApi()
      if (!calendarApi) return
      
      // Ищем событие, которое содержит кликнутый элемент
      const allEvents = calendarApi.getEvents()
      const clickedEvent = allEvents.find((evt: any) => {
        const evtEl = evt.el
        return evtEl && (evtEl === eventElement || evtEl.contains(eventElement))
      })
      
      if (clickedEvent) {
        const appointment = clickedEvent.extendedProps?.appointment as AppointmentDto
        if (appointment) {
          onAppointmentContext(e as any, appointment)
        }
      }
    }

    // Используем делегирование событий на уровне документа для контекстного меню
    document.addEventListener('contextmenu', handleContextMenu)
    return () => document.removeEventListener('contextmenu', handleContextMenu)
  }, [appointments, onAppointmentContext])
  
  // Обработчик выбора временного слота
  const handleDateSelect = (selectInfo: DateSelectArg) => {
    const start = new Date(selectInfo.start)
    const hour = start.getHours()
    onTimeSlotClick?.(start, hour)
    selectInfo.view.calendar.unselect()
  }
  
  // Обработчик перетаскивания события с проверкой конфликтов
  const handleEventDrop = async (dropInfo: EventDropArg) => {
    const appointment = dropInfo.event.extendedProps.appointment as AppointmentDto
    const newDate = dropInfo.event.start!
    const newEnd = dropInfo.event.end || new Date(newDate.getTime() + (appointment.durationMinutes * 60000))
    
    // Проверяем конфликты перед применением
    const durationMinutes = Math.round((newEnd.getTime() - newDate.getTime()) / 60000)
    
    // Визуальная обратная связь: временно помечаем как конфликт, если есть пересечения
    const overlappingAppointments = appointments.filter((apt) => {
      if (apt.id === appointment.id) return false
      if (apt.staffId !== appointment.staffId) return false
      
      const aptStart = new Date(apt.scheduledDateTime).getTime()
      const aptEnd = new Date(apt.endTime).getTime()
      const newStart = newDate.getTime()
      const newEndTime = newEnd.getTime()
      
      return (newStart < aptEnd && aptStart < newEndTime)
    })
    
    if (overlappingAppointments.length > 0) {
      // Показываем предупреждение, но все равно применяем изменение
      console.warn('Обнаружены конфликты при перетаскивании:', overlappingAppointments)
      // Можно показать toast-уведомление
    }
    
    await onAppointmentDrag?.(appointment.id, newDate)
  }
  
  // Обработчик изменения размера события с проверкой конфликтов
  const handleEventResize = async (resizeInfo: EventResizeArg) => {
    const appointment = resizeInfo.event.extendedProps.appointment as AppointmentDto
    const newStart = resizeInfo.event.start!
    const newEnd = resizeInfo.event.end!
    
    // Проверяем конфликты
    const overlappingAppointments = appointments.filter((apt) => {
      if (apt.id === appointment.id) return false
      if (apt.staffId !== appointment.staffId) return false
      
      const aptStart = new Date(apt.scheduledDateTime).getTime()
      const aptEnd = new Date(apt.endTime).getTime()
      const newStartTime = newStart.getTime()
      const newEndTime = newEnd.getTime()
      
      return (newStartTime < aptEnd && aptStart < newEndTime)
    })
    
    if (overlappingAppointments.length > 0) {
      console.warn('Обнаружены конфликты при изменении размера:', overlappingAppointments)
    }
    
    await onAppointmentResize?.(appointment.id, newStart, newEnd)
  }
  
  // Обработчик начала перетаскивания (для визуальной индикации)
  const handleEventDragStart = (dragInfo: any) => {
    // Можно добавить визуальную индикацию начала перетаскивания
    const appointment = dragInfo.event.extendedProps.appointment as AppointmentDto
    console.log('Начато перетаскивание назначения:', appointment.id)
  }
  
  // Обработчик во время перетаскивания (для проверки конфликтов на лету)
  const handleEventDrag = (dragInfo: any) => {
    // Проверяем конфликты в реальном времени во время перетаскивания
    const appointment = dragInfo.event.extendedProps.appointment as AppointmentDto
    const newStart = dragInfo.event.start
    const newEnd = dragInfo.event.end || new Date(newStart.getTime() + (appointment.durationMinutes * 60000))
    
    if (!newStart) return
    
    // Временно проверяем конфликты
    const overlappingAppointments = appointments.filter((apt) => {
      if (apt.id === appointment.id) return false
      if (apt.staffId !== appointment.staffId) return false
      
      const aptStart = new Date(apt.scheduledDateTime).getTime()
      const aptEnd = new Date(apt.endTime).getTime()
      const newStartTime = newStart.getTime()
      const newEndTime = newEnd.getTime()
      
      return (newStartTime < aptEnd && aptStart < newEndTime)
    })
    
    // Визуально помечаем конфликты
    if (overlappingAppointments.length > 0 && dragInfo.el) {
      dragInfo.el.style.borderColor = '#f44336'
      dragInfo.el.style.borderStyle = 'dashed'
      dragInfo.el.style.borderWidth = '3px'
    } else if (dragInfo.el) {
      dragInfo.el.style.borderColor = ''
      dragInfo.el.style.borderStyle = ''
      dragInfo.el.style.borderWidth = ''
    }
  }
  
  // Навигация по датам
  const navigateDate = (direction: 'prev' | 'next' | 'today') => {
    const calendarApi = calendarRef.current?.getApi()
    if (!calendarApi) return
    
    switch (direction) {
      case 'prev':
        calendarApi.prev()
        break
      case 'next':
        calendarApi.next()
        break
      case 'today':
        calendarApi.today()
        break
    }
    
    const newDate = calendarApi.getDate()
    onDateChange(newDate)
  }
  
  // Синхронизация currentDate с календарем
  useEffect(() => {
    const calendarApi = calendarRef.current?.getApi()
    if (calendarApi) {
      const calendarDate = calendarApi.getDate()
      if (calendarDate.toDateString() !== currentDate.toDateString()) {
        calendarApi.gotoDate(currentDate)
      }
    }
  }, [currentDate])
  
  // Кастомный рендеринг событий с детальной информацией
  const eventContent = (eventInfo: any) => {
    try {
      const apt = eventInfo.event?.extendedProps?.appointment as AppointmentDto
      if (!apt) return eventInfo.timeText || ''
      
      const hasConflict = eventInfo.event.extendedProps?.hasConflict || false
      const timeText = eventInfo.timeText || ''
      // Определяем тип представления из eventInfo или из пропсов компонента
      const viewType = eventInfo.view?.type || (view === 'month' ? 'dayGridMonth' : 'timeGridWeek')
      
      // Для месячного представления - улучшенный компактный вид
      if (viewType === 'dayGridMonth' || view === 'month') {
        const conflictIcon = hasConflict ? '<span class="fc-conflict-dot">⚠</span>' : ''
        // Определяем цветовую метку по типу формы обслуживания
        const formTypeColor = apt.formType === 0 ? '#1976d2' : apt.formType === 1 ? '#2e7d32' : '#ed6c02'
        const formTypeIcon = apt.formType === 0 ? '🏥' : apt.formType === 1 ? '🏨' : '🚗'
        // Сокращаем имена для компактности
        const shortPatient = apt.patientName.length > 20 ? apt.patientName.substring(0, 17) + '...' : apt.patientName
        const shortStaff = apt.staffName.length > 15 ? apt.staffName.substring(0, 12) + '...' : apt.staffName
        const shortService = apt.serviceName.length > 18 ? apt.serviceName.substring(0, 15) + '...' : apt.serviceName
        
        return {
          html: `<div class="fc-event-compact-month">
            ${conflictIcon}
            <div class="fc-event-compact-header">
              <span class="fc-event-time-month">${timeText}</span>
              <span class="fc-event-type-badge" style="background-color: ${formTypeColor}">${formTypeIcon}</span>
            </div>
            <div class="fc-event-compact-patient">${shortPatient}</div>
            <div class="fc-event-compact-service">${shortService}</div>
            <div class="fc-event-compact-staff">👨‍⚕️ ${shortStaff}</div>
          </div>`
        }
      }
      
      // Для дневного и недельного представления - детальный вид
      const conflictBadge = hasConflict ? '<span class="fc-conflict-badge">⚠</span>' : ''
      const resourceInfo = apt.resourceName ? `<div class="fc-event-resource">📍 ${apt.resourceName}</div>` : ''
      
      // Для staff view показываем более компактный вид с акцентом на пациенте
      const isStaffView = view === 'staff' || viewType.includes('resource')
      const staffViewContent = isStaffView 
        ? `<div class="fc-event-staff-view">
            ${conflictBadge}
            <div class="fc-event-time">${timeText}</div>
            <div class="fc-event-patient-staff"><strong>${apt.patientName}</strong></div>
            <div class="fc-event-service-staff">${apt.serviceName}</div>
            ${resourceInfo}
          </div>`
        : `<div class="fc-event-detailed">
            ${conflictBadge}
            <div class="fc-event-time">${timeText}</div>
            <div class="fc-event-patient"><strong>👤 Пациент:</strong> ${apt.patientName}</div>
            <div class="fc-event-staff"><strong>👨‍⚕️ Специалист:</strong> ${apt.staffName}</div>
            <div class="fc-event-service"><strong>🏥 Услуга:</strong> ${apt.serviceName}</div>
            ${resourceInfo}
          </div>`
      
      return {
        html: staffViewContent
      }
    } catch (error) {
      console.error('Error in eventContent:', error)
      return eventInfo.timeText || ''
    }
  }
  
  // Добавляем tooltip с полной информацией при наведении
  const eventDidMount = (eventInfo: any) => {
    try {
      const apt = eventInfo.event?.extendedProps?.appointment as AppointmentDto
      if (!apt || !eventInfo.el) return
      
      const start = new Date(apt.scheduledDateTime)
      const end = new Date(apt.endTime)
      const duration = apt.durationMinutes || Math.round((end.getTime() - start.getTime()) / 60000)
      const hasConflict = eventInfo.event.extendedProps?.hasConflict || false
      
      // Формируем текстовый tooltip (title поддерживает только текст)
      const tooltipLines = [
        `${format(start, 'dd.MM.yyyy HH:mm')} - ${format(end, 'HH:mm')} (${duration} мин)`,
        `Пациент: ${apt.patientName}`,
        `Специалист: ${apt.staffName}`,
        `Услуга: ${apt.serviceName}`,
        apt.resourceName ? `Ресурс: ${apt.resourceName}` : null,
        `Статус: ${apt.status}`,
        hasConflict ? '⚠ Пересечение во времени' : null,
      ].filter(Boolean)
      
      eventInfo.el.setAttribute('title', tooltipLines.join('\n'))
    } catch (error) {
      console.error('Error in eventDidMount:', error)
    }
  }
  
  return (
    <Paper>
      <Box sx={{ p: 2, display: 'flex', justifyContent: 'space-between', alignItems: 'center', flexWrap: 'wrap', gap: 1 }}>
        <Box sx={{ display: 'flex', alignItems: 'center', gap: 2 }}>
          <IconButton onClick={() => navigateDate('prev')} size="small">
            <ChevronLeftIcon />
          </IconButton>
          <IconButton onClick={() => navigateDate('today')} size="small">
            <TodayIcon />
          </IconButton>
          <IconButton onClick={() => navigateDate('next')} size="small">
            <ChevronRightIcon />
          </IconButton>
        </Box>
        <Box sx={{ display: 'flex', alignItems: 'center', gap: 1, flexWrap: 'wrap' }}>
          <Chip
            size="small"
            label="Амбулаторная"
            sx={{ borderLeft: '6px solid #1976d2' }}
            icon={<MedicalServicesIcon sx={{ fontSize: 16 }} />}
          />
          <Chip
            size="small"
            label="Стационарная"
            sx={{ borderLeft: '6px solid #2e7d32' }}
            icon={<LocalHospitalIcon sx={{ fontSize: 16 }} />}
          />
          <Chip
            size="small"
            label="Мобильная"
            sx={{ borderLeft: '6px solid #ed6c02' }}
            icon={<DirectionsCarFilledIcon sx={{ fontSize: 16 }} />}
          />
          <Divider orientation="vertical" flexItem sx={{ mx: 1 }} />
          <Chip size="small" color="primary" label="Запланировано" icon={<AccessTimeIcon sx={{ fontSize: 16 }} />} />
          <Chip size="small" color="success" label="Завершено" icon={<CheckCircleIcon sx={{ fontSize: 16 }} />} />
          <Chip size="small" color="warning" label="В работе" icon={<AccessTimeIcon sx={{ fontSize: 16 }} />} />
          <Chip size="small" color="error" label="Отменено" icon={<CancelIcon sx={{ fontSize: 16 }} />} />
        </Box>
      </Box>
      
      <Divider />
      
      <Box sx={{ p: 2 }}>
        <FullCalendar
          ref={calendarRef}
          plugins={[
            dayGridPlugin, 
            timeGridPlugin, 
            interactionPlugin, 
            rrulePlugin,
            ...(resourceTimeGridPlugin ? [resourceTimeGridPlugin] : [])
          ]}
          initialView={getFullCalendarView(view)}
          events={events}
          editable={true}
          droppable={true}
          selectable={true}
          selectMirror={true}
          dayMaxEvents={true}
          eventClick={handleEventClick}
          select={handleDateSelect}
          eventDrop={handleEventDrop}
          eventResize={handleEventResize}
          eventDragStart={handleEventDragStart}
          eventDrag={handleEventDrag}
          datesSet={(dateInfo) => {
            onDateChange(dateInfo.start)
            if (dateInfo?.view?.type) {
              handleViewChange(dateInfo.view.type)
            }
          }}
          headerToolbar={{
            left: 'prev,next today',
            center: 'title',
            right: view === 'staff' && resourceTimeGridPlugin
              ? 'resourceTimeGridWeek,resourceTimeGridDay' 
              : 'dayGridMonth,timeGridWeek,timeGridDay',
          }}
          {...(resourceTimeGridPlugin && calendarResources ? {
            resources: calendarResources,
            resourceGroupField: "title",
            resourceAreaWidth: "200px",
            resourceAreaColumns: [
              {
                field: 'title',
                headerContent: 'Сотрудник',
              },
            ],
          } : {})}
          slotMinTime={`${workStartHour.toString().padStart(2, '0')}:00:00`}
          slotMaxTime={`${workEndHour.toString().padStart(2, '0')}:00:00`}
          slotDuration="00:15:00"
          slotLabelInterval="01:00:00"
          allDaySlot={false}
          weekends={true}
          firstDay={1} // Понедельник
          height="auto"
          eventContent={eventContent}
          eventDidMount={eventDidMount}
          eventMinHeight={100}
          dayMaxEvents={view === 'month' ? 5 : false}
          moreLinkText={(num) => `+${num} еще`}
          eventOrder="start,-duration,title"
          slotEventOverlap={false}
          eventOverlap={false}
          nowIndicator={true}
          scrollTime="08:00:00"
          eventClassNames={(eventInfo: any) => {
            const classes: string[] = []
            try {
              if (eventInfo?.event?.extendedProps?.hasConflict) {
                classes.push('appointment-conflict')
              }
              if (eventInfo?.event?.extendedProps?.isSelected) {
                classes.push('appointment-selected')
              }
            } catch (error) {
              console.error('Error in eventClassNames:', error)
            }
            return classes
          }}
          eventTimeFormat={{
            hour: '2-digit',
            minute: '2-digit',
            hour12: false,
          }}
          slotLabelFormat={{
            hour: '2-digit',
            minute: '2-digit',
            hour12: false,
          }}
        />
      </Box>
      
      <style>{`
        .fc {
          font-family: 'Roboto', 'Helvetica', 'Arial', sans-serif;
        }
        .fc-toolbar-title {
          font-size: 1.5rem;
          font-weight: 500;
        }
        .fc-button {
          background-color: #1976d2;
          border-color: #1976d2;
          color: white;
          text-transform: none;
          font-weight: 500;
          padding: 6px 16px;
        }
        .fc-button:hover {
          background-color: #1565c0;
          border-color: #1565c0;
        }
        .fc-button-active {
          background-color: #0d47a1;
          border-color: #0d47a1;
        }
        .fc-event {
          border-radius: 6px;
          cursor: pointer;
          padding: 8px 10px !important;
          margin: 2px 4px !important;
          min-height: 100px !important;
          border-left: 4px solid rgba(255, 255, 255, 0.5) !important;
          box-shadow: 0 2px 4px rgba(0, 0, 0, 0.15) !important;
          transition: all 0.2s ease !important;
        }
        .fc-event:hover {
          opacity: 0.95;
          transform: translateY(-2px);
          box-shadow: 0 4px 8px rgba(0,0,0,0.25) !important;
          z-index: 10;
        }
        .fc-event-detailed {
          display: flex;
          flex-direction: column;
          gap: 4px;
          font-size: 12px;
          line-height: 1.4;
        }
        .fc-event-detailed .fc-event-time {
          font-weight: bold;
          font-size: 13px;
          margin-bottom: 4px;
          padding-bottom: 4px;
          border-bottom: 1px solid rgba(255, 255, 255, 0.3);
        }
        .fc-event-detailed .fc-event-patient,
        .fc-event-detailed .fc-event-staff,
        .fc-event-detailed .fc-event-service,
        .fc-event-detailed .fc-event-resource {
          white-space: nowrap;
          overflow: hidden;
          text-overflow: ellipsis;
        }
        .fc-event-detailed strong {
          font-weight: 600;
          margin-right: 4px;
        }
        .fc-event-staff-view {
          display: flex;
          flex-direction: column;
          gap: 3px;
          font-size: 12px;
          line-height: 1.4;
        }
        .fc-event-staff-view .fc-event-time {
          font-weight: bold;
          font-size: 12px;
          margin-bottom: 2px;
          padding-bottom: 2px;
          border-bottom: 1px solid rgba(255, 255, 255, 0.3);
        }
        .fc-event-staff-view .fc-event-patient-staff {
          font-weight: 600;
          font-size: 13px;
          white-space: nowrap;
          overflow: hidden;
          text-overflow: ellipsis;
        }
        .fc-event-staff-view .fc-event-service-staff {
          font-size: 11px;
          opacity: 0.9;
          white-space: nowrap;
          overflow: hidden;
          text-overflow: ellipsis;
        }
        .fc-event-compact-month {
          display: flex;
          flex-direction: column;
          gap: 2px;
          font-size: 11px;
          line-height: 1.3;
          padding: 4px 6px;
          position: relative;
        }
        .fc-event-compact-month .fc-event-compact-header {
          display: flex;
          align-items: center;
          justify-content: space-between;
          margin-bottom: 2px;
        }
        .fc-event-compact-month .fc-event-time-month {
          font-weight: bold;
          font-size: 10px;
          color: rgba(255, 255, 255, 0.95);
        }
        .fc-event-compact-month .fc-event-type-badge {
          width: 18px;
          height: 18px;
          border-radius: 50%;
          display: flex;
          align-items: center;
          justify-content: center;
          font-size: 10px;
          flex-shrink: 0;
        }
        .fc-event-compact-month .fc-event-compact-patient {
          font-weight: 600;
          font-size: 11px;
          white-space: nowrap;
          overflow: hidden;
          text-overflow: ellipsis;
          margin-bottom: 1px;
        }
        .fc-event-compact-month .fc-event-compact-service {
          font-size: 10px;
          opacity: 0.9;
          white-space: nowrap;
          overflow: hidden;
          text-overflow: ellipsis;
          margin-bottom: 1px;
        }
        .fc-event-compact-month .fc-event-compact-staff {
          font-size: 9px;
          opacity: 0.85;
          white-space: nowrap;
          overflow: hidden;
          text-overflow: ellipsis;
        }
        .fc-event-compact-month .fc-conflict-dot {
          position: absolute;
          top: 2px;
          right: 2px;
          background: rgba(244, 67, 54, 0.95);
          color: white;
          border-radius: 50%;
          width: 16px;
          height: 16px;
          display: flex;
          align-items: center;
          justify-content: center;
          font-size: 10px;
          font-weight: bold;
          z-index: 1;
        }
        .fc-event-compact {
          display: flex;
          align-items: center;
          gap: 4px;
          font-size: 11px;
          line-height: 1.3;
        }
        .fc-event-compact .fc-event-time {
          font-weight: bold;
          margin-right: 4px;
        }
        .fc-event-compact .fc-event-patient {
          font-weight: 500;
        }
        .fc-event-compact .fc-event-arrow {
          margin: 0 2px;
          opacity: 0.7;
        }
        .fc-event-compact .fc-event-staff {
          font-size: 10px;
          opacity: 0.9;
        }
        .fc-conflict-badge {
          position: absolute;
          top: 4px;
          right: 4px;
          background: rgba(244, 67, 54, 0.9);
          color: white;
          border-radius: 50%;
          width: 20px;
          height: 20px;
          display: flex;
          align-items: center;
          justify-content: center;
          font-size: 12px;
          font-weight: bold;
        }
        .fc-daygrid-event {
          padding: 6px 8px !important;
          min-height: 60px !important;
          font-size: 11px;
          border-radius: 4px;
          margin: 2px 0 !important;
          cursor: pointer;
          transition: all 0.2s ease;
        }
        .fc-daygrid-event:hover {
          transform: translateY(-1px);
          box-shadow: 0 3px 6px rgba(0, 0, 0, 0.2) !important;
          z-index: 5;
        }
        .fc-daygrid-day-events {
          margin-top: 4px;
        }
        .fc-daygrid-day-frame {
          min-height: 120px;
        }
        .fc-daygrid-day-top {
          margin-bottom: 4px;
        }
        /* Стили для ресурсного представления (staff view) */
        .fc-resource-area {
          background-color: #f5f5f5;
          border-right: 2px solid #e0e0e0;
        }
        .fc-resource-cell {
          padding: 8px 12px;
          font-weight: 500;
          border-bottom: 1px solid #e0e0e0;
        }
        .fc-resource-cell:hover {
          background-color: #eeeeee;
        }
        .fc-resource-time-col {
          background-color: #fafafa;
        }
        /* Улучшенное отображение для staff view без ресурсного плагина */
        .fc-timegrid-col.fc-staff-column {
          border-left: 3px solid #1976d2;
          background-color: rgba(25, 118, 210, 0.02);
        }
        .fc-timegrid-col.fc-staff-column .fc-timegrid-col-frame {
          padding-left: 8px;
        }
        .appointment-conflict {
          border: 3px dashed #f44336 !important;
          box-shadow: 0 0 8px rgba(244, 67, 54, 0.5) !important;
          animation: conflict-pulse 2s ease-in-out infinite;
          position: relative;
        }
        .appointment-conflict-animated::before {
          content: '⚠';
          position: absolute;
          top: -8px;
          right: -8px;
          background: #f44336;
          color: white;
          border-radius: 50%;
          width: 20px;
          height: 20px;
          display: flex;
          align-items: center;
          justify-content: center;
          font-size: 12px;
          font-weight: bold;
          z-index: 1000;
          box-shadow: 0 2px 4px rgba(0, 0, 0, 0.3);
        }
        @keyframes conflict-pulse {
          0%, 100% {
            box-shadow: 0 0 8px rgba(244, 67, 54, 0.5);
          }
          50% {
            box-shadow: 0 0 16px rgba(244, 67, 54, 0.8);
          }
        }
          border: 3px solid #f44336 !important;
          box-shadow: 0 0 12px rgba(244, 67, 54, 0.6) !important;
          animation: pulse-conflict 2s infinite;
        }
        @keyframes pulse-conflict {
          0%, 100% {
            box-shadow: 0 0 12px rgba(244, 67, 54, 0.6);
          }
          50% {
            box-shadow: 0 0 16px rgba(244, 67, 54, 0.8);
          }
        }
        .appointment-selected {
          border: 2px solid #2196f3 !important;
          box-shadow: 0 0 8px rgba(33, 150, 243, 0.4);
        }
        .fc-daygrid-day-number {
          font-weight: 500;
        }
        .fc-timegrid-slot {
          height: 60px;
        }
        .fc-timegrid-col {
          min-width: 180px;
        }
        .fc-timegrid-col-events {
          margin: 2px;
        }
        .fc-timegrid-event {
          margin: 2px 4px !important;
        }
        .fc-day-today {
          background-color: rgba(25, 118, 210, 0.08) !important;
        }
        .fc-col-header-cell-cushion {
          font-weight: 500;
        }
      `}</style>
    </Paper>
  )
}

