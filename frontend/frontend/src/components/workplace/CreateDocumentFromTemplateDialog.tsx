import React, { useState, useEffect } from 'react'
import {
  Dialog,
  DialogTitle,
  DialogContent,
  DialogActions,
  Button,
  Box,
  Typography,
  Stack,
  Alert,
  CircularProgress,
  Divider,
  Paper,
} from '@mui/material'
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query'
import { useNavigate } from 'react-router-dom'
import { SmartAssessmentForm } from '@/components/clinical/SmartAssessmentForm'
import { encountersService } from '@/services/clinical/encounters.service'
import { clinicalDocumentsService } from '@/services/clinical/clinicalDocuments.service'
import { useAuthStore } from '@/stores/authStore'
import type { DocTemplate } from '@/types/smartAssessments.types'
import { EncounterType, EncounterClass, EncounterStatus } from '@/types/clinical.types'
import { toast } from '@/utils/toast'
import { queryKeys } from '@/config/queryKeys'
import CheckCircleIcon from '@mui/icons-material/CheckCircle'

interface CreateDocumentFromTemplateDialogProps {
  open: boolean
  template: DocTemplate | null
  patientId: string
  patientName: string
  onClose: () => void
  onSuccess?: () => void
}

export const CreateDocumentFromTemplateDialog: React.FC<CreateDocumentFromTemplateDialogProps> = ({
  open,
  template,
  patientId,
  patientName,
  onClose,
  onSuccess,
}) => {
  const navigate = useNavigate()
  const queryClient = useQueryClient()
  const { user } = useAuthStore()
  const [encounterId, setEncounterId] = useState<string | null>(null)
  const [documentCreated, setDocumentCreated] = useState(false)

  // Получение предыдущих документов пациента для автозаполнения
  const { data: previousDocuments = [] } = useQuery({
    queryKey: queryKeys.patient.previousDocuments(patientId),
    queryFn: async () => {
      return await clinicalDocumentsService.getAll({ patientId })
    },
    enabled: !!patientId && open,
  })

  // Поиск или создание Encounter
  const { data: encounters = [] } = useQuery({
    queryKey: queryKeys.clinical.encounters.byPatient(patientId),
    queryFn: async () => {
      return await encountersService.getAll({ patientId })
    },
    enabled: !!patientId && open,
  })

  // Создание Encounter, если нет активного
  const createEncounterMutation = useMutation({
    mutationFn: async () => {
      return await encountersService.create({
        patientId,
        staffId: user?.staffId,
        startTime: new Date().toISOString(),
        type: EncounterType.Visit,
        class: EncounterClass.Ambulatory,
      })
    },
    onSuccess: (encounter) => {
      setEncounterId(encounter.id)
    },
  })

  // Инициализация Encounter при открытии диалога
  useEffect(() => {
    if (open && patientId && !encounterId) {
      // Ищем активный Encounter
      const activeEncounter = encounters.find((e: any) => 
        e.status === EncounterStatus.InProgress || 
        e.status === EncounterStatus.Scheduled ||
        e.status === 2 || // InProgress
        e.status === 1    // Scheduled
      )

      if (activeEncounter) {
        setEncounterId(activeEncounter.id)
      } else {
        // Создаем новый Encounter
        createEncounterMutation.mutate()
      }
    }
  }, [open, patientId, encounters, encounterId])

  const handleDocumentCreated = () => {
    setDocumentCreated(true)
    // Используем централизованную стратегию инвалидации
    // (будет вызвана через invalidateAfterTemplateUsage в TemplateUseDialog)
    queryClient.invalidateQueries({ queryKey: queryKeys.clinical.documents.all })
    queryClient.invalidateQueries({ queryKey: queryKeys.workplace.drafts(user?.staffId) })
    queryClient.invalidateQueries({ queryKey: queryKeys.clinical.documents.byPatient(patientId) })
    toast.success('Документ успешно создан')
    
    // Через 1 секунду закрываем диалог и переходим к редактированию
    setTimeout(() => {
      onSuccess?.()
      onClose()
      // Навигация будет выполнена в SmartAssessmentForm через onSuccess
    }, 1000)
  }

  if (!template || !encounterId) {
    return (
      <Dialog open={open} onClose={onClose} maxWidth="sm" fullWidth>
        <DialogContent>
          <Box sx={{ display: 'flex', justifyContent: 'center', py: 4 }}>
            <CircularProgress />
          </Box>
        </DialogContent>
      </Dialog>
    )
  }

  if (documentCreated) {
    return (
      <Dialog open={open} onClose={onClose} maxWidth="sm" fullWidth>
        <DialogContent>
          <Stack spacing={2} alignItems="center" sx={{ py: 4 }}>
            <CheckCircleIcon sx={{ fontSize: 64, color: 'success.main' }} />
            <Typography variant="h6" color="success.main">
              Документ успешно создан!
            </Typography>
            <Typography variant="body2" color="text.secondary" align="center">
              Документ сохранен в ЭМК пациента, разделе "Клиника" и "Моем кабинете"
            </Typography>
          </Stack>
        </DialogContent>
        <DialogActions>
          <Button onClick={onClose} variant="contained">
            Закрыть
          </Button>
        </DialogActions>
      </Dialog>
    )
  }

  // Подготовка данных для автозаполнения
  const autoFillData: Record<string, any> = {}
  if (previousDocuments.length > 0 && template) {
    // Берем данные из последнего документа того же типа (visitStage)
    const lastSimilarDoc = previousDocuments
      .filter((doc: any) => {
        // Сравниваем по visitStage или documentType
        return doc.templateId === template.id || 
               doc.documentType === template.visitStage ||
               (doc.structuredData && Object.keys(doc.structuredData).length > 0)
      })
      .sort((a: any, b: any) => 
        new Date(b.examinationDate || b.createdAt).getTime() - 
        new Date(a.examinationDate || a.createdAt).getTime()
      )[0]

    if (lastSimilarDoc?.structuredData) {
      try {
        const parsed = typeof lastSimilarDoc.structuredData === 'string'
          ? JSON.parse(lastSimilarDoc.structuredData)
          : lastSimilarDoc.structuredData
        // Копируем данные для автозаполнения
        Object.assign(autoFillData, parsed)
      } catch (e) {
        console.warn('Не удалось распарсить structuredData из предыдущего документа', e)
      }
    }
  }

  return (
    <Dialog open={open} onClose={onClose} maxWidth="lg" fullWidth>
      <DialogTitle>
        <Stack direction="row" spacing={2} alignItems="center">
          <Typography variant="h6">Создание документа из шаблона</Typography>
        </Stack>
      </DialogTitle>

      <DialogContent dividers>
        <Stack spacing={3} sx={{ mt: 1 }}>
          <Paper sx={{ p: 2, bgcolor: 'background.default' }}>
            <Typography variant="subtitle2" gutterBottom>
              Пациент: <strong>{patientName}</strong>
            </Typography>
            <Typography variant="subtitle2" gutterBottom>
              Шаблон: <strong>{template.title}</strong>
            </Typography>
            {template.description && (
              <Typography variant="body2" color="text.secondary" sx={{ mt: 1 }}>
                {template.description}
              </Typography>
            )}
          </Paper>

          {previousDocuments.length > 0 && (
            <Alert severity="info">
              <Typography variant="body2">
                Найдено {previousDocuments.length} предыдущих документов для этого пациента.
                {Object.keys(autoFillData).length > 0 
                  ? ' Данные будут автоматически заполнены из последнего осмотра.'
                  : ' Заполните все поля вручную.'}
              </Typography>
            </Alert>
          )}

          {previousDocuments.length === 0 && (
            <Alert severity="success">
              <Typography variant="body2">
                Это будет первый осмотр для данного пациента. Заполните все поля вручную.
              </Typography>
            </Alert>
          )}

          <Divider />

          {encounterId && (
            <SmartAssessmentForm
              encounterId={encounterId}
              onSuccess={() => {
                handleDocumentCreated()
              }}
              onCancel={onClose}
            />
          )}
        </Stack>
      </DialogContent>
    </Dialog>
  )
}

