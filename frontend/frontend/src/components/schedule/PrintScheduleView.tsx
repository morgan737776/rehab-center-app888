import { useMemo, useEffect } from 'react'
import { Box, Typography, Paper, Table, TableBody, TableCell, TableContainer, TableHead, TableRow, Chip, Divider, Grid } from '@mui/material'
import { format, isSameDay, eachDayOfInterval, getDay } from 'date-fns'
import { ru } from 'date-fns/locale'
import { AppointmentDto } from '@/services/appointments.service'
import { PrintOptions } from './PrintScheduleDialog'
import CheckCircleIcon from '@mui/icons-material/CheckCircle'
import CancelIcon from '@mui/icons-material/Cancel'
import AccessTimeIcon from '@mui/icons-material/AccessTime'
import LocalHospitalIcon from '@mui/icons-material/LocalHospital'
import MedicalServicesIcon from '@mui/icons-material/MedicalServices'
import DirectionsCarFilledIcon from '@mui/icons-material/DirectionsCarFilled'
import '@/styles/print.css'

interface PrintScheduleViewProps {
  appointments: AppointmentDto[]
  options: PrintOptions
  staff?: any[]
  patients?: any[]
}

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
    default:
      return 'default'
  }
}

const getFormTypeIcon = (formType: number) => {
  if (formType === 0) return <MedicalServicesIcon sx={{ fontSize: 14 }} />
  if (formType === 1) return <LocalHospitalIcon sx={{ fontSize: 14 }} />
  return <DirectionsCarFilledIcon sx={{ fontSize: 14 }} />
}

const getFormTypeLabel = (formType: number) => {
  switch (formType) {
    case 0:
      return 'Амбулаторная'
    case 1:
      return 'Стационарная'
    case 2:
      return 'Мобильная'
    default:
      return 'Неизвестно'
  }
}

const getStatusIcon = (status: string) => {
  const s = status.toLowerCase()
  if (s === 'completed') return <CheckCircleIcon sx={{ fontSize: 14 }} />
  if (s === 'cancelled') return <CancelIcon sx={{ fontSize: 14 }} />
  return <AccessTimeIcon sx={{ fontSize: 14 }} />
}

export const PrintScheduleView = ({
  appointments,
  options,
  staff = [],
  patients = [],
}: PrintScheduleViewProps) => {
  // Фильтрация назначений
  const filteredAppointments = useMemo(() => {
    let filtered = appointments.filter((apt) => {
      const aptDate = new Date(apt.scheduledDateTime)
      return aptDate >= options.startDate && aptDate <= options.endDate
    })

    // Фильтр по статусу
    if (!options.includeCompleted) {
      filtered = filtered.filter((apt) => apt.status.toLowerCase() !== 'completed')
    }
    if (!options.includeCancelled) {
      filtered = filtered.filter((apt) => apt.status.toLowerCase() !== 'cancelled')
    }

    // Фильтр по пациенту
    if (options.patientId) {
      filtered = filtered.filter((apt) => apt.patientId === options.patientId)
    }

    // Фильтр по сотруднику
    if (options.staffId) {
      filtered = filtered.filter((apt) => apt.staffId === options.staffId)
    }

    return filtered
  }, [appointments, options])

  // Группировка назначений
  const groupedAppointments = useMemo(() => {
    const groups: Map<string, AppointmentDto[]> = new Map()

    filteredAppointments.forEach((apt) => {
      let key: string

      switch (options.groupBy) {
        case 'staff':
          key = apt.staffName
          break
        case 'patient':
          key = apt.patientName
          break
        case 'service':
          key = apt.serviceName
          break
        case 'time':
        default:
          key = format(new Date(apt.scheduledDateTime), 'yyyy-MM-dd')
          break
      }

      if (!groups.has(key)) {
        groups.set(key, [])
      }
      groups.get(key)!.push(apt)
    })

    // Сортировка внутри групп
    groups.forEach((apps) => {
      apps.sort((a, b) => {
        const aDate = new Date(a.scheduledDateTime)
        const bDate = new Date(b.scheduledDateTime)
        return aDate.getTime() - bDate.getTime()
      })
    })

    return groups
  }, [filteredAppointments, options.groupBy])

  // Представление в виде таблицы (компактное)
  const renderTableView = () => {
    // Сортируем назначения по дате и времени
    const sortedAppointments = [...filteredAppointments].sort((a, b) => {
      const aDate = new Date(a.scheduledDateTime)
      const bDate = new Date(b.scheduledDateTime)
      return aDate.getTime() - bDate.getTime()
    })

    return (
      <TableContainer>
        <Table 
          size="small" 
          sx={{
            '@media print': {
              fontSize: '9pt',
              '& .MuiTableCell-root': {
                padding: '6px 8px',
                fontSize: '9pt',
                border: '1px solid #ddd',
              },
              '& .MuiTableHead-root .MuiTableCell-root': {
                fontWeight: 700,
                backgroundColor: '#f5f5f5',
                borderBottom: '2px solid #333',
              },
            },
          }}
        >
          <TableHead>
            <TableRow>
              <TableCell sx={{ minWidth: 140, fontWeight: 'bold' }}>Пациент</TableCell>
              <TableCell sx={{ minWidth: 100, fontWeight: 'bold' }}>День</TableCell>
              <TableCell sx={{ minWidth: 70, fontWeight: 'bold' }}>Время</TableCell>
              <TableCell sx={{ minWidth: 100, fontWeight: 'bold' }}>Кабинет</TableCell>
              <TableCell sx={{ minWidth: 160, fontWeight: 'bold' }}>Сотрудник</TableCell>
              <TableCell sx={{ minWidth: 100, fontWeight: 'bold' }}>Услуга</TableCell>
              <TableCell sx={{ minWidth: 90, fontWeight: 'bold' }}>Статус</TableCell>
            </TableRow>
          </TableHead>
          <TableBody>
            {sortedAppointments.map((apt) => {
              const aptDate = new Date(apt.scheduledDateTime)
              const dayName = format(aptDate, 'EEE', { locale: ru })
              const dayNumber = format(aptDate, 'dd.MM', { locale: ru })
              const time = format(aptDate, 'HH:mm', { locale: ru })
              
              return (
                <TableRow 
                  key={apt.id}
                  sx={{
                    '@media print': {
                      '&:nth-of-type(even)': {
                        backgroundColor: '#fafafa',
                      },
                      '&:hover': {
                        backgroundColor: 'transparent',
                      },
                    },
                  }}
                >
                  <TableCell sx={{ fontWeight: 500, fontSize: '9pt' }}>{apt.patientName}</TableCell>
                  <TableCell>
                    <Box>
                      <Typography variant="body2" sx={{ fontSize: '9pt', fontWeight: 500, lineHeight: 1.2 }}>
                        {dayName}
                      </Typography>
                      <Typography variant="caption" sx={{ fontSize: '8pt', color: 'text.secondary', lineHeight: 1.2 }}>
                        {dayNumber}
                      </Typography>
                    </Box>
                  </TableCell>
                  <TableCell sx={{ fontWeight: 600, color: 'primary.main', fontSize: '9pt' }}>{time}</TableCell>
                  <TableCell sx={{ fontSize: '9pt' }}>{apt.resourceName || '-'}</TableCell>
                  <TableCell sx={{ fontSize: '9pt' }}>{apt.staffName}</TableCell>
                  <TableCell sx={{ fontSize: '8pt' }}>{apt.serviceName}</TableCell>
                  <TableCell>
                    <Chip
                      size="small"
                      label={apt.status === 'Scheduled' ? 'Запланировано' : 
                             apt.status === 'Completed' ? 'Выполнено' :
                             apt.status === 'InProgress' ? 'В работе' :
                             apt.status === 'Cancelled' ? 'Отменено' :
                             apt.status === 'NoShow' ? 'Неявка' : apt.status}
                      color={getStatusColor(apt.status) as any}
                      sx={{ 
                        fontSize: '8pt', 
                        height: 18,
                        '@media print': {
                          backgroundColor: getStatusColor(apt.status) === 'success' ? '#e8f5e9' :
                                         getStatusColor(apt.status) === 'error' ? '#ffebee' :
                                         getStatusColor(apt.status) === 'warning' ? '#fff3e0' :
                                         getStatusColor(apt.status) === 'primary' ? '#e3f2fd' : '#f5f5f5',
                          color: '#000',
                          border: '1px solid #ddd',
                        },
                      }}
                    />
                  </TableCell>
                </TableRow>
              )
            })}
          </TableBody>
        </Table>
      </TableContainer>
    )
  }

  // Детальное представление по дням
  const renderDetailedView = () => {
    const dates = eachDayOfInterval({
      start: options.startDate,
      end: options.endDate,
    })

    return (
      <Box>
        {dates.map((date) => {
          const dayAppointments = filteredAppointments.filter((apt) =>
            isSameDay(new Date(apt.scheduledDateTime), date)
          )

          if (dayAppointments.length === 0) return null

          return (
            <Paper key={date.toISOString()} sx={{ p: 2, mb: 2 }}>
              <Typography variant="h6" gutterBottom>
                {format(date, 'EEEE, d MMMM yyyy', { locale: ru })}
              </Typography>
              <Divider sx={{ mb: 2 }} />
              <Grid container spacing={2}>
                {dayAppointments.map((apt) => (
                  <Grid item xs={12} sm={6} md={4} key={apt.id}>
                    <Paper
                      variant="outlined"
                      sx={{
                        p: 1.5,
                        borderLeft: `4px solid ${
                          apt.formType === 0 ? '#1976d2' : apt.formType === 1 ? '#2e7d32' : '#ed6c02'
                        }`,
                      }}
                    >
                      <Box sx={{ display: 'flex', justifyContent: 'space-between', mb: 1 }}>
                        <Typography variant="subtitle2" fontWeight="bold">
                          {format(new Date(apt.scheduledDateTime), 'HH:mm')} -{' '}
                          {format(new Date(apt.endTime), 'HH:mm')}
                        </Typography>
                        <Chip
                          size="small"
                          label={apt.status}
                          color={getStatusColor(apt.status) as any}
                          sx={{ fontSize: '0.7rem', height: 20 }}
                        />
                      </Box>
                      <Typography variant="body2" gutterBottom>
                        <strong>Пациент:</strong> {apt.patientName}
                      </Typography>
                      <Typography variant="body2" gutterBottom>
                        <strong>Специалист:</strong> {apt.staffName}
                      </Typography>
                      <Typography variant="body2" gutterBottom>
                        <strong>Услуга:</strong> {apt.serviceName}
                      </Typography>
                      {options.showResources && apt.resourceName && (
                        <Typography variant="body2" gutterBottom>
                          <strong>Ресурс:</strong> {apt.resourceName}
                        </Typography>
                      )}
                      <Box sx={{ display: 'flex', gap: 1, mt: 1 }}>
                        <Chip
                          size="small"
                          label={getFormTypeLabel(apt.formType)}
                          icon={getFormTypeIcon(apt.formType)}
                          sx={{ fontSize: '0.7rem', height: 20 }}
                        />
                        <Chip
                          size="small"
                          label={`${apt.durationMinutes} мин`}
                          variant="outlined"
                          sx={{ fontSize: '0.7rem', height: 20 }}
                        />
                      </Box>
                      {options.showNotes && apt.notes && (
                        <Typography variant="caption" color="text.secondary" display="block" sx={{ mt: 1 }}>
                          <strong>Заметки:</strong> {apt.notes}
                        </Typography>
                      )}
                    </Paper>
                  </Grid>
                ))}
              </Grid>
            </Paper>
          )
        })}
      </Box>
    )
  }

  // Компактное представление (таблица)
  const renderCompactView = () => {
    // Используем табличное представление для компактности
    return renderTableView()
  }

  // Представление по пациенту
  const renderPatientView = () => {
    if (!options.patientId) return null

    const patient = patients.find((p) => p.id === options.patientId)
    if (!patient) return null

    return (
      <Box>
        <Typography variant="h5" gutterBottom>
          Расписание пациента: {patient.fullName || `${patient.lastName} ${patient.firstName}`}
        </Typography>
        <Divider sx={{ mb: 2 }} />
        {options.layout === 'table' ? renderTableView() : options.layout === 'detailed' ? renderDetailedView() : renderCompactView()}
      </Box>
    )
  }

  // Представление по сотруднику
  const renderStaffView = () => {
    if (!options.staffId) return null

    const staffMember = staff.find((s) => s.id === options.staffId)
    if (!staffMember) return null

    return (
      <Box>
        <Typography variant="h5" gutterBottom>
          Расписание сотрудника: {staffMember.fullName || `${staffMember.lastName} ${staffMember.firstName}`}
        </Typography>
        <Typography variant="body2" color="text.secondary" gutterBottom>
          {staffMember.position || 'Без должности'}
        </Typography>
        <Divider sx={{ mb: 2 }} />
        {options.layout === 'table' ? renderTableView() : options.layout === 'detailed' ? renderDetailedView() : renderCompactView()}
      </Box>
    )
  }

  // Календарное представление
  const renderCalendarView = () => {
    const dates = eachDayOfInterval({
      start: options.startDate,
      end: options.endDate,
    })

    // Группируем по неделям
    const weeks: Date[][] = []
    let currentWeek: Date[] = []
    
    dates.forEach((date) => {
      if (currentWeek.length === 0 || getDay(date) === 1) {
        if (currentWeek.length > 0) {
          weeks.push(currentWeek)
        }
        currentWeek = [date]
      } else {
        currentWeek.push(date)
      }
    })
    if (currentWeek.length > 0) {
      weeks.push(currentWeek)
    }

    return (
      <Box>
        {weeks.map((week, weekIdx) => (
          <Box key={weekIdx} sx={{ mb: 3, pageBreakInside: 'avoid' }}>
            <Typography variant="h6" gutterBottom>
              Неделя {weekIdx + 1}: {format(week[0], 'dd.MM.yyyy', { locale: ru })} -{' '}
              {format(week[week.length - 1], 'dd.MM.yyyy', { locale: ru })}
            </Typography>
            <Grid container spacing={1} className="calendar-grid">
              {['Пн', 'Вт', 'Ср', 'Чт', 'Пт', 'Сб', 'Вс'].map((dayName, idx) => {
                const dayDate = week.find((d) => getDay(d) === (idx === 6 ? 0 : idx + 1))
                if (!dayDate) {
                  return (
                    <Grid item xs key={`empty-${idx}`} className="calendar-day">
                      <Typography variant="body2" className="calendar-day-header">
                        {dayName}
                      </Typography>
                    </Grid>
                  )
                }

                const dayAppointments = filteredAppointments.filter((apt) =>
                  isSameDay(new Date(apt.scheduledDateTime), dayDate)
                )

                return (
                  <Grid item xs key={dayDate.toISOString()} className="calendar-day">
                    <Typography variant="body2" className="calendar-day-header" fontWeight="bold">
                      {dayName} {format(dayDate, 'd', { locale: ru })}
                    </Typography>
                    <Box sx={{ mt: 1 }}>
                      {dayAppointments.map((apt) => (
                        <Box
                          key={apt.id}
                          className={`time-slot status-${apt.status.toLowerCase()}`}
                          sx={{
                            fontSize: '9pt',
                            mb: 0.5,
                            p: 0.5,
                            borderRadius: 1,
                            backgroundColor: 'rgba(0,0,0,0.02)',
                          }}
                        >
                          <Typography variant="caption" display="block" fontWeight="bold">
                            {format(new Date(apt.scheduledDateTime), 'HH:mm', { locale: ru })}
                          </Typography>
                          <Typography variant="caption" display="block">
                            {apt.patientName.split(' ')[0]}
                          </Typography>
                          <Typography variant="caption" display="block" color="text.secondary">
                            {apt.serviceName}
                          </Typography>
                        </Box>
                      ))}
                      {dayAppointments.length === 0 && (
                        <Typography variant="caption" color="text.secondary">
                          Нет назначений
                        </Typography>
                      )}
                    </Box>
                  </Grid>
                )
              })}
            </Grid>
          </Box>
        ))}
      </Box>
    )
  }

  // Представление с группировкой
  const renderGroupedView = () => {
    const groups = Array.from(groupedAppointments.entries())

    return (
      <Box>
        {groups.map(([groupKey, groupAppointments]) => (
          <Box key={groupKey} className="print-group">
            <Box className="print-group-header">
              <Typography variant="h6">{groupKey}</Typography>
              <Typography variant="body2" color="text.secondary">
                Назначений: {groupAppointments.length}
              </Typography>
            </Box>
            {options.layout === 'table' ? (
              <TableContainer>
                <Table size="small">
                  <TableHead>
                    <TableRow>
                      <TableCell sx={{ fontWeight: 'bold' }}>Пациент</TableCell>
                      <TableCell sx={{ fontWeight: 'bold' }}>День</TableCell>
                      <TableCell sx={{ fontWeight: 'bold' }}>Время</TableCell>
                      <TableCell sx={{ fontWeight: 'bold' }}>Кабинет</TableCell>
                      <TableCell sx={{ fontWeight: 'bold' }}>{options.groupBy === 'staff' ? 'Услуга' : 'Сотрудник'}</TableCell>
                      {options.groupBy !== 'service' && <TableCell sx={{ fontWeight: 'bold' }}>Услуга</TableCell>}
                      <TableCell sx={{ fontWeight: 'bold' }}>Статус</TableCell>
                      {options.showNotes && <TableCell sx={{ fontWeight: 'bold' }}>Заметки</TableCell>}
                    </TableRow>
                  </TableHead>
                  <TableBody>
                    {groupAppointments.map((apt) => {
                      const aptDate = new Date(apt.scheduledDateTime)
                      const dayName = format(aptDate, 'EEE', { locale: ru })
                      const dayNumber = format(aptDate, 'dd.MM', { locale: ru })
                      const time = format(aptDate, 'HH:mm', { locale: ru })
                      
                      return (
                        <TableRow key={apt.id}>
                          <TableCell sx={{ fontSize: '9pt', fontWeight: 500 }}>{apt.patientName}</TableCell>
                          <TableCell>
                            <Box>
                              <Typography variant="body2" sx={{ fontSize: '9pt', fontWeight: 500, lineHeight: 1.2 }}>
                                {dayName}
                              </Typography>
                              <Typography variant="caption" sx={{ fontSize: '8pt', color: 'text.secondary', lineHeight: 1.2 }}>
                                {dayNumber}
                              </Typography>
                            </Box>
                          </TableCell>
                          <TableCell sx={{ fontWeight: 600, color: 'primary.main', fontSize: '9pt' }}>{time}</TableCell>
                          <TableCell sx={{ fontSize: '9pt' }}>{apt.resourceName || '-'}</TableCell>
                          <TableCell sx={{ fontSize: '9pt' }}>
                            {options.groupBy === 'staff' ? apt.serviceName : apt.staffName}
                          </TableCell>
                          {options.groupBy !== 'service' && <TableCell sx={{ fontSize: '8pt' }}>{apt.serviceName}</TableCell>}
                          <TableCell>
                            <Chip
                              size="small"
                              label={apt.status === 'Scheduled' ? 'Запланировано' : 
                                     apt.status === 'Completed' ? 'Выполнено' :
                                     apt.status === 'InProgress' ? 'В работе' :
                                     apt.status === 'Cancelled' ? 'Отменено' :
                                     apt.status === 'NoShow' ? 'Неявка' : apt.status}
                              color={getStatusColor(apt.status) as any}
                              sx={{ 
                                fontSize: '8pt', 
                                height: 18,
                                '@media print': {
                                  backgroundColor: getStatusColor(apt.status) === 'success' ? '#e8f5e9' :
                                                 getStatusColor(apt.status) === 'error' ? '#ffebee' :
                                                 getStatusColor(apt.status) === 'warning' ? '#fff3e0' :
                                                 getStatusColor(apt.status) === 'primary' ? '#e3f2fd' : '#f5f5f5',
                                  color: '#000',
                                  border: '1px solid #ddd',
                                },
                              }}
                            />
                          </TableCell>
                          {options.showNotes && <TableCell sx={{ fontSize: '8pt' }}>{apt.notes || '-'}</TableCell>}
                        </TableRow>
                      )
                    })}
                  </TableBody>
                </Table>
              </TableContainer>
            ) : (
              <Grid container spacing={2}>
                {groupAppointments.map((apt) => (
                  <Grid item xs={12} sm={6} md={4} key={apt.id}>
                    <Paper
                      variant="outlined"
                      className="appointment-card"
                      sx={{
                        p: 1.5,
                        borderLeft: `4px solid ${
                          apt.formType === 0 ? '#1976d2' : apt.formType === 1 ? '#2e7d32' : '#ed6c02'
                        }`,
                      }}
                    >
                      <Box sx={{ display: 'flex', justifyContent: 'space-between', mb: 1 }}>
                        <Typography variant="subtitle2" fontWeight="bold">
                          {format(new Date(apt.scheduledDateTime), 'HH:mm', { locale: ru })}
                        </Typography>
                        <Chip
                          size="small"
                          label={apt.status}
                          color={getStatusColor(apt.status) as any}
                          sx={{ fontSize: '0.7rem', height: 20 }}
                        />
                      </Box>
                      <Typography variant="body2" gutterBottom>
                        <strong>Пациент:</strong> {apt.patientName}
                      </Typography>
                      {options.groupBy !== 'staff' && (
                        <Typography variant="body2" gutterBottom>
                          <strong>Специалист:</strong> {apt.staffName}
                        </Typography>
                      )}
                      {options.groupBy !== 'service' && (
                        <Typography variant="body2" gutterBottom>
                          <strong>Услуга:</strong> {apt.serviceName}
                        </Typography>
                      )}
                      {options.showNotes && apt.notes && (
                        <Typography variant="caption" color="text.secondary" display="block" sx={{ mt: 1 }}>
                          <strong>Заметки:</strong> {apt.notes}
                        </Typography>
                      )}
                    </Paper>
                  </Grid>
                ))}
              </Grid>
            )}
          </Box>
        ))}
      </Box>
    )
  }

  const renderContent = () => {
    if (options.scope === 'patient') {
      return renderPatientView()
    }
    if (options.scope === 'staff') {
      return renderStaffView()
    }

    // Если выбрана группировка, показываем группированное представление
    if (options.groupBy !== 'time') {
      return renderGroupedView()
    }

    // Календарное представление для недели/месяца
    if ((options.scope === 'week' || options.scope === 'month') && options.layout === 'compact') {
      return renderCalendarView()
    }

    // Общее представление
    if (options.layout === 'table') {
      return renderTableView()
    }
    if (options.layout === 'detailed') {
      return renderDetailedView()
    }
    return renderCompactView()
  }

  // Применяем стили страницы
  const pageStyle = useMemo(() => {
    return {
      '@media print': {
        '&': {
          padding: 0,
          margin: 0,
        },
        '& .no-print': {
          display: 'none',
        },
        '& .print-content': {
          marginTop: options.showHeader ? '70px' : '0',
          marginBottom: options.showFooter ? '50px' : '0',
        },
        '& .font-size-small': {
          fontSize: '10pt !important',
        },
        '& .font-size-medium': {
          fontSize: '12pt !important',
        },
        '& .font-size-large': {
          fontSize: '14pt !important',
        },
        '& .color-grayscale': {
          filter: 'grayscale(100%)',
        },
        '& .color-bw': {
          filter: 'grayscale(100%) contrast(1.2)',
        },
      },
    }
  }, [options])

  // Скрипт для нумерации страниц при печати
  useEffect(() => {
    if (options.showPageNumbers) {
      const script = document.createElement('script')
      script.textContent = `
        (function() {
          if (window.matchMedia && window.matchMedia('print').matches) {
            const pageNumbers = document.querySelectorAll('.page-number-value');
            let pageNum = 1;
            pageNumbers.forEach(function(el) {
              el.textContent = pageNum++;
            });
          }
        })();
      `
      document.head.appendChild(script)
      return () => {
        if (document.head.contains(script)) {
          document.head.removeChild(script)
        }
      }
    }
  }, [options.showPageNumbers])

  return (
    <Box
      sx={pageStyle}
      className={`font-size-${options.fontSize} color-${options.colorMode}`}
    >
      {/* Верхний колонтитул */}
      {options.showHeader && (
        <Box
          className="print-header no-print"
          sx={{
            '@media print': {
              display: 'block !important',
              position: 'fixed',
              top: 0,
              left: 0,
              right: 0,
              height: '60px',
              background: 'white',
              borderBottom: '2px solid #333',
              padding: '10px',
              display: 'flex',
              justifyContent: 'space-between',
              alignItems: 'center',
            },
            display: 'none',
          }}
        >
          <Typography variant="h6">
            {options.headerText || options.title || 'Расписание назначений'}
          </Typography>
          {options.showDateRange && (
            <Typography variant="body2">
              {format(options.startDate, 'dd.MM.yyyy', { locale: ru })} -{' '}
              {format(options.endDate, 'dd.MM.yyyy', { locale: ru })}
            </Typography>
          )}
          {options.showPageNumbers && (
            <Typography variant="body2" component="div" className="page-number">
              Страница <span className="page-number-value"></span>
            </Typography>
          )}
        </Box>
      )}

      {/* Контент */}
      <Box className="print-content">
        {/* Заголовок */}
        <Paper sx={{ p: 3, mb: 3, '@media print': { boxShadow: 'none', border: 'none' } }}>
          <Typography variant="h4" gutterBottom>
            {options.title || 'Расписание назначений'}
          </Typography>
          {options.showDateRange && (
            <Typography variant="body2" color="text.secondary">
              Период: {format(options.startDate, 'dd.MM.yyyy', { locale: ru })} -{' '}
              {format(options.endDate, 'dd.MM.yyyy', { locale: ru })}
            </Typography>
          )}
          {options.showStatistics && (
            <>
              <Typography variant="body2" color="text.secondary" sx={{ mt: 1 }}>
                Всего назначений: {filteredAppointments.length}
              </Typography>
              <Box sx={{ display: 'flex', gap: 1, mt: 2, flexWrap: 'wrap' }}>
                <Chip
                  size="small"
                  label={`Запланировано: ${filteredAppointments.filter((a) => a.status.toLowerCase() === 'scheduled').length}`}
                  color="primary"
                />
                <Chip
                  size="small"
                  label={`В работе: ${filteredAppointments.filter((a) => a.status.toLowerCase() === 'inprogress').length}`}
                  color="warning"
                />
                <Chip
                  size="small"
                  label={`Завершено: ${filteredAppointments.filter((a) => a.status.toLowerCase() === 'completed').length}`}
                  color="success"
                />
                {options.includeCancelled && (
                  <Chip
                    size="small"
                    label={`Отменено: ${filteredAppointments.filter((a) => a.status.toLowerCase() === 'cancelled').length}`}
                    color="error"
                  />
                )}
              </Box>
            </>
          )}
        </Paper>

        {/* Содержимое */}
        {renderContent()}
      </Box>

      {/* Нижний колонтитул */}
      {options.showFooter && (
        <Box
          className="print-footer no-print"
          sx={{
            '@media print': {
              display: 'block !important',
              position: 'fixed',
              bottom: 0,
              left: 0,
              right: 0,
              height: '40px',
              background: 'white',
              borderTop: '1px solid #ccc',
              padding: '8px',
              textAlign: 'center',
              fontSize: '10pt',
              color: '#666',
            },
            display: 'none',
          }}
        >
          <Typography variant="caption" component="div">
            {options.footerText || `Распечатано: ${format(new Date(), 'dd.MM.yyyy HH:mm', { locale: ru })}`}
            {options.showPageNumbers && (
              <span> | Страница <span className="page-number-value"></span></span>
            )}
          </Typography>
        </Box>
      )}

      {/* Футер (если колонтитул отключен) */}
      {!options.showFooter && (
        <Box sx={{ mt: 4, textAlign: 'center', '@media print': { pageBreakInside: 'avoid' } }}>
          <Typography variant="caption" color="text.secondary">
            Распечатано: {format(new Date(), 'dd.MM.yyyy HH:mm', { locale: ru })}
          </Typography>
        </Box>
      )}
    </Box>
  )
}

