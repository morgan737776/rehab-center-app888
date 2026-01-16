import React from 'react'
import { Box, Typography, Stack, Chip, Divider } from '@mui/material'
import CheckCircleIcon from '@mui/icons-material/CheckCircle'
import { ClinicalDocumentType } from '@/types/clinical.types'
import type { ClinicalDocument } from '@/types/clinical.types'
import { format, parseISO } from 'date-fns'
import { ru } from 'date-fns/locale'

const DOCUMENT_TYPE_LABELS: Record<ClinicalDocumentType, string> = {
  [ClinicalDocumentType.SOAPNote]: 'SOAP-протокол',
  [ClinicalDocumentType.ProgressNote]: 'Дневниковая запись',
  [ClinicalDocumentType.DischargeSummary]: 'Выписной эпикриз',
  [ClinicalDocumentType.ConsultationNote]: 'Консультативное заключение',
  [ClinicalDocumentType.ProcedureNote]: 'Протокол процедуры',
  [ClinicalDocumentType.LabResult]: 'Результат лабораторного исследования',
  [ClinicalDocumentType.ImagingResult]: 'Результат инструментального исследования',
}

interface ClinicalDocumentDetailViewProps {
  document: ClinicalDocument
}

/**
 * ⭐ SPLIT VIEW (Разделенный экран v4.1)
 * Компонент для отображения детальной информации о клиническом документе
 * Используется в левой панели Split View
 */
export const ClinicalDocumentDetailView: React.FC<ClinicalDocumentDetailViewProps> = ({ document }) => {
  return (
    <Box>
      {/* Заголовок и статус */}
      <Stack spacing={2}>
        <Box>
          <Typography variant="h6" gutterBottom>
            {document.title}
          </Typography>
          <Stack direction="row" spacing={1} sx={{ mt: 1 }}>
            {document.isSigned ? (
              <Chip
                icon={<CheckCircleIcon />}
                label="Подписан"
                color="success"
                size="small"
              />
            ) : (
              <Chip label="Черновик" color="warning" size="small" />
            )}
            {document.versionNumber > 1 && (
              <Chip label={`Версия ${document.versionNumber}`} size="small" variant="outlined" />
            )}
          </Stack>
        </Box>

        <Divider />

        {/* Информация о документе */}
        <Stack spacing={1}>
          <Typography variant="body2" color="text.secondary">
            <strong>Тип документа:</strong> {DOCUMENT_TYPE_LABELS[document.documentType] || document.documentType}
          </Typography>
          <Typography variant="body2" color="text.secondary">
            <strong>Врач:</strong> {document.staffName}
          </Typography>
          <Typography variant="body2" color="text.secondary">
            <strong>Пациент:</strong> {document.patientName}
          </Typography>
          <Typography variant="body2" color="text.secondary">
            <strong>Дата осмотра:</strong>{' '}
            {format(parseISO(document.examinationDate), 'dd.MM.yyyy HH:mm', { locale: ru })}
          </Typography>
          {document.primaryDiagnosisICD10 && (
            <Typography variant="body2" color="text.secondary">
              <strong>Диагноз:</strong> {document.primaryDiagnosisICD10}
              {document.primaryDiagnosisDescription && ` - ${document.primaryDiagnosisDescription}`}
            </Typography>
          )}
          {document.signedAt && (
            <Typography variant="body2" color="text.secondary">
              <strong>Подписан:</strong>{' '}
              {format(parseISO(document.signedAt), 'dd.MM.yyyy HH:mm', { locale: ru })}
            </Typography>
          )}
        </Stack>

        <Divider />

        {/* Содержимое документа */}
        <Box>
          <Typography variant="subtitle2" gutterBottom>
            Содержимое:
          </Typography>
          <Box
            sx={{
              mt: 2,
              p: 2,
              bgcolor: 'background.default',
              borderRadius: 1,
              border: '1px solid',
              borderColor: 'divider',
              minHeight: '200px',
              maxHeight: '500px',
              overflowY: 'auto',
              '& p': {
                marginBottom: '0.5em',
              },
              '& ul, & ol': {
                paddingLeft: '1.5em',
                marginBottom: '0.5em',
              },
              '& h1, & h2, & h3': {
                marginTop: '1em',
                marginBottom: '0.5em',
              },
            }}
          >
            {document.textContent ? (
              <Typography
                variant="body2"
                component="div"
                sx={{ whiteSpace: 'pre-wrap' }}
                dangerouslySetInnerHTML={{ __html: document.textContent }}
              />
            ) : (
              <Typography variant="body2" color="text.secondary">
                Содержимое документа отсутствует
              </Typography>
            )}
          </Box>
        </Box>
      </Stack>
    </Box>
  )
}
