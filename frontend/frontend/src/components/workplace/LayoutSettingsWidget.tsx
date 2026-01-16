import React, { useState } from 'react'
import {
  Paper,
  Typography,
  Box,
  Stack,
  Switch,
  FormControlLabel,
  Divider,
  Button,
  alpha,
  useTheme,
} from '@mui/material'
import SettingsIcon from '@mui/icons-material/Settings'
import DashboardIcon from '@mui/icons-material/Dashboard'
import ViewModuleIcon from '@mui/icons-material/ViewModule'
import GridViewIcon from '@mui/icons-material/GridView'

export const LayoutSettingsWidget = () => {
  const theme = useTheme()
  const [compactMode, setCompactMode] = useState(false)
  const [showNotifications, setShowNotifications] = useState(true)
  const [showCalendar, setShowCalendar] = useState(true)
  const [showStats, setShowStats] = useState(true)

  return (
    <Paper
      elevation={2}
      sx={{
        p: 2.5,
        height: '100%',
        borderRadius: 2,
        background: `linear-gradient(135deg, ${alpha(theme.palette.primary.main, 0.05)} 0%, ${alpha(
          theme.palette.background.paper,
          1
        )} 100%)`,
      }}
    >
      <Stack direction="row" alignItems="center" spacing={1} sx={{ mb: 2 }}>
        <SettingsIcon color="primary" />
        <Typography variant="h6" fontWeight={700}>
          Настройки виджетов
        </Typography>
      </Stack>

      <Stack spacing={2}>
        <Box>
          <Typography variant="subtitle2" fontWeight={600} sx={{ mb: 1 }}>
            Общие настройки
          </Typography>
          <FormControlLabel
            control={
              <Switch
                checked={compactMode}
                onChange={(e) => setCompactMode(e.target.checked)}
                size="small"
              />
            }
            label="Компактный режим"
          />
        </Box>

        <Divider />

        <Box>
          <Typography variant="subtitle2" fontWeight={600} sx={{ mb: 1 }}>
            Видимость виджетов
          </Typography>
          <Stack spacing={1}>
            <FormControlLabel
              control={
                <Switch
                  checked={showNotifications}
                  onChange={(e) => setShowNotifications(e.target.checked)}
                  size="small"
                />
              }
              label="Уведомления"
            />
            <FormControlLabel
              control={
                <Switch
                  checked={showCalendar}
                  onChange={(e) => setShowCalendar(e.target.checked)}
                  size="small"
                />
              }
              label="Календарь"
            />
            <FormControlLabel
              control={
                <Switch
                  checked={showStats}
                  onChange={(e) => setShowStats(e.target.checked)}
                  size="small"
                />
              }
              label="Статистика"
            />
          </Stack>
        </Box>

        <Divider />

        <Box>
          <Typography variant="subtitle2" fontWeight={600} sx={{ mb: 1 }}>
            Расположение
          </Typography>
          <Stack direction="row" spacing={1}>
            <Button
              variant="outlined"
              size="small"
              startIcon={<DashboardIcon />}
              onClick={() => {
                // TODO: Implement layout change
                console.log('Grid layout')
              }}
            >
              Сетка
            </Button>
            <Button
              variant="outlined"
              size="small"
              startIcon={<ViewModuleIcon />}
              onClick={() => {
                // TODO: Implement layout change
                console.log('List layout')
              }}
            >
              Список
            </Button>
          </Stack>
        </Box>

        <Button
          variant="contained"
          fullWidth
          onClick={() => {
            // TODO: Save settings
            console.log('Saving settings')
          }}
        >
          Сохранить настройки
        </Button>
      </Stack>
    </Paper>
  )
}



