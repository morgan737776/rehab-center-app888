import { useState, useMemo } from 'react'
import {
  Box,
  Paper,
  Typography,
  Chip,
  Stack,
  Grid,
  Card,
  CardContent,
  IconButton,
  Tooltip,
  alpha,
  LinearProgress,
} from '@mui/material'
import { format, isSameDay, addDays, startOfWeek, endOfWeek } from 'date-fns'
import { ru } from 'date-fns/locale'
import {
  resourcesScheduleService,
  ResourceScheduleDto,
  ResourceType,
  ResourceAvailabilityStatus,
} from '@/services/resourcesSchedule.service'
import { useQuery } from '@tanstack/react-query'
import { LoadingSpinner } from '@/components/common/LoadingSpinner'
import PersonIcon from '@mui/icons-material/Person'
import MeetingRoomIcon from '@mui/icons-material/MeetingRoom'
import MedicalServicesIcon from '@mui/icons-material/MedicalServices'
import CheckCircleIcon from '@mui/icons-material/CheckCircle'
import CancelIcon from '@mui/icons-material/Cancel'
import BuildIcon from '@mui/icons-material/Build'
import BlockIcon from '@mui/icons-material/Block'

interface ResourceCalendarViewProps {
  date: Date
  resourceTypes?: ResourceType[]
  onResourceClick?: (resourceId: string) => void
  onAppointmentClick?: (appointmentId: string) => void
  selectedResourceIds?: string[]
}

const ResourceCalendarView: React.FC<ResourceCalendarViewProps> = ({
  date,
  resourceTypes,
  onResourceClick,
  onAppointmentClick,
  selectedResourceIds = [],
}) => {
  const [selectedDate, setSelectedDate] = useState(date)

  // Загрузка календаря ресурсов
  const { data: calendar, isLoading, error } = useQuery({
    queryKey: ['resource-calendar', selectedDate.toISOString(), resourceTypes],
    queryFn: () => resourcesScheduleService.getResourceCalendar(selectedDate, resourceTypes),
    enabled: !!selectedDate,
    retry: 1,
    retryDelay: 1000,
  })

  const getResourceTypeIcon = (type: ResourceType) => {
    switch (type) {
      case ResourceType.Staff:
        return <PersonIcon fontSize="small" />
      case ResourceType.Room:
        return <MeetingRoomIcon fontSize="small" />
      case ResourceType.Equipment:
        return <MedicalServicesIcon fontSize="small" />
      default:
        return null
    }
  }

  const getResourceTypeLabel = (type: ResourceType): string => {
    switch (type) {
      case ResourceType.Staff:
        return 'Сотрудник'
      case ResourceType.Room:
        return 'Кабинет'
      case ResourceType.Equipment:
        return 'Оборудование'
      default:
        return 'Неизвестно'
    }
  }

  const getAvailabilityStatusColor = (status: ResourceAvailabilityStatus): string => {
    switch (status) {
      case ResourceAvailabilityStatus.Available:
        return 'success'
      case ResourceAvailabilityStatus.Busy:
        return 'warning'
      case ResourceAvailabilityStatus.Maintenance:
        return 'error'
      case ResourceAvailabilityStatus.Unavailable:
        return 'default'
      case ResourceAvailabilityStatus.Reserved:
        return 'info'
      default:
        return 'default'
    }
  }

  const getAvailabilityStatusIcon = (status: ResourceAvailabilityStatus) => {
    switch (status) {
      case ResourceAvailabilityStatus.Available:
        return <CheckCircleIcon fontSize="small" />
      case ResourceAvailabilityStatus.Maintenance:
        return <BuildIcon fontSize="small" />
      case ResourceAvailabilityStatus.Unavailable:
        return <BlockIcon fontSize="small" />
      default:
        return null
    }
  }

  const getAvailabilityStatusLabel = (status: ResourceAvailabilityStatus): string => {
    switch (status) {
      case ResourceAvailabilityStatus.Available:
        return 'Доступен'
      case ResourceAvailabilityStatus.Busy:
        return 'Занят'
      case ResourceAvailabilityStatus.Maintenance:
        return 'В обслуживании'
      case ResourceAvailabilityStatus.Unavailable:
        return 'Недоступен'
      case ResourceAvailabilityStatus.Reserved:
        return 'Забронирован'
      default:
        return 'Неизвестно'
    }
  }

  // Группировка ресурсов по типам
  const resourcesByType = useMemo(() => {
    if (!calendar?.resources) {
      return {
        [ResourceType.Staff]: [],
        [ResourceType.Room]: [],
        [ResourceType.Equipment]: [],
      } as Record<ResourceType, ResourceScheduleDto[]>
    }

    const grouped: Record<ResourceType, ResourceScheduleDto[]> = {
      [ResourceType.Staff]: [],
      [ResourceType.Room]: [],
      [ResourceType.Equipment]: [],
    }

    calendar.resources.forEach((resource) => {
      if (grouped[resource.resourceType]) {
        grouped[resource.resourceType].push(resource)
      }
    })

    return grouped
  }, [calendar])

  if (isLoading) {
    return <LoadingSpinner />
  }

  if (error) {
    return (
      <Box sx={{ p: 3, textAlign: 'center' }}>
        <Typography color="error">
          Ошибка загрузки календаря ресурсов: {error instanceof Error ? error.message : 'Неизвестная ошибка'}
        </Typography>
        <Typography variant="caption" color="text.secondary" sx={{ mt: 1, display: 'block' }}>
          Убедитесь, что миграция БД применена и API доступен
        </Typography>
      </Box>
    )
  }

  if (!calendar) {
    return (
      <Box sx={{ p: 3, textAlign: 'center' }}>
        <Typography color="text.secondary">Нет данных для отображения</Typography>
      </Box>
    )
  }

  return (
    <Box>
      {/* Статистика */}
      {calendar.statistics && (
        <Paper sx={{ p: 2, mb: 2 }}>
          <Grid container spacing={2}>
            <Grid item xs={12} sm={6} md={2}>
              <Typography variant="caption" color="text.secondary">
                Всего ресурсов
              </Typography>
              <Typography variant="h6">{calendar.statistics.totalResources}</Typography>
            </Grid>
            <Grid item xs={12} sm={6} md={2}>
              <Typography variant="caption" color="text.secondary">
                Доступно
              </Typography>
              <Typography variant="h6" color="success.main">
                {calendar.statistics.availableResources}
              </Typography>
            </Grid>
            <Grid item xs={12} sm={6} md={2}>
              <Typography variant="caption" color="text.secondary">
                Занято
              </Typography>
              <Typography variant="h6" color="warning.main">
                {calendar.statistics.busyResources}
              </Typography>
            </Grid>
            <Grid item xs={12} sm={6} md={2}>
              <Typography variant="caption" color="text.secondary">
                В обслуживании
              </Typography>
              <Typography variant="h6" color="error.main">
                {calendar.statistics.maintenanceResources}
              </Typography>
            </Grid>
            <Grid item xs={12} sm={6} md={2}>
              <Typography variant="caption" color="text.secondary">
                Назначений
              </Typography>
              <Typography variant="h6">{calendar.statistics.totalAppointments}</Typography>
            </Grid>
            <Grid item xs={12} sm={6} md={2}>
              <Typography variant="caption" color="text.secondary">
                Средняя загрузка
              </Typography>
              <Typography variant="h6">
                {calendar.statistics.averageOccupancy.toFixed(1)}%
              </Typography>
              <LinearProgress
                variant="determinate"
                value={calendar.statistics.averageOccupancy}
                sx={{ mt: 0.5 }}
              />
            </Grid>
          </Grid>
        </Paper>
      )}

      {/* Ресурсы по типам */}
      {Object.entries(resourcesByType).map(([type, resources]) => {
        if (!resources || resources.length === 0) return null

        const resourceType = parseInt(type) as ResourceType

        return (
          <Box key={type} sx={{ mb: 3 }}>
            <Stack direction="row" spacing={1} alignItems="center" sx={{ mb: 2 }}>
              {getResourceTypeIcon(resourceType)}
              <Typography variant="h6">{getResourceTypeLabel(resourceType)}</Typography>
              <Chip label={resources.length} size="small" />
            </Stack>

            <Grid container spacing={2}>
              {resources.map((resource) => {
                const isSelected = selectedResourceIds.includes(resource.resourceId)
                const occupancy = resource.loadStatistics?.occupancyPercentage || 0

                return (
                  <Grid item xs={12} sm={6} md={4} key={resource.resourceId}>
                    <Card
                      sx={{
                        cursor: onResourceClick ? 'pointer' : 'default',
                        border: isSelected ? 2 : 1,
                        borderColor: isSelected ? 'primary.main' : 'divider',
                        '&:hover': onResourceClick
                          ? {
                              boxShadow: 4,
                              transform: 'translateY(-2px)',
                              transition: 'all 0.2s',
                            }
                          : {},
                      }}
                      onClick={() => onResourceClick?.(resource.resourceId)}
                    >
                      <CardContent>
                        <Stack spacing={1}>
                          <Stack direction="row" spacing={1} alignItems="center">
                            <Typography variant="subtitle1" fontWeight="medium" sx={{ flex: 1 }}>
                              {resource.resourceName}
                            </Typography>
                            <Chip
                              icon={getAvailabilityStatusIcon(resource.availabilityStatus)}
                              label={getAvailabilityStatusLabel(resource.availabilityStatus)}
                              size="small"
                              color={
                                getAvailabilityStatusColor(
                                  resource.availabilityStatus
                                ) as any
                              }
                            />
                          </Stack>

                          {resource.location && (
                            <Typography variant="caption" color="text.secondary">
                              {resource.location}
                            </Typography>
                          )}

                          <Box>
                            <Stack direction="row" spacing={1} alignItems="center" sx={{ mb: 0.5 }}>
                              <Typography variant="caption" color="text.secondary">
                                Загрузка:
                              </Typography>
                              <Typography variant="caption" fontWeight="medium">
                                {occupancy.toFixed(0)}%
                              </Typography>
                            </Stack>
                            <LinearProgress
                              variant="determinate"
                              value={occupancy}
                              color={occupancy > 80 ? 'error' : occupancy > 50 ? 'warning' : 'success'}
                            />
                          </Box>

                          <Typography variant="caption" color="text.secondary">
                            Назначений: {resource.appointments.length}
                          </Typography>

                          {/* Список назначений */}
                          {resource.appointments.length > 0 && (
                            <Box sx={{ mt: 1 }}>
                              {resource.appointments.slice(0, 3).map((apt) => (
                                <Paper
                                  key={apt.appointmentId}
                                  sx={{
                                    p: 0.5,
                                    mb: 0.5,
                                    bgcolor: alpha('#1976d2', 0.1),
                                    cursor: onAppointmentClick ? 'pointer' : 'default',
                                  }}
                                  onClick={(e) => {
                                    e.stopPropagation()
                                    onAppointmentClick?.(apt.appointmentId)
                                  }}
                                >
                                  <Typography variant="caption" fontSize="0.7rem">
                                    {format(new Date(apt.scheduledDateTime), 'HH:mm', { locale: ru })}{' '}
                                    - {apt.patientName}
                                  </Typography>
                                </Paper>
                              ))}
                              {resource.appointments.length > 3 && (
                                <Typography variant="caption" color="text.secondary">
                                  +{resource.appointments.length - 3} еще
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
          </Box>
        )
      })}
    </Box>
  )
}

export default ResourceCalendarView
