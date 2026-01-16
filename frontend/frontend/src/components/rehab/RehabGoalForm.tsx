import React, { useState, useEffect } from 'react';
import {
  Dialog,
  DialogTitle,
  DialogContent,
  DialogActions,
  Button,
  TextField,
  Box,
  Alert,
  MenuItem,
  FormControl,
  InputLabel,
  Select,
  Autocomplete,
  CircularProgress,
} from '@mui/material';
import { DatePicker } from '@mui/x-date-pickers/DatePicker';
import { LocalizationProvider } from '@mui/x-date-pickers/LocalizationProvider';
import { AdapterDateFns } from '@mui/x-date-pickers/AdapterDateFns';
import { ru } from 'date-fns/locale';
import { useQuery } from '@tanstack/react-query';
import { CreateRehabGoalDto, UpdateRehabGoalDto, RehabGoalDto, GoalType, IcfSuggestionDto } from '@/types/rehab';
import { dictionariesService } from '@/services/dictionaries.service';
import { clinicalSuggestionsService } from '@/services/clinicalSuggestions.service';
import { Chip, Typography } from '@mui/material';

interface RehabGoalFormProps {
  open: boolean;
  onClose: () => void;
  onSubmit: (data: CreateRehabGoalDto | UpdateRehabGoalDto) => Promise<void>;
  initialData?: RehabGoalDto;
  loading?: boolean;
  encounterId?: string;
  patientId?: string;
}

export const RehabGoalForm: React.FC<RehabGoalFormProps> = ({
  open,
  onClose,
  onSubmit,
  initialData,
  loading = false,
  encounterId,
  patientId,
}) => {
  const [icfCodeId, setIcfCodeId] = useState(initialData?.icfCodeId || '');
  const [icfCodeSearch, setIcfCodeSearch] = useState('');
  const [type, setType] = useState<GoalType>(initialData?.type ?? GoalType.ShortTerm);
  const [initialValue, setInitialValue] = useState(initialData?.initialValue ?? 0);
  const [targetValue, setTargetValue] = useState(initialData?.targetValue ?? 0);
  const [currentValue, setCurrentValue] = useState<number | undefined>(initialData?.currentValue);
  const [deadline, setDeadline] = useState<Date | null>(
    initialData?.deadline ? new Date(initialData.deadline) : null
  );
  const [description, setDescription] = useState(initialData?.description || '');
  const [error, setError] = useState<string | null>(null);
  const [suggestions, setSuggestions] = useState<IcfSuggestionDto[]>([]);
  const [loadingSuggestions, setLoadingSuggestions] = useState(false);

  // Загрузка МКФ кодов
  const { data: icfCodesData, isLoading: loadingIcfCodes } = useQuery({
    queryKey: ['icfCodes', icfCodeSearch],
    queryFn: () => dictionariesService.getICFCodes(icfCodeSearch, 1, 100),
    enabled: open && icfCodeSearch.length >= 2,
  });

  // Загрузка подсказок МКФ
  useEffect(() => {
    if (open && (encounterId || patientId) && !initialData) {
      setLoadingSuggestions(true);
      const loadSuggestions = async () => {
        try {
          let suggestionsData: IcfSuggestionDto[] = [];
          if (encounterId) {
            suggestionsData = await clinicalSuggestionsService.getByEncounter(encounterId);
          } else if (patientId) {
            suggestionsData = await clinicalSuggestionsService.getByPatient(patientId);
          }
          setSuggestions(suggestionsData);
        } catch (err) {
          console.error('Failed to load ICF suggestions:', err);
        } finally {
          setLoadingSuggestions(false);
        }
      };
      loadSuggestions();
    }
  }, [open, encounterId, patientId, initialData]);

  useEffect(() => {
    if (initialData) {
      setIcfCodeId(initialData.icfCodeId);
      setType(initialData.type);
      setInitialValue(initialData.initialValue);
      setTargetValue(initialData.targetValue);
      setCurrentValue(initialData.currentValue);
      setDeadline(initialData.deadline ? new Date(initialData.deadline) : null);
      setDescription(initialData.description || '');
    } else {
      setIcfCodeId('');
      setIcfCodeSearch('');
      setType(GoalType.ShortTerm);
      setInitialValue(0);
      setTargetValue(0);
      setCurrentValue(undefined);
      setDeadline(null);
      setDescription('');
    }
  }, [initialData, open]);

  const handleSubmit = async () => {
    if (!icfCodeId) {
      setError('МКФ код обязателен');
      return;
    }

    if (targetValue < initialValue) {
      setError('Целевое значение должно быть больше или равно начальному');
      return;
    }

    if (deadline && deadline <= new Date()) {
      setError('Срок достижения цели должен быть в будущем');
      return;
    }

    setError(null);

    try {
      if (initialData) {
        // Обновление
        const updateData: UpdateRehabGoalDto = {
          currentValue,
          deadline: deadline?.toISOString(),
          description: description || undefined,
        };
        await onSubmit(updateData);
      } else {
        // Создание
        const createData: CreateRehabGoalDto = {
          icfCodeId,
          type,
          initialValue,
          targetValue,
          deadline: deadline?.toISOString(),
          description: description || undefined,
        };
        await onSubmit(createData);
      }
      onClose();
    } catch (err: any) {
      setError(err.response?.data?.message || 'Ошибка при сохранении цели');
    }
  };

  const icfCodes = icfCodesData?.items || [];
  const selectedIcfCode = icfCodes.find((c) => c.id === icfCodeId);

  return (
    <Dialog open={open} onClose={onClose} maxWidth="md" fullWidth>
      <DialogTitle>{initialData ? 'Редактировать цель' : 'Добавить цель реабилитации'}</DialogTitle>
      <DialogContent>
        <Box sx={{ display: 'flex', flexDirection: 'column', gap: 2, pt: 2 }}>
          {error && <Alert severity="error">{error}</Alert>}

          {/* Подсказки МКФ */}
          {suggestions.length > 0 && !initialData && (
            <Alert severity="info" sx={{ mb: 2 }}>
              <Typography variant="subtitle2" gutterBottom>
                Рекомендуемые МКФ коды:
              </Typography>
              <Box sx={{ display: 'flex', flexWrap: 'wrap', gap: 1, mt: 1 }}>
                {suggestions.slice(0, 5).map((suggestion) => (
                  <Chip
                    key={suggestion.icfCodeId}
                    label={`${suggestion.code} - ${suggestion.description.substring(0, 30)}...`}
                    onClick={() => {
                      setIcfCodeId(suggestion.icfCodeId);
                      setIcfCodeSearch(suggestion.code);
                    }}
                    color={suggestion.strength === 0 ? 'primary' : suggestion.strength === 1 ? 'default' : 'secondary'}
                    size="small"
                  />
                ))}
              </Box>
            </Alert>
          )}

          {/* Поиск МКФ кода */}
          <Autocomplete
            options={icfCodes}
            getOptionLabel={(option) => `${option.code || ''} - ${option.name}`}
            loading={loadingIcfCodes}
            value={selectedIcfCode || null}
            onChange={(_, newValue) => {
              if (newValue) {
                setIcfCodeId(newValue.id);
                setIcfCodeSearch(newValue.code || '');
              } else {
                setIcfCodeId('');
                setIcfCodeSearch('');
              }
            }}
            onInputChange={(_, newInputValue) => {
              setIcfCodeSearch(newInputValue);
            }}
            renderInput={(params) => (
              <TextField
                {...params}
                label="МКФ код *"
                placeholder="Начните вводить код МКФ..."
                required
                InputProps={{
                  ...params.InputProps,
                  endAdornment: (
                    <>
                      {loadingIcfCodes ? <CircularProgress size={20} /> : null}
                      {params.InputProps.endAdornment}
                    </>
                  ),
                }}
              />
            )}
          />

          {!initialData && (
            <>
              <FormControl fullWidth>
                <InputLabel>Тип цели</InputLabel>
                <Select value={type} onChange={(e) => setType(e.target.value as GoalType)} label="Тип цели">
                  <MenuItem value={GoalType.ShortTerm}>Краткосрочная (до 3 месяцев)</MenuItem>
                  <MenuItem value={GoalType.LongTerm}>Долгосрочная (более 3 месяцев)</MenuItem>
                </Select>
              </FormControl>

              <Box sx={{ display: 'flex', gap: 2 }}>
                <TextField
                  label="Начальное значение (0-4)"
                  type="number"
                  value={initialValue}
                  onChange={(e) => setInitialValue(parseInt(e.target.value) || 0)}
                  inputProps={{ min: 0, max: 4 }}
                  required
                  fullWidth
                />
                <TextField
                  label="Целевое значение (0-4)"
                  type="number"
                  value={targetValue}
                  onChange={(e) => setTargetValue(parseInt(e.target.value) || 0)}
                  inputProps={{ min: 0, max: 4 }}
                  required
                  fullWidth
                />
              </Box>
            </>
          )}

          {initialData && (
            <TextField
              label="Текущее значение (0-4)"
              type="number"
              value={currentValue ?? ''}
              onChange={(e) => setCurrentValue(e.target.value ? parseInt(e.target.value) : undefined)}
              inputProps={{ min: 0, max: 4 }}
              fullWidth
              helperText="Обновите текущее значение для отслеживания прогресса"
            />
          )}

          <LocalizationProvider dateAdapter={AdapterDateFns} adapterLocale={ru}>
            <DatePicker
              label="Срок достижения цели"
              value={deadline}
              onChange={(newValue) => setDeadline(newValue)}
              slotProps={{ textField: { fullWidth: true } }}
            />
          </LocalizationProvider>

          <TextField
            label="Описание цели"
            multiline
            rows={3}
            value={description}
            onChange={(e) => setDescription(e.target.value)}
            fullWidth
            placeholder="Дополнительное описание цели..."
          />
        </Box>
      </DialogContent>
      <DialogActions>
        <Button onClick={onClose} disabled={loading}>
          Отмена
        </Button>
        <Button onClick={handleSubmit} variant="contained" disabled={loading || !icfCodeId}>
          {loading ? 'Сохранение...' : initialData ? 'Сохранить' : 'Добавить'}
        </Button>
      </DialogActions>
    </Dialog>
  );
};

