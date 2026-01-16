import React, { useState, useRef } from 'react'
import {
  Box,
  Typography,
  Button,
  Table,
  TableBody,
  TableCell,
  TableContainer,
  TableHead,
  TableRow,
  Paper,
  IconButton,
  Dialog,
  DialogTitle,
  DialogContent,
  DialogActions,
  TextField,
  MenuItem,
  Chip,
  Alert,
  Grid,
  Card,
  CardContent,
  Tooltip,
  LinearProgress,
  Stack,
  InputAdornment,
  DialogContentText,
} from '@mui/material'
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query'
import { useEffect } from 'react'
import { documentsService, DocumentDto } from '@/services/documents.service'
import { clinicalDocumentsService } from '@/services/clinical/clinicalDocuments.service'
import { ClinicalDocument } from '@/types/clinical.types'
import { queryKeys } from '@/config/queryKeys'
import { medicalEventBus } from '@/services/MedicalEventBus'
import { format } from 'date-fns'
import { ru } from 'date-fns/locale'
import UploadFileIcon from '@mui/icons-material/UploadFile'
import DownloadIcon from '@mui/icons-material/Download'
import DeleteIcon from '@mui/icons-material/Delete'
import VisibilityIcon from '@mui/icons-material/Visibility'
import PictureAsPdfIcon from '@mui/icons-material/PictureAsPdf'
import ImageIcon from '@mui/icons-material/Image'
import DescriptionIcon from '@mui/icons-material/Description'
import SearchIcon from '@mui/icons-material/Search'
import CloseIcon from '@mui/icons-material/Close'
import RefreshIcon from '@mui/icons-material/Refresh'
import HistoryIcon from '@mui/icons-material/History'
import AttachmentIcon from '@mui/icons-material/Attachment'
import { ClinicalDocumentViewDialog } from '@/components/clinical/ClinicalDocumentViewDialog'
import MedicalServicesIcon from '@mui/icons-material/MedicalServices'

const DOCUMENT_CATEGORIES = [
  'Медицинские справки',
  'Выписки',
  'Анализы',
  'Рентген',
  'МРТ/КТ',
  'ЭКГ',
  'УЗИ',
  'Рецепты',
  'Направления',
  'Результаты реабилитации',
  'Договоры',
  'Согласия',
  'Другое',
]

const getFileIcon = (mimeType: string) => {
  if (mimeType?.includes('pdf')) return <PictureAsPdfIcon color="error" />
  if (mimeType?.includes('image')) return <ImageIcon color="primary" />
  return <DescriptionIcon color="action" />
}

const formatFileSize = (bytes: number) => {
  if (bytes < 1024) return `${bytes} Б`
  if (bytes < 1024 * 1024) return `${(bytes / 1024).toFixed(2)} КБ`
  return `${(bytes / (1024 * 1024)).toFixed(2)} МБ`
}

interface DocumentsTabProps {
  patientId: string
}

export const DocumentsTab: React.FC<DocumentsTabProps> = ({ patientId }) => {
  const queryClient = useQueryClient()
  const fileInputRef = useRef<HTMLInputElement>(null)
  const [uploadDialogOpen, setUploadDialogOpen] = useState(false)
  const [previewDialogOpen, setPreviewDialogOpen] = useState(false)
  const [deleteDialogOpen, setDeleteDialogOpen] = useState(false)
  const [versionsDialogOpen, setVersionsDialogOpen] = useState(false)
  const [selectedFile, setSelectedFile] = useState<File | null>(null)
  const [selectedDocument, setSelectedDocument] = useState<DocumentDto | null>(null)
  const [selectedClinicalDocument, setSelectedClinicalDocument] = useState<ClinicalDocument | null>(null)
  const [viewClinicalDocumentId, setViewClinicalDocumentId] = useState<string | null>(null)
  const [documentVersions, setDocumentVersions] = useState<any[]>([])
  const [searchQuery, setSearchQuery] = useState('')
  const [filterCategory, setFilterCategory] = useState<string>('')
  
  const [uploadForm, setUploadForm] = useState({
    category: 'Другое',
    tags: '',
    description: '',
  })

  const { data: documents = [], isLoading, error } = useQuery({
    queryKey: queryKeys.documents.all(patientId, filterCategory || undefined),
    queryFn: () => documentsService.getAll(patientId, undefined, filterCategory || undefined),
  })

  // Загружаем клинические документы из "Клиники"
  const { data: clinicalDocuments = [], isLoading: isLoadingClinical } = useQuery({
    queryKey: queryKeys.clinical.documents.byPatient(patientId),
    queryFn: () => clinicalDocumentsService.getAll({ patientId: patientId }),
    enabled: !!patientId,
    // Автоматическое обновление каждые 5 секунд для "живой" ленты
    refetchInterval: 5000,
  })

  // Подписка на события создания документов через Event Bus
  useEffect(() => {
    const unsubscribe = medicalEventBus.on('DOCUMENT_CREATED', (data) => {
      // Если документ создан для этого пациента, обновляем список
      if (data.patientId === patientId) {
        console.log('[DocumentsTab] Получено событие DOCUMENT_CREATED, обновляем список')
        queryClient.invalidateQueries({
          queryKey: queryKeys.clinical.documents.byPatient(patientId),
        })
        // Принудительно обновляем данные
        queryClient.refetchQueries({
          queryKey: queryKeys.clinical.documents.byPatient(patientId),
        })
      }
    })

    return () => {
      unsubscribe()
    }
  }, [patientId, queryClient])

  // Подписка на события подписания документов
  useEffect(() => {
    const unsubscribe = medicalEventBus.on('DOCUMENT_SIGNED', (data) => {
      if (data.patientId === patientId) {
        console.log('[DocumentsTab] Получено событие DOCUMENT_SIGNED, обновляем список')
        queryClient.invalidateQueries({
          queryKey: queryKeys.clinical.documents.byPatient(patientId),
        })
      }
    })

    return () => {
      unsubscribe()
    }
  }, [patientId, queryClient])

  const uploadMutation = useMutation({
    mutationFn: async () => {
      if (!selectedFile) throw new Error('Файл не выбран')
      return documentsService.upload(selectedFile, {
        patientId,
        category: uploadForm.category,
        tags: uploadForm.tags || undefined,
        description: uploadForm.description || undefined,
      })
    },
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: queryKeys.documents.all(patientId) })
      setUploadDialogOpen(false)
      setSelectedFile(null)
      setUploadForm({ category: 'Другое', tags: '', description: '' })
      if (fileInputRef.current) fileInputRef.current.value = ''
    },
  })

  const deleteMutation = useMutation({
    mutationFn: (id: string) => documentsService.delete(id),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: queryKeys.documents.all(patientId) })
      setDeleteDialogOpen(false)
      setSelectedDocument(null)
    },
  })

  const handleFileSelect = (event: React.ChangeEvent<HTMLInputElement>) => {
    const file = event.target.files?.[0]
    if (file) {
      if (file.size > 50 * 1024 * 1024) {
        alert('Размер файла не должен превышать 50 МБ')
        return
      }
      setSelectedFile(file)
      // Автоматически определяем категорию по имени файла
      const fileName = file.name.toLowerCase()
      if (fileName.includes('справк') || fileName.includes('выписк')) {
        setUploadForm(prev => ({ ...prev, category: 'Медицинские справки' }))
      } else if (fileName.includes('анализ')) {
        setUploadForm(prev => ({ ...prev, category: 'Анализы' }))
      } else if (fileName.includes('рентген') || fileName.includes('xray')) {
        setUploadForm(prev => ({ ...prev, category: 'Рентген' }))
      } else if (fileName.includes('мрт') || fileName.includes('кт') || fileName.includes('mri') || fileName.includes('ct')) {
        setUploadForm(prev => ({ ...prev, category: 'МРТ/КТ' }))
      } else if (fileName.includes('экг') || fileName.includes('ecg')) {
        setUploadForm(prev => ({ ...prev, category: 'ЭКГ' }))
      } else if (fileName.includes('узи') || fileName.includes('us')) {
        setUploadForm(prev => ({ ...prev, category: 'УЗИ' }))
      }
    }
  }

  const handleUpload = () => {
    uploadMutation.mutate()
  }

  const handleDownload = async (doc: DocumentDto) => {
    try {
      const blob = await documentsService.download(doc.id)
      const url = window.URL.createObjectURL(blob)
      const a = document.createElement('a')
      a.href = url
      a.download = doc.originalFileName || doc.fileName
      document.body.appendChild(a)
      a.click()
      window.URL.revokeObjectURL(url)
      document.body.removeChild(a)
    } catch (error) {
      console.error('Ошибка загрузки файла:', error)
      alert('Не удалось загрузить файл')
    }
  }

  const handlePreview = async (doc: DocumentDto) => {
    try {
      const blob = await documentsService.download(doc.id)
      const url = window.URL.createObjectURL(blob)
      setSelectedDocument({ ...doc, previewUrl: url } as any)
      setPreviewDialogOpen(true)
    } catch (error) {
      console.error('Ошибка предпросмотра:', error)
      alert('Не удалось открыть файл для просмотра')
    }
  }

  const handleViewVersions = async (docId: string) => {
    try {
      const versions = await documentsService.getVersions(docId)
      setDocumentVersions(versions)
      setVersionsDialogOpen(true)
    } catch (error) {
      console.error('Ошибка загрузки версий:', error)
    }
  }

  const handleDelete = (doc: DocumentDto) => {
    setSelectedDocument(doc)
    setDeleteDialogOpen(true)
  }

  const confirmDelete = () => {
    if (selectedDocument) {
      deleteMutation.mutate(selectedDocument.id)
    }
  }

  const filteredDocuments = documents.filter((doc) => {
    const matchesSearch =
      searchQuery === '' ||
      doc.originalFileName?.toLowerCase().includes(searchQuery.toLowerCase()) ||
      doc.description?.toLowerCase().includes(searchQuery.toLowerCase()) ||
      doc.tags?.toLowerCase().includes(searchQuery.toLowerCase())
    return matchesSearch
  })

  const groupedByCategory = filteredDocuments.reduce((acc, doc) => {
    const category = doc.category || 'Другое'
    if (!acc[category]) acc[category] = []
    acc[category].push(doc)
    return acc
  }, {} as Record<string, DocumentDto[]>)

  if (error) {
    return (
      <Alert severity="error">
        Ошибка загрузки документов: {error instanceof Error ? error.message : 'Неизвестная ошибка'}
      </Alert>
    )
  }

  return (
    <Box>
      {/* Header */}
      <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', mb: 3, flexWrap: 'wrap', gap: 2 }}>
        <Typography variant="h6">Документы пациента</Typography>
        <Typography variant="body2" color="text.secondary">
          Файловые документы: {documents.length} | Заключения из Клиники: {clinicalDocuments.length}
        </Typography>
        <Stack direction="row" spacing={1}>
          <Button
            variant="contained"
            startIcon={<UploadFileIcon />}
            onClick={() => setUploadDialogOpen(true)}
            size="small"
          >
            Загрузить документ
          </Button>
          <IconButton 
            onClick={() => {
              queryClient.invalidateQueries({ queryKey: queryKeys.documents.all(patientId) })
              queryClient.invalidateQueries({ queryKey: queryKeys.clinical.documents.byPatient(patientId) })
              queryClient.refetchQueries({ queryKey: queryKeys.clinical.documents.byPatient(patientId) })
            }} 
            size="small"
            title="Обновить список документов"
          >
            <RefreshIcon />
          </IconButton>
        </Stack>
      </Box>

      {/* Filters */}
      <Grid container spacing={2} sx={{ mb: 3 }}>
        <Grid item xs={12} md={6}>
          <TextField
            fullWidth
            size="small"
            placeholder="Поиск документов..."
            value={searchQuery}
            onChange={(e) => setSearchQuery(e.target.value)}
            InputProps={{
              startAdornment: (
                <InputAdornment position="start">
                  <SearchIcon />
                </InputAdornment>
              ),
              endAdornment: searchQuery && (
                <InputAdornment position="end">
                  <IconButton size="small" onClick={() => setSearchQuery('')}>
                    <CloseIcon fontSize="small" />
                  </IconButton>
                </InputAdornment>
              ),
            }}
          />
        </Grid>
        <Grid item xs={12} md={6}>
          <TextField
            fullWidth
            size="small"
            select
            label="Категория"
            value={filterCategory}
            onChange={(e) => setFilterCategory(e.target.value)}
          >
            <MenuItem value="">Все категории</MenuItem>
            {DOCUMENT_CATEGORIES.map((cat) => (
              <MenuItem key={cat} value={cat}>
                {cat}
              </MenuItem>
            ))}
          </TextField>
        </Grid>
      </Grid>

      {/* Statistics */}
      <Grid container spacing={2} sx={{ mb: 3 }}>
        <Grid item xs={12} sm={6} md={3}>
          <Card>
            <CardContent>
              <Typography variant="caption" color="text.secondary">
                Всего документов
              </Typography>
              <Typography variant="h5">{documents.length}</Typography>
            </CardContent>
          </Card>
        </Grid>
        <Grid item xs={12} sm={6} md={3}>
          <Card>
            <CardContent>
              <Typography variant="caption" color="text.secondary">
                Общий размер
              </Typography>
              <Typography variant="h5">
                {formatFileSize(documents.reduce((sum, d) => sum + d.fileSizeBytes, 0))}
              </Typography>
            </CardContent>
          </Card>
        </Grid>
        <Grid item xs={12} sm={6} md={3}>
          <Card>
            <CardContent>
              <Typography variant="caption" color="text.secondary">
                Категорий
              </Typography>
              <Typography variant="h5">{Object.keys(groupedByCategory).length}</Typography>
            </CardContent>
          </Card>
        </Grid>
        <Grid item xs={12} sm={6} md={3}>
          <Card>
            <CardContent>
              <Typography variant="caption" color="text.secondary">
                Последний документ
              </Typography>
              <Typography variant="body2">
                {documents.length > 0
                  ? format(new Date(documents[0].createdAt), 'dd.MM.yyyy', { locale: ru })
                  : 'Нет документов'}
              </Typography>
            </CardContent>
          </Card>
        </Grid>
      </Grid>

      {/* Клинические документы из "Клиники" */}
      {clinicalDocuments.length > 0 && (
        <Box sx={{ mb: 4 }}>
          <Typography variant="h6" gutterBottom sx={{ display: 'flex', alignItems: 'center', gap: 1 }}>
            <MedicalServicesIcon color="primary" />
            Заключения из Клиники ({clinicalDocuments.length})
          </Typography>
          <TableContainer component={Paper} sx={{ mt: 2 }}>
            <Table>
              <TableHead>
                <TableRow>
                  <TableCell>Тип</TableCell>
                  <TableCell>Название</TableCell>
                  <TableCell>Специалист</TableCell>
                  <TableCell>Дата осмотра</TableCell>
                  <TableCell>Статус</TableCell>
                  <TableCell align="center">Действия</TableCell>
                </TableRow>
              </TableHead>
              <TableBody>
                {clinicalDocuments.map((doc) => (
                  <TableRow key={doc.id} hover>
                    <TableCell>
                      <MedicalServicesIcon color="primary" />
                    </TableCell>
                    <TableCell>
                      <Typography variant="body2" sx={{ fontWeight: 500 }}>
                        {doc.title}
                      </Typography>
                      {doc.primaryDiagnosisDescription && (
                        <Typography variant="caption" color="text.secondary" sx={{ display: 'block', mt: 0.5 }}>
                          {doc.primaryDiagnosisICD10 && `${doc.primaryDiagnosisICD10} - `}
                          {doc.primaryDiagnosisDescription.length > 50 
                            ? `${doc.primaryDiagnosisDescription.substring(0, 50)}...` 
                            : doc.primaryDiagnosisDescription}
                        </Typography>
                      )}
                    </TableCell>
                    <TableCell>
                      <Typography variant="body2">{doc.staffName || 'Не указан'}</Typography>
                    </TableCell>
                    <TableCell>
                      {format(new Date(doc.examinationDate), 'dd.MM.yyyy', { locale: ru })}
                    </TableCell>
                    <TableCell>
                      <Chip 
                        label={doc.isSigned ? 'Подписан' : 'Черновик'} 
                        size="small" 
                        color={doc.isSigned ? 'success' : 'default'} 
                      />
                    </TableCell>
                    <TableCell align="center">
                      <Stack direction="row" spacing={0.5} justifyContent="center">
                        <Tooltip title="Просмотр">
                          <IconButton 
                            size="small" 
                            onClick={() => setViewClinicalDocumentId(doc.id)}
                          >
                            <VisibilityIcon fontSize="small" />
                          </IconButton>
                        </Tooltip>
                      </Stack>
                    </TableCell>
                  </TableRow>
                ))}
              </TableBody>
            </Table>
          </TableContainer>
        </Box>
      )}

      {/* Файловые документы */}
      <Typography variant="h6" gutterBottom>
        Загруженные файлы ({documents.length})
      </Typography>
      {isLoading ? (
        <LinearProgress />
      ) : filteredDocuments.length === 0 ? (
        <Alert severity="info">
          {searchQuery || filterCategory ? 'Документы не найдены по заданным критериям' : 'Документы не загружены'}
        </Alert>
      ) : (
        <TableContainer component={Paper}>
          <Table>
            <TableHead>
              <TableRow>
                <TableCell>Тип</TableCell>
                <TableCell>Название</TableCell>
                <TableCell>Категория</TableCell>
                <TableCell>Размер</TableCell>
                <TableCell>Дата загрузки</TableCell>
                <TableCell>Версия</TableCell>
                <TableCell>Теги</TableCell>
                <TableCell align="center">Действия</TableCell>
              </TableRow>
            </TableHead>
            <TableBody>
              {filteredDocuments.map((doc) => (
                <TableRow key={doc.id} hover>
                  <TableCell>{getFileIcon(doc.mimeType)}</TableCell>
                  <TableCell>
                    <Tooltip title={doc.description || ''}>
                      <Typography variant="body2" sx={{ fontWeight: 500 }}>
                        {doc.originalFileName || doc.fileName}
                      </Typography>
                    </Tooltip>
                    {doc.description && (
                      <Typography variant="caption" color="text.secondary" sx={{ display: 'block', mt: 0.5 }}>
                        {doc.description.length > 50 ? `${doc.description.substring(0, 50)}...` : doc.description}
                      </Typography>
                    )}
                  </TableCell>
                  <TableCell>
                    <Chip label={doc.category || 'Другое'} size="small" color="primary" variant="outlined" />
                  </TableCell>
                  <TableCell>{formatFileSize(doc.fileSizeBytes)}</TableCell>
                  <TableCell>
                    {format(new Date(doc.createdAt), 'dd.MM.yyyy HH:mm', { locale: ru })}
                  </TableCell>
                  <TableCell>
                    <Box sx={{ display: 'flex', alignItems: 'center', gap: 0.5 }}>
                      <Chip label={`v${doc.version}`} size="small" />
                      {doc.version > 1 && (
                        <IconButton
                          size="small"
                          onClick={() => handleViewVersions(doc.id)}
                          title="История версий"
                        >
                          <HistoryIcon fontSize="small" />
                        </IconButton>
                      )}
                    </Box>
                  </TableCell>
                  <TableCell>
                    {doc.tags ? (
                      <Stack direction="row" spacing={0.5} flexWrap="wrap">
                        {doc.tags.split(',').map((tag, i) => (
                          <Chip key={i} label={tag.trim()} size="small" variant="outlined" />
                        ))}
                      </Stack>
                    ) : (
                      '-'
                    )}
                  </TableCell>
                  <TableCell align="center">
                    <Stack direction="row" spacing={0.5} justifyContent="center">
                      <Tooltip title="Просмотр">
                        <IconButton size="small" onClick={() => handlePreview(doc)}>
                          <VisibilityIcon fontSize="small" />
                        </IconButton>
                      </Tooltip>
                      <Tooltip title="Скачать">
                        <IconButton size="small" onClick={() => handleDownload(doc)}>
                          <DownloadIcon fontSize="small" />
                        </IconButton>
                      </Tooltip>
                      <Tooltip title="Удалить">
                        <IconButton size="small" color="error" onClick={() => handleDelete(doc)}>
                          <DeleteIcon fontSize="small" />
                        </IconButton>
                      </Tooltip>
                    </Stack>
                  </TableCell>
                </TableRow>
              ))}
            </TableBody>
          </Table>
        </TableContainer>
      )}

      {/* Upload Dialog */}
      <Dialog open={uploadDialogOpen} onClose={() => setUploadDialogOpen(false)} maxWidth="sm" fullWidth>
        <DialogTitle>Загрузка документа</DialogTitle>
        <DialogContent>
          <Stack spacing={3} sx={{ mt: 1 }}>
            <Box>
              <input
                ref={fileInputRef}
                type="file"
                hidden
                onChange={handleFileSelect}
                accept="*/*"
              />
              <Button
                variant="outlined"
                startIcon={<AttachmentIcon />}
                onClick={() => fileInputRef.current?.click()}
                fullWidth
                sx={{ mb: 1 }}
              >
                {selectedFile ? selectedFile.name : 'Выберите файл'}
              </Button>
              {selectedFile && (
                <Typography variant="caption" color="text.secondary">
                  Размер: {formatFileSize(selectedFile.size)}
                </Typography>
              )}
            </Box>
            <TextField
              fullWidth
              select
              label="Категория"
              value={uploadForm.category}
              onChange={(e) => setUploadForm({ ...uploadForm, category: e.target.value })}
              required
            >
              {DOCUMENT_CATEGORIES.map((cat) => (
                <MenuItem key={cat} value={cat}>
                  {cat}
                </MenuItem>
              ))}
            </TextField>
            <TextField
              fullWidth
              label="Теги (через запятую)"
              value={uploadForm.tags}
              onChange={(e) => setUploadForm({ ...uploadForm, tags: e.target.value })}
              placeholder="например: важный, рентген, перелом"
            />
            <TextField
              fullWidth
              multiline
              rows={3}
              label="Описание"
              value={uploadForm.description}
              onChange={(e) => setUploadForm({ ...uploadForm, description: e.target.value })}
              placeholder="Дополнительная информация о документе"
            />
          </Stack>
        </DialogContent>
        <DialogActions>
          <Button onClick={() => setUploadDialogOpen(false)}>Отмена</Button>
          <Button
            variant="contained"
            onClick={handleUpload}
            disabled={!selectedFile || uploadMutation.isPending}
            startIcon={<UploadFileIcon />}
          >
            {uploadMutation.isPending ? 'Загрузка...' : 'Загрузить'}
          </Button>
        </DialogActions>
      </Dialog>

      {/* Preview Dialog */}
      <Dialog open={previewDialogOpen} onClose={() => setPreviewDialogOpen(false)} maxWidth="lg" fullWidth>
        <DialogTitle>
          <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
            <Typography variant="h6">{selectedDocument?.originalFileName}</Typography>
            <IconButton onClick={() => setPreviewDialogOpen(false)}>
              <CloseIcon />
            </IconButton>
          </Box>
        </DialogTitle>
        <DialogContent>
          {selectedDocument && (
            <Box>
              {selectedDocument.mimeType?.includes('image') && (selectedDocument as any).previewUrl && (
                <img
                  src={(selectedDocument as any).previewUrl}
                  alt={selectedDocument.originalFileName}
                  style={{ maxWidth: '100%', height: 'auto' }}
                />
              )}
              {selectedDocument.mimeType?.includes('pdf') && (selectedDocument as any).previewUrl && (
                <iframe
                  src={(selectedDocument as any).previewUrl}
                  width="100%"
                  height="600px"
                  style={{ border: 'none' }}
                  title={selectedDocument.originalFileName}
                />
              )}
              {!selectedDocument.mimeType?.includes('image') && !selectedDocument.mimeType?.includes('pdf') && (
                <Alert severity="info">
                  Предпросмотр недоступен для данного типа файла. Пожалуйста, скачайте файл для просмотра.
                </Alert>
              )}
            </Box>
          )}
        </DialogContent>
        <DialogActions>
          <Button onClick={() => setPreviewDialogOpen(false)}>Закрыть</Button>
          {selectedDocument && (
            <Button variant="contained" startIcon={<DownloadIcon />} onClick={() => handleDownload(selectedDocument)}>
              Скачать
            </Button>
          )}
        </DialogActions>
      </Dialog>

      {/* Delete Confirmation Dialog */}
      <Dialog open={deleteDialogOpen} onClose={() => setDeleteDialogOpen(false)}>
        <DialogTitle>Удаление документа</DialogTitle>
        <DialogContent>
          <DialogContentText>
            Вы уверены, что хотите удалить документ "{selectedDocument?.originalFileName}"? Это действие нельзя отменить.
          </DialogContentText>
        </DialogContent>
        <DialogActions>
          <Button onClick={() => setDeleteDialogOpen(false)}>Отмена</Button>
          <Button
            variant="contained"
            color="error"
            onClick={confirmDelete}
            disabled={deleteMutation.isPending}
          >
            {deleteMutation.isPending ? 'Удаление...' : 'Удалить'}
          </Button>
        </DialogActions>
      </Dialog>

      {/* Versions Dialog */}
      <Dialog open={versionsDialogOpen} onClose={() => setVersionsDialogOpen(false)} maxWidth="sm" fullWidth>
        <DialogTitle>История версий документа</DialogTitle>
        <DialogContent>
          <TableContainer>
            <Table size="small">
              <TableHead>
                <TableRow>
                  <TableCell>Версия</TableCell>
                  <TableCell>Название</TableCell>
                  <TableCell>Размер</TableCell>
                  <TableCell>Дата</TableCell>
                  <TableCell>Действия</TableCell>
                </TableRow>
              </TableHead>
              <TableBody>
                {documentVersions.map((version) => (
                  <TableRow key={version.id}>
                    <TableCell>
                      <Chip
                        label={`v${version.version}`}
                        size="small"
                        color={version.isCurrent ? 'primary' : 'default'}
                      />
                    </TableCell>
                    <TableCell>{version.originalFileName}</TableCell>
                    <TableCell>{formatFileSize(version.fileSizeBytes)}</TableCell>
                    <TableCell>{format(new Date(version.createdAt), 'dd.MM.yyyy HH:mm', { locale: ru })}</TableCell>
                    <TableCell>
                      <IconButton size="small" onClick={() => handleDownload(version)}>
                        <DownloadIcon fontSize="small" />
                      </IconButton>
                    </TableCell>
                  </TableRow>
                ))}
              </TableBody>
            </Table>
          </TableContainer>
        </DialogContent>
        <DialogActions>
          <Button onClick={() => setVersionsDialogOpen(false)}>Закрыть          </Button>
        </DialogActions>
      </Dialog>

      {/* Clinical Document View Dialog */}
      <ClinicalDocumentViewDialog
        open={viewClinicalDocumentId !== null}
        documentId={viewClinicalDocumentId || ''}
        onClose={() => setViewClinicalDocumentId(null)}
      />
    </Box>
  )
}


