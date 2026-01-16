import React from 'react'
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
  Avatar,
  IconButton,
  Tooltip,
} from '@mui/material'
import { useQuery } from '@tanstack/react-query'
import { useNavigate } from 'react-router-dom'
import PersonIcon from '@mui/icons-material/Person'
import MessageIcon from '@mui/icons-material/Message'
import TransferIcon from '@mui/icons-material/TransferWithinAStation'
import HelpOutlineIcon from '@mui/icons-material/HelpOutline'
import CircleIcon from '@mui/icons-material/Circle'
import { staffService } from '@/services/staff.service'
import { useAuthStore } from '@/stores/authStore'

interface TeamMember {
  id: string
  fullName: string
  position: string
  status: 'online' | 'offline' | 'busy'
  isOnAppointment?: boolean
}

export const TeamWidget = () => {
  const navigate = useNavigate()
  const theme = useTheme()
  const { user } = useAuthStore()

  // Проверяем, является ли пользователь администратором
  const isAdminUser = user?.roles?.some(role => 
    role.toLowerCase() === 'admin' || role.toLowerCase() === 'administrator'
  ) || false

  const { data: teamMembers = [], isLoading } = useQuery<TeamMember[]>({
    queryKey: ['team-members', user?.id, isAdminUser],
    queryFn: async () => {
      // Получаем всех сотрудников (в реальности нужно фильтровать по отделению)
      const allStaff = await staffService.getAll(undefined, true, false)
      
      // Исключаем текущего пользователя и фильтруем только врачей
      return allStaff
        .filter((s: any) => s.id !== user?.id && (s.position?.toLowerCase().includes('врач') || s.position?.toLowerCase().includes('doctor')))
        .slice(0, 10)
        .map((s: any) => ({
          id: s.id,
          fullName: s.fullName || `${s.firstName} ${s.lastName}`,
          position: s.position || 'Врач',
          status: Math.random() > 0.5 ? 'online' : Math.random() > 0.7 ? 'busy' : 'offline', // Mock статус
          isOnAppointment: Math.random() > 0.6, // Mock
        }))
    },
    enabled: isAdminUser || !!user?.id, // Для TeamWidget используем user?.id, так как он не привязан к staffId
  })

  const getStatusColor = (status: TeamMember['status']) => {
    switch (status) {
      case 'online':
        return 'success'
      case 'busy':
        return 'warning'
      case 'offline':
        return 'default'
      default:
        return 'default'
    }
  }

  const getStatusLabel = (status: TeamMember['status'], isOnAppointment?: boolean) => {
    if (isOnAppointment) return 'На приеме'
    switch (status) {
      case 'online':
        return 'Онлайн'
      case 'busy':
        return 'Занят'
      case 'offline':
        return 'Офлайн'
      default:
        return status
    }
  }

  const handleSendMessage = (memberId: string) => {
    navigate(`/messages?userId=${memberId}`)
  }

  const handleTransferPatient = (memberId: string) => {
    // TODO: Открыть диалог передачи пациента
    navigate('/schedule')
  }

  const handleRequestConsultation = (memberId: string) => {
    // TODO: Открыть диалог запроса консультации
    navigate(`/messages?userId=${memberId}&type=consultation`)
  }

  return (
    <Paper
      elevation={2}
      sx={{
        p: 2.5,
        height: '100%',
        borderRadius: 2,
        background: `linear-gradient(135deg, ${alpha(theme.palette.info.main, 0.05)} 0%, ${alpha(
          theme.palette.background.paper,
          1
        )} 100%)`,
      }}
    >
      <Stack direction="row" alignItems="center" spacing={1} sx={{ mb: 2 }}>
        <PersonIcon color="info" />
        <Typography variant="h6" fontWeight={700}>
          Команда
        </Typography>
        <Chip label={teamMembers.length} size="small" color="info" sx={{ ml: 'auto' }} />
      </Stack>

      {isLoading ? (
        <Box sx={{ display: 'flex', justifyContent: 'center', py: 4 }}>
          <CircularProgress />
        </Box>
      ) : teamMembers.length === 0 ? (
        <Alert severity="info">Нет коллег в команде</Alert>
      ) : (
        <List sx={{ p: 0, maxHeight: 400, overflow: 'auto' }}>
          {teamMembers.map((member) => (
            <ListItem
              key={member.id}
              sx={{
                mb: 1,
                borderRadius: 2,
                border: `1px solid ${alpha(theme.palette.divider, 0.1)}`,
                '&:hover': {
                  borderColor: theme.palette.info.main,
                  backgroundColor: alpha(theme.palette.info.main, 0.05),
                },
              }}
            >
              <Avatar sx={{ mr: 2, bgcolor: theme.palette.info.main }}>
                {member.fullName.charAt(0).toUpperCase()}
              </Avatar>
              <Box sx={{ flex: 1 }}>
                <Stack direction="row" spacing={1} alignItems="center" sx={{ mb: 0.5 }}>
                  <Typography variant="body1" fontWeight={500}>
                    {member.fullName}
                  </Typography>
                  <Chip
                    icon={<CircleIcon sx={{ fontSize: 8 }} />}
                    label={getStatusLabel(member.status, member.isOnAppointment)}
                    size="small"
                    color={getStatusColor(member.status)}
                    sx={{ height: 18, fontSize: '0.65rem' }}
                  />
                </Stack>
                <Typography variant="caption" color="text.secondary">
                  {member.position}
                </Typography>
              </Box>
              <Stack direction="row" spacing={0.5}>
                <Tooltip title="Отправить сообщение">
                  <IconButton
                    size="small"
                    color="primary"
                    onClick={() => handleSendMessage(member.id)}
                  >
                    <MessageIcon fontSize="small" />
                  </IconButton>
                </Tooltip>
                <Tooltip title="Запросить консультацию">
                  <IconButton
                    size="small"
                    color="secondary"
                    onClick={() => handleRequestConsultation(member.id)}
                  >
                    <HelpOutlineIcon fontSize="small" />
                  </IconButton>
                </Tooltip>
              </Stack>
            </ListItem>
          ))}
        </List>
      )}
    </Paper>
  )
}

