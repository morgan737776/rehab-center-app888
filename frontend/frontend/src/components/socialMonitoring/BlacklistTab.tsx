import { useState } from 'react'
import {
  Box,
  Typography,
  Table,
  TableBody,
  TableCell,
  TableContainer,
  TableHead,
  TableRow,
  Paper,
  Button,
  Dialog,
  DialogTitle,
  DialogContent,
  DialogActions,
  TextField,
  IconButton,
  Alert,
  Chip,
} from '@mui/material'
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query'
import { LoadingSpinner } from '@/components/common/LoadingSpinner'
import {
  socialMonitoringService,
  Blacklist,
  AddToBlacklistDto,
} from '@/services/socialMonitoring.service'
import AddIcon from '@mui/icons-material/Add'
import DeleteIcon from '@mui/icons-material/Delete'
import BlockIcon from '@mui/icons-material/Block'
import { format } from 'date-fns'
import { ru } from 'date-fns/locale'

export const BlacklistTab = () => {
  const queryClient = useQueryClient()
  const [formOpen, setFormOpen] = useState(false)
  const [deleteConfirmOpen, setDeleteConfirmOpen] = useState(false)
  const [recordToDelete, setRecordToDelete] = useState<Blacklist | null>(null)

  const [formData, setFormData] = useState({
    firstName: '',
    lastName: '',
    middleName: '',
    phone: '',
    snils: '',
    reason: '',
    notes: '',
  })

  const { data: blacklist, isLoading, error } = useQuery({
    queryKey: ['blacklist'],
    queryFn: () => socialMonitoringService.getBlacklist(),
  })

  const addMutation = useMutation({
    mutationFn: (dto: {
      firstName: string
      lastName: string
      middleName?: string
      phone?: string
      snils?: string
      reason: string
      notes?: string
    }) => socialMonitoringService.addToBlacklistManually(dto),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['blacklist'] })
      setFormOpen(false)
      setFormData({
        firstName: '',
        lastName: '',
        middleName: '',
        phone: '',
        snils: '',
        reason: '',
        notes: '',
      })
    },
  })

  const removeMutation = useMutation({
    mutationFn: (id: string) => socialMonitoringService.removeFromBlacklist(id),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['blacklist'] })
      setDeleteConfirmOpen(false)
      setRecordToDelete(null)
    },
  })

  const handleSubmit = () => {
    if (!formData.firstName || !formData.lastName || !formData.reason) return

    addMutation.mutate(formData)
  }

  const handleDelete = (record: Blacklist) => {
    setRecordToDelete(record)
    setDeleteConfirmOpen(true)
  }

  if (isLoading) return <LoadingSpinner />

  if (error) {
    return (
      <Alert severity="error">
        Ошибка при загрузке чёрного списка: {error instanceof Error ? error.message : 'Неизвестная ошибка'}
      </Alert>
    )
  }

  const records = blacklist || []

  return (
    <Box>
      <Paper sx={{ p: 2, mb: 2 }}>
        <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
          <Typography variant="h6">Чёрный список</Typography>
          <Button
            variant="contained"
            startIcon={<AddIcon />}
            onClick={() => setFormOpen(true)}
          >
            Добавить вручную
          </Button>
        </Box>
      </Paper>

      <TableContainer component={Paper}>
        <Table>
          <TableHead>
            <TableRow>
              <TableCell>ФИО</TableCell>
              <TableCell>Телефон</TableCell>
              <TableCell>СНИЛС</TableCell>
              <TableCell>Причина</TableCell>
              <TableCell>Кто добавил</TableCell>
              <TableCell>Дата добавления</TableCell>
              <TableCell>Статус</TableCell>
              <TableCell>Действия</TableCell>
            </TableRow>
          </TableHead>
          <TableBody>
            {records.length === 0 ? (
              <TableRow>
                <TableCell colSpan={8} align="center">
                  <Typography variant="body2" color="text.secondary" sx={{ py: 3 }}>
                    Чёрный список пуст
                  </Typography>
                </TableCell>
              </TableRow>
            ) : (
              records.map((record) => (
                <TableRow key={record.id} hover>
                  <TableCell>
                    {[record.lastName, record.firstName, record.middleName].filter(Boolean).join(' ')}
                  </TableCell>
                  <TableCell>{record.phone || '-'}</TableCell>
                  <TableCell>{record.snils || '-'}</TableCell>
                  <TableCell>{record.reason}</TableCell>
                  <TableCell>
                    {record.addedByStaff
                      ? `${record.addedByStaff.firstName} ${record.addedByStaff.lastName}`
                      : '-'}
                  </TableCell>
                  <TableCell>
                    {format(new Date(record.addedDate), 'dd.MM.yyyy', { locale: ru })}
                  </TableCell>
                  <TableCell>
                    <Chip
                      label={record.isActive ? 'Активен' : 'Неактивен'}
                      color={record.isActive ? 'error' : 'default'}
                      size="small"
                      icon={record.isActive ? <BlockIcon /> : undefined}
                    />
                  </TableCell>
                  <TableCell>
                    <IconButton
                      size="small"
                      color="error"
                      onClick={() => handleDelete(record)}
                      disabled={removeMutation.isLoading || !record.isActive}
                    >
                      <DeleteIcon fontSize="small" />
                    </IconButton>
                  </TableCell>
                </TableRow>
              ))
            )}
          </TableBody>
        </Table>
      </TableContainer>

      {/* Форма добавления */}
      <Dialog open={formOpen} onClose={() => setFormOpen(false)} maxWidth="sm" fullWidth>
        <DialogTitle>Добавить в чёрный список</DialogTitle>
        <DialogContent>
          <Box sx={{ display: 'flex', flexDirection: 'column', gap: 2, pt: 1 }}>
            <TextField
              fullWidth
              label="Фамилия"
              required
              value={formData.lastName}
              onChange={(e) => setFormData({ ...formData, lastName: e.target.value })}
            />
            <TextField
              fullWidth
              label="Имя"
              required
              value={formData.firstName}
              onChange={(e) => setFormData({ ...formData, firstName: e.target.value })}
            />
            <TextField
              fullWidth
              label="Отчество"
              value={formData.middleName}
              onChange={(e) => setFormData({ ...formData, middleName: e.target.value })}
            />
            <TextField
              fullWidth
              label="Телефон"
              value={formData.phone}
              onChange={(e) => setFormData({ ...formData, phone: e.target.value })}
            />
            <TextField
              fullWidth
              label="СНИЛС"
              value={formData.snils}
              onChange={(e) => setFormData({ ...formData, snils: e.target.value })}
            />
            <TextField
              fullWidth
              label="Причина"
              required
              multiline
              rows={3}
              value={formData.reason}
              onChange={(e) => setFormData({ ...formData, reason: e.target.value })}
            />
            <TextField
              fullWidth
              label="Примечания"
              multiline
              rows={2}
              value={formData.notes}
              onChange={(e) => setFormData({ ...formData, notes: e.target.value })}
            />
          </Box>
        </DialogContent>
        <DialogActions>
          <Button onClick={() => setFormOpen(false)}>Отмена</Button>
          <Button
            variant="contained"
            onClick={handleSubmit}
            disabled={!formData.firstName || !formData.lastName || !formData.reason || addMutation.isLoading}
          >
            Добавить
          </Button>
        </DialogActions>
      </Dialog>

      {/* Диалог подтверждения удаления */}
      <Dialog open={deleteConfirmOpen} onClose={() => setDeleteConfirmOpen(false)}>
        <DialogTitle>Подтверждение удаления</DialogTitle>
        <DialogContent>
          <Typography>
            Вы уверены, что хотите удалить запись из чёрного списка?
          </Typography>
        </DialogContent>
        <DialogActions>
          <Button onClick={() => setDeleteConfirmOpen(false)}>Отмена</Button>
          <Button
            color="error"
            variant="contained"
            onClick={() => recordToDelete && removeMutation.mutate(recordToDelete.id)}
            disabled={removeMutation.isLoading}
          >
            Удалить
          </Button>
        </DialogActions>
      </Dialog>
    </Box>
  )
}





