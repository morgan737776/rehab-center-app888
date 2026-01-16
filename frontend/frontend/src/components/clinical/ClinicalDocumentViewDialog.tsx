import React, { useState, useEffect } from 'react'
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
  Chip,
  Divider,
  CircularProgress,
  Alert,
} from '@mui/material'
import CloseIcon from '@mui/icons-material/Close'
import PrintIcon from '@mui/icons-material/Print'
import CheckCircleIcon from '@mui/icons-material/CheckCircle'
import DescriptionIcon from '@mui/icons-material/Description'
import PictureAsPdfIcon from '@mui/icons-material/PictureAsPdf'
import ViewSidebarIcon from '@mui/icons-material/ViewSidebar'
import { SplitViewLayout } from './SplitViewLayout'
import { DocumentHistoryPanel } from './DocumentHistoryPanel'
import { ClinicalDocumentDetailView } from './ClinicalDocumentDetailView'
import { useQuery } from '@tanstack/react-query'
import { clinicalDocumentsService } from '@/services/clinical/clinicalDocuments.service'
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

interface ClinicalDocumentViewDialogProps {
  open: boolean
  documentId: string | null
  onClose: () => void
  onEdit?: (document: ClinicalDocument) => void
  onPrint?: (document: ClinicalDocument) => void
}

export const ClinicalDocumentViewDialog: React.FC<ClinicalDocumentViewDialogProps> = ({
  open,
  documentId,
  onClose,
  onEdit,
  onPrint,
}) => {
  const [showSplitView, setShowSplitView] = useState(false)
  
  const { data: document, isLoading, error } = useQuery({
    queryKey: ['clinical-document', documentId],
    queryFn: () => clinicalDocumentsService.getById(documentId!),
    enabled: !!documentId && open,
  })

  const handlePrint = async () => {
    if (document) {
      if (onPrint) {
        onPrint(document)
      } else {
        try {
          // Открываем предпросмотр для печати
          const html = await clinicalDocumentsService.getPreview(document.id)
          const printWindow = window.open('', '_blank')
          if (printWindow) {
            printWindow.document.write(html)
            printWindow.document.close()
            printWindow.onload = () => {
              printWindow.print()
            }
          }
        } catch (error) {
          console.error('Ошибка при печати документа:', error)
          alert('Ошибка при печати документа')
        }
      }
    }
  }

  const handleExportPdf = async () => {
    if (document) {
      try {
        const blob = await clinicalDocumentsService.exportToPdf(document.id)
        const url = window.URL.createObjectURL(blob)
        const link = window.document.createElement('a')
        link.href = url
        link.download = `${document.title.replace(/\s+/g, '_')}_${document.id}.pdf`
        window.document.body.appendChild(link)
        link.click()
        window.document.body.removeChild(link)
        window.URL.revokeObjectURL(url)
      } catch (error) {
        console.error('Ошибка при экспорте в PDF:', error)
        alert('Ошибка при экспорте в PDF')
      }
    }
  }

  // Сбрасываем Split View при закрытии диалога
  useEffect(() => {
    if (!open) {
      setShowSplitView(false)
    }
  }, [open])

  if (!open || !documentId) return null

  // Если включен Split View, показываем его вместо обычного диалога
  if (showSplitView && document) {
    return (
      <Dialog open={open} onClose={onClose} maxWidth="xl" fullWidth fullScreen>
        <DialogTitle>
          <Stack direction="row" justifyContent="space-between" alignItems="center">
            <Typography variant="h6">{document.title}</Typography>
            <IconButton onClick={() => setShowSplitView(false)} size="small">
              <CloseIcon />
            </IconButton>
          </Stack>
        </DialogTitle>
        <DialogContent dividers sx={{ p: 0, height: 'calc(100vh - 120px)' }}>
          <SplitViewLayout
            leftContent={<ClinicalDocumentDetailView document={document} />}
            rightContent={
              <DocumentHistoryPanel
                patientId={document.patientId}
                currentDocumentId={document.id}
                encounterId={document.encounterId}
              />
            }
            leftTitle="Клинический документ"
            rightTitle="История и лабораторные данные"
            defaultLeftWidth={50}
            onClose={() => setShowSplitView(false)}
          />
        </DialogContent>
      </Dialog>
    )
  }

  return (
    <Dialog open={open} onClose={onClose} maxWidth="md" fullWidth>
      <DialogTitle>
        <Stack direction="row" justifyContent="space-between" alignItems="center">
          <Stack direction="row" spacing={1} alignItems="center">
            <DescriptionIcon />
            <Typography variant="h6">Просмотр документа</Typography>
          </Stack>
          <Stack direction="row" spacing={1} alignItems="center">
            {document && (
              <Button
                variant="outlined"
                size="small"
                startIcon={<ViewSidebarIcon />}
                onClick={() => setShowSplitView(true)}
                title="Открыть в разделенном режиме"
              >
                Split View
              </Button>
            )}
            <IconButton onClick={onClose} size="small">
              <CloseIcon />
            </IconButton>
          </Stack>
        </Stack>
      </DialogTitle>

      <DialogContent dividers>
        {isLoading && (
          <Box sx={{ display: 'flex', justifyContent: 'center', p: 4 }}>
            <CircularProgress />
          </Box>
        )}

        {error && (
          <Alert severity="error">
            Ошибка при загрузке документа: {error instanceof Error ? error.message : 'Неизвестная ошибка'}
          </Alert>
        )}

        {document && (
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
        )}
      </DialogContent>

      <DialogActions>
        <Button onClick={onClose}>Закрыть</Button>
        {document && !document.isSigned && onEdit && (
          <Button variant="contained" onClick={() => onEdit(document)}>
            Редактировать
          </Button>
        )}
        {document && (
          <>
            <Button variant="outlined" startIcon={<PictureAsPdfIcon />} onClick={handleExportPdf}>
              PDF
            </Button>
            <Button variant="outlined" startIcon={<PrintIcon />} onClick={handlePrint}>
              Печать
            </Button>
          </>
        )}
      </DialogActions>
    </Dialog>
  )
}

