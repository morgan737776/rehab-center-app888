import React, { useState, useMemo } from 'react'
import {
  Box,
  Typography,
  Paper,
  Chip,
  IconButton,
  Button,
  Alert,
  Stack,
  Tooltip,
  TextField,
  FormControl,
  InputLabel,
  Select,
  MenuItem,
  Grid,
  InputAdornment,
  Card,
  CardContent,
  Divider,
} from '@mui/material'
import { useQuery, useQueryClient } from '@tanstack/react-query'
import { useEffect } from 'react'
import { LoadingSpinner } from '@/components/common/LoadingSpinner'
import { clinicalDocumentsService } from '@/services/clinical/clinicalDocuments.service'
import { ClinicalDocumentType } from '@/types/clinical.types'
import type { ClinicalDocument } from '@/types/clinical.types'
import { useAuthStore } from '@/stores/authStore'
import { queryKeys } from '@/config/queryKeys'
import { medicalEventBus } from '@/services/MedicalEventBus'
import VisibilityIcon from '@mui/icons-material/Visibility'
import EditIcon from '@mui/icons-material/Edit'
import PrintIcon from '@mui/icons-material/Print'
import CheckCircleIcon from '@mui/icons-material/CheckCircle'
import DescriptionIcon from '@mui/icons-material/Description'
import SearchIcon from '@mui/icons-material/Search'
import FilterListIcon from '@mui/icons-material/FilterList'
import ClearIcon from '@mui/icons-material/Clear'
import PersonIcon from '@mui/icons-material/Person'
import ExpandMoreIcon from '@mui/icons-material/ExpandMore'
import { format, parseISO } from 'date-fns'
import { ru } from 'date-fns/locale'
import { ClinicalDocumentViewDialog } from './ClinicalDocumentViewDialog'
import { ClinicalDocumentEditDialog } from './ClinicalDocumentEditDialog'

const DOCUMENT_TYPE_LABELS: Record<ClinicalDocumentType, string> = {
  [ClinicalDocumentType.SOAPNote]: 'SOAP-протокол',
  [ClinicalDocumentType.ProgressNote]: 'Дневниковая запись',
  [ClinicalDocumentType.DischargeSummary]: 'Выписной эпикриз',
  [ClinicalDocumentType.ConsultationNote]: 'Консультативное заключение',
  [ClinicalDocumentType.ProcedureNote]: 'Протокол процедуры',
  [ClinicalDocumentType.LabResult]: 'Результат лабораторного исследования',
  [ClinicalDocumentType.ImagingResult]: 'Результат инструментального исследования',
}

interface ClinicalDocumentsViewProps {
  onSelectDocument?: (document: ClinicalDocument) => void
  initialDocumentId?: string
  initialPatientId?: string
}

export const ClinicalDocumentsView: React.FC<ClinicalDocumentsViewProps> = ({
  onSelectDocument,
  initialDocumentId,
  initialPatientId,
}) => {
  const { user } = useAuthStore()
  const [searchText, setSearchText] = useState('')
  const [documentTypeFilter, setDocumentTypeFilter] = useState<ClinicalDocumentType | ''>('')
  const [statusFilter, setStatusFilter] = useState<'all' | 'signed' | 'draft'>('all')
  const [dateFrom, setDateFrom] = useState<string>('')
  const [dateTo, setDateTo] = useState<string>('')
  const [expandedPatients, setExpandedPatients] = useState<Set<string>>(new Set())
  const [viewDocumentId, setViewDocumentId] = useState<string | null>(initialDocumentId || null)
  const [editDocument, setEditDocument] = useState<ClinicalDocument | null>(null)
  
  // Эффект для автоматического открытия документа при загрузке
  React.useEffect(() => {
    if (initialDocumentId && !viewDocumentId) {
      // Загружаем документ и открываем для редактирования, если это черновик
      clinicalDocumentsService.getById(initialDocumentId).then((doc) => {
        if (!doc.isSigned) {
          setEditDocument(doc)
        } else {
          setViewDocumentId(initialDocumentId)
        }
      }).catch((error) => {
        console.error('Ошибка загрузки документа:', error)
      })
    }
  }, [initialDocumentId])
  
  // Эффект для автоматического раскрытия карточки пациента при фильтрации
  React.useEffect(() => {
    if (initialPatientId) {
      setExpandedPatients((prev) => new Set([...prev, initialPatientId]))
    }
  }, [initialPatientId])

  // Формируем фильтры для запроса
  const filters = useMemo(() => {
    const f: any = {}
    if (searchText) f.searchText = searchText
    if (documentTypeFilter !== '') f.documentType = documentTypeFilter
    if (statusFilter === 'signed') f.isSigned = true
    if (statusFilter === 'draft') f.isSigned = false
    if (dateFrom) f.dateFrom = new Date(dateFrom).toISOString()
    if (dateTo) f.dateTo = new Date(dateTo + 'T23:59:59').toISOString()
    if (user?.staffId) f.staffId = user.staffId
    // Если передан patientId, фильтруем по нему
    if (initialPatientId) f.patientId = initialPatientId
    return f
  }, [searchText, documentTypeFilter, statusFilter, dateFrom, dateTo, user?.staffId, initialPatientId])

  const queryClient = useQueryClient()
  
  const { data: documents = [], isLoading, error } = useQuery({
    queryKey: queryKeys.clinical.documents.list(filters),
    queryFn: () => clinicalDocumentsService.getAll(filters),
    // Автоматическое обновление каждые 10 секунд для "живой" ленты
    refetchInterval: 10000,
  })

  // Подписка на события создания/обновления документов через Event Bus
  useEffect(() => {
    const unsubscribeCreated = medicalEventBus.on('DOCUMENT_CREATED', (data) => {
      console.log('[ClinicalDocumentsView] Получено событие DOCUMENT_CREATED, обновляем список')
      // Если фильтр по пациенту активен и документ для другого пациента, не обновляем
      if (initialPatientId && data.patientId !== initialPatientId) {
        return
      }
      queryClient.invalidateQueries({
        queryKey: queryKeys.clinical.documents.list(filters),
      })
      // Принудительно обновляем данные
      queryClient.refetchQueries({
        queryKey: queryKeys.clinical.documents.list(filters),
      })
    })

    const unsubscribeSigned = medicalEventBus.on('DOCUMENT_SIGNED', (data) => {
      console.log('[ClinicalDocumentsView] Получено событие DOCUMENT_SIGNED, обновляем список')
      if (initialPatientId && data.patientId !== initialPatientId) {
        return
      }
      queryClient.invalidateQueries({
        queryKey: queryKeys.clinical.documents.list(filters),
      })
    })

    return () => {
      unsubscribeCreated()
      unsubscribeSigned()
    }
  }, [queryClient, filters, initialPatientId])

  // Группируем документы по пациентам
  const groupedByPatient = useMemo(() => {
    const groups = new Map<string, { patientName: string; patientId?: string; documents: ClinicalDocument[] }>()
    
    documents.forEach((doc) => {
      const patientKey = doc.patientId || 'unknown'
      const patientName = doc.patientName || 'Неизвестный пациент'
      
      if (!groups.has(patientKey)) {
        groups.set(patientKey, {
          patientName,
          patientId: doc.patientId,
          documents: [],
        })
      }
      
      groups.get(patientKey)!.documents.push(doc)
    })

    // Сортируем документы внутри каждой группы по дате (новые сверху)
    groups.forEach((group) => {
      group.documents.sort((a, b) => 
        new Date(b.examinationDate).getTime() - new Date(a.examinationDate).getTime()
      )
    })

    // Сортируем группы по имени пациента
    return Array.from(groups.entries()).sort((a, b) => 
      a[1].patientName.localeCompare(b[1].patientName, 'ru')
    )
  }, [documents])

  const handleTogglePatient = (patientKey: string) => {
    setExpandedPatients((prev) => {
      const newSet = new Set(prev)
      if (newSet.has(patientKey)) {
        newSet.delete(patientKey)
      } else {
        newSet.add(patientKey)
      }
      return newSet
    })
  }

  const handleExpandAll = () => {
    const allKeys = groupedByPatient.map(([key]) => key)
    setExpandedPatients(new Set(allKeys))
  }

  const handleCollapseAll = () => {
    setExpandedPatients(new Set())
  }

  const clearFilters = () => {
    setSearchText('')
    setDocumentTypeFilter('')
    setStatusFilter('all')
    setDateFrom('')
    setDateTo('')
  }

  const hasActiveFilters = searchText || documentTypeFilter !== '' || statusFilter !== 'all' || dateFrom || dateTo

  const handleViewDocument = (document: ClinicalDocument) => {
    setViewDocumentId(document.id)
    onSelectDocument?.(document)
  }

  const handleEditDocument = (document: ClinicalDocument) => {
    setEditDocument(document)
  }

  const handlePrintDocument = async (document: ClinicalDocument) => {
    try {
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

  if (isLoading) return <LoadingSpinner />

  if (error) {
    return (
      <Alert severity="error">
        Ошибка при загрузке документов: {error instanceof Error ? error.message : 'Неизвестная ошибка'}
      </Alert>
    )
  }

  return (
    <Box>
      <Stack direction="row" justifyContent="space-between" alignItems="center" sx={{ mb: 3 }}>
        <Typography variant="h5" component="h1">
          Клинические документы
        </Typography>
        <Stack direction="row" spacing={1}>
          <Button
            variant="outlined"
            size="small"
            onClick={handleExpandAll}
            disabled={groupedByPatient.length === 0}
          >
            Развернуть все
          </Button>
          <Button
            variant="outlined"
            size="small"
            onClick={handleCollapseAll}
            disabled={groupedByPatient.length === 0}
          >
            Свернуть все
          </Button>
        </Stack>
      </Stack>

      {/* Фильтры */}
      <Paper sx={{ p: 2, mb: 3 }}>
        <Stack direction="row" alignItems="center" spacing={1} sx={{ mb: 2 }}>
          <FilterListIcon color="action" />
          <Typography variant="subtitle1" fontWeight="bold">
            Фильтры
          </Typography>
          {hasActiveFilters && (
            <Button
              size="small"
              startIcon={<ClearIcon />}
              onClick={clearFilters}
              sx={{ ml: 'auto' }}
            >
              Сбросить
            </Button>
          )}
        </Stack>

        <Grid container spacing={2}>
          <Grid item xs={12} md={4}>
            <TextField
              fullWidth
              label="Поиск по ФИО пациента, диагнозу или тексту"
              value={searchText}
              onChange={(e) => setSearchText(e.target.value)}
              InputProps={{
                startAdornment: (
                  <InputAdornment position="start">
                    <SearchIcon />
                  </InputAdornment>
                ),
              }}
              placeholder="Например: Волков Иван"
            />
          </Grid>
          <Grid item xs={12} md={2}>
            <FormControl fullWidth>
              <InputLabel>Тип документа</InputLabel>
              <Select
                value={documentTypeFilter}
                label="Тип документа"
                onChange={(e) => setDocumentTypeFilter(e.target.value as ClinicalDocumentType | '')}
              >
                <MenuItem value="">Все типы</MenuItem>
                {Object.entries(DOCUMENT_TYPE_LABELS).map(([value, label]) => (
                  <MenuItem key={value} value={parseInt(value)}>
                    {label}
                  </MenuItem>
                ))}
              </Select>
            </FormControl>
          </Grid>
          <Grid item xs={12} md={2}>
            <FormControl fullWidth>
              <InputLabel>Статус</InputLabel>
              <Select
                value={statusFilter}
                label="Статус"
                onChange={(e) => setStatusFilter(e.target.value as 'all' | 'signed' | 'draft')}
              >
                <MenuItem value="all">Все</MenuItem>
                <MenuItem value="signed">Подписанные</MenuItem>
                <MenuItem value="draft">Черновики</MenuItem>
              </Select>
            </FormControl>
          </Grid>
          <Grid item xs={12} md={2}>
            <TextField
              fullWidth
              type="date"
              label="Дата от"
              value={dateFrom}
              onChange={(e) => setDateFrom(e.target.value)}
              InputLabelProps={{ shrink: true }}
            />
          </Grid>
          <Grid item xs={12} md={2}>
            <TextField
              fullWidth
              type="date"
              label="Дата до"
              value={dateTo}
              onChange={(e) => setDateTo(e.target.value)}
              InputLabelProps={{ shrink: true }}
            />
          </Grid>
        </Grid>
      </Paper>

      {/* Статистика */}
      <Paper sx={{ p: 2, mb: 3, bgcolor: 'background.default' }}>
        <Stack direction="row" spacing={3} alignItems="center">
          <Typography variant="body2" color="text.secondary">
            Всего пациентов: <strong>{groupedByPatient.length}</strong>
          </Typography>
          <Typography variant="body2" color="text.secondary">
            Всего документов: <strong>{documents.length}</strong>
          </Typography>
          <Typography variant="body2" color="text.secondary">
            Подписанных: <strong>{documents.filter((d) => d.isSigned).length}</strong>
          </Typography>
          <Typography variant="body2" color="text.secondary">
            Черновиков: <strong>{documents.filter((d) => !d.isSigned).length}</strong>
          </Typography>
        </Stack>
      </Paper>

      {/* Карточки пациентов с их заключениями */}
      {groupedByPatient.length === 0 ? (
        <Paper sx={{ p: 4, textAlign: 'center' }}>
          <Typography variant="body1" color="text.secondary">
            Документы не найдены
          </Typography>
          {hasActiveFilters && (
            <Button
              variant="outlined"
              onClick={clearFilters}
              sx={{ mt: 2 }}
            >
              Сбросить фильтры
            </Button>
          )}
        </Paper>
      ) : (
        <Grid container spacing={3}>
          {groupedByPatient.map(([patientKey, { patientName, patientId, documents: patientDocs }]) => {
            const signedCount = patientDocs.filter((d) => d.isSigned).length
            const draftCount = patientDocs.filter((d) => !d.isSigned).length
            const isExpanded = expandedPatients.has(patientKey)
            
            return (
              <Grid item xs={12} md={6} lg={4} key={patientKey}>
                <Card
                  sx={{
                    height: '100%',
                    display: 'flex',
                    flexDirection: 'column',
                    boxShadow: isExpanded ? 4 : 2,
                    transition: 'all 0.3s ease',
                    '&:hover': {
                      boxShadow: 6,
                      transform: 'translateY(-2px)',
                    },
                    border: isExpanded ? '2px solid' : '1px solid',
                    borderColor: isExpanded ? 'primary.main' : 'divider',
                  }}
                >
                  {/* Заголовок карточки пациента */}
                  <CardContent
                    sx={{
                      bgcolor: isExpanded ? 'primary.light' : 'background.paper',
                      cursor: 'pointer',
                      '&:hover': { bgcolor: 'action.hover' },
                      transition: 'background-color 0.2s',
                    }}
                    onClick={() => handleTogglePatient(patientKey)}
                  >
                    <Stack direction="row" alignItems="center" spacing={2}>
                      <Box
                        sx={{
                          width: 48,
                          height: 48,
                          borderRadius: '50%',
                          bgcolor: 'primary.main',
                          display: 'flex',
                          alignItems: 'center',
                          justifyContent: 'center',
                          color: 'white',
                        }}
                      >
                        <PersonIcon />
                      </Box>
                      <Box sx={{ flex: 1 }}>
                        <Typography variant="h6" component="div" fontWeight="bold">
                          {patientName}
                        </Typography>
                        <Typography variant="body2" color="text.secondary" sx={{ mt: 0.5 }}>
                          {patientDocs.length} {patientDocs.length === 1 ? 'заключение' : patientDocs.length < 5 ? 'заключения' : 'заключений'}
                        </Typography>
                      </Box>
                      <IconButton size="small">
                        <ExpandMoreIcon
                          sx={{
                            transform: isExpanded ? 'rotate(180deg)' : 'rotate(0deg)',
                            transition: 'transform 0.3s',
                          }}
                        />
                      </IconButton>
                    </Stack>
                    
                    {/* Статистика по карточке */}
                    <Stack direction="row" spacing={2} sx={{ mt: 2 }}>
                      {signedCount > 0 && (
                        <Chip
                          icon={<CheckCircleIcon />}
                          label={`${signedCount} подписано`}
                          color="success"
                          size="small"
                        />
                      )}
                      {draftCount > 0 && (
                        <Chip
                          label={`${draftCount} черновиков`}
                          color="warning"
                          size="small"
                        />
                      )}
                    </Stack>
                  </CardContent>

                  {/* Список заключений пациента */}
                  {isExpanded && (
                    <>
                      <Divider />
                      <Box sx={{ p: 2, flex: 1, overflow: 'auto', maxHeight: '500px' }}>
                        <Typography variant="subtitle2" color="text.secondary" sx={{ mb: 2, fontWeight: 'bold' }}>
                          Все заключения пациента:
                        </Typography>
                        <Stack spacing={1.5}>
                          {patientDocs.map((document) => (
                            <Card
                              key={document.id}
                              variant="outlined"
                              sx={{
                                '&:hover': {
                                  boxShadow: 2,
                                  borderColor: 'primary.main',
                                },
                                transition: 'all 0.2s',
                                borderLeft: '3px solid',
                                borderLeftColor: document.isSigned ? 'success.main' : 'warning.main',
                              }}
                            >
                              <CardContent sx={{ p: 1.5, '&:last-child': { pb: 1.5 } }}>
                                <Stack spacing={1}>
                                  <Stack direction="row" spacing={1} alignItems="center" flexWrap="wrap">
                                    <DescriptionIcon fontSize="small" color="action" />
                                    <Typography variant="subtitle2" fontWeight="bold" sx={{ flex: 1 }}>
                                      {document.title}
                                    </Typography>
                                    {document.versionNumber > 1 && (
                                      <Chip label={`v${document.versionNumber}`} size="small" variant="outlined" />
                                    )}
                                    {document.isSigned ? (
                                      <Chip
                                        icon={<CheckCircleIcon />}
                                        label="Подписан"
                                        color="success"
                                        size="small"
                                      />
                                    ) : (
                                      <Chip label="Черновик" size="small" color="warning" />
                                    )}
                                  </Stack>
                                  
                                  <Stack spacing={0.5}>
                                    <Typography variant="caption" color="text.secondary">
                                      <strong>Тип:</strong> {DOCUMENT_TYPE_LABELS[document.documentType] || document.documentType}
                                    </Typography>
                                    <Typography variant="caption" color="text.secondary">
                                      <strong>Врач:</strong> {document.staffName}
                                    </Typography>
                                    <Typography variant="caption" color="text.secondary">
                                      <strong>Дата:</strong> {format(parseISO(document.examinationDate), 'dd.MM.yyyy HH:mm', { locale: ru })}
                                    </Typography>
                                    {document.primaryDiagnosisICD10 && (
                                      <Typography variant="caption" color="text.secondary">
                                        <strong>Диагноз:</strong> {document.primaryDiagnosisICD10}
                                        {document.primaryDiagnosisDescription && ` - ${document.primaryDiagnosisDescription}`}
                                      </Typography>
                                    )}
                                  </Stack>
                                  
                                  <Stack direction="row" spacing={0.5} sx={{ mt: 1 }}>
                                    <Tooltip title="Просмотр">
                                      <IconButton
                                        size="small"
                                        onClick={(e) => {
                                          e.stopPropagation()
                                          handleViewDocument(document)
                                        }}
                                      >
                                        <VisibilityIcon fontSize="small" />
                                      </IconButton>
                                    </Tooltip>
                                    {!document.isSigned && (
                                      <Tooltip title="Редактировать">
                                        <IconButton
                                          size="small"
                                          onClick={(e) => {
                                            e.stopPropagation()
                                            handleEditDocument(document)
                                          }}
                                        >
                                          <EditIcon fontSize="small" />
                                        </IconButton>
                                      </Tooltip>
                                    )}
                                    <Tooltip title="Печать">
                                      <IconButton
                                        size="small"
                                        onClick={(e) => {
                                          e.stopPropagation()
                                          handlePrintDocument(document)
                                        }}
                                      >
                                        <PrintIcon fontSize="small" />
                                      </IconButton>
                                    </Tooltip>
                                  </Stack>
                                </Stack>
                              </CardContent>
                            </Card>
                          ))}
                        </Stack>
                      </Box>
                    </>
                  )}
                </Card>
              </Grid>
            )
          })}
        </Grid>
      )}

      {/* Диалог просмотра документа */}
      <ClinicalDocumentViewDialog
        open={viewDocumentId !== null}
        documentId={viewDocumentId}
        onClose={() => setViewDocumentId(null)}
        onEdit={(doc) => {
          setViewDocumentId(null)
          setEditDocument(doc)
        }}
        onPrint={handlePrintDocument}
      />

      {/* Диалог редактирования документа */}
      <ClinicalDocumentEditDialog
        open={editDocument !== null}
        document={editDocument}
        onClose={() => setEditDocument(null)}
        onSave={(updatedDoc) => {
          // Обновление списка документов произойдет автоматически через invalidation в компоненте редактирования
        }}
      />
    </Box>
  )
}

