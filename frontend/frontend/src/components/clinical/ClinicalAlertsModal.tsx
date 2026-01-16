import React, { useState } from 'react'
import {
  Dialog,
  DialogTitle,
  DialogContent,
  DialogActions,
  Button,
  Alert,
  Box,
  Typography,
  List,
  ListItem,
  ListItemIcon,
  ListItemText,
  Stack,
  TextField,
  Chip,
  Divider,
} from '@mui/material'
import WarningIcon from '@mui/icons-material/Warning'
import ErrorIcon from '@mui/icons-material/Error'
import InfoIcon from '@mui/icons-material/Info'
import CheckCircleIcon from '@mui/icons-material/CheckCircle'
import type { ClinicalRuleWarningDto } from '@/types/clinical.types'

interface ClinicalAlertsModalProps {
  open: boolean
  warnings: ClinicalRuleWarningDto[]
  onFix: () => void // Закрывает модал и возвращает в редактор
  onIgnoreAndSign: (reason?: string) => void // Игнорирует предупреждения и продолжает подписание
  onCancel: () => void // Отменяет подписание
}

export const ClinicalAlertsModal: React.FC<ClinicalAlertsModalProps> = ({
  open,
  warnings,
  onFix,
  onIgnoreAndSign,
  onCancel,
}) => {
  const [ignoreReason, setIgnoreReason] = useState('')
  const [showReasonField, setShowReasonField] = useState(false)

  // Определяем, есть ли строгие правила (Error severity)
  const hasStrictRules = warnings.some(w => w.severity === 'Error')
  const errorWarnings = warnings.filter(w => w.severity === 'Error')
  const warningWarnings = warnings.filter(w => w.severity === 'Warning')
  const infoWarnings = warnings.filter(w => w.severity === 'Info')

  const handleIgnoreClick = () => {
    if (hasStrictRules) {
      // Для строгих правил требуем причину
      setShowReasonField(true)
    } else {
      // Для некритических правил можно игнорировать без причины
      onIgnoreAndSign()
    }
  }

  const handleConfirmIgnore = () => {
    if (hasStrictRules && !ignoreReason.trim()) {
      return // Не позволяем игнорировать без причины
    }
    onIgnoreAndSign(ignoreReason.trim() || undefined)
    setIgnoreReason('')
    setShowReasonField(false)
  }

  const handleClose = () => {
    setIgnoreReason('')
    setShowReasonField(false)
    onCancel()
  }

  const getSeverityIcon = (severity: 'Warning' | 'Error' | 'Info') => {
    switch (severity) {
      case 'Error':
        return <ErrorIcon color="error" />
      case 'Warning':
        return <WarningIcon color="warning" />
      case 'Info':
        return <InfoIcon color="info" />
      default:
        return <WarningIcon />
    }
  }

  const getSeverityColor = (severity: 'Warning' | 'Error' | 'Info'): 'error' | 'warning' | 'info' => {
    switch (severity) {
      case 'Error':
        return 'error'
      case 'Warning':
        return 'warning'
      case 'Info':
        return 'info'
      default:
        return 'warning'
    }
  }

  return (
    <Dialog
      open={open}
      onClose={handleClose}
      maxWidth="md"
      fullWidth
      disableEscapeKeyDown={hasStrictRules && showReasonField} // Не позволяем закрыть при строгих правилах без причины
    >
      <DialogTitle>
        <Stack direction="row" spacing={1} alignItems="center">
          <WarningIcon color="warning" />
          <Typography variant="h6">Предупреждения клинических правил</Typography>
        </Stack>
      </DialogTitle>

      <DialogContent>
        <Stack spacing={3}>
          {/* Общее предупреждение */}
          <Alert
            severity={hasStrictRules ? 'error' : 'warning'}
            icon={hasStrictRules ? <ErrorIcon /> : <WarningIcon />}
          >
            <Typography variant="body2" fontWeight={600}>
              {hasStrictRules
                ? 'Обнаружены критические нарушения клинических правил'
                : 'Обнаружены предупреждения клинических правил'}
            </Typography>
            <Typography variant="caption" component="div" sx={{ mt: 1 }}>
              Перед подписанием документа рекомендуется исправить следующие проблемы:
            </Typography>
          </Alert>

          {/* Список предупреждений */}
          <Box>
            <Typography variant="subtitle2" gutterBottom fontWeight={600}>
              Список предупреждений ({warnings.length}):
            </Typography>

            <List>
              {/* Критические ошибки (Error) */}
              {errorWarnings.map((warning, index) => (
                <React.Fragment key={`error-${index}`}>
                  <ListItem alignItems="flex-start">
                    <ListItemIcon>{getSeverityIcon('Error')}</ListItemIcon>
                    <ListItemText
                      primary={
                        <Stack direction="row" spacing={1} alignItems="center" sx={{ mb: 0.5 }}>
                          <Typography variant="body2" fontWeight={600} color="error">
                            {warning.ruleName || warning.ruleCode}
                          </Typography>
                          <Chip label="Критично" size="small" color="error" />
                        </Stack>
                      }
                      secondary={
                        <Box>
                          <Typography variant="body2" color="text.primary" sx={{ mt: 0.5 }}>
                            {warning.message}
                          </Typography>
                          {warning.recommendation && (
                            <Alert severity="info" sx={{ mt: 1 }}>
                              <Typography variant="caption">
                                <strong>Рекомендация:</strong> {warning.recommendation}
                              </Typography>
                            </Alert>
                          )}
                        </Box>
                      }
                    />
                  </ListItem>
                  {index < errorWarnings.length - 1 && <Divider variant="inset" component="li" />}
                </React.Fragment>
              ))}

              {/* Предупреждения (Warning) */}
              {warningWarnings.map((warning, index) => (
                <React.Fragment key={`warning-${index}`}>
                  <ListItem alignItems="flex-start">
                    <ListItemIcon>{getSeverityIcon('Warning')}</ListItemIcon>
                    <ListItemText
                      primary={
                        <Stack direction="row" spacing={1} alignItems="center" sx={{ mb: 0.5 }}>
                          <Typography variant="body2" fontWeight={600} color="warning.main">
                            {warning.ruleName || warning.ruleCode}
                          </Typography>
                          <Chip label="Предупреждение" size="small" color="warning" />
                        </Stack>
                      }
                      secondary={
                        <Box>
                          <Typography variant="body2" color="text.primary" sx={{ mt: 0.5 }}>
                            {warning.message}
                          </Typography>
                          {warning.recommendation && (
                            <Alert severity="info" sx={{ mt: 1 }}>
                              <Typography variant="caption">
                                <strong>Рекомендация:</strong> {warning.recommendation}
                              </Typography>
                            </Alert>
                          )}
                        </Box>
                      }
                    />
                  </ListItem>
                  {index < warningWarnings.length - 1 && <Divider variant="inset" component="li" />}
                </React.Fragment>
              ))}

              {/* Информационные сообщения (Info) */}
              {infoWarnings.map((warning, index) => (
                <React.Fragment key={`info-${index}`}>
                  <ListItem alignItems="flex-start">
                    <ListItemIcon>{getSeverityIcon('Info')}</ListItemIcon>
                    <ListItemText
                      primary={
                        <Stack direction="row" spacing={1} alignItems="center" sx={{ mb: 0.5 }}>
                          <Typography variant="body2" fontWeight={600}>
                            {warning.ruleName || warning.ruleCode}
                          </Typography>
                          <Chip label="Информация" size="small" color="info" />
                        </Stack>
                      }
                      secondary={
                        <Box>
                          <Typography variant="body2" color="text.primary" sx={{ mt: 0.5 }}>
                            {warning.message}
                          </Typography>
                          {warning.recommendation && (
                            <Alert severity="info" sx={{ mt: 1 }}>
                              <Typography variant="caption">
                                <strong>Рекомендация:</strong> {warning.recommendation}
                              </Typography>
                            </Alert>
                          )}
                        </Box>
                      }
                    />
                  </ListItem>
                  {index < infoWarnings.length - 1 && <Divider variant="inset" component="li" />}
                </React.Fragment>
              ))}
            </List>
          </Box>

          {/* Поле для причины игнорирования (только для строгих правил) */}
          {showReasonField && hasStrictRules && (
            <Alert severity="error">
              <Typography variant="body2" fontWeight={600} gutterBottom>
                Требуется указать причину игнорирования критических правил
              </Typography>
              <TextField
                fullWidth
                multiline
                rows={3}
                value={ignoreReason}
                onChange={(e) => setIgnoreReason(e.target.value)}
                placeholder="Укажите причину, по которой вы игнорируете эти критические предупреждения..."
                required
                error={!ignoreReason.trim()}
                helperText={
                  !ignoreReason.trim()
                    ? 'Обязательно укажите причину для игнорирования критических правил'
                    : 'Эта причина будет сохранена в аудит-логе'
                }
                sx={{ mt: 1 }}
              />
            </Alert>
          )}
        </Stack>
      </DialogContent>

      <DialogActions sx={{ px: 3, pb: 2 }}>
        <Button onClick={handleClose} disabled={hasStrictRules && showReasonField}>
          Отмена
        </Button>
        <Button
          onClick={onFix}
          variant="outlined"
          color="primary"
          disabled={showReasonField}
        >
          Исправить
        </Button>
        {showReasonField ? (
          <Button
            onClick={handleConfirmIgnore}
            variant="contained"
            color="error"
            disabled={!ignoreReason.trim()}
            startIcon={<WarningIcon />}
          >
            Игнорировать и Подписать
          </Button>
        ) : (
          <Button
            onClick={handleIgnoreClick}
            variant="contained"
            color={hasStrictRules ? 'error' : 'warning'}
            startIcon={hasStrictRules ? <ErrorIcon /> : <WarningIcon />}
          >
            {hasStrictRules ? 'Игнорировать (требуется причина)' : 'Игнорировать и Подписать'}
          </Button>
        )}
      </DialogActions>
    </Dialog>
  )
}

