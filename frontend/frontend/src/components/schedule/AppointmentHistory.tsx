import {
  Box,
  Typography,
  List,
  ListItem,
  ListItemText,
  ListItemIcon,
  Chip,
  Divider,
  Paper,
  CircularProgress,
  Alert,
} from '@mui/material'
import { useQuery } from '@tanstack/react-query'
import { appointmentsService } from '@/services/appointments.service'
import HistoryIcon from '@mui/icons-material/History'
import EditIcon from '@mui/icons-material/Edit'
import AddIcon from '@mui/icons-material/Add'
import DeleteIcon from '@mui/icons-material/Delete'
import { format } from 'date-fns'
import { ru } from 'date-fns/locale'

interface AppointmentHistoryProps {
  appointmentId: string
}

interface HistoryEntry {
  id: string
  userId: string
  userName?: string
  action: string
  timestamp: string
  changesJson?: string
}

export const AppointmentHistory = ({ appointmentId }: AppointmentHistoryProps) => {
  const { data: history = [], isLoading, error } = useQuery({
    queryKey: ['appointment-history', appointmentId],
    queryFn: () => appointmentsService.getHistory(appointmentId),
  })

  const getActionIcon = (action: string) => {
    if (action.includes('Create')) return <AddIcon />
    if (action.includes('Update')) return <EditIcon />
    if (action.includes('Delete')) return <DeleteIcon />
    return <HistoryIcon />
  }

  const getActionLabel = (action: string) => {
    if (action.includes('Create')) return 'Создано'
    if (action.includes('Update')) return 'Изменено'
    if (action.includes('Delete')) return 'Удалено'
    return action
  }

  const getActionColor = (action: string) => {
    if (action.includes('Create')) return 'success'
    if (action.includes('Update')) return 'info'
    if (action.includes('Delete')) return 'error'
    return 'default'
  }

  const parseChanges = (changesJson?: string) => {
    if (!changesJson) return null
    try {
      return JSON.parse(changesJson)
    } catch {
      return null
    }
  }

  if (isLoading) {
    return (
      <Box sx={{ display: 'flex', justifyContent: 'center', p: 3 }}>
        <CircularProgress size={24} />
      </Box>
    )
  }

  if (error) {
    return (
      <Alert severity="error">
        Ошибка загрузки истории: {error instanceof Error ? error.message : 'Неизвестная ошибка'}
      </Alert>
    )
  }

  if (history.length === 0) {
    return (
      <Alert severity="info">История изменений отсутствует</Alert>
    )
  }

  return (
    <Paper sx={{ p: 2 }}>
      <Typography variant="subtitle1" fontWeight="bold" gutterBottom>
        История изменений
      </Typography>
      <List dense>
        {history.map((entry: HistoryEntry, index: number) => {
          const changes = parseChanges(entry.changesJson)
          return (
            <Box key={entry.id}>
              <ListItem>
                <ListItemIcon>
                  {getActionIcon(entry.action)}
                </ListItemIcon>
                <ListItemText
                  primary={
                    <Box component="span" sx={{ display: 'flex', alignItems: 'center', gap: 1, flexWrap: 'wrap' }}>
                      <Chip
                        label={getActionLabel(entry.action)}
                        color={getActionColor(entry.action) as any}
                        size="small"
                      />
                      <Typography component="span" variant="body2" color="text.secondary">
                        {entry.userName || entry.userId}
                      </Typography>
                      <Typography component="span" variant="caption" color="text.secondary">
                        {format(new Date(entry.timestamp), 'dd MMM yyyy, HH:mm', { locale: ru })}
                      </Typography>
                    </Box>
                  }
                  secondary={
                    changes && Object.keys(changes).length > 0 && (
                      <Box sx={{ mt: 1 }}>
                        {Object.entries(changes).map(([key, value]) => (
                          <Typography key={key} variant="caption" display="block" color="text.secondary">
                            <strong>{key}:</strong> {String(value)}
                          </Typography>
                        ))}
                      </Box>
                    )
                  }
                />
              </ListItem>
              {index < history.length - 1 && <Divider />}
            </Box>
          )
        })}
      </List>
    </Paper>
  )
}

