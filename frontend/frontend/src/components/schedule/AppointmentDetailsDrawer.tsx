import {
  Drawer,
  Box,
  Typography,
  IconButton,
  Divider,
  Chip,
  List,
  ListItem,
  ListItemText,
  ListItemIcon,
  Button,
  Paper,
  Stack,
  Avatar,
  Alert,
} from '@mui/material'
import { AppointmentDto } from '@/services/appointments.service'
import CloseIcon from '@mui/icons-material/Close'
import EditIcon from '@mui/icons-material/Edit'
import DeleteIcon from '@mui/icons-material/Delete'
import AccessTimeIcon from '@mui/icons-material/AccessTime'
import PersonIcon from '@mui/icons-material/Person'
import LocalHospitalIcon from '@mui/icons-material/LocalHospital'
import MedicalServicesIcon from '@mui/icons-material/MedicalServices'
import DirectionsCarFilledIcon from '@mui/icons-material/DirectionsCarFilled'
import CheckCircleIcon from '@mui/icons-material/CheckCircle'
import CancelIcon from '@mui/icons-material/Cancel'
import WarningAmberIcon from '@mui/icons-material/WarningAmber'
import { format } from 'date-fns'
import { ru } from 'date-fns/locale'
import { AppointmentHistory } from './AppointmentHistory'

interface AppointmentDetailsDrawerProps {
  open: boolean
  appointment: AppointmentDto | null
  onClose: () => void
  onEdit?: (appointment: AppointmentDto) => void
  onDelete?: (appointment: AppointmentDto) => void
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
    case 'noshow':
      return 'default'
    default:
      return 'default'
  }
}

const getStatusIcon = (status: string) => {
  const s = status.toLowerCase()
  if (s === 'scheduled') return <AccessTimeIcon />
  if (s === 'completed') return <CheckCircleIcon />
  if (s === 'cancelled') return <CancelIcon />
  if (s === 'inprogress') return <AccessTimeIcon />
  if (s === 'noshow') return <WarningAmberIcon />
  return null
}

const getFormTypeIcon = (formType: number) => {
  if (formType === 0) return <MedicalServicesIcon />
  if (formType === 1) return <LocalHospitalIcon />
  return <DirectionsCarFilledIcon />
}

const getFormTypeLabel = (formType: number) => {
  switch (formType) {
    case 0:
      return 'Нестационарная'
    case 1:
      return 'Стационарная'
    case 2:
      return 'Мобильная'
    default:
      return 'Неизвестно'
  }
}

export const AppointmentDetailsDrawer = ({
  open,
  appointment,
  onClose,
  onEdit,
  onDelete,
}: AppointmentDetailsDrawerProps) => {
  if (!appointment) return null

  const statusColor = getStatusColor(appointment.status)
  const startDate = new Date(appointment.scheduledDateTime)
  const endDate = new Date(appointment.endTime)

  return (
    <Drawer
      anchor="right"
      open={open}
      onClose={onClose}
      PaperProps={{
        sx: {
          width: { xs: '100%', sm: 400, md: 450 },
          transition: 'transform 0.3s ease-in-out',
        },
      }}
    >
      <Box sx={{ height: '100%', display: 'flex', flexDirection: 'column' }}>
        {/* Заголовок */}
        <Box
          sx={{
            p: 2,
            borderBottom: 1,
            borderColor: 'divider',
            display: 'flex',
            alignItems: 'center',
            justifyContent: 'space-between',
            bgcolor: 'background.paper',
          }}
        >
          <Typography variant="h6" noWrap sx={{ flex: 1, mr: 1 }}>
            Детали назначения
          </Typography>
          <IconButton onClick={onClose} size="small">
            <CloseIcon />
          </IconButton>
        </Box>

        {/* Содержимое */}
        <Box sx={{ flex: 1, overflow: 'auto', p: 2 }}>
          {/* Статус */}
          <Paper sx={{ p: 2, mb: 2, bgcolor: `${statusColor}.light` }}>
            <Stack direction="row" spacing={1} alignItems="center" sx={{ mb: 1 }}>
              {getStatusIcon(appointment.status)}
              <Chip
                label={appointment.status}
                color={statusColor as any}
                size="small"
                sx={{ fontWeight: 'bold' }}
              />
            </Stack>
            <Typography variant="body2" color="text.secondary">
              {format(startDate, 'dd MMMM yyyy, EEEE', { locale: ru })}
            </Typography>
          </Paper>

          {/* Время */}
          <Paper sx={{ p: 2, mb: 2 }}>
            <Stack direction="row" spacing={1} alignItems="center" sx={{ mb: 1 }}>
              <AccessTimeIcon color="primary" />
              <Typography variant="subtitle2" fontWeight="bold">
                Время
              </Typography>
            </Stack>
            <Typography variant="body1">
              {format(startDate, 'HH:mm')} - {format(endDate, 'HH:mm')}
            </Typography>
            <Typography variant="caption" color="text.secondary">
              Длительность: {appointment.durationMinutes} минут
            </Typography>
          </Paper>

          {/* Пациент */}
          <Paper sx={{ p: 2, mb: 2 }}>
            <Stack direction="row" spacing={1} alignItems="center" sx={{ mb: 1 }}>
              <PersonIcon color="primary" />
              <Typography variant="subtitle2" fontWeight="bold">
                Пациент
              </Typography>
            </Stack>
            <Stack direction="row" spacing={1} alignItems="center">
              <Avatar sx={{ width: 32, height: 32, bgcolor: 'primary.main' }}>
                {appointment.patientName.charAt(0).toUpperCase()}
              </Avatar>
              <Typography variant="body1">{appointment.patientName}</Typography>
            </Stack>
          </Paper>

          {/* Специалист */}
          <Paper sx={{ p: 2, mb: 2 }}>
            <Stack direction="row" spacing={1} alignItems="center" sx={{ mb: 1 }}>
              <PersonIcon color="primary" />
              <Typography variant="subtitle2" fontWeight="bold">
                Специалист
              </Typography>
            </Stack>
            <Stack direction="row" spacing={1} alignItems="center">
              <Avatar sx={{ width: 32, height: 32, bgcolor: 'secondary.main' }}>
                {appointment.staffName.charAt(0).toUpperCase()}
              </Avatar>
              <Typography variant="body1">{appointment.staffName}</Typography>
            </Stack>
          </Paper>

          {/* Услуга */}
          <Paper sx={{ p: 2, mb: 2 }}>
            <Stack direction="row" spacing={1} alignItems="center" sx={{ mb: 1 }}>
              <MedicalServicesIcon color="primary" />
              <Typography variant="subtitle2" fontWeight="bold">
                Услуга
              </Typography>
            </Stack>
            <Typography variant="body1">{appointment.serviceName}</Typography>
          </Paper>

          {/* Форма реабилитации */}
          <Paper sx={{ p: 2, mb: 2 }}>
            <Stack direction="row" spacing={1} alignItems="center" sx={{ mb: 1 }}>
              {getFormTypeIcon(appointment.formType)}
              <Typography variant="subtitle2" fontWeight="bold">
                Форма реабилитации
              </Typography>
            </Stack>
            <Chip label={getFormTypeLabel(appointment.formType)} size="small" />
          </Paper>

          {/* Ресурс */}
          {appointment.resourceName && (
            <Paper sx={{ p: 2, mb: 2 }}>
              <Stack direction="row" spacing={1} alignItems="center" sx={{ mb: 1 }}>
                <LocalHospitalIcon color="primary" />
                <Typography variant="subtitle2" fontWeight="bold">
                  Ресурс
                </Typography>
              </Stack>
              <Typography variant="body1">{appointment.resourceName}</Typography>
            </Paper>
          )}

          {/* Примечания */}
          {appointment.notes && (
            <Paper sx={{ p: 2, mb: 2 }}>
              <Typography variant="subtitle2" fontWeight="bold" gutterBottom>
                Примечания
              </Typography>
              <Typography variant="body2" color="text.secondary">
                {appointment.notes}
              </Typography>
            </Paper>
          )}

          {/* История изменений */}
          <Box sx={{ mt: 2 }}>
            <AppointmentHistory appointmentId={appointment.id} />
          </Box>

          {/* Действия */}
          <Stack direction="row" spacing={1} sx={{ mt: 2 }}>
            {onEdit && (
              <Button
                variant="outlined"
                startIcon={<EditIcon />}
                onClick={() => {
                  onEdit(appointment)
                  onClose()
                }}
                fullWidth
              >
                Редактировать
              </Button>
            )}
            {onDelete && (
              <Button
                variant="outlined"
                color="error"
                startIcon={<DeleteIcon />}
                onClick={() => {
                  if (window.confirm('Удалить это назначение?')) {
                    onDelete(appointment)
                    onClose()
                  }
                }}
                fullWidth
              >
                Удалить
              </Button>
            )}
          </Stack>
        </Box>
      </Box>
    </Drawer>
  )
}

