import { useState, useMemo, useCallback } from 'react'
import { useNavigate } from 'react-router-dom'
import {
  Box,
  Typography,
  Table,
  TableBody,
  TableCell,
  TableContainer,
  TableHead,
  TableRow,
  TableSortLabel,
  Paper,
  Button,
  IconButton,
  TextField,
  InputAdornment,
  Chip,
  Checkbox,
  Tooltip,
  Menu,
  MenuItem,
  Card,
  CardContent,
  Grid,
  Avatar,
  Dialog,
  DialogTitle,
  DialogContent,
  DialogActions,
  List,
  ListItem,
  ListItemAvatar,
  ListItemText,
  Divider,
  Stack,
  FormControl,
  InputLabel,
  Select,
  Autocomplete,
  Tabs,
  Tab,
  Pagination,
  Alert,
  Badge,
  Skeleton,
} from '@mui/material'
import { useQuery, useQueryClient } from '@tanstack/react-query'
import { useOptimisticMutation, createOptimisticListUpdate } from '@/hooks/useOptimisticMutation'
import { VirtualizedTable } from '@/components/common/VirtualizedTable'
import { usePrefetchOnHover } from '@/hooks/usePrefetchOnHover'
import { patientsService, PatientDto } from '@/services/patients.service'
import { LoadingSpinner } from '@/components/common/LoadingSpinner'
import { TableSkeleton } from '@/components/common/TableSkeleton'
import { EmptyState } from '@/components/common/EmptyState'
import { PatientForm } from '@/components/forms/PatientForm'
import { PatientQuickView } from '@/components/patients/PatientQuickView'
import { PatientFilters } from '@/components/patients/PatientFilters'
import { PatientStats } from '@/components/patients/PatientStats'
import { BulkActionsMenu } from '@/components/patients/BulkActionsMenu'
import AddIcon from '@mui/icons-material/Add'
import VisibilityIcon from '@mui/icons-material/Visibility'
import EditIcon from '@mui/icons-material/Edit'
import SearchIcon from '@mui/icons-material/Search'
import FilterListIcon from '@mui/icons-material/FilterList'
import ViewListIcon from '@mui/icons-material/ViewList'
import ViewModuleIcon from '@mui/icons-material/ViewModule'
import ViewCompactIcon from '@mui/icons-material/ViewCompact'
import DownloadIcon from '@mui/icons-material/Download'
import UploadIcon from '@mui/icons-material/Upload'
import RefreshIcon from '@mui/icons-material/Refresh'
import MoreVertIcon from '@mui/icons-material/MoreVert'
import PersonAddIcon from '@mui/icons-material/PersonAdd'
import AssignmentIcon from '@mui/icons-material/Assignment'
import EventIcon from '@mui/icons-material/Event'
import MedicalServicesIcon from '@mui/icons-material/MedicalServices'
import DeleteIcon from '@mui/icons-material/Delete'
import { format, parseISO, differenceInYears } from 'date-fns'
import { ru } from 'date-fns/locale'

type ViewMode = 'table' | 'cards' | 'compact'
type SortField = 'fullName' | 'dateOfBirth' | 'createdAt' | 'diagnosesCount' | 'activeCoursesCount'
type SortOrder = 'asc' | 'desc'

interface PatientFilters {
  searchQuery: string
  gender?: number
  ageRange?: { min: number; max: number }
  hasActiveCourses: boolean
  hasDiagnoses: boolean
  createdDateRange?: { start: Date | null; end: Date | null }
}

const PatientsPage = () => {
  const navigate = useNavigate()
  const queryClient = useQueryClient()
  
  // State
  const [formOpen, setFormOpen] = useState(false)
  const [editingPatientId, setEditingPatientId] = useState<string | undefined>()
  const [quickViewPatient, setQuickViewPatient] = useState<PatientDto | null>(null)
  const [selectedPatients, setSelectedPatients] = useState<Set<string>>(new Set())
  const [viewMode, setViewMode] = useState<ViewMode>('table')
  const [sortField, setSortField] = useState<SortField>('fullName')
  const [sortOrder, setSortOrder] = useState<SortOrder>('asc')
  const [page, setPage] = useState(1)
  const [pageSize] = useState(25)
  const [filters, setFilters] = useState<PatientFilters>({
    searchQuery: '',
    hasActiveCourses: false,
    hasDiagnoses: false,
  })
  const [filtersOpen, setFiltersOpen] = useState(false)
  const [bulkMenuAnchor, setBulkMenuAnchor] = useState<null | HTMLElement>(null)
  const [actionMenuAnchor, setActionMenuAnchor] = useState<null | HTMLElement>(null)
  const [actionMenuPatient, setActionMenuPatient] = useState<PatientDto | null>(null)

  // Load patients
  const { data: patients = [], isLoading, error, refetch } = useQuery({
    queryKey: ['patients'],
    queryFn: () => patientsService.getAll(),
    staleTime: 30000,
  })

  // Filter and sort patients
  const filteredAndSortedPatients = useMemo(() => {
    let filtered = [...patients]

    // Text search
    if (filters.searchQuery.trim()) {
      const query = filters.searchQuery.toLowerCase()
      filtered = filtered.filter(
        (p) =>
          p.fullName.toLowerCase().includes(query) ||
          p.phone?.toLowerCase().includes(query) ||
          p.email?.toLowerCase().includes(query) ||
          p.snils?.toLowerCase().includes(query) ||
          p.medicalPolicy?.toLowerCase().includes(query) ||
          p.address?.toLowerCase().includes(query)
      )
    }

    // Gender filter
    if (filters.gender !== undefined) {
      filtered = filtered.filter((p) => p.gender === filters.gender)
    }

    // Age range filter
    if (filters.ageRange) {
      const today = new Date()
      filtered = filtered.filter((p) => {
        const age = differenceInYears(today, parseISO(p.dateOfBirth))
        return age >= (filters.ageRange!.min || 0) && age <= (filters.ageRange!.max || 120)
      })
    }

    // Active courses filter
    if (filters.hasActiveCourses) {
      filtered = filtered.filter((p) => p.activeCoursesCount > 0)
    }

    // Diagnoses filter
    if (filters.hasDiagnoses) {
      filtered = filtered.filter((p) => p.diagnosesCount > 0)
    }

    // Date range filter
    if (filters.createdDateRange?.start || filters.createdDateRange?.end) {
      filtered = filtered.filter((p) => {
        const createdDate = parseISO(p.createdAt)
        if (filters.createdDateRange?.start && createdDate < filters.createdDateRange.start) return false
        if (filters.createdDateRange?.end && createdDate > filters.createdDateRange.end) return false
        return true
      })
    }

    // Sort
    filtered.sort((a, b) => {
      let aVal: any
      let bVal: any

      switch (sortField) {
        case 'fullName':
          aVal = a.fullName
          bVal = b.fullName
          break
        case 'dateOfBirth':
          aVal = parseISO(a.dateOfBirth)
          bVal = parseISO(b.dateOfBirth)
          break
        case 'createdAt':
          aVal = parseISO(a.createdAt)
          bVal = parseISO(b.createdAt)
          break
        case 'diagnosesCount':
          aVal = a.diagnosesCount
          bVal = b.diagnosesCount
          break
        case 'activeCoursesCount':
          aVal = a.activeCoursesCount
          bVal = b.activeCoursesCount
          break
        default:
          return 0
      }

      if (aVal < bVal) return sortOrder === 'asc' ? -1 : 1
      if (aVal > bVal) return sortOrder === 'asc' ? 1 : -1
      return 0
    })

    return filtered
  }, [patients, filters, sortField, sortOrder])

  // Pagination
  const totalPages = Math.ceil(filteredAndSortedPatients.length / pageSize)
  const paginatedPatients = useMemo(() => {
    const start = (page - 1) * pageSize
    const end = start + pageSize
    return filteredAndSortedPatients.slice(start, end)
  }, [filteredAndSortedPatients, page, pageSize])

  // Statistics
  const stats = useMemo(() => {
    const total = patients.length
    const withActiveCourses = patients.filter((p) => p.activeCoursesCount > 0).length
    const withDiagnoses = patients.filter((p) => p.diagnosesCount > 0).length
    const newThisMonth = patients.filter((p) => {
      const created = parseISO(p.createdAt)
      const now = new Date()
      return created.getMonth() === now.getMonth() && created.getFullYear() === now.getFullYear()
    }).length

    return {
      total,
      withActiveCourses,
      withDiagnoses,
      newThisMonth,
    }
  }, [patients])

  // Handlers
  const handleCreate = () => {
    setEditingPatientId(undefined)
    setFormOpen(true)
  }

  const handleEdit = (id: string) => {
    setEditingPatientId(id)
    setFormOpen(true)
  }

  const handleView = (id: string) => {
    navigate(`/patients/${id}`)
  }

  const handleQuickView = (patient: PatientDto) => {
    setQuickViewPatient(patient)
  }

  const handleSelectAll = (checked: boolean) => {
    if (checked) {
      setSelectedPatients(new Set(paginatedPatients.map((p) => p.id)))
    } else {
      setSelectedPatients(new Set())
    }
  }

  const handleSelectPatient = (id: string, checked: boolean) => {
    const newSelected = new Set(selectedPatients)
    if (checked) {
      newSelected.add(id)
    } else {
      newSelected.delete(id)
    }
    setSelectedPatients(newSelected)
  }

  const handleSort = (field: SortField) => {
    if (sortField === field) {
      setSortOrder(sortOrder === 'asc' ? 'desc' : 'asc')
    } else {
      setSortField(field)
      setSortOrder('asc')
    }
  }

  const handleFormSuccess = () => {
    queryClient.invalidateQueries({ queryKey: ['patients'] })
    setFormOpen(false)
    setEditingPatientId(undefined)
  }

  const handleExport = () => {
    const data = filteredAndSortedPatients.map((p) => ({
      ФИО: p.fullName,
      'Дата рождения': format(parseISO(p.dateOfBirth), 'dd.MM.yyyy', { locale: ru }),
      Возраст: p.age,
      Телефон: p.phone || '-',
      Email: p.email || '-',
      Адрес: p.address || '-',
      СНИЛС: p.snils || '-',
      Полис: p.medicalPolicy || '-',
      Диагнозы: p.diagnosesCount,
      'Активные курсы': p.activeCoursesCount,
    }))

    const csv = [
      Object.keys(data[0]).join(','),
      ...data.map((row) => Object.values(row).join(',')),
    ].join('\n')

    const blob = new Blob(['\ufeff' + csv], { type: 'text/csv;charset=utf-8;' })
    const link = document.createElement('a')
    link.href = URL.createObjectURL(blob)
    link.download = `patients_${format(new Date(), 'yyyy-MM-dd')}.csv`
    link.click()
  }

  const handleOpenActionMenu = (event: React.MouseEvent<HTMLElement>, patient: PatientDto) => {
    setActionMenuAnchor(event.currentTarget)
    setActionMenuPatient(patient)
  }

  const handleCloseActionMenu = () => {
    setActionMenuAnchor(null)
    setActionMenuPatient(null)
  }

  const handleCreateCourse = (patientId: string) => {
    navigate(`/patients/${patientId}?tab=courses&action=create`)
    handleCloseActionMenu()
  }

  const handleCreateAppointment = (patientId: string) => {
    navigate(`/schedule?patientId=${patientId}&action=create`)
    handleCloseActionMenu()
  }

  // Prefetch при наведении
  const { prefetchPatient } = usePrefetchOnHover()

  // Optimistic mutation для удаления пациента
  const listUpdate = createOptimisticListUpdate<PatientDto>(['patients'], queryClient)
  
  const deletePatientMutation = useOptimisticMutation({
    mutationFn: async (patientId: string) => {
      await patientsService.delete(patientId)
    },
    invalidateQueries: ['patients', 'dashboard', 'reports'],
    onOptimisticUpdate: (patientId: string) => {
      // Мгновенно удаляем из списка
      return listUpdate.removeItem(patientId, (item) => item.id)
    },
    successMessage: 'Пациент успешно удален',
    errorMessage: (error: any) => {
      return error.response?.data?.message || error.message || 'Ошибка при удалении пациента'
    },
    onSuccess: () => {
      handleCloseActionMenu()
    },
  })

  const handleDelete = () => {
    if (!actionMenuPatient) return
    
    if (window.confirm(`Вы уверены, что хотите удалить пациента "${actionMenuPatient.fullName}"? Это действие нельзя отменить.`)) {
      deletePatientMutation.mutate(actionMenuPatient.id)
    }
  }

  const hasActiveFilters =
    filters.searchQuery.trim() !== '' ||
    filters.gender !== undefined ||
    filters.ageRange !== undefined ||
    filters.hasActiveCourses ||
    filters.hasDiagnoses ||
    filters.createdDateRange?.start ||
    filters.createdDateRange?.end

  if (isLoading) {
    return (
      <Box>
        <Box sx={{ mb: 3 }}>
          <Skeleton variant="rectangular" width={200} height={40} sx={{ borderRadius: 2, mb: 2 }} />
          <TableSkeleton rows={10} columns={8} />
        </Box>
      </Box>
    )
  }

  if (error) {
    return (
      <Alert severity="error">
        Ошибка загрузки данных: {error instanceof Error ? error.message : 'Неизвестная ошибка'}
      </Alert>
    )
  }

  return (
    <Box>
      {/* Header */}
      <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', mb: 3, flexWrap: 'wrap', gap: 2 }}>
        <Typography variant="h4">Пациенты</Typography>
        <Box sx={{ display: 'flex', gap: 1, flexWrap: 'wrap' }}>
          <Button variant="outlined" startIcon={<UploadIcon />} size="small">
            Импорт
          </Button>
          <Button variant="outlined" startIcon={<DownloadIcon />} onClick={handleExport} size="small">
            Экспорт
          </Button>
          <Button variant="outlined" startIcon={<RefreshIcon />} onClick={() => refetch()} size="small">
            Обновить
          </Button>
          <Button variant="contained" startIcon={<AddIcon />} onClick={handleCreate}>
            Добавить пациента
          </Button>
        </Box>
      </Box>

      {/* Statistics */}
      <PatientStats stats={stats} />

      {/* Toolbar */}
      <Paper sx={{ p: 2, mb: 3 }}>
        <Stack direction="row" spacing={2} alignItems="center" flexWrap="wrap">
          {/* Search */}
          <TextField
            size="small"
            placeholder="Поиск по ФИО, телефону, email, СНИЛС, полису, адресу..."
            value={filters.searchQuery}
            onChange={(e) => setFilters((prev) => ({ ...prev, searchQuery: e.target.value }))}
            InputProps={{
              startAdornment: (
                <InputAdornment position="start">
                  <SearchIcon />
                </InputAdornment>
              ),
            }}
            sx={{ minWidth: 300, flexGrow: 1 }}
          />

          {/* View mode */}
          <Box sx={{ display: 'flex', gap: 0.5, border: 1, borderColor: 'divider', borderRadius: 1 }}>
            <Tooltip title="Таблица">
              <IconButton
                size="small"
                color={viewMode === 'table' ? 'primary' : 'default'}
                onClick={() => setViewMode('table')}
              >
                <ViewListIcon />
              </IconButton>
            </Tooltip>
            <Tooltip title="Карточки">
              <IconButton
                size="small"
                color={viewMode === 'cards' ? 'primary' : 'default'}
                onClick={() => setViewMode('cards')}
              >
                <ViewModuleIcon />
              </IconButton>
            </Tooltip>
            <Tooltip title="Компактный">
              <IconButton
                size="small"
                color={viewMode === 'compact' ? 'primary' : 'default'}
                onClick={() => setViewMode('compact')}
              >
                <ViewCompactIcon />
              </IconButton>
            </Tooltip>
          </Box>

          {/* Filters */}
          <Button
            variant={hasActiveFilters ? 'contained' : 'outlined'}
            startIcon={<FilterListIcon />}
            onClick={() => setFiltersOpen(!filtersOpen)}
            size="small"
          >
            Фильтры
          </Button>

          {/* Bulk actions */}
          {selectedPatients.size > 0 && (
            <>
              <Button
                variant="outlined"
                onClick={(e) => setBulkMenuAnchor(e.currentTarget)}
                size="small"
              >
                Действия ({selectedPatients.size})
              </Button>
              <BulkActionsMenu
                anchorEl={bulkMenuAnchor}
                open={Boolean(bulkMenuAnchor)}
                onClose={() => setBulkMenuAnchor(null)}
                selectedCount={selectedPatients.size}
              />
            </>
          )}
        </Stack>

        {/* Filters panel */}
        {filtersOpen && (
          <Box sx={{ mt: 2, pt: 2, borderTop: 1, borderColor: 'divider' }}>
            <PatientFilters filters={filters} onFiltersChange={setFilters} />
          </Box>
        )}
      </Paper>

      {/* Results count */}
      <Box sx={{ mb: 2, display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
        <Typography variant="body2" color="text.secondary">
          Найдено: {filteredAndSortedPatients.length} из {patients.length}
        </Typography>
      </Box>

      {/* Table view */}
      {viewMode === 'table' && (
        filteredAndSortedPatients.length > 100 ? (
          // Виртуализированная таблица для больших списков
          <VirtualizedTable
            data={filteredAndSortedPatients}
            columns={[
              {
                key: 'checkbox',
                label: '',
                width: 48,
                render: (patient) => (
                  <Checkbox
                    checked={selectedPatients.has(patient.id)}
                    onChange={(e) => {
                      e.stopPropagation()
                      handleSelectPatient(patient.id, e.target.checked)
                    }}
                  />
                ),
              },
              {
                key: 'name',
                label: 'ФИО',
                render: (patient) => (
                  <Box 
                    sx={{ display: 'flex', alignItems: 'center', gap: 1 }}
                    onMouseEnter={() => prefetchPatient(patient.id)}
                  >
                    <Avatar sx={{ width: 32, height: 32, bgcolor: 'primary.main' }}>
                      {patient.firstName[0]}{patient.lastName[0]}
                    </Avatar>
                    <Typography variant="body2" fontWeight="medium">
                      {patient.fullName}
                    </Typography>
                  </Box>
                ),
              },
              {
                key: 'birthDate',
                label: 'Дата рождения',
                render: (patient) => format(parseISO(patient.dateOfBirth), 'dd.MM.yyyy', { locale: ru }),
              },
              {
                key: 'age',
                label: 'Возраст',
                render: (patient) => `${patient.age} лет`,
              },
              {
                key: 'phone',
                label: 'Телефон',
                render: (patient) => patient.phone || '-',
              },
              {
                key: 'email',
                label: 'Email',
                render: (patient) => patient.email || '-',
              },
              {
                key: 'diagnoses',
                label: 'Диагнозы',
                render: (patient) => (
                  <Chip
                    label={patient.diagnosesCount}
                    size="small"
                    color={patient.diagnosesCount > 0 ? 'primary' : 'default'}
                  />
                ),
              },
              {
                key: 'courses',
                label: 'Активные курсы',
                render: (patient) =>
                  patient.activeCoursesCount > 0 ? (
                    <Chip label={patient.activeCoursesCount} size="small" color="success" />
                  ) : (
                    '-'
                  ),
              },
              {
                key: 'actions',
                label: 'Действия',
                width: 120,
                render: (patient) => (
                  <Box sx={{ display: 'flex', gap: 0.5 }}>
                    <Tooltip title="Быстрый просмотр">
                      <IconButton
                        size="small"
                        onClick={(e) => {
                          e.stopPropagation()
                          handleQuickView(patient)
                        }}
                      >
                        <VisibilityIcon fontSize="small" />
                      </IconButton>
                    </Tooltip>
                    <Tooltip title="Открыть ЭМК">
                      <IconButton
                        size="small"
                        onClick={(e) => {
                          e.stopPropagation()
                          handleView(patient.id)
                        }}
                      >
                        <MedicalServicesIcon fontSize="small" />
                      </IconButton>
                    </Tooltip>
                    <IconButton
                      size="small"
                      onClick={(e) => {
                        e.stopPropagation()
                        handleOpenActionMenu(e, patient)
                      }}
                    >
                      <MoreVertIcon fontSize="small" />
                    </IconButton>
                  </Box>
                ),
              },
            ]}
            height={600}
            estimateSize={60}
          />
        ) : (
          // Обычная таблица для небольших списков
          <TableContainer component={Paper}>
          <Table>
            <TableHead>
              <TableRow>
                <TableCell padding="checkbox">
                  <Checkbox
                    indeterminate={selectedPatients.size > 0 && selectedPatients.size < paginatedPatients.length}
                    checked={paginatedPatients.length > 0 && selectedPatients.size === paginatedPatients.length}
                    onChange={(e) => handleSelectAll(e.target.checked)}
                  />
                </TableCell>
                <TableCell>
                  <TableSortLabel
                    active={sortField === 'fullName'}
                    direction={sortField === 'fullName' ? sortOrder : 'asc'}
                    onClick={() => handleSort('fullName')}
                  >
                    ФИО
                  </TableSortLabel>
                </TableCell>
                <TableCell>
                  <TableSortLabel
                    active={sortField === 'dateOfBirth'}
                    direction={sortField === 'dateOfBirth' ? sortOrder : 'asc'}
                    onClick={() => handleSort('dateOfBirth')}
                  >
                    Дата рождения
                  </TableSortLabel>
                </TableCell>
                <TableCell>Возраст</TableCell>
                <TableCell>Телефон</TableCell>
                <TableCell>Email</TableCell>
                <TableCell>
                  <TableSortLabel
                    active={sortField === 'diagnosesCount'}
                    direction={sortField === 'diagnosesCount' ? sortOrder : 'asc'}
                    onClick={() => handleSort('diagnosesCount')}
                  >
                    Диагнозы
                  </TableSortLabel>
                </TableCell>
                <TableCell>
                  <TableSortLabel
                    active={sortField === 'activeCoursesCount'}
                    direction={sortField === 'activeCoursesCount' ? sortOrder : 'asc'}
                    onClick={() => handleSort('activeCoursesCount')}
                  >
                    Активные курсы
                  </TableSortLabel>
                </TableCell>
                <TableCell align="right">Действия</TableCell>
              </TableRow>
            </TableHead>
            <TableBody>
              {paginatedPatients.map((patient) => (
                <TableRow
                  key={patient.id}
                  hover
                  sx={{ cursor: 'pointer' }}
                  onDoubleClick={() => handleView(patient.id)}
                  onMouseEnter={() => prefetchPatient(patient.id)}
                >
                  <TableCell padding="checkbox">
                    <Checkbox
                      checked={selectedPatients.has(patient.id)}
                      onChange={(e) => handleSelectPatient(patient.id, e.target.checked)}
                      onClick={(e) => e.stopPropagation()}
                    />
                  </TableCell>
                  <TableCell>
                    <Box sx={{ display: 'flex', alignItems: 'center', gap: 1 }}>
                      <Avatar sx={{ width: 32, height: 32, bgcolor: 'primary.main' }}>
                        {patient.firstName[0]}{patient.lastName[0]}
                      </Avatar>
                      <Typography variant="body2" fontWeight="medium">
                        {patient.fullName}
                      </Typography>
                    </Box>
                  </TableCell>
                  <TableCell>
                    {format(parseISO(patient.dateOfBirth), 'dd.MM.yyyy', { locale: ru })}
                  </TableCell>
                  <TableCell>{patient.age} лет</TableCell>
                  <TableCell>{patient.phone || '-'}</TableCell>
                  <TableCell>{patient.email || '-'}</TableCell>
                  <TableCell>
                    <Chip
                      label={patient.diagnosesCount}
                      size="small"
                      color={patient.diagnosesCount > 0 ? 'primary' : 'default'}
                      variant={patient.diagnosesCount > 0 ? 'filled' : 'outlined'}
                    />
                  </TableCell>
                  <TableCell>
                    <Badge badgeContent={patient.activeCoursesCount} color="success">
                      <Chip
                        label={patient.activeCoursesCount > 0 ? 'Активен' : 'Нет'}
                        size="small"
                        color={patient.activeCoursesCount > 0 ? 'success' : 'default'}
                      />
                    </Badge>
                  </TableCell>
                  <TableCell align="right">
                    <Box sx={{ display: 'flex', gap: 0.5, justifyContent: 'flex-end' }}>
                      <Tooltip title="Быстрый просмотр">
                        <IconButton
                          size="small"
                          onClick={(e) => {
                            e.stopPropagation()
                            handleView(patient.id)
                          }}
                        >
                          <VisibilityIcon fontSize="small" />
                        </IconButton>
                      </Tooltip>
                      <Tooltip title="Открыть ЭМК">
                        <IconButton
                          size="small"
                          onClick={(e) => {
                            e.stopPropagation()
                            handleView(patient.id)
                          }}
                        >
                          <MedicalServicesIcon fontSize="small" />
                        </IconButton>
                      </Tooltip>
                      <IconButton
                        size="small"
                        onClick={(e) => {
                          e.stopPropagation()
                          handleOpenActionMenu(e, patient)
                        }}
                      >
                        <MoreVertIcon fontSize="small" />
                      </IconButton>
                    </Box>
                  </TableCell>
                </TableRow>
              ))}
            </TableBody>
          </Table>
        </TableContainer>
        )
      )}

      {/* Cards view */}
      {viewMode === 'cards' && (
        <Grid container spacing={2}>
          {paginatedPatients.map((patient) => (
            <Grid item xs={12} sm={6} md={4} lg={3} key={patient.id}>
              <Card
                sx={{
                  height: '100%',
                  cursor: 'pointer',
                  '&:hover': {
                    boxShadow: 4,
                    transform: 'translateY(-2px)',
                  },
                  transition: 'all 0.2s',
                }}
                onClick={() => handleView(patient.id)}
                onMouseEnter={() => prefetchPatient(patient.id)}
              >
                <CardContent>
                  <Box sx={{ display: 'flex', alignItems: 'center', gap: 2, mb: 2 }}>
                    <Avatar sx={{ width: 56, height: 56, bgcolor: 'primary.main' }}>
                      {patient.firstName[0]}{patient.lastName[0]}
                    </Avatar>
                    <Box sx={{ flexGrow: 1 }}>
                      <Typography variant="h6" noWrap>
                        {patient.fullName}
                      </Typography>
                      <Typography variant="caption" color="text.secondary">
                        {patient.age} лет
                      </Typography>
                    </Box>
                    <Checkbox
                      checked={selectedPatients.has(patient.id)}
                      onChange={(e) => {
                        e.stopPropagation()
                        handleSelectPatient(patient.id, e.target.checked)
                      }}
                    />
                  </Box>
                  <Divider sx={{ my: 1 }} />
                  <Stack spacing={1}>
                    {patient.phone && (
                      <Typography variant="body2" color="text.secondary">
                        📞 {patient.phone}
                      </Typography>
                    )}
                    {patient.email && (
                      <Typography variant="body2" color="text.secondary" noWrap>
                        ✉️ {patient.email}
                      </Typography>
                    )}
                    <Box sx={{ display: 'flex', gap: 1, mt: 1 }}>
                      <Chip
                        label={`${patient.diagnosesCount} диагнозов`}
                        size="small"
                        color={patient.diagnosesCount > 0 ? 'primary' : 'default'}
                      />
                      {patient.activeCoursesCount > 0 && (
                        <Chip
                          label={`${patient.activeCoursesCount} активных курсов`}
                          size="small"
                          color="success"
                        />
                      )}
                    </Box>
                  </Stack>
                  <Box sx={{ display: 'flex', gap: 1, mt: 2, justifyContent: 'flex-end' }}>
                    <IconButton
                      size="small"
                      onClick={(e) => {
                        e.stopPropagation()
                        handleView(patient.id)
                      }}
                    >
                      <VisibilityIcon fontSize="small" />
                    </IconButton>
                    <IconButton
                      size="small"
                      onClick={(e) => {
                        e.stopPropagation()
                        handleEdit(patient.id)
                      }}
                    >
                      <EditIcon fontSize="small" />
                    </IconButton>
                    <IconButton
                      size="small"
                      onClick={(e) => {
                        e.stopPropagation()
                        handleOpenActionMenu(e, patient)
                      }}
                    >
                      <MoreVertIcon fontSize="small" />
                    </IconButton>
                  </Box>
                </CardContent>
              </Card>
            </Grid>
          ))}
        </Grid>
      )}

      {/* Compact list view */}
      {viewMode === 'compact' && (
        <Paper>
          <List>
            {paginatedPatients.map((patient, index) => (
              <Box key={patient.id}>
                <ListItem
                  sx={{
                    cursor: 'pointer',
                    '&:hover': { bgcolor: 'action.hover' },
                  }}
                  onClick={() => handleView(patient.id)}
                  secondaryAction={
                    <Box sx={{ display: 'flex', gap: 1 }}>
                      <Checkbox
                        checked={selectedPatients.has(patient.id)}
                        onChange={(e) => {
                          e.stopPropagation()
                          handleSelectPatient(patient.id, e.target.checked)
                        }}
                      />
                      <IconButton
                        size="small"
                        onClick={(e) => {
                          e.stopPropagation()
                          handleOpenActionMenu(e, patient)
                        }}
                      >
                        <MoreVertIcon />
                      </IconButton>
                    </Box>
                  }
                >
                  <ListItemAvatar>
                    <Avatar sx={{ bgcolor: 'primary.main' }}>
                      {patient.firstName[0]}{patient.lastName[0]}
                    </Avatar>
                  </ListItemAvatar>
                  <ListItemText
                    primary={
                      <Box sx={{ display: 'flex', alignItems: 'center', gap: 1 }}>
                        <Typography variant="body1" fontWeight="medium">
                          {patient.fullName}
                        </Typography>
                        {patient.activeCoursesCount > 0 && (
                          <Chip label={`${patient.activeCoursesCount} курсов`} size="small" color="success" />
                        )}
                        {patient.diagnosesCount > 0 && (
                          <Chip label={`${patient.diagnosesCount} диагнозов`} size="small" />
                        )}
                      </Box>
                    }
                    secondary={
                      <Box>
                        <Typography variant="caption" display="block">
                          {format(parseISO(patient.dateOfBirth), 'dd.MM.yyyy', { locale: ru })} ({patient.age} лет)
                        </Typography>
                        {patient.phone && (
                          <Typography variant="caption" display="block" color="text.secondary">
                            {patient.phone}
                          </Typography>
                        )}
                      </Box>
                    }
                  />
                </ListItem>
                {index < paginatedPatients.length - 1 && <Divider />}
              </Box>
            ))}
          </List>
        </Paper>
      )}

      {/* Pagination */}
      {totalPages > 1 && (
        <Box sx={{ display: 'flex', justifyContent: 'center', mt: 3 }}>
          <Pagination
            count={totalPages}
            page={page}
            onChange={(_, value) => setPage(value)}
            color="primary"
            size="large"
          />
        </Box>
      )}

      {/* Empty state */}
      {paginatedPatients.length === 0 && (
        <Paper sx={{ mt: 2, overflow: 'hidden' }}>
          <EmptyState
            illustrationType="patients"
            title={hasActiveFilters ? 'Пациенты не найдены' : 'Нет пациентов'}
            description={
              hasActiveFilters
                ? 'Попробуйте изменить параметры фильтрации'
                : 'Начните работу, добавив первого пациента в систему'
            }
            action={
              hasActiveFilters ? (
                <Button
                  variant="outlined"
                  onClick={() => {
                    setFilters({
                      searchQuery: '',
                      hasActiveCourses: false,
                      hasDiagnoses: false,
                    })
                  }}
                >
                  Сбросить фильтры
                </Button>
              ) : (
                <Button variant="contained" startIcon={<AddIcon />} onClick={handleCreate}>
                  Добавить пациента
                </Button>
              )
            }
            size="medium"
          />
        </Paper>
      )}

      {/* Forms and dialogs */}
      <PatientForm
        open={formOpen}
        onClose={() => {
          setFormOpen(false)
          setEditingPatientId(undefined)
        }}
        onSuccess={handleFormSuccess}
        patientId={editingPatientId}
      />

      <PatientQuickView
        patient={quickViewPatient}
        open={Boolean(quickViewPatient)}
        onClose={() => setQuickViewPatient(null)}
        onViewFull={() => {
          if (quickViewPatient) {
            handleView(quickViewPatient.id)
            setQuickViewPatient(null)
          }
        }}
        onEdit={() => {
          if (quickViewPatient) {
            handleEdit(quickViewPatient.id)
            setQuickViewPatient(null)
          }
        }}
      />

      {/* Action menu */}
      <Menu anchorEl={actionMenuAnchor} open={Boolean(actionMenuAnchor)} onClose={handleCloseActionMenu}>
        <MenuItem onClick={() => actionMenuPatient && handleView(actionMenuPatient.id)}>
          <VisibilityIcon sx={{ mr: 1 }} fontSize="small" />
          Открыть ЭМК
        </MenuItem>
        <MenuItem onClick={() => actionMenuPatient && handleEdit(actionMenuPatient.id)}>
          <EditIcon sx={{ mr: 1 }} fontSize="small" />
          Редактировать
        </MenuItem>
        <Divider />
        <MenuItem onClick={() => actionMenuPatient && handleCreateCourse(actionMenuPatient.id)}>
          <AssignmentIcon sx={{ mr: 1 }} fontSize="small" />
          Создать курс реабилитации
        </MenuItem>
        <MenuItem onClick={() => actionMenuPatient && handleCreateAppointment(actionMenuPatient.id)}>
          <EventIcon sx={{ mr: 1 }} fontSize="small" />
          Записать на прием
        </MenuItem>
        <MenuItem onClick={() => actionMenuPatient && navigate(`/patients/${actionMenuPatient.id}?tab=metrics`)}>
          <MedicalServicesIcon sx={{ mr: 1 }} fontSize="small" />
          Добавить метрику прогресса
        </MenuItem>
        <Divider />
        <MenuItem 
          onClick={handleDelete}
          sx={{ color: 'error.main' }}
          disabled={deletePatientMutation.isPending}
        >
          <DeleteIcon sx={{ mr: 1 }} fontSize="small" />
          {deletePatientMutation.isPending ? 'Удаление...' : 'Удалить'}
        </MenuItem>
      </Menu>
    </Box>
  )
}

export default PatientsPage
