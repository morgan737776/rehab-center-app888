import { Card, CardContent, Typography, Box, LinearProgress, Chip } from '@mui/material'
import CheckCircleIcon from '@mui/icons-material/CheckCircle'
import WarningIcon from '@mui/icons-material/Warning'
import ErrorIcon from '@mui/icons-material/Error'

interface SystemHealthWidgetProps {
  health: {
    database: 'healthy' | 'warning' | 'error'
    api: 'healthy' | 'warning' | 'error'
    storage: number // percentage used
    uptime: number // in hours
  }
}

export const SystemHealthWidget = ({ health }: SystemHealthWidgetProps) => {
  const getStatusIcon = (status: string) => {
    switch (status) {
      case 'healthy':
        return <CheckCircleIcon color="success" />
      case 'warning':
        return <WarningIcon color="warning" />
      case 'error':
        return <ErrorIcon color="error" />
      default:
        return <CheckCircleIcon color="success" />
    }
  }

  const getStatusLabel = (status: string) => {
    switch (status) {
      case 'healthy':
        return 'Работает'
      case 'warning':
        return 'Предупреждение'
      case 'error':
        return 'Ошибка'
      default:
        return 'Неизвестно'
    }
  }

  const getStatusColor = (status: string) => {
    switch (status) {
      case 'healthy':
        return 'success'
      case 'warning':
        return 'warning'
      case 'error':
        return 'error'
      default:
        return 'default'
    }
  }

  return (
    <Card
      sx={{
        borderRadius: 2,
        boxShadow: '0 2px 8px rgba(0,0,0,0.06)',
        border: '1px solid',
        borderColor: 'divider',
      }}
    >
      <CardContent sx={{ p: 1.5, '&:last-child': { pb: 1.5 } }}>
        <Typography variant="subtitle1" gutterBottom sx={{ fontWeight: 700, mb: 1.5, fontSize: '0.95rem' }}>
          Состояние системы
        </Typography>
        <Box sx={{ display: 'flex', flexDirection: 'column', gap: 1.5 }}>
          <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
            <Box sx={{ display: 'flex', alignItems: 'center', gap: 0.75 }}>
              <Box sx={{ fontSize: '1.1rem' }}>{getStatusIcon(health.database)}</Box>
              <Typography variant="caption" sx={{ fontSize: '0.8rem' }}>База данных</Typography>
            </Box>
            <Chip
              label={getStatusLabel(health.database)}
              color={getStatusColor(health.database) as any}
              size="small"
              sx={{ height: 20, fontSize: '0.7rem', minHeight: 20 }}
            />
          </Box>
          <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
            <Box sx={{ display: 'flex', alignItems: 'center', gap: 0.75 }}>
              <Box sx={{ fontSize: '1.1rem' }}>{getStatusIcon(health.api)}</Box>
              <Typography variant="caption" sx={{ fontSize: '0.8rem' }}>API</Typography>
            </Box>
            <Chip
              label={getStatusLabel(health.api)}
              color={getStatusColor(health.api) as any}
              size="small"
              sx={{ height: 20, fontSize: '0.7rem', minHeight: 20 }}
            />
          </Box>
          <Box>
            <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', mb: 0.75 }}>
              <Typography variant="caption" sx={{ fontSize: '0.8rem' }}>Использование хранилища</Typography>
              <Typography variant="caption" fontWeight="600" sx={{ fontSize: '0.75rem' }}>
                {health.storage}%
              </Typography>
            </Box>
            <LinearProgress
              variant="determinate"
              value={health.storage}
              color={health.storage > 90 ? 'error' : health.storage > 75 ? 'warning' : 'success'}
              sx={{ height: 6, borderRadius: 3 }}
            />
          </Box>
          <Box>
            <Typography variant="caption" color="text.secondary" sx={{ fontSize: '0.75rem' }}>
              Время работы
            </Typography>
            <Typography variant="subtitle2" sx={{ fontWeight: 700, fontSize: '0.95rem' }}>
              {health.uptime} часов
            </Typography>
          </Box>
        </Box>
      </CardContent>
    </Card>
  )
}