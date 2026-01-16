import { useState } from 'react'
import {
  Box,
  Typography,
  Tabs,
  Tab,
  Card,
  CardContent,
  TextField,
  Button,
  Switch,
  FormControlLabel,
  Grid,
  Select,
  MenuItem,
  FormControl,
  InputLabel,
  Alert,
  Stack,
  Divider,
} from '@mui/material'
import SaveIcon from '@mui/icons-material/Save'
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query'
import { api } from '@/services/api'
import { MfaSettings } from '@/components/settings/MfaSettings'
import { ThemeSwitcher } from '@/components/common/ThemeSwitcher'

interface TabPanelProps {
  children?: React.ReactNode
  index: number
  value: number
}

function TabPanel(props: TabPanelProps) {
  const { children, value, index, ...other } = props

  return (
    <div
      role="tabpanel"
      hidden={value !== index}
      id={`settings-tabpanel-${index}`}
      aria-labelledby={`settings-tab-${index}`}
      {...other}
    >
      {value === index && <Box sx={{ p: 3 }}>{children}</Box>}
    </div>
  )
}

const SettingsPage = () => {
  const [tabValue, setTabValue] = useState(0)
  const queryClient = useQueryClient()

  const { data: settings, isLoading } = useQuery({
    queryKey: ['user-settings'],
    queryFn: async () => {
      const response = await api.get('/auth/settings')
      return response.data
    },
  })

  const updateSettingsMutation = useMutation({
    mutationFn: async (newSettings: any) => {
      const response = await api.put('/auth/settings', newSettings)
      return response.data
    },
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['user-settings'] })
    },
  })

  const handleSave = () => {
    if (settings) {
      updateSettingsMutation.mutate(settings)
    }
  }

  if (isLoading) return <Box>Загрузка...</Box>

  return (
    <Box>
      <Typography variant="h4" gutterBottom>
        Настройки системы
      </Typography>

      <Box sx={{ borderBottom: 1, borderColor: 'divider', mb: 3 }}>
        <Tabs value={tabValue} onChange={(_, newValue) => setTabValue(newValue)}>
          <Tab label="Уведомления" />
          <Tab label="Региональные" />
          <Tab label="Внешний вид" />
          <Tab label="Безопасность" />
          <Tab label="Интеграции" />
          <Tab label="Шаблоны документов" />
        </Tabs>
      </Box>

      <TabPanel value={tabValue} index={0}>
        <Card>
          <CardContent>
            <Typography variant="h6" gutterBottom>
              Настройки уведомлений
            </Typography>
            <Grid container spacing={2}>
              <Grid item xs={12}>
                <FormControlLabel
                  control={<Switch checked={settings?.emailNotifications ?? true} />}
                  label="Email уведомления"
                />
              </Grid>
              <Grid item xs={12}>
                <FormControlLabel
                  control={<Switch checked={settings?.pushNotifications ?? true} />}
                  label="Push уведомления"
                />
              </Grid>
              <Grid item xs={12}>
                <FormControlLabel
                  control={<Switch checked={settings?.smsNotifications ?? false} />}
                  label="SMS уведомления"
                />
              </Grid>
              <Grid item xs={12}>
                <FormControlLabel
                  control={<Switch checked={settings?.notificationSound ?? true} />}
                  label="Звук уведомлений"
                />
              </Grid>
              <Grid item xs={12}>
                <FormControl>
                  <InputLabel>Частота email-дайджеста</InputLabel>
                  <Select
                    value={settings?.notificationEmailFrequency ?? 'daily'}
                    label="Частота email-дайджеста"
                  >
                    <MenuItem value="never">Никогда</MenuItem>
                    <MenuItem value="daily">Ежедневно</MenuItem>
                    <MenuItem value="weekly">Еженедельно</MenuItem>
                  </Select>
                </FormControl>
              </Grid>
            </Grid>
          </CardContent>
        </Card>
      </TabPanel>

      <TabPanel value={tabValue} index={1}>
        <Card>
          <CardContent>
            <Typography variant="h6" gutterBottom>
              Региональные настройки
            </Typography>
            <Grid container spacing={2}>
              <Grid item xs={12} md={6}>
                <FormControl fullWidth>
                  <InputLabel>Язык</InputLabel>
                  <Select value={settings?.language ?? 'ru'} label="Язык">
                    <MenuItem value="ru">Русский</MenuItem>
                    <MenuItem value="en">English</MenuItem>
                  </Select>
                </FormControl>
              </Grid>
              <Grid item xs={12} md={6}>
                <FormControl fullWidth>
                  <InputLabel>Часовой пояс</InputLabel>
                  <Select value={settings?.timezone ?? 'Europe/Moscow'} label="Часовой пояс">
                    <MenuItem value="Europe/Moscow">Москва (UTC+3)</MenuItem>
                    <MenuItem value="Europe/Kiev">Киев (UTC+2)</MenuItem>
                  </Select>
                </FormControl>
              </Grid>
              <Grid item xs={12} md={6}>
                <TextField
                  fullWidth
                  label="Формат даты"
                  value={settings?.dateFormat ?? 'dd.MM.yyyy'}
                  helperText="Пример: dd.MM.yyyy"
                />
              </Grid>
              <Grid item xs={12} md={6}>
                <FormControl fullWidth>
                  <InputLabel>Формат времени</InputLabel>
                  <Select value={settings?.timeFormat ?? '24'} label="Формат времени">
                    <MenuItem value="12">12 часов</MenuItem>
                    <MenuItem value="24">24 часа</MenuItem>
                  </Select>
                </FormControl>
              </Grid>
            </Grid>
          </CardContent>
        </Card>
      </TabPanel>

      <TabPanel value={tabValue} index={2}>
        <Card>
          <CardContent>
            <Typography variant="h6" gutterBottom>
              Внешний вид
            </Typography>
            <Grid container spacing={3}>
              <Grid item xs={12}>
                <Typography variant="subtitle2" color="text.secondary" gutterBottom>
                  Тема оформления
                </Typography>
                <ThemeSwitcher variant="cards" showDescription />
              </Grid>
              <Grid item xs={12}>
                <Divider />
              </Grid>
              <Grid item xs={12}>
                <FormControl fullWidth>
                  <InputLabel>Тема (устаревшая настройка)</InputLabel>
                  <Select value={settings?.theme ?? 'light'} label="Тема (устаревшая настройка)">
                    <MenuItem value="light">Светлая</MenuItem>
                    <MenuItem value="dark">Темная</MenuItem>
                    <MenuItem value="auto">Автоматически</MenuItem>
                  </Select>
                </FormControl>
              </Grid>
              <Grid item xs={12}>
                <FormControlLabel
                  control={<Switch checked={settings?.compactMode ?? false} />}
                  label="Компактный режим"
                />
              </Grid>
              <Grid item xs={12}>
                <FormControl fullWidth>
                  <InputLabel>Плотность</InputLabel>
                  <Select value={settings?.density ?? 'comfortable'} label="Плотность">
                    <MenuItem value="comfortable">Комфортная</MenuItem>
                    <MenuItem value="compact">Компактная</MenuItem>
                  </Select>
                </FormControl>
              </Grid>
              <Grid item xs={12}>
                <FormControl fullWidth>
                  <InputLabel>Размер шрифта</InputLabel>
                  <Select value={settings?.fontSize ?? 'medium'} label="Размер шрифта">
                    <MenuItem value="small">Маленький</MenuItem>
                    <MenuItem value="medium">Средний</MenuItem>
                    <MenuItem value="large">Большой</MenuItem>
                  </Select>
                </FormControl>
              </Grid>
            </Grid>
          </CardContent>
        </Card>
      </TabPanel>

      <TabPanel value={tabValue} index={3}>
        <Stack spacing={3}>
          <MfaSettings />
          
          <Card>
            <CardContent>
              <Typography variant="h6" gutterBottom>
                Другие настройки безопасности
              </Typography>
              <Grid container spacing={2}>
                <Grid item xs={12}>
                  <TextField
                    fullWidth
                    type="number"
                    label="Таймаут сессии (минуты)"
                    value={settings?.sessionTimeout ?? 30}
                    helperText="Автоматический выход при неактивности"
                  />
                </Grid>
                <Grid item xs={12}>
                  <FormControlLabel
                    control={<Switch checked={settings?.loginAlerts ?? true} />}
                    label="Уведомления о входе"
                  />
                </Grid>
                <Grid item xs={12}>
                  <FormControlLabel
                    control={<Switch checked={settings?.passwordExpiry ?? false} />}
                    label="Истечение срока действия пароля"
                  />
                </Grid>
                {settings?.passwordExpiry && (
                  <Grid item xs={12}>
                    <TextField
                      fullWidth
                      type="number"
                      label="Срок действия пароля (дни)"
                      value={settings?.passwordExpiryDays ?? 90}
                    />
                  </Grid>
                )}
              </Grid>
            </CardContent>
          </Card>
        </Stack>
      </TabPanel>

      <TabPanel value={tabValue} index={4}>
        <Card>
          <CardContent>
            <Typography variant="h6" gutterBottom>
              Настройки интеграций
            </Typography>
            <Alert severity="info" sx={{ mb: 2 }}>
              Настройки интеграций управляются администратором системы
            </Alert>
            <Grid container spacing={2}>
              <Grid item xs={12}>
                <TextField fullWidth label="ЕГИСЗ API URL" disabled />
              </Grid>
              <Grid item xs={12}>
                <TextField fullWidth label="SMTP сервер" disabled />
              </Grid>
              <Grid item xs={12}>
                <TextField fullWidth label="SMS провайдер" disabled />
              </Grid>
            </Grid>
          </CardContent>
        </Card>
      </TabPanel>

      <TabPanel value={tabValue} index={5}>
        <Card>
          <CardContent>
            <Typography variant="h6" gutterBottom>
              Управление шаблонами документов
            </Typography>
            <Alert severity="info" sx={{ mb: 2 }}>
              Функция управления шаблонами документов будет доступна в следующей версии
            </Alert>
          </CardContent>
        </Card>
      </TabPanel>

      <Box sx={{ mt: 3, display: 'flex', justifyContent: 'flex-end' }}>
        <Button
          variant="contained"
          startIcon={<SaveIcon />}
          onClick={handleSave}
          disabled={updateSettingsMutation.isPending}
        >
          Сохранить настройки
        </Button>
      </Box>
    </Box>
  )
}

export default SettingsPage
