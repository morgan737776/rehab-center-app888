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
  Chip,
  IconButton,
  FormControl,
  InputLabel,
  Select,
  MenuItem,
  Button,
  Alert,
} from '@mui/material'
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query'
import { LoadingSpinner } from '@/components/common/LoadingSpinner'
import {
  socialMonitoringService,
  WaitingListEntry,
  CommitteeType,
  CommitteeFloor,
} from '@/services/socialMonitoring.service'
import DeleteIcon from '@mui/icons-material/Delete'
import { format } from 'date-fns'
import { ru } from 'date-fns/locale'

export const WaitingListTab = () => {
  const queryClient = useQueryClient()
  const [committeeTypeFilter, setCommitteeTypeFilter] = useState<CommitteeType | 'all'>('all')
  const [floorFilter, setFloorFilter] = useState<CommitteeFloor | 'all'>('all')

  const { data: waitingList, isLoading, error } = useQuery({
    queryKey: ['waiting-list', committeeTypeFilter, floorFilter],
    queryFn: () =>
      socialMonitoringService.getWaitingList({
        committeeType: committeeTypeFilter !== 'all' ? committeeTypeFilter : undefined,
        floor: floorFilter !== 'all' ? floorFilter : undefined,
        onlyActive: true,
      }),
  })

  const removeMutation = useMutation({
    mutationFn: (id: string) => socialMonitoringService.removeFromWaitingList(id),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['waiting-list'] })
    },
  })

  if (isLoading) return <LoadingSpinner />

  if (error) {
    return (
      <Alert severity="error">
        Ошибка при загрузке листа ожидания: {error instanceof Error ? error.message : 'Неизвестная ошибка'}
      </Alert>
    )
  }

  const entries = waitingList || []

  return (
    <Box>
      <Paper sx={{ p: 2, mb: 2 }}>
        <Box sx={{ display: 'flex', gap: 2, alignItems: 'center' }}>
          <FormControl size="small" sx={{ minWidth: 200 }}>
            <InputLabel>Тип комиссии</InputLabel>
            <Select
              value={committeeTypeFilter}
              label="Тип комиссии"
              onChange={(e) => setCommitteeTypeFilter(e.target.value as CommitteeType | 'all')}
            >
              <MenuItem value="all">Все</MenuItem>
              <MenuItem value={CommitteeType.Screening}>Отборочная комиссия</MenuItem>
              <MenuItem value={CommitteeType.MedicalCommission}>Врачебная комиссия</MenuItem>
            </Select>
          </FormControl>

          <FormControl size="small" sx={{ minWidth: 150 }}>
            <InputLabel>Комиссия</InputLabel>
            <Select
              value={floorFilter}
              label="Комиссия"
              onChange={(e) => setFloorFilter(e.target.value as CommitteeFloor | 'all')}
            >
              <MenuItem value="all">Все</MenuItem>
              <MenuItem value={CommitteeFloor.Commission1}>1 комиссия</MenuItem>
              <MenuItem value={CommitteeFloor.Commission2}>2 комиссия</MenuItem>
              <MenuItem value={CommitteeFloor.Commission3}>3 комиссия</MenuItem>
            </Select>
          </FormControl>

          <Box sx={{ flexGrow: 1 }} />
          <Typography variant="body2" color="text.secondary">
            Всего записей: {entries.length}
          </Typography>
        </Box>
      </Paper>

      <TableContainer component={Paper}>
        <Table>
          <TableHead>
            <TableRow>
              <TableCell>ФИО</TableCell>
              <TableCell>Телефон</TableCell>
              <TableCell>Тип комиссии</TableCell>
              <TableCell>Комиссия</TableCell>
              <TableCell>Приоритет</TableCell>
              <TableCell>Дата добавления</TableCell>
              <TableCell>Предпочтительная дата</TableCell>
              <TableCell>Действия</TableCell>
            </TableRow>
          </TableHead>
          <TableBody>
            {entries.length === 0 ? (
              <TableRow>
                <TableCell colSpan={8} align="center">
                  <Typography variant="body2" color="text.secondary" sx={{ py: 3 }}>
                    Лист ожидания пуст
                  </Typography>
                </TableCell>
              </TableRow>
            ) : (
              entries.map((entry) => (
                <TableRow key={entry.id} hover>
                  <TableCell>
                    {entry.callRecord
                      ? [
                          entry.callRecord.lastName,
                          entry.callRecord.firstName,
                          entry.callRecord.middleName,
                        ]
                          .filter(Boolean)
                          .join(' ')
                      : '-'}
                  </TableCell>
                  <TableCell>{entry.callRecord?.phone || '-'}</TableCell>
                  <TableCell>
                    {entry.committeeType === CommitteeType.Screening
                      ? 'ОК'
                      : 'ВК'}
                  </TableCell>
                  <TableCell>
                    {entry.floor === CommitteeFloor.Commission1 ? '1 комиссия' : entry.floor === CommitteeFloor.Commission2 ? '2 комиссия' : '3 комиссия'}
                  </TableCell>
                  <TableCell>
                    <Chip
                      label={
                        entry.priority === 0
                          ? 'Низкий'
                          : entry.priority === 1
                          ? 'Обычный'
                          : entry.priority === 2
                          ? 'Высокий'
                          : 'Срочный'
                      }
                      size="small"
                      color={
                        entry.priority === 3
                          ? 'error'
                          : entry.priority === 2
                          ? 'warning'
                          : 'default'
                      }
                    />
                  </TableCell>
                  <TableCell>
                    {format(new Date(entry.addedDate), 'dd.MM.yyyy', { locale: ru })}
                  </TableCell>
                  <TableCell>
                    {entry.preferredDate
                      ? format(new Date(entry.preferredDate), 'dd.MM.yyyy', { locale: ru })
                      : '-'}
                  </TableCell>
                  <TableCell>
                    <IconButton
                      size="small"
                      color="error"
                      onClick={() => removeMutation.mutate(entry.id)}
                      disabled={removeMutation.isLoading}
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
    </Box>
  )
}





