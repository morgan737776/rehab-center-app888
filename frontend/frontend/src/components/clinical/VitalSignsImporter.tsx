import React, { useMemo } from 'react'
import { Button, Tooltip, IconButton, Chip, Alert, Stack, Box, Typography } from '@mui/material'
import { CloudDownload as ImportIcon, Refresh as RefreshIcon, CheckCircle as CheckIcon, Info as InfoIcon } from '@mui/icons-material'
import { useQuery } from '@tanstack/react-query'
import { clinicalDocumentsService } from '@/services/clinical/clinicalDocuments.service'
import type { ClinicalDocument } from '@/types/clinical.types'

/**
 * Компонент для динамического импорта витальных показателей
 * Позволяет автоматически подтягивать последние витальные данные из других документов
 */
interface VitalSigns {
  bloodPressureSystolic?: number
  bloodPressureDiastolic?: number
  heartRate?: number
  temperature?: number
  respiratoryRate?: number
  spO2?: number
  source?: string // Источник данных (например, "Последний осмотр")
  date?: string
}

interface VitalSignsImporterProps {
  encounterId: string
  patientId?: string
  onImport: (vitals: VitalSigns) => void
  currentVitals?: VitalSigns
}

export const VitalSignsImporter: React.FC<VitalSignsImporterProps> = ({
  encounterId,
  patientId,
  onImport,
  currentVitals,
}) => {
  // Загружаем документы из текущего encounter
  const { data: encounterDocuments = [], refetch, isLoading } = useQuery({
    queryKey: ['encounter-documents-for-vitals', encounterId],
    queryFn: () => clinicalDocumentsService.getByEncounterId(encounterId),
    enabled: true,
  })

  // Извлекаем витальные показатели из последних документов
  const latestVitals = useMemo((): VitalSigns | null => {
    // Находим документы с витальными показателями, отсортированные по дате
    const documentsWithVitals = encounterDocuments
      .filter(doc => 
        doc.bloodPressureSystolic !== undefined ||
        doc.heartRate !== undefined ||
        doc.temperature !== undefined
      )
      .sort((a, b) => 
        new Date(b.examinationDate).getTime() - new Date(a.examinationDate).getTime()
      )

    if (documentsWithVitals.length === 0) {
      return null
    }

    const latestDoc = documentsWithVitals[0]
    
    return {
      bloodPressureSystolic: latestDoc.bloodPressureSystolic,
      bloodPressureDiastolic: latestDoc.bloodPressureDiastolic,
      heartRate: latestDoc.heartRate,
      temperature: latestDoc.temperature,
      respiratoryRate: latestDoc.respiratoryRate,
      spO2: latestDoc.spO2,
      source: `Последний осмотр ${latestDoc.examinationDate ? new Date(latestDoc.examinationDate).toLocaleDateString('ru-RU') : ''}`,
      date: latestDoc.examinationDate,
    }
  }, [encounterDocuments])

  const handleImportLatest = () => {
    if (latestVitals) {
      onImport(latestVitals)
    } else {
      console.log('Нет доступных витальных показателей для импорта')
    }
  }

  // Проверяем, есть ли новые данные по сравнению с текущими
  const hasNewVitals = latestVitals && (
    latestVitals.bloodPressureSystolic !== currentVitals?.bloodPressureSystolic ||
    latestVitals.heartRate !== currentVitals?.heartRate ||
    latestVitals.temperature !== currentVitals?.temperature
  )
  
  // Проверяем, отличаются ли данные
  const hasDifferentVitals = latestVitals && (
    latestVitals.bloodPressureSystolic && latestVitals.bloodPressureSystolic !== currentVitals?.bloodPressureSystolic ||
    latestVitals.bloodPressureDiastolic && latestVitals.bloodPressureDiastolic !== currentVitals?.bloodPressureDiastolic ||
    latestVitals.heartRate && latestVitals.heartRate !== currentVitals?.heartRate ||
    latestVitals.temperature && latestVitals.temperature !== currentVitals?.temperature ||
    latestVitals.respiratoryRate && latestVitals.respiratoryRate !== currentVitals?.respiratoryRate ||
    latestVitals.spO2 && latestVitals.spO2 !== currentVitals?.spO2
  )

  if (!latestVitals) {
    return null
  }

  return (
    <Box sx={{ mb: 2, p: 1.5, bgcolor: 'background.default', borderRadius: 1, border: '1px solid', borderColor: 'divider' }}>
      <Stack spacing={1}>
        <Stack direction="row" spacing={1} alignItems="center" flexWrap="wrap">
          <Tooltip 
            title={
              latestVitals.source 
                ? `Импортировать последние витальные показатели: ${latestVitals.source}`
                : 'Импортировать последние витальные показатели из предыдущих документов'
            }
          >
            <Button
              variant={hasDifferentVitals ? 'contained' : 'outlined'}
              size="small"
              startIcon={<ImportIcon />}
              onClick={handleImportLatest}
              disabled={isLoading}
              color={hasDifferentVitals ? 'primary' : 'inherit'}
            >
              Вставить последнее измерение
            </Button>
          </Tooltip>
          
          <IconButton
            size="small"
            onClick={() => refetch()}
            disabled={isLoading}
            title="Обновить список доступных измерений"
          >
            <RefreshIcon />
          </IconButton>

          {latestVitals.bloodPressureSystolic && latestVitals.bloodPressureDiastolic && (
            <Chip
              icon={<CheckIcon />}
              label={`АД: ${latestVitals.bloodPressureSystolic}/${latestVitals.bloodPressureDiastolic} мм рт.ст.`}
              size="small"
              color={hasDifferentVitals ? 'primary' : 'default'}
              variant={hasDifferentVitals ? 'filled' : 'outlined'}
            />
          )}

          {latestVitals.heartRate && (
            <Chip
              label={`Пульс: ${latestVitals.heartRate} уд/мин`}
              size="small"
              color={hasDifferentVitals ? 'primary' : 'default'}
              variant={hasDifferentVitals ? 'filled' : 'outlined'}
            />
          )}

          {latestVitals.temperature && (
            <Chip
              label={`Температура: ${latestVitals.temperature.toFixed(1)} °C`}
              size="small"
              color={hasDifferentVitals ? 'primary' : 'default'}
              variant={hasDifferentVitals ? 'filled' : 'outlined'}
            />
          )}
        </Stack>

        {hasDifferentVitals && (
          <Alert 
            severity="info" 
            icon={<InfoIcon />}
            sx={{ py: 0.5, fontSize: '0.75rem' }}
          >
            Доступны новые витальные показатели из {latestVitals.source || 'предыдущего осмотра'}. 
            Нажмите кнопку выше для автоматического заполнения полей.
          </Alert>
        )}

        {latestVitals.source && (
          <Typography variant="caption" color="text.secondary" sx={{ display: 'flex', alignItems: 'center', gap: 0.5 }}>
            <InfoIcon sx={{ fontSize: 14 }} />
            Источник: {latestVitals.source}
          </Typography>
        )}
      </Stack>
    </Box>
  )
}

