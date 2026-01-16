import {
  Dialog,
  DialogTitle,
  DialogContent,
  DialogActions,
  Button,
  List,
  ListItem,
  ListItemText,
  ListItemButton,
  Chip,
  Box,
  Typography,
  CircularProgress,
  Alert,
} from '@mui/material'
import { format } from 'date-fns'
import { ru } from 'date-fns/locale'
import { SuggestedSlot } from '@/services/appointments.service'
import AccessTimeIcon from '@mui/icons-material/AccessTime'
import CheckCircleIcon from '@mui/icons-material/CheckCircle'

interface SuggestedSlotsDialogProps {
  open: boolean
  onClose: () => void
  slots: SuggestedSlot[]
  loading?: boolean
  onSelectSlot: (slot: SuggestedSlot) => void
  staffName?: string
}

export const SuggestedSlotsDialog = ({
  open,
  onClose,
  slots,
  loading = false,
  onSelectSlot,
  staffName,
}: SuggestedSlotsDialogProps) => {
  const getPriorityColor = (priority: string) => {
    switch (priority) {
      case 'high':
        return 'success'
      case 'medium':
        return 'warning'
      case 'low':
        return 'default'
      default:
        return 'default'
    }
  }

  const getPriorityLabel = (priority: string) => {
    switch (priority) {
      case 'high':
        return 'Высокий'
      case 'medium':
        return 'Средний'
      case 'low':
        return 'Низкий'
      default:
        return ''
    }
  }

  return (
    <Dialog open={open} onClose={onClose} maxWidth="sm" fullWidth>
      <DialogTitle>
        <Box sx={{ display: 'flex', alignItems: 'center', gap: 1 }}>
          <AccessTimeIcon />
          <Typography variant="h6">Предложенные слоты времени</Typography>
        </Box>
        {staffName && (
          <Typography variant="body2" color="text.secondary" sx={{ mt: 1 }}>
            Специалист: {staffName}
          </Typography>
        )}
      </DialogTitle>
      <DialogContent>
        {loading ? (
          <Box sx={{ display: 'flex', justifyContent: 'center', p: 3 }}>
            <CircularProgress />
          </Box>
        ) : slots.length === 0 ? (
          <Alert severity="info">Нет доступных слотов в ближайшие дни</Alert>
        ) : (
          <List>
            {slots.map((slot, index) => (
              <ListItem key={index} disablePadding>
                <ListItemButton onClick={() => onSelectSlot(slot)}>
                  <ListItemText
                    primary={
                      <Box component="span" sx={{ display: 'flex', alignItems: 'center', gap: 1, mb: 0.5 }}>
                        <Typography component="span" variant="body1" fontWeight="medium">
                          {format(new Date(slot.dateTime), 'dd MMMM yyyy, HH:mm', { locale: ru })}
                        </Typography>
                        <Chip
                          label={getPriorityLabel(slot.priority)}
                          color={getPriorityColor(slot.priority)}
                          size="small"
                        />
                      </Box>
                    }
                    secondary={
                      <Box component="span" sx={{ display: 'flex', alignItems: 'center', gap: 0.5, mt: 0.5 }}>
                        <CheckCircleIcon sx={{ fontSize: 14, color: 'text.secondary' }} />
                        <Typography component="span" variant="body2" color="text.secondary">
                          {slot.reason}
                        </Typography>
                      </Box>
                    }
                  />
                </ListItemButton>
              </ListItem>
            ))}
          </List>
        )}
      </DialogContent>
      <DialogActions>
        <Button onClick={onClose}>Отмена</Button>
      </DialogActions>
    </Dialog>
  )
}

