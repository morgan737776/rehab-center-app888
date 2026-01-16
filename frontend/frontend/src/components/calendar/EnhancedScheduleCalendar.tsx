import { useState, useMemo, useEffect } from 'react'
import {
  Box,
  Typography,
  Paper,
  Grid,
  Card,
  CardContent,
  Chip,
  Button,
  IconButton,
  Tooltip,
  Avatar,
  Divider,
  alpha,
} from '@mui/material'
import { AppointmentDto } from '@/services/appointments.service'
import { ScheduleView } from '@/types/schedule'
import {
  startOfWeek,
  endOfWeek,
  startOfMonth,
  endOfMonth,
  eachDayOfInterval,
  format,
  isSameDay,
  isToday,
  addDays,
  addWeeks,
  addMonths,
  subDays,
  subWeeks,
  subMonths,
  getHours,
  getMinutes,
} from 'date-fns'
import { ru } from 'date-fns/locale'
import { useDrag, useDrop } from 'react-dnd'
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

interface EnhancedScheduleCalendarProps {
  appointments: AppointmentDto[]
  view: ScheduleView
  currentDate: Date
  onDateChange: (date: Date) => void
  onViewChange: (view: ScheduleView) => void
  onAppointmentClick?: (appointment: AppointmentDto) => void
  onAppointmentContext?: (event: React.MouseEvent, appointment: AppointmentDto) => void
  onTimeSlotClick?: (date: Date, hour: number) => void
  onAppointmentDrag?: (appointmentId: string, newDate: Date, newStaffId?: string) => void
  staff?: any[]
  resources?: any[]
  selectedIds?: Set<string>
  onToggleSelect?: (appointmentId: string) => void
  workStartHour?: number
  workEndHour?: number
}

const hours = Array.from({ length: 14 }, (_, i) => i + 7) // 7:00 - 20:00

const getStatusColor = (status: string) => {
  switch (status.toLowerCase()) {
    case 'scheduled':
      return 'primary'
    case 'completed':
      return 'success'
    case 'cancelled':
      return 'error'
    case 'inprogress':
      return 'warning'
    case 'noshow':
      return 'default'
    default:
      return 'default'
  }
}

// Улучшенная цветовая схема согласно требованиям ЭТАПА 1
// Scheduled=Blue, InProgress=Orange, Completed=Green, Cancelled=Gray
const getStatusColorHex = (status: string, formType: number) => {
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

// Градиент для карточек назначений
const getAppointmentGradient = (status: string, formType: number) => {
  const baseColor = getStatusColorHex(status, formType)
  return `linear-gradient(135deg, ${baseColor} 0%, ${baseColor}dd 100%)`
}

const getFormTypeColor = (formType: number) => {
  switch (formType) {
    case 0: // Outpatient
      return '#1976d2'
    case 1: // Inpatient
      return '#2e7d32'
    case 2: // Mobile
      return '#ed6c02'
    default:
      return '#757575'
  }
}

const getStatusIcon = (status: string) => {
  const s = status.toLowerCase()
  if (s === 'scheduled') return <AccessTimeIcon sx={{ fontSize: 14 }} />
  if (s === 'completed') return <CheckCircleIcon sx={{ fontSize: 14 }} />
  if (s === 'cancelled') return <CancelIcon sx={{ fontSize: 14 }} />
  if (s === 'inprogress') return <AccessTimeIcon sx={{ fontSize: 14 }} />
  if (s === 'noshow') return <WarningAmberIcon sx={{ fontSize: 14 }} />
  return null
}

const getFormTypeIcon = (formType: number) => {
  if (formType === 0) return <MedicalServicesIcon sx={{ fontSize: 14 }} />
  if (formType === 1) return <LocalHospitalIcon sx={{ fontSize: 14 }} />
  return <DirectionsCarFilledIcon sx={{ fontSize: 14 }} />
}

// Компонент назначания с возможностью drag
const DraggableAppointment = ({
  appointment,
  onClick,
  onDrag,
  compact,
  hasConflict,
  selected,
  onContextMenu,
  onToggleSelect,
}: {
  appointment: AppointmentDto
  onClick?: (appointment: AppointmentDto) => void
  onDrag?: (appointmentId: string, newDate: Date, newStaffId?: string) => void
  compact?: boolean
  hasConflict?: boolean
  selected?: boolean
  onContextMenu?: (e: React.MouseEvent, appointment: AppointmentDto) => void
  onToggleSelect?: (appointmentId: string) => void
}) => {
  const color = getStatusColor(appointment.status)
  const formColor = getFormTypeColor(appointment.formType)

  const [{ isDragging }, drag] = useDrag(() => ({
    type: 'appointment',
    item: { id: appointment.id, appointment },
    collect: (monitor) => ({
      isDragging: monitor.isDragging(),
    }),
  }))

  const appointmentColor = getStatusColorHex(appointment.status, appointment.formType)
  const appointmentGradient = getAppointmentGradient(appointment.status, appointment.formType)

  const content = (
    <Card
      ref={drag}
      sx={{
        mb: compact ? 0.25 : 0.5,
        cursor: 'grab',
        borderLeft: `4px solid ${appointmentColor}`,
        background: appointmentGradient,
        color: 'white',
        opacity: isDragging ? 0.5 : hasConflict ? 0.9 : 1,
        border: hasConflict ? '2px solid' : selected ? '2px solid' : 'none',
        borderColor: hasConflict ? '#f44336' : selected ? '#2196f3' : 'transparent',
        boxShadow: hasConflict 
          ? '0 4px 8px rgba(244, 67, 54, 0.4)' 
          : selected 
          ? '0 4px 8px rgba(33, 150, 243, 0.3)'
          : '0 2px 4px rgba(0,0,0,0.1)',
        transition: 'all 0.2s ease-in-out',
        position: 'relative',
        '&::before': hasConflict ? {
          content: '""',
          position: 'absolute',
          top: 0,
          left: 0,
          right: 0,
          bottom: 0,
          background: 'repeating-linear-gradient(45deg, transparent, transparent 5px, rgba(244, 67, 54, 0.1) 5px, rgba(244, 67, 54, 0.1) 10px)',
          pointerEvents: 'none',
        } : {},
        '&:hover': {
          transform: 'translateY(-2px) scale(1.02)',
          boxShadow: hasConflict 
            ? '0 6px 12px rgba(244, 67, 54, 0.5)' 
            : '0 4px 8px rgba(0,0,0,0.2)',
          zIndex: 10,
        },
        '&:active': {
          cursor: 'grabbing',
          transform: 'scale(0.98)',
        },
      }}
      onClick={(e) => {
        e.stopPropagation()
        if (e.ctrlKey || e.metaKey) {
          onToggleSelect?.(appointment.id)
        } else {
          onClick?.(appointment)
        }
      }}
      onContextMenu={(e) => {
        e.preventDefault()
        e.stopPropagation()
        onContextMenu?.(e, appointment)
      }}
    >
      <CardContent sx={{ p: compact ? 0.75 : 1, '&:last-child': { pb: compact ? 0.75 : 1 } }}>
        <Box sx={{ display: 'flex', alignItems: 'center', gap: 0.75, mb: 0.25, flexWrap: 'wrap' }}>
          <Chip
            size="small"
            sx={{
              height: 20,
              fontSize: '0.7rem',
              backgroundColor: 'rgba(255, 255, 255, 0.25)',
              color: 'white',
              border: '1px solid rgba(255, 255, 255, 0.5)',
              px: 0.5,
              fontWeight: 'bold',
            }}
            icon={getFormTypeIcon(appointment.formType)}
            label={format(new Date(appointment.scheduledDateTime), 'HH:mm') + '–' + format(new Date(appointment.endTime), 'HH:mm')}
          />
          {hasConflict && (
            <Chip
              label="⚠ Конфликт"
              sx={{ 
                height: 20, 
                fontSize: '0.7rem',
                backgroundColor: '#f44336',
                color: 'white',
                fontWeight: 'bold',
                animation: 'pulse 2s infinite',
                '@keyframes pulse': {
                  '0%, 100%': { opacity: 1 },
                  '50%': { opacity: 0.7 },
                },
              }}
            />
          )}
          {getStatusIcon(appointment.status)}
        </Box>
        <Box sx={{ display: 'flex', flexDirection: 'column', gap: 0.25, mb: 0.25 }}>
          <Typography variant={compact ? 'caption' : 'body2'} noWrap fontWeight="bold" sx={{ color: 'white', fontSize: compact ? '0.7rem' : '0.75rem' }}>
            {appointment.patientName}
          </Typography>
          <Typography variant="caption" sx={{ color: 'rgba(255, 255, 255, 0.9)', fontSize: compact ? '0.65rem' : '0.7rem' }} noWrap>
            {appointment.serviceName}
          </Typography>
          <Typography variant="caption" sx={{ color: 'rgba(255, 255, 255, 0.8)', fontSize: compact ? '0.6rem' : '0.65rem' }} noWrap>
            {appointment.staffName}
          </Typography>
        </Box>
        {appointment.resourceName && (
          <Typography variant="caption" display="block" sx={{ color: 'rgba(255, 255, 255, 0.7)' }} noWrap>
            {appointment.resourceName}
          </Typography>
        )}
        {!compact && (
          <Box sx={{ mt: 0.5 }}>
            <Chip
              label={appointment.status}
              size="small"
              sx={{ height: 18, fontSize: '0.65rem' }}
              color={color as any}
              icon={getStatusIcon(appointment.status)}
            />
          </Box>
        )}
      </CardContent>
    </Card>
  )

  return (
    <Tooltip
      title={
        <Box sx={{ p: 0.5 }}>
          <Typography variant="caption" display="block">
            {format(new Date(appointment.scheduledDateTime), 'dd.MM.yyyy HH:mm')} · {appointment.durationMinutes} мин
          </Typography>
          <Typography variant="caption" display="block">
            Пациент: {appointment.patientName}
          </Typography>
          <Typography variant="caption" display="block">
            Специалист: {appointment.staffName}
          </Typography>
          <Typography variant="caption" display="block">
            Услуга: {appointment.serviceName}
          </Typography>
          {appointment.resourceName && (
            <Typography variant="caption" display="block">
              Ресурс: {appointment.resourceName}
            </Typography>
          )}
          <Typography variant="caption" display="block">
            Статус: {appointment.status}
          </Typography>
          {hasConflict && (
            <Typography variant="caption" color="error" display="block">
              Пересечение во времени
            </Typography>
          )}
        </Box>
      }
      arrow
      placement="top"
    >
      {content}
    </Tooltip>
  )
}

export const EnhancedScheduleCalendar = ({
  appointments,
  view,
  currentDate,
  onDateChange,
  onViewChange,
  onAppointmentClick,
  onAppointmentContext,
  onTimeSlotClick,
  onAppointmentDrag,
  staff = [],
  resources = [],
  selectedIds = new Set<string>(),
  onToggleSelect,
  workStartHour = 9,
  workEndHour = 18,
}: EnhancedScheduleCalendarProps) => {

  const [compact, setCompact] = useState(false)

  // Подсветка конфликтов по сотруднику и ресурсу
  const conflictIds = useMemo(() => {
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
  }, [appointments])

  const getViewRange = () => {
    switch (view) {
      case 'day':
        return [currentDate]
      case 'week':
        return eachDayOfInterval({
          start: startOfWeek(currentDate, { locale: ru }),
          end: endOfWeek(currentDate, { locale: ru }),
        })
      case 'month':
        return eachDayOfInterval({
          start: startOfMonth(currentDate),
          end: endOfMonth(currentDate),
        })
      default:
        return [currentDate]
    }
  }

  const dates = useMemo(() => getViewRange(), [view, currentDate])

  const getAppointmentsForDate = (date: Date) => {
    return appointments.filter((apt) => isSameDay(new Date(apt.scheduledDateTime), date))
  }

  const isWeekend = (date: Date) => {
    const d = date.getDay()
    return d === 0 || d === 6
  }

  const getAppointmentsForStaff = (staffId: string, date: Date) => {
    return getAppointmentsForDate(date).filter((apt) => apt.staffId === staffId)
  }

  const getAppointmentsForResource = (resourceId: string, date: Date) => {
    return getAppointmentsForDate(date).filter((apt) => apt.resourceId === resourceId)
  }

  const navigateDate = (direction: 'prev' | 'next' | 'today') => {
    let newDate: Date
    switch (direction) {
      case 'prev':
        if (view === 'day') newDate = subDays(currentDate, 1)
        else if (view === 'week' || view === 'staff' || view === 'resources')
          newDate = subWeeks(currentDate, 1)
        else newDate = subMonths(currentDate, 1)
        break
      case 'next':
        if (view === 'day') newDate = addDays(currentDate, 1)
        else if (view === 'week' || view === 'staff' || view === 'resources')
          newDate = addWeeks(currentDate, 1)
        else newDate = addMonths(currentDate, 1)
        break
      case 'today':
        newDate = new Date()
        break
      default:
        newDate = currentDate
    }
    onDateChange(newDate)
  }

  // Drop zone для временных слотов с улучшенной визуализацией
  const DropSlot = ({ date, hour, children }: { date: Date; hour: number; children: React.ReactNode }) => {
    const [{ isOver, canDrop }, drop] = useDrop(() => ({
      accept: 'appointment',
      drop: (item: { id: string; appointment: AppointmentDto }) => {
        if (onAppointmentDrag) {
          const targetDate = new Date(date)
          targetDate.setHours(hour, 0, 0, 0)
          onAppointmentDrag(item.id, targetDate)
        }
      },
      collect: (monitor) => ({
        isOver: monitor.isOver(),
        canDrop: monitor.canDrop(),
      }),
    }))

    return (
      <Box
        ref={drop}
        sx={{
          bgcolor: isOver 
            ? canDrop 
              ? 'success.light' 
              : 'error.light'
            : 'transparent',
          border: isOver 
            ? canDrop 
              ? '2px dashed #4caf50' 
              : '2px dashed #f44336'
            : 'none',
          borderRadius: isOver ? 1 : 0,
          transition: 'all 0.2s ease-in-out',
          minHeight: isOver ? 60 : 'auto',
          position: 'relative',
          '&::after': isOver ? {
            content: canDrop ? '"✓ Можно разместить"' : '"⚠ Конфликт"',
            position: 'absolute',
            top: '50%',
            left: '50%',
            transform: 'translate(-50%, -50%)',
            color: canDrop ? '#4caf50' : '#f44336',
            fontWeight: 'bold',
            fontSize: '0.75rem',
            pointerEvents: 'none',
            zIndex: 1000,
            bgcolor: 'white',
            px: 1,
            py: 0.5,
            borderRadius: 1,
            boxShadow: 2,
          } : {},
        }}
      >
        {children}
      </Box>
    )
  }

  // Представление "День"
  const renderDayView = () => {
    const dayAppointments = getAppointmentsForDate(currentDate)
    const currentHour = new Date().getHours()
    const currentMinute = new Date().getMinutes()

    return (
      <Box sx={{ maxHeight: '75vh', overflowY: 'auto', borderRadius: 2, border: '1px solid', borderColor: 'divider', bgcolor: 'background.paper' }}>
        {hours.map((hour) => {
          const hourAppointments = dayAppointments.filter((apt) => {
            const aptStart = new Date(apt.scheduledDateTime)
            const aptEnd = new Date(apt.endTime)
            const aptStartHour = getHours(aptStart)
            const aptEndHour = getHours(aptEnd)
            const aptStartMin = getMinutes(aptStart)
            const aptEndMin = getMinutes(aptEnd)
            
            // Проверяем пересечение с текущим часом
            if (hour === aptStartHour) return true
            if (hour > aptStartHour && hour < aptEndHour) return true
            if (hour === aptEndHour && aptEndMin > 0) return true
            if (hour === aptStartHour - 1 && aptStartMin > 0 && aptStartMin < 60) return false
            return false
          }).sort((a, b) => {
            const aStart = new Date(a.scheduledDateTime).getTime()
            const bStart = new Date(b.scheduledDateTime).getTime()
            return aStart - bStart
          })

          const isWorkHour = hour >= workStartHour && hour < workEndHour
          const isPast = isToday(currentDate) && hour < currentHour
          const isCurrentHour = isToday(currentDate) && hour === currentHour

          return (
            <DropSlot key={hour} date={currentDate} hour={hour}>
              <Box
                sx={{
                  borderBottom: '1px solid',
                  borderColor: 'divider',
                  minHeight: 100,
                  position: 'relative',
                  p: 1.5,
                  bgcolor: !isWorkHour
                    ? alpha('#9e9e9e', 0.08)
                    : isPast
                    ? alpha('#e0e0e0', 0.3)
                    : isCurrentHour
                    ? alpha('#1976d2', 0.08)
                    : 'transparent',
                  '&:hover': {
                    bgcolor: isWorkHour ? alpha('#1976d2', 0.12) : alpha('#9e9e9e', 0.12),
                    cursor: 'pointer',
                  },
                  transition: 'background-color 0.2s',
                }}
                onClick={() => onTimeSlotClick?.(currentDate, hour)}
              >
                <Box sx={{ display: 'flex', alignItems: 'flex-start', gap: 2 }}>
                  {/* Временная метка */}
                  <Box
                    sx={{
                      minWidth: 60,
                      display: 'flex',
                      flexDirection: 'column',
                      alignItems: 'center',
                      pt: 0.5,
                    }}
                  >
                    <Typography
                      variant="body2"
                      fontWeight={isCurrentHour ? 'bold' : 'normal'}
                      color={!isWorkHour ? 'text.secondary' : isCurrentHour ? 'primary.main' : 'text.primary'}
                    >
                      {hour.toString().padStart(2, '0')}:00
                    </Typography>
                    {!isWorkHour && (
                      <Chip
                        label="Вне работы"
                        size="small"
                        sx={{ height: 16, fontSize: '0.6rem', mt: 0.5 }}
                        variant="outlined"
                      />
                    )}
                  </Box>

                  {/* Назначения */}
                  <Box sx={{ flex: 1, display: 'flex', flexWrap: 'wrap', gap: 1, minHeight: 80 }}>
                    {hourAppointments.length === 0 ? (
                      <Typography variant="caption" color="text.secondary" sx={{ alignSelf: 'center', ml: 2 }}>
                        Нет назначений
                      </Typography>
                    ) : (
                      hourAppointments.map((apt) => (
                        <DraggableAppointment
                          key={apt.id}
                          appointment={apt}
                          onClick={onAppointmentClick}
                          onDrag={onAppointmentDrag}
                          compact={false}
                          hasConflict={conflictIds.has(apt.id)}
                          selected={selectedIds.has(apt.id)}
                          onContextMenu={onAppointmentContext}
                          onToggleSelect={onToggleSelect}
                        />
                      ))
                    )}
                  </Box>
                </Box>

                {/* Текущая линия времени */}
                {isCurrentHour && (
                  <Box
                    sx={{
                      position: 'absolute',
                      left: 0,
                      right: 0,
                      top: `${8 + (currentMinute / 60) * 100}px`,
                      height: 3,
                      bgcolor: 'error.main',
                      zIndex: 10,
                      boxShadow: '0 0 4px rgba(211, 47, 47, 0.5)',
                      '&::before': {
                        content: '""',
                        position: 'absolute',
                        left: -6,
                        top: -3,
                        width: 0,
                        height: 0,
                        borderTop: '4.5px solid transparent',
                        borderBottom: '4.5px solid transparent',
                        borderRight: '6px solid',
                        borderRightColor: 'error.main',
                      },
                    }}
                  />
                )}
              </Box>
            </DropSlot>
          )
        })}
      </Box>
    )
  }

  // Представление "Неделя"
  const renderWeekView = () => {
    return (
      <Box sx={{ border: '1px solid', borderColor: 'divider', borderRadius: 2, overflow: 'hidden', bgcolor: 'background.paper' }}>
        {/* Заголовок с часами */}
        <Grid container>
          <Grid item xs={1.5} sx={{ p: 1, borderRight: '1px solid', borderColor: 'divider', bgcolor: 'grey.50' }}>
            <Typography variant="caption" color="text.secondary" fontWeight="bold">
              Время
            </Typography>
          </Grid>
          {dates.map((date) => (
            <Grid
              item
              xs
              key={date.toString()}
              sx={{
                p: 1,
                textAlign: 'center',
                borderRight: '1px solid',
                borderColor: 'divider',
                bgcolor: isToday(date)
                  ? alpha('#1976d2', 0.1)
                  : isWeekend(date)
                  ? alpha('#9c27b0', 0.05)
                  : 'grey.50',
                borderBottom: '2px solid',
                borderBottomColor: isToday(date) ? 'primary.main' : 'transparent',
              }}
            >
              <Typography
                variant="caption"
                display="block"
                color={isWeekend(date) ? 'text.secondary' : 'text.primary'}
                fontWeight={isToday(date) ? 'bold' : 'normal'}
              >
                {format(date, 'EEE', { locale: ru })}
              </Typography>
              <Typography
                variant="subtitle2"
                fontWeight={isToday(date) ? 'bold' : 'normal'}
                color={isToday(date) ? 'primary.main' : 'text.primary'}
              >
                {format(date, 'd MMM', { locale: ru })}
              </Typography>
              <Chip
                label={`${getAppointmentsForDate(date).length} назначений`}
                size="small"
                sx={{ height: 18, fontSize: '0.65rem', mt: 0.5 }}
                color={getAppointmentsForDate(date).length > 0 ? 'primary' : 'default'}
                variant="outlined"
              />
            </Grid>
          ))}
        </Grid>

        {/* Сетка времени */}
        <Box sx={{ maxHeight: '70vh', overflowY: 'auto' }}>
          {hours.map((hour) => {
            const isWorkHour = hour >= workStartHour && hour < workEndHour
            return (
              <Grid container key={hour} sx={{ borderBottom: '1px solid', borderColor: 'divider' }}>
                {/* Колонка времени */}
                <Grid
                  item
                  xs={1.5}
                  sx={{
                    p: 1,
                    borderRight: '1px solid',
                    borderColor: 'divider',
                    bgcolor: !isWorkHour ? alpha('#9e9e9e', 0.05) : 'transparent',
                    display: 'flex',
                    alignItems: 'center',
                    justifyContent: 'center',
                  }}
                >
                  <Typography variant="caption" color={!isWorkHour ? 'text.secondary' : 'text.primary'}>
                    {hour.toString().padStart(2, '0')}:00
                  </Typography>
                </Grid>

                {/* Колонки дней */}
                {dates.map((date) => {
                  const dayAppointments = getAppointmentsForDate(date).filter((apt) => {
                    const aptHour = getHours(new Date(apt.scheduledDateTime))
                    return aptHour === hour
                  })

                  const isCurrentHour = isToday(date) && hour === getHours(new Date())
                  const isPast = isToday(date) && hour < getHours(new Date())

                  return (
                    <Grid
                      item
                      xs
                      key={`${date.toString()}-${hour}`}
                      sx={{
                        p: 0.5,
                        borderRight: '1px solid',
                        borderColor: 'divider',
                        minHeight: 80,
                        position: 'relative',
                        bgcolor: !isWorkHour
                          ? alpha('#9e9e9e', 0.03)
                          : isPast
                          ? alpha('#e0e0e0', 0.2)
                          : isCurrentHour
                          ? alpha('#1976d2', 0.05)
                          : 'transparent',
                        '&:hover': {
                          bgcolor: isWorkHour ? alpha('#1976d2', 0.1) : alpha('#9e9e9e', 0.08),
                        },
                      }}
                      onClick={() => onTimeSlotClick?.(date, hour)}
                    >
                      <DropSlot date={date} hour={hour}>
                        <Box sx={{ display: 'flex', flexDirection: 'column', gap: 0.5 }}>
                          {dayAppointments.map((apt) => (
                            <DraggableAppointment
                              key={apt.id}
                              appointment={apt}
                              onClick={onAppointmentClick}
                              onDrag={onAppointmentDrag}
                              compact
                              hasConflict={conflictIds.has(apt.id)}
                              selected={selectedIds.has(apt.id)}
                              onContextMenu={onAppointmentContext}
                              onToggleSelect={onToggleSelect}
                            />
                          ))}
                        </Box>
                      </DropSlot>
                      {/* Текущая линия времени */}
                      {isCurrentHour && (
                        <Box
                          sx={{
                            position: 'absolute',
                            left: 4,
                            right: 4,
                            top: `${8 + (new Date().getMinutes() / 60) * 80}px`,
                            height: 2,
                            bgcolor: 'error.main',
                            zIndex: 10,
                            borderRadius: 1,
                          }}
                        />
                      )}
                    </Grid>
                  )
                })}
              </Grid>
            )
          })}
        </Box>
      </Box>
    )
  }

  // Представление "Месяц"
  const renderMonthView = () => {
    const monthStart = startOfMonth(currentDate)
    const monthEnd = endOfMonth(currentDate)
    const calendarDays = eachDayOfInterval({ start: monthStart, end: monthEnd })
    
    // Добавляем пустые дни в начале месяца для правильного отображения
    const firstDayOfWeek = monthStart.getDay()
    const daysToAdd = firstDayOfWeek === 0 ? 6 : firstDayOfWeek - 1
    const emptyDays = Array.from({ length: daysToAdd }, (_, i) => null)
    const allDays = [...emptyDays, ...calendarDays]

    return (
      <Box sx={{ border: '1px solid', borderColor: 'divider', borderRadius: 2, overflow: 'hidden', bgcolor: 'background.paper' }}>
        {/* Заголовки дней недели */}
        <Grid container>
          {['Пн', 'Вт', 'Ср', 'Чт', 'Пт', 'Сб', 'Вс'].map((day, index) => (
            <Grid
              item
              xs
              key={day}
              sx={{
                textAlign: 'center',
                p: 1.5,
                fontWeight: 'bold',
                bgcolor: 'grey.100',
                borderRight: index < 6 ? '1px solid' : 'none',
                borderColor: 'divider',
                borderBottom: '2px solid',
                borderBottomColor: 'divider',
              }}
            >
              <Typography variant="subtitle2" color={index >= 5 ? 'error.main' : 'text.primary'}>
                {day}
              </Typography>
            </Grid>
          ))}
        </Grid>

        {/* Календарная сетка */}
        <Grid container>
          {allDays.map((date, index) => {
            if (!date) {
              return (
                <Grid
                  item
                  xs
                  key={`empty-${index}`}
                  sx={{
                    border: '1px solid',
                    borderColor: 'divider',
                    minHeight: 120,
                    bgcolor: 'grey.50',
                  }}
                />
              )
            }

            const dayAppointments = getAppointmentsForDate(date)
            const uniqueStaff = new Set(dayAppointments.map((a) => a.staffId)).size
            const uniquePatients = new Set(dayAppointments.map((a) => a.patientId)).size
            const isWeekendDay = isWeekend(date)

            return (
              <Grid
                item
                xs
                key={date.toString()}
                sx={{
                  border: '1px solid',
                  borderColor: 'divider',
                  minHeight: 120,
                  p: 1,
                  bgcolor: isToday(date)
                    ? alpha('#1976d2', 0.1)
                    : isWeekendDay
                    ? alpha('#f3e5f5', 0.3)
                    : 'background.paper',
                  borderLeft: isToday(date) ? '4px solid' : '1px solid',
                  borderLeftColor: isToday(date) ? 'primary.main' : 'divider',
                  cursor: 'pointer',
                  '&:hover': {
                    bgcolor: isToday(date) ? alpha('#1976d2', 0.15) : 'action.hover',
                  },
                  transition: 'background-color 0.2s',
                }}
                onClick={() => {
                  onDateChange(date)
                  onViewChange('day')
                }}
              >
                <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'flex-start', mb: 0.5 }}>
                  <Typography
                    variant="body2"
                    sx={{
                      fontWeight: isToday(date) ? 'bold' : 'normal',
                      color: isToday(date) ? 'primary.main' : isWeekendDay ? 'text.secondary' : 'text.primary',
                    }}
                  >
                    {format(date, 'd')}
                  </Typography>
                  {dayAppointments.length > 0 && (
                    <Chip
                      label={dayAppointments.length}
                      size="small"
                      sx={{
                        height: 20,
                        fontSize: '0.7rem',
                        minWidth: 24,
                        bgcolor: isToday(date) ? 'primary.main' : 'primary.light',
                        color: isToday(date) ? 'white' : 'primary.contrastText',
                      }}
                    />
                  )}
                </Box>

                <Box sx={{ display: 'flex', flexDirection: 'column', gap: 0.5, mt: 0.5 }}>
                  {dayAppointments.slice(0, 3).map((apt) => (
                    <Chip
                      key={apt.id}
                      label={`${format(new Date(apt.scheduledDateTime), 'HH:mm')} ${apt.patientName.split(' ')[0]}`}
                      size="small"
                      sx={{
                        fontSize: '0.65rem',
                        height: 20,
                        cursor: 'pointer',
                        borderLeft: `3px solid ${getFormTypeColor(apt.formType)}`,
                        justifyContent: 'flex-start',
                        '&:hover': {
                          bgcolor: `${getStatusColor(apt.status)}.main`,
                          color: 'white',
                        },
                      }}
                      color={getStatusColor(apt.status) as any}
                      onClick={(e) => {
                        e.stopPropagation()
                        onAppointmentClick?.(apt)
                      }}
                    />
                  ))}
                  {dayAppointments.length > 3 && (
                    <Typography variant="caption" color="text.secondary" sx={{ fontStyle: 'italic' }}>
                      +{dayAppointments.length - 3} еще
                    </Typography>
                  )}
                </Box>

                {/* Статистика дня */}
                {dayAppointments.length > 0 && (
                  <Box sx={{ mt: 1, pt: 0.5, borderTop: '1px dashed', borderColor: 'divider' }}>
                    <Box sx={{ display: 'flex', justifyContent: 'space-between', gap: 0.5 }}>
                      <Typography variant="caption" color="text.secondary" sx={{ fontSize: '0.65rem' }}>
                        Пациенты: {uniquePatients}
                      </Typography>
                      <Typography variant="caption" color="text.secondary" sx={{ fontSize: '0.65rem' }}>
                        Сотрудники: {uniqueStaff}
                      </Typography>
                    </Box>
                  </Box>
                )}
              </Grid>
            )
          })}
        </Grid>
      </Box>
    )
  }

  // Представление "По персоналу"
  const renderStaffView = () => {
    const weekDates = eachDayOfInterval({
      start: startOfWeek(currentDate, { locale: ru }),
      end: endOfWeek(currentDate, { locale: ru }),
    })

    const StaffDropZone = ({ staffId, date, children }: { staffId: string; date: Date; children: React.ReactNode }) => {
      const [{ isOver }, drop] = useDrop(() => ({
        accept: 'appointment',
        drop: (item: { id: string; appointment: AppointmentDto }) => {
          if (onAppointmentDrag) {
            const targetDate = new Date(date)
            targetDate.setHours(
              getHours(new Date(item.appointment.scheduledDateTime)),
              getMinutes(new Date(item.appointment.scheduledDateTime)),
              0,
              0
            )
            onAppointmentDrag(item.id, targetDate, staffId)
          }
        },
        collect: (monitor) => ({
          isOver: monitor.isOver(),
        }),
      }))

      return (
        <Box
          ref={drop}
          sx={{
            bgcolor: isOver ? 'action.selected' : 'transparent',
            transition: 'background-color 0.2s',
          }}
        >
          {children}
        </Box>
      )
    }

    return (
      <Box sx={{ overflowX: 'auto' }}>
        <Grid container sx={{ minWidth: 1200 }}>
          {/* Заголовок с датами */}
          <Grid item xs={12}>
            <Grid container>
              <Grid item xs={2} sx={{ p: 1, borderRight: 1, borderColor: 'divider' }}>
                <Typography variant="subtitle2" fontWeight="bold">
                  Специалист
                </Typography>
              </Grid>
              {weekDates.map((date) => (
                <Grid
                  item
                  xs
                  key={date.toString()}
                  sx={{
                    p: 1,
                    textAlign: 'center',
                    borderRight: 1,
                    borderColor: 'divider',
                    bgcolor: isToday(date) ? 'action.selected' : 'background.paper',
                  }}
                >
                  <Typography variant="caption" display="block">
                    {format(date, 'EEE', { locale: ru })}
                  </Typography>
                  <Typography variant="subtitle2" fontWeight={isToday(date) ? 'bold' : 'normal'}>
                    {format(date, 'd MMM', { locale: ru })}
                  </Typography>
                </Grid>
              ))}
            </Grid>
          </Grid>

          {/* Строки для каждого сотрудника */}
          {staff.map((s) => (
            <Grid item xs={12} key={s.id}>
              <Grid container>
                <Grid
                  item
                  xs={2}
                  sx={{
                    p: 1,
                    borderRight: 1,
                    borderBottom: 1,
                    borderColor: 'divider',
                  }}
                >
                  <Box sx={{ display: 'flex', alignItems: 'center', gap: 1 }}>
                    <Avatar sx={{ width: 32, height: 32, bgcolor: 'primary.main' }}>
                      {(s.firstName?.[0] || s.lastName?.[0] || 'U').toUpperCase()}
                    </Avatar>
                    <Box>
                      <Typography variant="body2" fontWeight="bold">
                        {s.fullName || `${s.firstName || ''} ${s.lastName || ''}`.trim() || 'Не указано'}
                      </Typography>
                      <Typography variant="caption" color="text.secondary">
                        {s.position || 'Без должности'}
                      </Typography>
                    </Box>
                  </Box>
                </Grid>
                {weekDates.map((date) => {
                  const staffAppointments = getAppointmentsForStaff(s.id, date)

                  return (
                    <Grid
                      item
                      xs
                      key={`${s.id}-${date.toString()}`}
                      sx={{
                        p: 1,
                        borderRight: 1,
                        borderBottom: 1,
                        borderColor: 'divider',
                        minHeight: 120,
                        bgcolor: isToday(date) ? alpha('#1976d2', 0.05) : 'background.paper',
                      }}
                      onClick={() => onTimeSlotClick?.(date, 8)}
                    >
                      <StaffDropZone staffId={s.id} date={date}>
                        <Box sx={{ display: 'flex', flexDirection: 'column', gap: 0.5 }}>
                          {staffAppointments.map((apt) => (
                            <DraggableAppointment
                              key={apt.id}
                              appointment={apt}
                              onClick={onAppointmentClick}
                              onDrag={onAppointmentDrag}
                            />
                          ))}
                        </Box>
                      </StaffDropZone>
                    </Grid>
                  )
                })}
              </Grid>
            </Grid>
          ))}
        </Grid>
      </Box>
    )
  }

  // Представление "По ресурсам"
  const renderResourcesView = () => {
    const weekDates = eachDayOfInterval({
      start: startOfWeek(currentDate, { locale: ru }),
      end: endOfWeek(currentDate, { locale: ru }),
    })

    return (
      <Box sx={{ overflowX: 'auto' }}>
        <Grid container sx={{ minWidth: 1200 }}>
          {/* Заголовок */}
          <Grid item xs={12}>
            <Grid container>
              <Grid item xs={2} sx={{ p: 1, borderRight: 1, borderColor: 'divider' }}>
                <Typography variant="subtitle2" fontWeight="bold">
                  Ресурс
                </Typography>
              </Grid>
              {weekDates.map((date) => (
                <Grid
                  item
                  xs
                  key={date.toString()}
                  sx={{
                    p: 1,
                    textAlign: 'center',
                    borderRight: 1,
                    borderColor: 'divider',
                    bgcolor: isToday(date) ? 'action.selected' : 'background.paper',
                  }}
                >
                  <Typography variant="caption" display="block">
                    {format(date, 'EEE', { locale: ru })}
                  </Typography>
                  <Typography variant="subtitle2" fontWeight={isToday(date) ? 'bold' : 'normal'}>
                    {format(date, 'd MMM', { locale: ru })}
                  </Typography>
                </Grid>
              ))}
            </Grid>
          </Grid>

          {/* Строки для каждого ресурса */}
          {resources.filter((r) => r.isActive).map((r) => (
            <Grid item xs={12} key={r.id}>
              <Grid container>
                <Grid
                  item
                  xs={2}
                  sx={{
                    p: 1,
                    borderRight: 1,
                    borderBottom: 1,
                    borderColor: 'divider',
                  }}
                >
                  <Typography variant="body2" fontWeight="bold">
                    {r.name}
                  </Typography>
                  <Typography variant="caption" color="text.secondary">
                    {r.type}
                  </Typography>
                </Grid>
                {weekDates.map((date) => {
                  const resourceAppointments = getAppointmentsForResource(r.id, date)

                  return (
                    <Grid
                      item
                      xs
                      key={`${r.id}-${date.toString()}`}
                      sx={{
                        p: 1,
                        borderRight: 1,
                        borderBottom: 1,
                        borderColor: 'divider',
                        minHeight: 120,
                        bgcolor: isToday(date) ? alpha('#1976d2', 0.05) : 'background.paper',
                      }}
                      onClick={() => onTimeSlotClick?.(date, 8)}
                    >
                      <Box sx={{ display: 'flex', flexDirection: 'column', gap: 0.5 }}>
                        {resourceAppointments.map((apt) => (
                          <Card
                            key={apt.id}
                            sx={{
                              cursor: 'pointer',
                              borderLeft: `3px solid ${getFormTypeColor(apt.formType)}`,
                              bgcolor: `${getStatusColor(apt.status)}.light`,
                              '&:hover': {
                                bgcolor: `${getStatusColor(apt.status)}.main`,
                                color: 'white',
                              },
                            }}
                            onClick={(e) => {
                              e.stopPropagation()
                              onAppointmentClick?.(apt)
                            }}
                          >
                            <CardContent sx={{ p: 1, '&:last-child': { pb: 1 } }}>
                              <Typography variant="caption" display="block" fontWeight="bold">
                                {format(new Date(apt.scheduledDateTime), 'HH:mm')}
                              </Typography>
                              <Typography variant="caption" noWrap display="block">
                                {apt.patientName}
                              </Typography>
                              <Typography variant="caption" noWrap display="block" sx={{ fontSize: '0.65rem', color: 'text.secondary' }}>
                                {apt.serviceName}
                              </Typography>
                              <Typography variant="caption" noWrap display="block" sx={{ fontSize: '0.6rem', color: 'text.secondary' }}>
                                {apt.staffName}
                              </Typography>
                            </CardContent>
                          </Card>
                        ))}
                      </Box>
                    </Grid>
                  )
                })}
              </Grid>
            </Grid>
          ))}
        </Grid>
      </Box>
    )
  }

  const renderView = () => {
    switch (view) {
      case 'day':
        return renderDayView()
      case 'week':
        return renderWeekView()
      case 'month':
        return renderMonthView()
      case 'staff':
        return renderStaffView()
      case 'resources':
        return renderResourcesView()
      default:
        return renderWeekView()
    }
  }

  const getViewTitle = () => {
    switch (view) {
      case 'day':
        return format(currentDate, 'd MMMM yyyy', { locale: ru })
      case 'week':
        return `${format(dates[0], 'd MMM', { locale: ru })} - ${format(dates[dates.length - 1], 'd MMM yyyy', { locale: ru })}`
      case 'month':
        return format(currentDate, 'MMMM yyyy', { locale: ru })
      case 'staff':
        return `${format(dates[0], 'd MMM', { locale: ru })} - ${format(dates[dates.length - 1], 'd MMM yyyy', { locale: ru })}`
      case 'resources':
        return `${format(dates[0], 'd MMM', { locale: ru })} - ${format(dates[dates.length - 1], 'd MMM yyyy', { locale: ru })}`
      default:
        return format(currentDate, 'd MMMM yyyy', { locale: ru })
    }
  }

  return (
    <Paper>
      <Box sx={{ p: 2, display: 'flex', justifyContent: 'space-between', alignItems: 'center', flexWrap: 'wrap', gap: 1 }}>
        <Box sx={{ display: 'flex', alignItems: 'center', gap: 2 }}>
          <IconButton onClick={() => navigateDate('prev')} size="small">
            <ChevronLeftIcon />
          </IconButton>
          <Typography variant="h6" sx={{ minWidth: 300, textAlign: 'center' }}>
            {getViewTitle()}
          </Typography>
          <IconButton onClick={() => navigateDate('next')} size="small">
            <ChevronRightIcon />
          </IconButton>
          <IconButton onClick={() => navigateDate('today')} size="small">
            <TodayIcon />
          </IconButton>
        </Box>
        <Box sx={{ display: 'flex', alignItems: 'center', gap: 1, flexWrap: 'wrap' }}>
          {/* Легенда */}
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
          <Chip size="small" color="error" label="Отменено/Конфликт" icon={<CancelIcon sx={{ fontSize: 16 }} />} />
          <Divider orientation="vertical" flexItem sx={{ mx: 1 }} />
          <Button size="small" variant={compact ? 'contained' : 'outlined'} onClick={() => setCompact((v) => !v)}>
            {compact ? 'Плотно' : 'Обычный'}
          </Button>
        </Box>
      </Box>

      <Divider />

      <Box sx={{ p: 2 }}>{renderView()}</Box>
    </Paper>
  )
}

