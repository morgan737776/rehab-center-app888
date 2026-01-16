import React from 'react'
import {
  Paper,
  Typography,
  Box,
  Stack,
  List,
  ListItem,
  ListItemIcon,
  ListItemText,
  Chip,
  alpha,
  useTheme,
} from '@mui/material'
import IntegrationInstructionsIcon from '@mui/icons-material/IntegrationInstructions'
import CheckCircleIcon from '@mui/icons-material/CheckCircle'
import RadioButtonUncheckedIcon from '@mui/icons-material/RadioButtonUnchecked'

export const IntegrationsWidget = () => {
  const theme = useTheme()

  const integrations = [
    {
      name: 'Лабораторная система',
      status: 'connected',
      description: 'Интеграция с лабораторной информационной системой',
    },
    {
      name: 'Рентген-архив',
      status: 'connected',
      description: 'Подключение к системе хранения медицинских изображений',
    },
    {
      name: 'Электронная регистратура',
      status: 'available',
      description: 'Интеграция с системой электронной регистратуры',
    },
    {
      name: 'СМС-уведомления',
      status: 'available',
      description: 'Отправка SMS-уведомлений пациентам',
    },
  ]

  const getStatusIcon = (status: string) => {
    switch (status) {
      case 'connected':
        return <CheckCircleIcon color="success" />
      case 'available':
        return <RadioButtonUncheckedIcon color="action" />
      default:
        return <RadioButtonUncheckedIcon color="disabled" />
    }
  }

  const getStatusChip = (status: string) => {
    switch (status) {
      case 'connected':
        return <Chip label="Подключено" size="small" color="success" />
      case 'available':
        return <Chip label="Доступно" size="small" color="default" />
      default:
        return <Chip label="Недоступно" size="small" color="default" />
    }
  }

  return (
    <Paper
      elevation={2}
      sx={{
        p: 2.5,
        height: '100%',
        borderRadius: 2,
        background: `linear-gradient(135deg, ${alpha(theme.palette.secondary.main, 0.05)} 0%, ${alpha(
          theme.palette.background.paper,
          1
        )} 100%)`,
      }}
    >
      <Stack direction="row" alignItems="center" spacing={1} sx={{ mb: 2 }}>
        <IntegrationInstructionsIcon color="secondary" />
        <Typography variant="h6" fontWeight={700}>
          Интеграции
        </Typography>
      </Stack>

      <List sx={{ p: 0 }}>
        {integrations.map((integration) => (
          <ListItem
            key={integration.name}
            sx={{
              px: 0,
              py: 1.5,
              flexDirection: 'column',
              alignItems: 'flex-start',
              '&:hover': {
                backgroundColor: alpha(theme.palette.primary.main, 0.05),
                borderRadius: 1,
              },
            }}
          >
            <Box sx={{ display: 'flex', alignItems: 'center', width: '100%', mb: 0.5 }}>
              <ListItemIcon sx={{ minWidth: 40 }}>
                {getStatusIcon(integration.status)}
              </ListItemIcon>
              <ListItemText
                primary={
                  <Typography variant="subtitle2" fontWeight={600}>
                    {integration.name}
                  </Typography>
                }
              />
              {getStatusChip(integration.status)}
            </Box>
            <Typography variant="body2" color="text.secondary" sx={{ ml: 5 }}>
              {integration.description}
            </Typography>
          </ListItem>
        ))}
      </List>
    </Paper>
  )
}



