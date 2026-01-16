import React, { useState } from 'react';
import {
  Dialog,
  DialogTitle,
  DialogContent,
  DialogActions,
  Button,
  TextField,
  Alert,
  Typography,
  Stack,
  Box,
  FormControl,
  InputLabel,
  Select,
  MenuItem,
  CircularProgress,
  Chip,
  Divider,
} from '@mui/material';
import {
  Warning as WarningIcon,
  Emergency as EmergencyIcon,
  Lock as LockIcon,
  AccessTime as AccessTimeIcon,
} from '@mui/icons-material';
import { breakGlassService } from '@/services/breakGlass.service';
import type { BreakGlassAccessRequest, BreakGlassAccessResult } from '@/types/breakGlass.types';
import { format, addMinutes } from 'date-fns';
import { ru } from 'date-fns/locale';

interface BreakGlassDialogProps {
  open: boolean;
  resourceId: string;
  resourceType: 'Patient' | 'ClinicalDocument' | 'Encounter' | 'Order' | string;
  resourceName?: string;
  onClose: () => void;
  onAccessGranted?: (result: BreakGlassAccessResult) => void;
}

const RESOURCE_TYPE_LABELS: Record<string, string> = {
  Patient: 'Пациент',
  ClinicalDocument: 'Клинический документ',
  Encounter: 'Случай обслуживания',
  Order: 'Назначение',
};

const DURATION_OPTIONS = [
  { value: 15, label: '15 минут' },
  { value: 30, label: '30 минут (рекомендуется)' },
  { value: 60, label: '1 час' },
  { value: 120, label: '2 часа' },
  { value: 240, label: '4 часа' },
];

export const BreakGlassDialog: React.FC<BreakGlassDialogProps> = ({
  open,
  resourceId,
  resourceType,
  resourceName,
  onClose,
  onAccessGranted,
}) => {
  const [reason, setReason] = useState('');
  const [duration, setDuration] = useState(30);
  const [isRequesting, setIsRequesting] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [accessResult, setAccessResult] = useState<BreakGlassAccessResult | null>(null);

  const canRequest = reason.trim().length >= 10 && !isRequesting;

  const handleRequest = async () => {
    if (!canRequest) {
      return;
    }

    try {
      setIsRequesting(true);
      setError(null);

      const request: BreakGlassAccessRequest = {
        resourceId,
        resourceType,
        reason: reason.trim(),
        durationMinutes: duration,
      };

      const result = await breakGlassService.requestAccess(request);
      setAccessResult(result);

      if (onAccessGranted) {
        onAccessGranted(result);
      }

      // Автоматически закрываем диалог через 3 секунды после успешного получения доступа
      setTimeout(() => {
        handleClose();
      }, 3000);
    } catch (error: any) {
      const errorMessage =
        error?.response?.data?.error ||
        error?.response?.data?.message ||
        error?.message ||
        'Не удалось запросить экстренный доступ';
      setError(errorMessage);
      console.error('Ошибка при запросе экстренного доступа:', error);
    } finally {
      setIsRequesting(false);
    }
  };

  const handleClose = () => {
    if (!isRequesting) {
      setReason('');
      setDuration(30);
      setError(null);
      setAccessResult(null);
      onClose();
    }
  };

  return (
    <Dialog open={open} onClose={handleClose} maxWidth="sm" fullWidth>
      <DialogTitle>
        <Stack direction="row" spacing={1} alignItems="center">
          <EmergencyIcon color="error" />
          <Typography variant="h6">Экстренный доступ (Break-glass)</Typography>
        </Stack>
      </DialogTitle>

      <DialogContent>
        <Stack spacing={3}>
          {/* Предупреждение */}
          <Alert severity="warning" icon={<WarningIcon />}>
            <Typography variant="body2" fontWeight="medium" gutterBottom>
              Внимание! Экстренный доступ к защищенным данным
            </Typography>
            <Typography variant="caption" component="div">
              Запрос экстренного доступа будет зафиксирован в аудит-журнале и отправлен
              главврачу и службе безопасности. Используйте только в случае крайней необходимости.
            </Typography>
          </Alert>

          {/* Информация о ресурсе */}
          <Box>
            <Typography variant="subtitle2" color="text.secondary" gutterBottom>
              Ресурс для доступа
            </Typography>
            <Stack direction="row" spacing={1} alignItems="center">
              <Chip
                label={RESOURCE_TYPE_LABELS[resourceType] || resourceType}
                size="small"
                color="primary"
              />
              {resourceName && (
                <Typography variant="body2" fontWeight="medium">
                  {resourceName}
                </Typography>
              )}
            </Stack>
          </Box>

          <Divider />

          {/* Успешное получение доступа */}
          {accessResult && (
            <Alert severity="success" icon={<LockIcon />}>
              <Typography variant="body2" fontWeight="medium" gutterBottom>
                Экстренный доступ предоставлен
              </Typography>
              <Typography variant="caption" component="div">
                Доступ действителен до:{' '}
                {format(new Date(accessResult.expiresAt), 'dd.MM.yyyy HH:mm', { locale: ru })}
              </Typography>
              <Typography variant="caption" component="div" sx={{ mt: 0.5 }}>
                Длительность: {accessResult.durationMinutes} минут
              </Typography>
            </Alert>
          )}

          {/* Ошибка */}
          {error && (
            <Alert severity="error">
              <Typography variant="body2">{error}</Typography>
            </Alert>
          )}

          {/* Причина доступа */}
          {!accessResult && (
            <>
              <TextField
                fullWidth
                multiline
                rows={4}
                label="Причина экстренного доступа"
                value={reason}
                onChange={(e) => setReason(e.target.value)}
                placeholder="Подробно опишите причину запроса экстренного доступа (минимум 10 символов)"
                required
                helperText={`${reason.length} / минимум 10 символов`}
                error={reason.length > 0 && reason.length < 10}
              />

              {/* Длительность доступа */}
              <FormControl fullWidth>
                <InputLabel>Длительность доступа</InputLabel>
                <Select
                  value={duration}
                  label="Длительность доступа"
                  onChange={(e) => setDuration(Number(e.target.value))}
                >
                  {DURATION_OPTIONS.map((option) => (
                    <MenuItem key={option.value} value={option.value}>
                      {option.label}
                    </MenuItem>
                  ))}
                </Select>
              </FormControl>

              {/* Предупреждение о последствиях */}
              <Alert severity="info" icon={<AccessTimeIcon />}>
                <Typography variant="caption">
                  <strong>Помните:</strong> Все действия с использованием экстренного доступа будут
                  зафиксированы в аудит-журнале. Доступ будет автоматически отозван через{' '}
                  {duration} {duration === 30 ? 'минут' : 'минут'} или может быть отозван
                  администратором в любое время.
                </Typography>
              </Alert>
            </>
          )}
        </Stack>
      </DialogContent>

      <DialogActions>
        <Button onClick={handleClose} disabled={isRequesting}>
          {accessResult ? 'Закрыть' : 'Отмена'}
        </Button>
        {!accessResult && (
          <Button
            onClick={handleRequest}
            variant="contained"
            color="error"
            disabled={!canRequest}
            startIcon={
              isRequesting ? <CircularProgress size={16} /> : <EmergencyIcon />
            }
          >
            {isRequesting ? 'Запрос...' : 'Запросить экстренный доступ'}
          </Button>
        )}
      </DialogActions>
    </Dialog>
  );
};

