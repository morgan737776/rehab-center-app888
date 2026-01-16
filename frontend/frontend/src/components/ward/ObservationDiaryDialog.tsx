import React, { useState } from 'react'
import {
  Dialog,
  DialogTitle,
  DialogContent,
  DialogActions,
  Button,
  TextField,
  Grid,
  Stack,
  Typography,
  Box,
  Divider,
  FormControl,
  InputLabel,
  Select,
  MenuItem,
  Paper,
} from '@mui/material'
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query'
import { DateTimePicker } from '@mui/x-date-pickers/DateTimePicker'
import { LocalizationProvider } from '@mui/x-date-pickers/LocalizationProvider'
import { AdapterDateFns } from '@mui/x-date-pickers/AdapterDateFns'
import { ru } from 'date-fns/locale'
import { format } from 'date-fns'
import { clinicalDocumentsService } from '@/services/clinical/clinicalDocuments.service'
import { encountersService } from '@/services/clinical/encounters.service'
import { useSnackbar } from 'notistack'
import { useAuthStore } from '@/stores/authStore'
import type { PatientDto } from '@/types/patients.types'
import { ClinicalDocumentType } from '@/types/clinical.types'
import { EncounterStatus } from '@/types/clinical.types'
import EventNoteIcon from '@mui/icons-material/EventNote'

interface ObservationDiaryDialogProps {
  open: boolean
  onClose: () => void
  patient: PatientDto
}

/**
 * ⭐ ДНЕВНИК НАБЛЮДЕНИЯ
 * Согласно форме, утвержденной приказами Министерства здравоохранения
 * Дневниковая запись (Progress Note) для режима обхода
 */
export const ObservationDiaryDialog: React.FC<ObservationDiaryDialogProps> = ({
  open,
  onClose,
  patient,
}) => {
  const { enqueueSnackbar } = useSnackbar()
  const queryClient = useQueryClient()
  const { user } = useAuthStore()

  // Получаем активный Encounter для пациента
  const { data: activeEncounter } = useQuery({
    queryKey: ['encounters', patient.id, 'active'],
    queryFn: async () => {
      const encounters = await encountersService.getByPatientId(patient.id)
      // Ищем активный encounter: InProgress (2) или Scheduled (1)
      const active = encounters.find((e) => {
        const status = e.status
        return (
          status === EncounterStatus.InProgress ||
          status === EncounterStatus.Scheduled ||
          status === 2 || // InProgress
          status === 1 || // Scheduled
          status === 'InProgress' ||
          status === 'Scheduled' ||
          String(status).toLowerCase() === 'inprogress' ||
          String(status).toLowerCase() === 'scheduled'
        )
      })
      return active || encounters[0] // Возвращаем активный или первый доступный
    },
    enabled: open && !!patient.id,
  })

  // Состояние формы дневника наблюдения
  const [diaryData, setDiaryData] = useState({
    examinationDateTime: new Date(),
    generalCondition: '', // Общее состояние (удовлетворительное, средней тяжести, тяжелое)
    complaints: '', // Жалобы
    objectiveExamination: {
      temperature: '', // Температура тела
      bloodPressureSystolic: '', // АД систолическое
      bloodPressureDiastolic: '', // АД диастолическое
      heartRate: '', // Пульс
      respiratoryRate: '', // Частота дыхания
      spO2: '', // Насыщение кислородом
      consciousness: '', // Сознание (ясное, спутанное, кома)
      skin: '', // Состояние кожных покровов
      edema: '', // Отеки
      other: '', // Другие объективные данные
    },
    appointments: '', // Назначения
    recommendations: '', // Рекомендации
    notes: '', // Дополнительные замечания
  })

  // Создание дневниковой записи
  const createDiaryMutation = useMutation({
    mutationFn: async (data: typeof diaryData) => {
      if (!activeEncounter) {
        throw new Error('Нет активного случая обслуживания для пациента')
      }

      if (!user?.staffId) {
        throw new Error('Не указан идентификатор врача')
      }

      // Формируем структурированные данные для дневниковой записи
      const structuredData = {
        subjective: {
          complaints: data.complaints || '',
        },
        objective: {
          generalCondition: data.generalCondition || '',
          vitalSigns: {
            temperature: data.objectiveExamination.temperature
              ? parseFloat(data.objectiveExamination.temperature)
              : null,
            bloodPressure: {
              systolic: data.objectiveExamination.bloodPressureSystolic
                ? parseInt(data.objectiveExamination.bloodPressureSystolic)
                : null,
              diastolic: data.objectiveExamination.bloodPressureDiastolic
                ? parseInt(data.objectiveExamination.bloodPressureDiastolic)
                : null,
            },
            heartRate: data.objectiveExamination.heartRate
              ? parseInt(data.objectiveExamination.heartRate)
              : null,
            respiratoryRate: data.objectiveExamination.respiratoryRate
              ? parseInt(data.objectiveExamination.respiratoryRate)
              : null,
            spO2: data.objectiveExamination.spO2
              ? parseInt(data.objectiveExamination.spO2)
              : null,
          },
          physicalExamination: {
            consciousness: data.objectiveExamination.consciousness || '',
            skin: data.objectiveExamination.skin || '',
            edema: data.objectiveExamination.edema || '',
            other: data.objectiveExamination.other || '',
          },
        },
        assessment: {
          generalCondition: data.generalCondition || '',
        },
        plan: {
          appointments: data.appointments || '',
          recommendations: data.recommendations || '',
          notes: data.notes || '',
        },
      }

      // Извлекаем витальные показатели для сохранения в отдельных полях (для аналитики)
      const temperature = data.objectiveExamination.temperature
        ? parseFloat(data.objectiveExamination.temperature)
        : null
      const bloodPressureSystolic = data.objectiveExamination.bloodPressureSystolic
        ? parseInt(data.objectiveExamination.bloodPressureSystolic)
        : null
      const bloodPressureDiastolic = data.objectiveExamination.bloodPressureDiastolic
        ? parseInt(data.objectiveExamination.bloodPressureDiastolic)
        : null
      const heartRate = data.objectiveExamination.heartRate
        ? parseInt(data.objectiveExamination.heartRate)
        : null
      const respiratoryRate = data.objectiveExamination.respiratoryRate
        ? parseInt(data.objectiveExamination.respiratoryRate)
        : null
      const spO2 = data.objectiveExamination.spO2
        ? parseInt(data.objectiveExamination.spO2)
        : null

      // Создаем клинический документ типа "Дневниковая запись"
      const document = await clinicalDocumentsService.create({
        encounterId: activeEncounter.id,
        staffId: user.staffId,
        title: `Дневник наблюдения - ${format(data.examinationDateTime, 'dd.MM.yyyy HH:mm', { locale: ru })}`,
        documentType: ClinicalDocumentType.ProgressNote,
        templateType: 'ProgressNote',
        examinationDate: data.examinationDateTime.toISOString(),
        structuredData: structuredData,
        textContent: '', // Текстовое представление будет сгенерировано на сервере
        // Витальные показатели для аналитики
        temperature: temperature || undefined,
        bloodPressureSystolic: bloodPressureSystolic || undefined,
        bloodPressureDiastolic: bloodPressureDiastolic || undefined,
        heartRate: heartRate || undefined,
        respiratoryRate: respiratoryRate || undefined,
        spO2: spO2 || undefined,
      })

      return document
    },
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['clinical-documents', patient.id] })
      queryClient.invalidateQueries({ queryKey: ['encounters', patient.id] })
      queryClient.invalidateQueries({ queryKey: ['observation-diaries', patient.id] })
      enqueueSnackbar('Дневник наблюдения успешно сохранен', { variant: 'success' })
      // Сбрасываем форму
      setDiaryData({
        examinationDateTime: new Date(),
        generalCondition: '',
        complaints: '',
        objectiveExamination: {
          temperature: '',
          bloodPressureSystolic: '',
          bloodPressureDiastolic: '',
          heartRate: '',
          respiratoryRate: '',
          spO2: '',
          consciousness: '',
          skin: '',
          edema: '',
          other: '',
        },
        appointments: '',
        recommendations: '',
        notes: '',
      })
      onClose()
    },
    onError: (error: any) => {
      enqueueSnackbar(
        error.response?.data?.error || 'Ошибка при сохранении дневника наблюдения',
        { variant: 'error' }
      )
    },
  })

  const handleSave = () => {
    if (!diaryData.generalCondition && !diaryData.complaints) {
      enqueueSnackbar('Заполните хотя бы общее состояние или жалобы', { variant: 'warning' })
      return
    }
    createDiaryMutation.mutate(diaryData)
  }

  return (
    <LocalizationProvider dateAdapter={AdapterDateFns} adapterLocale={ru}>
      <Dialog open={open} onClose={onClose} maxWidth="md" fullWidth>
        <DialogTitle>
          <Stack direction="row" spacing={1} alignItems="center">
            <EventNoteIcon color="primary" />
            <Typography variant="h6">
              Дневник наблюдения
            </Typography>
          </Stack>
          <Typography variant="body2" color="text.secondary" sx={{ mt: 0.5 }}>
            {patient.lastName} {patient.firstName} {patient.middleName}
          </Typography>
        </DialogTitle>
        <DialogContent>
          <Box sx={{ pt: 2 }}>
            <Grid container spacing={3}>
              {/* Дата и время осмотра */}
              <Grid item xs={12}>
                <DateTimePicker
                  label="Дата и время осмотра"
                  value={diaryData.examinationDateTime}
                  onChange={(newValue) => {
                    if (newValue) {
                      setDiaryData((prev) => ({ ...prev, examinationDateTime: newValue }))
                    }
                  }}
                  slotProps={{
                    textField: {
                      fullWidth: true,
                      required: true,
                    },
                  }}
                />
              </Grid>

              {/* Общее состояние */}
              <Grid item xs={12}>
                <FormControl fullWidth required>
                  <InputLabel>Общее состояние</InputLabel>
                  <Select
                    value={diaryData.generalCondition}
                    onChange={(e) =>
                      setDiaryData((prev) => ({ ...prev, generalCondition: e.target.value }))
                    }
                    label="Общее состояние"
                  >
                    <MenuItem value="удовлетворительное">Удовлетворительное</MenuItem>
                    <MenuItem value="средней тяжести">Средней тяжести</MenuItem>
                    <MenuItem value="тяжелое">Тяжелое</MenuItem>
                    <MenuItem value="крайне тяжелое">Крайне тяжелое</MenuItem>
                  </Select>
                </FormControl>
              </Grid>

              {/* Жалобы */}
              <Grid item xs={12}>
                <TextField
                  fullWidth
                  multiline
                  rows={3}
                  label="Жалобы"
                  value={diaryData.complaints}
                  onChange={(e) =>
                    setDiaryData((prev) => ({ ...prev, complaints: e.target.value }))
                  }
                  placeholder="Опишите жалобы пациента..."
                />
              </Grid>

              <Grid item xs={12}>
                <Divider>
                  <Typography variant="subtitle2" color="text.secondary">
                    Объективный осмотр
                  </Typography>
                </Divider>
              </Grid>

              {/* Витальные показатели */}
              <Grid item xs={12} sm={6}>
                <TextField
                  fullWidth
                  label="Температура тела (°C)"
                  type="number"
                  value={diaryData.objectiveExamination.temperature}
                  onChange={(e) =>
                    setDiaryData((prev) => ({
                      ...prev,
                      objectiveExamination: {
                        ...prev.objectiveExamination,
                        temperature: e.target.value,
                      },
                    }))
                  }
                  placeholder="36.6"
                  inputProps={{ step: '0.1' }}
                />
              </Grid>

              <Grid item xs={12} sm={6}>
                <FormControl fullWidth>
                  <InputLabel>Сознание</InputLabel>
                  <Select
                    value={diaryData.objectiveExamination.consciousness}
                    onChange={(e) =>
                      setDiaryData((prev) => ({
                        ...prev,
                        objectiveExamination: {
                          ...prev.objectiveExamination,
                          consciousness: e.target.value,
                        },
                      }))
                    }
                    label="Сознание"
                  >
                    <MenuItem value="">Не указано</MenuItem>
                    <MenuItem value="ясное">Ясное</MenuItem>
                    <MenuItem value="спутанное">Спутанное</MenuItem>
                    <MenuItem value="оглушение">Оглушение</MenuItem>
                    <MenuItem value="сопор">Сопор</MenuItem>
                    <MenuItem value="кома">Кома</MenuItem>
                  </Select>
                </FormControl>
              </Grid>

              {/* Артериальное давление */}
              <Grid item xs={12}>
                <Typography variant="subtitle2" gutterBottom>
                  Артериальное давление (мм рт.ст.)
                </Typography>
                <Stack direction="row" spacing={1}>
                  <TextField
                    fullWidth
                    label="Систолическое"
                    type="number"
                    value={diaryData.objectiveExamination.bloodPressureSystolic}
                    onChange={(e) =>
                      setDiaryData((prev) => ({
                        ...prev,
                        objectiveExamination: {
                          ...prev.objectiveExamination,
                          bloodPressureSystolic: e.target.value,
                        },
                      }))
                    }
                    placeholder="120"
                  />
                  <TextField
                    fullWidth
                    label="Диастолическое"
                    type="number"
                    value={diaryData.objectiveExamination.bloodPressureDiastolic}
                    onChange={(e) =>
                      setDiaryData((prev) => ({
                        ...prev,
                        objectiveExamination: {
                          ...prev.objectiveExamination,
                          bloodPressureDiastolic: e.target.value,
                        },
                      }))
                    }
                    placeholder="80"
                  />
                </Stack>
              </Grid>

              {/* Пульс и частота дыхания */}
              <Grid item xs={12} sm={6}>
                <TextField
                  fullWidth
                  label="Пульс (уд/мин)"
                  type="number"
                  value={diaryData.objectiveExamination.heartRate}
                  onChange={(e) =>
                    setDiaryData((prev) => ({
                      ...prev,
                      objectiveExamination: {
                        ...prev.objectiveExamination,
                        heartRate: e.target.value,
                      },
                    }))
                  }
                  placeholder="72"
                />
              </Grid>

              <Grid item xs={12} sm={6}>
                <TextField
                  fullWidth
                  label="Частота дыхания (вдох/мин)"
                  type="number"
                  value={diaryData.objectiveExamination.respiratoryRate}
                  onChange={(e) =>
                    setDiaryData((prev) => ({
                      ...prev,
                      objectiveExamination: {
                        ...prev.objectiveExamination,
                        respiratoryRate: e.target.value,
                      },
                    }))
                  }
                  placeholder="16"
                />
              </Grid>

              {/* SpO2 */}
              <Grid item xs={12} sm={6}>
                <TextField
                  fullWidth
                  label="SpO2 (%)"
                  type="number"
                  value={diaryData.objectiveExamination.spO2}
                  onChange={(e) =>
                    setDiaryData((prev) => ({
                      ...prev,
                      objectiveExamination: {
                        ...prev.objectiveExamination,
                        spO2: e.target.value,
                      },
                    }))
                  }
                  placeholder="98"
                />
              </Grid>

              {/* Состояние кожных покровов */}
              <Grid item xs={12} sm={6}>
                <TextField
                  fullWidth
                  label="Состояние кожных покровов"
                  value={diaryData.objectiveExamination.skin}
                  onChange={(e) =>
                    setDiaryData((prev) => ({
                      ...prev,
                      objectiveExamination: {
                        ...prev.objectiveExamination,
                        skin: e.target.value,
                      },
                    }))
                  }
                  placeholder="Бледные, обычной влажности..."
                />
              </Grid>

              {/* Отеки */}
              <Grid item xs={12} sm={6}>
                <TextField
                  fullWidth
                  label="Отеки"
                  value={diaryData.objectiveExamination.edema}
                  onChange={(e) =>
                    setDiaryData((prev) => ({
                      ...prev,
                      objectiveExamination: {
                        ...prev.objectiveExamination,
                        edema: e.target.value,
                      },
                    }))
                  }
                  placeholder="Нет / Есть (локализация)"
                />
              </Grid>

              {/* Другие объективные данные */}
              <Grid item xs={12}>
                <TextField
                  fullWidth
                  multiline
                  rows={2}
                  label="Другие объективные данные"
                  value={diaryData.objectiveExamination.other}
                  onChange={(e) =>
                    setDiaryData((prev) => ({
                      ...prev,
                      objectiveExamination: {
                        ...prev.objectiveExamination,
                        other: e.target.value,
                      },
                    }))
                  }
                  placeholder="Дополнительные данные осмотра..."
                />
              </Grid>

              <Grid item xs={12}>
                <Divider>
                  <Typography variant="subtitle2" color="text.secondary">
                    Назначения и рекомендации
                  </Typography>
                </Divider>
              </Grid>

              {/* Назначения */}
              <Grid item xs={12}>
                <TextField
                  fullWidth
                  multiline
                  rows={3}
                  label="Назначения"
                  value={diaryData.appointments}
                  onChange={(e) =>
                    setDiaryData((prev) => ({ ...prev, appointments: e.target.value }))
                  }
                  placeholder="Лекарственные препараты, процедуры, режим..."
                />
              </Grid>

              {/* Рекомендации */}
              <Grid item xs={12}>
                <TextField
                  fullWidth
                  multiline
                  rows={2}
                  label="Рекомендации"
                  value={diaryData.recommendations}
                  onChange={(e) =>
                    setDiaryData((prev) => ({ ...prev, recommendations: e.target.value }))
                  }
                  placeholder="Рекомендации по лечению, режиму, диете..."
                />
              </Grid>

              {/* Дополнительные замечания */}
              <Grid item xs={12}>
                <TextField
                  fullWidth
                  multiline
                  rows={2}
                  label="Дополнительные замечания"
                  value={diaryData.notes}
                  onChange={(e) =>
                    setDiaryData((prev) => ({ ...prev, notes: e.target.value }))
                  }
                  placeholder="Дополнительная информация..."
                />
              </Grid>
            </Grid>
          </Box>
        </DialogContent>
        <DialogActions>
          <Button onClick={onClose}>Отмена</Button>
          <Button
            variant="contained"
            onClick={handleSave}
            disabled={createDiaryMutation.isPending}
            startIcon={<EventNoteIcon />}
          >
            {createDiaryMutation.isPending ? 'Сохранение...' : 'Сохранить дневник'}
          </Button>
        </DialogActions>
      </Dialog>
    </LocalizationProvider>
  )
}

