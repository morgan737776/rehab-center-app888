import { useState } from 'react'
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
  Chip,
  IconButton,
  Dialog,
  DialogTitle,
  DialogContent,
  DialogActions,
  TextField,
  Grid,
  Paper,
  Tabs,
  Tab,
  Stack,
  Alert,
  MenuItem,
  Pagination,
  TextField as MuiTextField,
  InputAdornment,
  FormControlLabel,
  Switch,
  Tooltip,
  LinearProgress,
  CircularProgress,
} from '@mui/material'
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query'
import { dictionariesService, DictionaryItem, CreateDictionaryDto } from '@/services/dictionaries.service'
import { api } from '@/services/api'
import { LoadingSpinner } from '@/components/common/LoadingSpinner'
import AddIcon from '@mui/icons-material/Add'
import EditIcon from '@mui/icons-material/Edit'
import DeleteIcon from '@mui/icons-material/Delete'
import BookIcon from '@mui/icons-material/Book'
import MedicalServicesIcon from '@mui/icons-material/MedicalServices'
import LocalHospitalIcon from '@mui/icons-material/LocalHospital'
import SearchIcon from '@mui/icons-material/Search'
import UploadFileIcon from '@mui/icons-material/UploadFile'
import SaveIcon from '@mui/icons-material/Save'
import CancelIcon from '@mui/icons-material/Cancel'
import MedicationIcon from '@mui/icons-material/Medication'
import WarningIcon from '@mui/icons-material/Warning'
import InfoIcon from '@mui/icons-material/Info'
import Autocomplete from '@mui/material/Autocomplete'

const POPULAR_ICD10_CODES = [
  { code: 'G81.0', description: 'Вялый паралич верхней конечности' },
  { code: 'G81.1', description: 'Спастический паралич верхней конечности' },
  { code: 'G82.0', description: 'Вялый паралич нижней конечности' },
  { code: 'G82.1', description: 'Спастический паралич нижней конечности' },
  { code: 'I63.9', description: 'Инфаркт мозга неуточненный' },
  { code: 'I64', description: 'Инсульт, не уточненный как кровоизлияние или инфаркт' },
  { code: 'M25.5', description: 'Боль в суставе' },
  { code: 'M54.5', description: 'Боль в нижней части спины' },
  { code: 'S72.0', description: 'Перелом шейки бедра' },
  { code: 'S72.1', description: 'Перелом вертельной области' },
]

const POPULAR_ICF_CODES = [
  { code: 'b130', description: 'Энергия и влечения' },
  { code: 'b134', description: 'Функции сна' },
  { code: 'b152', description: 'Функции эмоций' },
  { code: 'd230', description: 'Выполнение повседневного распорядка' },
  { code: 'd450', description: 'Ходьба' },
  { code: 'd510', description: 'Мытье частей тела' },
  { code: 'd540', description: 'Одевание' },
  { code: 'd550', description: 'Еда' },
]

const POPULAR_PROGRAMS = [
  {
    name: 'Реабилитация после инсульта',
    description: 'Комплексная программа восстановления функций после перенесенного инсульта',
    type: 'Неврологическая',
  },
  {
    name: 'Реабилитация опорно-двигательного аппарата',
    description: 'Восстановление двигательных функций после травм и операций',
    type: 'Ортопедическая',
  },
  {
    name: 'Кардиореабилитация',
    description: 'Восстановление после заболеваний сердечно-сосудистой системы',
    type: 'Кардиологическая',
  },
  {
    name: 'Реабилитация после травм позвоночника',
    description: 'Специализированная программа для пациентов с повреждениями позвоночника',
    type: 'Неврологическая',
  },
]

export const DictionariesTab = () => {
  const queryClient = useQueryClient()
  const [activeDict, setActiveDict] = useState<'icd10' | 'icf' | 'programs' | 'drugs'>('icd10')
  const [selectedDrugForInteractions, setSelectedDrugForInteractions] = useState<string | null>(null)
  const [interactionsDialogOpen, setInteractionsDialogOpen] = useState(false)
  const [dialogOpen, setDialogOpen] = useState(false)
  const [editItem, setEditItem] = useState<DictionaryItem | null>(null)
  const [searchQuery, setSearchQuery] = useState('')
  const [page, setPage] = useState(1)
  const [formData, setFormData] = useState<CreateDictionaryDto>({
    code: '',
    name: '',
    description: '',
    type: '',
    isActive: true,
  })

  const { data: icd10Data, isLoading: isLoadingICD10 } = useQuery({
    queryKey: ['admin-dictionaries-icd10', searchQuery, page],
    queryFn: () => dictionariesService.getICD10Codes(searchQuery || undefined, page, 50),
  })

  const { data: icfData, isLoading: isLoadingICF } = useQuery({
    queryKey: ['admin-dictionaries-icf', searchQuery, page],
    queryFn: () => dictionariesService.getICFCodes(searchQuery || undefined, page, 50),
  })

  const { data: programsData, isLoading: isLoadingPrograms } = useQuery({
    queryKey: ['admin-dictionaries-programs', searchQuery, page],
    queryFn: async () => {
      // Try new dictionaries endpoint first
      try {
        return await dictionariesService.getPrograms(searchQuery || undefined, page, 50)
      } catch {
        // Fallback to old endpoint
        try {
          const response = await api.get('/rehabilitationcourses/programs')
          const items = response.data || []
          // Filter by search if needed
          const filtered = searchQuery
            ? items.filter((p: any) =>
                p.name?.toLowerCase().includes(searchQuery.toLowerCase()) ||
                p.description?.toLowerCase().includes(searchQuery.toLowerCase()) ||
                p.type?.toLowerCase().includes(searchQuery.toLowerCase())
              )
            : items
          return {
            items: filtered.slice((page - 1) * 50, page * 50),
            total: filtered.length,
            page,
            pageSize: 50,
          }
        } catch {
          return { items: [], total: 0, page, pageSize: 50 }
        }
      }
    },
  })

  const { data: drugsData, isLoading: isLoadingDrugs } = useQuery({
    queryKey: ['admin-dictionaries-drugs', searchQuery, page],
    queryFn: () => dictionariesService.getDrugs(searchQuery || undefined, page, 50),
    enabled: activeDict === 'drugs',
  })

  const { data: interactionsData, isLoading: isLoadingInteractions } = useQuery({
    queryKey: ['admin-dictionaries-drug-interactions', selectedDrugForInteractions, page],
    queryFn: () => dictionariesService.getDrugInteractions(selectedDrugForInteractions!, page, 50),
    enabled: !!selectedDrugForInteractions && interactionsDialogOpen,
  })

  const currentData = activeDict === 'icd10' ? icd10Data : activeDict === 'icf' ? icfData : activeDict === 'programs' ? programsData : drugsData
  const isLoading = activeDict === 'icd10' ? isLoadingICD10 : activeDict === 'icf' ? isLoadingICF : activeDict === 'programs' ? isLoadingPrograms : isLoadingDrugs

  const createMutation = useMutation({
    mutationFn: (dto: any) => {
      if (activeDict === 'icd10') return dictionariesService.createICD10Code(dto)
      if (activeDict === 'icf') return dictionariesService.createICFCode(dto)
      if (activeDict === 'programs') return dictionariesService.createProgram(dto)
      if (activeDict === 'drugs') return dictionariesService.createDrug(dto)
      return Promise.reject(new Error('Unknown dictionary type'))
    },
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: [`admin-dictionaries-${activeDict}`] })
      setDialogOpen(false)
      setFormData({ code: '', name: '', description: '', type: '', isActive: true })
      alert('Запись успешно создана')
    },
    onError: (error: any) => {
      alert(error.response?.data?.message || 'Ошибка создания записи')
    },
  })

  const updateMutation = useMutation({
    mutationFn: ({ id, dto }: { id: string; dto: any }) => {
      if (activeDict === 'icd10') return dictionariesService.updateICD10Code(id, dto)
      if (activeDict === 'icf') return dictionariesService.updateICFCode(id, dto)
      if (activeDict === 'programs') return dictionariesService.updateProgram(id, dto)
      if (activeDict === 'drugs') return dictionariesService.updateDrug(id, dto)
      return Promise.reject(new Error('Unknown dictionary type'))
    },
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: [`admin-dictionaries-${activeDict}`] })
      setDialogOpen(false)
      setEditItem(null)
      setFormData({ code: '', name: '', description: '', type: '', isActive: true })
      alert('Запись успешно обновлена')
    },
    onError: (error: any) => {
      alert(error.response?.data?.message || 'Ошибка обновления записи')
    },
  })

  const deleteMutation = useMutation({
    mutationFn: (id: string) => {
      if (activeDict === 'icd10') return dictionariesService.deleteICD10Code(id)
      if (activeDict === 'icf') return dictionariesService.deleteICFCode(id)
      if (activeDict === 'programs') return dictionariesService.deleteProgram(id)
      if (activeDict === 'drugs') return dictionariesService.deleteDrug(id)
      return Promise.reject(new Error('Unknown dictionary type'))
    },
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: [`admin-dictionaries-${activeDict}`] })
      alert('Запись успешно удалена')
    },
    onError: (error: any) => {
      alert(error.response?.data?.message || 'Ошибка удаления записи')
    },
  })

  const [importCsvDialogOpen, setImportCsvDialogOpen] = useState(false)
  const [csvFile, setCsvFile] = useState<File | null>(null)

  const bulkImportMutation = useMutation({
    mutationFn: (items: Array<{ code: string; description?: string; name?: string }>) =>
      dictionariesService.bulkImportICD10(items),
    onSuccess: (data) => {
      queryClient.invalidateQueries({ queryKey: ['admin-dictionaries-icd10'] })
      alert(`${data.message}\nИмпортировано: ${data.imported || 0}, Обновлено: ${data.updated || 0}, Пропущено: ${data.skipped || 0}`)
    },
    onError: (error: any) => {
      alert(error.response?.data?.message || 'Ошибка импорта')
    },
  })

  const importCsvMutation = useMutation({
    mutationFn: (file: File) => {
      if (activeDict === 'drugs') {
        return dictionariesService.importDrugsFromCSV(file)
      }
      if (activeDict === 'icf') {
        return dictionariesService.importICFFromCSV(file)
      }
      if (activeDict === 'programs') {
        return dictionariesService.importProgramsFromCSV(file)
      }
      return dictionariesService.importICD10FromCSV(file)
    },
    onSuccess: (data) => {
      queryClient.invalidateQueries({ queryKey: [`admin-dictionaries-${activeDict}`] })
      setImportCsvDialogOpen(false)
      setCsvFile(null)
      const errorsMsg = data.errors && data.errors.length > 0 
        ? `\n\nОшибки (первые 10):\n${data.errors.slice(0, 10).join('\n')}${data.totalErrors && data.totalErrors > 10 ? `\n... и еще ${data.totalErrors - 10} ошибок` : ''}`
        : ''
      alert(`${data.message}\nИмпортировано: ${data.imported || 0}, Обновлено: ${data.updated || 0}, Пропущено: ${data.skipped || 0}${errorsMsg}`)
    },
    onError: (error: any) => {
      alert(error.response?.data?.message || 'Ошибка импорта CSV')
    },
  })

  const handleImportCsv = () => {
    if (!csvFile) {
      alert('Выберите CSV файл')
      return
    }
    importCsvMutation.mutate(csvFile)
  }

  const handleAdd = () => {
    setEditItem(null)
    if (activeDict === 'drugs') {
      setFormData({
        name: '',
        internationalName: '',
        tradeName: '',
        manufacturer: '',
        activeIngredient: '',
        drugClass: '',
        atc: '',
        description: '',
        indications: '',
        contraindications: '',
        sideEffects: '',
        dosageForm: '',
        isPrescriptionRequired: false,
        isActive: true,
      } as any)
    } else {
      setFormData({
        code: '',
        name: '',
        description: '',
        type: activeDict === 'programs' ? 'Стандартная' : '',
        isActive: true,
      })
    }
    setDialogOpen(true)
  }

  const handleEdit = (item: any) => {
    setEditItem(item)
    if (activeDict === 'drugs') {
      setFormData({
        name: item.name || '',
        internationalName: item.internationalName || '',
        tradeName: item.tradeName || '',
        manufacturer: item.manufacturer || '',
        activeIngredient: item.activeIngredient || '',
        drugClass: item.drugClass || '',
        atc: item.atc || '',
        description: item.description || '',
        indications: item.indications || '',
        contraindications: item.contraindications || '',
        sideEffects: item.sideEffects || '',
        dosageForm: item.dosageForm || '',
        isPrescriptionRequired: item.isPrescriptionRequired || false,
        isActive: item.isActive ?? true,
      } as any)
    } else {
      setFormData({
        code: item.code || '',
        name: item.name,
        description: item.description || '',
        type: item.type || '',
        isActive: item.isActive,
      })
    }
    setDialogOpen(true)
  }

  const handleDelete = (item: DictionaryItem) => {
    if (confirm(`Удалить "${item.name}"?`)) {
      deleteMutation.mutate(item.id)
    }
  }

  const handleSave = () => {
    if (editItem) {
      updateMutation.mutate({ id: editItem.id, dto: formData })
    } else {
      createMutation.mutate(formData)
    }
  }

  const handleBulkImport = () => {
    let items: Array<{ code: string; description?: string; name?: string }> = []
    
    if (activeDict === 'icd10') {
      items = POPULAR_ICD10_CODES.map(item => ({
        code: item.code,
        description: item.description,
        name: item.description,
      }))
      bulkImportMutation.mutate(items)
    } else if (activeDict === 'icf') {
      items = POPULAR_ICF_CODES.map(item => ({
        code: item.code,
        description: item.description,
        name: item.description,
      }))
      // TODO: Implement ICF bulk import when endpoint is available
      alert('Массовый импорт МКФ будет реализован')
    } else if (activeDict === 'programs') {
      // Create programs one by one
      POPULAR_PROGRAMS.forEach(program => {
        createMutation.mutate({
          name: program.name,
          description: program.description,
          type: program.type,
          isActive: true,
        })
      })
    }
  }

  const getDictTitle = () => {
    switch (activeDict) {
      case 'icd10':
        return 'МКБ-10 (Международная классификация болезней)'
      case 'icf':
        return 'МКФ (Международная классификация функционирования)'
      case 'programs':
        return 'Программы реабилитации'
      case 'drugs':
        return 'Справочник лекарственных препаратов (ГРЛС)'
      default:
        return 'Справочник'
    }
  }

  const getDictIcon = () => {
    switch (activeDict) {
      case 'icd10':
        return <MedicalServicesIcon />
      case 'icf':
        return <LocalHospitalIcon />
      case 'programs':
        return <BookIcon />
      case 'drugs':
        return <MedicationIcon />
      default:
        return <BookIcon />
    }
  }

  return (
    <Box>
      <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', mb: 3, flexWrap: 'wrap', gap: 2 }}>
        <Box sx={{ display: 'flex', alignItems: 'center', gap: 1 }}>
          {getDictIcon()}
          <Typography variant="h6">Управление справочниками</Typography>
        </Box>
        <Stack direction="row" spacing={1}>
          {(activeDict === 'icd10' || activeDict === 'icf' || activeDict === 'programs' || activeDict === 'drugs') && (
            <Tooltip title="Импортировать из CSV файла">
              <Button variant="outlined" startIcon={<UploadFileIcon />} onClick={() => setImportCsvDialogOpen(true)} size="small">
                Импорт CSV
              </Button>
            </Tooltip>
          )}
          <Tooltip title="Импортировать популярные записи">
            <Button variant="outlined" startIcon={<UploadFileIcon />} onClick={handleBulkImport} size="small">
              Быстрая загрузка
            </Button>
          </Tooltip>
          <Button variant="contained" startIcon={<AddIcon />} onClick={handleAdd}>
            Добавить
          </Button>
        </Stack>
      </Box>

      <Paper sx={{ mb: 3 }}>
        <Tabs value={activeDict} onChange={(_, v) => {
          setActiveDict(v)
          setPage(1)
          setSearchQuery('')
        }}>
          <Tab label="МКБ-10" value="icd10" icon={<MedicalServicesIcon />} iconPosition="start" />
          <Tab label="МКФ" value="icf" icon={<LocalHospitalIcon />} iconPosition="start" />
          <Tab label="Программы реабилитации" value="programs" icon={<BookIcon />} iconPosition="start" />
          <Tab label="Лекарства" value="drugs" icon={<MedicationIcon />} iconPosition="start" />
        </Tabs>
      </Paper>

      {/* Search */}
      <Paper sx={{ p: 2, mb: 2 }}>
        <MuiTextField
          fullWidth
          size="small"
          placeholder="Поиск по коду или названию..."
          value={searchQuery}
          onChange={(e) => {
            setSearchQuery(e.target.value)
            setPage(1)
          }}
          InputProps={{
            startAdornment: (
              <InputAdornment position="start">
                <SearchIcon />
              </InputAdornment>
            ),
          }}
        />
      </Paper>

      <Paper>
        <Box sx={{ p: 2, borderBottom: 1, borderColor: 'divider', display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
          <Typography variant="subtitle1">{getDictTitle()}</Typography>
          {currentData && (
            <Typography variant="body2" color="text.secondary">
              Всего: {currentData.total} записей
            </Typography>
          )}
        </Box>

        {isLoading ? (
          <Box sx={{ p: 3 }}>
            <LoadingSpinner />
          </Box>
        ) : (
          <>
            <TableContainer>
              <Table>
                <TableHead>
                  <TableRow>
                    {activeDict !== 'drugs' && <TableCell width={120}>Код</TableCell>}
                    <TableCell>Название</TableCell>
                    {activeDict === 'drugs' && <TableCell>МНН</TableCell>}
                    {activeDict === 'drugs' && <TableCell>ATC</TableCell>}
                    {activeDict === 'drugs' && <TableCell>Форма выпуска</TableCell>}
                    {activeDict !== 'drugs' && <TableCell>Описание</TableCell>}
                    {activeDict === 'programs' && <TableCell>Тип</TableCell>}
                    {activeDict === 'programs' && <TableCell width={100}>Курсов</TableCell>}
                    <TableCell width={100}>Статус</TableCell>
                    {activeDict === 'drugs' && <TableCell width={100}>Рецепт</TableCell>}
                    <TableCell align="right" width={activeDict === 'drugs' ? 180 : 120}>Действия</TableCell>
                  </TableRow>
                </TableHead>
                <TableBody>
                  {!currentData || currentData.items.length === 0 ? (
                    <TableRow>
                      <TableCell colSpan={activeDict === 'programs' ? 7 : activeDict === 'drugs' ? 7 : 5} align="center">
                        <Typography variant="body2" color="text.secondary" sx={{ py: 3 }}>
                          Данные отсутствуют
                        </Typography>
                        <Button
                          variant="outlined"
                          startIcon={<UploadFileIcon />}
                          onClick={handleBulkImport}
                          sx={{ mt: 2 }}
                        >
                          Загрузить популярные записи
                        </Button>
                      </TableCell>
                    </TableRow>
                  ) : (
                    currentData.items.map((item: any) => (
                      <TableRow key={item.id} hover>
                        {activeDict !== 'drugs' && (
                          <TableCell>
                            <Typography variant="body2" fontFamily="monospace" fontWeight="medium">
                              {item.code || '-'}
                            </Typography>
                          </TableCell>
                        )}
                        <TableCell>
                          <Typography variant="body2" fontWeight="medium">
                            {item.name}
                          </Typography>
                          {activeDict === 'drugs' && item.tradeName && (
                            <Typography variant="caption" color="text.secondary" display="block">
                              {item.tradeName}
                            </Typography>
                          )}
                        </TableCell>
                        {activeDict === 'drugs' && (
                          <TableCell>
                            <Typography variant="body2" color="text.secondary">
                              {item.internationalName || '-'}
                            </Typography>
                          </TableCell>
                        )}
                        {activeDict === 'drugs' && (
                          <TableCell>
                            <Typography variant="body2" fontFamily="monospace" color="text.secondary">
                              {item.atc || '-'}
                            </Typography>
                          </TableCell>
                        )}
                        {activeDict === 'drugs' && (
                          <TableCell>
                            <Typography variant="body2" color="text.secondary">
                              {item.dosageForm || '-'}
                            </Typography>
                          </TableCell>
                        )}
                        {activeDict !== 'drugs' && (
                          <TableCell>
                            <Typography variant="body2" color="text.secondary" sx={{
                              overflow: 'hidden',
                              textOverflow: 'ellipsis',
                              display: '-webkit-box',
                              WebkitLineClamp: 2,
                              WebkitBoxOrient: 'vertical',
                              maxWidth: 400,
                            }}>
                              {item.description || '-'}
                            </Typography>
                          </TableCell>
                        )}
                        {activeDict === 'programs' && (
                          <TableCell>
                            <Chip label={item.type || 'Стандартная'} size="small" variant="outlined" />
                          </TableCell>
                        )}
                        {activeDict === 'programs' && (
                          <TableCell>
                            <Typography variant="body2">{item.coursesCount || 0}</Typography>
                          </TableCell>
                        )}
                        <TableCell>
                          <Chip
                            label={item.isActive ? 'Активен' : 'Неактивен'}
                            color={item.isActive ? 'success' : 'default'}
                            size="small"
                          />
                        </TableCell>
                        {activeDict === 'drugs' && (
                          <TableCell>
                            <Chip
                              label={item.isPrescriptionRequired ? 'Рецепт' : 'Без рецепта'}
                              color={item.isPrescriptionRequired ? 'warning' : 'default'}
                              size="small"
                              variant="outlined"
                            />
                          </TableCell>
                        )}
                        <TableCell align="right">
                          <Stack direction="row" spacing={0.5} justifyContent="flex-end">
                            {activeDict === 'drugs' && (
                              <Tooltip title="Взаимодействия">
                                <IconButton 
                                  size="small" 
                                  color="info"
                                  onClick={() => {
                                    setSelectedDrugForInteractions(item.id)
                                    setInteractionsDialogOpen(true)
                                  }}
                                >
                                  <WarningIcon fontSize="small" />
                                </IconButton>
                              </Tooltip>
                            )}
                            <Tooltip title="Редактировать">
                              <IconButton size="small" onClick={() => handleEdit(item)}>
                                <EditIcon fontSize="small" />
                              </IconButton>
                            </Tooltip>
                            <Tooltip title="Удалить">
                              <IconButton size="small" color="error" onClick={() => handleDelete(item)}>
                                <DeleteIcon fontSize="small" />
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

            {/* Pagination */}
            {currentData && currentData.total > currentData.pageSize && (
              <Box sx={{ display: 'flex', justifyContent: 'center', p: 2 }}>
                <Pagination
                  count={Math.ceil(currentData.total / currentData.pageSize)}
                  page={page}
                  onChange={(_, value) => setPage(value)}
                  color="primary"
                />
              </Box>
            )}
          </>
        )}
      </Paper>

      {/* Dialog */}
      <Dialog open={dialogOpen} onClose={() => {
        if (!createMutation.isPending && !updateMutation.isPending) {
          setDialogOpen(false)
          setEditItem(null)
          setFormData({ code: '', name: '', description: '', type: '', isActive: true })
        }
      }} maxWidth="md" fullWidth>
        <DialogTitle>{editItem ? 'Редактирование записи' : 'Добавление записи'}</DialogTitle>
        <DialogContent>
          {(createMutation.isPending || updateMutation.isPending) && (
            <LinearProgress sx={{ mb: 2 }} />
          )}
          <Grid container spacing={2} sx={{ mt: 1 }}>
            {(activeDict === 'icd10' || activeDict === 'icf') && (
              <Grid item xs={12} sm={6}>
                <TextField
                  fullWidth
                  required
                  label="Код"
                  value={formData.code}
                  onChange={(e) => setFormData({ ...formData, code: e.target.value.toUpperCase() })}
                  size="small"
                  disabled={!!editItem}
                  helperText={activeDict === 'icd10' ? 'Например: G81.0' : 'Например: b130'}
                />
              </Grid>
            )}
            {activeDict === 'drugs' && (
              <>
                <Grid item xs={12} sm={6}>
                  <TextField
                    fullWidth
                    required
                    label="Название препарата"
                    value={formData.name}
                    onChange={(e) => setFormData({ ...formData, name: e.target.value })}
                    size="small"
                  />
                </Grid>
                <Grid item xs={12} sm={6}>
                  <TextField
                    fullWidth
                    label="МНН (Международное непатентованное название)"
                    value={formData.internationalName || ''}
                    onChange={(e) => setFormData({ ...formData, internationalName: e.target.value })}
                    size="small"
                  />
                </Grid>
                <Grid item xs={12} sm={6}>
                  <TextField
                    fullWidth
                    label="Торговое название"
                    value={formData.tradeName || ''}
                    onChange={(e) => setFormData({ ...formData, tradeName: e.target.value })}
                    size="small"
                  />
                </Grid>
                <Grid item xs={12} sm={6}>
                  <TextField
                    fullWidth
                    label="Производитель"
                    value={formData.manufacturer || ''}
                    onChange={(e) => setFormData({ ...formData, manufacturer: e.target.value })}
                    size="small"
                  />
                </Grid>
                <Grid item xs={12} sm={6}>
                  <TextField
                    fullWidth
                    label="Действующее вещество"
                    value={formData.activeIngredient || ''}
                    onChange={(e) => setFormData({ ...formData, activeIngredient: e.target.value })}
                    size="small"
                  />
                </Grid>
                <Grid item xs={12} sm={6}>
                  <TextField
                    fullWidth
                    label="Фармакологическая группа"
                    value={formData.drugClass || ''}
                    onChange={(e) => setFormData({ ...formData, drugClass: e.target.value })}
                    size="small"
                  />
                </Grid>
                <Grid item xs={12} sm={6}>
                  <TextField
                    fullWidth
                    label="ATC код"
                    value={formData.atc || ''}
                    onChange={(e) => setFormData({ ...formData, atc: e.target.value.toUpperCase() })}
                    size="small"
                    helperText="Анатомо-терапевтически-химическая классификация"
                  />
                </Grid>
                <Grid item xs={12} sm={6}>
                  <TextField
                    fullWidth
                    label="Форма выпуска"
                    value={formData.dosageForm || ''}
                    onChange={(e) => setFormData({ ...formData, dosageForm: e.target.value })}
                    size="small"
                    helperText="Например: таблетки, капсулы, инъекции"
                  />
                </Grid>
              </>
            )}
            {activeDict !== 'drugs' && (
              <Grid item xs={12} sm={activeDict === 'programs' ? 12 : 6}>
                <TextField
                  fullWidth
                  required
                  label="Название"
                  value={formData.name}
                  onChange={(e) => setFormData({ ...formData, name: e.target.value })}
                  size="small"
                />
              </Grid>
            )}
            {activeDict === 'programs' && (
              <Grid item xs={12} sm={6}>
                <TextField
                  fullWidth
                  select
                  label="Тип программы"
                  value={formData.type}
                  onChange={(e) => setFormData({ ...formData, type: e.target.value })}
                  size="small"
                >
                  <MenuItem value="Стандартная">Стандартная</MenuItem>
                  <MenuItem value="Неврологическая">Неврологическая</MenuItem>
                  <MenuItem value="Ортопедическая">Ортопедическая</MenuItem>
                  <MenuItem value="Кардиологическая">Кардиологическая</MenuItem>
                  <MenuItem value="Педиатрическая">Педиатрическая</MenuItem>
                  <MenuItem value="Гериатрическая">Гериатрическая</MenuItem>
                  <MenuItem value="Спортивная">Спортивная</MenuItem>
                </TextField>
              </Grid>
            )}
            {activeDict === 'drugs' && (
              <>
                <Grid item xs={12}>
                  <TextField
                    fullWidth
                    label="Описание"
                    multiline
                    rows={3}
                    value={formData.description || ''}
                    onChange={(e) => setFormData({ ...formData, description: e.target.value })}
                    size="small"
                  />
                </Grid>
                <Grid item xs={12} sm={6}>
                  <TextField
                    fullWidth
                    label="Показания к применению"
                    multiline
                    rows={3}
                    value={formData.indications || ''}
                    onChange={(e) => setFormData({ ...formData, indications: e.target.value })}
                    size="small"
                  />
                </Grid>
                <Grid item xs={12} sm={6}>
                  <TextField
                    fullWidth
                    label="Противопоказания"
                    multiline
                    rows={3}
                    value={formData.contraindications || ''}
                    onChange={(e) => setFormData({ ...formData, contraindications: e.target.value })}
                    size="small"
                  />
                </Grid>
                <Grid item xs={12}>
                  <TextField
                    fullWidth
                    label="Побочные эффекты"
                    multiline
                    rows={3}
                    value={formData.sideEffects || ''}
                    onChange={(e) => setFormData({ ...formData, sideEffects: e.target.value })}
                    size="small"
                  />
                </Grid>
                <Grid item xs={12}>
                  <FormControlLabel
                    control={
                      <Switch
                        checked={formData.isPrescriptionRequired ?? false}
                        onChange={(e) => setFormData({ ...formData, isPrescriptionRequired: e.target.checked })}
                      />
                    }
                    label="Требуется рецепт"
                  />
                </Grid>
              </>
            )}
            {activeDict !== 'drugs' && (
              <Grid item xs={12}>
                <TextField
                  fullWidth
                  label="Описание"
                  multiline
                  rows={4}
                  value={formData.description}
                  onChange={(e) => setFormData({ ...formData, description: e.target.value })}
                  size="small"
                />
              </Grid>
            )}
            <Grid item xs={12}>
              <FormControlLabel
                control={
                  <Switch
                    checked={formData.isActive ?? true}
                    onChange={(e) => setFormData({ ...formData, isActive: e.target.checked })}
                  />
                }
                label="Активен"
              />
            </Grid>
          </Grid>
        </DialogContent>
        <DialogActions>
          <Button
            onClick={() => {
              setDialogOpen(false)
              setEditItem(null)
              setFormData({ code: '', name: '', description: '', type: '', isActive: true })
            }}
            startIcon={<CancelIcon />}
            disabled={createMutation.isPending || updateMutation.isPending}
          >
            Отмена
          </Button>
          <Button
            variant="contained"
            onClick={handleSave}
            startIcon={<SaveIcon />}
            disabled={createMutation.isPending || updateMutation.isPending || !formData.name || ((activeDict === 'icd10' || activeDict === 'icf') && !formData.code)}
          >
            {editItem ? 'Сохранить' : 'Создать'}
          </Button>
        </DialogActions>
      </Dialog>

      {/* Drug Interactions Dialog */}
      <Dialog 
        open={interactionsDialogOpen} 
        onClose={() => setInteractionsDialogOpen(false)} 
        maxWidth="lg" 
        fullWidth
      >
        <DialogTitle>
          Взаимодействия лекарств
          {selectedDrugForInteractions && drugsData?.items.find((d: any) => d.id === selectedDrugForInteractions) && (
            <Typography variant="body2" color="text.secondary" sx={{ mt: 1 }}>
              {drugsData.items.find((d: any) => d.id === selectedDrugForInteractions)?.name}
            </Typography>
          )}
        </DialogTitle>
        <DialogContent>
          {isLoadingInteractions ? (
            <LoadingSpinner />
          ) : interactionsData && interactionsData.items.length > 0 ? (
            <TableContainer>
              <Table size="small">
                <TableHead>
                  <TableRow>
                    <TableCell>Лекарство 1</TableCell>
                    <TableCell>Лекарство 2</TableCell>
                    <TableCell>Уровень опасности</TableCell>
                    <TableCell>Описание</TableCell>
                    <TableCell>Рекомендации</TableCell>
                    <TableCell align="right">Действия</TableCell>
                  </TableRow>
                </TableHead>
                <TableBody>
                  {interactionsData.items.map((interaction: any) => (
                    <TableRow key={interaction.id}>
                      <TableCell>{interaction.drug1Name}</TableCell>
                      <TableCell>{interaction.drug2Name}</TableCell>
                      <TableCell>
                        <Chip
                          label={interaction.severityLevel}
                          color={
                            interaction.severityLevel === 'Critical' ? 'error' :
                            interaction.severityLevel === 'Major' ? 'warning' :
                            interaction.severityLevel === 'Moderate' ? 'info' : 'default'
                          }
                          size="small"
                        />
                      </TableCell>
                      <TableCell>
                        <Typography variant="body2" sx={{ maxWidth: 300 }}>
                          {interaction.description}
                        </Typography>
                      </TableCell>
                      <TableCell>
                        <Typography variant="body2" color="text.secondary" sx={{ maxWidth: 300 }}>
                          {interaction.recommendations || '-'}
                        </Typography>
                      </TableCell>
                      <TableCell align="right">
                        <IconButton
                          size="small"
                          color="error"
                          onClick={() => {
                            if (confirm('Удалить взаимодействие?')) {
                              dictionariesService.deleteDrugInteraction(interaction.id).then(() => {
                                queryClient.invalidateQueries({ queryKey: ['admin-dictionaries-drug-interactions'] })
                              })
                            }
                          }}
                        >
                          <DeleteIcon fontSize="small" />
                        </IconButton>
                      </TableCell>
                    </TableRow>
                  ))}
                </TableBody>
              </Table>
            </TableContainer>
          ) : (
            <Alert severity="info">Взаимодействия не найдены</Alert>
          )}
        </DialogContent>
        <DialogActions>
          <Button onClick={() => setInteractionsDialogOpen(false)}>Закрыть</Button>
        </DialogActions>
      </Dialog>

      {/* CSV Import Dialog */}
      <Dialog open={importCsvDialogOpen} onClose={() => !importCsvMutation.isPending && setImportCsvDialogOpen(false)} maxWidth="sm" fullWidth>
        <DialogTitle>
          {activeDict === 'drugs' 
            ? 'Импорт лекарств из CSV файла' 
            : activeDict === 'icf'
            ? 'Импорт МКФ из CSV файла'
            : activeDict === 'programs'
            ? 'Импорт программ реабилитации из CSV файла'
            : 'Импорт МКБ-10 из CSV файла'}
        </DialogTitle>
        <DialogContent>
          <Stack spacing={2} sx={{ mt: 1 }}>
            <Alert severity="info">
              {activeDict === 'drugs' ? (
                <>
                  Формат CSV: Название;МНН;Торговое название;Производитель;Действующее вещество;Фармакологическая группа;ATC;Форма выпуска
                  <br />
                  Первая строка (заголовок) будет автоматически пропущена.
                </>
              ) : activeDict === 'icf' ? (
                <>
                  Формат CSV: Code,Name,Category,Section,Chapter,Subsection,Part
                  <br />
                  Пример: b110,Функции сознания,b,Функции организма,1. Умственные функции,Глобальные умственные функции,1
                  <br />
                  Первая строка (заголовок) будет автоматически пропущена. Поддерживаются разделители: запятая (,) или точка с запятой (;).
                </>
              ) : activeDict === 'programs' ? (
                <>
                  Формат CSV: Название,Описание,Тип,Активен
                  <br />
                  Пример: Реабилитация после инсульта,Комплексная программа восстановления,Неврологическая,true
                  <br />
                  Первая строка (заголовок) будет автоматически пропущена. Поддерживаются разделители: запятая (,) или точка с запятой (;).
                </>
              ) : (
                <>
                  Формат CSV: Код диагноза;Название диагноза;Код родителя
                  <br />
                  Первые 4 строки (заголовки) будут автоматически пропущены.
                </>
              )}
            </Alert>
            <TextField
              fullWidth
              type="file"
              accept=".csv"
              inputProps={{
                onChange: (e: React.ChangeEvent<HTMLInputElement>) => {
                  const file = e.target.files?.[0]
                  if (file) {
                    if (!file.name.endsWith('.csv')) {
                      alert('Файл должен быть формата CSV')
                      return
                    }
                    setCsvFile(file)
                  }
                },
              }}
              InputLabelProps={{ shrink: true }}
            />
            {csvFile && (
              <Typography variant="body2" color="text.secondary">
                Выбран файл: {csvFile.name} ({(csvFile.size / 1024).toFixed(2)} KB)
              </Typography>
            )}
            {importCsvMutation.isPending && (
              <Box sx={{ display: 'flex', alignItems: 'center', gap: 2 }}>
                <CircularProgress size={20} />
                <Typography variant="body2">Импорт выполняется, пожалуйста подождите...</Typography>
              </Box>
            )}
          </Stack>
        </DialogContent>
        <DialogActions>
          <Button onClick={() => {
            if (!importCsvMutation.isPending) {
              setImportCsvDialogOpen(false)
              setCsvFile(null)
            }
          }} disabled={importCsvMutation.isPending}>
            Отмена
          </Button>
          <Button
            variant="contained"
            onClick={handleImportCsv}
            disabled={!csvFile || importCsvMutation.isPending}
            startIcon={importCsvMutation.isPending ? <CircularProgress size={16} /> : <UploadFileIcon />}
          >
            Импортировать
          </Button>
        </DialogActions>
      </Dialog>
    </Box>
  )
}
