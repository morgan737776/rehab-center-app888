import React, { useState } from 'react'
import {
  Paper,
  Typography,
  List,
  ListItem,
  ListItemText,
  ListItemButton,
  Box,
  Chip,
  Stack,
  alpha,
  useTheme,
  CircularProgress,
  Alert,
  Avatar,
  TextField,
  InputAdornment,
  Button,
  IconButton,
  Collapse,
} from '@mui/material'
import ExpandMoreIcon from '@mui/icons-material/ExpandMore'
import ExpandLessIcon from '@mui/icons-material/ExpandLess'
import { useQuery } from '@tanstack/react-query'
import { useNavigate } from 'react-router-dom'
import { format, subDays } from 'date-fns'
import { ru } from 'date-fns/locale'
import PersonIcon from '@mui/icons-material/Person'
import SearchIcon from '@mui/icons-material/Search'
import VisibilityIcon from '@mui/icons-material/Visibility'
import DescriptionIcon from '@mui/icons-material/Description'
import { clinicalDocumentsService } from '@/services/clinical/clinicalDocuments.service'
import { useAuthStore } from '@/stores/authStore'
import { appointmentsService } from '@/services/appointments.service'
import { queryKeys } from '@/config/queryKeys'

interface ActivePatient {
  id: string
  name: string
  lastAppointmentDate: string
  pendingDocumentsCount: number
  status: 'active' | 'observation' | 'discharged'
  hasUpcomingAppointment: boolean
}

export const ActivePatientsWidget = () => {
  const navigate = useNavigate()
  const theme = useTheme()
  const { user } = useAuthStore()
  const [searchQuery, setSearchQuery] = useState('')
  const [showOnlyWithPending, setShowOnlyWithPending] = useState(false)
  const [expanded, setExpanded] = useState(false)

  const sevenDaysAgo = subDays(new Date(), 7)

  // Проверяем, является ли пользователь администратором
  const isAdminUser = user?.roles?.some(role => 
    role.toLowerCase() === 'admin' || role.toLowerCase() === 'administrator'
  ) || false

  // Получаем документы за последние 7 дней
  const { data: documents = [], isLoading: documentsLoading } = useQuery({
    queryKey: queryKeys.workplace.recentDocuments(user?.staffId, isAdminUser),
    queryFn: async () => {
      // Если администратор - получаем все документы, иначе фильтруем по staffId
      if (isAdminUser) {
        return await clinicalDocumentsService.getAll({
          dateFrom: sevenDaysAgo.toISOString(),
        })
      }
      return await clinicalDocumentsService.getAll({
        staffId: user?.staffId,
        dateFrom: sevenDaysAgo.toISOString(),
      })
    },
    enabled: isAdminUser || !!user?.staffId,
  })

  // Получаем приемы за последние 7 дней
  const { data: appointments = [], isLoading: appointmentsLoading } = useQuery({
    queryKey: queryKeys.workplace.appointments.recent(user?.staffId, isAdminUser),
    queryFn: async () => {
      const allAppointments = await appointmentsService.getAll(sevenDaysAgo, new Date())
      // Если администратор - показываем все приемы, иначе фильтруем по staffId
      if (isAdminUser) {
        return allAppointments
      }
      return allAppointments.filter((apt: any) => String(apt.staffId) === String(user?.staffId))
    },
    enabled: isAdminUser || !!user?.staffId,
  })

  const isLoading = documentsLoading || appointmentsLoading

  // Группируем по пациентам
  const { data: activePatients = [] } = useQuery<ActivePatient[]>({
    queryKey: ['active-patients', documents, appointments],
    queryFn: async () => {
      const patientMap = new Map<string, ActivePatient>()

      // Обрабатываем документы
      documents.forEach((doc: any) => {
        if (!doc.patientId || !doc.patientName) return

        if (!patientMap.has(doc.patientId)) {
          patientMap.set(doc.patientId, {
            id: doc.patientId,
            name: doc.patientName,
            lastAppointmentDate: '',
            pendingDocumentsCount: 0,
            status: 'active',
            hasUpcomingAppointment: false,
          })
        }

        const patient = patientMap.get(doc.patientId)!
        if (!doc.isSigned) {
          patient.pendingDocumentsCount++
        }
      })

      // Обрабатываем приемы
      appointments.forEach((apt: any) => {
        if (!apt.patientId || !apt.patientName) return

        if (!patientMap.has(apt.patientId)) {
          patientMap.set(apt.patientId, {
            id: apt.patientId,
            name: apt.patientName,
            lastAppointmentDate: apt.scheduledDateTime,
            pendingDocumentsCount: 0,
            status: 'active',
            hasUpcomingAppointment: new Date(apt.scheduledDateTime) > new Date(),
          })
        } else {
          const patient = patientMap.get(apt.patientId)!
          const aptDate = new Date(apt.scheduledDateTime)
          const lastDate = patient.lastAppointmentDate ? new Date(patient.lastAppointmentDate) : new Date(0)

          if (aptDate > lastDate) {
            patient.lastAppointmentDate = apt.scheduledDateTime
          }

          if (aptDate > new Date()) {
            patient.hasUpcomingAppointment = true
          }
        }
      })

      return Array.from(patientMap.values())
        .sort((a, b) => {
          const dateA = a.lastAppointmentDate ? new Date(a.lastAppointmentDate).getTime() : 0
          const dateB = b.lastAppointmentDate ? new Date(b.lastAppointmentDate).getTime() : 0
          return dateB - dateA
        })
    },
    enabled: !isLoading,
  })

  const filteredPatients = activePatients.filter((patient) => {
    const matchesSearch = patient.name.toLowerCase().includes(searchQuery.toLowerCase())
    const matchesFilter = !showOnlyWithPending || patient.pendingDocumentsCount > 0
    return matchesSearch && matchesFilter
  })

  const handleOpenPatient = (patientId: string) => {
    // Открываем страницу конкретного пациента для просмотра
    navigate(`/patients/${patientId}`)
  }

  const handleCreateDocument = (patientId: string, patientName: string) => {
    // Открываем страницу клиники для создания/редактирования документа конкретного пациента
    // Переключаемся на вкладку "Все документы" и фильтруем по patientId
    navigate(`/clinical?patientId=${patientId}&tab=1`)
  }

  const getStatusColor = (status: ActivePatient['status']) => {
    switch (status) {
      case 'active':
        return 'success'
      case 'observation':
        return 'warning'
      case 'discharged':
        return 'default'
      default:
        return 'default'
    }
  }

  const getStatusLabel = (status: ActivePatient['status']) => {
    switch (status) {
      case 'active':
        return 'Активен'
      case 'observation':
        return 'Наблюдение'
      case 'discharged':
        return 'Выписан'
      default:
        return status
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
        <PersonIcon color="secondary" sx={{ fontSize: 20 }} />
        <Typography variant="body2" fontWeight={600} sx={{ flex: 1 }}>
          Активные пациенты
        </Typography>
        <Chip 
          label={filteredPatients.length} 
          size="small" 
          color="secondary" 
          sx={{ height: 20, fontSize: '0.7rem' }} 
        />
        {filteredPatients.length > 0 && (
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
      <Collapse in={expanded || filteredPatients.length === 0}>
        <Box sx={{ mt: 1 }}>
          {/* Поиск и фильтры */}
          <Stack direction="row" spacing={0.5} sx={{ mb: 1 }}>
            <TextField
              fullWidth
              size="small"
              placeholder="Поиск..."
              value={searchQuery}
              onChange={(e) => setSearchQuery(e.target.value)}
              InputProps={{
                startAdornment: (
                  <InputAdornment position="start">
                    <SearchIcon fontSize="small" />
                  </InputAdornment>
                ),
              }}
              sx={{ 
                '& .MuiInputBase-root': {
                  fontSize: '0.75rem',
                  height: 32,
                }
              }}
            />
            <Button
              variant={showOnlyWithPending ? 'contained' : 'outlined'}
              size="small"
              onClick={() => setShowOnlyWithPending(!showOnlyWithPending)}
              sx={{ 
                fontSize: '0.7rem',
                px: 1,
                minWidth: 'auto',
              }}
            >
              С незавершенными
            </Button>
          </Stack>

          {isLoading ? (
            <Box sx={{ display: 'flex', justifyContent: 'center', py: 2 }}>
              <CircularProgress size={24} />
            </Box>
          ) : filteredPatients.length === 0 ? (
            <Alert severity="info" sx={{ py: 0.5, fontSize: '0.75rem' }}>
              {searchQuery || showOnlyWithPending
                ? 'Не найдено пациентов по заданным критериям'
                : 'Нет активных пациентов за последние 7 дней'}
            </Alert>
          ) : (
            <List sx={{ p: 0, maxHeight: 400, overflow: 'auto' }}>
              {filteredPatients.map((patient) => (
                <ListItem
                  key={patient.id}
                  disablePadding
                  sx={{
                    mb: 0.5,
                    borderRadius: 1,
                    border: `1px solid ${alpha(theme.palette.divider, 0.1)}`,
                    '&:hover': {
                      borderColor: theme.palette.secondary.main,
                      backgroundColor: alpha(theme.palette.secondary.main, 0.05),
                    },
                  }}
                >
                  <ListItemButton sx={{ borderRadius: 1, py: 0.75 }}>
                    <Avatar sx={{ mr: 1.5, width: 32, height: 32, bgcolor: theme.palette.secondary.main, fontSize: '0.875rem' }}>
                      {patient.name.charAt(0).toUpperCase()}
                    </Avatar>
                    <Box sx={{ flex: 1, minWidth: 0 }}>
                      <Stack direction="row" spacing={0.5} alignItems="center" sx={{ mb: 0.25, flexWrap: 'wrap' }}>
                        <Typography 
                          variant="body2" 
                          fontWeight={500}
                          sx={{ 
                            overflow: 'hidden',
                            textOverflow: 'ellipsis',
                            whiteSpace: 'nowrap',
                          }}
                        >
                          {patient.name}
                        </Typography>
                        <Chip
                          label={getStatusLabel(patient.status)}
                          size="small"
                          color={getStatusColor(patient.status)}
                          sx={{ height: 16, fontSize: '0.6rem' }}
                        />
                        {patient.hasUpcomingAppointment && (
                          <Chip label="Есть прием" size="small" color="info" sx={{ height: 16, fontSize: '0.6rem' }} />
                        )}
                        {patient.pendingDocumentsCount > 0 && (
                          <Chip
                            label={`${patient.pendingDocumentsCount} незавершенных`}
                            size="small"
                            color="warning"
                            sx={{ height: 16, fontSize: '0.6rem' }}
                          />
                        )}
                      </Stack>
                      <Typography variant="caption" color="text.secondary" sx={{ fontSize: '0.7rem', display: 'block' }}>
                        Последний прием:{' '}
                        {patient.lastAppointmentDate
                          ? format(new Date(patient.lastAppointmentDate), 'dd.MM.yyyy HH:mm', { locale: ru })
                          : 'Нет данных'}
                      </Typography>
                      <Stack direction="row" spacing={0.5} sx={{ mt: 0.5 }}>
                        <Button
                          size="small"
                          startIcon={<VisibilityIcon sx={{ fontSize: 14 }} />}
                          variant="outlined"
                          onClick={(e) => {
                            e.stopPropagation()
                            handleOpenPatient(patient.id)
                          }}
                          sx={{ 
                            fontSize: '0.7rem',
                            px: 1,
                            py: 0.25,
                            minWidth: 'auto',
                            '& .MuiButton-startIcon': {
                              margin: 0,
                              marginRight: 0.5,
                            },
                          }}
                        >
                          Открыть
                        </Button>
                        <Button
                          size="small"
                          startIcon={<DescriptionIcon sx={{ fontSize: 14 }} />}
                          variant="outlined"
                          color="secondary"
                          onClick={(e) => {
                            e.stopPropagation()
                            handleCreateDocument(patient.id, patient.name)
                          }}
                          sx={{ 
                            fontSize: '0.7rem',
                            px: 1,
                            py: 0.25,
                            minWidth: 'auto',
                            '& .MuiButton-startIcon': {
                              margin: 0,
                              marginRight: 0.5,
                            },
                          }}
                        >
                          Документ
                        </Button>
                      </Stack>
                    </Box>
                  </ListItemButton>
                </ListItem>
              ))}
            </List>
          )}
        </Box>
      </Collapse>
    </Paper>
  )
}

