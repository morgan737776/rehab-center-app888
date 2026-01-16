import React, { useState, useEffect } from 'react';
import {
  Box,
  Paper,
  Typography,
  Stack,
  Button,
  Alert,
  Grid,
  Card,
  CardContent,
  Radio,
  RadioGroup,
  FormControlLabel,
  FormControl,
  FormLabel,
  Chip,
  Divider,
  CircularProgress,
  Dialog,
  DialogTitle,
  DialogContent,
  DialogActions,
} from '@mui/material';
import { Calculate as CalculateIcon, CheckCircle as CheckCircleIcon, Info as InfoIcon } from '@mui/icons-material';
import { useMutation, useQueryClient } from '@tanstack/react-query';
import { rehabCyclesService } from '@/services/rehabCycles.service';
import { RehabCycleDto } from '@/types/rehab';
import { useSnackbar } from 'notistack';
import { useAuthStore } from '@/stores/authStore';

interface ShrmCalculatorProps {
  cycleId: string;
  cycle?: RehabCycleDto;
  onSave?: (score: number) => void;
  readOnly?: boolean;
}

interface ShrmLevel {
  score: number;
  title: string;
  description: string;
  color: 'error' | 'warning' | 'info' | 'success';
}

const SHRM_LEVELS: ShrmLevel[] = [
  {
    score: 0,
    title: 'Полная зависимость',
    description: 'Пациент полностью зависим от помощи окружающих во всех сферах жизнедеятельности. Требуется постоянный уход и помощь во всех действиях.',
    color: 'error',
  },
  {
    score: 1,
    title: 'Тяжелая зависимость',
    description: 'Пациент нуждается в значительной помощи в большинстве сфер жизнедеятельности. Способен выполнять только отдельные простые действия с помощью.',
    color: 'error',
  },
  {
    score: 2,
    title: 'Умеренная зависимость',
    description: 'Пациент нуждается в помощи в основных сферах жизнедеятельности (самообслуживание, передвижение). Может выполнять некоторые действия самостоятельно.',
    color: 'warning',
  },
  {
    score: 3,
    title: 'Легкая зависимость',
    description: 'Пациент в основном самостоятелен, но нуждается в помощи в отдельных сферах (например, сложные бытовые задачи, передвижение на большие расстояния).',
    color: 'warning',
  },
  {
    score: 4,
    title: 'Минимальная зависимость',
    description: 'Пациент практически самостоятелен, нуждается в минимальной помощи или подсказках в редких ситуациях. Может выполнять большинство действий самостоятельно.',
    color: 'info',
  },
  {
    score: 5,
    title: 'Независимость с ограничениями',
    description: 'Пациент самостоятелен в основных сферах жизнедеятельности, но может иметь ограничения в сложных или специфических действиях. Не требует постоянной помощи.',
    color: 'success',
  },
  {
    score: 6,
    title: 'Полная независимость',
    description: 'Пациент полностью самостоятелен во всех сферах жизнедеятельности. Не нуждается в помощи и может выполнять все действия самостоятельно.',
    color: 'success',
  },
];

export const ShrmCalculator: React.FC<ShrmCalculatorProps> = ({
  cycleId,
  cycle,
  onSave,
  readOnly = false,
}) => {
  const { user } = useAuthStore();
  const { enqueueSnackbar } = useSnackbar();
  const queryClient = useQueryClient();

  const [selectedScore, setSelectedScore] = useState<number | null>(cycle?.shrmScore ?? null);
  const [showConfirmDialog, setShowConfirmDialog] = useState(false);
  const [pendingScore, setPendingScore] = useState<number | null>(null);

  useEffect(() => {
    if (cycle?.shrmScore !== undefined) {
      setSelectedScore(cycle.shrmScore);
    }
  }, [cycle?.shrmScore]);

  const updateCycleMutation = useMutation({
    mutationFn: async (score: number) => {
      await rehabCyclesService.update(cycleId, {
        shrmScore: score,
        shrmAssessmentDate: new Date().toISOString(),
      });
    },
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['rehabCycles'] });
      queryClient.invalidateQueries({ queryKey: ['rehabCycle', cycleId] });
      enqueueSnackbar('Оценка ШРМ успешно сохранена', { variant: 'success' });
      if (onSave && pendingScore !== null) {
        onSave(pendingScore);
      }
      setShowConfirmDialog(false);
      setPendingScore(null);
    },
    onError: (error: any) => {
      enqueueSnackbar(
        error.response?.data?.message || 'Ошибка при сохранении оценки ШРМ',
        { variant: 'error' }
      );
      setShowConfirmDialog(false);
      setPendingScore(null);
    },
  });

  const handleScoreChange = (score: number) => {
    if (readOnly) return;
    
    setSelectedScore(score);
    
    // Если оценка уже была сохранена, показываем диалог подтверждения
    if (cycle?.shrmScore !== undefined && cycle.shrmScore !== score) {
      setPendingScore(score);
      setShowConfirmDialog(true);
    } else {
      // Первая оценка - сохраняем сразу
      handleSave(score);
    }
  };

  const handleSave = (score: number) => {
    updateCycleMutation.mutate(score);
  };

  const handleConfirmSave = () => {
    if (pendingScore !== null) {
      handleSave(pendingScore);
    }
  };

  const selectedLevel = selectedScore !== null ? SHRM_LEVELS.find((l) => l.score === selectedScore) : null;

  return (
    <Paper elevation={2} sx={{ p: 3 }}>
      <Stack spacing={3}>
        <Box>
          <Typography variant="h6" gutterBottom sx={{ display: 'flex', alignItems: 'center', gap: 1 }}>
            <CalculateIcon color="primary" />
            Калькулятор ШРМ (Шкала Реабилитационной Маршрутизации)
          </Typography>
          <Typography variant="body2" color="text.secondary">
            Оценка уровня независимости пациента (0-6 баллов). Критично для ОМС.
          </Typography>
        </Box>

        {readOnly && (
          <Alert severity="info" icon={<InfoIcon />}>
            Режим просмотра. Оценка ШРМ уже сохранена.
          </Alert>
        )}

        {/* Текущая оценка */}
        {cycle?.shrmScore !== undefined && (
          <Alert severity="info">
            <Typography variant="body2">
              <strong>Текущая оценка:</strong> {cycle.shrmScore} балл(ов) - {SHRM_LEVELS[cycle.shrmScore].title}
            </Typography>
            {cycle.shrmAssessmentDate && (
              <Typography variant="caption" display="block" sx={{ mt: 0.5 }}>
                Дата оценки: {new Date(cycle.shrmAssessmentDate).toLocaleDateString('ru-RU')}
              </Typography>
            )}
            {cycle.shrmAssessedByStaffName && (
              <Typography variant="caption" display="block">
                Оценил: {cycle.shrmAssessedByStaffName}
              </Typography>
            )}
          </Alert>
        )}

        <Divider />

        {/* Выбор оценки */}
        <FormControl component="fieldset" disabled={readOnly || updateCycleMutation.isPending}>
          <FormLabel component="legend" sx={{ mb: 2, fontWeight: 'bold' }}>
            Выберите уровень независимости пациента:
          </FormLabel>
          <RadioGroup
            value={selectedScore ?? ''}
            onChange={(e) => handleScoreChange(parseInt(e.target.value))}
          >
            <Grid container spacing={2}>
              {SHRM_LEVELS.map((level) => (
                <Grid item xs={12} sm={6} md={4} key={level.score}>
                  <Card
                    sx={{
                      border: selectedScore === level.score ? 2 : 1,
                      borderColor: selectedScore === level.score ? `${level.color}.main` : 'divider',
                      bgcolor: selectedScore === level.score ? `${level.color}.light` : 'background.paper',
                      cursor: readOnly ? 'default' : 'pointer',
                      transition: 'all 0.2s',
                      '&:hover': readOnly ? {} : {
                        boxShadow: 3,
                        transform: 'translateY(-2px)',
                      },
                    }}
                    onClick={() => !readOnly && handleScoreChange(level.score)}
                  >
                    <CardContent>
                      <Stack direction="row" spacing={1} alignItems="center" sx={{ mb: 1 }}>
                        <Radio
                          value={level.score}
                          checked={selectedScore === level.score}
                          disabled={readOnly}
                          size="small"
                        />
                        <Chip
                          label={`${level.score} балл(ов)`}
                          color={level.color}
                          size="small"
                        />
                      </Stack>
                      <Typography variant="subtitle2" fontWeight="bold" gutterBottom>
                        {level.title}
                      </Typography>
                      <Typography variant="body2" color="text.secondary">
                        {level.description}
                      </Typography>
                    </CardContent>
                  </Card>
                </Grid>
              ))}
            </Grid>
          </RadioGroup>
        </FormControl>

        {/* Результат */}
        {selectedLevel && (
          <Alert
            severity={selectedLevel.color}
            icon={<CheckCircleIcon />}
            sx={{ mt: 2 }}
          >
            <Typography variant="body1" fontWeight="bold">
              Выбрано: {selectedLevel.score} балл(ов) - {selectedLevel.title}
            </Typography>
            <Typography variant="body2" sx={{ mt: 1 }}>
              {selectedLevel.description}
            </Typography>
          </Alert>
        )}

        {/* Информация о важности ШРМ */}
        <Alert severity="info" icon={<InfoIcon />}>
          <Typography variant="body2">
            <strong>Важно:</strong> Оценка ШРМ является обязательной для отчетности в ОМС. 
            Оценка должна проводиться при начале курса реабилитации и при его завершении.
          </Typography>
        </Alert>

        {updateCycleMutation.isPending && (
          <Box sx={{ display: 'flex', justifyContent: 'center', p: 2 }}>
            <CircularProgress size={24} />
          </Box>
        )}
      </Stack>

      {/* Диалог подтверждения изменения оценки */}
      <Dialog open={showConfirmDialog} onClose={() => setShowConfirmDialog(false)}>
        <DialogTitle>Подтверждение изменения оценки ШРМ</DialogTitle>
        <DialogContent>
          <Typography>
            Вы собираетесь изменить оценку ШРМ с <strong>{cycle?.shrmScore}</strong> на <strong>{pendingScore}</strong> балл(ов).
          </Typography>
          <Typography sx={{ mt: 2 }}>
            Это действие перезапишет предыдущую оценку. Продолжить?
          </Typography>
        </DialogContent>
        <DialogActions>
          <Button onClick={() => setShowConfirmDialog(false)}>Отмена</Button>
          <Button onClick={handleConfirmSave} variant="contained" color="primary">
            Подтвердить
          </Button>
        </DialogActions>
      </Dialog>
    </Paper>
  );
};

