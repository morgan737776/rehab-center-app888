import {
  Dialog,
  DialogTitle,
  DialogContent,
  DialogActions,
  Button,
  Box,
  Typography,
  Grid,
  Chip,
  Divider,
  Avatar,
  Stack,
  IconButton,
} from '@mui/material'
import { PatientDto } from '@/services/patients.service'
import EditIcon from '@mui/icons-material/Edit'
import CloseIcon from '@mui/icons-material/Close'
import PhoneIcon from '@mui/icons-material/Phone'
import EmailIcon from '@mui/icons-material/Email'
import HomeIcon from '@mui/icons-material/Home'
import MedicalServicesIcon from '@mui/icons-material/MedicalServices'
import AssignmentIcon from '@mui/icons-material/Assignment'
import { format, parseISO } from 'date-fns'
import { ru } from 'date-fns/locale'

interface PatientQuickViewProps {
  patient: PatientDto | null
  open: boolean
  onClose: () => void
  onViewFull: () => void
  onEdit: () => void
}

export const PatientQuickView = ({ patient, open, onClose, onViewFull, onEdit }: PatientQuickViewProps) => {
  if (!patient) return null

  return (
    <Dialog open={open} onClose={onClose} maxWidth="md" fullWidth>
      <DialogTitle>
        <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
          <Box sx={{ display: 'flex', alignItems: 'center', gap: 2 }}>
            <Avatar sx={{ width: 56, height: 56, bgcolor: 'primary.main' }}>
              {patient.firstName[0]}{patient.lastName[0]}
            </Avatar>
            <Box>
              <Typography variant="h6">{patient.fullName}</Typography>
              <Typography variant="caption" color="text.secondary">
                {format(parseISO(patient.dateOfBirth), 'dd MMMM yyyy', { locale: ru })} ({patient.age} лет)
              </Typography>
            </Box>
          </Box>
          <IconButton onClick={onClose} size="small">
            <CloseIcon />
          </IconButton>
        </Box>
      </DialogTitle>
      <DialogContent dividers>
        <Grid container spacing={2}>
          <Grid item xs={12} sm={6}>
            <Typography variant="caption" color="text.secondary" display="block" gutterBottom>
              Контактная информация
            </Typography>
            <Stack spacing={1}>
              {patient.phone && (
                <Box sx={{ display: 'flex', alignItems: 'center', gap: 1 }}>
                  <PhoneIcon fontSize="small" color="action" />
                  <Typography variant="body2">{patient.phone}</Typography>
                </Box>
              )}
              {patient.email && (
                <Box sx={{ display: 'flex', alignItems: 'center', gap: 1 }}>
                  <EmailIcon fontSize="small" color="action" />
                  <Typography variant="body2">{patient.email}</Typography>
                </Box>
              )}
              {patient.address && (
                <Box sx={{ display: 'flex', alignItems: 'center', gap: 1 }}>
                  <HomeIcon fontSize="small" color="action" />
                  <Typography variant="body2">{patient.address}</Typography>
                </Box>
              )}
            </Stack>
          </Grid>

          <Grid item xs={12} sm={6}>
            <Typography variant="caption" color="text.secondary" display="block" gutterBottom>
              Медицинские данные
            </Typography>
            <Stack spacing={1}>
              {patient.snils && (
                <Typography variant="body2">
                  <strong>СНИЛС:</strong> {patient.snils}
                </Typography>
              )}
              {patient.medicalPolicy && (
                <Typography variant="body2">
                  <strong>Полис:</strong> {patient.medicalPolicy}
                </Typography>
              )}
            </Stack>
          </Grid>

          <Grid item xs={12}>
            <Divider sx={{ my: 1 }} />
          </Grid>

          <Grid item xs={12} sm={6}>
            <Box sx={{ display: 'flex', alignItems: 'center', gap: 1, mb: 1 }}>
              <MedicalServicesIcon fontSize="small" color="primary" />
              <Typography variant="subtitle2">Диагнозы</Typography>
            </Box>
            <Chip
              label={`${patient.diagnosesCount} ${patient.diagnosesCount === 1 ? 'диагноз' : 'диагнозов'}`}
              color={patient.diagnosesCount > 0 ? 'primary' : 'default'}
              size="small"
            />
          </Grid>

          <Grid item xs={12} sm={6}>
            <Box sx={{ display: 'flex', alignItems: 'center', gap: 1, mb: 1 }}>
              <AssignmentIcon fontSize="small" color="success" />
              <Typography variant="subtitle2">Активные курсы</Typography>
            </Box>
            <Chip
              label={`${patient.activeCoursesCount} ${patient.activeCoursesCount === 1 ? 'курс' : 'курсов'}`}
              color={patient.activeCoursesCount > 0 ? 'success' : 'default'}
              size="small"
            />
          </Grid>

          <Grid item xs={12}>
            <Divider sx={{ my: 1 }} />
            <Typography variant="caption" color="text.secondary">
              Дата регистрации: {format(parseISO(patient.createdAt), 'dd MMMM yyyy', { locale: ru })}
            </Typography>
          </Grid>
        </Grid>
      </DialogContent>
      <DialogActions>
        <Button onClick={onClose}>Закрыть</Button>
        <Button onClick={onEdit} startIcon={<EditIcon />} variant="outlined">
          Редактировать
        </Button>
        <Button onClick={onViewFull} variant="contained">
          Открыть ЭМК
        </Button>
      </DialogActions>
    </Dialog>
  )
}


