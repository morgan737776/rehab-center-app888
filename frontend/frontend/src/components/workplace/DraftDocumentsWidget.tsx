import React, { useState } from 'react'
import {
  Paper,
  Typography,
  List,
  ListItem,
  ListItemText,
  ListItemButton,
  Box,
  Chip,
  Stack,
  alpha,
  useTheme,
  CircularProgress,
  Alert,
  Button,
  Checkbox,
  Fab,
  Tooltip,
  Collapse,
  IconButton,
} from '@mui/material'
import ExpandMoreIcon from '@mui/icons-material/ExpandMore'
import ExpandLessIcon from '@mui/icons-material/ExpandLess'
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query'
import { useEffect } from 'react'
import { queryKeys } from '@/config/queryKeys'
import { medicalEventBus } from '@/services/MedicalEventBus'
import { useNavigate } from 'react-router-dom'
import { format } from 'date-fns'
import { ru } from 'date-fns/locale'
import DescriptionIcon from '@mui/icons-material/Description'
import EditIcon from '@mui/icons-material/Edit'
import CheckCircleIcon from '@mui/icons-material/CheckCircle'
import { clinicalDocumentsService } from '@/services/clinical/clinicalDocuments.service'
import { useAuthStore } from '@/stores/authStore'
import { ClinicalDocumentType } from '@/types/clinical.types'
import { toast } from '@/utils/toast'

const DOCUMENT_TYPE_LABELS: Record<ClinicalDocumentType, string> = {
  [ClinicalDocumentType.SOAPNote]: 'SOAP-протокол',
  [ClinicalDocumentType.ProgressNote]: 'Дневниковая запись',
  [ClinicalDocumentType.DischargeSummary]: 'Выписной эпикриз',
  [ClinicalDocumentType.ConsultationNote]: 'Консультативное заключение',
  [ClinicalDocumentType.ProcedureNote]: 'Протокол процедуры',
  [ClinicalDocumentType.LabResult]: 'Результат лабораторного исследования',
  [ClinicalDocumentType.ImagingResult]: 'Результат инструментального исследования',
}

export const DraftDocumentsWidget = () => {
  const navigate = useNavigate()
  const theme = useTheme()
  const { user } = useAuthStore()
  const queryClient = useQueryClient()
  const [selectedDocuments, setSelectedDocuments] = useState<Set<string>>(new Set())
  const [expanded, setExpanded] = useState(false)

  // Проверяем, является ли пользователь администратором
  const isAdminUser = user?.roles?.some(role => 
    role.toLowerCase() === 'admin' || role.toLowerCase() === 'administrator'
  ) || false

  const { data: documents = [], isLoading, error } = useQuery({
    queryKey: queryKeys.workplace.drafts(user?.staffId, isAdminUser),
    queryFn: async () => {
      // Получаем все документы
      const allDocuments = await clinicalDocumentsService.getAll({})
      
      // Если администратор - показываем все черновики, иначе фильтруем по пользователю
      let drafts
      if (isAdminUser) {
        drafts = allDocuments.filter((doc: any) => !doc.isSigned)
      } else {
        // Фильтруем черновики (не подписанные) текущего пользователя
        const staffIdStr = String(user?.staffId || '')
        drafts = allDocuments.filter(
          (doc: any) => !doc.isSigned && (
            String(doc.staffId || '') === staffIdStr || 
            String(doc.authorId || '') === staffIdStr || 
            String(doc.createdByStaffId || '') === staffIdStr
          )
        )
      }
      
      console.log('DraftDocumentsWidget - user?.staffId:', user?.staffId)
      console.log('DraftDocumentsWidget - isAdminUser:', isAdminUser)
      console.log('DraftDocumentsWidget - allDocuments:', allDocuments.length)
      console.log('DraftDocumentsWidget - drafts:', drafts.length)
      
      // Сортируем по дате создания (новые первыми) и берем последние 5
      return drafts
        .sort((a: any, b: any) => {
          const dateA = new Date(a.createdAt || a.examinationDate || 0).getTime()
          const dateB = new Date(b.createdAt || b.examinationDate || 0).getTime()
          return dateB - dateA
        })
        .slice(0, 5)
    },
    enabled: isAdminUser || !!user?.staffId,
  })

  // Подписка на события создания документов через Event Bus
  useEffect(() => {
    const unsubscribe = medicalEventBus.on('DOCUMENT_CREATED', () => {
      console.log('[DraftDocumentsWidget] Получено событие DOCUMENT_CREATED, обновляем список черновиков')
      queryClient.invalidateQueries({
        queryKey: queryKeys.workplace.drafts(user?.staffId, isAdminUser),
      })
      queryClient.refetchQueries({
        queryKey: queryKeys.workplace.drafts(user?.staffId, isAdminUser),
      })
    })

    const unsubscribeSigned = medicalEventBus.on('DOCUMENT_SIGNED', () => {
      console.log('[DraftDocumentsWidget] Получено событие DOCUMENT_SIGNED, обновляем список черновиков')
      queryClient.invalidateQueries({
        queryKey: queryKeys.workplace.drafts(user?.staffId, isAdminUser),
      })
    })

    return () => {
      unsubscribe()
      unsubscribeSigned()
    }
  }, [queryClient, user?.staffId, isAdminUser])

  // Мутация для массового подписания
  const signBatchMutation = useMutation({
    mutationFn: async (documentIds: string[]) => {
      // Подписываем документы последовательно
      const results = await Promise.allSettled(
        documentIds.map((id) => clinicalDocumentsService.sign(id))
      )
      
      const successful = results.filter((r) => r.status === 'fulfilled').length
      const failed = results.filter((r) => r.status === 'rejected').length
      
      return { successful, failed, total: documentIds.length }
    },
    onSuccess: (result) => {
      queryClient.invalidateQueries({ queryKey: queryKeys.workplace.drafts(user?.staffId, isAdminUser) })
      queryClient.invalidateQueries({ queryKey: queryKeys.clinical.documents.all })
      
      if (result.failed === 0) {
        toast.success(`Успешно подписано документов: ${result.successful}`)
      } else {
        toast.warning(`Подписано: ${result.successful}, Ошибок: ${result.failed}`)
      }
      
      setSelectedDocuments(new Set())
    },
    onError: (error: any) => {
      toast.error(`Ошибка при подписании: ${error.message || 'Неизвестная ошибка'}`)
    },
  })

  const handleDocumentClick = (document: any) => {
    // Переход к редактированию конкретного документа (черновика)
    // Открываем страницу клиники с конкретным documentId для редактирования
    navigate(`/clinical?documentId=${document.id}&tab=1`)
  }

  const handleToggleSelect = (documentId: string, event?: React.MouseEvent) => {
    if (event) {
      event.stopPropagation()
    }
    setSelectedDocuments((prev) => {
      const newSet = new Set(prev)
      if (newSet.has(documentId)) {
        newSet.delete(documentId)
      } else {
        newSet.add(documentId)
      }
      return newSet
    })
  }

  const handleSelectAll = () => {
    if (selectedDocuments.size === documents.length) {
      setSelectedDocuments(new Set())
    } else {
      setSelectedDocuments(new Set(documents.map((doc: any) => doc.id)))
    }
  }

  const handleBatchSign = () => {
    if (selectedDocuments.size === 0) return
    
    const documentIds = Array.from(selectedDocuments)
    signBatchMutation.mutate(documentIds)
  }

  return (
    <Paper
      elevation={2}
      sx={{
        p: 1.5,
        borderRadius: 2,
        position: 'relative',
        background: `linear-gradient(135deg, ${alpha(theme.palette.warning.main, 0.05)} 0%, ${alpha(
          theme.palette.background.paper,
          1
        )} 100%)`,
      }}
    >
      {/* Компактный заголовок с кнопкой разворачивания */}
      <Stack 
        direction="row" 
        alignItems="center" 
        spacing={1}
        sx={{ 
          cursor: 'pointer',
          userSelect: 'none',
        }}
        onClick={() => setExpanded(!expanded)}
      >
        <DescriptionIcon color="warning" sx={{ fontSize: 20 }} />
        <Typography variant="body2" fontWeight={600} sx={{ flex: 1 }}>
          Незавершенные дела
        </Typography>
        <Chip
          label={documents.length}
          size="small"
          color="warning"
          sx={{ height: 20, fontSize: '0.7rem' }}
        />
        {documents.length > 0 && (
          <IconButton
            size="small"
            onClick={(e) => {
              e.stopPropagation()
              setExpanded(!expanded)
            }}
            sx={{ p: 0.5 }}
          >
            {expanded ? <ExpandLessIcon fontSize="small" /> : <ExpandMoreIcon fontSize="small" />}
          </IconButton>
        )}
      </Stack>

      {/* Выдвигающийся список */}
      <Collapse in={expanded || documents.length === 0}>
        <Box sx={{ mt: 1 }}>
          {isLoading ? (
            <Box sx={{ display: 'flex', justifyContent: 'center', py: 2 }}>
              <CircularProgress size={24} />
            </Box>
          ) : error ? (
            <Alert severity="error" sx={{ py: 0.5, fontSize: '0.75rem' }}>Ошибка загрузки</Alert>
          ) : documents.length === 0 ? (
            <Alert severity="success" sx={{ py: 0.5, fontSize: '0.75rem' }}>Все документы подписаны!</Alert>
          ) : (
            <>
              {documents.length > 0 && (
                <Stack direction="row" alignItems="center" spacing={1} sx={{ mb: 1, px: 0.5 }}>
                  <Checkbox
                    size="small"
                    checked={selectedDocuments.size === documents.length && documents.length > 0}
                    indeterminate={selectedDocuments.size > 0 && selectedDocuments.size < documents.length}
                    onChange={handleSelectAll}
                    sx={{ p: 0.5 }}
                  />
                  <Typography variant="caption" color="text.secondary">
                    Выбрать все
                  </Typography>
                </Stack>
              )}
              <List sx={{ p: 0, maxHeight: 400, overflow: 'auto' }}>
                {documents.map((document: any) => (
                  <ListItem
                    key={document.id}
                    disablePadding
                    sx={{
                      mb: 0.5,
                      borderRadius: 1,
                      border: `1px solid ${alpha(theme.palette.divider, 0.1)}`,
                      backgroundColor: selectedDocuments.has(document.id)
                        ? alpha(theme.palette.warning.main, 0.1)
                        : 'transparent',
                      '&:hover': {
                        borderColor: theme.palette.warning.main,
                        backgroundColor: selectedDocuments.has(document.id)
                          ? alpha(theme.palette.warning.main, 0.15)
                          : alpha(theme.palette.warning.main, 0.05),
                      },
                    }}
                  >
                    <Checkbox
                      checked={selectedDocuments.has(document.id)}
                      onChange={() => handleToggleSelect(document.id)}
                      onClick={(e) => handleToggleSelect(document.id, e)}
                      sx={{ ml: 0.5, mr: 0.5, p: 0.5 }}
                      size="small"
                    />
                    <ListItemButton
                      onClick={() => handleDocumentClick(document)}
                      sx={{ borderRadius: 1, flex: 1, py: 0.75 }}
                    >
                      <Box sx={{ flex: 1, minWidth: 0 }}>
                        <Stack direction="row" spacing={0.5} alignItems="center" sx={{ mb: 0.5 }}>
                          <Chip
                            label="Черновик"
                            size="small"
                            color="warning"
                            sx={{ height: 18, fontSize: '0.65rem' }}
                          />
                          <Typography variant="caption" color="text.secondary" sx={{ fontSize: '0.7rem' }}>
                            {format(new Date(document.createdAt || document.examinationDate), 'dd.MM.yyyy', { locale: ru })}
                          </Typography>
                        </Stack>
                        <Typography 
                          variant="body2" 
                          fontWeight={500}
                          sx={{ 
                            mb: 0.25,
                            overflow: 'hidden',
                            textOverflow: 'ellipsis',
                            whiteSpace: 'nowrap',
                          }}
                        >
                          {document.title || 'Без названия'}
                        </Typography>
                        <Typography variant="caption" color="text.secondary" sx={{ fontSize: '0.7rem' }}>
                          {document.patientName || 'Пациент не указан'} • {DOCUMENT_TYPE_LABELS[document.documentType] || 'Документ'}
                        </Typography>
                      </Box>
                      <Button
                        size="small"
                        startIcon={<EditIcon sx={{ fontSize: 14 }} />}
                        variant="outlined"
                        color="warning"
                        onClick={(e) => {
                          e.stopPropagation()
                          handleDocumentClick(document)
                        }}
                        sx={{ 
                          ml: 1,
                          minWidth: 'auto',
                          px: 1,
                          py: 0.25,
                          fontSize: '0.7rem',
                          '& .MuiButton-startIcon': {
                            margin: 0,
                            marginRight: 0.5,
                          },
                        }}
                      >
                        Открыть
                      </Button>
                    </ListItemButton>
                  </ListItem>
                ))}
              </List>
            </>
          )}
        </Box>
      </Collapse>

      {/* Плавающая кнопка массового подписания */}
      {selectedDocuments.size > 0 && (
        <Tooltip title={`Подписать ${selectedDocuments.size} документ(ов)`}>
          <Fab
            color="primary"
            size="medium"
            onClick={handleBatchSign}
            disabled={signBatchMutation.isPending}
            sx={{
              position: 'absolute',
              bottom: 16,
              right: 16,
              zIndex: 10,
            }}
          >
            {signBatchMutation.isPending ? (
              <CircularProgress size={24} color="inherit" />
            ) : (
              <CheckCircleIcon />
            )}
          </Fab>
        </Tooltip>
      )}
    </Paper>
  )
}

