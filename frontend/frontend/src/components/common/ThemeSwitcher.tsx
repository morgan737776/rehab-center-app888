import React from 'react'
import {
  Box,
  FormControl,
  InputLabel,
  Select,
  MenuItem,
  Typography,
  Stack,
  Chip,
  Paper,
} from '@mui/material'
import PaletteIcon from '@mui/icons-material/Palette'
import { useThemeSettings, ThemeMode } from '@/stores/useThemeSettings'

const themeOptions: { value: ThemeMode; label: string; description: string }[] = [
  {
    value: 'standard',
    label: 'Стандартная',
    description: 'Классическая тема приложения',
  },
  {
    value: 'premium-light',
    label: 'Премиум (Светлая)',
    description: 'Современная светлая тема с шрифтом Inter',
  },
  {
    value: 'premium-dark',
    label: 'Премиум (Темная)',
    description: 'Современная темная тема с шрифтом Inter',
  },
]

interface ThemeSwitcherProps {
  variant?: 'select' | 'cards'
  showDescription?: boolean
}

/**
 * Компонент для переключения тем приложения
 */
export const ThemeSwitcher: React.FC<ThemeSwitcherProps> = ({
  variant = 'select',
  showDescription = false,
}) => {
  const { mode, setThemeMode } = useThemeSettings()

  const handleThemeChange = (newMode: ThemeMode) => {
    setThemeMode(newMode)
  }

  if (variant === 'cards') {
    return (
      <Box>
        <Stack direction="row" spacing={1} alignItems="center" mb={2}>
          <PaletteIcon color="primary" />
          <Typography variant="h6">Выбор темы</Typography>
        </Stack>
        <Stack direction="row" spacing={2} flexWrap="wrap">
          {themeOptions.map((option) => (
            <Paper
              key={option.value}
              onClick={() => handleThemeChange(option.value)}
              sx={{
                p: 2,
                minWidth: 200,
                cursor: 'pointer',
                border: mode === option.value ? 2 : 1,
                borderColor: mode === option.value ? 'primary.main' : 'divider',
                bgcolor: mode === option.value ? 'action.selected' : 'background.paper',
                transition: 'all 0.2s ease',
                '&:hover': {
                  transform: 'translateY(-2px)',
                  boxShadow: 3,
                },
              }}
            >
              <Stack spacing={1}>
                <Stack direction="row" spacing={1} alignItems="center" justifyContent="space-between">
                  <Typography variant="subtitle1" fontWeight={600}>
                    {option.label}
                  </Typography>
                  {mode === option.value && (
                    <Chip label="Активна" size="small" color="primary" />
                  )}
                </Stack>
                {showDescription && (
                  <Typography variant="body2" color="text.secondary">
                    {option.description}
                  </Typography>
                )}
              </Stack>
            </Paper>
          ))}
        </Stack>
      </Box>
    )
  }

  return (
    <FormControl fullWidth>
      <InputLabel id="theme-select-label">Тема оформления</InputLabel>
      <Select
        labelId="theme-select-label"
        id="theme-select"
        value={mode}
        label="Тема оформления"
        onChange={(e) => handleThemeChange(e.target.value as ThemeMode)}
      >
        {themeOptions.map((option) => (
          <MenuItem key={option.value} value={option.value}>
            <Stack>
              <Typography variant="body1">{option.label}</Typography>
              {showDescription && (
                <Typography variant="caption" color="text.secondary">
                  {option.description}
                </Typography>
              )}
            </Stack>
          </MenuItem>
        ))}
      </Select>
    </FormControl>
  )
}

