import React, { useEffect } from 'react'
import {
  Dialog,
  DialogTitle,
  DialogContent,
  DialogActions,
  Button,
  Box,
  Typography,
  IconButton,
  Stack,
  TextField,
  Alert,
  CircularProgress,
} from '@mui/material'
import CloseIcon from '@mui/icons-material/Close'
import SaveIcon from '@mui/icons-material/Save'
import { useForm, Controller } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import { useMutation, useQueryClient } from '@tanstack/react-query'
import { clinicalDocumentsService } from '@/services/clinical/clinicalDocuments.service'
import type { ClinicalDocument, UpdateClinicalDocumentDto } from '@/types/clinical.types'
import { queryKeys } from '@/config/queryKeys'
import { invalidateAfterDocumentCreation } from '@/utils/InvalidationStrategies'
import { medicalEventBus } from '@/services/MedicalEventBus'
import { format, parseISO } from 'date-fns'
import { ru } from 'date-fns/locale'
import { clinicalDocumentSchema, type ClinicalDocumentInput } from '@/schemas/clinical.schemas'
import { MedicalDocumentEditor } from './MedicalDocumentEditor'

interface ClinicalDocumentEditDialogProps {
  open: boolean
  document: ClinicalDocument | null
  onClose: () => void
  onSave?: (document: ClinicalDocument) => void
}

export const ClinicalDocumentEditDialog: React.FC<ClinicalDocumentEditDialogProps> = ({
  open,
  document,
  onClose,
  onSave,
}) => {
  const queryClient = useQueryClient()

  const {
    control,
    handleSubmit,
    reset,
    formState: { errors, isDirty },
  } = useForm<ClinicalDocumentInput>({
    resolver: zodResolver(clinicalDocumentSchema),
    mode: 'onBlur', // Валидация при потере фокуса
    defaultValues: {
      title: '',
      textContent: '',
      examinationDate: format(new Date(), 'yyyy-MM-dd'),
    },
  })

  useEffect(() => {
    if (document && open) {
      reset({
        title: document.title || '',
        textContent: document.textContent || '',
        examinationDate: document.examinationDate
          ? format(parseISO(document.examinationDate), 'yyyy-MM-dd')
          : format(new Date(), 'yyyy-MM-dd'),
      })
    }
  }, [document, open, reset])

  const updateMutation = useMutation({
    mutationFn: (dto: UpdateClinicalDocumentDto) =>
      clinicalDocumentsService.update(document!.id, dto),
    onSuccess: (updatedDocument) => {
      // Используем централизованную стратегию инвалидации
      if (updatedDocument.patientId) {
        invalidateAfterDocumentCreation(queryClient, {
          documentId: updatedDocument.id,
          patientId: updatedDocument.patientId,
          encounterId: updatedDocument.encounterId,
        })
      } else {
        // Fallback для старых записей без patientId
        queryClient.invalidateQueries({ queryKey: queryKeys.clinical.documents.detail(updatedDocument.id) })
        queryClient.invalidateQueries({ queryKey: queryKeys.clinical.documents.all })
        if (updatedDocument.encounterId) {
          queryClient.invalidateQueries({ queryKey: queryKeys.clinical.documents.byEncounter(updatedDocument.encounterId) })
        }
      }
      
      // Emit событие для синхронизации
      if (updatedDocument.patientId) {
        medicalEventBus.emit('DOCUMENT_UPDATED', {
          documentId: updatedDocument.id,
          patientId: updatedDocument.patientId,
        })
      }
      
      if (onSave) {
        onSave(updatedDocument)
      }
      onClose()
    },
  })

  const onSubmit = (data: ClinicalDocumentInput) => {
    if (!document) return

    const dto: UpdateClinicalDocumentDto = {
      title: data.title.trim() || undefined,
      textContent: data.textContent.trim() || undefined,
      examinationDate: data.examinationDate ? new Date(data.examinationDate).toISOString() : undefined,
    }

    updateMutation.mutate(dto)
  }

  const handleClose = () => {
    if (!updateMutation.isPending) {
      reset()
      onClose()
    }
  }

  if (!document) return null

  return (
    <Dialog open={open} onClose={handleClose} maxWidth="lg" fullWidth>
      <DialogTitle>
        <Stack direction="row" justifyContent="space-between" alignItems="center">
          <Typography variant="h6">Редактирование черновика</Typography>
          <IconButton onClick={handleClose} size="small" disabled={updateMutation.isPending}>
            <CloseIcon />
          </IconButton>
        </Stack>
      </DialogTitle>

      <DialogContent dividers>
        <Stack spacing={3} sx={{ mt: 1 }}>
          {updateMutation.isError && (
            <Alert severity="error">
              Ошибка при сохранении: {updateMutation.error instanceof Error ? updateMutation.error.message : 'Неизвестная ошибка'}
            </Alert>
          )}

          <Controller
            name="title"
            control={control}
            render={({ field }) => (
              <TextField
                {...field}
                label="Название документа"
                fullWidth
                required
                disabled={updateMutation.isPending}
                error={!!errors.title}
                helperText={errors.title?.message as string}
              />
            )}
          />

          <Controller
            name="examinationDate"
            control={control}
            render={({ field }) => (
              <TextField
                {...field}
                label="Дата осмотра"
                type="date"
                fullWidth
                InputLabelProps={{ shrink: true }}
                disabled={updateMutation.isPending}
                error={!!errors.examinationDate}
                helperText={errors.examinationDate?.message as string}
              />
            )}
          />

          <Controller
            name="textContent"
            control={control}
            render={({ field }) => (
              <Box>
                <Typography variant="subtitle2" sx={{ mb: 1, fontWeight: 600 }}>
                  Содержимое документа
                </Typography>
                {errors.textContent && (
                  <Typography variant="caption" color="error" sx={{ mb: 1, display: 'block' }}>
                    {errors.textContent.message as string}
                  </Typography>
                )}
                <MedicalDocumentEditor
                  value={field.value || ''}
                  onChange={field.onChange}
                  onBlur={field.onBlur}
                  disabled={updateMutation.isPending}
                  placeholder="Введите текст осмотра. Используйте кнопки форматирования и разделы для удобного заполнения."
                  minHeight={500}
                />
              </Box>
            )}
          />

          <Alert severity="info">
            После сохранения будет создана новая версия документа. Текущая версия сохранится в истории.
          </Alert>
        </Stack>
      </DialogContent>

      <DialogActions>
        <Button onClick={handleClose} disabled={updateMutation.isPending}>
          Отмена
        </Button>
        <Button
          variant="contained"
          startIcon={updateMutation.isPending ? <CircularProgress size={16} /> : <SaveIcon />}
          onClick={handleSubmit(onSubmit)}
          disabled={updateMutation.isPending || !isDirty}
        >
          Сохранить
        </Button>
      </DialogActions>
    </Dialog>
  )
}

