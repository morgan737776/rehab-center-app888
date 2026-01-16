import { useState } from 'react'
import {
  Box,
  Button,
  Card,
  CardContent,
  Chip,
  Dialog,
  DialogActions,
  DialogContent,
  DialogTitle,
  Grid,
  IconButton,
  LinearProgress,
  Paper,
  Stack,
  Table,
  TableBody,
  TableCell,
  TableContainer,
  TableHead,
  TableRow,
  TextField,
  Tooltip,
  Typography,
  Alert,
  Switch,
  FormControlLabel,
  MenuItem,
  Select,
  FormControl,
  InputLabel,
} from '@mui/material'
import {
  useQuery,
  useMutation,
  useQueryClient,
} from '@tanstack/react-query'
import { api } from '@/services/api'
import { toast } from '../common/Toast'
import BackupIcon from '@mui/icons-material/Backup'
import DeleteIcon from '@mui/icons-material/Delete'
import DownloadIcon from '@mui/icons-material/Download'
import RestoreIcon from '@mui/icons-material/Restore'
import AddIcon from '@mui/icons-material/Add'
import RefreshIcon from '@mui/icons-material/Refresh'
import SettingsIcon from '@mui/icons-material/Settings'
import CheckCircleIcon from '@mui/icons-material/CheckCircle'
import ErrorIcon from '@mui/icons-material/Error'
import { format } from 'date-fns'
import { ru } from 'date-fns/locale'

interface BackupInfo {
  fileName: string
  filePath: string
  fileSizeBytes: number
  createdAt: string
  description?: string
  status: 'InProgress' | 'Completed' | 'Failed' | 'Restoring' | 0 | 1 | 2 | 3
  errorMessage?: string
}

interface BackupSettings {
  isEnabled: boolean
  schedule: string
  retentionDays: number
  backupDirectory: string
  compressBackups: boolean
  maxBackups: number
  lastBackupTime?: string
  nextBackupTime?: string
}

interface BackupStatistics {
  totalBackups: number
  totalSizeBytes: number
  successfulBackups: number
  failedBackups: number
  lastBackupTime?: string
  lastSuccessfulBackupTime?: string
  averageBackupSizeBytes: number
  averageBackupDuration?: string
}

export const BackupManagementTab = () => {
  const queryClient = useQueryClient()
  const [createDialogOpen, setCreateDialogOpen] = useState(false)
  const [restoreDialogOpen, setRestoreDialogOpen] = useState(false)
  const [settingsDialogOpen, setSettingsDialogOpen] = useState(false)
  const [backupDescription, setBackupDescription] = useState('')
  const [selectedBackup, setSelectedBackup] = useState<BackupInfo | null>(null)
  const [isCreating, setIsCreating] = useState(false)

  // Получение списка бэкапов
  const { data: backups = [], isLoading: backupsLoading, refetch: refetchBackups } = useQuery<BackupInfo[]>({
    queryKey: ['backups'],
    queryFn: async () => {
      const response = await api.get('/admin/backups')
      return response.data
    },
    refetchInterval: 5000, // Обновление каждые 5 секунд
  })

  // Получение статистики
  const { data: statistics } = useQuery<BackupStatistics>({
    queryKey: ['backup-statistics'],
    queryFn: async () => {
      const response = await api.get('/admin/backups/statistics')
      return response.data
    },
  })

  // Получение настроек
  const { data: settings, refetch: refetchSettings } = useQuery<BackupSettings>({
    queryKey: ['backup-settings'],
    queryFn: async () => {
      const response = await api.get('/admin/backups/settings')
      return response.data
    },
  })

  // Создание бэкапа
  const createBackupMutation = useMutation({
    mutationFn: async (description?: string) => {
      setIsCreating(true)
      // Увеличиваем таймаут до 30 минут для создания резервной копии
      const response = await api.post('/admin/backups', { description }, {
        timeout: 1800000, // 30 минут
      })
      return response.data
    },
    onSuccess: (data) => {
      toast.success(data?.message || 'Резервная копия создана успешно!')
      setCreateDialogOpen(false)
      setBackupDescription('')
      setIsCreating(false)
      // Обновляем список резервных копий
      queryClient.invalidateQueries({ queryKey: ['backups'] })
      queryClient.invalidateQueries({ queryKey: ['backup-statistics'] })
    },
    onError: (error: any) => {
      const errorMessage = error?.response?.data?.message || 
                          error?.response?.data?.error || 
                          error?.message || 
                          'Ошибка при создании резервной копии'
      toast.error(errorMessage)
      setIsCreating(false)
      
      // Если таймаут, показываем дополнительную информацию
      if (error?.code === 'ECONNABORTED' || error?.message?.includes('timeout')) {
        toast.error('Создание резервной копии заняло слишком много времени. Попробуйте позже или уменьшите объем данных.')
      }
    },
  })

  // Удаление бэкапа
  const deleteBackupMutation = useMutation({
    mutationFn: async (fileName: string) => {
      await api.delete(`/admin/backups/${encodeURIComponent(fileName)}`)
    },
    onSuccess: () => {
      toast.success('Резервная копия удалена')
      queryClient.invalidateQueries({ queryKey: ['backups'] })
      queryClient.invalidateQueries({ queryKey: ['backup-statistics'] })
    },
    onError: (error: any) => {
      toast.error(error?.response?.data?.message || 'Ошибка при удалении резервной копии')
    },
  })

  // Восстановление
  const restoreBackupMutation = useMutation({
    mutationFn: async (fileName: string) => {
      // Выполняем запрос с увеличенным таймаутом (восстановление может занять время)
      const response = await api.post(`/admin/backups/${encodeURIComponent(fileName)}/restore`, {}, {
        timeout: 300000, // 5 минут для восстановления
      })
      return response.data
    },
    onSuccess: () => {
      toast.success('База данных успешно восстановлена. Система пересоздана с нуля.')
      setRestoreDialogOpen(false)
      setSelectedBackup(null)
      // Обновляем список бэкапов и статистику
      queryClient.invalidateQueries({ queryKey: ['backups'] })
      queryClient.invalidateQueries({ queryKey: ['backup-statistics'] })
      // Обновляем другие данные, так как БД была восстановлена
      setTimeout(() => {
        queryClient.invalidateQueries()
        // Перезагружаем страницу для обновления всех данных
        window.location.reload()
      }, 2000)
    },
    onError: (error: any) => {
      const errorMessage = error?.response?.data?.message || 
                          error?.response?.data?.error || 
                          error?.message || 
                          'Ошибка при восстановлении базы данных'
      toast.error(`Ошибка восстановления: ${errorMessage}`)
    },
  })

  // Обновление настроек
  const updateSettingsMutation = useMutation({
    mutationFn: async (newSettings: BackupSettings) => {
      await api.put('/admin/backups/settings', newSettings)
    },
    onSuccess: () => {
      toast.success('Настройки обновлены')
      setSettingsDialogOpen(false)
      queryClient.invalidateQueries({ queryKey: ['backup-settings'] })
    },
    onError: (error: any) => {
      toast.error(error?.response?.data?.message || 'Ошибка при обновлении настроек')
    },
  })

  const handleCreateBackup = () => {
    createBackupMutation.mutate(backupDescription || undefined)
  }

  const handleDeleteBackup = (backup: BackupInfo) => {
    if (window.confirm(`Удалить резервную копию "${backup.fileName}"?`)) {
      deleteBackupMutation.mutate(backup.fileName)
    }
  }

  const handleRestoreBackup = (backup: BackupInfo) => {
    if (window.confirm(`ВНИМАНИЕ! Восстановление базы данных из резервной копии "${backup.fileName}" приведет к потере всех текущих данных. Продолжить?`)) {
      setSelectedBackup(backup)
      setRestoreDialogOpen(true)
    }
  }

  const handleConfirmRestore = () => {
    if (selectedBackup) {
      restoreBackupMutation.mutate(selectedBackup.fileName)
    }
  }

  const handleDownloadBackup = async (fileName: string) => {
    try {
      const response = await api.get(`/admin/backups/${encodeURIComponent(fileName)}/download`, {
        responseType: 'blob',
      })
      
      const url = window.URL.createObjectURL(new Blob([response.data]))
      const link = document.createElement('a')
      link.href = url
      link.setAttribute('download', fileName)
      document.body.appendChild(link)
      link.click()
      link.remove()
      window.URL.revokeObjectURL(url)
    } catch (error: any) {
      toast.error(error?.response?.data?.message || 'Ошибка при скачивании резервной копии')
    }
  }

  const formatFileSize = (bytes: number) => {
    if (bytes === 0) return '0 B'
    const k = 1024
    const sizes = ['B', 'KB', 'MB', 'GB']
    const i = Math.floor(Math.log(bytes) / Math.log(k))
    return `${(bytes / Math.pow(k, i)).toFixed(2)} ${sizes[i]}`
  }

  // Проверка статуса бэкапа (поддержка как строк, так и чисел)
  const isBackupCompleted = (status: BackupInfo['status']): boolean => {
    if (typeof status === 'string') {
      return status === 'Completed'
    }
    // Если статус число: 0=InProgress, 1=Completed, 2=Failed, 3=Restoring
    return status === 1
  }

  // Получение статуса как строки для отображения
  const getStatusLabel = (status: BackupInfo['status']): string => {
    if (typeof status === 'string') {
      switch (status) {
        case 'Completed': return 'Завершено'
        case 'Failed': return 'Ошибка'
        case 'InProgress': return 'В процессе'
        case 'Restoring': return 'Восстановление'
        default: return status
      }
    }
    // Если статус число
    switch (status) {
      case 1: return 'Завершено'
      case 2: return 'Ошибка'
      case 0: return 'В процессе'
      case 3: return 'Восстановление'
      default: return 'Неизвестно'
    }
  }

  // Получение цвета статуса
  const getStatusColor = (status: BackupInfo['status']): 'success' | 'error' | 'info' => {
    if (typeof status === 'string') {
      if (status === 'Completed') return 'success'
      if (status === 'Failed') return 'error'
      return 'info'
    }
    // Если статус число
    if (status === 1) return 'success'
    if (status === 2) return 'error'
    return 'info'
  }

  const [localSettings, setLocalSettings] = useState<BackupSettings | null>(null)

  const handleOpenSettings = () => {
    setLocalSettings(settings || null)
    setSettingsDialogOpen(true)
  }

  const handleSaveSettings = () => {
    if (localSettings) {
      updateSettingsMutation.mutate(localSettings)
    }
  }

  return (
    <Box>
      {/* Статистика */}
      <Grid container spacing={2} sx={{ mb: 3 }}>
        <Grid item xs={12} md={3}>
          <Card>
            <CardContent>
              <Typography color="text.secondary" gutterBottom variant="body2">
                Всего копий
              </Typography>
              <Typography variant="h4">
                {statistics?.totalBackups || 0}
              </Typography>
            </CardContent>
          </Card>
        </Grid>
        <Grid item xs={12} md={3}>
          <Card>
            <CardContent>
              <Typography color="text.secondary" gutterBottom variant="body2">
                Общий размер
              </Typography>
              <Typography variant="h4">
                {formatFileSize(statistics?.totalSizeBytes || 0)}
              </Typography>
            </CardContent>
          </Card>
        </Grid>
        <Grid item xs={12} md={3}>
          <Card>
            <CardContent>
              <Typography color="text.secondary" gutterBottom variant="body2">
                Успешных
              </Typography>
              <Typography variant="h4" color="success.main">
                {statistics?.successfulBackups || 0}
              </Typography>
            </CardContent>
          </Card>
        </Grid>
        <Grid item xs={12} md={3}>
          <Card>
            <CardContent>
              <Typography color="text.secondary" gutterBottom variant="body2">
                Последний бэкап
              </Typography>
              <Typography variant="body1">
                {statistics?.lastBackupTime
                  ? format(new Date(statistics.lastBackupTime), 'dd.MM.yyyy HH:mm', { locale: ru })
                  : 'Нет'}
              </Typography>
            </CardContent>
          </Card>
        </Grid>
      </Grid>

      {/* Действия */}
      <Stack direction="row" spacing={2} sx={{ mb: 3 }}>
        <Button
          variant="contained"
          startIcon={<AddIcon />}
          onClick={() => setCreateDialogOpen(true)}
          disabled={isCreating}
        >
          Создать резервную копию
        </Button>
        <Button
          variant="outlined"
          startIcon={<SettingsIcon />}
          onClick={handleOpenSettings}
        >
          Настройки
        </Button>
        <Button
          variant="outlined"
          startIcon={<RefreshIcon />}
          onClick={() => {
            refetchBackups()
            queryClient.invalidateQueries({ queryKey: ['backup-statistics'] })
          }}
        >
          Обновить
        </Button>
      </Stack>

      {isCreating && (
        <Alert severity="info" sx={{ mb: 2 }}>
          <LinearProgress sx={{ mt: 1 }} />
          Создание резервной копии...
        </Alert>
      )}

      {/* Таблица бэкапов */}
      <TableContainer component={Paper}>
        <Table>
          <TableHead>
            <TableRow>
              <TableCell>Имя файла</TableCell>
              <TableCell>Дата создания</TableCell>
              <TableCell>Размер</TableCell>
              <TableCell>Описание</TableCell>
              <TableCell>Статус</TableCell>
              <TableCell align="right">Действия</TableCell>
            </TableRow>
          </TableHead>
          <TableBody>
            {backupsLoading ? (
              <TableRow>
                <TableCell colSpan={6} align="center">
                  <LinearProgress />
                </TableCell>
              </TableRow>
            ) : backups.length === 0 ? (
              <TableRow>
                <TableCell colSpan={6} align="center">
                  <Typography color="text.secondary">
                    Резервные копии не найдены
                  </Typography>
                </TableCell>
              </TableRow>
            ) : (
              backups.map((backup) => (
                <TableRow key={backup.fileName} hover>
                  <TableCell>
                    <Typography variant="body2" fontWeight="medium">
                      {backup.fileName}
                    </Typography>
                  </TableCell>
                  <TableCell>
                    {format(new Date(backup.createdAt), 'dd.MM.yyyy HH:mm:ss', { locale: ru })}
                  </TableCell>
                  <TableCell>{formatFileSize(backup.fileSizeBytes)}</TableCell>
                  <TableCell>
                    {backup.description || '-'}
                  </TableCell>
                  <TableCell>
                    <Chip
                      icon={
                        isBackupCompleted(backup.status) ? (
                          <CheckCircleIcon />
                        ) : (typeof backup.status === 'string' ? backup.status === 'Failed' : backup.status === 2) ? (
                          <ErrorIcon />
                        ) : (
                          <BackupIcon />
                        )
                      }
                      label={getStatusLabel(backup.status)}
                      color={getStatusColor(backup.status)}
                      size="small"
                    />
                  </TableCell>
                  <TableCell align="right">
                    <Stack direction="row" spacing={1} justifyContent="flex-end">
                      <Tooltip title="Скачать">
                        <IconButton
                          size="small"
                          onClick={() => handleDownloadBackup(backup.fileName)}
                          disabled={!isBackupCompleted(backup.status)}
                        >
                          <DownloadIcon fontSize="small" />
                        </IconButton>
                      </Tooltip>
                      <Tooltip title="Восстановить">
                        <IconButton
                          size="small"
                          color="primary"
                          onClick={() => handleRestoreBackup(backup)}
                          disabled={!isBackupCompleted(backup.status)}
                        >
                          <RestoreIcon fontSize="small" />
                        </IconButton>
                      </Tooltip>
                      <Tooltip title="Удалить">
                        <IconButton
                          size="small"
                          color="error"
                          onClick={() => handleDeleteBackup(backup)}
                        >
                          <DeleteIcon fontSize="small" />
                        </IconButton>
                      </Tooltip>
                    </Stack>
                  </TableCell>
                </TableRow>
              ))
            )}
          </TableBody>
        </Table>
      </TableContainer>

      {/* Диалог создания бэкапа */}
      <Dialog open={createDialogOpen} onClose={() => setCreateDialogOpen(false)} maxWidth="sm" fullWidth>
        <DialogTitle>Создать резервную копию</DialogTitle>
        <DialogContent>
          <TextField
            fullWidth
            label="Описание (необязательно)"
            value={backupDescription}
            onChange={(e) => setBackupDescription(e.target.value)}
            margin="normal"
            multiline
            rows={3}
            placeholder="Введите описание резервной копии..."
          />
        </DialogContent>
        <DialogActions>
          <Button onClick={() => setCreateDialogOpen(false)}>Отмена</Button>
          <Button
            variant="contained"
            onClick={handleCreateBackup}
            disabled={createBackupMutation.isPending}
          >
            Создать
          </Button>
        </DialogActions>
      </Dialog>

      {/* Диалог восстановления */}
      <Dialog 
        open={restoreDialogOpen} 
        onClose={() => !restoreBackupMutation.isPending && setRestoreDialogOpen(false)} 
        maxWidth="sm" 
        fullWidth
        disableEscapeKeyDown={restoreBackupMutation.isPending}
      >
        <DialogTitle>Восстановление базы данных</DialogTitle>
        <DialogContent>
          {restoreBackupMutation.isPending && (
            <Alert severity="info" sx={{ mb: 2 }}>
              <LinearProgress sx={{ mt: 1, mb: 1 }} />
              <Typography variant="body2">
                Выполняется полное восстановление системы:
              </Typography>
              <Typography variant="body2" component="ul" sx={{ mt: 1, pl: 2 }}>
                <li>Завершение активных соединений</li>
                <li>Удаление существующей БД</li>
                <li>Создание новой БД с UTF-8</li>
                <li>Импорт данных из резервной копии</li>
                <li>Добавление необходимых колонок</li>
                <li>Восстановление загруженных файлов</li>
              </Typography>
              <Typography variant="body2" sx={{ mt: 1, fontWeight: 'bold' }}>
                Это может занять несколько минут. Пожалуйста, не закрывайте страницу.
              </Typography>
            </Alert>
          )}
          <Alert severity="warning" sx={{ mb: 2 }}>
            ВНИМАНИЕ! Восстановление базы данных приведет к полной замене всех текущих данных данными из резервной копии.
            <br />
            <strong>Это действие необратимо!</strong>
            <br />
            Система будет полностью пересоздана с нуля.
          </Alert>
          {selectedBackup && (
            <Box>
              <Typography variant="body2" color="text.secondary" gutterBottom>
                <strong>Файл:</strong> {selectedBackup.fileName}
              </Typography>
              <Typography variant="body2" color="text.secondary" gutterBottom>
                <strong>Дата создания:</strong> {format(new Date(selectedBackup.createdAt), 'dd.MM.yyyy HH:mm:ss', { locale: ru })}
              </Typography>
              <Typography variant="body2" color="text.secondary" gutterBottom>
                <strong>Размер:</strong> {formatFileSize(selectedBackup.fileSizeBytes)}
              </Typography>
              {selectedBackup.description && (
                <Typography variant="body2" color="text.secondary" sx={{ mt: 1 }}>
                  <strong>Описание:</strong> {selectedBackup.description}
                </Typography>
              )}
            </Box>
          )}
        </DialogContent>
        <DialogActions>
          <Button 
            onClick={() => setRestoreDialogOpen(false)}
            disabled={restoreBackupMutation.isPending}
          >
            Отмена
          </Button>
          <Button
            variant="contained"
            color="error"
            onClick={handleConfirmRestore}
            disabled={restoreBackupMutation.isPending}
            startIcon={restoreBackupMutation.isPending ? <BackupIcon /> : <RestoreIcon />}
          >
            {restoreBackupMutation.isPending ? 'Восстановление...' : 'Подтвердить восстановление'}
          </Button>
        </DialogActions>
      </Dialog>

      {/* Диалог настроек */}
      <Dialog open={settingsDialogOpen} onClose={() => setSettingsDialogOpen(false)} maxWidth="md" fullWidth>
        <DialogTitle>Настройки резервного копирования</DialogTitle>
        <DialogContent>
          {localSettings && (
            <Stack spacing={3} sx={{ mt: 1 }}>
              <FormControlLabel
                control={
                  <Switch
                    checked={localSettings.isEnabled}
                    onChange={(e) => setLocalSettings({ ...localSettings, isEnabled: e.target.checked })}
                  />
                }
                label="Включить автоматическое резервное копирование"
              />
              <FormControl fullWidth>
                <InputLabel>Расписание (Cron)</InputLabel>
                <Select
                  value={localSettings.schedule}
                  onChange={(e) => setLocalSettings({ ...localSettings, schedule: e.target.value })}
                  label="Расписание (Cron)"
                >
                  <MenuItem value="0 2 * * *">Ежедневно в 2:00</MenuItem>
                  <MenuItem value="0 2 * * 0">Еженедельно (воскресенье в 2:00)</MenuItem>
                  <MenuItem value="0 2 1 * *">Ежемесячно (1-го числа в 2:00)</MenuItem>
                  <MenuItem value="0 */6 * * *">Каждые 6 часов</MenuItem>
                  <MenuItem value="0 */12 * * *">Каждые 12 часов</MenuItem>
                </Select>
              </FormControl>
              <TextField
                fullWidth
                label="Хранить копии (дней)"
                type="number"
                value={localSettings.retentionDays}
                onChange={(e) => setLocalSettings({ ...localSettings, retentionDays: parseInt(e.target.value) || 30 })}
              />
              <TextField
                fullWidth
                label="Максимальное количество копий"
                type="number"
                value={localSettings.maxBackups}
                onChange={(e) => setLocalSettings({ ...localSettings, maxBackups: parseInt(e.target.value) || 100 })}
              />
              <FormControlLabel
                control={
                  <Switch
                    checked={localSettings.compressBackups}
                    onChange={(e) => setLocalSettings({ ...localSettings, compressBackups: e.target.checked })}
                  />
                }
                label="Сжимать резервные копии (GZIP)"
              />
              <TextField
                fullWidth
                label="Директория для бэкапов"
                value={localSettings.backupDirectory}
                onChange={(e) => setLocalSettings({ ...localSettings, backupDirectory: e.target.value })}
                disabled
              />
            </Stack>
          )}
        </DialogContent>
        <DialogActions>
          <Button onClick={() => setSettingsDialogOpen(false)}>Отмена</Button>
          <Button
            variant="contained"
            onClick={handleSaveSettings}
            disabled={updateSettingsMutation.isPending}
          >
            Сохранить
          </Button>
        </DialogActions>
      </Dialog>
    </Box>
  )
}

