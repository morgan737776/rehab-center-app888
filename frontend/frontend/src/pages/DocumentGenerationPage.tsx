import React, { useState, useEffect } from 'react'
import {
  Box,
  Typography,
  Button,
  Grid,
  Card,
  CardContent,
  Dialog,
  DialogTitle,
  DialogContent,
  DialogActions,
  TextField,
  Autocomplete,
  Stack,
  Chip,
  Table,
  TableBody,
  TableCell,
  TableContainer,
  TableHead,
  TableRow,
  Paper,
  IconButton,
  Alert,
  Menu,
  MenuItem,
  ListItemIcon,
  ListItemText,
  Tooltip,
  Divider,
  Tabs,
  Tab,
  Badge,
  Toolbar,
  InputAdornment,
} from '@mui/material'
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query'
import { documentGenerationService, GeneratedDocument } from '@/services/documentGeneration.service'
import { patientsService } from '@/services/patients.service'
import { format } from 'date-fns'
import { ru } from 'date-fns/locale'
import DescriptionIcon from '@mui/icons-material/Description'
import DownloadIcon from '@mui/icons-material/Download'
import EditIcon from '@mui/icons-material/Edit'
import VerifiedUserIcon from '@mui/icons-material/VerifiedUser'
import AddIcon from '@mui/icons-material/Add'
import PictureAsPdfIcon from '@mui/icons-material/PictureAsPdf'
import CodeIcon from '@mui/icons-material/Code'
import DescriptionOutlinedIcon from '@mui/icons-material/DescriptionOutlined'
import PrintIcon from '@mui/icons-material/Print'
import PreviewIcon from '@mui/icons-material/Preview'
import HistoryIcon from '@mui/icons-material/History'
import FileCopyIcon from '@mui/icons-material/FileCopy'
import SearchIcon from '@mui/icons-material/Search'
import { DocumentEditor } from '@/components/documents/DocumentEditor'

const DocumentGenerationPage = () => {
  const queryClient = useQueryClient()
  const [generateDialogOpen, setGenerateDialogOpen] = useState(false)
  const [editDialogOpen, setEditDialogOpen] = useState(false)
  const [previewDialogOpen, setPreviewDialogOpen] = useState(false)
  const [versionsDialogOpen, setVersionsDialogOpen] = useState(false)
  const [selectedDoc, setSelectedDoc] = useState<GeneratedDocument | null>(null)
  const [selectedDocForDownload, setSelectedDocForDownload] = useState<{ id: string; number: string } | null>(null)
  const [downloadMenuAnchor, setDownloadMenuAnchor] = useState<null | HTMLElement>(null)
  const [searchQuery, setSearchQuery] = useState('')
  const [filterType, setFilterType] = useState<string>('')
  const [filterSigned, setFilterSigned] = useState<boolean | null>(null)
  const [activeTab, setActiveTab] = useState(0)

  const { data: templates = [], isLoading: templatesLoading } = useQuery({
    queryKey: ['document-templates'],
    queryFn: () => documentGenerationService.getTemplates(),
  })

  const { data: patients = [] } = useQuery({
    queryKey: ['patients'],
    queryFn: () => patientsService.getAll(),
  })

  const { data: generatedDocs = [], isLoading: docsLoading } = useQuery({
    queryKey: ['generated-documents', filterType, filterSigned, searchQuery],
    queryFn: async () => {
      const docs = await documentGenerationService.getGeneratedDocuments()
      
      let filtered = docs
      
      if (filterType) {
        filtered = filtered.filter(d => d.documentType === filterType)
      }
      
      if (filterSigned !== null) {
        filtered = filtered.filter(d => d.isSigned === filterSigned)
      }
      
      if (searchQuery) {
        const query = searchQuery.toLowerCase()
        filtered = filtered.filter(d => 
          d.documentNumber.toLowerCase().includes(query) ||
          d.documentType.toLowerCase().includes(query) ||
          d.patient?.name.toLowerCase().includes(query)
        )
      }
      
      return filtered
    },
  })

  const generateMutation = useMutation({
    mutationFn: documentGenerationService.generate,
    onSuccess: (data) => {
      queryClient.invalidateQueries({ queryKey: ['generated-documents'] })
      setGenerateDialogOpen(false)
      // Показываем уведомление об успехе
      console.log('Документ успешно создан:', data.documentNumber)
    },
    onError: (error: any) => {
      console.error('Ошибка генерации документа:', error)
      alert(`Ошибка генерации документа: ${error?.response?.data?.message || error?.message || 'Неизвестная ошибка'}`)
    },
  })

  const signMutation = useMutation({
    mutationFn: (id: string) => documentGenerationService.signDocument(id),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['generated-documents'] })
    },
  })

  const createVersionMutation = useMutation({
    mutationFn: ({ id, dto }: { id: string; dto?: any }) => 
      documentGenerationService.createVersion(id, dto),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['generated-documents'] })
      setVersionsDialogOpen(false)
    },
  })

  const handleEdit = async (doc: GeneratedDocument) => {
    try {
      const fullDoc = await documentGenerationService.getGeneratedDocument(doc.id)
      setSelectedDoc(fullDoc)
      setEditDialogOpen(true)
    } catch (error) {
      console.error('Ошибка загрузки документа:', error)
      alert('Не удалось загрузить документ')
    }
  }

  const handlePreview = async (doc: GeneratedDocument) => {
    try {
      const fullDoc = await documentGenerationService.getGeneratedDocument(doc.id)
      setSelectedDoc(fullDoc)
      setPreviewDialogOpen(true)
    } catch (error) {
      console.error('Ошибка загрузки документа:', error)
    }
  }

  const handleDownloadClick = (event: React.MouseEvent<HTMLElement>, docId: string, docNumber: string) => {
    setDownloadMenuAnchor(event.currentTarget)
    setSelectedDocForDownload({ id: docId, number: docNumber })
  }

  const handleDownloadMenuClose = () => {
    setDownloadMenuAnchor(null)
    setSelectedDocForDownload(null)
  }

  const handleDownload = async (format: 'html' | 'pdf' = 'html') => {
    if (!selectedDocForDownload) return

    try {
      const blob = await documentGenerationService.download(selectedDocForDownload.id, format)
      const url = window.URL.createObjectURL(blob)
      const a = document.createElement('a')
      a.href = url
      a.download = `${selectedDocForDownload.number}.${format === 'pdf' ? 'pdf' : 'html'}`
      document.body.appendChild(a)
      a.click()
      window.URL.revokeObjectURL(url)
      document.body.removeChild(a)
      handleDownloadMenuClose()
    } catch (error) {
      console.error('Ошибка скачивания документа:', error)
      alert('Не удалось скачать документ')
      handleDownloadMenuClose()
    }
  }

  const handleExportToPdf = async (docId: string, docNumber: string) => {
    try {
      const blob = await documentGenerationService.exportToPdf(docId)
      const url = window.URL.createObjectURL(blob)
      const a = document.createElement('a')
      a.href = url
      a.download = `${docNumber}.pdf`
      document.body.appendChild(a)
      a.click()
      window.URL.revokeObjectURL(url)
      document.body.removeChild(a)
    } catch (error) {
      console.error('Ошибка экспорта в PDF:', error)
      alert('Не удалось экспортировать документ в PDF')
    }
  }

  const handleExportToDocx = async (docId: string, docNumber: string) => {
    try {
      const blob = await documentGenerationService.exportToDocx(docId)
      const url = window.URL.createObjectURL(blob)
      const a = document.createElement('a')
      a.href = url
      a.download = `${docNumber}.docx`
      document.body.appendChild(a)
      a.click()
      window.URL.revokeObjectURL(url)
      document.body.removeChild(a)
    } catch (error) {
      console.error('Ошибка экспорта в DOCX:', error)
      alert('Не удалось экспортировать документ в DOCX')
    }
  }

  const handlePrint = async (doc: GeneratedDocument) => {
    try {
      const previewHtml = await documentGenerationService.getPreview(doc.id)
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
      alert('Не удалось открыть документ для печати')
    }
  }

  const handleViewVersions = async (doc: GeneratedDocument) => {
    setSelectedDoc(doc)
    setVersionsDialogOpen(true)
  }

  const documentTypes = Array.from(new Set(generatedDocs.map(d => d.documentType)))

  return (
    <Box>
      <Toolbar sx={{ mb: 2, justifyContent: 'space-between', px: 0 }}>
        <Typography variant="h4">Генерация документов</Typography>
        <Button
          variant="contained"
          startIcon={<AddIcon />}
          onClick={() => setGenerateDialogOpen(true)}
        >
          Сгенерировать документ
        </Button>
      </Toolbar>

      <Card sx={{ mb: 3 }}>
        <CardContent>
          <Stack spacing={2}>
            <TextField
              placeholder="Поиск по номеру, типу или пациенту..."
              value={searchQuery}
              onChange={(e) => setSearchQuery(e.target.value)}
              fullWidth
              size="small"
              InputProps={{
                startAdornment: (
                  <InputAdornment position="start">
                    <SearchIcon />
                  </InputAdornment>
                ),
              }}
            />
            <Stack direction="row" spacing={2}>
              <Autocomplete
                options={['', ...documentTypes]}
                getOptionLabel={(option) => option || 'Все типы'}
                value={filterType}
                onChange={(_, value) => setFilterType(value || '')}
                renderInput={(params) => <TextField {...params} label="Тип документа" size="small" />}
                sx={{ minWidth: 200 }}
              />
              <Autocomplete
                options={[
                  { label: 'Все', value: null },
                  { label: 'Подписанные', value: true },
                  { label: 'Не подписанные', value: false },
                ]}
                getOptionLabel={(option) => option.label}
                value={filterSigned}
                onChange={(_, value) => setFilterSigned(value?.value ?? null)}
                renderInput={(params) => <TextField {...params} label="Статус подписи" size="small" />}
                sx={{ minWidth: 200 }}
              />
            </Stack>
          </Stack>
        </CardContent>
      </Card>

      <Tabs value={activeTab} onChange={(_, v) => setActiveTab(v)} sx={{ mb: 2 }}>
        <Tab 
          label={
            <Badge badgeContent={generatedDocs.length} color="primary" showZero>
              Документы
            </Badge>
          } 
        />
        <Tab 
          label={
            <Badge badgeContent={templates.length} color="secondary" showZero>
              Шаблоны
            </Badge>
          } 
        />
      </Tabs>

      {activeTab === 0 && (
        <Card>
          <CardContent>
            <Box sx={{ mb: 2, display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
              <Typography variant="h6">
                Сгенерированные документы ({generatedDocs.length})
              </Typography>
              <Stack direction="row" spacing={1}>
                <Chip 
                  label={`Подписанных: ${generatedDocs.filter(d => d.isSigned).length}`} 
                  color="success" 
                  size="small" 
                  variant="outlined"
                />
                <Chip 
                  label={`Не подписанных: ${generatedDocs.filter(d => !d.isSigned).length}`} 
                  color="warning" 
                  size="small" 
                  variant="outlined"
                />
              </Stack>
            </Box>
            {docsLoading ? (
              <Box sx={{ textAlign: 'center', py: 4 }}>
                <Typography>Загрузка документов...</Typography>
              </Box>
            ) : generatedDocs.length === 0 ? (
              <Alert severity="info" sx={{ mt: 2 }}>
                Документы не найдены. Создайте новый документ, используя кнопку "Сгенерировать документ".
              </Alert>
            ) : (
              <TableContainer component={Paper} variant="outlined">
                <Table>
                  <TableHead>
                    <TableRow sx={{ bgcolor: 'grey.50' }}>
                      <TableCell><strong>Номер</strong></TableCell>
                      <TableCell><strong>Тип</strong></TableCell>
                      <TableCell><strong>Пациент</strong></TableCell>
                      <TableCell><strong>Дата создания</strong></TableCell>
                      <TableCell><strong>Подпись</strong></TableCell>
                      <TableCell align="right"><strong>Действия</strong></TableCell>
                    </TableRow>
                  </TableHead>
                  <TableBody>
                    {generatedDocs.map((doc) => (
                      <TableRow 
                        key={doc.id} 
                        hover
                        sx={{
                          '&:hover': {
                            bgcolor: 'action.hover',
                          },
                          ...(doc.isSigned && {
                            bgcolor: 'success.50',
                          }),
                        }}
                      >
                        <TableCell>
                          <Typography variant="body2" fontWeight="medium">
                            {doc.documentNumber}
                          </Typography>
                        </TableCell>
                        <TableCell>
                          <Chip 
                            label={doc.documentType} 
                            size="small" 
                            color={doc.documentType === 'Справка' ? 'primary' : doc.documentType === 'Выписка' ? 'secondary' : 'default'}
                          />
                        </TableCell>
                        <TableCell>
                          {doc.patient?.name || (
                            <Typography variant="body2" color="text.secondary" fontStyle="italic">
                              Не указан
                            </Typography>
                          )}
                        </TableCell>
                        <TableCell>
                          <Typography variant="body2">
                            {format(new Date(doc.createdAt), 'dd.MM.yyyy', { locale: ru })}
                          </Typography>
                          <Typography variant="caption" color="text.secondary">
                            {format(new Date(doc.createdAt), 'HH:mm', { locale: ru })}
                          </Typography>
                        </TableCell>
                        <TableCell>
                          {doc.isSigned ? (
                            <Tooltip 
                              title={
                                <Box>
                                  <Typography variant="caption" display="block">
                                    Подписан: {doc.signedByStaff?.name || 'Неизвестно'}
                                  </Typography>
                                  {doc.signedDate && (
                                    <Typography variant="caption" display="block">
                                      Дата: {format(new Date(doc.signedDate), 'dd.MM.yyyy HH:mm', { locale: ru })}
                                    </Typography>
                                  )}
                                </Box>
                              }
                            >
                              <Chip
                                icon={<VerifiedUserIcon />}
                                label="Подписан"
                                color="success"
                                size="small"
                              />
                            </Tooltip>
                          ) : (
                            <Tooltip title="Подписать документ">
                              <Button
                                size="small"
                                variant="outlined"
                                color="success"
                                onClick={() => signMutation.mutate(doc.id)}
                                disabled={signMutation.isPending}
                              >
                                Подписать
                              </Button>
                            </Tooltip>
                          )}
                        </TableCell>
                        <TableCell align="right">
                          <Stack direction="row" spacing={0.5} justifyContent="flex-end">
                            <Tooltip title="Редактировать">
                              <IconButton
                                size="small"
                                onClick={() => handleEdit(doc)}
                                disabled={doc.isSigned}
                                color={doc.isSigned ? 'default' : 'primary'}
                              >
                                <EditIcon fontSize="small" />
                              </IconButton>
                            </Tooltip>
                            <Tooltip title="Предпросмотр">
                              <IconButton
                                size="small"
                                onClick={() => handlePreview(doc)}
                                color="info"
                              >
                                <PreviewIcon fontSize="small" />
                              </IconButton>
                            </Tooltip>
                            <Tooltip title="Печать">
                              <IconButton
                                size="small"
                                onClick={() => handlePrint(doc)}
                                color="default"
                              >
                                <PrintIcon fontSize="small" />
                              </IconButton>
                            </Tooltip>
                            <Tooltip title="Версии">
                              <IconButton
                                size="small"
                                onClick={() => handleViewVersions(doc)}
                                color="default"
                              >
                                <HistoryIcon fontSize="small" />
                              </IconButton>
                            </Tooltip>
                            <Tooltip title="Скачать">
                              <IconButton
                                size="small"
                                onClick={(e) => handleDownloadClick(e, doc.id, doc.documentNumber)}
                                color="primary"
                              >
                                <DownloadIcon fontSize="small" />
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
          </CardContent>
        </Card>
      )}

      {activeTab === 1 && (
        <Box>
          <Box sx={{ mb: 3, display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
            <Typography variant="h6">Доступные шаблоны ({templates.length})</Typography>
            <Autocomplete
              options={['', ...Array.from(new Set(templates.map(t => t.category)))]}
              getOptionLabel={(option) => option || 'Все категории'}
              value={filterType}
              onChange={(_, value) => setFilterType(value || '')}
              renderInput={(params) => <TextField {...params} label="Фильтр по категории" size="small" sx={{ minWidth: 250 }} />}
            />
          </Box>
          {templatesLoading ? (
            <Box sx={{ textAlign: 'center', py: 4 }}>
              <Typography>Загрузка шаблонов...</Typography>
            </Box>
          ) : templates.filter(t => !filterType || t.category === filterType).length === 0 ? (
            <Alert severity="info">Шаблоны не найдены</Alert>
          ) : (
            <Grid container spacing={3}>
              {templates
                .filter(t => !filterType || t.category === filterType)
                .map((template) => (
                <Grid item xs={12} md={6} lg={4} key={template.id}>
                  <Card 
                    variant="outlined" 
                    sx={{ 
                      height: '100%',
                      display: 'flex',
                      flexDirection: 'column',
                      transition: 'all 0.2s',
                      '&:hover': {
                        boxShadow: 4,
                        transform: 'translateY(-2px)',
                      },
                      cursor: 'pointer',
                    }}
                    onClick={() => {
                      setGenerateDialogOpen(true)
                      // Можно предзаполнить шаблон
                    }}
                  >
                    <CardContent sx={{ flexGrow: 1 }}>
                      <Stack spacing={2}>
                        <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'start' }}>
                          <Box sx={{ flex: 1 }}>
                            <Typography variant="subtitle1" fontWeight="medium" gutterBottom>
                              {template.name}
                            </Typography>
                            <Chip 
                              label={template.category} 
                              size="small" 
                              color="primary" 
                              variant="outlined"
                              sx={{ mb: 1 }}
                            />
                          </Box>
                          <Chip 
                            label={template.templateType} 
                            size="small" 
                            variant="outlined"
                            color="secondary"
                          />
                        </Box>
                        {template.description && (
                          <Typography variant="body2" color="text.secondary" sx={{ minHeight: 40 }}>
                            {template.description}
                          </Typography>
                        )}
                        {template.fields && template.fields.length > 0 && (
                          <Box>
                            <Typography variant="caption" color="text.secondary" fontWeight="medium" display="block" gutterBottom>
                              Поля для заполнения ({template.fields.length}):
                            </Typography>
                            <Stack direction="row" spacing={0.5} flexWrap="wrap" useFlexGap>
                              {template.fields.slice(0, 5).map((f: any, idx: number) => (
                                <Chip
                                  key={idx}
                                  label={f.label || f.name}
                                  size="small"
                                  variant="outlined"
                                  sx={{ fontSize: '0.7rem' }}
                                />
                              ))}
                              {template.fields.length > 5 && (
                                <Chip
                                  label={`+${template.fields.length - 5} еще`}
                                  size="small"
                                  variant="outlined"
                                  sx={{ fontSize: '0.7rem' }}
                                />
                              )}
                            </Stack>
                          </Box>
                        )}
                        <Button
                          variant="contained"
                          size="small"
                          fullWidth
                          startIcon={<AddIcon />}
                          onClick={(e) => {
                            e.stopPropagation()
                            setGenerateDialogOpen(true)
                          }}
                        >
                          Создать документ
                        </Button>
                      </Stack>
                    </CardContent>
                  </Card>
                </Grid>
              ))}
            </Grid>
          )}
        </Box>
      )}

      {/* Download Menu */}
      <Menu
        anchorEl={downloadMenuAnchor}
        open={Boolean(downloadMenuAnchor)}
        onClose={handleDownloadMenuClose}
      >
        <MenuItem onClick={() => handleDownload('html')}>
          <ListItemIcon>
            <CodeIcon fontSize="small" />
          </ListItemIcon>
          <ListItemText>Скачать HTML</ListItemText>
        </MenuItem>
        <MenuItem onClick={() => selectedDocForDownload && handleExportToPdf(selectedDocForDownload.id, selectedDocForDownload.number)}>
          <ListItemIcon>
            <PictureAsPdfIcon fontSize="small" />
          </ListItemIcon>
          <ListItemText>Экспорт в PDF</ListItemText>
        </MenuItem>
        <MenuItem onClick={() => selectedDocForDownload && handleExportToDocx(selectedDocForDownload.id, selectedDocForDownload.number)}>
          <ListItemIcon>
            <DescriptionOutlinedIcon fontSize="small" />
          </ListItemIcon>
          <ListItemText>Экспорт в Word (DOCX)</ListItemText>
        </MenuItem>
      </Menu>

      {/* Generate Dialog */}
      <GenerateDocumentDialog
        open={generateDialogOpen}
        onClose={() => setGenerateDialogOpen(false)}
        templates={templates}
        patients={patients}
        onGenerate={(dto) => generateMutation.mutate(dto)}
        isLoading={generateMutation.isPending}
      />

      {/* Edit Dialog */}
      <DocumentEditor
        open={editDialogOpen}
        document={selectedDoc}
        onClose={() => {
          setEditDialogOpen(false)
          setSelectedDoc(null)
        }}
        onSave={() => {
          queryClient.invalidateQueries({ queryKey: ['generated-documents'] })
        }}
      />

      {/* Preview Dialog */}
      {previewDialogOpen && selectedDoc && (
        <PreviewDialog
          open={previewDialogOpen}
          document={selectedDoc}
          onClose={() => {
            setPreviewDialogOpen(false)
            setSelectedDoc(null)
          }}
          onPrint={() => handlePrint(selectedDoc)}
        />
      )}

      {/* Versions Dialog */}
      {versionsDialogOpen && selectedDoc && (
        <VersionsDialog
          open={versionsDialogOpen}
          document={selectedDoc}
          onClose={() => {
            setVersionsDialogOpen(false)
            setSelectedDoc(null)
          }}
          onCreateVersion={(dto) => createVersionMutation.mutate({ id: selectedDoc.id, dto })}
          isLoading={createVersionMutation.isPending}
        />
      )}
    </Box>
  )
}

// Generate Document Dialog
interface GenerateDocumentDialogProps {
  open: boolean
  onClose: () => void
  templates: any[]
  patients: any[]
  onGenerate: (dto: any) => void
  isLoading: boolean
}

const GenerateDocumentDialog: React.FC<GenerateDocumentDialogProps> = ({
  open,
  onClose,
  templates,
  patients,
  onGenerate,
  isLoading,
}) => {
  const [template, setTemplate] = useState<any>(null)
  const [patient, setPatient] = useState<any>(null)
  const [courseId, setCourseId] = useState<string>('')
  const [customData, setCustomData] = useState<Record<string, string>>({})
  const [activeStep, setActiveStep] = useState(0)

  const handleGenerate = () => {
    if (template && patient) {
      onGenerate({
        templateId: template.id,
        patientId: patient.id,
        courseId: courseId || undefined,
        data: customData,
      })
      // НЕ сбрасываем здесь - сбросим после успешной генерации в onSuccess
    }
  }

  const handleNext = () => {
    if (activeStep === 0 && template) {
      setActiveStep(1)
    } else if (activeStep === 1 && patient) {
      setActiveStep(2)
    }
  }

  const handleBack = () => {
    setActiveStep(Math.max(0, activeStep - 1))
  }

  // Сброс формы при открытии/закрытии диалога
  useEffect(() => {
    if (open) {
      setActiveStep(0)
      setTemplate(null)
      setPatient(null)
      setCourseId('')
      setCustomData({})
    }
  }, [open])

  return (
    <Dialog open={open} onClose={onClose} maxWidth="md" fullWidth>
      <DialogTitle>
        <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
          <Typography variant="h6">Сгенерировать документ</Typography>
          <Chip 
            label={`Шаг ${activeStep + 1} из 3`} 
            color="primary" 
            size="small" 
          />
        </Box>
      </DialogTitle>
      <DialogContent>
        <Stack spacing={3} sx={{ mt: 1 }}>
          {activeStep === 0 && (
            <>
              <Typography variant="subtitle1" gutterBottom>
                1. Выберите шаблон документа
              </Typography>
              <Autocomplete
                options={templates}
                getOptionLabel={(option) => option.name}
                value={template}
                onChange={(_, value) => setTemplate(value)}
                renderInput={(params) => (
                  <TextField 
                    {...params} 
                    label="Выберите шаблон" 
                    required 
                    helperText={template?.description}
                  />
                )}
                renderOption={(props, option) => {
                  const { key, ...otherProps } = props;
                  return (
                    <Box component="li" key={key} {...otherProps}>
                      <Box sx={{ flex: 1 }}>
                        <Typography variant="body1">{option.name}</Typography>
                        <Typography variant="caption" color="text.secondary">
                          {option.category} • {option.description}
                        </Typography>
                      </Box>
                      <Chip label={option.templateType} size="small" variant="outlined" />
                    </Box>
                  );
                }}
              />
              {template && (
                <Alert severity="info">
                  <Typography variant="body2">
                    <strong>Категория:</strong> {template.category}
                  </Typography>
                  {template.description && (
                    <Typography variant="body2" sx={{ mt: 0.5 }}>
                      {template.description}
                    </Typography>
                  )}
                  {template.fields && template.fields.length > 0 && (
                    <Typography variant="body2" sx={{ mt: 0.5 }}>
                      <strong>Поля для заполнения:</strong> {template.fields.length}
                    </Typography>
                  )}
                </Alert>
              )}
            </>
          )}

          {activeStep === 1 && (
            <>
              <Typography variant="subtitle1" gutterBottom>
                2. Выберите пациента
              </Typography>
              <Autocomplete
                options={patients}
                getOptionLabel={(option) => `${option.lastName} ${option.firstName} ${option.middleName || ''}`.trim()}
                value={patient}
                onChange={(_, value) => setPatient(value)}
                renderInput={(params) => (
                  <TextField 
                    {...params} 
                    label="Выберите пациента" 
                    required 
                  />
                )}
                renderOption={(props, option) => {
                  const { key, ...otherProps } = props;
                  return (
                    <Box component="li" key={key} {...otherProps}>
                      <Box>
                        <Typography variant="body1">
                          {option.lastName} {option.firstName} {option.middleName || ''}
                        </Typography>
                        <Typography variant="caption" color="text.secondary">
                          {option.dateOfBirth && format(new Date(option.dateOfBirth), 'dd.MM.yyyy', { locale: ru })} • 
                          СНИЛС: {option.snils || 'не указан'}
                        </Typography>
                      </Box>
                    </Box>
                  );
                }}
              />
              <TextField
                label="ID курса реабилитации (необязательно)"
                value={courseId}
                onChange={(e) => setCourseId(e.target.value)}
                fullWidth
                helperText="Оставьте пустым, если курс не связан с документом"
              />
            </>
          )}

          {activeStep === 2 && template?.fields && template.fields.length > 0 && (
            <>
              <Typography variant="subtitle1" gutterBottom>
                3. Заполните дополнительные поля
              </Typography>
              <Alert severity="info" sx={{ mb: 2 }}>
                Заполните все необходимые поля для генерации документа
              </Alert>
              <Stack spacing={2}>
                {template.fields.map((field: any, idx: number) => (
                  <TextField
                    key={idx}
                    fullWidth
                    label={field.label || field.name}
                    value={customData[field.name] || ''}
                    onChange={(e) =>
                      setCustomData({ ...customData, [field.name]: e.target.value })
                    }
                    type={field.type === 'number' ? 'number' : field.type === 'date' ? 'date' : 'text'}
                    multiline={field.type === 'textarea'}
                    rows={field.type === 'textarea' ? 4 : 1}
                    required
                    helperText={field.description || `Поле: ${field.name}`}
                  />
                ))}
              </Stack>
            </>
          )}

          {activeStep === 2 && (!template?.fields || template.fields.length === 0) && (
            <>
              <Typography variant="subtitle1" gutterBottom>
                3. Подтверждение
              </Typography>
              <Alert severity="success">
                Все данные заполнены. Нажмите "Сгенерировать" для создания документа.
              </Alert>
              <Box sx={{ mt: 2, p: 2, bgcolor: 'grey.50', borderRadius: 1 }}>
                <Typography variant="body2" gutterBottom><strong>Шаблон:</strong> {template?.name}</Typography>
                <Typography variant="body2" gutterBottom><strong>Пациент:</strong> {patient ? `${patient.lastName} ${patient.firstName}` : 'не выбран'}</Typography>
                {courseId && <Typography variant="body2"><strong>Курс:</strong> {courseId}</Typography>}
              </Box>
            </>
          )}
        </Stack>
      </DialogContent>
      <DialogActions>
        <Button onClick={onClose}>Отмена</Button>
        {activeStep > 0 && (
          <Button onClick={handleBack}>Назад</Button>
        )}
        {activeStep < 2 ? (
          <Button
            variant="contained"
            onClick={handleNext}
            disabled={
              (activeStep === 0 && !template) ||
              (activeStep === 1 && !patient)
            }
          >
            Далее
          </Button>
        ) : (
          <Button
            variant="contained"
            onClick={handleGenerate}
            disabled={isLoading || !template || !patient}
          >
            {isLoading ? 'Генерация...' : 'Сгенерировать'}
          </Button>
        )}
      </DialogActions>
    </Dialog>
  )
}

// Preview Dialog
interface PreviewDialogProps {
  open: boolean
  document: GeneratedDocument
  onClose: () => void
  onPrint: () => void
}

const PreviewDialog: React.FC<PreviewDialogProps> = ({ open, document, onPrint, onClose }) => {
  const [previewHtml, setPreviewHtml] = useState<string>('')
  const [loading, setLoading] = useState(true)

  useEffect(() => {
    if (open && document) {
      setLoading(true)
      documentGenerationService.getPreview(document.id)
        .then(html => {
          setPreviewHtml(html)
          setLoading(false)
        })
        .catch(err => {
          console.error('Ошибка загрузки предпросмотра:', err)
          setLoading(false)
        })
    }
  }, [open, document])

  return (
    <Dialog open={open} onClose={onClose} maxWidth="lg" fullWidth>
      <DialogTitle>
        <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
          <Typography variant="h6">
            Предпросмотр - {document.documentNumber}
          </Typography>
          <Stack direction="row" spacing={1}>
            <Button
              variant="outlined"
              startIcon={<PrintIcon />}
              onClick={onPrint}
            >
              Печать
            </Button>
            <Button onClick={onClose}>Закрыть</Button>
          </Stack>
        </Box>
      </DialogTitle>
      <DialogContent>
        {loading ? (
          <Typography>Загрузка предпросмотра...</Typography>
        ) : (
          <Box
            dangerouslySetInnerHTML={{ __html: previewHtml }}
            sx={{
              border: '1px solid #e0e0e0',
              borderRadius: 1,
              minHeight: '500px',
            }}
          />
        )}
      </DialogContent>
    </Dialog>
  )
}

// Versions Dialog
interface VersionsDialogProps {
  open: boolean
  document: GeneratedDocument
  onClose: () => void
  onCreateVersion: (dto?: any) => void
  isLoading: boolean
}

const VersionsDialog: React.FC<VersionsDialogProps> = ({
  open,
  document,
  onClose,
  onCreateVersion,
  isLoading,
}) => {
  const { data: versions = [] } = useQuery({
    queryKey: ['document-versions', document?.id],
    queryFn: () => documentGenerationService.getVersions(document!.id),
    enabled: open && !!document,
  })

  return (
    <Dialog open={open} onClose={onClose} maxWidth="md" fullWidth>
      <DialogTitle>
        <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
          <Typography variant="h6">Версии документа</Typography>
          <Button
            variant="outlined"
            startIcon={<FileCopyIcon />}
            onClick={() => onCreateVersion()}
            disabled={isLoading}
          >
            Создать новую версию
          </Button>
        </Box>
      </DialogTitle>
      <DialogContent>
        <Stack spacing={2} sx={{ mt: 1 }}>
          {versions.length === 0 ? (
            <Alert severity="info">Версии не найдены</Alert>
          ) : (
            versions.map((version: any) => (
              <Card key={version.id} variant="outlined">
                <CardContent>
                  <Stack direction="row" spacing={2} alignItems="center">
                    <Box sx={{ flex: 1 }}>
                      <Typography variant="subtitle1" fontWeight="medium">
                        {version.documentNumber}
                      </Typography>
                      <Typography variant="caption" color="text.secondary">
                        Создан: {format(new Date(version.createdAt), 'dd.MM.yyyy HH:mm', { locale: ru })}
                        {version.updatedAt && version.updatedAt !== version.createdAt && (
                          <> | Обновлён: {format(new Date(version.updatedAt), 'dd.MM.yyyy HH:mm', { locale: ru })}</>
                        )}
                      </Typography>
                    </Box>
                    {version.isSigned && (
                      <Chip
                        icon={<VerifiedUserIcon />}
                        label="Подписан"
                        color="success"
                        size="small"
                      />
                    )}
                  </Stack>
                </CardContent>
              </Card>
            ))
          )}
        </Stack>
      </DialogContent>
      <DialogActions>
        <Button onClick={onClose}>Закрыть</Button>
      </DialogActions>
    </Dialog>
  )
}

export default DocumentGenerationPage
