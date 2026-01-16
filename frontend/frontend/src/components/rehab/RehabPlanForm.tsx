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
  CircularProgress,
} from '@mui/material';
import { DatePicker } from '@mui/x-date-pickers/DatePicker';
import { LocalizationProvider } from '@mui/x-date-pickers/LocalizationProvider';
import { AdapterDateFns } from '@mui/x-date-pickers/AdapterDateFns';
import { ru } from 'date-fns/locale';
import { useQuery } from '@tanstack/react-query';
import { CreateRehabPlanDto, UpdateRehabPlanDto, RehabPlanDto } from '@/types/rehab';
import { rehabilitationCoursesService, RehabilitationCourseDto } from '@/services/rehabilitationCourses.service';

interface RehabPlanFormProps {
  open: boolean;
  onClose: () => void;
  onSubmit: (data: CreateRehabPlanDto | UpdateRehabPlanDto) => Promise<void>;
  initialData?: RehabPlanDto;
  rehabilitationCourseId?: string;
  encounterId?: string;
  patientId?: string;
}

export const RehabPlanForm: React.FC<RehabPlanFormProps> = ({
  open,
  onClose,
  onSubmit,
  initialData,
  rehabilitationCourseId,
  encounterId,
  patientId,
}) => {
  const [startDate, setStartDate] = useState<Date | null>(initialData ? new Date(initialData.startDate) : new Date());
  const [plannedEndDate, setPlannedEndDate] = useState<Date | null>(
    initialData?.plannedEndDate ? new Date(initialData.plannedEndDate) : null
  );
  const [prognosis, setPrognosis] = useState(initialData?.prognosis || '');
  const [selectedCourseId, setSelectedCourseId] = useState<string>(rehabilitationCourseId || '');
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);

  // Загрузка курсов реабилитации пациента, если не передан courseId
  const { data: courses, isLoading: coursesLoading } = useQuery({
    queryKey: ['rehabilitationCourses', patientId],
    queryFn: () => rehabilitationCoursesService.getByPatient(patientId!),
    enabled: !!(open && !initialData && !rehabilitationCourseId && patientId),
  });

  useEffect(() => {
    if (initialData) {
      setStartDate(new Date(initialData.startDate));
      setPlannedEndDate(initialData.plannedEndDate ? new Date(initialData.plannedEndDate) : null);
      setPrognosis(initialData.prognosis || '');
      setSelectedCourseId(initialData.rehabilitationCourseId || '');
    } else {
      setStartDate(new Date());
      setPlannedEndDate(null);
      setPrognosis('');
      setSelectedCourseId(rehabilitationCourseId || '');
    }
  }, [initialData, open, rehabilitationCourseId]);

  const handleSubmit = async () => {
    if (!startDate) {
      setError('Дата начала обязательна');
      return;
    }

    if (plannedEndDate && plannedEndDate <= startDate) {
      setError('Планируемая дата окончания должна быть позже даты начала');
      return;
    }

    // Проверка для создания нового плана
    const courseIdToUse = rehabilitationCourseId || selectedCourseId;
    if (!initialData && !courseIdToUse) {
      setError('Необходимо указать курс реабилитации');
      return;
    }

    setError(null);
    setLoading(true);

    try {
      const data: CreateRehabPlanDto | UpdateRehabPlanDto = {
        startDate: startDate.toISOString(),
        plannedEndDate: plannedEndDate?.toISOString(),
        prognosis: prognosis || undefined,
        ...(initialData ? {} : { rehabilitationCourseId: courseIdToUse! }),
        ...(initialData ? {} : encounterId ? { encounterId } : {}),
      };

      await onSubmit(data);
      onClose();
    } catch (err: any) {
      setError(err.response?.data?.message || 'Ошибка при сохранении плана');
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    if (open) {
      console.log('RehabPlanForm открыт', { open, initialData, rehabilitationCourseId, patientId });
    }
  }, [open, initialData, rehabilitationCourseId, patientId]);

  return (
    <Dialog open={open} onClose={onClose} maxWidth="md" fullWidth>
      <DialogTitle>{initialData ? 'Редактировать план реабилитации' : 'Создать план реабилитации'}</DialogTitle>
      <DialogContent>
        <Box sx={{ display: 'flex', flexDirection: 'column', gap: 2, pt: 2 }}>
          {error && <Alert severity="error">{error}</Alert>}

          {/* Выбор курса реабилитации, если не передан */}
          {!initialData && !rehabilitationCourseId && patientId && (
            <FormControl fullWidth required>
              <InputLabel>Курс реабилитации</InputLabel>
              <Select
                value={selectedCourseId}
                onChange={(e) => setSelectedCourseId(e.target.value)}
                label="Курс реабилитации"
                disabled={coursesLoading}
              >
                {coursesLoading ? (
                  <MenuItem disabled>
                    <CircularProgress size={20} sx={{ mr: 1 }} />
                    Загрузка курсов...
                  </MenuItem>
                ) : courses && courses.length > 0 ? (
                  courses.map((course) => (
                    <MenuItem key={course.id} value={course.id}>
                      {course.programName || 'Курс'} - {course.formType} ({course.status})
                    </MenuItem>
                  ))
                ) : (
                  <MenuItem disabled>Нет доступных курсов</MenuItem>
                )}
              </Select>
            </FormControl>
          )}

          <LocalizationProvider dateAdapter={AdapterDateFns} adapterLocale={ru}>
            <DatePicker
              label="Дата начала"
              value={startDate}
              onChange={(newValue) => setStartDate(newValue)}
              slotProps={{ textField: { fullWidth: true, required: true } }}
            />

            <DatePicker
              label="Планируемая дата окончания"
              value={plannedEndDate}
              onChange={(newValue) => setPlannedEndDate(newValue)}
              slotProps={{ textField: { fullWidth: true } }}
            />
          </LocalizationProvider>

          <TextField
            label="Прогноз"
            multiline
            rows={4}
            value={prognosis}
            onChange={(e) => setPrognosis(e.target.value)}
            fullWidth
            placeholder="Опишите прогноз реабилитации..."
          />
        </Box>
      </DialogContent>
      <DialogActions>
        <Button onClick={onClose} disabled={loading}>
          Отмена
        </Button>
        <Button 
          onClick={handleSubmit} 
          variant="contained" 
          disabled={loading || !startDate || (!initialData && !rehabilitationCourseId && !selectedCourseId)}
        >
          {loading ? 'Сохранение...' : initialData ? 'Сохранить' : 'Создать'}
        </Button>
      </DialogActions>
    </Dialog>
  );
};



