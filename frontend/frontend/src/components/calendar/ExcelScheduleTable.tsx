import { useMemo } from 'react'
import React from 'react'
import {
  Box,
  Paper,
  Table,
  TableBody,
  TableCell,
  TableContainer,
  TableHead,
  TableRow,
  Typography,
  Chip,
  Tooltip,
  IconButton,
  Avatar,
} from '@mui/material'
import { format, startOfWeek, endOfWeek, eachDayOfInterval, isSameDay, addDays, startOfMonth, endOfMonth, startOfDay, addHours, isSameHour, isSameMinute } from 'date-fns'
import { ru } from 'date-fns/locale'
import { AppointmentDto } from '@/services/appointments.service'
import { ScheduleView } from '@/types/schedule'
import AccessTimeIcon from '@mui/icons-material/AccessTime'
import PersonIcon from '@mui/icons-material/Person'
import LocalHospitalIcon from '@mui/icons-material/LocalHospital'
import MedicalServicesIcon from '@mui/icons-material/MedicalServices'
import DirectionsCarFilledIcon from '@mui/icons-material/DirectionsCarFilled'
import WarningAmberIcon from '@mui/icons-material/WarningAmber'

interface ExcelScheduleTableProps {
  appointments: AppointmentDto[]
  view: ScheduleView
  currentDate: Date
  staff?: any[]
  workStartHour?: number
  workEndHour?: number
  onAppointmentClick?: (appointment: AppointmentDto) => void
  selectedIds?: Set<string>
  conflictIds?: Set<string>
}

// Функция для определения цвета по типу формы обслуживания
const getFormTypeColor = (formType: number): string => {
  switch (formType) {
    case 0: return '#1976d2' // Амбулаторная
    case 1: return '#2e7d32' // Стационарная
    case 2: return '#ed6c02' // Мобильная
    default: return '#757575'
  }
}

// Функция для определения цвета по статусу
const getStatusColor = (status: string): string => {
  const s = status.toLowerCase()
  if (s === 'inprogress') return '#ff9800'
  if (s === 'completed') return '#4caf50'
  if (s === 'cancelled') return '#f44336'
  if (s === 'noshow') return '#9e9e9e'
  return '#1976d2' // scheduled
}

// Функция для получения иконки типа формы
const getFormTypeIcon = (formType: number) => {
  switch (formType) {
    case 0: return <MedicalServicesIcon sx={{ fontSize: 14 }} />
    case 1: return <LocalHospitalIcon sx={{ fontSize: 14 }} />
    case 2: return <DirectionsCarFilledIcon sx={{ fontSize: 14 }} />
    default: return null
  }
}

export const ExcelScheduleTable = ({
  appointments,
  view,
  currentDate,
  staff = [],
  workStartHour = 9,
  workEndHour = 18,
  onAppointmentClick,
  selectedIds = new Set<string>(),
  conflictIds = new Set<string>(),
}: ExcelScheduleTableProps) => {
  
  // Получаем диапазон дат в зависимости от представления
  const dateRange = useMemo(() => {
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
  }, [view, currentDate])

  // Получаем временные слоты (часы)
  const timeSlots = useMemo(() => {
    const slots: Date[] = []
    const start = startOfDay(currentDate)
    for (let hour = workStartHour; hour < workEndHour; hour++) {
      slots.push(addHours(start, hour))
    }
    return slots
  }, [currentDate, workStartHour, workEndHour])

  // Фильтруем активных сотрудников
  const activeStaff = useMemo(() => {
    return staff.filter((s) => s.isActive !== false)
  }, [staff])

  // Группируем назначения по сотруднику, дате и времени
  const appointmentsByStaffAndTime = useMemo(() => {
    const grouped = new Map<string, Map<string, AppointmentDto[]>>()
    
    activeStaff.forEach((s) => {
      const byDate = new Map<string, AppointmentDto[]>()
      dateRange.forEach((date) => {
        const dateKey = format(date, 'yyyy-MM-dd')
        const dayAppointments = appointments.filter((apt) => {
          const aptDate = new Date(apt.scheduledDateTime)
          return apt.staffId === s.id && isSameDay(aptDate, date)
        })
        byDate.set(dateKey, dayAppointments)
      })
      grouped.set(s.id, byDate)
    })
    
    return grouped
  }, [appointments, activeStaff, dateRange])

  // Получаем назначения для конкретной ячейки (сотрудник + дата + час)
  const getAppointmentsForCell = (staffId: string, date: Date, hour: number): AppointmentDto[] => {
    const dateKey = format(date, 'yyyy-MM-dd')
    const staffAppointments = appointmentsByStaffAndTime.get(staffId)?.get(dateKey) || []
    
    return staffAppointments.filter((apt) => {
      const aptDate = new Date(apt.scheduledDateTime)
      const aptHour = aptDate.getHours()
      const aptMin = aptDate.getMinutes()
      // Назначение попадает в этот час, если начинается в этом часу или пересекается с ним
      return aptHour === hour || (aptHour < hour && new Date(apt.endTime).getHours() > hour)
    })
  }

  // Рендер ячейки с назначением
  const renderCell = (staffId: string, date: Date, hour: number, isFirstSlot: boolean = false, isLastSlot: boolean = false) => {
    const cellAppointments = getAppointmentsForCell(staffId, date, hour)
    
    if (cellAppointments.length === 0) {
      return (
        <TableCell
          sx={{
            minWidth: view === 'month' ? 100 : 150,
            height: view === 'month' ? 40 : 60,
            padding: '4px',
            border: '1px solid #e0e0e0',
            borderLeft: isFirstSlot ? '2px solid #90caf9' : '1px solid #e0e0e0',
            borderRight: isLastSlot ? '2px solid #90caf9' : '1px solid #e0e0e0',
            backgroundColor: '#fafafa',
            textAlign: 'center',
            verticalAlign: 'middle',
          }}
        >
          <Typography variant="caption" color="text.secondary">
            -
          </Typography>
        </TableCell>
      )
    }

    // Если несколько назначений в одной ячейке, показываем количество
    if (cellAppointments.length > 1) {
      return (
        <TableCell
          sx={{
            minWidth: view === 'month' ? 100 : 150,
            height: view === 'month' ? 40 : 60,
            padding: '4px',
            border: '1px solid #e0e0e0',
            borderLeft: isFirstSlot ? '2px solid #90caf9' : '1px solid #e0e0e0',
            borderRight: isLastSlot ? '2px solid #90caf9' : '1px solid #e0e0e0',
            backgroundColor: '#fff3cd',
            cursor: 'pointer',
            position: 'relative',
          }}
          onClick={() => cellAppointments[0] && onAppointmentClick?.(cellAppointments[0])}
        >
          <Tooltip
            title={
              <Box>
                {cellAppointments.map((apt) => (
                  <Box key={apt.id} sx={{ mb: 0.5 }}>
                    <Typography variant="caption" display="block">
                      {format(new Date(apt.scheduledDateTime), 'HH:mm')} - {apt.patientName}
                    </Typography>
                    <Typography variant="caption" color="text.secondary" display="block">
                      {apt.serviceName}
                    </Typography>
                  </Box>
                ))}
              </Box>
            }
          >
            <Chip
              label={`${cellAppointments.length} назначений`}
              size="small"
              color="warning"
              sx={{ fontSize: '0.7rem', height: 20 }}
            />
          </Tooltip>
        </TableCell>
      )
    }

    const apt = cellAppointments[0]
    const hasConflict = conflictIds.has(apt.id)
    const isSelected = selectedIds.has(apt.id)
    const formTypeColor = getFormTypeColor(apt.formType)
    const statusColor = getStatusColor(apt.status)
    const startTime = format(new Date(apt.scheduledDateTime), 'HH:mm')
    const endTime = format(new Date(apt.endTime), 'HH:mm')

    return (
      <TableCell
        sx={{
          minWidth: view === 'month' ? 100 : 150,
          height: view === 'month' ? 40 : 60,
          padding: '4px 6px',
          border: hasConflict ? '2px solid #f44336' : isSelected ? '2px solid #2196f3' : '1px solid #e0e0e0',
          borderLeft: isFirstSlot ? '2px solid #90caf9' : (hasConflict ? '2px solid #f44336' : isSelected ? '2px solid #2196f3' : '1px solid #e0e0e0'),
          borderRight: isLastSlot ? '2px solid #90caf9' : (hasConflict ? '2px solid #f44336' : isSelected ? '2px solid #2196f3' : '1px solid #e0e0e0'),
          backgroundColor: formTypeColor,
          color: '#ffffff',
          cursor: 'pointer',
          position: 'relative',
          '&:hover': {
            opacity: 0.9,
            boxShadow: '0 2px 4px rgba(0,0,0,0.2)',
            zIndex: 1,
          },
        }}
        onClick={() => onAppointmentClick?.(apt)}
      >
        <Tooltip
          title={
            <Box>
              <Typography variant="caption" display="block" fontWeight="bold">
                {startTime} - {endTime} ({apt.durationMinutes} мин)
              </Typography>
              <Typography variant="caption" display="block">
                Пациент: {apt.patientName}
              </Typography>
              <Typography variant="caption" display="block">
                Услуга: {apt.serviceName}
              </Typography>
              {apt.resourceName && (
                <Typography variant="caption" display="block">
                  Ресурс: {apt.resourceName}
                </Typography>
              )}
              <Typography variant="caption" display="block">
                Статус: {apt.status}
              </Typography>
              {hasConflict && (
                <Typography variant="caption" color="error" display="block">
                  ⚠ Пересечение во времени
                </Typography>
              )}
            </Box>
          }
          arrow
        >
          <Box sx={{ display: 'flex', flexDirection: 'column', gap: 0.5 }}>
            {hasConflict && (
              <WarningAmberIcon
                sx={{
                  position: 'absolute',
                  top: 2,
                  right: 2,
                  fontSize: 16,
                  color: '#fff',
                  backgroundColor: '#f44336',
                  borderRadius: '50%',
                  padding: '2px',
                }}
              />
            )}
            <Box sx={{ display: 'flex', alignItems: 'center', gap: 0.5, mb: 0.5 }}>
              {getFormTypeIcon(apt.formType)}
              <Typography variant="caption" fontWeight="bold" sx={{ fontSize: '10px' }}>
                {startTime}
              </Typography>
            </Box>
            <Typography
              variant="caption"
              sx={{
                fontSize: view === 'month' ? '9px' : '11px',
                fontWeight: 600,
                lineHeight: 1.2,
                overflow: 'hidden',
                textOverflow: 'ellipsis',
                display: '-webkit-box',
                WebkitLineClamp: 1,
                WebkitBoxOrient: 'vertical',
              }}
            >
              {apt.patientName}
            </Typography>
            <Typography
              variant="caption"
              sx={{
                fontSize: view === 'month' ? '8px' : '10px',
                opacity: 0.9,
                lineHeight: 1.2,
                overflow: 'hidden',
                textOverflow: 'ellipsis',
                display: '-webkit-box',
                WebkitLineClamp: 1,
                WebkitBoxOrient: 'vertical',
              }}
            >
              {apt.serviceName}
            </Typography>
          </Box>
        </Tooltip>
      </TableCell>
    )
  }

  // Для месячного представления показываем только дни без времени
  if (view === 'month') {
    return (
      <Paper sx={{ width: '100%', overflow: 'auto' }}>
        <TableContainer>
          <Table stickyHeader size="small">
            <TableHead>
              <TableRow>
                <TableCell
                  sx={{
                    minWidth: 200,
                    backgroundColor: '#f5f5f5',
                    fontWeight: 'bold',
                    border: '1px solid #e0e0e0',
                    position: 'sticky',
                    left: 0,
                    zIndex: 10,
                  }}
                >
                  Сотрудник
                </TableCell>
                {dateRange.map((date, dateIndex) => (
                  <TableCell
                    key={date.toString()}
                    align="center"
                    sx={{
                      minWidth: 100,
                      backgroundColor: isSameDay(date, new Date()) ? '#e3f2fd' : '#f5f5f5',
                      fontWeight: 'bold',
                      border: '1px solid #e0e0e0',
                      borderLeft: dateIndex === 0 ? '2px solid #1976d2' : '2px solid #90caf9',
                      borderRight: '2px solid #90caf9',
                      position: 'relative',
                      '&::after': dateIndex < dateRange.length - 1 ? {
                        content: '""',
                        position: 'absolute',
                        right: 0,
                        top: 0,
                        bottom: 0,
                        width: '2px',
                        backgroundColor: '#1976d2',
                        zIndex: 1,
                      } : {},
                    }}
                  >
                    <Box>
                      <Typography variant="caption" display="block" color={isSameDay(date, new Date()) ? 'primary.main' : 'text.primary'}>
                        {format(date, 'EEE', { locale: ru }).toUpperCase()}
                      </Typography>
                      <Typography variant="body2" fontWeight="bold" color={isSameDay(date, new Date()) ? 'primary.main' : 'text.primary'}>
                        {format(date, 'dd.MM')}
                      </Typography>
                    </Box>
                  </TableCell>
                ))}
              </TableRow>
            </TableHead>
            <TableBody>
              {activeStaff.map((s) => (
                <TableRow key={s.id}>
                  <TableCell
                    sx={{
                      backgroundColor: '#fafafa',
                      fontWeight: 500,
                      border: '1px solid #e0e0e0',
                      position: 'sticky',
                      left: 0,
                      zIndex: 9,
                    }}
                  >
                    <Box sx={{ display: 'flex', alignItems: 'center', gap: 1 }}>
                      <Avatar sx={{ width: 24, height: 24, bgcolor: 'primary.main', fontSize: '0.75rem' }}>
                        {(s.fullName || s.name || '?').charAt(0).toUpperCase()}
                      </Avatar>
                      <Typography variant="body2" noWrap>
                        {s.fullName || s.name || `Сотрудник ${s.id}`}
                      </Typography>
                    </Box>
                  </TableCell>
                  {dateRange.map((date) => {
                    const dateKey = format(date, 'yyyy-MM-dd')
                    const dayAppointments = appointmentsByStaffAndTime.get(s.id)?.get(dateKey) || []
                    
                    return (
                      <TableCell
                        key={date.toString()}
                        sx={{
                          minWidth: 100,
                          height: 60,
                          padding: '4px',
                          border: '1px solid #e0e0e0',
                          verticalAlign: 'top',
                        }}
                      >
                        {dayAppointments.length === 0 ? (
                          <Typography variant="caption" color="text.secondary" align="center" display="block">
                            -
                          </Typography>
                        ) : (
                          <Box sx={{ display: 'flex', flexDirection: 'column', gap: 0.5 }}>
                            {dayAppointments.slice(0, 3).map((apt) => {
                              const hasConflict = conflictIds.has(apt.id)
                              const formTypeColor = getFormTypeColor(apt.formType)
                              return (
                                <Tooltip
                                  key={apt.id}
                                  title={`${format(new Date(apt.scheduledDateTime), 'HH:mm')} - ${apt.patientName} - ${apt.serviceName}`}
                                >
                                  <Chip
                                    label={`${format(new Date(apt.scheduledDateTime), 'HH:mm')} ${apt.patientName.split(' ')[0]}`}
                                    size="small"
                                    sx={{
                                      fontSize: '0.65rem',
                                      height: 18,
                                      backgroundColor: formTypeColor,
                                      color: '#fff',
                                      cursor: 'pointer',
                                      border: hasConflict ? '1px solid #f44336' : 'none',
                                      '&:hover': {
                                        opacity: 0.9,
                                      },
                                    }}
                                    onClick={() => onAppointmentClick?.(apt)}
                                  />
                                </Tooltip>
                              )
                            })}
                            {dayAppointments.length > 3 && (
                              <Typography variant="caption" color="text.secondary" sx={{ fontSize: '0.7rem' }}>
                                +{dayAppointments.length - 3} еще
                              </Typography>
                            )}
                          </Box>
                        )}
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

  // Для дня и недели показываем время в столбцах
  return (
    <Paper sx={{ width: '100%', overflow: 'auto' }}>
      <TableContainer>
        <Table stickyHeader size="small">
          <TableHead>
            <TableRow>
              <TableCell
                sx={{
                  minWidth: 200,
                  backgroundColor: '#f5f5f5',
                  fontWeight: 'bold',
                  border: '1px solid #e0e0e0',
                  position: 'sticky',
                  left: 0,
                  zIndex: 10,
                }}
              >
                Сотрудник
              </TableCell>
              {dateRange.map((date, dateIndex) => (
                <TableCell
                  key={date.toString()}
                  colSpan={timeSlots.length}
                  align="center"
                  sx={{
                    backgroundColor: isSameDay(date, new Date()) ? '#e3f2fd' : '#f5f5f5',
                    fontWeight: 'bold',
                    border: '1px solid #e0e0e0',
                    borderLeft: dateIndex === 0 ? '2px solid #1976d2' : '2px solid #90caf9',
                    borderRight: '2px solid #90caf9',
                    position: 'relative',
                    '&::after': {
                      content: '""',
                      position: 'absolute',
                      right: 0,
                      top: 0,
                      bottom: 0,
                      width: '2px',
                      backgroundColor: '#1976d2',
                    },
                  }}
                >
                  <Box>
                    <Typography variant="caption" display="block" color={isSameDay(date, new Date()) ? 'primary.main' : 'text.primary'}>
                      {format(date, 'EEE', { locale: ru }).toUpperCase()}
                    </Typography>
                    <Typography variant="body2" fontWeight="bold" color={isSameDay(date, new Date()) ? 'primary.main' : 'text.primary'}>
                      {format(date, 'dd.MM.yyyy')}
                    </Typography>
                  </Box>
                </TableCell>
              ))}
            </TableRow>
            <TableRow>
              <TableCell
                sx={{
                  backgroundColor: '#fafafa',
                  border: '1px solid #e0e0e0',
                  position: 'sticky',
                  left: 0,
                  zIndex: 9,
                }}
              />
              {dateRange.map((date, dateIndex) =>
                timeSlots.map((slot, slotIndex) => (
                  <TableCell
                    key={`${date.toString()}-${slot.getHours()}`}
                    align="center"
                    sx={{
                      minWidth: 80,
                      backgroundColor: '#fafafa',
                      border: '1px solid #e0e0e0',
                      borderLeft: slotIndex === 0 ? '2px solid #90caf9' : '1px solid #e0e0e0',
                      borderRight: slotIndex === timeSlots.length - 1 ? '2px solid #90caf9' : '1px solid #e0e0e0',
                      padding: '4px',
                    }}
                  >
                    <Typography variant="caption" fontWeight="medium">
                      {format(slot, 'HH:mm')}
                    </Typography>
                  </TableCell>
                ))
              )}
            </TableRow>
          </TableHead>
          <TableBody>
            {activeStaff.map((s) => (
              <TableRow key={s.id}>
                <TableCell
                  sx={{
                    backgroundColor: '#fafafa',
                    fontWeight: 500,
                    border: '1px solid #e0e0e0',
                    position: 'sticky',
                    left: 0,
                    zIndex: 9,
                  }}
                >
                  <Box sx={{ display: 'flex', alignItems: 'center', gap: 1 }}>
                    <Avatar sx={{ width: 24, height: 24, bgcolor: 'primary.main', fontSize: '0.75rem' }}>
                      {(s.fullName || s.name || '?').charAt(0).toUpperCase()}
                    </Avatar>
                    <Typography variant="body2" noWrap>
                      {s.fullName || s.name || `Сотрудник ${s.id}`}
                    </Typography>
                  </Box>
                </TableCell>
                {dateRange.map((date, dateIndex) =>
                  timeSlots.map((slot, slotIndex) => (
                    <React.Fragment key={`${s.id}-${date.toString()}-${slot.getHours()}`}>
                      {renderCell(
                        s.id, 
                        date, 
                        slot.getHours(),
                        slotIndex === 0, // isFirstSlot
                        slotIndex === timeSlots.length - 1 // isLastSlot
                      )}
                    </React.Fragment>
                  ))
                )}
              </TableRow>
            ))}
          </TableBody>
        </Table>
      </TableContainer>
    </Paper>
  )
}

