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
  TextField,
  InputAdornment,
  FormControl,
  InputLabel,
  Select,
  MenuItem,
  Stack,
  Pagination,
  Alert,
  CircularProgress,
} from '@mui/material'
import { useQuery } from '@tanstack/react-query'
import { api } from '@/services/api'
import { LoadingSpinner } from '@/components/common/LoadingSpinner'
import SearchIcon from '@mui/icons-material/Search'
import { format, parseISO } from 'date-fns'
import { ru } from 'date-fns/locale'

interface ActivityLog {
  id: string
  action: string
  description?: string
  ipAddress?: string
  userAgent?: string
  entityType?: string
  entityId?: string
  createdAt: string
}

interface UserActivityLogProps {
  userId: string
}

const ACTION_LABELS: Record<string, string> = {
  'user.login': 'Вход в систему',
  'user.logout': 'Выход из системы',
  'user.login_failed': 'Неудачная попытка входа',
  'user.password_changed': 'Изменение пароля',
  'user.created': 'Создание пользователя',
  'user.updated': 'Обновление пользователя',
  'user.deleted': 'Удаление пользователя',
  'user.activated': 'Активация пользователя',
  'user.deactivated': 'Деактивация пользователя',
  'user.locked': 'Блокировка пользователя',
  'user.unlocked': 'Разблокировка пользователя',
  'role.created': 'Создание роли',
  'role.updated': 'Обновление роли',
  'role.deleted': 'Удаление роли',
  'role.permissions_assigned': 'Назначение разрешений',
  'role.permissions_removed': 'Удаление разрешений',
}

const ACTION_COLORS: Record<string, 'default' | 'primary' | 'success' | 'error' | 'warning'> = {
  'user.login': 'success',
  'user.logout': 'default',
  'user.login_failed': 'error',
  'user.password_changed': 'warning',
  'user.created': 'success',
  'user.updated': 'primary',
  'user.deleted': 'error',
  'user.activated': 'success',
  'user.deactivated': 'warning',
  'user.locked': 'error',
  'user.unlocked': 'success',
  'role.created': 'success',
  'role.updated': 'primary',
  'role.deleted': 'error',
  'role.permissions_assigned': 'success',
  'role.permissions_removed': 'warning',
}

export const UserActivityLog = ({ userId }: UserActivityLogProps) => {
  const [page, setPage] = useState(1)
  const [pageSize] = useState(50)
  const [actionFilter, setActionFilter] = useState<string>('')
  const [startDate, setStartDate] = useState<string>('')
  const [endDate, setEndDate] = useState<string>('')

  const { data, isLoading, error } = useQuery({
    queryKey: ['admin-user-activity', userId, page, pageSize, actionFilter, startDate, endDate],
    queryFn: async () => {
      if (!userId) return null

      const params = new URLSearchParams({
        page: page.toString(),
        pageSize: pageSize.toString(),
      })

      if (actionFilter) params.append('action', actionFilter)
      if (startDate) params.append('startDate', startDate)
      if (endDate) params.append('endDate', endDate)

      const response = await api.get(`/admin/users/${userId}/activity?${params.toString()}`)
      return response.data
    },
    enabled: !!userId,
  })

  const logs = (data?.logs as ActivityLog[]) || []
  const total = data?.total || 0
  const totalPages = data?.totalPages || 1

  const allActions = Array.from(new Set(logs.map((log) => log.action)))

  if (isLoading) {
    return <LoadingSpinner />
  }

  if (error) {
    return (
      <Alert severity="error">
        Ошибка загрузки журнала активности: {error instanceof Error ? error.message : 'Неизвестная ошибка'}
      </Alert>
    )
  }

  if (!userId) {
    return <Alert severity="info">Выберите пользователя для просмотра журнала активности</Alert>
  }

  return (
    <Box>
      {/* Filters */}
      <Stack direction="row" spacing={2} sx={{ mb: 2 }} flexWrap="wrap">
        <FormControl size="small" sx={{ minWidth: 200 }}>
          <InputLabel>Действие</InputLabel>
          <Select value={actionFilter} label="Действие" onChange={(e) => setActionFilter(e.target.value)}>
            <MenuItem value="">Все действия</MenuItem>
            {allActions.map((action) => (
              <MenuItem key={action} value={action}>
                {ACTION_LABELS[action] || action}
              </MenuItem>
            ))}
          </Select>
        </FormControl>
        <TextField
          size="small"
          label="С"
          type="date"
          value={startDate}
          onChange={(e) => setStartDate(e.target.value)}
          InputLabelProps={{ shrink: true }}
        />
        <TextField
          size="small"
          label="По"
          type="date"
          value={endDate}
          onChange={(e) => setEndDate(e.target.value)}
          InputLabelProps={{ shrink: true }}
        />
      </Stack>

      {/* Logs Table */}
      <TableContainer component={Paper}>
        <Table size="small">
          <TableHead>
            <TableRow>
              <TableCell>Дата и время</TableCell>
              <TableCell>Действие</TableCell>
              <TableCell>Описание</TableCell>
              <TableCell>IP адрес</TableCell>
              <TableCell>Устройство</TableCell>
            </TableRow>
          </TableHead>
          <TableBody>
            {logs.length === 0 ? (
              <TableRow>
                <TableCell colSpan={5} align="center">
                  <Typography variant="body2" color="text.secondary" sx={{ py: 3 }}>
                    Записи активности не найдены
                  </Typography>
                </TableCell>
              </TableRow>
            ) : (
              logs.map((log) => (
                <TableRow key={log.id} hover>
                  <TableCell>
                    {format(parseISO(log.createdAt), 'dd.MM.yyyy HH:mm:ss', { locale: ru })}
                  </TableCell>
                  <TableCell>
                    <Chip
                      label={ACTION_LABELS[log.action] || log.action}
                      size="small"
                      color={ACTION_COLORS[log.action] || 'default'}
                      variant="outlined"
                    />
                  </TableCell>
                  <TableCell>
                    <Typography variant="body2">{log.description || '-'}</Typography>
                  </TableCell>
                  <TableCell>
                    <Typography variant="body2" fontFamily="monospace" fontSize="0.75rem">
                      {log.ipAddress || '-'}
                    </Typography>
                  </TableCell>
                  <TableCell>
                    <Typography variant="caption" color="text.secondary" sx={{ maxWidth: 200, overflow: 'hidden', textOverflow: 'ellipsis' }}>
                      {log.userAgent || '-'}
                    </Typography>
                  </TableCell>
                </TableRow>
              ))
            )}
          </TableBody>
        </Table>
      </TableContainer>

      {/* Pagination */}
      {totalPages > 1 && (
        <Box sx={{ display: 'flex', justifyContent: 'center', mt: 2 }}>
          <Pagination count={totalPages} page={page} onChange={(_, value) => setPage(value)} color="primary" />
        </Box>
      )}

      <Typography variant="caption" color="text.secondary" sx={{ mt: 1, display: 'block' }}>
        Всего записей: {total}
      </Typography>
    </Box>
  )
}





