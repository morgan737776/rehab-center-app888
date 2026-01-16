import { useState, useRef } from 'react'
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
  Alert,
  Button,
  IconButton,
  Chip,
  TextField,
  Grid,
  Card,
  CardContent,
  MenuItem,
  Dialog,
  DialogTitle,
  DialogContent,
  DialogActions,
  Autocomplete,
  List,
  ListItem,
  ListItemText,
} from '@mui/material'
import { useQuery, useQueryClient } from '@tanstack/react-query'
import { documentsService, DocumentDto } from '@/services/documents.service'
import { patientsService } from '@/services/patients.service'
import { LoadingSpinner } from '@/components/common/LoadingSpinner'
import UploadIcon from '@mui/icons-material/Upload'
import DownloadIcon from '@mui/icons-material/Download'
import DeleteIcon from '@mui/icons-material/Delete'
import HistoryIcon from '@mui/icons-material/History'
import DescriptionIcon from '@mui/icons-material/Description'
import PictureAsPdfIcon from '@mui/icons-material/PictureAsPdf'
import ImageIcon from '@mui/icons-material/Image'

const DocumentsPage = () => {
  const queryClient = useQueryClient()
  const fileInputRef = useRef<HTMLInputElement>(null)
  const [uploadDialogOpen, setUploadDialogOpen] = useState(false)
  const [versionsDialogOpen, setVersionsDialogOpen] = useState(false)
  const [selectedDocumentId, setSelectedDocumentId] = useState<string | null>(null)
  const [selectedFile, setSelectedFile] = useState<File | null>(null)
  const [uploadForm, setUploadForm] = useState({
    patientId: '',
    category: 'Другое',
    tags: '',
    description: '',
  })
  const [filterCategory, setFilterCategory] = useState<string>('')
  const [documentVersions, setDocumentVersions] = useState<any[]>([])

  const { data: documents, isLoading, error } = useQuery({
    queryKey: ['documents', filterCategory],
    queryFn: () => documentsService.getAll(undefined, undefined, filterCategory || undefined),
  })

  const { data: patients = [] } = useQuery({
    queryKey: ['patients'],
    queryFn: () => patientsService.getAll(),
    enabled: uploadDialogOpen,
  })

  const handleUpload = async () => {
    if (!selectedFile) return

    try {
      await documentsService.upload(selectedFile, {
        patientId: uploadForm.patientId || undefined,
        category: uploadForm.category,
        tags: uploadForm.tags || undefined,
        description: uploadForm.description || undefined,
      })
      queryClient.invalidateQueries({ queryKey: ['documents'] })
      setUploadDialogOpen(false)
      setSelectedFile(null)
      setUploadForm({ patientId: '', category: 'Другое', tags: '', description: '' })
    } catch (err) {
      console.error('Ошибка загрузки:', err)
    }
  }

  const handleDownload = async (doc: DocumentDto) => {
    try {
      const blob = await documentsService.download(doc.id)
      const url = window.URL.createObjectURL(blob)
      const a = document.createElement('a')
      a.href = url
      a.download = doc.originalFileName
      document.body.appendChild(a)
      a.click()
      window.URL.revokeObjectURL(url)
      document.body.removeChild(a)
    } catch (err) {
      console.error('Ошибка скачивания:', err)
    }
  }

  const handleViewVersions = async (docId: string) => {
    try {
      const versions = await documentsService.getVersions(docId)
      setDocumentVersions(versions)
      setSelectedDocumentId(docId)
      setVersionsDialogOpen(true)
    } catch (err) {
      console.error('Ошибка загрузки версий:', err)
    }
  }

  const handleDelete = async (id: string) => {
    if (window.confirm('Вы уверены, что хотите удалить этот документ?')) {
      await documentsService.delete(id)
      queryClient.invalidateQueries({ queryKey: ['documents'] })
    }
  }

  const getFileIcon = (mimeType: string) => {
    if (mimeType.includes('pdf')) return <PictureAsPdfIcon />
    if (mimeType.includes('image')) return <ImageIcon />
    return <DescriptionIcon />
  }

  const formatFileSize = (bytes: number) => {
    if (bytes < 1024) return bytes + ' Б'
    if (bytes < 1024 * 1024) return (bytes / 1024).toFixed(2) + ' КБ'
    return (bytes / (1024 * 1024)).toFixed(2) + ' МБ'
  }

  if (isLoading) {
    return <LoadingSpinner />
  }

  if (error) {
    return (
      <Alert severity="error">
        Ошибка загрузки данных: {error instanceof Error ? error.message : 'Неизвестная ошибка'}
      </Alert>
    )
  }

  const categories = ['Другое', 'Медицинское', 'Административное', 'Отчёт', 'Фото', 'Справка']
  const totalSize = documents?.reduce((sum, doc) => sum + doc.fileSizeBytes, 0) || 0

  return (
    <Box>
      <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', mb: 3 }}>
        <Typography variant="h4">Документы</Typography>
        <Button
          variant="contained"
          startIcon={<UploadIcon />}
          onClick={() => setUploadDialogOpen(true)}
        >
          Загрузить документ
        </Button>
      </Box>

      {/* Статистика */}
      <Grid container spacing={3} sx={{ mb: 3 }}>
        <Grid item xs={12} sm={4}>
          <Card>
            <CardContent>
              <Typography variant="h6" color="text.secondary">
                Всего документов
              </Typography>
              <Typography variant="h4">{documents?.length || 0}</Typography>
            </CardContent>
          </Card>
        </Grid>
        <Grid item xs={12} sm={4}>
          <Card>
            <CardContent>
              <Typography variant="h6" color="text.secondary">
                Общий размер
              </Typography>
              <Typography variant="h4">{formatFileSize(totalSize)}</Typography>
            </CardContent>
          </Card>
        </Grid>
        <Grid item xs={12} sm={4}>
          <Card>
            <CardContent>
              <Typography variant="h6" color="text.secondary">
                Категорий
              </Typography>
              <Typography variant="h4">{categories.length}</Typography>
            </CardContent>
          </Card>
        </Grid>
      </Grid>

      {/* Фильтры */}
      <Box sx={{ mb: 2 }}>
        <TextField
          select
          label="Категория"
          value={filterCategory}
          onChange={(e) => setFilterCategory(e.target.value)}
          sx={{ minWidth: 200 }}
        >
          <MenuItem value="">Все категории</MenuItem>
          {categories.map((cat) => (
            <MenuItem key={cat} value={cat}>
              {cat}
            </MenuItem>
          ))}
        </TextField>
      </Box>

      {documents && documents.length > 0 ? (
        <TableContainer component={Paper}>
          <Table>
            <TableHead>
              <TableRow>
                <TableCell>Документ</TableCell>
                <TableCell>Размер</TableCell>
                <TableCell>Категория</TableCell>
                <TableCell>Пациент</TableCell>
                <TableCell>Теги</TableCell>
                <TableCell>Версия</TableCell>
                <TableCell>Дата</TableCell>
                <TableCell>Действия</TableCell>
              </TableRow>
            </TableHead>
            <TableBody>
              {documents.map((doc) => (
                <TableRow key={doc.id} hover>
                  <TableCell>
                    <Box sx={{ display: 'flex', alignItems: 'center', gap: 1 }}>
                      {getFileIcon(doc.mimeType)}
                      <Typography variant="body2">{doc.originalFileName}</Typography>
                    </Box>
                  </TableCell>
                  <TableCell>{formatFileSize(doc.fileSizeBytes)}</TableCell>
                  <TableCell>
                    <Chip label={doc.category} size="small" />
                  </TableCell>
                  <TableCell>{doc.patientName || '-'}</TableCell>
                  <TableCell>
                    {doc.tags ? (
                      <Box sx={{ display: 'flex', gap: 0.5, flexWrap: 'wrap' }}>
                        {doc.tags.split(',').map((tag, idx) => (
                          <Chip key={idx} label={tag.trim()} size="small" variant="outlined" />
                        ))}
                      </Box>
                    ) : (
                      '-'
                    )}
                  </TableCell>
                  <TableCell>
                    <Chip label={`v${doc.version}`} size="small" color="primary" />
                  </TableCell>
                  <TableCell>
                    {new Date(doc.createdAt).toLocaleDateString('ru-RU')}
                  </TableCell>
                  <TableCell>
                    <Box sx={{ display: 'flex', gap: 1 }}>
                      <IconButton
                        size="small"
                        onClick={() => handleDownload(doc)}
                        title="Скачать"
                      >
                        <DownloadIcon fontSize="small" />
                      </IconButton>
                      {doc.version > 1 && (
                        <IconButton
                          size="small"
                          onClick={() => handleViewVersions(doc.id)}
                          title="История версий"
                        >
                          <HistoryIcon fontSize="small" />
                        </IconButton>
                      )}
                      <IconButton
                        size="small"
                        color="error"
                        onClick={() => handleDelete(doc.id)}
                        title="Удалить"
                      >
                        <DeleteIcon fontSize="small" />
                      </IconButton>
                    </Box>
                  </TableCell>
                </TableRow>
              ))}
            </TableBody>
          </Table>
        </TableContainer>
      ) : (
        <Alert severity="info">Документы не найдены. Загрузите первый документ.</Alert>
      )}

      {/* Диалог загрузки */}
      <Dialog open={uploadDialogOpen} onClose={() => setUploadDialogOpen(false)} maxWidth="sm" fullWidth>
        <DialogTitle>Загрузить документ</DialogTitle>
        <DialogContent dividers>
          <Grid container spacing={2} sx={{ mt: 1 }}>
            <Grid item xs={12}>
              <input
                ref={fileInputRef}
                type="file"
                style={{ display: 'none' }}
                onChange={(e) => setSelectedFile(e.target.files?.[0] || null)}
              />
              <Button
                variant="outlined"
                fullWidth
                startIcon={<UploadIcon />}
                onClick={() => fileInputRef.current?.click()}
              >
                {selectedFile ? selectedFile.name : 'Выбрать файл'}
              </Button>
              {selectedFile && (
                <Typography variant="caption" display="block" sx={{ mt: 1 }}>
                  Размер: {formatFileSize(selectedFile.size)}
                </Typography>
              )}
            </Grid>
            <Grid item xs={12}>
              <Autocomplete
                options={patients}
                getOptionLabel={(option) => option.fullName}
                value={patients.find((p) => p.id === uploadForm.patientId) || null}
                onChange={(_, value) =>
                  setUploadForm((prev) => ({ ...prev, patientId: value?.id || '' }))
                }
                renderInput={(params) => (
                  <TextField {...params} label="Привязать к пациенту (опционально)" />
                )}
              />
            </Grid>
            <Grid item xs={12}>
              <TextField
                fullWidth
                select
                label="Категория"
                value={uploadForm.category}
                onChange={(e) => setUploadForm((prev) => ({ ...prev, category: e.target.value }))}
              >
                {categories.map((cat) => (
                  <MenuItem key={cat} value={cat}>
                    {cat}
                  </MenuItem>
                ))}
              </TextField>
            </Grid>
            <Grid item xs={12}>
              <TextField
                fullWidth
                label="Теги (через запятую)"
                value={uploadForm.tags}
                onChange={(e) => setUploadForm((prev) => ({ ...prev, tags: e.target.value }))}
                placeholder="например: справка, выписка"
              />
            </Grid>
            <Grid item xs={12}>
              <TextField
                fullWidth
                label="Описание"
                multiline
                rows={3}
                value={uploadForm.description}
                onChange={(e) => setUploadForm((prev) => ({ ...prev, description: e.target.value }))}
              />
            </Grid>
          </Grid>
        </DialogContent>
        <DialogActions>
          <Button onClick={() => setUploadDialogOpen(false)}>Отмена</Button>
          <Button
            variant="contained"
            onClick={handleUpload}
            disabled={!selectedFile}
          >
            Загрузить
          </Button>
        </DialogActions>
      </Dialog>

      {/* Диалог версий */}
      <Dialog open={versionsDialogOpen} onClose={() => setVersionsDialogOpen(false)} maxWidth="sm" fullWidth>
        <DialogTitle>История версий документа</DialogTitle>
        <DialogContent>
          <List>
            {documentVersions.map((version) => (
              <ListItem key={version.id}>
                <ListItemText
                  primary={`Версия ${version.version} ${version.isCurrent ? '(текущая)' : ''}`}
                  secondary={
                    <>
                      {version.originalFileName}
                      <br />
                      {formatFileSize(version.fileSizeBytes)} •{' '}
                      {new Date(version.createdAt).toLocaleString('ru-RU')}
                    </>
                  }
                />
                <IconButton
                  size="small"
                  onClick={() => {
                    documentsService.download(version.id).then((blob) => {
                      const url = window.URL.createObjectURL(blob)
                      const a = document.createElement('a')
                      a.href = url
                      a.download = version.originalFileName
                      a.click()
                      window.URL.revokeObjectURL(url)
                    })
                  }}
                >
                  <DownloadIcon fontSize="small" />
                </IconButton>
              </ListItem>
            ))}
          </List>
        </DialogContent>
        <DialogActions>
          <Button onClick={() => setVersionsDialogOpen(false)}>Закрыть</Button>
        </DialogActions>
      </Dialog>
    </Box>
  )
}

export default DocumentsPage
