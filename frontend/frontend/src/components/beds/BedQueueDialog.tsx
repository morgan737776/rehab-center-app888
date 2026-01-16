import {
  Dialog,
  DialogTitle,
  DialogContent,
  DialogActions,
  Button,
  Table,
  TableBody,
  TableCell,
  TableContainer,
  TableHead,
  TableRow,
  Chip,
  IconButton,
  Tooltip,
  Alert,
  Box,
  Typography,
  Menu,
  MenuItem,
  Paper,
  Stack,
} from '@mui/material'
import { useState } from 'react'
import { useQuery, useQueryClient } from '@tanstack/react-query'
import { api } from '@/services/api'
import { bedsService } from '@/services/beds.service'
import PersonAddIcon from '@mui/icons-material/PersonAdd'
import DeleteIcon from '@mui/icons-material/Delete'
import ArrowUpwardIcon from '@mui/icons-material/ArrowUpward'
import ArrowDownwardIcon from '@mui/icons-material/ArrowDownward'
import MoreVertIcon from '@mui/icons-material/MoreVert'
import { format, parseISO, differenceInDays } from 'date-fns'
import { ru } from 'date-fns/locale'

interface BedQueueDialogProps {
  open: boolean
  onClose: () => void
  onSuccess: () => void
}

interface QueueItem {
  id: string
  patientId: string
  patientName: string
  priority: number
  requestedDate: string
  requestedWardId?: string
  requestedWardName?: string
  notes?: string
  createdDate: string
}

export const BedQueueDialog = ({ open, onClose, onSuccess }: BedQueueDialogProps) => {
  const queryClient = useQueryClient()
  const [menuAnchor, setMenuAnchor] = useState<null | HTMLElement>(null)
  const [selectedItem, setSelectedItem] = useState<QueueItem | null>(null)

  const { data: queue = [], isLoading, refetch } = useQuery({
    queryKey: ['bed-queue'],
    queryFn: async () => {
      const response = await bedsService.getQueue()
      return response
    },
    enabled: open,
    refetchInterval: 30000, // Обновление каждые 30 секунд
  })

  const { data: wards = [] } = useQuery({
    queryKey: ['beds-wards'],
    queryFn: () => bedsService.getWards(),
  })

  const handleOpenMenu = (event: React.MouseEvent<HTMLElement>, item: QueueItem) => {
    setMenuAnchor(event.currentTarget)
    setSelectedItem(item)
  }

  const handleCloseMenu = () => {
    setMenuAnchor(null)
    setSelectedItem(null)
  }

  const handleAssignBed = async (item: QueueItem) => {
    try {
      // Открываем диалог выбора койки
      const beds = await bedsService.getAll()
      const availableBeds = beds.filter(b => b.status === 'Available')
      
      if (availableBeds.length === 0) {
        alert('Нет доступных коек')
        return
      }

      const bedId = prompt(`Выберите койку для ${item.patientName}:\n${availableBeds.map(b => `${b.bedNumber} (${b.wardName})`).join('\n')}`)
      if (!bedId) return

      const selectedBed = availableBeds.find(b => b.id === bedId)
      if (!selectedBed) return

      await bedsService.assignBedFromQueue(item.id, {
        bedId: selectedBed.id,
        admissionDate: new Date().toISOString(),
      })
      
      queryClient.invalidateQueries({ queryKey: ['bed-queue'] })
      queryClient.invalidateQueries({ queryKey: ['beds-wards'] })
      onSuccess()
      handleCloseMenu()
    } catch (err: any) {
      console.error('Ошибка назначения койки:', err)
      alert(err.response?.data?.message || 'Ошибка назначения койки')
    }
  }

  const handleRemoveFromQueue = async (item: QueueItem) => {
    if (!confirm(`Удалить ${item.patientName} из очереди?`)) return
    
    try {
      await bedsService.removeFromQueue(item.id)
      queryClient.invalidateQueries({ queryKey: ['bed-queue'] })
      handleCloseMenu()
    } catch (err: any) {
      console.error('Ошибка удаления из очереди:', err)
      alert(err.response?.data?.message || 'Ошибка удаления из очереди')
    }
  }

  const handleChangePriority = async (item: QueueItem, direction: 'up' | 'down') => {
    const newPriority = direction === 'up' 
      ? Math.min(item.priority + 1, 10)
      : Math.max(item.priority - 1, 1)
    
    try {
      await bedsService.updateQueuePriority(item.id, newPriority)
      queryClient.invalidateQueries({ queryKey: ['bed-queue'] })
      handleCloseMenu()
    } catch (err: any) {
      console.error('Ошибка изменения приоритета:', err)
      alert(err.response?.data?.message || 'Ошибка изменения приоритета')
    }
  }

  const sortedQueue = [...queue].sort((a, b) => {
    // Сортировка по приоритету (выше число = выше приоритет)
    if (b.priority !== a.priority) {
      return b.priority - a.priority
    }
    // Затем по дате запроса
    return new Date(a.requestedDate).getTime() - new Date(b.requestedDate).getTime()
  })

  const getPriorityColor = (priority: number) => {
    if (priority >= 8) return 'error'
    if (priority >= 5) return 'warning'
    return 'info'
  }

  const getPriorityLabel = (priority: number) => {
    if (priority >= 8) return 'Критический'
    if (priority >= 5) return 'Высокий'
    if (priority >= 3) return 'Средний'
    return 'Низкий'
  }

  return (
    <Dialog open={open} onClose={onClose} maxWidth="lg" fullWidth>
      <DialogTitle>
        <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
          <Typography variant="h6">Очередь на койко-места</Typography>
          <Button
            variant="outlined"
            size="small"
            startIcon={<PersonAddIcon />}
            onClick={() => {
              // TODO: Открыть форму добавления в очередь (можно добавить отдельный диалог)
              const patientId = prompt('Введите ID пациента:')
              if (!patientId) return
              
              const priority = parseInt(prompt('Приоритет (1-10, по умолчанию 5):') || '5')
              
              bedsService.addToQueue({
                patientId,
                priority: Math.max(1, Math.min(10, priority)),
                requestedDate: new Date().toISOString(),
              }).then(() => {
                queryClient.invalidateQueries({ queryKey: ['bed-queue'] })
                alert('Пациент добавлен в очередь')
              }).catch((err: any) => {
                alert(err.response?.data?.message || 'Ошибка добавления в очередь')
              })
            }}
          >
            Добавить в очередь
          </Button>
        </Box>
      </DialogTitle>
      <DialogContent dividers>
        {isLoading ? (
          <Box sx={{ p: 3, textAlign: 'center' }}>
            <Typography>Загрузка...</Typography>
          </Box>
        ) : sortedQueue.length === 0 ? (
          <Alert severity="info">Очередь пуста</Alert>
        ) : (
          <TableContainer>
            <Table>
              <TableHead>
                <TableRow>
                  <TableCell width={50}>#</TableCell>
                  <TableCell>Пациент</TableCell>
                  <TableCell>Приоритет</TableCell>
                  <TableCell>Дата запроса</TableCell>
                  <TableCell>Дней в очереди</TableCell>
                  <TableCell>Желаемая палата</TableCell>
                  <TableCell>Примечания</TableCell>
                  <TableCell align="right">Действия</TableCell>
                </TableRow>
              </TableHead>
              <TableBody>
                {sortedQueue.map((item, index) => (
                  <TableRow key={item.id} hover>
                    <TableCell>
                      <Typography variant="h6" color="text.secondary">
                        {index + 1}
                      </Typography>
                    </TableCell>
                    <TableCell>
                      <Typography variant="body2" fontWeight="medium">
                        {item.patientName}
                      </Typography>
                    </TableCell>
                    <TableCell>
                      <Chip
                        label={`${getPriorityLabel(item.priority)} (${item.priority})`}
                        color={getPriorityColor(item.priority) as any}
                        size="small"
                      />
                    </TableCell>
                    <TableCell>
                      {format(parseISO(item.requestedDate), 'dd.MM.yyyy', { locale: ru })}
                    </TableCell>
                    <TableCell>
                      <Typography
                        variant="body2"
                        color={
                          differenceInDays(new Date(), parseISO(item.requestedDate)) > 7
                            ? 'error.main'
                            : differenceInDays(new Date(), parseISO(item.requestedDate)) > 3
                            ? 'warning.main'
                            : 'text.primary'
                        }
                      >
                        {differenceInDays(new Date(), parseISO(item.requestedDate))}
                      </Typography>
                    </TableCell>
                    <TableCell>
                      {item.requestedWardName || 'Любая'}
                    </TableCell>
                    <TableCell>
                      <Typography variant="body2" color="text.secondary" noWrap sx={{ maxWidth: 200 }}>
                        {item.notes || '-'}
                      </Typography>
                    </TableCell>
                    <TableCell align="right">
                      <Box sx={{ display: 'flex', gap: 0.5, justifyContent: 'flex-end' }}>
                        <Tooltip title="Назначить койку">
                          <IconButton
                            size="small"
                            color="primary"
                            onClick={() => handleAssignBed(item)}
                          >
                            <PersonAddIcon fontSize="small" />
                          </IconButton>
                        </Tooltip>
                        <IconButton size="small" onClick={(e) => handleOpenMenu(e, item)}>
                          <MoreVertIcon fontSize="small" />
                        </IconButton>
                      </Box>
                    </TableCell>
                  </TableRow>
                ))}
              </TableBody>
            </Table>
          </TableContainer>
        )}
      </DialogContent>
      <DialogActions>
        <Button onClick={onClose}>Закрыть</Button>
      </DialogActions>

      {/* Action menu */}
      <Menu anchorEl={menuAnchor} open={Boolean(menuAnchor)} onClose={handleCloseMenu}>
        <MenuItem onClick={() => selectedItem && handleChangePriority(selectedItem, 'up')}>
          <ArrowUpwardIcon sx={{ mr: 1 }} fontSize="small" />
          Повысить приоритет
        </MenuItem>
        <MenuItem onClick={() => selectedItem && handleChangePriority(selectedItem, 'down')}>
          <ArrowDownwardIcon sx={{ mr: 1 }} fontSize="small" />
          Понизить приоритет
        </MenuItem>
        <MenuItem onClick={() => selectedItem && handleRemoveFromQueue(selectedItem)} sx={{ color: 'error.main' }}>
          <DeleteIcon sx={{ mr: 1 }} fontSize="small" />
          Удалить из очереди
        </MenuItem>
      </Menu>
    </Dialog>
  )
}


