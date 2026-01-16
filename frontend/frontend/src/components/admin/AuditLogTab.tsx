import { useState, useMemo } from 'react'
import {
  Box,
  Typography,
  Table,
  TableBody,
  TableCell,
  TableContainer,
  TableHead,
  TableRow,
  Chip,
  TextField,
  InputAdornment,
  Stack,
  Select,
  MenuItem,
  FormControl,
  InputLabel,
  Paper,
  Alert,
  Button,
  IconButton,
  Tooltip,
} from '@mui/material'
import { useQuery } from '@tanstack/react-query'
import SearchIcon from '@mui/icons-material/Search'
import DownloadIcon from '@mui/icons-material/Download'
import FileDownloadIcon from '@mui/icons-material/FileDownload'
import { format, parseISO } from 'date-fns'
import { ru } from 'date-fns/locale'
import { api } from '@/services/api'

interface AuditLog {
  id: string
  userId: string
  userName: string
  action: string
  entityType: string
  entityId: string
  timestamp: string
  ipAddress?: string
  userAgent?: string
}

export const AuditLogTab = () => {
  const [searchQuery, setSearchQuery] = useState('')
  const [actionFilter, setActionFilter] = useState<string>('')
  const [entityFilter, setEntityFilter] = useState<string>('')

  // Mock data - в реальности будет запрос к API
  const mockAuditLogs: AuditLog[] = useMemo(() => {
    return [
      {
        id: '1',
        userId: 'user1',
        userName: 'Иванов Иван',
        action: 'create',
        entityType: 'patient',
        entityId: 'pat1',
        timestamp: new Date().toISOString(),
        ipAddress: '192.168.1.1',
      },
      {
        id: '2',
        userId: 'user2',
        userName: 'Петров Петр',
        action: 'update',
        entityType: 'appointment',
        entityId: 'app1',
        timestamp: new Date(Date.now() - 3600000).toISOString(),
        ipAddress: '192.168.1.2',
      },
      {
        id: '3',
        userId: 'user1',
        userName: 'Иванов Иван',
        action: 'delete',
        entityType: 'document',
        entityId: 'doc1',
        timestamp: new Date(Date.now() - 7200000).toISOString(),
        ipAddress: '192.168.1.1',
      },
    ]
  }, [])

  const { data: auditLogsResponse, isLoading } = useQuery({
    queryKey: ['admin-audit-logs', actionFilter, entityFilter, searchQuery],
    queryFn: async () => {
      try {
        const params: any = {}
        if (actionFilter) params.action = actionFilter
        if (entityFilter) params.entityType = entityFilter
        
        const response = await api.get('/admin/audit-logs', { params })
        return response.data
      } catch (error) {
        console.warn('Failed to load audit logs, using mock data:', error)
        return { logs: mockAuditLogs, totalCount: mockAuditLogs.length, page: 1, pageSize: 50 }
      }
    },
  })

  const auditLogs = auditLogsResponse?.logs || mockAuditLogs

  const filteredLogs = auditLogs.filter((log: AuditLog) => {
    const matchesSearch =
      !searchQuery ||
      log.userName.toLowerCase().includes(searchQuery.toLowerCase()) ||
      log.action.toLowerCase().includes(searchQuery.toLowerCase()) ||
      log.entityType.toLowerCase().includes(searchQuery.toLowerCase())

    const matchesAction = !actionFilter || log.action === actionFilter
    const matchesEntity = !entityFilter || log.entityType === entityFilter

    return matchesSearch && matchesAction && matchesEntity
  })

  const getActionColor = (action: string) => {
    switch (action.toLowerCase()) {
      case 'create':
        return 'success'
      case 'update':
        return 'info'
      case 'delete':
        return 'error'
      case 'view':
        return 'default'
      default:
        return 'default'
    }
  }

  const getActionLabel = (action: string) => {
    const actionMap: Record<string, string> = {
      create: 'Создание',
      update: 'Изменение',
      delete: 'Удаление',
      view: 'Просмотр',
    }
    return actionMap[action.toLowerCase()] || action
  }

  const getEntityLabel = (entity: string) => {
    const entityMap: Record<string, string> = {
      patient: 'Пациент',
      appointment: 'Назначение',
      document: 'Документ',
      staff: 'Персонал',
      course: 'Курс',
    }
    return entityMap[entity.toLowerCase()] || entity
  }

  if (isLoading) {
    return <Box>Загрузка...</Box>
  }

  return (
    <Box>
      <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', mb: 3 }}>
        <Typography variant="h6">Журнал аудита</Typography>
        <Stack direction="row" spacing={1}>
          <Tooltip title="Экспорт в CSV">
            <IconButton
              onClick={async () => {
                try {
                  const params = new URLSearchParams()
                  if (actionFilter) params.append('action', actionFilter)
                  if (entityFilter) params.append('entityType', entityFilter)
                  const response = await fetch(`/api/admin/audit-logs/export/csv?${params.toString()}`)
                  const blob = await response.blob()
                  const url = window.URL.createObjectURL(blob)
                  const a = document.createElement('a')
                  a.href = url
                  a.download = `audit-logs-${new Date().toISOString().split('T')[0]}.csv`
                  document.body.appendChild(a)
                  a.click()
                  window.URL.revokeObjectURL(url)
                  document.body.removeChild(a)
                } catch (error) {
                  console.error('Ошибка экспорта:', error)
                }
              }}
            >
              <FileDownloadIcon />
            </IconButton>
          </Tooltip>
          <Tooltip title="Экспорт в Excel">
            <IconButton
              onClick={async () => {
                try {
                  const params = new URLSearchParams()
                  if (actionFilter) params.append('action', actionFilter)
                  if (entityFilter) params.append('entityType', entityFilter)
                  const response = await fetch(`/api/admin/audit-logs/export/excel?${params.toString()}`)
                  const blob = await response.blob()
                  const url = window.URL.createObjectURL(blob)
                  const a = document.createElement('a')
                  a.href = url
                  a.download = `audit-logs-${new Date().toISOString().split('T')[0]}.xlsx`
                  document.body.appendChild(a)
                  a.click()
                  window.URL.revokeObjectURL(url)
                  document.body.removeChild(a)
                } catch (error) {
                  console.error('Ошибка экспорта:', error)
                }
              }}
            >
              <DownloadIcon />
            </IconButton>
          </Tooltip>
        </Stack>
      </Box>

      {/* Filters */}
      <Stack direction="row" spacing={2} sx={{ mb: 2 }} flexWrap="wrap">
        <TextField
          size="small"
          placeholder="Поиск по пользователю, действию..."
          value={searchQuery}
          onChange={(e) => setSearchQuery(e.target.value)}
          InputProps={{
            startAdornment: (
              <InputAdornment position="start">
                <SearchIcon />
              </InputAdornment>
            ),
          }}
          sx={{ minWidth: 300, flexGrow: 1 }}
        />
        <FormControl size="small" sx={{ minWidth: 150 }}>
          <InputLabel>Действие</InputLabel>
          <Select value={actionFilter} label="Действие" onChange={(e) => setActionFilter(e.target.value)}>
            <MenuItem value="">Все</MenuItem>
            <MenuItem value="create">Создание</MenuItem>
            <MenuItem value="update">Изменение</MenuItem>
            <MenuItem value="delete">Удаление</MenuItem>
            <MenuItem value="view">Просмотр</MenuItem>
          </Select>
        </FormControl>
        <FormControl size="small" sx={{ minWidth: 150 }}>
          <InputLabel>Сущность</InputLabel>
          <Select value={entityFilter} label="Сущность" onChange={(e) => setEntityFilter(e.target.value)}>
            <MenuItem value="">Все</MenuItem>
            <MenuItem value="patient">Пациент</MenuItem>
            <MenuItem value="appointment">Назначение</MenuItem>
            <MenuItem value="document">Документ</MenuItem>
            <MenuItem value="staff">Персонал</MenuItem>
            <MenuItem value="course">Курс</MenuItem>
          </Select>
        </FormControl>
      </Stack>

      {/* Audit Logs Table */}
      <TableContainer component={Paper}>
        <Table>
          <TableHead>
            <TableRow>
              <TableCell>Дата и время</TableCell>
              <TableCell>Пользователь</TableCell>
              <TableCell>Действие</TableCell>
              <TableCell>Сущность</TableCell>
              <TableCell>ID сущности</TableCell>
              <TableCell>IP адрес</TableCell>
            </TableRow>
          </TableHead>
          <TableBody>
            {filteredLogs.length === 0 ? (
              <TableRow>
                <TableCell colSpan={6} align="center">
                  <Typography variant="body2" color="text.secondary" sx={{ py: 3 }}>
                    Записи не найдены
                  </Typography>
                </TableCell>
              </TableRow>
            ) : (
              filteredLogs.map((log: AuditLog) => (
                <TableRow key={log.id} hover>
                  <TableCell>
                    {format(parseISO(log.timestamp), 'dd.MM.yyyy HH:mm:ss', { locale: ru })}
                  </TableCell>
                  <TableCell>{log.userName}</TableCell>
                  <TableCell>
                    <Chip
                      label={getActionLabel(log.action)}
                      color={getActionColor(log.action) as any}
                      size="small"
                    />
                  </TableCell>
                  <TableCell>{getEntityLabel(log.entityType)}</TableCell>
                  <TableCell>
                    <Typography variant="caption" fontFamily="monospace">
                      {log.entityId}
                    </Typography>
                  </TableCell>
                  <TableCell>
                    <Typography variant="caption">{log.ipAddress || '-'}</Typography>
                  </TableCell>
                </TableRow>
              ))
            )}
          </TableBody>
        </Table>
      </TableContainer>

      {auditLogs.length === 0 && (
        <Alert severity="info" sx={{ mt: 2 }}>
          Журнал аудита будет отображать все действия пользователей в системе. Функция находится в разработке.
        </Alert>
      )}
    </Box>
  )
}


