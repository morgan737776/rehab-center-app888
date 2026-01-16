import React from 'react'
import {
  Paper,
  Typography,
  Box,
  Stack,
  LinearProgress,
  Chip,
  alpha,
  useTheme,
  CircularProgress,
  Alert,
} from '@mui/material'
import { useQuery } from '@tanstack/react-query'
import TrendingUpIcon from '@mui/icons-material/TrendingUp'
import CheckCircleIcon from '@mui/icons-material/CheckCircle'
import DescriptionIcon from '@mui/icons-material/Description'
import { appointmentsService } from '@/services/appointments.service'
import { clinicalDocumentsService } from '@/services/clinical/clinicalDocuments.service'
import { useAuthStore } from '@/stores/authStore'
import { format } from 'date-fns'
import { ru } from 'date-fns/locale'

export const DoctorKPICard = () => {
  const theme = useTheme()
  const { user } = useAuthStore()
  const today = new Date()
  today.setHours(0, 0, 0, 0)
  const tomorrow = new Date(today)
  tomorrow.setDate(tomorrow.getDate() + 1)

  // Проверяем, является ли пользователь администратором
  const isAdminUser = user?.roles?.some(role => 
    role.toLowerCase() === 'admin' || role.toLowerCase() === 'administrator'
  ) || false

  // Получаем приемы на сегодня
  const { data: appointments = [], isLoading: appointmentsLoading } = useQuery({
    queryKey: ['my-appointments-today', user?.staffId, isAdminUser],
    queryFn: async () => {
      const allAppointments = await appointmentsService.getAll(today, tomorrow)
      console.log('DoctorKPICard - user?.staffId:', user?.staffId, typeof user?.staffId)
      console.log('DoctorKPICard - isAdminUser:', isAdminUser)
      console.log('DoctorKPICard - allAppointments:', allAppointments.length)
      
      // Если администратор - показываем все приемы, иначе фильтруем по staffId
      if (isAdminUser) {
        console.log('DoctorKPICard - showing all appointments for admin')
        return allAppointments
      }
      
      const filtered = allAppointments.filter((apt: any) => String(apt.staffId) === String(user?.staffId))
      console.log('DoctorKPICard - filtered:', filtered.length)
      return filtered
    },
    enabled: isAdminUser || !!user?.staffId,
  })

  // Получаем документы врача
  const { data: documents = [], isLoading: documentsLoading } = useQuery({
    queryKey: ['my-documents-stats', user?.staffId, isAdminUser],
    queryFn: async () => {
      // Если администратор - получаем все документы, иначе фильтруем по staffId
      if (isAdminUser) {
        return await clinicalDocumentsService.getAll({})
      }
      return await clinicalDocumentsService.getAll({
        staffId: user?.staffId,
      })
    },
    enabled: isAdminUser || !!user?.staffId,
  })

  const isLoading = appointmentsLoading || documentsLoading

  // Статистика приемов
  const completedAppointments = appointments.filter(
    (apt: any) => apt.status?.toLowerCase() === 'completed'
  ).length
  const totalAppointments = appointments.length
  const appointmentsProgress = totalAppointments > 0 ? (completedAppointments / totalAppointments) * 100 : 0

  // Статистика документов
  const signedDocuments = documents.filter((doc: any) => doc.isSigned).length
  const totalDocuments = documents.length
  const documentsProgress = totalDocuments > 0 ? (signedDocuments / totalDocuments) * 100 : 0

  // Общий прогресс (среднее арифметическое)
  const overallProgress = totalAppointments + totalDocuments > 0
    ? ((completedAppointments + signedDocuments) / (totalAppointments + totalDocuments)) * 100
    : 0

  const isPerfect = overallProgress === 100 && totalAppointments + totalDocuments > 0

  if (isLoading) {
    return (
      <Paper
        elevation={2}
        sx={{
          p: 2.5,
          borderRadius: 2,
          height: '100%',
          background: `linear-gradient(135deg, ${alpha(theme.palette.primary.main, 0.05)} 0%, ${alpha(
            theme.palette.background.paper,
            1
          )} 100%)`,
        }}
      >
        <Box sx={{ display: 'flex', justifyContent: 'center', py: 4 }}>
          <CircularProgress />
        </Box>
      </Paper>
    )
  }

  // Если администратор и нет данных, показываем информационное сообщение
  if (isAdminUser && totalAppointments === 0 && totalDocuments === 0) {
    return (
      <Paper
        elevation={2}
        sx={{
          p: 2.5,
          borderRadius: 2,
          height: '100%',
          background: `linear-gradient(135deg, ${alpha(theme.palette.primary.main, 0.05)} 0%, ${alpha(
            theme.palette.background.paper,
            1
          )} 100%)`,
        }}
      >
        <Stack direction="row" alignItems="center" spacing={1} sx={{ mb: 2 }}>
          <TrendingUpIcon color="primary" />
          <Typography variant="h6" fontWeight={700}>
            Моя статистика
          </Typography>
        </Stack>
        <Alert severity="info" sx={{ mt: 2 }}>
          Как администратор, вы видите общую статистику системы. В данный момент нет активных приемов или документов.
        </Alert>
      </Paper>
    )
  }

  return (
    <Paper
      elevation={2}
      sx={{
        p: 2.5,
        borderRadius: 2,
        background: `linear-gradient(135deg, ${alpha(theme.palette.primary.main, 0.05)} 0%, ${alpha(
          theme.palette.background.paper,
          1
        )} 100%)`,
      }}
    >
      <Stack direction="row" alignItems="center" spacing={1} sx={{ mb: 2 }}>
        <TrendingUpIcon color="primary" />
        <Typography variant="h6" fontWeight={700}>
          Моя статистика
        </Typography>
      </Stack>

      {/* Общий прогресс */}
      <Box sx={{ mb: 2 }}>
        <Stack direction="row" justifyContent="space-between" alignItems="center" sx={{ mb: 1 }}>
          <Typography variant="body2" color="text.secondary">
            Общий прогресс
          </Typography>
          <Typography variant="h6" fontWeight={600} color="primary">
            {overallProgress.toFixed(0)}%
          </Typography>
        </Stack>
        <LinearProgress
          variant="determinate"
          value={overallProgress}
          sx={{
            height: 10,
            borderRadius: 5,
            backgroundColor: alpha(theme.palette.primary.main, 0.1),
            '& .MuiLinearProgress-bar': {
              borderRadius: 5,
            },
          }}
        />
        {isPerfect && (
          <Alert severity="success" icon={<CheckCircleIcon />} sx={{ mt: 2 }}>
            <Typography variant="body2" fontWeight={600}>
              Вы молодец! 🎉 Все задачи выполнены на 100%!
            </Typography>
          </Alert>
        )}
      </Box>

      {/* Статистика приемов */}
      <Box sx={{ mb: 2 }}>
        <Stack direction="row" justifyContent="space-between" alignItems="center" sx={{ mb: 1 }}>
          <Stack direction="row" spacing={1} alignItems="center">
            <CheckCircleIcon sx={{ fontSize: 18, color: 'text.secondary' }} />
            <Typography variant="body2" color="text.secondary">
              Приемы сегодня
            </Typography>
          </Stack>
          <Chip
            label={`${completedAppointments} / ${totalAppointments}`}
            size="small"
            color={appointmentsProgress === 100 ? 'success' : 'primary'}
          />
        </Stack>
        <LinearProgress
          variant="determinate"
          value={appointmentsProgress}
          color={appointmentsProgress === 100 ? 'success' : 'primary'}
          sx={{
            height: 8,
            borderRadius: 4,
            backgroundColor: alpha(theme.palette.primary.main, 0.1),
            '& .MuiLinearProgress-bar': {
              borderRadius: 4,
            },
          }}
        />
      </Box>

      {/* Статистика документов */}
      <Box>
        <Stack direction="row" justifyContent="space-between" alignItems="center" sx={{ mb: 1 }}>
          <Stack direction="row" spacing={1} alignItems="center">
            <DescriptionIcon sx={{ fontSize: 18, color: 'text.secondary' }} />
            <Typography variant="body2" color="text.secondary">
              Подписано документов
            </Typography>
          </Stack>
          <Chip
            label={`${signedDocuments} / ${totalDocuments}`}
            size="small"
            color={documentsProgress === 100 ? 'success' : 'warning'}
          />
        </Stack>
        <LinearProgress
          variant="determinate"
          value={documentsProgress}
          color={documentsProgress === 100 ? 'success' : 'warning'}
          sx={{
            height: 8,
            borderRadius: 4,
            backgroundColor: alpha(theme.palette.warning.main, 0.1),
            '& .MuiLinearProgress-bar': {
              borderRadius: 4,
            },
          }}
        />
      </Box>
    </Paper>
  )
}

