import React, { useMemo, useState } from 'react'
import {
  Dialog,
  DialogTitle,
  DialogContent,
  DialogActions,
  Button,
  Box,
  Typography,
  Stack,
  Card,
  CardContent,
  Chip,
  Divider,
  IconButton,
  Grid,
  Alert,
  CircularProgress,
  Paper,
  TextField,
  InputAdornment,
  ToggleButton,
  ToggleButtonGroup,
  Toolbar,
} from '@mui/material'
import { useQuery } from '@tanstack/react-query'
import { format, parseISO } from 'date-fns'
import { ru } from 'date-fns/locale'
import CloseIcon from '@mui/icons-material/Close'
import EventNoteIcon from '@mui/icons-material/EventNote'
import VisibilityIcon from '@mui/icons-material/Visibility'
import CheckCircleIcon from '@mui/icons-material/CheckCircle'
import EditIcon from '@mui/icons-material/Edit'
import PrintIcon from '@mui/icons-material/Print'
import PictureAsPdfIcon from '@mui/icons-material/PictureAsPdf'
import SearchIcon from '@mui/icons-material/Search'
import ViewListIcon from '@mui/icons-material/ViewList'
import ViewModuleIcon from '@mui/icons-material/ViewModule'
import { clinicalDocumentsService } from '@/services/clinical/clinicalDocuments.service'
import { ClinicalDocumentType } from '@/types/clinical.types'
import type { ClinicalDocument } from '@/types/clinical.types'
import type { PatientDto } from '@/types/patients.types'
import { ClinicalDocumentViewDialog } from '@/components/clinical/ClinicalDocumentViewDialog'
import { DocumentSignDialog } from '@/components/clinical/DocumentSignDialog'
import { useSnackbar } from 'notistack'
import { useQueryClient } from '@tanstack/react-query'

interface ObservationDiaryHistoryProps {
  open: boolean
  onClose: () => void
  patient: PatientDto
}

/**
 * ⭐ ИСТОРИЯ ДНЕВНИКОВ НАБЛЮДЕНИЯ
 * Просмотр всех дневников наблюдения пациента
 */
type ViewMode = 'list' | 'grid'

export const ObservationDiaryHistory: React.FC<ObservationDiaryHistoryProps> = ({
  open,
  onClose,
  patient,
}) => {
  const queryClient = useQueryClient()
  const { enqueueSnackbar } = useSnackbar()
  const [selectedDocumentId, setSelectedDocumentId] = useState<string | null>(null)
  const [signDialogOpen, setSignDialogOpen] = useState(false)
  const [documentToSign, setDocumentToSign] = useState<ClinicalDocument | null>(null)
  const [viewMode, setViewMode] = useState<ViewMode>('list')
  const [searchQuery, setSearchQuery] = useState('')

  // Загружаем все дневниковые записи (ProgressNote) для пациента
  const { data: diaries = [], isLoading, error } = useQuery({
    queryKey: ['observation-diaries', patient.id],
    queryFn: () =>
      clinicalDocumentsService.getAll({
        patientId: patient.id,
        documentType: ClinicalDocumentType.ProgressNote,
      }),
    enabled: open && !!patient.id,
  })

  // Извлекаем структурированные данные из дневника
  const getDiaryData = (diary: ClinicalDocument) => {
    try {
      const structuredData =
        typeof diary.structuredData === 'string'
          ? JSON.parse(diary.structuredData)
          : diary.structuredData || {}

      return {
        generalCondition: structuredData.assessment?.generalCondition || structuredData.objective?.generalCondition || '',
        complaints: structuredData.subjective?.complaints || '',
        temperature: diary.temperature || structuredData.objective?.vitalSigns?.temperature,
        bloodPressure:
          diary.bloodPressureSystolic && diary.bloodPressureDiastolic
            ? `${diary.bloodPressureSystolic}/${diary.bloodPressureDiastolic}`
            : structuredData.objective?.vitalSigns?.bloodPressure
            ? `${structuredData.objective.vitalSigns.bloodPressure.systolic || ''}/${structuredData.objective.vitalSigns.bloodPressure.diastolic || ''}`
            : null,
        heartRate: diary.heartRate || structuredData.objective?.vitalSigns?.heartRate,
        respiratoryRate: diary.respiratoryRate || structuredData.objective?.vitalSigns?.respiratoryRate,
        spO2: diary.spO2 || structuredData.objective?.vitalSigns?.spO2,
        appointments: structuredData.plan?.appointments || '',
        recommendations: structuredData.plan?.recommendations || '',
      }
    } catch (error) {
      console.warn('[ObservationDiaryHistory] Error parsing structured data:', error)
      return {
        generalCondition: '',
        complaints: '',
        temperature: diary.temperature || null,
        bloodPressure:
          diary.bloodPressureSystolic && diary.bloodPressureDiastolic
            ? `${diary.bloodPressureSystolic}/${diary.bloodPressureDiastolic}`
            : null,
        heartRate: diary.heartRate || null,
        respiratoryRate: diary.respiratoryRate || null,
        spO2: diary.spO2 || null,
        appointments: '',
        recommendations: '',
      }
    }
  }

  // Сортируем по дате осмотра (от новых к старым) и фильтруем по поисковому запросу
  const sortedAndFilteredDiaries = useMemo(() => {
    let filtered = [...diaries]

    // Применяем поисковый фильтр
    if (searchQuery.trim()) {
      const query = searchQuery.toLowerCase().trim()
      filtered = filtered.filter((diary) => {
        const diaryData = getDiaryData(diary)
        const examinationDate = format(parseISO(diary.examinationDate), 'dd.MM.yyyy HH:mm', { locale: ru })
        const staffName = diary.staffName?.toLowerCase() || ''
        
        // Поиск по дате
        if (examinationDate.toLowerCase().includes(query)) return true
        
        // Поиск по врачу
        if (staffName.includes(query)) return true
        
        // Поиск по общему состоянию
        if (diaryData.generalCondition.toLowerCase().includes(query)) return true
        
        // Поиск по жалобам
        if (diaryData.complaints.toLowerCase().includes(query)) return true
        
        // Поиск по назначениям
        if (diaryData.appointments.toLowerCase().includes(query)) return true
        
        // Поиск по рекомендациям
        if (diaryData.recommendations.toLowerCase().includes(query)) return true
        
        // Поиск по статусу подписания
        if (diary.isSigned && 'подписан'.includes(query)) return true
        if (!diary.isSigned && 'не подписан'.includes(query)) return true
        
        // Поиск по витальным показателям
        if (diaryData.temperature && String(diaryData.temperature).includes(query)) return true
        if (diaryData.bloodPressure && diaryData.bloodPressure.includes(query)) return true
        if (diaryData.heartRate && String(diaryData.heartRate).includes(query)) return true
        
        return false
      })
    }

    // Сортируем по дате
    return filtered.sort((a, b) => {
      const dateA = new Date(a.examinationDate).getTime()
      const dateB = new Date(b.examinationDate).getTime()
      return dateB - dateA // Новые первыми
    })
  }, [diaries, searchQuery])


  const handleViewDiary = (documentId: string) => {
    setSelectedDocumentId(documentId)
  }

  const handleCloseView = () => {
    setSelectedDocumentId(null)
  }

  const handleSignDiary = (diary: ClinicalDocument) => {
    setDocumentToSign(diary)
    setSignDialogOpen(true)
  }

  const handleSignSuccess = () => {
    queryClient.invalidateQueries({ queryKey: ['observation-diaries', patient.id] })
    queryClient.invalidateQueries({ queryKey: ['clinical-documents', patient.id] })
    enqueueSnackbar('Дневник наблюдения успешно подписан', { variant: 'success' })
    setSignDialogOpen(false)
    setDocumentToSign(null)
  }

  const handleSignClose = () => {
    setSignDialogOpen(false)
    setDocumentToSign(null)
  }

  const handlePrint = async (diary: ClinicalDocument) => {
    try {
      const html = await clinicalDocumentsService.getPreview(diary.id)
      const printWindow = window.open('', '_blank')
      if (printWindow) {
        printWindow.document.write(html)
        printWindow.document.close()
        printWindow.onload = () => {
          printWindow.print()
        }
      }
    } catch (error) {
      console.error('Ошибка при печати дневника:', error)
      enqueueSnackbar('Ошибка при печати дневника', { variant: 'error' })
    }
  }

  const handleExportPdf = async (diary: ClinicalDocument) => {
    try {
      const blob = await clinicalDocumentsService.exportToPdf(diary.id)
      const url = window.URL.createObjectURL(blob)
      const link = window.document.createElement('a')
      link.href = url
      link.download = `Дневник_наблюдения_${format(parseISO(diary.examinationDate), 'dd.MM.yyyy', { locale: ru })}_${diary.id}.pdf`
      window.document.body.appendChild(link)
      link.click()
      window.document.body.removeChild(link)
      window.URL.revokeObjectURL(url)
      enqueueSnackbar('Дневник экспортирован в PDF', { variant: 'success' })
    } catch (error) {
      console.error('Ошибка при экспорте дневника в PDF:', error)
      enqueueSnackbar('Ошибка при экспорте дневника в PDF', { variant: 'error' })
    }
  }

  return (
    <>
      <Dialog open={open} onClose={onClose} maxWidth="md" fullWidth>
        <DialogTitle>
          <Stack direction="row" spacing={1} alignItems="center" justifyContent="space-between">
            <Stack direction="row" spacing={1} alignItems="center">
              <EventNoteIcon color="primary" />
              <Box>
                <Typography variant="h6">История дневников наблюдения</Typography>
                <Typography variant="body2" color="text.secondary">
                  {patient.lastName} {patient.firstName} {patient.middleName}
                </Typography>
              </Box>
            </Stack>
            <IconButton onClick={onClose} size="small">
              <CloseIcon />
            </IconButton>
          </Stack>
        </DialogTitle>
        <DialogContent>
          {isLoading ? (
            <Box sx={{ display: 'flex', justifyContent: 'center', alignItems: 'center', minHeight: '200px' }}>
              <CircularProgress />
            </Box>
          ) : error ? (
            <Alert severity="error" sx={{ mt: 2 }}>
              Ошибка при загрузке истории дневников: {error instanceof Error ? error.message : 'Неизвестная ошибка'}
            </Alert>
          ) : sortedAndFilteredDiaries.length === 0 ? (
            <Alert severity="info" sx={{ mt: 2 }}>
              <Typography variant="body2">
                {searchQuery.trim() 
                  ? 'Дневники наблюдения, соответствующие поисковому запросу, не найдены'
                  : 'Дневники наблюдения для данного пациента не найдены'}
              </Typography>
              {!searchQuery.trim() && (
                <Typography variant="caption" color="text.secondary" sx={{ mt: 1, display: 'block' }}>
                  Создайте первый дневник наблюдения, используя кнопку в карточке пациента
                </Typography>
              )}
            </Alert>
          ) : (
            <>
              {/* Панель инструментов: поиск и переключатель вида */}
              <Toolbar
                variant="dense"
                sx={{
                  px: { xs: 1, sm: 2 },
                  py: 1,
                  minHeight: 'auto !important',
                  bgcolor: 'background.paper',
                  borderRadius: 1,
                  mb: 2,
                  gap: 2,
                  flexWrap: 'wrap',
                }}
              >
                <TextField
                  placeholder="Поиск по дате, врачу, состоянию, жалобам..."
                  size="small"
                  value={searchQuery}
                  onChange={(e) => setSearchQuery(e.target.value)}
                  InputProps={{
                    startAdornment: (
                      <InputAdornment position="start">
                        <SearchIcon fontSize="small" />
                      </InputAdornment>
                    ),
                  }}
                  sx={{
                    flexGrow: 1,
                    minWidth: { xs: '100%', sm: '300px' },
                  }}
                />
                <ToggleButtonGroup
                  value={viewMode}
                  exclusive
                  onChange={(_, newMode) => {
                    if (newMode !== null) {
                      setViewMode(newMode)
                    }
                  }}
                  size="small"
                >
                  <ToggleButton value="list" aria-label="список">
                    <ViewListIcon fontSize="small" sx={{ mr: 0.5 }} />
                    Список
                  </ToggleButton>
                  <ToggleButton value="grid" aria-label="плитка">
                    <ViewModuleIcon fontSize="small" sx={{ mr: 0.5 }} />
                    Плитка
                  </ToggleButton>
                </ToggleButtonGroup>
                <Chip
                  label={`Найдено: ${sortedAndFilteredDiaries.length}`}
                  size="small"
                  color="primary"
                  variant="outlined"
                />
              </Toolbar>

              {/* Отображение в виде списка */}
              {viewMode === 'list' ? (
                <Stack spacing={2}>
                  {sortedAndFilteredDiaries.map((diary) => {
                const diaryData = getDiaryData(diary)
                const examinationDate = parseISO(diary.examinationDate)
                const isToday = format(examinationDate, 'yyyy-MM-dd') === format(new Date(), 'yyyy-MM-dd')

                return (
                  <Card
                    key={diary.id}
                    sx={{
                      transition: 'all 0.2s ease',
                      '&:hover': {
                        boxShadow: 4,
                        transform: 'translateY(-2px)',
                      },
                    }}
                  >
                    <CardContent>
                      <Stack spacing={1.5}>
                        {/* Заголовок записи */}
                        <Stack direction="row" spacing={1} alignItems="center" justifyContent="space-between">
                          <Stack direction="row" spacing={1} alignItems="center">
                            <EventNoteIcon color="primary" fontSize="small" />
                            <Typography variant="subtitle1" fontWeight="bold">
                              {format(examinationDate, 'dd.MM.yyyy HH:mm', { locale: ru })}
                            </Typography>
                            {isToday && (
                              <Chip
                                label="Сегодня"
                                size="small"
                                color="primary"
                                variant="outlined"
                                sx={{ height: 20, fontSize: '0.7rem' }}
                              />
                            )}
                          </Stack>
                          <Stack direction="row" spacing={1} alignItems="center" flexWrap="wrap">
                            {diary.isSigned ? (
                              <Chip
                                icon={<CheckCircleIcon />}
                                label="Подписан"
                                size="small"
                                color="success"
                                variant="outlined"
                              />
                            ) : (
                              <Chip
                                label="Не подписан"
                                size="small"
                                color="warning"
                                variant="outlined"
                              />
                            )}
                            <Stack direction="row" spacing={0.5} flexWrap="wrap">
                              <Button
                                size="small"
                                startIcon={<VisibilityIcon />}
                                onClick={() => handleViewDiary(diary.id)}
                                variant="outlined"
                              >
                                Просмотр
                              </Button>
                              <Button
                                size="small"
                                startIcon={<PrintIcon />}
                                onClick={() => handlePrint(diary)}
                                variant="outlined"
                                title="Печать"
                              >
                                Печать
                              </Button>
                              <Button
                                size="small"
                                startIcon={<PictureAsPdfIcon />}
                                onClick={() => handleExportPdf(diary)}
                                variant="outlined"
                                title="Экспорт в PDF"
                              >
                                PDF
                              </Button>
                              {!diary.isSigned && (
                                <Button
                                  size="small"
                                  startIcon={<EditIcon />}
                                  onClick={() => handleSignDiary(diary)}
                                  variant="contained"
                                  color="primary"
                                >
                                  Подписать
                                </Button>
                              )}
                            </Stack>
                          </Stack>
                        </Stack>

                        <Divider />

                        {/* Врач */}
                        <Typography variant="caption" color="text.secondary">
                          Врач: {diary.staffName || 'Не указан'}
                        </Typography>

                        {/* Общее состояние */}
                        {diaryData.generalCondition && (
                          <Box>
                            <Typography variant="caption" color="text.secondary" sx={{ display: 'block', mb: 0.5 }}>
                              Общее состояние:
                            </Typography>
                            <Chip
                              label={diaryData.generalCondition}
                              size="small"
                              color={
                                diaryData.generalCondition.includes('удовлетворительное')
                                  ? 'success'
                                  : diaryData.generalCondition.includes('тяжелое')
                                  ? 'error'
                                  : 'warning'
                              }
                              variant="outlined"
                            />
                          </Box>
                        )}

                        {/* Жалобы */}
                        {diaryData.complaints && (
                          <Box>
                            <Typography variant="caption" color="text.secondary" sx={{ display: 'block', mb: 0.5 }}>
                              Жалобы:
                            </Typography>
                            <Typography variant="body2" sx={{ pl: 1 }}>
                              {diaryData.complaints.length > 150
                                ? `${diaryData.complaints.substring(0, 150)}...`
                                : diaryData.complaints}
                            </Typography>
                          </Box>
                        )}

                        {/* Витальные показатели */}
                        {(diaryData.temperature ||
                          diaryData.bloodPressure ||
                          diaryData.heartRate ||
                          diaryData.respiratoryRate ||
                          diaryData.spO2) && (
                          <Box>
                            <Typography variant="caption" color="text.secondary" sx={{ display: 'block', mb: 0.5 }}>
                              Витальные показатели:
                            </Typography>
                            <Stack direction="row" spacing={1} flexWrap="wrap">
                              {diaryData.temperature && (
                                <Chip
                                  label={`Т: ${diaryData.temperature}°C`}
                                  size="small"
                                  variant="outlined"
                                  sx={{ fontSize: '0.75rem' }}
                                />
                              )}
                              {diaryData.bloodPressure && (
                                <Chip
                                  label={`АД: ${diaryData.bloodPressure} мм рт.ст.`}
                                  size="small"
                                  variant="outlined"
                                  sx={{ fontSize: '0.75rem' }}
                                />
                              )}
                              {diaryData.heartRate && (
                                <Chip
                                  label={`Пульс: ${diaryData.heartRate} уд/мин`}
                                  size="small"
                                  variant="outlined"
                                  sx={{ fontSize: '0.75rem' }}
                                />
                              )}
                              {diaryData.respiratoryRate && (
                                <Chip
                                  label={`ЧДД: ${diaryData.respiratoryRate} вдох/мин`}
                                  size="small"
                                  variant="outlined"
                                  sx={{ fontSize: '0.75rem' }}
                                />
                              )}
                              {diaryData.spO2 && (
                                <Chip
                                  label={`SpO2: ${diaryData.spO2}%`}
                                  size="small"
                                  variant="outlined"
                                  sx={{ fontSize: '0.75rem' }}
                                />
                              )}
                            </Stack>
                          </Box>
                        )}

                        {/* Назначения */}
                        {diaryData.appointments && (
                          <Box>
                            <Typography variant="caption" color="text.secondary" sx={{ display: 'block', mb: 0.5 }}>
                              Назначения:
                            </Typography>
                            <Typography variant="body2" sx={{ pl: 1 }}>
                              {diaryData.appointments.length > 150
                                ? `${diaryData.appointments.substring(0, 150)}...`
                                : diaryData.appointments}
                            </Typography>
                          </Box>
                        )}
                      </Stack>
                    </CardContent>
                  </Card>
                )
              })}
              </Stack>
              ) : (
                /* Отображение в виде плитки */
                <Grid container spacing={2}>
                  {sortedAndFilteredDiaries.map((diary) => {
                    const diaryData = getDiaryData(diary)
                    const examinationDate = parseISO(diary.examinationDate)
                    const isToday = format(examinationDate, 'yyyy-MM-dd') === format(new Date(), 'yyyy-MM-dd')

                    return (
                      <Grid item xs={12} sm={6} md={4} key={diary.id}>
                        <Card
                          sx={{
                            height: '100%',
                            display: 'flex',
                            flexDirection: 'column',
                            transition: 'all 0.2s ease',
                            '&:hover': {
                              boxShadow: 4,
                              transform: 'translateY(-2px)',
                            },
                          }}
                        >
                          <CardContent sx={{ flexGrow: 1, display: 'flex', flexDirection: 'column', pb: 1 }}>
                            <Stack spacing={1.5} sx={{ flexGrow: 1 }}>
                              {/* Заголовок записи */}
                              <Stack spacing={0.5}>
                                <Stack direction="row" spacing={1} alignItems="center" justifyContent="space-between">
                                  <Stack direction="row" spacing={1} alignItems="center">
                                    <EventNoteIcon color="primary" fontSize="small" />
                                    <Typography variant="subtitle2" fontWeight="bold" noWrap>
                                      {format(examinationDate, 'dd.MM.yyyy', { locale: ru })}
                                    </Typography>
                                    {isToday && (
                                      <Chip
                                        label="Сегодня"
                                        size="small"
                                        color="primary"
                                        variant="outlined"
                                        sx={{ height: 20, fontSize: '0.65rem' }}
                                      />
                                    )}
                                  </Stack>
                                  {diary.isSigned ? (
                                    <CheckCircleIcon color="success" fontSize="small" />
                                  ) : (
                                    <Chip
                                      label="Не подписан"
                                      size="small"
                                      color="warning"
                                      variant="outlined"
                                      sx={{ height: 18, fontSize: '0.65rem' }}
                                    />
                                  )}
                                </Stack>
                                <Typography variant="caption" color="text.secondary" noWrap>
                                  {format(examinationDate, 'HH:mm', { locale: ru })} • {diary.staffName || 'Врач не указан'}
                                </Typography>
                              </Stack>

                              <Divider />

                              {/* Общее состояние */}
                              {diaryData.generalCondition && (
                                <Box>
                                  <Typography variant="caption" color="text.secondary" sx={{ display: 'block', mb: 0.5 }}>
                                    Состояние:
                                  </Typography>
                                  <Chip
                                    label={diaryData.generalCondition}
                                    size="small"
                                    color={
                                      diaryData.generalCondition.includes('удовлетворительное')
                                        ? 'success'
                                        : diaryData.generalCondition.includes('тяжелое')
                                        ? 'error'
                                        : 'warning'
                                    }
                                    variant="outlined"
                                    sx={{ fontSize: '0.7rem' }}
                                  />
                                </Box>
                              )}

                              {/* Краткие данные */}
                              <Box sx={{ flexGrow: 1 }}>
                                {diaryData.complaints && (
                                  <Typography
                                    variant="caption"
                                    color="text.secondary"
                                    sx={{
                                      display: '-webkit-box',
                                      WebkitLineClamp: 2,
                                      WebkitBoxOrient: 'vertical',
                                      overflow: 'hidden',
                                      mb: 0.5,
                                    }}
                                  >
                                    <strong>Жалобы:</strong> {diaryData.complaints}
                                  </Typography>
                                )}
                                
                                {/* Витальные показатели компактно */}
                                {(diaryData.temperature ||
                                  diaryData.bloodPressure ||
                                  diaryData.heartRate) && (
                                  <Stack direction="row" spacing={0.5} flexWrap="wrap" sx={{ mt: 1 }}>
                                    {diaryData.temperature && (
                                      <Chip
                                        label={`Т: ${diaryData.temperature}°C`}
                                        size="small"
                                        variant="outlined"
                                        sx={{ fontSize: '0.65rem', height: 20 }}
                                      />
                                    )}
                                    {diaryData.bloodPressure && (
                                      <Chip
                                        label={`АД: ${diaryData.bloodPressure}`}
                                        size="small"
                                        variant="outlined"
                                        sx={{ fontSize: '0.65rem', height: 20 }}
                                      />
                                    )}
                                    {diaryData.heartRate && (
                                      <Chip
                                        label={`П: ${diaryData.heartRate}`}
                                        size="small"
                                        variant="outlined"
                                        sx={{ fontSize: '0.65rem', height: 20 }}
                                      />
                                    )}
                                  </Stack>
                                )}
                              </Box>

                              {/* Действия */}
                              <Stack direction="row" spacing={0.5} flexWrap="wrap">
                                <Button
                                  size="small"
                                  startIcon={<VisibilityIcon />}
                                  onClick={() => handleViewDiary(diary.id)}
                                  variant="outlined"
                                  sx={{ fontSize: '0.75rem', minWidth: 'auto', px: 1 }}
                                >
                                  Просмотр
                                </Button>
                                <Button
                                  size="small"
                                  startIcon={<PrintIcon />}
                                  onClick={() => handlePrint(diary)}
                                  variant="outlined"
                                  sx={{ fontSize: '0.75rem', minWidth: 'auto', px: 1 }}
                                  title="Печать"
                                >
                                  Печать
                                </Button>
                                {!diary.isSigned && (
                                  <Button
                                    size="small"
                                    startIcon={<EditIcon />}
                                    onClick={() => handleSignDiary(diary)}
                                    variant="contained"
                                    color="primary"
                                    sx={{ fontSize: '0.75rem', minWidth: 'auto', px: 1 }}
                                  >
                                    Подписать
                                  </Button>
                                )}
                              </Stack>
                            </Stack>
                          </CardContent>
                        </Card>
                      </Grid>
                    )
                  })}
                </Grid>
              )}
            </>
          )}
        </DialogContent>
        <DialogActions>
          <Button onClick={onClose}>Закрыть</Button>
        </DialogActions>
      </Dialog>

      {/* Диалог просмотра дневника */}
      {selectedDocumentId && (
        <ClinicalDocumentViewDialog
          open={!!selectedDocumentId}
          documentId={selectedDocumentId}
          onClose={handleCloseView}
        />
      )}

      {/* Диалог подписания дневника */}
      {documentToSign && (
        <DocumentSignDialog
          open={signDialogOpen}
          document={documentToSign}
          onClose={handleSignClose}
          onSigned={handleSignSuccess}
        />
      )}
    </>
  )
}

