import React from 'react'
import {
  Dialog,
  DialogTitle,
  DialogContent,
  DialogActions,
  Button,
  Typography,
  Alert,
  Stack,
  Box,
  Chip,
} from '@mui/material'
import { RestoreFromTrash as RestoreIcon, Delete as DeleteIcon, Info as InfoIcon } from '@mui/icons-material'
import { format, formatDistanceToNow } from 'date-fns'
import { ru } from 'date-fns/locale'

/**
 * Диалог восстановления черновика
 * Показывается при обнаружении сохраненного черновика
 */

interface DraftRestoreDialogProps {
  open: boolean
  draftKey: string
  lastSavedTime: Date | null
  onRestore: () => void
  onDiscard: () => void
  onCancel: () => void
}

/**
 * Диалог для восстановления черновика
 */
export const DraftRestoreDialog: React.FC<DraftRestoreDialogProps> = ({
  open,
  draftKey,
  lastSavedTime,
  onRestore,
  onDiscard,
  onCancel,
}) => {
  return (
    <Dialog open={open} onClose={onCancel} maxWidth="sm" fullWidth>
      <DialogTitle>
        <Stack direction="row" spacing={1} alignItems="center">
          <RestoreIcon color="primary" />
          <Typography variant="h6">Найден черновик</Typography>
        </Stack>
      </DialogTitle>
      <DialogContent>
        <Stack spacing={2} sx={{ mt: 1 }}>
          <Alert severity="info" icon={<InfoIcon />}>
            <Typography variant="body2">
              Обнаружен сохраненный черновик документа.
            </Typography>
          </Alert>

          {lastSavedTime && (
            <Box>
              <Typography variant="body2" color="text.secondary" gutterBottom>
                Время последнего сохранения:
              </Typography>
              <Stack direction="row" spacing={1} alignItems="center" flexWrap="wrap">
                <Chip
                  label={format(lastSavedTime, 'dd.MM.yyyy HH:mm', { locale: ru })}
                  size="small"
                  variant="outlined"
                />
                <Typography variant="caption" color="text.secondary">
                  ({formatDistanceToNow(lastSavedTime, { addSuffix: true, locale: ru })})
                </Typography>
              </Stack>
            </Box>
          )}

          <Typography variant="body2" color="text.secondary">
            Вы можете восстановить черновик или продолжить работу с новой формой.
          </Typography>
        </Stack>
      </DialogContent>
      <DialogActions>
        <Button
          onClick={onDiscard}
          startIcon={<DeleteIcon />}
          color="error"
        >
          Удалить черновик
        </Button>
        <Button onClick={onCancel}>
          Отмена
        </Button>
        <Button
          onClick={onRestore}
          variant="contained"
          startIcon={<RestoreIcon />}
          autoFocus
        >
          Восстановить черновик
        </Button>
      </DialogActions>
    </Dialog>
  )
}

