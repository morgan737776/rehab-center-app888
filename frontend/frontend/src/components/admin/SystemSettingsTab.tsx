import { useState } from 'react'
import {
  Box,
  Typography,
  Card,
  CardContent,
  Grid,
  TextField,
  Switch,
  FormControlLabel,
  Button,
  Alert,
  Stack,
  Paper,
  Chip,
} from '@mui/material'
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query'
import { api } from '@/services/api'
import SaveIcon from '@mui/icons-material/Save'
import RefreshIcon from '@mui/icons-material/Refresh'
import SecurityIcon from '@mui/icons-material/Security'
import NotificationsIcon from '@mui/icons-material/Notifications'
import SettingsIcon from '@mui/icons-material/Settings'
import StorageIcon from '@mui/icons-material/Storage'
import EmailIcon from '@mui/icons-material/Email'

interface SystemSettings {
  emailNotifications: boolean
  pushNotifications: boolean
  smsNotifications: boolean
  language: string
  theme: string
  timezone: string
  dateFormat: string
  minPasswordLength: number
  tokenExpiryMinutes: number
  maxLoginAttempts: number
  sessionTimeoutMinutes: number
}

export const SystemSettingsTab = () => {
  const queryClient = useQueryClient()
  const [settings, setSettings] = useState<SystemSettings>({
    emailNotifications: true,
    pushNotifications: true,
    smsNotifications: false,
    language: 'ru',
    theme: 'light',
    timezone: 'Europe/Moscow',
    dateFormat: 'dd.MM.yyyy',
    minPasswordLength: 8,
    tokenExpiryMinutes: 60,
    maxLoginAttempts: 5,
    sessionTimeoutMinutes: 30,
  })

  const { data: currentSettings, isLoading } = useQuery({
    queryKey: ['admin-settings'],
    queryFn: async () => {
      try {
        const response = await api.get('/auth/settings')
        return response.data
      } catch {
        return settings
      }
    },
  })

  const updateSettingsMutation = useMutation({
    mutationFn: async (newSettings: SystemSettings) => {
      await api.put('/auth/settings', newSettings)
    },
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['admin-settings'] })
      alert('Настройки сохранены')
    },
  })

  const handleSave = () => {
    updateSettingsMutation.mutate(settings)
  }

  const handleReset = () => {
    if (currentSettings) {
      setSettings(currentSettings as SystemSettings)
    }
  }

  if (isLoading) {
    return <Box>Загрузка...</Box>
  }

  return (
    <Box>
      <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', mb: 3 }}>
        <Typography variant="h6">Настройки системы</Typography>
        <Stack direction="row" spacing={1}>
          <Button variant="outlined" startIcon={<RefreshIcon />} onClick={handleReset}>
            Сбросить
          </Button>
          <Button variant="contained" startIcon={<SaveIcon />} onClick={handleSave}>
            Сохранить
          </Button>
        </Stack>
      </Box>

      <Grid container spacing={3}>
        {/* Notifications */}
        <Grid item xs={12} md={6}>
          <Card>
            <CardContent>
              <Box sx={{ display: 'flex', alignItems: 'center', gap: 1, mb: 2 }}>
                <NotificationsIcon color="primary" />
                <Typography variant="h6">Уведомления</Typography>
              </Box>
              <Stack spacing={2}>
                <FormControlLabel
                  control={
                    <Switch
                      checked={settings.emailNotifications}
                      onChange={(e) => setSettings((prev) => ({ ...prev, emailNotifications: e.target.checked }))}
                    />
                  }
                  label="Email уведомления"
                />
                <FormControlLabel
                  control={
                    <Switch
                      checked={settings.pushNotifications}
                      onChange={(e) => setSettings((prev) => ({ ...prev, pushNotifications: e.target.checked }))}
                    />
                  }
                  label="Push уведомления"
                />
                <FormControlLabel
                  control={
                    <Switch
                      checked={settings.smsNotifications}
                      onChange={(e) => setSettings((prev) => ({ ...prev, smsNotifications: e.target.checked }))}
                    />
                  }
                  label="SMS уведомления"
                />
              </Stack>
            </CardContent>
          </Card>
        </Grid>

        {/* Security */}
        <Grid item xs={12} md={6}>
          <Card>
            <CardContent>
              <Box sx={{ display: 'flex', alignItems: 'center', gap: 1, mb: 2 }}>
                <SecurityIcon color="primary" />
                <Typography variant="h6">Безопасность</Typography>
              </Box>
              <Stack spacing={2}>
                <TextField
                  fullWidth
                  label="Минимальная длина пароля"
                  type="number"
                  value={settings.minPasswordLength}
                  onChange={(e) =>
                    setSettings((prev) => ({ ...prev, minPasswordLength: parseInt(e.target.value) || 8 }))
                  }
                  size="small"
                />
                <TextField
                  fullWidth
                  label="Срок действия токена (минут)"
                  type="number"
                  value={settings.tokenExpiryMinutes}
                  onChange={(e) =>
                    setSettings((prev) => ({ ...prev, tokenExpiryMinutes: parseInt(e.target.value) || 60 }))
                  }
                  size="small"
                />
                <TextField
                  fullWidth
                  label="Максимум попыток входа"
                  type="number"
                  value={settings.maxLoginAttempts}
                  onChange={(e) =>
                    setSettings((prev) => ({ ...prev, maxLoginAttempts: parseInt(e.target.value) || 5 }))
                  }
                  size="small"
                />
                <TextField
                  fullWidth
                  label="Таймаут сессии (минут)"
                  type="number"
                  value={settings.sessionTimeoutMinutes}
                  onChange={(e) =>
                    setSettings((prev) => ({ ...prev, sessionTimeoutMinutes: parseInt(e.target.value) || 30 }))
                  }
                  size="small"
                />
              </Stack>
            </CardContent>
          </Card>
        </Grid>

        {/* Regional */}
        <Grid item xs={12} md={6}>
          <Card>
            <CardContent>
              <Box sx={{ display: 'flex', alignItems: 'center', gap: 1, mb: 2 }}>
                <SettingsIcon color="primary" />
                <Typography variant="h6">Региональные настройки</Typography>
              </Box>
              <Stack spacing={2}>
                <TextField
                  fullWidth
                  select
                  label="Язык"
                  value={settings.language}
                  onChange={(e) => setSettings((prev) => ({ ...prev, language: e.target.value }))}
                  size="small"
                  SelectProps={{ native: true }}
                >
                  <option value="ru">Русский</option>
                  <option value="en">English</option>
                </TextField>
                <TextField
                  fullWidth
                  label="Часовой пояс"
                  value={settings.timezone}
                  onChange={(e) => setSettings((prev) => ({ ...prev, timezone: e.target.value }))}
                  size="small"
                />
                <TextField
                  fullWidth
                  label="Формат даты"
                  value={settings.dateFormat}
                  onChange={(e) => setSettings((prev) => ({ ...prev, dateFormat: e.target.value }))}
                  size="small"
                  helperText="Примеры: dd.MM.yyyy, MM/dd/yyyy"
                />
              </Stack>
            </CardContent>
          </Card>
        </Grid>

        {/* Database */}
        <Grid item xs={12} md={6}>
          <Card>
            <CardContent>
              <Box sx={{ display: 'flex', alignItems: 'center', gap: 1, mb: 2 }}>
                <StorageIcon color="primary" />
                <Typography variant="h6">База данных</Typography>
              </Box>
              <Stack spacing={2}>
                <Paper variant="outlined" sx={{ p: 2 }}>
                  <Typography variant="body2" color="text.secondary" gutterBottom>
                    Тип БД
                  </Typography>
                  <Chip label="PostgreSQL" color="primary" />
                </Paper>
                <Paper variant="outlined" sx={{ p: 2 }}>
                  <Typography variant="body2" color="text.secondary" gutterBottom>
                    Статус
                  </Typography>
                  <Chip label="Подключена" color="success" />
                </Paper>
                <Button variant="outlined" size="small" fullWidth>
                  Тест подключения
                </Button>
              </Stack>
            </CardContent>
          </Card>
        </Grid>

        {/* Email Settings */}
        <Grid item xs={12}>
          <Card>
            <CardContent>
              <Box sx={{ display: 'flex', alignItems: 'center', gap: 1, mb: 2 }}>
                <EmailIcon color="primary" />
                <Typography variant="h6">Настройки Email</Typography>
              </Box>
              <Grid container spacing={2}>
                <Grid item xs={12} md={6}>
                  <TextField fullWidth label="SMTP сервер" defaultValue="smtp.example.com" size="small" disabled />
                </Grid>
                <Grid item xs={12} md={6}>
                  <TextField fullWidth label="Порт" type="number" defaultValue="587" size="small" disabled />
                </Grid>
                <Grid item xs={12} md={6}>
                  <TextField fullWidth label="Email отправителя" defaultValue="noreply@rehabcenter.com" size="small" disabled />
                </Grid>
                <Grid item xs={12} md={6}>
                  <Button variant="outlined" size="small" fullWidth sx={{ mt: 1 }}>
                    Тест отправки
                  </Button>
                </Grid>
              </Grid>
              <Alert severity="info" sx={{ mt: 2 }}>
                Настройки Email настраиваются в конфигурации сервера
              </Alert>
            </CardContent>
          </Card>
        </Grid>
      </Grid>
    </Box>
  )
}

