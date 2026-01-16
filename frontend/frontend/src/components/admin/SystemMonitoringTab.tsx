import { useState, useEffect } from 'react'
import {
  Box,
  Typography,
  Card,
  CardContent,
  Grid,
  Table,
  TableBody,
  TableCell,
  TableContainer,
  TableHead,
  TableRow,
  Chip,
  Paper,
  Stack,
  Button,
  Alert,
  LinearProgress,
  IconButton,
} from '@mui/material'
import { useQuery } from '@tanstack/react-query'
import { api } from '@/services/api'
import { LoadingSpinner } from '@/components/common/LoadingSpinner'
import RefreshIcon from '@mui/icons-material/Refresh'
import MemoryIcon from '@mui/icons-material/Memory'
import StorageIcon from '@mui/icons-material/Storage'
import SpeedIcon from '@mui/icons-material/Speed'
import WarningIcon from '@mui/icons-material/Warning'
import CheckCircleIcon from '@mui/icons-material/CheckCircle'
import ErrorIcon from '@mui/icons-material/Error'
import InfoIcon from '@mui/icons-material/Info'
import { format } from 'date-fns'
import { ru } from 'date-fns/locale'

interface SystemInfo {
  version: string
  database: {
    provider: string
    status: string
    lastBackup: string
  }
  server: {
    uptime: number
    memory: number
  }
  statistics: {
    totalUsers: number
    activeUsers: number
    totalPatients: number
    totalStaff: number
  }
}

interface LogEntry {
  id: string
  timestamp: string
  level: 'info' | 'warning' | 'error' | 'debug'
  message: string
  source?: string
}

export const SystemMonitoringTab = () => {
  const [autoRefresh, setAutoRefresh] = useState(false)

  const { data: systemInfo, isLoading: isLoadingInfo, refetch: refetchInfo } = useQuery({
    queryKey: ['admin-system-info'],
    queryFn: async () => {
      try {
        const response = await api.get('/admin/system-info')
        return response.data as SystemInfo
      } catch {
        return null
      }
    },
    refetchInterval: autoRefresh ? 30000 : false,
  })

  // Mock logs - в реальности будет API endpoint
  const mockLogs: LogEntry[] = [
    {
      id: '1',
      timestamp: new Date().toISOString(),
      level: 'info',
      message: 'Система запущена успешно',
      source: 'System',
    },
    {
      id: '2',
      timestamp: new Date(Date.now() - 60000).toISOString(),
      level: 'warning',
      message: 'Высокое использование памяти',
      source: 'Monitoring',
    },
    {
      id: '3',
      timestamp: new Date(Date.now() - 120000).toISOString(),
      level: 'error',
      message: 'Ошибка подключения к внешнему сервису',
      source: 'API',
    },
  ]

  const { data: logs = mockLogs, isLoading: isLoadingLogs } = useQuery({
    queryKey: ['admin-system-logs'],
    queryFn: async () => {
      try {
        // TODO: Implement logs endpoint
        // const response = await api.get('/admin/logs')
        // return response.data
        return mockLogs
      } catch {
        return mockLogs
      }
    },
    refetchInterval: autoRefresh ? 10000 : false,
  })

  const getLogLevelIcon = (level: string) => {
    switch (level) {
      case 'error':
        return <ErrorIcon fontSize="small" color="error" />
      case 'warning':
        return <WarningIcon fontSize="small" color="warning" />
      case 'info':
        return <InfoIcon fontSize="small" color="info" />
      default:
        return <CheckCircleIcon fontSize="small" />
    }
  }

  const getLogLevelColor = (level: string): 'error' | 'warning' | 'info' | 'default' => {
    switch (level) {
      case 'error':
        return 'error'
      case 'warning':
        return 'warning'
      case 'info':
        return 'info'
      default:
        return 'default'
    }
  }

  return (
    <Box>
      <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', mb: 3 }}>
        <Typography variant="h6">Мониторинг системы и логи</Typography>
        <Stack direction="row" spacing={1}>
          <Button
            variant={autoRefresh ? 'contained' : 'outlined'}
            size="small"
            onClick={() => setAutoRefresh(!autoRefresh)}
          >
            Автообновление {autoRefresh ? 'ON' : 'OFF'}
          </Button>
          <Button variant="outlined" startIcon={<RefreshIcon />} onClick={() => {
            refetchInfo()
          }} size="small">
            Обновить
          </Button>
        </Stack>
      </Box>

      <Grid container spacing={3} sx={{ mb: 3 }}>
        {/* System Status */}
        <Grid item xs={12} md={4}>
          <Card>
            <CardContent>
              <Box sx={{ display: 'flex', alignItems: 'center', gap: 1, mb: 2 }}>
                <SpeedIcon color="primary" />
                <Typography variant="h6">Статус системы</Typography>
              </Box>
              {isLoadingInfo ? (
                <LoadingSpinner />
              ) : systemInfo ? (
                <Stack spacing={1}>
                  <Box>
                    <Typography variant="body2" color="text.secondary">
                      Версия
                    </Typography>
                    <Typography variant="h6">{systemInfo.version}</Typography>
                  </Box>
                  <Box>
                    <Typography variant="body2" color="text.secondary">
                      Время работы
                    </Typography>
                    <Typography variant="body1">
                      {Math.floor((systemInfo.server.uptime || 0) / 60)} ч. {systemInfo.server.uptime % 60} мин.
                    </Typography>
                  </Box>
                  <Box>
                    <Typography variant="body2" color="text.secondary">
                      Память
                    </Typography>
                    <Typography variant="body1">{systemInfo.server.memory?.toFixed(0) || 0} MB</Typography>
                  </Box>
                </Stack>
              ) : (
                <Alert severity="warning">Информация недоступна</Alert>
              )}
            </CardContent>
          </Card>
        </Grid>

        {/* Database Status */}
        <Grid item xs={12} md={4}>
          <Card>
            <CardContent>
              <Box sx={{ display: 'flex', alignItems: 'center', gap: 1, mb: 2 }}>
                <StorageIcon color="primary" />
                <Typography variant="h6">База данных</Typography>
              </Box>
              {isLoadingInfo ? (
                <LoadingSpinner />
              ) : systemInfo ? (
                <Stack spacing={1}>
                  <Box>
                    <Typography variant="body2" color="text.secondary">
                      Провайдер
                    </Typography>
                    <Chip label={systemInfo.database.provider || 'PostgreSQL'} size="small" />
                  </Box>
                  <Box>
                    <Typography variant="body2" color="text.secondary">
                      Статус
                    </Typography>
                    <Chip
                      icon={<CheckCircleIcon />}
                      label={systemInfo.database.status || 'Connected'}
                      color="success"
                      size="small"
                    />
                  </Box>
                  <Box>
                    <Typography variant="body2" color="text.secondary">
                      Последний бэкап
                    </Typography>
                    <Typography variant="body2">
                      {systemInfo.database.lastBackup
                        ? format(new Date(systemInfo.database.lastBackup), 'dd.MM.yyyy HH:mm', { locale: ru })
                        : 'Не доступно'}
                    </Typography>
                  </Box>
                </Stack>
              ) : (
                <Alert severity="warning">Информация недоступна</Alert>
              )}
            </CardContent>
          </Card>
        </Grid>

        {/* Statistics */}
        <Grid item xs={12} md={4}>
          <Card>
            <CardContent>
              <Box sx={{ display: 'flex', alignItems: 'center', gap: 1, mb: 2 }}>
                <MemoryIcon color="primary" />
                <Typography variant="h6">Статистика</Typography>
              </Box>
              {isLoadingInfo ? (
                <LoadingSpinner />
              ) : systemInfo ? (
                <Stack spacing={1}>
                  <Box>
                    <Typography variant="body2" color="text.secondary">
                      Пользователи
                    </Typography>
                    <Typography variant="body1">
                      {systemInfo.statistics.activeUsers || 0} / {systemInfo.statistics.totalUsers || 0}
                    </Typography>
                  </Box>
                  <Box>
                    <Typography variant="body2" color="text.secondary">
                      Пациенты
                    </Typography>
                    <Typography variant="body1">{systemInfo.statistics.totalPatients || 0}</Typography>
                  </Box>
                  <Box>
                    <Typography variant="body2" color="text.secondary">
                      Персонал
                    </Typography>
                    <Typography variant="body1">{systemInfo.statistics.totalStaff || 0}</Typography>
                  </Box>
                </Stack>
              ) : (
                <Alert severity="warning">Информация недоступна</Alert>
              )}
            </CardContent>
          </Card>
        </Grid>
      </Grid>

      {/* System Logs */}
      <Paper>
        <Box sx={{ p: 2, borderBottom: 1, borderColor: 'divider' }}>
          <Typography variant="h6">Системные логи</Typography>
        </Box>
        <TableContainer>
          <Table size="small">
            <TableHead>
              <TableRow>
                <TableCell width={50}>Тип</TableCell>
                <TableCell width={180}>Время</TableCell>
                <TableCell>Источник</TableCell>
                <TableCell>Сообщение</TableCell>
              </TableRow>
            </TableHead>
            <TableBody>
              {isLoadingLogs ? (
                <TableRow>
                  <TableCell colSpan={4} align="center">
                    <LoadingSpinner />
                  </TableCell>
                </TableRow>
              ) : logs.length === 0 ? (
                <TableRow>
                  <TableCell colSpan={4} align="center">
                    <Typography variant="body2" color="text.secondary" sx={{ py: 3 }}>
                      Логи отсутствуют
                    </Typography>
                  </TableCell>
                </TableRow>
              ) : (
                logs.map((log: LogEntry) => (
                  <TableRow key={log.id} hover>
                    <TableCell>{getLogLevelIcon(log.level)}</TableCell>
                    <TableCell>
                      <Typography variant="caption">
                        {format(new Date(log.timestamp), 'dd.MM.yyyy HH:mm:ss', { locale: ru })}
                      </Typography>
                    </TableCell>
                    <TableCell>
                      <Chip label={log.source || 'System'} size="small" variant="outlined" />
                    </TableCell>
                    <TableCell>
                      <Typography variant="body2" color={getLogLevelColor(log.level) + '.main'}>
                        {log.message}
                      </Typography>
                    </TableCell>
                  </TableRow>
                ))
              )}
            </TableBody>
          </Table>
        </TableContainer>
      </Paper>

      {logs.length === 0 && (
        <Alert severity="info" sx={{ mt: 2 }}>
          Системные логи будут отображаться здесь после реализации соответствующего API endpoint.
        </Alert>
      )}
    </Box>
  )
}


