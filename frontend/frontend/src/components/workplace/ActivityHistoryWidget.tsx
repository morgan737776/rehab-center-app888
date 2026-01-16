import React, { useState } from 'react'
import {
  Paper,
  Typography,
  List,
  ListItem,
  ListItemText,
  Box,
  Chip,
  Stack,
  alpha,
  useTheme,
  CircularProgress,
  Alert,
  IconButton,
  MenuItem,
  Select,
  FormControl,
  InputLabel,
  Collapse,
} from '@mui/material'
import ExpandMoreIcon from '@mui/icons-material/ExpandMore'
import ExpandLessIcon from '@mui/icons-material/ExpandLess'
import { useQuery } from '@tanstack/react-query'
import { useNavigate } from 'react-router-dom'
import { format, formatDistanceToNow } from 'date-fns'
import { ru } from 'date-fns/locale'
import DescriptionIcon from '@mui/icons-material/Description'
import EventIcon from '@mui/icons-material/Event'
import CheckCircleIcon from '@mui/icons-material/CheckCircle'
import PersonIcon from '@mui/icons-material/Person'
import { clinicalDocumentsService } from '@/services/clinical/clinicalDocuments.service'
import { appointmentsService } from '@/services/appointments.service'
import { useAuthStore } from '@/stores/authStore'
import { subDays } from 'date-fns'
import { queryKeys } from '@/config/queryKeys'

// Проверка что queryKeys импортирован
if (!queryKeys) {
  console.error('[ActivityHistoryWidget] queryKeys не импортирован!')
}

interface ActivityItem {
  id: string
  type: 'document_created' | 'document_signed' | 'appointment_started' | 'appointment_completed'
  timestamp: string
  title: string
  description: string
  patientId?: string
  patientName?: string
  documentId?: string
  appointmentId?: string
}

export const ActivityHistoryWidget = () => {
  const navigate = useNavigate()
  const theme = useTheme()
  const { user } = useAuthStore()
  const [filterType, setFilterType] = useState<string>('all')
  const [daysBack, setDaysBack] = useState(30) // По умолчанию 30 дней для показа больше активности
  const [expanded, setExpanded] = useState(false)

  const startDate = React.useMemo(() => {
    const date = subDays(new Date(), daysBack)
    date.setHours(0, 0, 0, 0) // Нормализуем время для стабильности
    return date
  }, [daysBack])

  // Проверяем, является ли пользователь администратором
  const isAdminUser = user?.roles?.some(role => 
    role.toLowerCase() === 'admin' || role.toLowerCase() === 'administrator'
  ) || false

  const { data: documents = [], isLoading: documentsLoading, error: documentsError } = useQuery({
    queryKey: queryKeys.workplace.activity(user?.staffId, isAdminUser, startDate.toISOString()),
    queryFn: async () => {
      try {
        // Если администратор - получаем все документы, иначе фильтруем по staffId
        if (isAdminUser) {
        const result = await clinicalDocumentsService.getAll({
          dateFrom: startDate.toISOString(),
        })
        // Уменьшаем логирование для производительности
        if (result?.length > 0) {
          console.log('[ActivityHistory] Documents (admin):', result.length)
        }
        return Array.isArray(result) ? result : []
        }
        const result = await clinicalDocumentsService.getAll({
          staffId: user?.staffId,
          dateFrom: startDate.toISOString(),
        })
        // Уменьшаем логирование для производительности
        if (result?.length > 0) {
          console.log('[ActivityHistory] Documents (staff):', result.length)
        }
        return Array.isArray(result) ? result : []
      } catch (error) {
        console.error('[ActivityHistory] Error loading documents:', error)
        return []
      }
    },
    enabled: isAdminUser || !!user?.staffId,
    staleTime: 10000, // 10 секунд - более частое обновление для новых документов
    cacheTime: 300000, // 5 минут - кэш на 5 минут
    refetchOnWindowFocus: false, // Не обновлять при фокусе окна (уменьшает нагрузку)
    refetchOnMount: true, // Обновлять при монтировании
  })

  const { data: appointments = [], isLoading: appointmentsLoading, error: appointmentsError } = useQuery({
    queryKey: queryKeys.workplace.appointments.activity(user?.staffId, isAdminUser, startDate.toISOString()),
    queryFn: async () => {
      try {
        const allAppointments = await appointmentsService.getAll(startDate, new Date())
        // Уменьшаем логирование для производительности
        // Если администратор - показываем все приемы, иначе фильтруем по staffId
        if (isAdminUser) {
          const result = Array.isArray(allAppointments) ? allAppointments : []
          if (result.length > 0) {
            console.log('[ActivityHistory] Appointments (admin):', result.length)
          }
          return result
        }
        const filtered = Array.isArray(allAppointments) 
          ? allAppointments.filter((apt: any) => String(apt.staffId) === String(user?.staffId))
          : []
        if (filtered.length > 0) {
          console.log('[ActivityHistory] Appointments (staff):', filtered.length)
        }
        return filtered
      } catch (error) {
        console.error('[ActivityHistory] Error loading appointments:', error)
        return []
      }
    },
    enabled: isAdminUser || !!user?.staffId,
    staleTime: 10000, // 10 секунд - более частое обновление для новых документов
    cacheTime: 300000, // 5 минут - кэш на 5 минут
    refetchOnWindowFocus: false, // Не обновлять при фокусе окна (уменьшает нагрузку)
    refetchOnMount: true, // Обновлять при монтировании
  })

  const isLoading = documentsLoading || appointmentsLoading

  const activities: ActivityItem[] = React.useMemo(() => {
    const items: ActivityItem[] = []

    // Документы
    if (Array.isArray(documents)) {
      documents.forEach((doc: any) => {
        if (!doc) return
        
        // Используем ExaminationDate как приоритетное поле (как в бэкенде), затем createdAt
        // Это важно, так как фильтрация в бэкенде идет по ExaminationDate
        const timestamp = doc.examinationDate || doc.createdAt || doc.createdDate || doc.dateCreated || doc.date
        if (!timestamp) {
          if (process.env.NODE_ENV === 'development') {
            console.warn('[ActivityHistory] Document without timestamp:', doc.id, doc)
          }
          return
        }

        // Используем ExaminationDate как приоритетное поле (совпадает с фильтрацией в бэкенде)
        const docTimestamp = doc.examinationDate || doc.createdAt || timestamp
        items.push({
          id: `doc_created_${doc.id}`,
          type: 'document_created',
          timestamp: docTimestamp,
          title: 'Создан документ',
          description: doc.title || doc.documentType || 'Без названия',
          patientId: doc.patientId,
          patientName: doc.patientName || doc.patient?.fullName || doc.patient?.name,
          documentId: doc.id,
        })

        if (doc.isSigned && doc.signedAt) {
          items.push({
            id: `doc_signed_${doc.id}`,
            type: 'document_signed',
            timestamp: doc.signedAt,
            title: 'Подписан документ',
            description: doc.title || doc.documentType || 'Без названия',
            patientId: doc.patientId,
            patientName: doc.patientName || doc.patient?.fullName || doc.patient?.name,
            documentId: doc.id,
          })
        }
      })
    }

    // Приемы
    if (Array.isArray(appointments)) {
      appointments.forEach((apt: any) => {
        if (!apt) return
        
        const status = apt.status?.toLowerCase() || String(apt.status)?.toLowerCase()
        const timestamp = apt.scheduledDateTime || apt.startTime || apt.dateTime
        
        if (!timestamp) return

        if (status === 'inprogress' || status === '2' || apt.status === 2) {
          items.push({
            id: `apt_started_${apt.id}`,
            type: 'appointment_started',
            timestamp: timestamp,
            title: 'Начат прием',
            description: `Прием с ${apt.patientName || apt.patient?.fullName || apt.patient?.name || 'пациентом'}`,
            patientId: apt.patientId,
            patientName: apt.patientName || apt.patient?.fullName || apt.patient?.name,
            appointmentId: apt.id,
          })
        }

        if (status === 'completed' || status === '3' || apt.status === 3) {
          items.push({
            id: `apt_completed_${apt.id}`,
            type: 'appointment_completed',
            timestamp: apt.endTime || timestamp,
            title: 'Завершен прием',
            description: `Прием с ${apt.patientName || apt.patient?.fullName || apt.patient?.name || 'пациентом'}`,
            patientId: apt.patientId,
            patientName: apt.patientName || apt.patient?.fullName || apt.patient?.name,
            appointmentId: apt.id,
          })
        }
      })
    }

    // Фильтруем валидные элементы с timestamp и по дате
    const validItems = items.filter(item => {
      try {
        const date = new Date(item.timestamp)
        if (isNaN(date.getTime())) {
          // Уменьшаем логирование - только в dev режиме
          if (process.env.NODE_ENV === 'development') {
            console.warn('[ActivityHistory] Invalid timestamp:', item.timestamp)
          }
          return false
        }
        
        // Фильтруем по выбранному периоду
        const itemDate = date.getTime()
        const startDateMs = startDate.getTime()
        return itemDate >= startDateMs
      } catch (error) {
        // Уменьшаем логирование - только в dev режиме
        if (process.env.NODE_ENV === 'development') {
          console.error('[ActivityHistory] Error filtering item:', error)
        }
        return false
      }
    })
    
    // Логируем только если есть проблемы или в dev режиме
    if (process.env.NODE_ENV === 'development' && items.length > 0 && validItems.length === 0 && documents.length > 0) {
      console.warn('[ActivityHistory] ⚠️ Документы есть, но activities пустой!', {
        totalItems: items.length,
        validItems: validItems.length,
        documentsCount: documents.length,
        appointmentsCount: appointments.length,
        startDate: startDate.toISOString()
      })
    }

    return validItems.sort((a, b) => new Date(b.timestamp).getTime() - new Date(a.timestamp).getTime()).slice(0, 20)
  }, [documents, appointments, startDate])

  // Логирование для отладки (только в dev режиме и при проблемах)
  React.useEffect(() => {
    // Логируем только в dev режиме или если есть проблемы
    if (process.env.NODE_ENV === 'development' && (activities.length === 0 && documents.length > 0)) {
      console.warn('[ActivityHistory] ⚠️ Документы есть, но activities пустой!', {
        documentsCount: documents.length,
        activitiesCount: activities.length,
        startDate: startDate.toISOString(),
        firstDocument: documents[0]
      })
    }
  }, [daysBack, documents.length, appointments.length, activities.length, startDate, activities])

  const filteredActivities = activities.filter((activity) => {
    if (filterType === 'all') return true
    return activity.type === filterType
  })

  const getActivityIcon = (type: ActivityItem['type']) => {
    switch (type) {
      case 'document_created':
        return <DescriptionIcon />
      case 'document_signed':
        return <CheckCircleIcon />
      case 'appointment_started':
        return <EventIcon />
      case 'appointment_completed':
        return <CheckCircleIcon />
      default:
        return <DescriptionIcon />
    }
  }

  const getActivityColor = (type: ActivityItem['type']) => {
    switch (type) {
      case 'document_created':
        return 'primary'
      case 'document_signed':
        return 'success'
      case 'appointment_started':
        return 'warning'
      case 'appointment_completed':
        return 'success'
      default:
        return 'default'
    }
  }

  const handleActivityClick = (activity: ActivityItem) => {
    if (activity.documentId) {
      navigate(`/clinical?documentId=${activity.documentId}`)
    } else if (activity.patientId) {
      navigate(`/patients/${activity.patientId}`)
    }
  }

  return (
    <Paper
      elevation={2}
      sx={{
        p: 1.5,
        borderRadius: 2,
        background: `linear-gradient(135deg, ${alpha(theme.palette.secondary.main, 0.05)} 0%, ${alpha(
          theme.palette.background.paper,
          1
        )} 100%)`,
      }}
    >
      {/* Компактный заголовок с кнопкой разворачивания */}
      <Stack 
        direction="row" 
        alignItems="center" 
        spacing={1}
        sx={{ 
          cursor: 'pointer',
          userSelect: 'none',
        }}
        onClick={() => setExpanded(!expanded)}
      >
        <DescriptionIcon color="secondary" sx={{ fontSize: 20 }} />
        <Typography variant="body2" fontWeight={600} sx={{ flex: 1 }}>
          История активности
        </Typography>
        <Chip 
          label={filteredActivities.length} 
          size="small" 
          color="secondary" 
          sx={{ height: 20, fontSize: '0.7rem' }} 
        />
        {filteredActivities.length > 0 && (
          <IconButton
            size="small"
            onClick={(e) => {
              e.stopPropagation()
              setExpanded(!expanded)
            }}
            sx={{ p: 0.5 }}
          >
            {expanded ? <ExpandLessIcon fontSize="small" /> : <ExpandMoreIcon fontSize="small" />}
          </IconButton>
        )}
      </Stack>

      {/* Выдвигающийся список */}
      <Collapse in={expanded || filteredActivities.length === 0}>
        <Box sx={{ mt: 1 }}>
          {/* Фильтры */}
          <Stack direction="row" spacing={1} sx={{ mb: 1 }}>
            <FormControl size="small" sx={{ minWidth: 120, flex: 1 }}>
              <InputLabel sx={{ fontSize: '0.75rem' }}>Тип</InputLabel>
              <Select 
                value={filterType} 
                onChange={(e) => setFilterType(e.target.value)} 
                label="Тип"
                sx={{ 
                  fontSize: '0.75rem',
                  height: 32,
                }}
              >
                <MenuItem value="all" sx={{ fontSize: '0.75rem' }}>Все</MenuItem>
                <MenuItem value="document_created" sx={{ fontSize: '0.75rem' }}>Создание</MenuItem>
                <MenuItem value="document_signed" sx={{ fontSize: '0.75rem' }}>Подписание</MenuItem>
                <MenuItem value="appointment_started" sx={{ fontSize: '0.75rem' }}>Начало</MenuItem>
                <MenuItem value="appointment_completed" sx={{ fontSize: '0.75rem' }}>Завершение</MenuItem>
              </Select>
            </FormControl>
            <FormControl size="small" sx={{ minWidth: 100 }}>
              <InputLabel sx={{ fontSize: '0.75rem' }}>Период</InputLabel>
              <Select 
                value={daysBack} 
                onChange={(e) => setDaysBack(Number(e.target.value))} 
                label="Период"
                sx={{ 
                  fontSize: '0.75rem',
                  height: 32,
                }}
              >
                <MenuItem value={1} sx={{ fontSize: '0.75rem' }}>Сегодня</MenuItem>
                <MenuItem value={7} sx={{ fontSize: '0.75rem' }}>7 дней</MenuItem>
                <MenuItem value={30} sx={{ fontSize: '0.75rem' }}>30 дней</MenuItem>
                <MenuItem value={90} sx={{ fontSize: '0.75rem' }}>90 дней</MenuItem>
              </Select>
            </FormControl>
          </Stack>

          {(documentsError || appointmentsError) && (
            <Alert severity="warning" sx={{ mb: 1, py: 0.5, fontSize: '0.75rem' }}>
              Ошибка загрузки данных: {documentsError?.message || appointmentsError?.message || 'Неизвестная ошибка'}
            </Alert>
          )}

          {isLoading ? (
            <Box sx={{ display: 'flex', justifyContent: 'center', py: 2 }}>
              <CircularProgress size={24} />
            </Box>
          ) : filteredActivities.length === 0 ? (
            <Alert severity="info" sx={{ py: 0.5, fontSize: '0.75rem' }}>
              <Typography variant="body2" fontWeight={500} gutterBottom sx={{ fontSize: '0.75rem' }}>
                Нет активности за выбранный период
              </Typography>
              <Typography variant="caption">
                {documents.length === 0 && appointments.length === 0 
                  ? 'Попробуйте изменить период или убедитесь, что у вас есть документы и приемы.'
                  : `Найдено документов: ${documents.length}, приемов: ${appointments.length}, но нет подходящих событий.`}
              </Typography>
            </Alert>
          ) : (
        <List sx={{ p: 0, maxHeight: 400, overflow: 'auto' }}>
          {filteredActivities.map((activity) => (
            <ListItem
              key={activity.id}
              sx={{
                mb: 1,
                borderRadius: 2,
                border: `1px solid ${alpha(theme.palette.divider, 0.1)}`,
                cursor: activity.documentId || activity.patientId ? 'pointer' : 'default',
                '&:hover': {
                  borderColor: theme.palette.secondary.main,
                  backgroundColor: alpha(theme.palette.secondary.main, 0.05),
                },
              }}
              onClick={() => handleActivityClick(activity)}
            >
              <Box
                sx={{
                  display: 'flex',
                  alignItems: 'center',
                  justifyContent: 'center',
                  width: 40,
                  height: 40,
                  borderRadius: '50%',
                  bgcolor: alpha(theme.palette[getActivityColor(activity.type)].main, 0.1),
                  color: theme.palette[getActivityColor(activity.type)].main,
                  mr: 2,
                }}
              >
                {getActivityIcon(activity.type)}
              </Box>
              <Box sx={{ flex: 1 }}>
                <Stack direction="row" spacing={1} alignItems="center" sx={{ mb: 0.5 }}>
                  <Typography variant="body1" fontWeight={500}>
                    {activity.title}
                  </Typography>
                  <Chip
                    label={activity.type === 'document_created' ? 'Документ' : 'Прием'}
                    size="small"
                    color={getActivityColor(activity.type)}
                    sx={{ height: 18, fontSize: '0.65rem' }}
                  />
                </Stack>
                <ListItemText
                  primary={
                    <Typography variant="body2" color="text.primary">
                      {activity.description}
                    </Typography>
                  }
                  secondary={
                    <Typography component="div" variant="body2" color="text.secondary">
                      <Stack direction="row" spacing={1} alignItems="center" sx={{ mt: 0.5 }}>
                        {activity.patientName && (
                          <>
                            <PersonIcon sx={{ fontSize: 14, color: 'text.secondary' }} />
                            <Typography variant="caption" color="text.secondary" component="span">
                              {activity.patientName}
                            </Typography>
                            <Typography variant="caption" color="text.secondary" component="span">
                              •
                            </Typography>
                          </>
                        )}
                        <Typography variant="caption" color="text.secondary" component="span">
                          {formatDistanceToNow(new Date(activity.timestamp), { addSuffix: true, locale: ru })}
                        </Typography>
                        <Typography variant="caption" color="text.secondary" component="span">
                          ({format(new Date(activity.timestamp), 'dd.MM.yyyy HH:mm', { locale: ru })})
                        </Typography>
                      </Stack>
                    </Typography>
                  }
                />
              </Box>
            </ListItem>
          ))}
        </List>
      )}
        </Box>
      </Collapse>
    </Paper>
  )
}

