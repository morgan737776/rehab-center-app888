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
  Button,
  Alert,
  Stack,
  Tooltip,
  Checkbox,
  TextField,
  Dialog,
  DialogTitle,
  DialogContent,
  DialogActions,
  CircularProgress,
} from '@mui/material'
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query'
import { LoadingSpinner } from '@/components/common/LoadingSpinner'
import { orderExecutionsService } from '@/services/clinical/orderExecutions.service'
import { ExecutionStatus } from '@/types/clinical.types'
import type {
  OrderExecution,
  OrderExecutionFilterDto,
  ExecuteOrderDto,
  BatchExecuteOrderDto,
  BatchExecuteResultDto,
} from '@/types/clinical.types'
import { useAuthStore } from '@/stores/authStore'
import CheckCircleIcon from '@mui/icons-material/CheckCircle'
import CancelIcon from '@mui/icons-material/Cancel'
import SkipNextIcon from '@mui/icons-material/SkipNext'
import ScheduleIcon from '@mui/icons-material/Schedule'
import { format, parseISO } from 'date-fns'
import { ru } from 'date-fns/locale'

interface OrderExecutionListProps {
  staffId?: string
  date?: Date
}

const EXECUTION_STATUS_LABELS: Record<ExecutionStatus, string> = {
  [ExecutionStatus.Scheduled]: 'Запланировано',
  [ExecutionStatus.InProgress]: 'В процессе',
  [ExecutionStatus.Completed]: 'Выполнено',
  [ExecutionStatus.Skipped]: 'Пропущено',
  [ExecutionStatus.Refused]: 'Отказано',
}

const EXECUTION_STATUS_COLORS: Record<ExecutionStatus, 'default' | 'primary' | 'success' | 'error' | 'warning'> = {
  [ExecutionStatus.Scheduled]: 'default',
  [ExecutionStatus.InProgress]: 'primary',
  [ExecutionStatus.Completed]: 'success',
  [ExecutionStatus.Skipped]: 'warning',
  [ExecutionStatus.Refused]: 'error',
}

export const OrderExecutionList: React.FC<OrderExecutionListProps> = ({
  staffId: propStaffId,
  date = new Date(),
}) => {
  const queryClient = useQueryClient()
  const { user } = useAuthStore()
  const staffId = propStaffId || user?.staffId || ''
  
  const [selectedExecution, setSelectedExecution] = useState<OrderExecution | null>(null)
  const [executeDialogOpen, setExecuteDialogOpen] = useState(false)
  const [selectedExecutionIds, setSelectedExecutionIds] = useState<Set<string>>(new Set())
  const [batchExecuteDialogOpen, setBatchExecuteDialogOpen] = useState(false)
  const [batchExecuteNotes, setBatchExecuteNotes] = useState('')

  const filter: OrderExecutionFilterDto = {
    staffId,
    dateFrom: date.toISOString(),
    dateTo: new Date(date.getTime() + 24 * 60 * 60 * 1000).toISOString(),
    status: ExecutionStatus.Scheduled,
  }

  const { data: executions, isLoading, error } = useQuery({
    queryKey: ['order-executions', filter],
    queryFn: () => orderExecutionsService.getExecutionList(filter),
  })

  const executeMutation = useMutation({
    mutationFn: (dto: ExecuteOrderDto) => orderExecutionsService.execute(selectedExecution!.id, dto),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['order-executions'] })
      setExecuteDialogOpen(false)
      setSelectedExecution(null)
    },
  })

  const skipMutation = useMutation({
    mutationFn: (id: string) => orderExecutionsService.skip(id),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['order-executions'] })
    },
  })

  const batchExecuteMutation = useMutation({
    mutationFn: (dto: BatchExecuteOrderDto) => orderExecutionsService.batchExecute(dto),
    onSuccess: (result: BatchExecuteResultDto) => {
      queryClient.invalidateQueries({ queryKey: ['order-executions'] })
      setSelectedExecutionIds(new Set())
      setBatchExecuteDialogOpen(false)
      setBatchExecuteNotes('')
      
      // Показываем результат (можно добавить Snackbar)
      if (result.errorCount > 0) {
        console.warn(`Выполнено: ${result.successCount}, Ошибок: ${result.errorCount}`, result.errors)
      } else {
        console.log(`Успешно выполнено: ${result.successCount} назначений`)
      }
    },
  })

  const handleExecute = (execution: OrderExecution) => {
    setSelectedExecution(execution)
    setExecuteDialogOpen(true)
  }

  const handleSubmitExecute = (notes?: string) => {
    if (!selectedExecution) return

    const dto: ExecuteOrderDto = {
      executionId: selectedExecution.id,
      executedByStaffId: staffId,
      executedTime: new Date().toISOString(),
      notes,
      isSigned: true,
    }

    executeMutation.mutate(dto)
  }

  const handleToggleSelection = (executionId: string) => {
    setSelectedExecutionIds((prev) => {
      const newSet = new Set(prev)
      if (newSet.has(executionId)) {
        newSet.delete(executionId)
      } else {
        newSet.add(executionId)
      }
      return newSet
    })
  }

  const handleSelectAll = (executionIds: string[]) => {
    const allSelected = executionIds.every((id) => selectedExecutionIds.has(id))
    if (allSelected) {
      setSelectedExecutionIds(new Set())
    } else {
      setSelectedExecutionIds(new Set(executionIds))
    }
  }

  const handleBatchExecute = () => {
    if (selectedExecutionIds.size === 0) return
    setBatchExecuteDialogOpen(true)
  }

  const handleSubmitBatchExecute = () => {
    if (selectedExecutionIds.size === 0 || !staffId) return

    const dto: BatchExecuteOrderDto = {
      executionIds: Array.from(selectedExecutionIds),
      executedByStaffId: staffId,
      executedTime: new Date().toISOString(),
      notes: batchExecuteNotes || undefined,
      isSigned: true,
    }

    batchExecuteMutation.mutate(dto)
  }

  if (isLoading) return <LoadingSpinner />

  if (error) {
    return (
      <Alert severity="error">
        Ошибка при загрузке листа назначений: {error instanceof Error ? error.message : 'Неизвестная ошибка'}
      </Alert>
    )
  }

  const executionsList = executions || []

  // Группировка по времени
  const groupedByTime = executionsList.reduce((acc, exec) => {
    const time = format(parseISO(exec.scheduledTime), 'HH:mm', { locale: ru })
    if (!acc[time]) acc[time] = []
    acc[time].push(exec)
    return acc
  }, {} as Record<string, OrderExecution[]>)

  // Плавающая панель действий (Bulk Actions Bar)
  const hasSelected = selectedExecutionIds.size > 0

  return (
    <Box>
      {/* Плавающая панель действий для выбранных назначений */}
      {hasSelected && (
        <Paper
          elevation={4}
          sx={{
            position: 'sticky',
            top: 64,
            zIndex: 1000,
            p: 2,
            mb: 2,
            bgcolor: 'primary.main',
            color: 'primary.contrastText',
          }}
        >
          <Stack direction="row" justifyContent="space-between" alignItems="center">
            <Typography variant="body1" fontWeight={600}>
              Выбрано назначений: {selectedExecutionIds.size}
            </Typography>
            <Stack direction="row" spacing={2}>
              <Button
                variant="outlined"
                color="inherit"
                onClick={() => setSelectedExecutionIds(new Set())}
                disabled={batchExecuteMutation.isPending}
              >
                Снять выделение
              </Button>
              <Button
                variant="contained"
                color="inherit"
                startIcon={<CheckCircleIcon />}
                onClick={handleBatchExecute}
                disabled={batchExecuteMutation.isPending}
              >
                Выполнить выбранные
              </Button>
            </Stack>
          </Stack>
        </Paper>
      )}

      <Paper sx={{ p: 2, mb: 2 }}>
        <Stack direction="row" justifyContent="space-between" alignItems="center" sx={{ mb: 2 }}>
          <Typography variant="h6">Лист назначений</Typography>
          <Typography variant="body2" color="text.secondary">
            {format(date, 'dd.MM.yyyy', { locale: ru })}
          </Typography>
        </Stack>

        {Object.keys(groupedByTime).length === 0 ? (
          <Alert severity="info">Назначений на выбранную дату нет</Alert>
        ) : (
          <Stack spacing={2}>
            {Object.entries(groupedByTime)
              .sort(([a], [b]) => a.localeCompare(b))
              .map(([time, timeExecutions]) => (
                <Box key={time}>
                  <Typography variant="subtitle2" sx={{ mb: 1 }}>
                    <ScheduleIcon fontSize="small" sx={{ mr: 1, verticalAlign: 'middle' }} />
                    {time}
                  </Typography>
                  <TableContainer>
                    <Table size="small">
                      <TableHead>
                        <TableRow>
                          <TableCell padding="checkbox" width={50}>
                            <Checkbox
                              indeterminate={
                                timeExecutions.some((e) => selectedExecutionIds.has(e.id)) &&
                                !timeExecutions.every((e) => selectedExecutionIds.has(e.id))
                              }
                              checked={
                                timeExecutions.length > 0 &&
                                timeExecutions.every((e) =>
                                  e.status === ExecutionStatus.Scheduled
                                    ? selectedExecutionIds.has(e.id)
                                    : false
                                )
                              }
                              onChange={() => {
                                const schedulableIds = timeExecutions
                                  .filter((e) => e.status === ExecutionStatus.Scheduled)
                                  .map((e) => e.id)
                                handleSelectAll(schedulableIds)
                              }}
                              disabled={
                                timeExecutions.every((e) => e.status !== ExecutionStatus.Scheduled) ||
                                batchExecuteMutation.isPending
                              }
                            />
                          </TableCell>
                          <TableCell>Пациент</TableCell>
                          <TableCell>Назначение</TableCell>
                          <TableCell>Статус</TableCell>
                          <TableCell>Действия</TableCell>
                        </TableRow>
                      </TableHead>
                      <TableBody>
                        {timeExecutions.map((execution) => (
                          <TableRow
                            key={execution.id}
                            hover
                            selected={selectedExecutionIds.has(execution.id)}
                          >
                            <TableCell padding="checkbox">
                              <Checkbox
                                checked={selectedExecutionIds.has(execution.id)}
                                disabled={
                                  execution.status !== ExecutionStatus.Scheduled ||
                                  batchExecuteMutation.isPending
                                }
                                onChange={() => handleToggleSelection(execution.id)}
                              />
                            </TableCell>
                            <TableCell>{execution.orderInstructions || '-'}</TableCell>
                            <TableCell>{execution.orderInstructions}</TableCell>
                            <TableCell>
                              <Chip
                                label={EXECUTION_STATUS_LABELS[execution.status] || execution.status}
                                color={EXECUTION_STATUS_COLORS[execution.status]}
                                size="small"
                              />
                            </TableCell>
                            <TableCell>
                              <Stack direction="row" spacing={1}>
                                {execution.status === ExecutionStatus.Scheduled && (
                                  <>
                                    <Tooltip title="Выполнить">
                                      <IconButton
                                        size="small"
                                        color="success"
                                        onClick={() => handleExecute(execution)}
                                      >
                                        <CheckCircleIcon />
                                      </IconButton>
                                    </Tooltip>
                                    <Tooltip title="Пропустить">
                                      <IconButton
                                        size="small"
                                        color="warning"
                                        onClick={() => skipMutation.mutate(execution.id)}
                                      >
                                        <SkipNextIcon />
                                      </IconButton>
                                    </Tooltip>
                                  </>
                                )}
                              </Stack>
                            </TableCell>
                          </TableRow>
                        ))}
                      </TableBody>
                    </Table>
                  </TableContainer>
                </Box>
              ))}
          </Stack>
        )}
      </Paper>

      {/* Диалог выполнения назначения */}
      <Dialog
        open={executeDialogOpen}
        onClose={() => setExecuteDialogOpen(false)}
        maxWidth="sm"
        fullWidth
      >
        <DialogTitle>Выполнить назначение</DialogTitle>
        <DialogContent>
          {selectedExecution && (
            <Stack spacing={2} sx={{ mt: 1 }}>
              <Typography variant="body2" color="text.secondary">
                Назначение: {selectedExecution.orderInstructions}
              </Typography>
              <TextField
                fullWidth
                label="Примечания"
                multiline
                rows={3}
                placeholder="Добавьте примечания к выполнению..."
              />
            </Stack>
          )}
        </DialogContent>
        <DialogActions>
          <Button onClick={() => setExecuteDialogOpen(false)}>Отмена</Button>
          <Button
            variant="contained"
            color="success"
            onClick={() => handleSubmitExecute()}
            disabled={executeMutation.isPending}
          >
            Выполнено
          </Button>
        </DialogActions>
      </Dialog>

      {/* Диалог массового выполнения назначений */}
      <Dialog
        open={batchExecuteDialogOpen}
        onClose={() => {
          if (!batchExecuteMutation.isPending) {
            setBatchExecuteDialogOpen(false)
          }
        }}
        maxWidth="sm"
        fullWidth
      >
        <DialogTitle>
          <Stack direction="row" spacing={1} alignItems="center">
            <CheckCircleIcon />
            <Typography variant="h6">Массовое выполнение назначений</Typography>
          </Stack>
        </DialogTitle>
        <DialogContent>
          <Stack spacing={2} sx={{ mt: 1 }}>
            <Alert severity="info">
              Будет выполнено <strong>{selectedExecutionIds.size}</strong> назначений.
              Вы уверены, что хотите продолжить?
            </Alert>
            <TextField
              fullWidth
              label="Общие примечания (опционально)"
              multiline
              rows={3}
              value={batchExecuteNotes}
              onChange={(e) => setBatchExecuteNotes(e.target.value)}
              placeholder="Добавьте общие примечания для всех выбранных назначений..."
            />
          </Stack>
        </DialogContent>
        <DialogActions>
          <Button
            onClick={() => {
              setBatchExecuteDialogOpen(false)
              setBatchExecuteNotes('')
            }}
            disabled={batchExecuteMutation.isPending}
          >
            Отмена
          </Button>
          <Button
            variant="contained"
            color="success"
            startIcon={batchExecuteMutation.isPending ? <CircularProgress size={16} /> : <CheckCircleIcon />}
            onClick={handleSubmitBatchExecute}
            disabled={batchExecuteMutation.isPending || selectedExecutionIds.size === 0 || !staffId}
          >
            {batchExecuteMutation.isPending ? 'Выполнение...' : 'Выполнить выбранные'}
          </Button>
        </DialogActions>
      </Dialog>
    </Box>
  )
}

