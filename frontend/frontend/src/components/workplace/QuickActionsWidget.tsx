import React from 'react'
import {
  Paper,
  Typography,
  Box,
  Stack,
  Button,
  Grid,
  alpha,
  useTheme,
  Tooltip,
  Chip,
} from '@mui/material'
import { useNavigate } from 'react-router-dom'
import AddIcon from '@mui/icons-material/Add'
import SearchIcon from '@mui/icons-material/Search'
import DescriptionIcon from '@mui/icons-material/Description'
import EventIcon from '@mui/icons-material/Event'
import AssessmentIcon from '@mui/icons-material/Assessment'
import FileDownloadIcon from '@mui/icons-material/FileDownload'

interface QuickAction {
  id: string
  label: string
  icon: React.ReactNode
  color: 'primary' | 'secondary' | 'success' | 'warning' | 'error' | 'info'
  action: () => void
  shortcut?: string
  description?: string
}

export const QuickActionsWidget = () => {
  const navigate = useNavigate()
  const theme = useTheme()

  const actions: QuickAction[] = [
    {
      id: 'create-document',
      label: 'Создать протокол',
      icon: <DescriptionIcon />,
      color: 'primary',
      shortcut: 'Ctrl+N',
      description: 'Создать новый клинический документ',
      action: () => {
        navigate('/clinical')
      },
    },
    {
      id: 'create-appointment',
      label: 'Новый прием',
      icon: <EventIcon />,
      color: 'success',
      shortcut: 'Ctrl+A',
      description: 'Запланировать новый прием',
      action: () => {
        navigate('/schedule')
      },
    },
    {
      id: 'search-patient',
      label: 'Поиск пациента',
      icon: <SearchIcon />,
      color: 'info',
      shortcut: 'Ctrl+K',
      description: 'Быстрый поиск пациента',
      action: () => {
        // Открываем глобальный поиск (можно использовать событие или состояние)
        const event = new KeyboardEvent('keydown', {
          key: 'k',
          ctrlKey: true,
          bubbles: true,
        })
        document.dispatchEvent(event)
      },
    },
    {
      id: 'smart-assessment',
      label: 'Умный осмотр',
      icon: <AssessmentIcon />,
      color: 'warning',
      shortcut: 'Ctrl+S',
      description: 'Создать умный осмотр по шаблону',
      action: () => {
        navigate('/clinical')
      },
    },
    {
      id: 'export-report',
      label: 'Экспорт отчета',
      icon: <FileDownloadIcon />,
      color: 'secondary',
      shortcut: 'Ctrl+E',
      description: 'Экспортировать статистику работы',
      action: () => {
        // TODO: Открыть диалог экспорта отчета
        navigate('/reports-analytics')
      },
    },
  ]

  // Обработка горячих клавиш
  React.useEffect(() => {
    const handleKeyDown = (e: KeyboardEvent) => {
      if (e.ctrlKey || e.metaKey) {
        const action = actions.find((a) => {
          if (!a.shortcut) return false
          const keys = a.shortcut.split('+')
          const key = keys[keys.length - 1].toLowerCase()
          return key === e.key.toLowerCase()
        })
        if (action) {
          e.preventDefault()
          action.action()
        }
      }
    }

    window.addEventListener('keydown', handleKeyDown)
    return () => window.removeEventListener('keydown', handleKeyDown)
  }, [actions])

  return (
    <Paper
        elevation={2}
        sx={{
          p: 2.5,
          borderRadius: 2,
          height: '100%',
          background: `linear-gradient(135deg, ${alpha(theme.palette.primary.main, 0.05)} 0%, ${alpha(
            theme.palette.background.paper,
            1
          )} 100%)`,
        }}
      >
        <Stack direction="row" alignItems="center" spacing={1} sx={{ mb: 2 }}>
          <AddIcon color="primary" />
          <Typography variant="h6" fontWeight={700}>
            Быстрые действия
          </Typography>
        </Stack>

        <Grid container spacing={1.5}>
          {actions.map((action) => (
            <Grid item xs={6} sm={4} md={4} key={action.id}>
              <Tooltip title={action.description || action.label} arrow>
                <Button
                  fullWidth
                  variant="outlined"
                  color={action.color}
                  startIcon={action.icon}
                  onClick={action.action}
                  sx={{
                    height: '100%',
                    minHeight: 70,
                    flexDirection: 'column',
                    gap: 0.5,
                    py: 1,
                    '& .MuiButton-startIcon': {
                      margin: 0,
                      marginBottom: 0.5,
                    },
                  }}
                >
                  <Typography variant="body2" fontWeight={500}>
                    {action.label}
                  </Typography>
                  {action.shortcut && (
                    <Chip
                      label={action.shortcut}
                      size="small"
                      sx={{
                        height: 18,
                        fontSize: '0.65rem',
                        mt: 0.5,
                      }}
                    />
                  )}
                </Button>
              </Tooltip>
            </Grid>
          ))}
        </Grid>
      </Paper>
  )
}

