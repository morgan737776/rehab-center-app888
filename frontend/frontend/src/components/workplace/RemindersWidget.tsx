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
  Button,
  IconButton,
  Dialog,
  DialogTitle,
  DialogContent,
  DialogActions,
  TextField,
  MenuItem,
  Checkbox,
  Tooltip,
  Collapse,
} from '@mui/material'
import ExpandMoreIcon from '@mui/icons-material/ExpandMore'
import ExpandLessIcon from '@mui/icons-material/ExpandLess'
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query'
import { format, isBefore, addMinutes } from 'date-fns'
import { ru } from 'date-fns/locale'
import NotificationsIcon from '@mui/icons-material/Notifications'
import AddIcon from '@mui/icons-material/Add'
import DeleteIcon from '@mui/icons-material/Delete'
import CheckCircleIcon from '@mui/icons-material/CheckCircle'
import ScheduleIcon from '@mui/icons-material/Schedule'
import { useAuthStore } from '@/stores/authStore'
import { api } from '@/services/api'
import { toast } from '@/utils/toast'

interface Reminder {
  id: string
  text: string
  dueDate: string
  priority: 'low' | 'medium' | 'high'
  status: 'active' | 'completed' | 'postponed'
  patientId?: string
  patientName?: string
  documentId?: string
  createdAt: string
}

// Mock API для напоминаний (в реальности будет отдельный endpoint)
const remindersService = {
  async getAll(userId: string): Promise<Reminder[]> {
    // В реальности: const response = await api.get(`/reminders?userId=${userId}`)
    // Пока используем localStorage для демонстрации
    const stored = localStorage.getItem(`reminders_${userId}`)
    if (stored) {
      return JSON.parse(stored)
    }
    return []
  },

  async create(userId: string, reminder: Omit<Reminder, 'id' | 'createdAt'>): Promise<Reminder> {
    const newReminder: Reminder = {
      ...reminder,
      id: `reminder_${Date.now()}_${Math.random().toString(36).substr(2, 9)}`,
      createdAt: new Date().toISOString(),
    }
    const existing = await this.getAll(userId)
    const updated = [...existing, newReminder]
    localStorage.setItem(`reminders_${userId}`, JSON.stringify(updated))
    return newReminder
  },

  async update(userId: string, id: string, updates: Partial<Reminder>): Promise<Reminder> {
    const existing = await this.getAll(userId)
    const updated = existing.map((r) => (r.id === id ? { ...r, ...updates } : r))
    localStorage.setItem(`reminders_${userId}`, JSON.stringify(updated))
    return updated.find((r) => r.id === id)!
  },

  async delete(userId: string, id: string): Promise<void> {
    const existing = await this.getAll(userId)
    const updated = existing.filter((r) => r.id !== id)
    localStorage.setItem(`reminders_${userId}`, JSON.stringify(updated))
  },
}

export const RemindersWidget = () => {
  const theme = useTheme()
  const { user } = useAuthStore()
  const queryClient = useQueryClient()
  const [createDialogOpen, setCreateDialogOpen] = useState(false)
  const [newReminder, setNewReminder] = useState({
    text: '',
    dueDate: format(addMinutes(new Date(), 15), "yyyy-MM-dd'T'HH:mm"),
    priority: 'medium' as Reminder['priority'],
  })
  const [expanded, setExpanded] = useState(false)

  // Проверяем, является ли пользователь администратором
  const isAdminUser = user?.roles?.some(role => 
    role.toLowerCase() === 'admin' || role.toLowerCase() === 'administrator'
  ) || false

  const { data: reminders = [], isLoading } = useQuery({
    queryKey: ['reminders', user?.id, isAdminUser],
    queryFn: () => remindersService.getAll(user?.id || ''),
    enabled: isAdminUser || !!user?.id, // Для RemindersWidget используем user?.id
    refetchInterval: 30000, // Обновляем каждые 30 секунд
  })

  const createMutation = useMutation({
    mutationFn: (reminder: Omit<Reminder, 'id' | 'createdAt'>) =>
      remindersService.create(user?.id || '', reminder),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['reminders', user?.id] })
      setCreateDialogOpen(false)
      setNewReminder({
        text: '',
        dueDate: format(addMinutes(new Date(), 15), "yyyy-MM-dd'T'HH:mm"),
        priority: 'medium',
      })
      toast.success('Напоминание создано')
    },
  })

  const updateMutation = useMutation({
    mutationFn: ({ id, updates }: { id: string; updates: Partial<Reminder> }) =>
      remindersService.update(user?.id || '', id, updates),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['reminders', user?.id] })
      toast.success('Напоминание обновлено')
    },
  })

  const deleteMutation = useMutation({
    mutationFn: (id: string) => remindersService.delete(user?.id || '', id),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['reminders', user?.id] })
      toast.success('Напоминание удалено')
    },
  })

  const activeReminders = reminders.filter((r) => r.status === 'active')
  const overdueReminders = activeReminders.filter((r) => isBefore(new Date(r.dueDate), new Date()))

  const getPriorityColor = (priority: Reminder['priority']) => {
    switch (priority) {
      case 'high':
        return 'error'
      case 'medium':
        return 'warning'
      case 'low':
        return 'info'
      default:
        return 'default'
    }
  }

  const getPriorityLabel = (priority: Reminder['priority']) => {
    switch (priority) {
      case 'high':
        return 'Высокий'
      case 'medium':
        return 'Средний'
      case 'low':
        return 'Низкий'
      default:
        return priority
    }
  }

  const handleCreate = () => {
    if (!newReminder.text.trim()) {
      toast.error('Введите текст напоминания')
      return
    }
    createMutation.mutate({
      ...newReminder,
      status: 'active',
    })
  }

  const handleToggleComplete = (reminder: Reminder) => {
    updateMutation.mutate({
      id: reminder.id,
      updates: {
        status: reminder.status === 'completed' ? 'active' : 'completed',
      },
    })
  }

  const handleDelete = (id: string) => {
    if (window.confirm('Удалить это напоминание?')) {
      deleteMutation.mutate(id)
    }
  }

  return (
    <>
      <Paper
        elevation={2}
        sx={{
          p: 1.5,
          borderRadius: 2,
          background: `linear-gradient(135deg, ${alpha(theme.palette.info.main, 0.05)} 0%, ${alpha(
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
          <NotificationsIcon color="info" sx={{ fontSize: 20 }} />
          <Typography variant="body2" fontWeight={600} sx={{ flex: 1 }}>
            Напоминания и задачи
          </Typography>
          <Chip
            label={activeReminders.length}
            size="small"
            color="info"
            sx={{ height: 20, fontSize: '0.7rem' }}
          />
          {overdueReminders.length > 0 && (
            <Chip
              label={`${overdueReminders.length} просрочено`}
              size="small"
              color="error"
              sx={{ height: 20, fontSize: '0.7rem' }}
            />
          )}
          <Tooltip title="Создать напоминание">
            <IconButton
              size="small"
              color="primary"
              onClick={(e) => {
                e.stopPropagation()
                setCreateDialogOpen(true)
              }}
              sx={{ p: 0.5 }}
            >
              <AddIcon sx={{ fontSize: 18 }} />
            </IconButton>
          </Tooltip>
          {activeReminders.length > 0 && (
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
        <Collapse in={expanded || activeReminders.length === 0}>
          <Box sx={{ mt: 1 }}>
          {isLoading ? (
            <Box sx={{ display: 'flex', justifyContent: 'center', py: 2 }}>
              <CircularProgress size={24} />
            </Box>
          ) : activeReminders.length === 0 ? (
            <Alert severity="info" sx={{ py: 0.5, fontSize: '0.75rem' }}>Нет активных напоминаний</Alert>
          ) : (
          <List sx={{ p: 0, maxHeight: 400, overflow: 'auto' }}>
            {activeReminders
              .sort((a, b) => {
                // Сначала просроченные, потом по приоритету, потом по дате
                const aOverdue = isBefore(new Date(a.dueDate), new Date())
                const bOverdue = isBefore(new Date(b.dueDate), new Date())
                if (aOverdue !== bOverdue) return aOverdue ? -1 : 1

                const priorityOrder = { high: 3, medium: 2, low: 1 }
                if (priorityOrder[a.priority] !== priorityOrder[b.priority]) {
                  return priorityOrder[b.priority] - priorityOrder[a.priority]
                }

                return new Date(a.dueDate).getTime() - new Date(b.dueDate).getTime()
              })
              .map((reminder) => {
                const isOverdue = isBefore(new Date(reminder.dueDate), new Date())
                const isSoon = !isOverdue && new Date(reminder.dueDate).getTime() - Date.now() < 15 * 60 * 1000 // 15 минут

                return (
                  <ListItem
                    key={reminder.id}
                    sx={{
                      mb: 1,
                      borderRadius: 2,
                      border: `1px solid ${alpha(theme.palette.divider, 0.1)}`,
                      backgroundColor: isOverdue
                        ? alpha(theme.palette.error.main, 0.1)
                        : isSoon
                          ? alpha(theme.palette.warning.main, 0.1)
                          : 'transparent',
                      '&:hover': {
                        borderColor: theme.palette.info.main,
                        backgroundColor: alpha(theme.palette.info.main, 0.05),
                      },
                    }}
                  >
                    <Checkbox
                      checked={reminder.status === 'completed'}
                      onChange={() => handleToggleComplete(reminder)}
                      size="small"
                    />
                    <Box sx={{ flex: 1 }}>
                      <Stack direction="row" spacing={1} alignItems="center" sx={{ mb: 0.5 }}>
                        <Chip
                          label={getPriorityLabel(reminder.priority)}
                          size="small"
                          color={getPriorityColor(reminder.priority)}
                          sx={{ height: 18, fontSize: '0.65rem' }}
                        />
                        {isOverdue && (
                          <Chip label="Просрочено" size="small" color="error" sx={{ height: 18, fontSize: '0.65rem' }} />
                        )}
                        {isSoon && !isOverdue && (
                          <Chip label="Скоро" size="small" color="warning" sx={{ height: 18, fontSize: '0.65rem' }} />
                        )}
                      </Stack>
                      <ListItemText
                        primary={
                          <Typography
                            variant="body1"
                            fontWeight={500}
                            sx={{
                              textDecoration: reminder.status === 'completed' ? 'line-through' : 'none',
                              opacity: reminder.status === 'completed' ? 0.6 : 1,
                            }}
                          >
                            {reminder.text}
                          </Typography>
                        }
                        secondary={
                          <Stack direction="row" spacing={1} alignItems="center" sx={{ mt: 0.5 }}>
                            <ScheduleIcon sx={{ fontSize: 14, color: 'text.secondary' }} />
                            <Typography variant="caption" color="text.secondary">
                              {format(new Date(reminder.dueDate), 'dd.MM.yyyy HH:mm', { locale: ru })}
                            </Typography>
                            {reminder.patientName && (
                              <>
                                <Typography variant="caption" color="text.secondary">
                                  •
                                </Typography>
                                <Typography variant="caption" color="text.secondary">
                                  {reminder.patientName}
                                </Typography>
                              </>
                            )}
                          </Stack>
                        }
                      />
                    </Box>
                    <IconButton
                      size="small"
                      color="error"
                      onClick={() => handleDelete(reminder.id)}
                    >
                      <DeleteIcon fontSize="small" />
                    </IconButton>
                  </ListItem>
                )
              })}
            </List>
          )}
          </Box>
        </Collapse>
      </Paper>

      {/* Диалог создания напоминания */}
      <Dialog open={createDialogOpen} onClose={() => setCreateDialogOpen(false)} maxWidth="sm" fullWidth>
        <DialogTitle>Создать напоминание</DialogTitle>
        <DialogContent>
          <Stack spacing={2} sx={{ mt: 1 }}>
            <TextField
              fullWidth
              label="Текст напоминания"
              multiline
              rows={3}
              value={newReminder.text}
              onChange={(e) => setNewReminder({ ...newReminder, text: e.target.value })}
              placeholder="Например: Проверить результаты анализов пациента Иванова"
            />
            <TextField
              fullWidth
              label="Дата и время"
              type="datetime-local"
              value={newReminder.dueDate}
              onChange={(e) => setNewReminder({ ...newReminder, dueDate: e.target.value })}
              InputLabelProps={{ shrink: true }}
            />
            <TextField
              fullWidth
              select
              label="Приоритет"
              value={newReminder.priority}
              onChange={(e) =>
                setNewReminder({ ...newReminder, priority: e.target.value as Reminder['priority'] })
              }
            >
              <MenuItem value="low">Низкий</MenuItem>
              <MenuItem value="medium">Средний</MenuItem>
              <MenuItem value="high">Высокий</MenuItem>
            </TextField>
          </Stack>
        </DialogContent>
        <DialogActions>
          <Button onClick={() => setCreateDialogOpen(false)}>Отмена</Button>
          <Button
            variant="contained"
            onClick={handleCreate}
            disabled={createMutation.isPending || !newReminder.text.trim()}
          >
            Создать
          </Button>
        </DialogActions>
      </Dialog>
    </>
  )
}

