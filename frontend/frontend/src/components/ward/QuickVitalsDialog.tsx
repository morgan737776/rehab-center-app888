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
} from '@mui/material'
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query'
import { clinicalObservationsService } from '@/services/clinical/clinicalObservations.service'
import { encountersService } from '@/services/clinical/encounters.service'
import { useSnackbar } from 'notistack'
import type { PatientDto } from '@/types/patients.types'
import { EncounterStatus } from '@/types/clinical.types'

interface QuickVitalsDialogProps {
  open: boolean
  onClose: () => void
  patient: PatientDto
}

/**
 * ⭐ РЕЖИМ ОБХОД (Ward Round Mode v4.1)
 * Диалог быстрого ввода жизненно важных показателей
 */
export const QuickVitalsDialog: React.FC<QuickVitalsDialogProps> = ({
  open,
  onClose,
  patient,
}) => {
  const { enqueueSnackbar } = useSnackbar()
  const queryClient = useQueryClient()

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

  const [vitals, setVitals] = useState({
    bloodPressureSystolic: '',
    bloodPressureDiastolic: '',
    heartRate: '',
    temperature: '',
    respiratoryRate: '',
    spO2: '',
  })

  const saveVitalsMutation = useMutation({
    mutationFn: async (data: typeof vitals) => {
      if (!activeEncounter) {
        throw new Error('Нет активного случая обслуживания для пациента')
      }

      // Создаем клиническое наблюдение для каждого показателя
      const observations = []
      const now = new Date().toISOString()

      if (data.bloodPressureSystolic && data.bloodPressureDiastolic) {
        observations.push({
          encounterId: activeEncounter.id,
          category: 'Vitals',
          code: 'BloodPressure',
          displayName: 'Артериальное давление',
          value: JSON.stringify({
            systolic: parseFloat(data.bloodPressureSystolic),
            diastolic: parseFloat(data.bloodPressureDiastolic),
            unit: 'mmHg',
          }),
          effectiveDateTime: now,
          status: 'final',
        })
      }

      if (data.heartRate) {
        observations.push({
          encounterId: activeEncounter.id,
          category: 'Vitals',
          code: 'HeartRate',
          displayName: 'Пульс',
          value: JSON.stringify({
            value: parseFloat(data.heartRate),
            unit: 'bpm',
          }),
          effectiveDateTime: now,
          status: 'final',
        })
      }

      if (data.temperature) {
        observations.push({
          encounterId: activeEncounter.id,
          category: 'Vitals',
          code: 'BodyTemp',
          displayName: 'Температура тела',
          value: JSON.stringify({
            value: parseFloat(data.temperature),
            unit: '°C',
          }),
          effectiveDateTime: now,
          status: 'final',
        })
      }

      if (data.respiratoryRate) {
        observations.push({
          encounterId: activeEncounter.id,
          category: 'Vitals',
          code: 'RespiratoryRate',
          displayName: 'Частота дыхания',
          value: JSON.stringify({
            value: parseFloat(data.respiratoryRate),
            unit: 'breaths/min',
          }),
          effectiveDateTime: now,
          status: 'final',
        })
      }

      if (data.spO2) {
        observations.push({
          encounterId: activeEncounter.id,
          category: 'Vitals',
          code: 'SpO2',
          displayName: 'Насыщение кислородом',
          value: JSON.stringify({
            value: parseFloat(data.spO2),
            unit: '%',
          }),
          effectiveDateTime: now,
          status: 'final',
        })
      }

      // Сохраняем все наблюдения
      await Promise.all(
        observations.map((obs) => clinicalObservationsService.create(obs))
      )

      return observations.length
    },
    onSuccess: (count) => {
      queryClient.invalidateQueries({ queryKey: ['clinical-observations', patient.id] })
      queryClient.invalidateQueries({ queryKey: ['patient-context', patient.id] })
      enqueueSnackbar(`Сохранено показателей: ${count}`, { variant: 'success' })
      onClose()
      setVitals({
        bloodPressureSystolic: '',
        bloodPressureDiastolic: '',
        heartRate: '',
        temperature: '',
        respiratoryRate: '',
        spO2: '',
      })
    },
    onError: (error: any) => {
      enqueueSnackbar(
        error.response?.data?.error || 'Ошибка при сохранении показателей',
        { variant: 'error' }
      )
    },
  })

  const handleSave = () => {
    saveVitalsMutation.mutate(vitals)
  }

  return (
    <Dialog open={open} onClose={onClose} maxWidth="sm" fullWidth>
      <DialogTitle>
        Быстрый ввод показателей: {patient.lastName} {patient.firstName}
      </DialogTitle>
      <DialogContent>
        <Box sx={{ pt: 2 }}>
          <Grid container spacing={2}>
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
                  value={vitals.bloodPressureSystolic}
                  onChange={(e) =>
                    setVitals((prev) => ({ ...prev, bloodPressureSystolic: e.target.value }))
                  }
                  placeholder="120"
                />
                <TextField
                  fullWidth
                  label="Диастолическое"
                  type="number"
                  value={vitals.bloodPressureDiastolic}
                  onChange={(e) =>
                    setVitals((prev) => ({ ...prev, bloodPressureDiastolic: e.target.value }))
                  }
                  placeholder="80"
                />
              </Stack>
            </Grid>

            {/* Пульс */}
            <Grid item xs={12} sm={6}>
              <TextField
                fullWidth
                label="Пульс (уд/мин)"
                type="number"
                value={vitals.heartRate}
                onChange={(e) => setVitals((prev) => ({ ...prev, heartRate: e.target.value }))}
                placeholder="72"
              />
            </Grid>

            {/* Температура */}
            <Grid item xs={12} sm={6}>
              <TextField
                fullWidth
                label="Температура (°C)"
                type="number"
                value={vitals.temperature}
                onChange={(e) => setVitals((prev) => ({ ...prev, temperature: e.target.value }))}
                placeholder="36.6"
                inputProps={{ step: '0.1' }}
              />
            </Grid>

            {/* Частота дыхания */}
            <Grid item xs={12} sm={6}>
              <TextField
                fullWidth
                label="Частота дыхания (вдох/мин)"
                type="number"
                value={vitals.respiratoryRate}
                onChange={(e) =>
                  setVitals((prev) => ({ ...prev, respiratoryRate: e.target.value }))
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
                value={vitals.spO2}
                onChange={(e) => setVitals((prev) => ({ ...prev, spO2: e.target.value }))}
                placeholder="98"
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
          disabled={saveVitalsMutation.isPending}
        >
          {saveVitalsMutation.isPending ? 'Сохранение...' : 'Сохранить'}
        </Button>
      </DialogActions>
    </Dialog>
  )
}

