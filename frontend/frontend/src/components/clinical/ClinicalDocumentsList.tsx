import React, { useState, useEffect } from 'react'
import {
  Box,
  Typography,
  Table,
  TableBody,
  TableCell,
  TableContainer,
  TableHead,
  TableRow,
  Paper,
  Chip,
  IconButton,
  Button,
  Alert,
  Stack,
  Tooltip,
  Dialog,
  DialogTitle,
  DialogContent,
  DialogActions,
  TextField,
  FormControl,
  InputLabel,
  Select,
  MenuItem,
  Grid,
  Autocomplete,
  CircularProgress,
  Tabs,
  Tab,
  Divider,
  Accordion,
  AccordionSummary,
  AccordionDetails,
} from '@mui/material'
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query'
import { queryKeys } from '@/config/queryKeys'
import { medicalEventBus } from '@/services/MedicalEventBus'
import { LoadingSpinner } from '@/components/common/LoadingSpinner'
import { clinicalDocumentsService } from '@/services/clinical/clinicalDocuments.service'
import { ClinicalDocumentType } from '@/types/clinical.types'
import type { ClinicalDocument, CreateClinicalDocumentDto } from '@/types/clinical.types'
import { useAuthStore } from '@/stores/authStore'
import { api } from '@/services/api'
import { icd10Service } from '@/services/icd10.service'
import { documentGenerationService, type DocumentTemplate } from '@/services/documentGeneration.service'
import { encountersService } from '@/services/clinical/encounters.service'
import AddIcon from '@mui/icons-material/Add'
import VisibilityIcon from '@mui/icons-material/Visibility'
import EditIcon from '@mui/icons-material/Edit'
import CheckCircleIcon from '@mui/icons-material/CheckCircle'
import DescriptionIcon from '@mui/icons-material/Description'
import ExpandMoreIcon from '@mui/icons-material/ExpandMore'
import CloseIcon from '@mui/icons-material/Close'
import PrintIcon from '@mui/icons-material/Print'
import PictureAsPdfIcon from '@mui/icons-material/PictureAsPdf'
import DescriptionOutlinedIcon from '@mui/icons-material/DescriptionOutlined'
import { format, parseISO } from 'date-fns'
import { ru } from 'date-fns/locale'
import { QuickTextMacros } from './QuickTextMacros'
import { VitalSignsImporter } from './VitalSignsImporter'
import { OrderSets } from './OrderSets'
import { VoiceInput } from './VoiceInput'
import { BodyMap, type BodyAnnotation } from './BodyMap'
import { ClinicalCalculators } from './ClinicalCalculators'
import { DraftRestoreDialog } from './DraftRestoreDialog'
import { useAutoSave } from '@/hooks/useAutoSave'
import { offlineService } from '@/services/offline.service'

interface ClinicalDocumentsListProps {
  encounterId: string
  onSelectDocument?: (document: ClinicalDocument) => void
}

const DOCUMENT_TYPE_LABELS: Record<ClinicalDocumentType, string> = {
  [ClinicalDocumentType.SOAPNote]: 'SOAP-протокол',
  [ClinicalDocumentType.ProgressNote]: 'Дневниковая запись',
  [ClinicalDocumentType.DischargeSummary]: 'Выписной эпикриз',
  [ClinicalDocumentType.ConsultationNote]: 'Консультативное заключение',
  [ClinicalDocumentType.ProcedureNote]: 'Протокол процедуры',
  [ClinicalDocumentType.LabResult]: 'Результат лабораторного исследования',
  [ClinicalDocumentType.ImagingResult]: 'Результат инструментального исследования',
}

export const ClinicalDocumentsList: React.FC<ClinicalDocumentsListProps> = ({
  encounterId,
  onSelectDocument,
}) => {
  const [createDialogOpen, setCreateDialogOpen] = useState(false)
  const [viewDialogOpen, setViewDialogOpen] = useState(false)
  const [editDialogOpen, setEditDialogOpen] = useState(false)
  const [selectedDocument, setSelectedDocument] = useState<ClinicalDocument | null>(null)
  const [soapTab, setSoapTab] = useState(0)
  const [showDraftDialog, setShowDraftDialog] = useState(false)
  const [bodyAnnotations, setBodyAnnotations] = useState<BodyAnnotation[]>([])
  const { user } = useAuthStore()
  const queryClient = useQueryClient()

  // Форма создания документа
  const [formData, setFormData] = useState<CreateClinicalDocumentDto>({
    encounterId,
    staffId: user?.staffId || '',
    title: '',
    documentType: ClinicalDocumentType.SOAPNote,
    examinationDate: new Date().toISOString(),
    structuredData: {},
    textContent: '',
  })

  // SOAP данные
  const [soapData, setSoapData] = useState({
    subjective: {
      chiefComplaint: '',
      historyOfPresentIllness: '',
      pastMedicalHistory: '',
      medications: '',
      allergies: '',
      socialHistory: '',
      familyHistory: '',
    },
    objective: {
      vitalSigns: {
        bloodPressureSystolic: '',
        bloodPressureDiastolic: '',
        heartRate: '',
        temperature: '',
        respiratoryRate: '',
        spO2: '',
      },
      physicalExamination: '',
      laboratoryResults: '',
      imagingResults: '',
    },
    assessment: {
      primaryDiagnosis: '',
      primaryDiagnosisICD10: '',
      differentialDiagnosis: '',
      complications: '',
      riskFactors: '',
    },
    plan: {
      treatmentPlan: '',
      medications: '',
      procedures: '',
      followUp: '',
      patientEducation: '',
    },
  })

  // Поиск МКБ-10
  const [icd10SearchQuery, setIcd10SearchQuery] = useState('')

  // Выбор шаблона
  const [selectedTemplate, setSelectedTemplate] = useState<DocumentTemplate | null>(null)

  const { data: documents, isLoading, error } = useQuery({
    queryKey: queryKeys.clinical.documents.byEncounter(encounterId),
    queryFn: () => clinicalDocumentsService.getByEncounterId(encounterId),
  })

  // Подписка на события создания документов для этого encounter
  useEffect(() => {
    const unsubscribe = medicalEventBus.on('DOCUMENT_CREATED', (data) => {
      if (data.encounterId === encounterId) {
        console.log('[ClinicalDocumentsList] Получено событие DOCUMENT_CREATED для encounter, обновляем список')
        queryClient.invalidateQueries({
          queryKey: queryKeys.clinical.documents.byEncounter(encounterId),
        })
        queryClient.refetchQueries({
          queryKey: queryKeys.clinical.documents.byEncounter(encounterId),
        })
      }
    })

    return () => {
      unsubscribe()
    }
  }, [encounterId, queryClient])

  // Получаем данные encounter для patientId
  const { data: encounter } = useQuery({
    queryKey: ['encounter', encounterId],
    queryFn: () => encountersService.getById(encounterId),
    enabled: !!encounterId,
  })

  // Автосохранение черновика
  const draftKey = `clinical-document-draft-${encounterId}-${user?.staffId || 'anonymous'}`
  const { restore, clear, getLastSavedTime } = useAutoSave({
    key: draftKey,
    data: { formData, soapData, bodyAnnotations },
    interval: 5000, // Сохранять каждые 5 секунд
    enabled: createDialogOpen, // Включать только когда диалог открыт
    // Убрали onRestore, чтобы избежать бесконечного цикла
    // Восстановление будет происходить только по явному запросу через restore()
  })

  // Проверка наличия черновика при открытии диалога (только один раз)
  const hasCheckedDraftRef = React.useRef(false)
  useEffect(() => {
    if (createDialogOpen && !hasCheckedDraftRef.current) {
      const lastSaved = getLastSavedTime()
      if (lastSaved) {
        setShowDraftDialog(true)
        hasCheckedDraftRef.current = true
      }
    }
    // Сбрасываем флаг при закрытии диалога
    if (!createDialogOpen) {
      hasCheckedDraftRef.current = false
    }
  }, [createDialogOpen]) // Убрали getLastSavedTime из зависимостей

  // Загрузка шаблонов осмотров врачей
  const { data: examinationTemplates = [] } = useQuery({
    queryKey: ['examination-templates'],
    queryFn: () => documentGenerationService.getTemplates('Осмотр врача'),
    enabled: createDialogOpen,
  })

  const { data: icd10Codes = [], isLoading: searchingICD10 } = useQuery({
    queryKey: ['icd10-search', icd10SearchQuery],
    queryFn: async () => {
      if (icd10SearchQuery.length < 1) {
        // Если запрос пустой, загружаем первые 50 популярных кодов
        const codes = await icd10Service.search(undefined, 50)
        return codes.map(item => ({ code: item.code, description: item.description }))
      }
      const codes = await icd10Service.search(icd10SearchQuery, 50)
      return codes.map(item => ({ code: item.code, description: item.description }))
    },
    enabled: createDialogOpen || icd10SearchQuery.length >= 1, // Загружаем когда диалог открыт или есть поисковый запрос
    staleTime: 5 * 60 * 1000, // Кэш на 5 минут
  })

  const createMutation = useMutation({
    mutationFn: async (dto: CreateClinicalDocumentDto) => {
      // Проверяем, есть ли подключение к интернету
      if (!offlineService.isOnline() && offlineService.isAvailable()) {
        // Если офлайн, добавляем операцию в очередь
        const operationId = await offlineService.enqueueOperation(
          'CREATE_CLINICAL_DOCUMENT',
          { document: dto },
          'normal'
        )
        
        // Возвращаем локальный результат для оптимистичного обновления
        return {
          id: `offline-${operationId}`,
          ...dto,
          createdAt: new Date().toISOString(),
          versionNumber: 1,
          isCurrentVersion: true,
          isSigned: false,
          encounterId: dto.encounterId,
          staffId: dto.staffId,
        } as ClinicalDocument
      }
      
      // Если онлайн, выполняем запрос напрямую
      return clinicalDocumentsService.create(dto)
    },
    onSuccess: (data) => {
      queryClient.invalidateQueries({ queryKey: queryKeys.clinical.documents.byEncounter(encounterId) })
      // Emit событие для синхронизации
      if (data.patientId) {
        medicalEventBus.emit('DOCUMENT_CREATED', {
          documentId: data.id,
          patientId: data.patientId,
          encounterId: data.encounterId,
        })
      }
      // Очистка черновика после успешного создания
      clear()
      setCreateDialogOpen(false)
      
      // Показываем уведомление, если операция добавлена в очередь
      if (data.id.startsWith('offline-')) {
        console.log('[ClinicalDocumentsList] Операция добавлена в очередь для синхронизации при восстановлении подключения')
      }
      // Сброс формы
      setFormData({
        encounterId,
        staffId: user?.staffId || '',
        title: '',
        documentType: ClinicalDocumentType.SOAPNote,
        examinationDate: new Date().toISOString(),
        structuredData: {},
        textContent: '',
      })
      setSoapData({
        subjective: {
          chiefComplaint: '',
          historyOfPresentIllness: '',
          pastMedicalHistory: '',
          medications: '',
          allergies: '',
          socialHistory: '',
          familyHistory: '',
        },
        objective: {
          vitalSigns: {
            bloodPressureSystolic: '',
            bloodPressureDiastolic: '',
            heartRate: '',
            temperature: '',
            respiratoryRate: '',
            spO2: '',
          },
          physicalExamination: '',
          laboratoryResults: '',
          imagingResults: '',
        },
        assessment: {
          primaryDiagnosis: '',
          primaryDiagnosisICD10: '',
          differentialDiagnosis: '',
          complications: '',
          riskFactors: '',
        },
        plan: {
          treatmentPlan: '',
          medications: '',
          procedures: '',
          followUp: '',
          patientEducation: '',
        },
      })
      setSelectedTemplate(null)
      setSoapTab(0)
    },
  })

  const updateMutation = useMutation({
    mutationFn: async ({ id, dto }: { id: string; dto: any }) => {
      // Проверяем, есть ли подключение к интернету
      if (!offlineService.isOnline() && offlineService.isAvailable()) {
        // Если офлайн и это не временная запись, добавляем операцию в очередь
        if (!id.startsWith('offline-')) {
          const operationId = await offlineService.enqueueOperation(
            'UPDATE_CLINICAL_DOCUMENT',
            { documentId: id, document: dto },
            'normal'
          )
          
          // Возвращаем локальный результат для оптимистичного обновления
          return {
            id,
            ...dto,
            modifiedAt: new Date().toISOString(),
          } as ClinicalDocument
        }
        
        // Если это временная запись, просто возвращаем обновленные данные
        return { id, ...dto } as ClinicalDocument
      }
      
      // Если онлайн, выполняем запрос напрямую
      return clinicalDocumentsService.update(id, dto)
    },
    onSuccess: (data) => {
      queryClient.invalidateQueries({ queryKey: queryKeys.clinical.documents.byEncounter(encounterId) })
      // Emit событие для синхронизации
      if (data.patientId) {
        medicalEventBus.emit('DOCUMENT_UPDATED', {
          documentId: data.id,
          patientId: data.patientId,
        })
      }
      setEditDialogOpen(false)
      setSelectedDocument(null)
      
      // Показываем уведомление, если операция добавлена в очередь
      if (data.id && !data.id.startsWith('offline-') && !offlineService.isOnline()) {
        console.log('[ClinicalDocumentsList] Операция обновления добавлена в очередь для синхронизации при восстановлении подключения')
      }
    },
  })

  const handleView = async (document: ClinicalDocument) => {
    setSelectedDocument(document)
    setViewDialogOpen(true)
  }

  const handleEdit = async (document: ClinicalDocument) => {
    if (document.isSigned) {
      alert('Нельзя редактировать подписанный документ')
      return
    }
    const fullDocument = await clinicalDocumentsService.getById(document.id)
    setSelectedDocument(fullDocument)
    setEditDialogOpen(true)
  }

  const handlePrint = async (document: ClinicalDocument) => {
    try {
      const previewHtml = await clinicalDocumentsService.getPreview(document.id)
      const printWindow = window.open('', '_blank')
      if (printWindow) {
        printWindow.document.write(previewHtml)
        printWindow.document.close()
        setTimeout(() => {
          printWindow.print()
        }, 250)
      }
    } catch (error) {
      console.error('Ошибка печати:', error)
      alert('Ошибка при печати документа')
    }
  }

  const handleExportToPdf = async (doc: ClinicalDocument) => {
    try {
      const blob = await clinicalDocumentsService.exportToPdf(doc.id)
      const url = window.URL.createObjectURL(blob)
      const a = window.document.createElement('a')
      a.href = url
      a.download = `${doc.title || 'document'}.pdf`
      window.document.body.appendChild(a)
      a.click()
      window.URL.revokeObjectURL(url)
      window.document.body.removeChild(a)
    } catch (error) {
      console.error('Ошибка экспорта в PDF:', error)
      alert('Ошибка при экспорте документа в PDF')
    }
  }

  const handleExportToDocx = async (doc: ClinicalDocument) => {
    try {
      const blob = await clinicalDocumentsService.exportToDocx(doc.id)
      const url = window.URL.createObjectURL(blob)
      const a = window.document.createElement('a')
      a.href = url
      a.download = `${doc.title || 'document'}.docx`
      window.document.body.appendChild(a)
      a.click()
      window.URL.revokeObjectURL(url)
      window.document.body.removeChild(a)
    } catch (error) {
      console.error('Ошибка экспорта в DOCX:', error)
      alert('Ошибка при экспорте документа в DOCX')
    }
  }

  // Обработчик выбора шаблона
  const handleTemplateSelect = (template: DocumentTemplate | null) => {
    setSelectedTemplate(template)
    if (template) {
      // Автоматически заполняем название и тип документа из шаблона
      setFormData(prev => ({
        ...prev,
        title: template.name,
        templateId: template.id,
      }))
      
      // Если в шаблоне есть поля, можно предзаполнить структуру
      // (в данном случае оставляем пользователю возможность заполнить все поля вручную)
    }
  }

  const handleCreate = () => {
    if (!user?.staffId) {
      alert('Необходимо быть авторизованным сотрудником')
      return
    }

    // Формируем structuredData из SOAP данных
    const structuredData = {
      soap: soapData,
      vitalSigns: {
        systolic: soapData.objective.vitalSigns.bloodPressureSystolic ? parseInt(soapData.objective.vitalSigns.bloodPressureSystolic) : null,
        diastolic: soapData.objective.vitalSigns.bloodPressureDiastolic ? parseInt(soapData.objective.vitalSigns.bloodPressureDiastolic) : null,
        heartRate: soapData.objective.vitalSigns.heartRate ? parseInt(soapData.objective.vitalSigns.heartRate) : null,
        temperature: soapData.objective.vitalSigns.temperature ? parseFloat(soapData.objective.vitalSigns.temperature) : null,
        respiratoryRate: soapData.objective.vitalSigns.respiratoryRate ? parseInt(soapData.objective.vitalSigns.respiratoryRate) : null,
        spO2: soapData.objective.vitalSigns.spO2 ? parseInt(soapData.objective.vitalSigns.spO2) : null,
      },
      templateId: selectedTemplate?.id,
      templateName: selectedTemplate?.name,
    }

    const dto: CreateClinicalDocumentDto = {
      ...formData,
      staffId: user.staffId,
      templateId: selectedTemplate?.id,
      structuredData: JSON.stringify(structuredData),
    }

    createMutation.mutate(dto)
  }

  // Сброс формы при закрытии диалога
  const handleDialogClose = () => {
    setCreateDialogOpen(false)
    setSelectedTemplate(null)
    setFormData({
      encounterId,
      staffId: user?.staffId || '',
      title: '',
      documentType: ClinicalDocumentType.SOAPNote,
      examinationDate: new Date().toISOString(),
      structuredData: {},
      textContent: '',
    })
    setSoapTab(0)
  }

  if (isLoading) return <LoadingSpinner />

  if (error) {
    return (
      <Alert severity="error">
        Ошибка при загрузке документов: {error instanceof Error ? error.message : 'Неизвестная ошибка'}
      </Alert>
    )
  }

  const documentsList = documents || []

  return (
    <Box>
      <Stack direction="row" justifyContent="space-between" alignItems="center" sx={{ mb: 2 }}>
        <Typography variant="h6">Клинические документы</Typography>
        <Button variant="contained" startIcon={<AddIcon />} onClick={() => setCreateDialogOpen(true)}>
          Создать документ
        </Button>
      </Stack>

      <TableContainer component={Paper}>
        <Table>
          <TableHead>
            <TableRow>
              <TableCell>Название</TableCell>
              <TableCell>Тип</TableCell>
              <TableCell>Врач</TableCell>
              <TableCell>Дата осмотра</TableCell>
              <TableCell>Диагноз</TableCell>
              <TableCell>Статус</TableCell>
              <TableCell>Действия</TableCell>
            </TableRow>
          </TableHead>
          <TableBody>
            {documentsList.length === 0 ? (
              <TableRow>
                <TableCell colSpan={7} align="center">
                  <Typography variant="body2" color="text.secondary">
                    Документы не найдены
                  </Typography>
                </TableCell>
              </TableRow>
            ) : (
              documentsList.map((document) => (
                <TableRow key={document.id} hover>
                  <TableCell>
                    <Stack direction="row" alignItems="center" spacing={1}>
                      <DescriptionIcon fontSize="small" color="action" />
                      <Typography variant="body2">{document.title}</Typography>
                      {document.versionNumber > 1 && (
                        <Chip label={`v${document.versionNumber}`} size="small" variant="outlined" />
                      )}
                    </Stack>
                  </TableCell>
                  <TableCell>
                    {DOCUMENT_TYPE_LABELS[document.documentType] || document.documentType}
                  </TableCell>
                  <TableCell>{document.staffName}</TableCell>
                  <TableCell>
                    {format(parseISO(document.examinationDate), 'dd.MM.yyyy', { locale: ru })}
                  </TableCell>
                  <TableCell>
                    {document.primaryDiagnosisICD10 && (
                      <Tooltip title={document.primaryDiagnosisDescription || ''}>
                        <Typography variant="body2" noWrap sx={{ maxWidth: 150 }}>
                          {document.primaryDiagnosisICD10}
                        </Typography>
                      </Tooltip>
                    )}
                  </TableCell>
                  <TableCell>
                    {document.isSigned ? (
                      <Chip
                        icon={<CheckCircleIcon />}
                        label="Подписан"
                        color="success"
                        size="small"
                      />
                    ) : (
                      <Chip label="Черновик" size="small" />
                    )}
                  </TableCell>
                  <TableCell>
                    <Stack direction="row" spacing={1}>
                      <Tooltip title="Просмотр">
                        <IconButton
                          size="small"
                          onClick={() => handleView(document)}
                        >
                          <VisibilityIcon />
                        </IconButton>
                      </Tooltip>
                      {!document.isSigned && (
                        <Tooltip title="Редактировать">
                          <IconButton
                            size="small"
                            onClick={() => handleEdit(document)}
                          >
                            <EditIcon />
                          </IconButton>
                        </Tooltip>
                      )}
                      <Tooltip title="Печать">
                        <IconButton
                          size="small"
                          onClick={() => handlePrint(document)}
                        >
                          <PrintIcon />
                        </IconButton>
                      </Tooltip>
                    </Stack>
                  </TableCell>
                </TableRow>
              ))
            )}
          </TableBody>
        </Table>
      </TableContainer>

      {/* Диалог восстановления черновика */}
      <DraftRestoreDialog
        open={showDraftDialog}
        draftKey={draftKey}
        lastSavedTime={showDraftDialog ? getLastSavedTime() : null}
        onRestore={() => {
          const restored = restore()
          if (restored) {
            if (restored.formData) setFormData(restored.formData)
            if (restored.soapData) setSoapData(restored.soapData)
            if (restored.bodyAnnotations) setBodyAnnotations(restored.bodyAnnotations)
          }
          setShowDraftDialog(false)
        }}
        onDiscard={() => {
          clear()
          setShowDraftDialog(false)
        }}
        onCancel={() => setShowDraftDialog(false)}
      />

      {/* Диалог создания документа */}
      <Dialog 
        open={createDialogOpen} 
        onClose={handleDialogClose}
        maxWidth="md" 
        fullWidth
        PaperProps={{
          sx: { maxHeight: '90vh' }
        }}
      >
        <DialogTitle>
          <Stack direction="row" justifyContent="space-between" alignItems="center">
            <Typography variant="h6">Создать клинический документ</Typography>
            <IconButton onClick={handleDialogClose} size="small">
              <CloseIcon />
            </IconButton>
          </Stack>
        </DialogTitle>
        <DialogContent dividers>
          <Stack spacing={3}>
            {/* Выбор шаблона */}
            <Box>
              <Typography variant="subtitle1" gutterBottom fontWeight="bold">
                Шаблон осмотра (согласно Приказу Минздрава РФ №1030н)
              </Typography>
              <Autocomplete
                options={examinationTemplates}
                getOptionLabel={(option) => option.name || ''}
                value={selectedTemplate}
                onChange={(_, value) => handleTemplateSelect(value)}
                renderInput={(params) => (
                  <TextField
                    {...params}
                    label="Выберите шаблон осмотра"
                    placeholder="Начните вводить название шаблона (например: терапевт, невролог, реабилитолог)"
                    helperText={selectedTemplate?.description || "Выберите шаблон осмотра для автоматического заполнения формы"}
                  />
                )}
                renderOption={(props, option) => (
                  <Box component="li" {...props}>
                    <Box sx={{ flex: 1 }}>
                      <Typography variant="body1">{option.name}</Typography>
                      {option.description && (
                        <Typography variant="caption" color="text.secondary" display="block">
                          {option.description}
                        </Typography>
                      )}
                    </Box>
                  </Box>
                )}
                sx={{ mt: 1 }}
              />
            </Box>

            <Divider />

            {/* Основная информация */}
            <Box>
              <Typography variant="subtitle1" gutterBottom fontWeight="bold">
                Основная информация
              </Typography>
              <Grid container spacing={2} sx={{ mt: 1 }}>
                <Grid item xs={12} md={6}>
                  <TextField
                    fullWidth
                    label="Название документа"
                    value={formData.title}
                    onChange={(e) => setFormData(prev => ({ ...prev, title: e.target.value }))}
                    required
                    placeholder={selectedTemplate?.name || "Например: Осмотр кардиолога"}
                  />
                </Grid>
                <Grid item xs={12} md={6}>
                  <FormControl fullWidth required>
                    <InputLabel>Тип документа</InputLabel>
                    <Select
                      value={formData.documentType}
                      label="Тип документа"
                      onChange={(e) => setFormData(prev => ({ ...prev, documentType: e.target.value as ClinicalDocumentType }))}
                    >
                      {Object.entries(DOCUMENT_TYPE_LABELS).map(([value, label]) => (
                        <MenuItem key={value} value={parseInt(value)}>
                          {label}
                        </MenuItem>
                      ))}
                    </Select>
                  </FormControl>
                </Grid>
                <Grid item xs={12} md={6}>
                  <TextField
                    fullWidth
                    type="datetime-local"
                    label="Дата осмотра"
                    value={formData.examinationDate ? formData.examinationDate.slice(0, 16) : ''}
                    onChange={(e) => setFormData(prev => ({ ...prev, examinationDate: e.target.value ? new Date(e.target.value).toISOString() : new Date().toISOString() }))}
                    InputLabelProps={{ shrink: true }}
                    required
                  />
                </Grid>
              </Grid>
            </Box>

            <Divider />

            {/* SOAP-протокол */}
            <Box>
              <Typography variant="subtitle1" gutterBottom fontWeight="bold">
                SOAP-протокол (Согласно Приказу Минздрава РФ №1030н)
              </Typography>
              
              <Tabs value={soapTab} onChange={(_, newValue) => setSoapTab(newValue)} sx={{ mb: 2 }}>
                <Tab label="Subjective (S)" />
                <Tab label="Objective (O)" />
                <Tab label="Assessment (A)" />
                <Tab label="Plan (P)" />
                <Tab label="Витальные показатели" />
                <Tab label="Схема тела" />
                <Tab label="Калькуляторы" />
              </Tabs>

              {/* Subjective */}
              {soapTab === 0 && (
                <Stack spacing={2}>
                  {/* Макросы и шаблоны для субъективных данных */}
                  <QuickTextMacros
                    category="subjective"
                    onInsert={(text) => setSoapData(prev => ({
                      ...prev,
                      subjective: { ...prev.subjective, chiefComplaint: text }
                    }))}
                    currentValue={soapData.subjective.chiefComplaint}
                  />
                  {/* Голосовой ввод для жалоб */}
                  <VoiceInput
                    onTranscript={(text) => {
                      setSoapData(prev => ({
                        ...prev,
                        subjective: { 
                          ...prev.subjective, 
                          chiefComplaint: prev.subjective.chiefComplaint 
                            ? prev.subjective.chiefComplaint + ' ' + text 
                            : text 
                        }
                      }))
                    }}
                    language="ru-RU"
                    continuous={false}
                    interimResults={true}
                  />
                  <TextField
                    fullWidth
                    label="Основная жалоба (Chief Complaint)"
                    multiline
                    rows={2}
                    value={soapData.subjective.chiefComplaint}
                    onChange={(e) => setSoapData(prev => ({
                      ...prev,
                      subjective: { ...prev.subjective, chiefComplaint: e.target.value }
                    }))}
                    required
                    helperText="Жалобы пациента на момент осмотра. Используйте шаблоны выше, голосовой ввод или введите .макрос и нажмите Tab"
                  />
                  <TextField
                    fullWidth
                    label="Анамнез настоящего заболевания (History of Present Illness)"
                    multiline
                    rows={3}
                    value={soapData.subjective.historyOfPresentIllness}
                    onChange={(e) => setSoapData(prev => ({
                      ...prev,
                      subjective: { ...prev.subjective, historyOfPresentIllness: e.target.value }
                    }))}
                    helperText="Развитие заболевания, течение, предшествующее лечение"
                  />
                  <TextField
                    fullWidth
                    label="История болезни (Past Medical History)"
                    multiline
                    rows={2}
                    value={soapData.subjective.pastMedicalHistory}
                    onChange={(e) => setSoapData(prev => ({
                      ...prev,
                      subjective: { ...prev.subjective, pastMedicalHistory: e.target.value }
                    }))}
                    helperText="Перенесенные заболевания, операции"
                  />
                  <TextField
                    fullWidth
                    label="Принимаемые лекарства"
                    multiline
                    rows={2}
                    value={soapData.subjective.medications}
                    onChange={(e) => setSoapData(prev => ({
                      ...prev,
                      subjective: { ...prev.subjective, medications: e.target.value }
                    }))}
                    helperText="Текущая медикаментозная терапия"
                  />
                  <TextField
                    fullWidth
                    label="Аллергии и непереносимости"
                    value={soapData.subjective.allergies}
                    onChange={(e) => setSoapData(prev => ({
                      ...prev,
                      subjective: { ...prev.subjective, allergies: e.target.value }
                    }))}
                    helperText="Аллергические реакции на лекарства, продукты и др."
                  />
                  <TextField
                    fullWidth
                    label="Социальный анамнез"
                    multiline
                    rows={2}
                    value={soapData.subjective.socialHistory}
                    onChange={(e) => setSoapData(prev => ({
                      ...prev,
                      subjective: { ...prev.subjective, socialHistory: e.target.value }
                    }))}
                    helperText="Образ жизни, вредные привычки, условия труда и быта"
                  />
                  <TextField
                    fullWidth
                    label="Семейный анамнез"
                    multiline
                    rows={2}
                    value={soapData.subjective.familyHistory}
                    onChange={(e) => setSoapData(prev => ({
                      ...prev,
                      subjective: { ...prev.subjective, familyHistory: e.target.value }
                    }))}
                    helperText="Наследственные заболевания, заболевания родственников"
                  />
                </Stack>
              )}

              {/* Objective */}
              {soapTab === 1 && (
                <Stack spacing={2}>
                  {/* Макросы и шаблоны для физикального обследования */}
                  <QuickTextMacros
                    category="objective"
                    section="general"
                    onInsert={(text) => setSoapData(prev => ({
                      ...prev,
                      objective: { ...prev.objective, physicalExamination: text }
                    }))}
                    currentValue={soapData.objective.physicalExamination}
                  />
                  <TextField
                    fullWidth
                    label="Физикальное обследование"
                    multiline
                    rows={6}
                    value={soapData.objective.physicalExamination}
                    onChange={(e) => setSoapData(prev => ({
                      ...prev,
                      objective: { ...prev.objective, physicalExamination: e.target.value }
                    }))}
                    required
                    helperText="Результаты объективного осмотра: состояние сознания, кожные покровы, органы и системы"
                  />
                  <TextField
                    fullWidth
                    label="Результаты лабораторных исследований"
                    multiline
                    rows={3}
                    value={soapData.objective.laboratoryResults}
                    onChange={(e) => setSoapData(prev => ({
                      ...prev,
                      objective: { ...prev.objective, laboratoryResults: e.target.value }
                    }))}
                    helperText="Анализы крови, мочи, биохимия и др."
                  />
                  <TextField
                    fullWidth
                    label="Результаты инструментальных исследований"
                    multiline
                    rows={3}
                    value={soapData.objective.imagingResults}
                    onChange={(e) => setSoapData(prev => ({
                      ...prev,
                      objective: { ...prev.objective, imagingResults: e.target.value }
                    }))}
                    helperText="УЗИ, ЭКГ, Рентген, КТ, МРТ и др."
                  />
                </Stack>
              )}

              {/* Assessment */}
              {soapTab === 2 && (
                <Stack spacing={2}>
                  <Autocomplete
                    options={icd10Codes}
                    getOptionLabel={(option) => `${option.code} - ${option.description}`}
                    loading={searchingICD10}
                    onInputChange={(_, value) => setIcd10SearchQuery(value)}
                    onChange={(_, value) => {
                      if (value) {
                        setSoapData(prev => ({
                          ...prev,
                          assessment: {
                            ...prev.assessment,
                            primaryDiagnosisICD10: value.code,
                            primaryDiagnosis: value.description
                          }
                        }))
                      }
                    }}
                    renderInput={(params) => (
                      <TextField
                        {...params}
                        label="Основной диагноз (МКБ-10)"
                        placeholder="Введите код или название диагноза"
                        InputProps={{
                          ...params.InputProps,
                          endAdornment: (
                            <>
                              {searchingICD10 ? <CircularProgress size={20} /> : null}
                              {params.InputProps.endAdornment}
                            </>
                          ),
                        }}
                      />
                    )}
                  />
                  <TextField
                    fullWidth
                    label="Основной диагноз (описание)"
                    value={soapData.assessment.primaryDiagnosis}
                    onChange={(e) => setSoapData(prev => ({
                      ...prev,
                      assessment: { ...prev.assessment, primaryDiagnosis: e.target.value }
                    }))}
                    required
                  />
                  
                  {/* Интеллектуальные подсказки - Order Sets по диагнозу */}
                  {soapData.assessment.primaryDiagnosisICD10 && (
                    <OrderSets
                      diagnosisICD10={soapData.assessment.primaryDiagnosisICD10}
                      onSelectItems={(items) => {
                        // Формируем текст назначений из выбранных элементов
                        const medicationsText = items
                          .filter(item => item.type === 'medication')
                          .map(item => `${item.name}${item.details ? ` - ${item.details}` : ''}`)
                          .join('\n')
                        
                        const proceduresText = items
                          .filter(item => item.type === 'procedure' || item.type === 'lab' || item.type === 'imaging')
                          .map(item => `${item.name}${item.details ? ` - ${item.details}` : ''}`)
                          .join('\n')
                        
                        const instructionsText = items
                          .filter(item => item.type === 'instruction' || item.type === 'diet')
                          .map(item => `${item.name}${item.details ? ` - ${item.details}` : ''}`)
                          .join('\n')
                        
                        // Обновляем план лечения
                        setSoapData(prev => ({
                          ...prev,
                          plan: {
                            ...prev.plan,
                            medications: prev.plan.medications 
                              ? `${prev.plan.medications}\n${medicationsText}`.trim()
                              : medicationsText,
                            procedures: prev.plan.procedures
                              ? `${prev.plan.procedures}\n${proceduresText}`.trim()
                              : proceduresText,
                            patientEducation: prev.plan.patientEducation
                              ? `${prev.plan.patientEducation}\n${instructionsText}`.trim()
                              : instructionsText,
                          }
                        }))
                      }}
                    />
                  )}
                  <TextField
                    fullWidth
                    label="Дифференциальный диагноз"
                    multiline
                    rows={2}
                    value={soapData.assessment.differentialDiagnosis}
                    onChange={(e) => setSoapData(prev => ({
                      ...prev,
                      assessment: { ...prev.assessment, differentialDiagnosis: e.target.value }
                    }))}
                    helperText="Предположительные диагнозы, требующие исключения"
                  />
                  <TextField
                    fullWidth
                    label="Осложнения"
                    multiline
                    rows={2}
                    value={soapData.assessment.complications}
                    onChange={(e) => setSoapData(prev => ({
                      ...prev,
                      assessment: { ...prev.assessment, complications: e.target.value }
                    }))}
                  />
                  <TextField
                    fullWidth
                    label="Факторы риска"
                    multiline
                    rows={2}
                    value={soapData.assessment.riskFactors}
                    onChange={(e) => setSoapData(prev => ({
                      ...prev,
                      assessment: { ...prev.assessment, riskFactors: e.target.value }
                    }))}
                    helperText="Факторы риска прогрессирования заболевания"
                  />
                </Stack>
              )}

              {/* Plan */}
              {soapTab === 3 && (
                <Stack spacing={2}>
                  <TextField
                    fullWidth
                    label="План лечения"
                    multiline
                    rows={3}
                    value={soapData.plan.treatmentPlan}
                    onChange={(e) => setSoapData(prev => ({
                      ...prev,
                      plan: { ...prev.plan, treatmentPlan: e.target.value }
                    }))}
                    required
                    helperText="Общий план лечения и реабилитации"
                  />
                  <TextField
                    fullWidth
                    label="Назначенные лекарственные препараты"
                    multiline
                    rows={3}
                    value={soapData.plan.medications}
                    onChange={(e) => setSoapData(prev => ({
                      ...prev,
                      plan: { ...prev.plan, medications: e.target.value }
                    }))}
                    helperText="Лекарственная терапия, дозировки, режим приема"
                  />
                  <TextField
                    fullWidth
                    label="Назначенные процедуры и обследования"
                    multiline
                    rows={2}
                    value={soapData.plan.procedures}
                    onChange={(e) => setSoapData(prev => ({
                      ...prev,
                      plan: { ...prev.plan, procedures: e.target.value }
                    }))}
                    helperText="Физиотерапия, ЛФК, дополнительные обследования"
                  />
                  <TextField
                    fullWidth
                    label="План наблюдения"
                    multiline
                    rows={2}
                    value={soapData.plan.followUp}
                    onChange={(e) => setSoapData(prev => ({
                      ...prev,
                      plan: { ...prev.plan, followUp: e.target.value }
                    }))}
                    helperText="Сроки повторного осмотра, контрольных обследований"
                  />
                  <TextField
                    fullWidth
                    label="Обучение пациента"
                    multiline
                    rows={2}
                    value={soapData.plan.patientEducation}
                    onChange={(e) => setSoapData(prev => ({
                      ...prev,
                      plan: { ...prev.plan, patientEducation: e.target.value }
                    }))}
                    helperText="Рекомендации по образу жизни, самоконтролю"
                  />
                </Stack>
              )}

              {/* Витальные показатели */}
              {soapTab === 4 && (
                <Stack spacing={2}>
                  <Typography variant="body2" color="text.secondary" gutterBottom>
                    Витальные показатели (обязательны согласно Приказу Минздрава РФ №1030н)
                  </Typography>
                  
                  {/* Компонент динамического импорта витальных показателей */}
                  {encounter?.patientId && (
                    <VitalSignsImporter
                      encounterId={encounterId}
                      patientId={encounter.patientId}
                      onImport={(vitals) => {
                        setSoapData(prev => ({
                          ...prev,
                          objective: {
                            ...prev.objective,
                            vitalSigns: {
                              ...prev.objective.vitalSigns,
                              bloodPressureSystolic: vitals.bloodPressureSystolic?.toString() || '',
                              bloodPressureDiastolic: vitals.bloodPressureDiastolic?.toString() || '',
                              heartRate: vitals.heartRate?.toString() || '',
                              temperature: vitals.temperature?.toString() || '',
                              respiratoryRate: vitals.respiratoryRate?.toString() || '',
                              spO2: vitals.spO2?.toString() || '',
                            }
                          }
                        }))
                      }}
                      currentVitals={{
                        bloodPressureSystolic: soapData.objective.vitalSigns.bloodPressureSystolic ? 
                          parseInt(soapData.objective.vitalSigns.bloodPressureSystolic) : undefined,
                        bloodPressureDiastolic: soapData.objective.vitalSigns.bloodPressureDiastolic ? 
                          parseInt(soapData.objective.vitalSigns.bloodPressureDiastolic) : undefined,
                        heartRate: soapData.objective.vitalSigns.heartRate ? 
                          parseInt(soapData.objective.vitalSigns.heartRate) : undefined,
                        temperature: soapData.objective.vitalSigns.temperature ? 
                          parseFloat(soapData.objective.vitalSigns.temperature) : undefined,
                        respiratoryRate: soapData.objective.vitalSigns.respiratoryRate ? 
                          parseInt(soapData.objective.vitalSigns.respiratoryRate) : undefined,
                        spO2: soapData.objective.vitalSigns.spO2 ? 
                          parseInt(soapData.objective.vitalSigns.spO2) : undefined,
                      }}
                    />
                  )}
                  
                  <Grid container spacing={2}>
                    <Grid item xs={12} sm={6} md={4}>
                      <TextField
                        fullWidth
                        type="number"
                        label="АД систолическое (мм рт.ст.)"
                        value={soapData.objective.vitalSigns.bloodPressureSystolic}
                        onChange={(e) => setSoapData(prev => ({
                          ...prev,
                          objective: {
                            ...prev.objective,
                            vitalSigns: { ...prev.objective.vitalSigns, bloodPressureSystolic: e.target.value }
                          }
                        }))}
                        inputProps={{ min: 60, max: 250 }}
                      />
                    </Grid>
                    <Grid item xs={12} sm={6} md={4}>
                      <TextField
                        fullWidth
                        type="number"
                        label="АД диастолическое (мм рт.ст.)"
                        value={soapData.objective.vitalSigns.bloodPressureDiastolic}
                        onChange={(e) => setSoapData(prev => ({
                          ...prev,
                          objective: {
                            ...prev.objective,
                            vitalSigns: { ...prev.objective.vitalSigns, bloodPressureDiastolic: e.target.value }
                          }
                        }))}
                        inputProps={{ min: 40, max: 150 }}
                      />
                    </Grid>
                    <Grid item xs={12} sm={6} md={4}>
                      <TextField
                        fullWidth
                        type="number"
                        label="Пульс (уд/мин)"
                        value={soapData.objective.vitalSigns.heartRate}
                        onChange={(e) => setSoapData(prev => ({
                          ...prev,
                          objective: {
                            ...prev.objective,
                            vitalSigns: { ...prev.objective.vitalSigns, heartRate: e.target.value }
                          }
                        }))}
                        inputProps={{ min: 30, max: 220 }}
                      />
                    </Grid>
                    <Grid item xs={12} sm={6} md={4}>
                      <TextField
                        fullWidth
                        type="number"
                        label="Температура тела (°C)"
                        value={soapData.objective.vitalSigns.temperature}
                        onChange={(e) => setSoapData(prev => ({
                          ...prev,
                          objective: {
                            ...prev.objective,
                            vitalSigns: { ...prev.objective.vitalSigns, temperature: e.target.value }
                          }
                        }))}
                        inputProps={{ min: 35, max: 42, step: 0.1 }}
                      />
                    </Grid>
                    <Grid item xs={12} sm={6} md={4}>
                      <TextField
                        fullWidth
                        type="number"
                        label="Частота дыхания (в мин)"
                        value={soapData.objective.vitalSigns.respiratoryRate}
                        onChange={(e) => setSoapData(prev => ({
                          ...prev,
                          objective: {
                            ...prev.objective,
                            vitalSigns: { ...prev.objective.vitalSigns, respiratoryRate: e.target.value }
                          }
                        }))}
                        inputProps={{ min: 10, max: 50 }}
                      />
                    </Grid>
                    <Grid item xs={12} sm={6} md={4}>
                      <TextField
                        fullWidth
                        type="number"
                        label="SpO2 (%)"
                        value={soapData.objective.vitalSigns.spO2}
                        onChange={(e) => setSoapData(prev => ({
                          ...prev,
                          objective: {
                            ...prev.objective,
                            vitalSigns: { ...prev.objective.vitalSigns, spO2: e.target.value }
                          }
                        }))}
                        inputProps={{ min: 70, max: 100 }}
                        helperText="Насыщение крови кислородом"
                      />
                    </Grid>
                  </Grid>
                </Stack>
              )}

              {/* Схема тела */}
              {soapTab === 5 && (
                <BodyMap
                  annotations={bodyAnnotations}
                  onAnnotationsChange={setBodyAnnotations}
                  height={600}
                  readOnly={false}
                />
              )}

              {/* Клинические калькуляторы */}
              {soapTab === 6 && (
                <ClinicalCalculators
                  onResult={(calculator, result) => {
                    console.log(`${calculator}: ${result.value} ${result.unit} - ${result.interpretation}`)
                    // Автоматически заполнить поля на основе результата
                    if (calculator === 'bmi' && result.value) {
                      // Сохранить ИМТ в structuredData
                      setFormData(prev => ({
                        ...prev,
                        structuredData: {
                          ...prev.structuredData,
                          bmi: result.value,
                          bmiInterpretation: result.interpretation
                        }
                      }))
                    }
                  }}
                />
              )}
            </Box>

            <Divider />

            {/* Текстовое содержимое */}
            <Box>
              <Typography variant="subtitle1" gutterBottom fontWeight="bold">
                Текстовое содержание документа
              </Typography>
              {encounter?.patientId ? (
                <SmartTextArea
                  fullWidth
                  rows={6}
                  label="Полный текст документа (опционально)"
                  value={formData.textContent || ''}
                  onChange={(value) => setFormData(prev => ({ ...prev, textContent: value }))}
                  helperText="Полный текст документа для полнотекстового поиска. Заполняется автоматически из SOAP-данных или вводится вручную. Используйте точку (.) для автодополнения Smart Phrases."
                  patientId={encounter.patientId}
                  excludeDocumentId={selectedDocument?.id}
                />
              ) : (
                <TextField
                  fullWidth
                  multiline
                  rows={6}
                  label="Полный текст документа (опционально)"
                  value={formData.textContent || ''}
                  onChange={(e) => setFormData(prev => ({ ...prev, textContent: e.target.value }))}
                  helperText="Полный текст документа для полнотекстового поиска. Заполняется автоматически из SOAP-данных или вводится вручную."
                />
              )}
            </Box>
          </Stack>
        </DialogContent>
        <DialogActions sx={{ px: 3, pb: 2 }}>
          <Button onClick={handleDialogClose}>Отмена</Button>
          <Button
            variant="contained"
            onClick={handleCreate}
            disabled={createMutation.isPending || !formData.title || !user?.staffId}
            startIcon={createMutation.isPending ? <CircularProgress size={16} /> : <AddIcon />}
          >
            {createMutation.isPending ? 'Создание...' : 'Создать документ'}
          </Button>
        </DialogActions>
      </Dialog>

      {/* Диалог просмотра документа */}
      <Dialog
        open={viewDialogOpen}
        onClose={() => {
          setViewDialogOpen(false)
          setSelectedDocument(null)
        }}
        maxWidth="lg"
        fullWidth
      >
        <DialogTitle>
          <Stack direction="row" justifyContent="space-between" alignItems="center">
            <Typography variant="h6">{selectedDocument?.title || 'Просмотр документа'}</Typography>
            <Stack direction="row" spacing={1}>
              <Button
                variant="outlined"
                size="small"
                startIcon={<PrintIcon />}
                onClick={() => selectedDocument && handlePrint(selectedDocument)}
              >
                Печать
              </Button>
              <Button
                variant="outlined"
                size="small"
                startIcon={<PictureAsPdfIcon />}
                onClick={() => selectedDocument && handleExportToPdf(selectedDocument)}
              >
                PDF
              </Button>
              <Button
                variant="outlined"
                size="small"
                startIcon={<DescriptionOutlinedIcon />}
                onClick={() => selectedDocument && handleExportToDocx(selectedDocument)}
              >
                DOCX
              </Button>
              <IconButton
                size="small"
                onClick={() => {
                  setViewDialogOpen(false)
                  setSelectedDocument(null)
                }}
              >
                <CloseIcon />
              </IconButton>
            </Stack>
          </Stack>
        </DialogTitle>
        <DialogContent dividers>
          {selectedDocument && (
            <Box>
              <iframe
                srcDoc=""
                style={{ width: '100%', height: '600px', border: 'none' }}
                title="Document Preview"
                ref={(iframe) => {
                  if (iframe && selectedDocument) {
                    clinicalDocumentsService.getPreview(selectedDocument.id).then((html) => {
                      iframe.srcdoc = html
                    })
                  }
                }}
              />
            </Box>
          )}
        </DialogContent>
        <DialogActions>
          <Button onClick={() => {
            setViewDialogOpen(false)
            setSelectedDocument(null)
          }}>
            Закрыть
          </Button>
        </DialogActions>
      </Dialog>

      {/* Диалог редактирования документа */}
      <Dialog
        open={editDialogOpen}
        onClose={() => {
          setEditDialogOpen(false)
          setSelectedDocument(null)
        }}
        maxWidth="md"
        fullWidth
      >
        <DialogTitle>
          <Stack direction="row" justifyContent="space-between" alignItems="center">
            <Typography variant="h6">Редактирование документа</Typography>
            <IconButton
              size="small"
              onClick={() => {
                setEditDialogOpen(false)
                setSelectedDocument(null)
              }}
            >
              <CloseIcon />
            </IconButton>
          </Stack>
        </DialogTitle>
        <DialogContent dividers>
          {selectedDocument && (
            <Alert severity="info" sx={{ mb: 2 }}>
              Редактирование документа создаст новую версию. Текущая версия будет сохранена.
            </Alert>
          )}
          <TextField
            fullWidth
            label="Название документа"
            value={selectedDocument?.title || ''}
            onChange={(e) => setSelectedDocument(prev => prev ? { ...prev, title: e.target.value } : null)}
            sx={{ mb: 2 }}
          />
          <TextField
            fullWidth
            multiline
            rows={10}
            label="Текстовое содержание"
            value={selectedDocument?.textContent || ''}
            onChange={(e) => setSelectedDocument(prev => prev ? { ...prev, textContent: e.target.value } : null)}
          />
        </DialogContent>
        <DialogActions>
          <Button onClick={() => {
            setEditDialogOpen(false)
            setSelectedDocument(null)
          }}>
            Отмена
          </Button>
          <Button
            variant="contained"
            onClick={() => {
              if (selectedDocument) {
                updateMutation.mutate({
                  id: selectedDocument.id,
                  dto: {
                    title: selectedDocument.title,
                    textContent: selectedDocument.textContent || '',
                  }
                })
              }
            }}
            disabled={updateMutation.isPending || !selectedDocument?.title}
          >
            Сохранить
          </Button>
        </DialogActions>
      </Dialog>
    </Box>
  )
}

