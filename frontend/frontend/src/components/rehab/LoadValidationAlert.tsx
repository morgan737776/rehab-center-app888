import React from 'react'
import {
  Alert,
  AlertTitle,
  Box,
  List,
  ListItem,
  ListItemIcon,
  ListItemText,
  Typography,
  Chip,
} from '@mui/material'
import ErrorOutlineIcon from '@mui/icons-material/ErrorOutline'
import WarningAmberIcon from '@mui/icons-material/WarningAmber'
import CheckCircleOutlineIcon from '@mui/icons-material/CheckCircleOutline'
import InfoIcon from '@mui/icons-material/Info'
import type { LoadValidationResult } from '../../types/rehab.types'

interface LoadValidationAlertProps {
  validationResult: LoadValidationResult | null
  onDismiss?: () => void
}

/**
 * ⭐ РАСЧЕТ НАГРУЗКИ (Workload Balancing v4.1)
 * Компонент для отображения результатов валидации нагрузки реабилитации
 */
export const LoadValidationAlert: React.FC<LoadValidationAlertProps> = ({
  validationResult,
  onDismiss,
}) => {
  if (!validationResult) return null

  const hasErrors = validationResult.errors.length > 0
  const hasWarnings = validationResult.warnings.length > 0
  const severity = hasErrors ? 'error' : hasWarnings ? 'warning' : 'success'

  return (
    <Alert
      severity={severity}
      onClose={onDismiss}
      sx={{ mb: 2 }}
      icon={
        hasErrors ? (
          <ErrorOutlineIcon />
        ) : hasWarnings ? (
          <WarningAmberIcon />
        ) : (
          <CheckCircleOutlineIcon />
        )
      }
    >
      <AlertTitle>
        {hasErrors
          ? 'Ошибки валидации нагрузки'
          : hasWarnings
          ? 'Предупреждения по нагрузке'
          : 'Валидация пройдена успешно'}
      </AlertTitle>

      {validationResult.appliedRule && (
        <Box sx={{ mb: 1 }}>
          <Typography variant="caption" color="text.secondary">
            Применено правило: <strong>{validationResult.appliedRule.name}</strong>
          </Typography>
          <Box sx={{ mt: 0.5, display: 'flex', gap: 0.5, flexWrap: 'wrap' }}>
            <Chip
              label={`Макс. часов/день: ${validationResult.appliedRule.maxHoursPerDay}`}
              size="small"
              variant="outlined"
            />
            <Chip
              label={`Макс. подряд: ${validationResult.appliedRule.maxConsecutiveHours}ч`}
              size="small"
              variant="outlined"
            />
            <Chip
              label={`Мин. перерыв: ${validationResult.appliedRule.minBreakMinutes} мин`}
              size="small"
              variant="outlined"
            />
          </Box>
        </Box>
      )}

      {hasErrors && (
        <List dense sx={{ mt: 1, mb: hasWarnings ? 1 : 0 }}>
          {validationResult.errors.map((error, index) => (
            <ListItem key={index} sx={{ py: 0.5, pl: 0 }}>
              <ListItemIcon sx={{ minWidth: 32 }}>
                <ErrorOutlineIcon fontSize="small" color="error" />
              </ListItemIcon>
              <ListItemText
                primary={error}
                primaryTypographyProps={{ variant: 'body2', color: 'error' }}
              />
            </ListItem>
          ))}
        </List>
      )}

      {hasWarnings && (
        <List dense sx={{ mt: hasErrors ? 1 : 1 }}>
          {validationResult.warnings.map((warning, index) => (
            <ListItem key={index} sx={{ py: 0.5, pl: 0 }}>
              <ListItemIcon sx={{ minWidth: 32 }}>
                <WarningAmberIcon fontSize="small" color="warning" />
              </ListItemIcon>
              <ListItemText
                primary={warning}
                primaryTypographyProps={{ variant: 'body2', color: 'text.secondary' }}
              />
            </ListItem>
          ))}
        </List>
      )}

      {!hasErrors && !hasWarnings && (
        <Typography variant="body2" sx={{ mt: 1 }}>
          Нагрузка соответствует правилам. План можно сохранить.
        </Typography>
      )}
    </Alert>
  )
}

