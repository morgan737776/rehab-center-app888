import React, { useState, useEffect, useMemo } from 'react'
import {
  Dialog,
  DialogTitle,
  DialogContent,
  DialogActions,
  Button,
  Box,
  Typography,
  Autocomplete,
  TextField,
  CircularProgress,
  Alert,
  Stack,
  Chip,
  Stepper,
  Step,
  StepLabel,
  StepContent,
  Paper,
  Card,
  CardContent,
} from '@mui/material'
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query'
import { patientsService } from '@/services/patients.service'
import { clinicalDocumentsService } from '@/services/clinical/clinicalDocuments.service'
import { smartAssessmentsService } from '@/services/smartAssessments.service'
import { encountersService } from '@/services/clinical/encounters.service'
import { useAuthStore } from '@/stores/authStore'
import type { DocTemplate } from '@/types/smartAssessments.types'
import { EncounterType, EncounterClass } from '@/types/clinical.types'
import { toast } from '@/utils/toast'
import { recordTemplateUsage } from '@/utils/templateUsageTracker'
import { queryKeys } from '@/config/queryKeys'
import { useMedicalNavigation } from '@/hooks/useMedicalNavigation'
import { invalidateAfterTemplateUsage } from '@/utils/InvalidationStrategies'
import PersonIcon from '@mui/icons-material/Person'
import SearchIcon from '@mui/icons-material/Search'
import InfoIcon from '@mui/icons-material/Info'
import CheckCircleIcon from '@mui/icons-material/CheckCircle'
import DescriptionIcon from '@mui/icons-material/Description'
import AutoAwesomeIcon from '@mui/icons-material/AutoAwesome'

interface TemplateUseDialogProps {
  open: boolean
  template: DocTemplate | null
  onClose: () => void
  onSuccess?: () => void
}

export const TemplateUseDialog: React.FC<TemplateUseDialogProps> = ({
  open,
  template,
  onClose,
  onSuccess,
}) => {
  const queryClient = useQueryClient()
  const { user } = useAuthStore()
  const { openDocument } = useMedicalNavigation()
  const [selectedPatient, setSelectedPatient] = useState<any>(null)
  const [searchQuery, setSearchQuery] = useState('')
  const [debouncedSearchQuery, setDebouncedSearchQuery] = useState('')
  const [activeStep, setActiveStep] = useState(0)

  // Debounce для поиска пациентов (500ms задержка)
  useEffect(() => {
    const timer = setTimeout(() => {
      setDebouncedSearchQuery(searchQuery)
    }, 500)

    return () => clearTimeout(timer)
  }, [searchQuery])

  // Поиск пациентов (только при debounced значении)
  const { data: patients = [], isLoading: patientsLoading } = useQuery({
    queryKey: queryKeys.patient.search(debouncedSearchQuery),
    queryFn: async () => {
      if (!debouncedSearchQuery || debouncedSearchQuery.length < 2) return []
      const result = await patientsService.getAll({ search: debouncedSearchQuery })
      if (Array.isArray(result)) return result
      if (result && typeof result === 'object') {
        const anyResult = result as any
        return anyResult.items || anyResult.data || []
      }
      return []
    },
    enabled: debouncedSearchQuery.length >= 2,
    staleTime: 30000, // Кэш на 30 секунд
  })

  // Обновляем активный шаг при выборе пациента
  useEffect(() => {
    if (selectedPatient) {
      setActiveStep(1)
    } else {
      setActiveStep(0)
    }
  }, [selectedPatient])

  // Получение предыдущих документов пациента для автозаполнения (lazy loading)
  const { data: previousDocuments = [], isLoading: previousDocumentsLoading } = useQuery({
    queryKey: queryKeys.patient.previousDocuments(selectedPatient?.id || '', template?.id),
    queryFn: async () => {
      if (!selectedPatient?.id) return []
      try {
        const docs = await clinicalDocumentsService.getAll({ patientId: selectedPatient.id })
        return Array.isArray(docs) ? docs : []
      } catch (error) {
        console.warn('Ошибка загрузки предыдущих документов:', error)
        return []
      }
    },
    enabled: !!selectedPatient?.id,
    staleTime: 60000, // Кэш на 1 минуту
  })

  // Находим последний похожий документ для автозаполнения
  const lastSimilarDocument = useMemo(() => {
    if (!previousDocuments.length || !template) return null
    
    return previousDocuments
      .filter((doc: any) => {
        // Фильтруем по типу шаблона или стадии визита
        return doc.templateId === template.id || 
               doc.visitStage === template.visitStage ||
               doc.documentType === template.visitStage
      })
      .sort((a: any, b: any) => {
        const dateA = new Date(a.examinationDate || a.createdAt || 0).getTime()
        const dateB = new Date(b.examinationDate || b.createdAt || 0).getTime()
        return dateB - dateA
      })[0] || null
  }, [previousDocuments, template])

  // Создание документа из шаблона (используем новый BFF endpoint)
  // Бэкенд сам создаст или найдет Encounter в атомарной транзакции
  const createDocumentMutation = useMutation({
    mutationFn: async ({ patientId, encounterId, structuredData }: { patientId: string; encounterId?: string; structuredData: string }) => {
      if (!template) throw new Error('Шаблон не выбран')
      
      try {
        // Пытаемся использовать новый BFF endpoint
        const payload = {
          templateId: template.id,
          patientId,
          encounterId,
          structuredData,
          attachmentIds: [],
        }
        console.log('[TemplateUseDialog] Отправка запроса createFullVisit:', {
          templateId: payload.templateId,
          patientId: payload.patientId,
          encounterId: payload.encounterId,
          structuredDataLength: payload.structuredData?.length,
        })
        return await smartAssessmentsService.createFullVisit(payload)
      } catch (error: any) {
        // Fallback на старый метод, если новый endpoint не доступен (405)
        if (error?.response?.status === 405 || error?.message?.includes('405')) {
          console.warn('[TemplateUseDialog] BFF endpoint недоступен, используем fallback')
          
          // Используем старый метод: сначала находим/создаем Encounter
          let finalEncounterId = encounterId
          
          if (!finalEncounterId) {
            const encounters = await encountersService.getAll({ patientId })
            const activeEncounter = encounters.find((e: any) => 
              e.status === 2 || e.status === 1 // InProgress или Scheduled
            )
            
            if (activeEncounter) {
              finalEncounterId = activeEncounter.id
            } else {
              const newEncounter = await encountersService.create({
                patientId,
                staffId: user?.staffId ? String(user.staffId) : undefined,
                startTime: new Date().toISOString(),
                type: EncounterType.Visit,
                class: EncounterClass.Ambulatory,
              })
              finalEncounterId = newEncounter.id
            }
          }
          
          // Создаем документ
          return await smartAssessmentsService.createFromTemplate({
            templateId: template.id,
            encounterId: finalEncounterId!,
            structuredData,
            attachmentIds: [],
          })
        }
        throw error
      }
    },
    onSuccess: (document) => {
      console.log('[TemplateUseDialog] Документ создан:', document)
      
      if (!template) {
        console.error('[TemplateUseDialog] Шаблон не найден при успешном создании документа')
        return
      }
      
      const patientId = selectedPatient?.id || document.patientId || ''
      
      // Записываем использование шаблона
      recordTemplateUsage(template.id, 'smart')
      
      // Используем централизованную стратегию инвалидации
      invalidateAfterTemplateUsage(queryClient, {
        templateId: template.id,
        documentId: document.id,
        patientId,
      })
      
      toast.success('Документ успешно создан. Переход к редактированию...')
      
      // Мгновенный переход с оптимистичными данными
      openDocument(document.id, {
        patientId,
        optimisticData: document,
      })
      
      onSuccess?.()
      onClose()
    },
    onError: (error: any) => {
      console.error('[TemplateUseDialog] Ошибка создания документа:', error)
      toast.error(`Ошибка создания документа: ${error.message || 'Неизвестная ошибка'}`)
    },
  })

  const handleUseTemplate = async () => {
    if (!template || !selectedPatient) {
      toast.warning('Выберите пациента')
      return
    }

    try {
      // Подготавливаем данные для автозаполнения из предыдущих документов
      const autoFillData: Record<string, any> = {}

      if (lastSimilarDocument?.structuredData) {
        try {
          const parsed = typeof lastSimilarDocument.structuredData === 'string'
            ? JSON.parse(lastSimilarDocument.structuredData)
            : lastSimilarDocument.structuredData
          // Копируем данные для автозаполнения (врач сможет их изменить)
          Object.assign(autoFillData, parsed)
          toast.info('Данные из предыдущего осмотра загружены для автозаполнения')
        } catch (e) {
          console.warn('Не удалось распарсить structuredData из предыдущего документа', e)
        }
      }

      // Используем новый BFF endpoint для атомарного создания Encounter + Document
      // Это устраняет race conditions и ускоряет процесс
      const structuredDataJson = JSON.stringify(autoFillData)
      console.log('[TemplateUseDialog] Создание документа:', {
        templateId: template.id,
        patientId: selectedPatient.id,
        structuredDataLength: structuredDataJson.length,
        structuredDataPreview: structuredDataJson.substring(0, 100),
      })
      
      await createDocumentMutation.mutateAsync({
        patientId: selectedPatient.id,
        structuredData: structuredDataJson,
        // encounterId не передаем - бэкенд сам найдет активный или создаст новый
      })
    } catch (error: any) {
      console.error('Ошибка при использовании шаблона:', error)
      toast.error(`Ошибка: ${error.message || 'Неизвестная ошибка'}`)
    }
  }

  const handleClose = () => {
    setSelectedPatient(null)
    setSearchQuery('')
    setDebouncedSearchQuery('')
    setActiveStep(0)
    onClose()
  }

  // Сброс состояния при закрытии диалога
  useEffect(() => {
    if (!open) {
      setSelectedPatient(null)
      setSearchQuery('')
      setDebouncedSearchQuery('')
      setActiveStep(0)
    }
  }, [open])

  if (!template) {
    return (
      <Dialog open={open} onClose={handleClose} maxWidth="sm">
        <DialogTitle>Ошибка</DialogTitle>
        <DialogContent>
          <Alert severity="error">Шаблон не выбран</Alert>
        </DialogContent>
        <DialogActions>
          <Button onClick={handleClose}>Закрыть</Button>
        </DialogActions>
      </Dialog>
    )
  }

  return (
    <Dialog open={open} onClose={handleClose} maxWidth="md" fullWidth>
      <DialogTitle>
        <Stack direction="row" spacing={2} alignItems="center" justifyContent="space-between">
          <Stack direction="row" spacing={2} alignItems="center">
            <DescriptionIcon color="primary" />
            <Typography variant="h6">Создание документа из шаблона</Typography>
          </Stack>
          <Chip
            label={template.title}
            color="primary"
            size="small"
            icon={<AutoAwesomeIcon />}
          />
        </Stack>
      </DialogTitle>

      <DialogContent dividers>
        <Stack spacing={3} sx={{ mt: 1 }}>
          {/* Информация о шаблоне */}
          <Card variant="outlined" sx={{ bgcolor: 'primary.50' }}>
            <CardContent>
              <Stack direction="row" spacing={1} alignItems="flex-start">
                <InfoIcon color="primary" sx={{ mt: 0.5 }} />
                <Box sx={{ flex: 1 }}>
                  <Typography variant="subtitle2" fontWeight={600} gutterBottom>
                    Что делает этот шаблон?
                  </Typography>
                  <Typography variant="body2" color="text.secondary">
                    {template.description || 'Этот шаблон поможет вам быстро создать документ осмотра. Выберите пациента, и система автоматически заполнит данные из предыдущих осмотров (если они есть).'}
                  </Typography>
                </Box>
              </Stack>
            </CardContent>
          </Card>

          {/* Пошаговый процесс */}
          <Box>
            <Typography variant="subtitle1" fontWeight={600} gutterBottom>
              Процесс создания документа
            </Typography>
            <Stepper activeStep={activeStep} orientation="vertical">
              <Step completed={!!template}>
                <StepLabel>
                  <Stack direction="row" spacing={1} alignItems="center">
                    <DescriptionIcon fontSize="small" />
                    <Typography variant="body2" fontWeight={500}>
                      Шаг 1: Шаблон выбран
                    </Typography>
                  </Stack>
                </StepLabel>
                <StepContent>
                  <Typography variant="body2" color="text.secondary">
                    Шаблон "{template.title}" готов к использованию
                  </Typography>
                </StepContent>
              </Step>

              <Step completed={!!selectedPatient} expanded={true}>
                <StepLabel>
                  <Stack direction="row" spacing={1} alignItems="center">
                    <PersonIcon fontSize="small" />
                    <Typography variant="body2" fontWeight={500}>
                      Шаг 2: Выберите пациента
                    </Typography>
                    {selectedPatient && (
                      <CheckCircleIcon fontSize="small" color="success" sx={{ ml: 1 }} />
                    )}
                  </Stack>
                </StepLabel>
                <StepContent>
                  <Stack spacing={2} sx={{ mt: 2 }}>
                    <Alert severity="info" icon={<SearchIcon />}>
                      <Typography variant="body2">
                        Начните вводить ФИО, СНИЛС или телефон пациента. Поиск выполняется автоматически после ввода минимум 2 символов.
                      </Typography>
                    </Alert>

                    <Autocomplete
                      fullWidth
                      sx={{ minWidth: 300 }}
                      options={patients}
                      getOptionLabel={(option) =>
                        `${option.lastName || ''} ${option.firstName || ''} ${option.middleName || ''}`.trim() ||
                        option.fullName ||
                        'Неизвестный пациент'
                      }
                      isOptionEqualToValue={(option, value) => {
                        // Сравниваем по ID для правильной работы Autocomplete
                        return option?.id === value?.id
                      }}
                      value={selectedPatient}
                      onChange={(_, newValue) => {
                        console.log('Patient selected:', newValue)
                        setSelectedPatient(newValue)
                        if (newValue) {
                          setActiveStep(1)
                        } else {
                          setActiveStep(0)
                        }
                      }}
                      onInputChange={(_, newInputValue, reason) => {
                        // Не сбрасываем выбранного пациента при очистке поля поиска
                        if (reason === 'clear') {
                          setSearchQuery('')
                          setDebouncedSearchQuery('')
                        } else {
                          setSearchQuery(newInputValue)
                        }
                      }}
                      filterOptions={(options) => options} // Отключаем фильтрацию на клиенте, используем серверный поиск
                      loading={patientsLoading}
                      noOptionsText={
                        debouncedSearchQuery.length < 2
                          ? 'Введите минимум 2 символа для поиска'
                          : patientsLoading
                          ? 'Поиск...'
                          : 'Пациенты не найдены'
                      }
                      renderInput={(params) => (
                        <TextField
                          {...params}
                          label="Поиск пациента"
                          placeholder="Введите ФИО, СНИЛС или телефон..."
                          helperText={
                            searchQuery.length > 0 && searchQuery.length < 2
                              ? 'Введите еще символов для поиска...'
                              : debouncedSearchQuery !== searchQuery
                              ? 'Поиск выполняется...'
                              : patients.length > 0
                              ? `Найдено пациентов: ${patients.length}`
                              : ''
                          }
                          InputProps={{
                            ...params.InputProps,
                            startAdornment: (
                              <>
                                <SearchIcon sx={{ mr: 1, color: 'text.secondary' }} />
                                {params.InputProps.startAdornment}
                              </>
                            ),
                          }}
                        />
                      )}
                      renderOption={(props, option) => (
                        <Box component="li" {...props} key={option.id}>
                          <Stack direction="row" spacing={2} alignItems="center" sx={{ width: '100%' }}>
                            <PersonIcon color="action" />
                            <Box sx={{ flex: 1 }}>
                              <Typography variant="body2" fontWeight={500}>
                                {`${option.lastName || ''} ${option.firstName || ''} ${option.middleName || ''}`.trim() ||
                                  option.fullName}
                              </Typography>
                              {option.dateOfBirth && (
                                <Typography variant="caption" color="text.secondary" sx={{ display: 'block' }}>
                                  Дата рождения: {new Date(option.dateOfBirth).toLocaleDateString('ru-RU')}
                                  {option.age && ` (${option.age} лет)`}
                                </Typography>
                              )}
                              {option.snils && (
                                <Typography variant="caption" color="text.secondary" sx={{ display: 'block' }}>
                                  СНИЛС: {option.snils}
                                </Typography>
                              )}
                            </Box>
                          </Stack>
                        </Box>
                      )}
                    />

                    {selectedPatient && (
                      <Paper variant="outlined" sx={{ p: 2, bgcolor: 'success.50' }}>
                        <Stack direction="row" spacing={1} alignItems="center">
                          <CheckCircleIcon color="success" />
                          <Typography variant="body2" fontWeight={500}>
                            Пациент выбран: {`${selectedPatient.lastName} ${selectedPatient.firstName} ${selectedPatient.middleName || ''}`.trim()}
                          </Typography>
                        </Stack>
                      </Paper>
                    )}
                  </Stack>
                </StepContent>
              </Step>

              <Step>
                <StepLabel>
                  <Stack direction="row" spacing={1} alignItems="center">
                    <AutoAwesomeIcon fontSize="small" />
                    <Typography variant="body2" fontWeight={500}>
                      Шаг 3: Автозаполнение и создание
                    </Typography>
                  </Stack>
                </StepLabel>
                <StepContent>
                  {selectedPatient && (
                    <Stack spacing={2}>
                      {previousDocumentsLoading ? (
                        <Alert severity="info" icon={<CircularProgress size={16} />}>
                          <Typography variant="body2">Загрузка предыдущих документов...</Typography>
                        </Alert>
                      ) : lastSimilarDocument ? (
                        <Alert severity="success" icon={<AutoAwesomeIcon />}>
                          <Typography variant="body2" fontWeight={500} gutterBottom>
                            Найден предыдущий осмотр для автозаполнения
                          </Typography>
                          <Typography variant="body2">
                            Данные из последнего осмотра будут автоматически заполнены. Вы сможете изменить их при необходимости.
                          </Typography>
                        </Alert>
                      ) : previousDocuments.length > 0 ? (
                        <Alert severity="info">
                          <Typography variant="body2">
                            Найдено {previousDocuments.length} предыдущих документов, но нет похожих осмотров.
                            Документ будет создан с пустыми полями.
                          </Typography>
                        </Alert>
                      ) : (
                        <Alert severity="info">
                          <Typography variant="body2">
                            Это будет первый осмотр для данного пациента. Все поля нужно будет заполнить вручную.
                          </Typography>
                        </Alert>
                      )}

                      <Alert severity="success">
                        <Typography variant="body2" fontWeight={500} gutterBottom>
                          Что произойдет после создания:
                        </Typography>
                        <Typography variant="body2" component="div">
                          <ul style={{ margin: 0, paddingLeft: 20 }}>
                            <li>Документ будет сохранен в ЭМК пациента</li>
                            <li>Документ появится в разделе "Клиника"</li>
                            <li>Документ будет доступен в "Моем кабинете" для редактирования</li>
                            <li>Вы автоматически перейдете к редактированию документа</li>
                          </ul>
                        </Typography>
                      </Alert>
                    </Stack>
                  )}
                </StepContent>
              </Step>
            </Stepper>
          </Box>
        </Stack>
      </DialogContent>

      <DialogActions>
        <Button onClick={handleClose} disabled={createDocumentMutation.isPending}>
          Отмена
        </Button>
        <Button
          variant="contained"
          onClick={handleUseTemplate}
          disabled={!selectedPatient || createDocumentMutation.isPending}
          startIcon={
            createDocumentMutation.isPending ? (
              <CircularProgress size={16} />
            ) : null
          }
        >
          {createDocumentMutation.isPending
            ? 'Создание...'
            : 'Создать документ'}
        </Button>
      </DialogActions>
    </Dialog>
  )
}

