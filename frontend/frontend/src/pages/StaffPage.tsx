import { useState, useMemo } from 'react'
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
  Paper,
  Alert,
  Button,
  IconButton,
  Chip,
  TextField,
  MenuItem,
  Grid,
  Card,
  CardContent,
  Avatar,
  Stack,
  Menu,
  Divider,
  Tooltip,
  LinearProgress,
  Badge,
  FormControl,
  InputLabel,
  Select,
  InputAdornment,
  Tabs,
  Tab,
  Skeleton,
} from '@mui/material'
import { useQuery, useQueryClient, useMutation } from '@tanstack/react-query'
import { useOptimisticMutation, createOptimisticListUpdate } from '@/hooks/useOptimisticMutation'
import { VirtualizedTable } from '@/components/common/VirtualizedTable'
import { usePrefetchOnHover } from '@/hooks/usePrefetchOnHover'
import { staffService, StaffDto } from '@/services/staff.service'
import { LoadingSpinner } from '@/components/common/LoadingSpinner'
import { TableSkeleton } from '@/components/common/TableSkeleton'
import { EmptyState } from '@/components/common/EmptyState'
import { StaffForm } from '@/components/forms/StaffForm'
import { StaffStatistics } from '@/components/staff/StaffStatistics'
import { StaffFilters } from '@/components/staff/StaffFilters'
import AddIcon from '@mui/icons-material/Add'
import VisibilityIcon from '@mui/icons-material/Visibility'
import EditIcon from '@mui/icons-material/Edit'
import PersonIcon from '@mui/icons-material/Person'
import MoreVertIcon from '@mui/icons-material/MoreVert'
import ViewListIcon from '@mui/icons-material/ViewList'
import ViewModuleIcon from '@mui/icons-material/ViewModule'
import ViewCompactIcon from '@mui/icons-material/ViewCompact'
import SearchIcon from '@mui/icons-material/Search'
import RefreshIcon from '@mui/icons-material/Refresh'
import FileDownloadIcon from '@mui/icons-material/FileDownload'
import WarningIcon from '@mui/icons-material/Warning'
import CalendarTodayIcon from '@mui/icons-material/CalendarToday'
import WorkIcon from '@mui/icons-material/Work'
import PhoneIcon from '@mui/icons-material/Phone'
import EmailIcon from '@mui/icons-material/Email'
import MedicalServicesIcon from '@mui/icons-material/MedicalServices'
import MeetingRoomIcon from '@mui/icons-material/MeetingRoom'
import BuildIcon from '@mui/icons-material/Build'
import { format, differenceInYears, parseISO } from 'date-fns'
import { ru } from 'date-fns/locale'
import RoomsPage from './RoomsPage'
import EquipmentPage from './EquipmentPage'
import ServicesPage from './ServicesPage'

type ViewMode = 'table' | 'grid' | 'compact'

interface TabPanelProps {
  children?: React.ReactNode
  index: number
  value: number
}

function TabPanel(props: TabPanelProps) {
  const { children, value, index, ...other } = props
  return (
    <div role="tabpanel" hidden={value !== index} {...other}>
      {value === index && <Box sx={{ pt: 3 }}>{children}</Box>}
    </div>
  )
}

const StaffPage = () => {
  const navigate = useNavigate()
  const queryClient = useQueryClient()
  const { prefetchStaff } = usePrefetchOnHover()
  
  // State
  const [tabValue, setTabValue] = useState(0)
  const [viewMode, setViewMode] = useState<ViewMode>('table')
  const [filters, setFilters] = useState({
    searchQuery: '',
    position: undefined as string | undefined,
    specialization: undefined as string | undefined,
    isActive: undefined as boolean | undefined,
    gender: undefined as number | undefined,
    hireDateRange: undefined as { start: string; end: string } | undefined,
    hasUpcomingAbsence: false,
    licenseExpiringSoon: false,
  })
  const [formOpen, setFormOpen] = useState(false)
  const [editingStaffId, setEditingStaffId] = useState<string | undefined>()
  const [actionMenuAnchor, setActionMenuAnchor] = useState<null | HTMLElement>(null)
  const [actionMenuStaff, setActionMenuStaff] = useState<StaffDto | null>(null)

  // Load data
  const { data: staffRaw, isLoading, error, refetch } = useQuery({
    queryKey: ['staff', filters.position, filters.isActive],
    queryFn: () => staffService.getAll(filters.position || undefined, filters.isActive),
  })
  const staff: StaffDto[] = Array.isArray(staffRaw) ? staffRaw : []

  // Filtered staff
  const filteredStaff = useMemo(() => {
    let filtered = [...staff]

    // Search
    if (filters.searchQuery.trim()) {
      const query = filters.searchQuery.toLowerCase()
      filtered = filtered.filter(
        (s) =>
          s.fullName.toLowerCase().includes(query) ||
          s.phone.toLowerCase().includes(query) ||
          s.email?.toLowerCase().includes(query) ||
          s.userEmail?.toLowerCase().includes(query) ||
          s.specialization?.toLowerCase().includes(query)
      )
    }

    // Position
    if (filters.position) {
      filtered = filtered.filter((s) => s.position === filters.position)
    }

    // Specialization
    if (filters.specialization) {
      filtered = filtered.filter((s) => s.specialization === filters.specialization)
    }

    // Is Active
    if (filters.isActive !== undefined) {
      filtered = filtered.filter((s) => s.isActive === filters.isActive)
    }

    // Gender
    if (filters.gender !== undefined) {
      // Note: Gender is not in StaffDto, would need backend support
    }

    // Has upcoming absence
    if (filters.hasUpcomingAbsence) {
      filtered = filtered.filter((s) => (s.upcomingAbsences || 0) > 0)
    }

    return filtered
  }, [staff, filters])

  // Statistics
  const stats = useMemo(() => {
    const totalStaff = staff.length
    const activeStaff = staff.filter((s) => s.isActive).length
    const inactiveStaff = totalStaff - activeStaff
    const staffWithAbsences = staff.filter((s) => (s.upcomingAbsences || 0) > 0).length

    // Staff by position
    const staffByPosition: Record<string, number> = {}
    staff.forEach((s) => {
      staffByPosition[s.position] = (staffByPosition[s.position] || 0) + 1
    })

    // Average tenure
    const now = new Date()
    const totalYears = staff
      .filter((s) => s.hireDate)
      .reduce((sum, s) => {
        const years = differenceInYears(now, parseISO(s.hireDate))
        return sum + years
      }, 0)
    const averageTenure = totalStaff > 0 ? totalYears / totalStaff : 0

    // Upcoming license expiry (would need backend support)
    const upcomingLicenseExpiry = 0 // TODO: Calculate from licenseExpiryDate

    // Total appointments today
    const totalAppointmentsToday = staff.reduce((sum, s) => sum + (s.appointmentsCount || 0), 0)

    return {
      totalStaff,
      activeStaff,
      inactiveStaff,
      staffWithAbsences,
      staffByPosition,
      averageTenure,
      upcomingLicenseExpiry,
      totalAppointmentsToday,
    }
  }, [staff])

  // Handlers
  const handleCreate = () => {
    setEditingStaffId(undefined)
    setFormOpen(true)
  }

  const handleEdit = (id: string) => {
    setEditingStaffId(id)
    setFormOpen(true)
  }

  const handleFormSuccess = () => {
    queryClient.invalidateQueries({ queryKey: ['staff'] })
    setFormOpen(false)
    setEditingStaffId(undefined)
  }

  const handleView = (id: string) => {
    navigate(`/staff/${id}`)
  }

  const handleOpenActionMenu = (event: React.MouseEvent<HTMLElement>, staffMember: StaffDto) => {
    setActionMenuAnchor(event.currentTarget)
    setActionMenuStaff(staffMember)
  }

  const handleCloseActionMenu = () => {
    setActionMenuAnchor(null)
    setActionMenuStaff(null)
  }

  // Optimistic mutation для удаления сотрудника
  const listUpdate = createOptimisticListUpdate<StaffDto>(['staff'], queryClient)
  
  const deleteStaffMutation = useOptimisticMutation({
    mutationFn: async (staffId: string) => {
      await staffService.delete(staffId)
    },
    invalidateQueries: ['staff', 'staff-active', 'dashboard', 'reports-staff'],
    onOptimisticUpdate: (staffId: string) => {
      // Мгновенно удаляем из списка
      return listUpdate.removeItem(staffId, (item) => item.id)
    },
    successMessage: 'Сотрудник успешно удален',
    errorMessage: (error: any) => {
      return error.response?.data?.message || error.message || 'Ошибка при удалении сотрудника'
    },
    onSuccess: () => {
      handleCloseActionMenu()
    },
  })

  const handleDelete = () => {
    if (!actionMenuStaff) return
    
    if (window.confirm(`Вы уверены, что хотите удалить сотрудника "${actionMenuStaff.fullName}"? Это действие нельзя отменить.`)) {
      deleteStaffMutation.mutate(actionMenuStaff.id)
    }
  }

  const handleExport = () => {
    // TODO: Implement export functionality
    alert('Экспорт будет реализован')
  }

  if (isLoading) {
    return (
      <Box>
        <Box sx={{ mb: 3 }}>
          <Skeleton variant="rectangular" width={200} height={40} sx={{ borderRadius: 2, mb: 2 }} />
          <TableSkeleton rows={10} columns={7} />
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
      <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', mb: 2, flexWrap: 'wrap', gap: 2 }}>
        <Typography variant="h4">Персонал</Typography>
        {tabValue === 0 && (
          <Box sx={{ display: 'flex', gap: 1, flexWrap: 'wrap' }}>
            <Button variant="outlined" startIcon={<RefreshIcon />} onClick={() => refetch()} size="small">
              Обновить
            </Button>
            <Button variant="outlined" startIcon={<FileDownloadIcon />} onClick={handleExport} size="small">
              Экспорт
            </Button>
            <Button variant="contained" startIcon={<AddIcon />} onClick={handleCreate}>
              Добавить сотрудника
            </Button>
          </Box>
        )}
      </Box>

      {/* Tabs */}
      <Paper sx={{ mb: 3 }}>
        <Tabs value={tabValue} onChange={(_, v) => setTabValue(v)}>
          <Tab icon={<PersonIcon />} iconPosition="start" label="Сотрудники" />
          <Tab icon={<MeetingRoomIcon />} iconPosition="start" label="Кабинеты" />
          <Tab icon={<BuildIcon />} iconPosition="start" label="Оборудование" />
          <Tab icon={<MedicalServicesIcon />} iconPosition="start" label="Услуги" />
        </Tabs>
      </Paper>

      {/* Tab Panels */}
      <TabPanel value={tabValue} index={0}>
        {/* Statistics */}
        <StaffStatistics stats={stats} />

      {/* Toolbar */}
      <Paper sx={{ p: 2, mb: 3 }}>
        <Stack direction="row" spacing={2} alignItems="center" flexWrap="wrap">
          {/* Search */}
          <TextField
            size="small"
            placeholder="Поиск по ФИО, телефону, email..."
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
            <Tooltip title="Сетка">
              <IconButton
                size="small"
                color={viewMode === 'grid' ? 'primary' : 'default'}
                onClick={() => setViewMode('grid')}
              >
                <ViewModuleIcon />
              </IconButton>
            </Tooltip>
            <Tooltip title="Компактный список">
              <IconButton
                size="small"
                color={viewMode === 'compact' ? 'primary' : 'default'}
                onClick={() => setViewMode('compact')}
              >
                <ViewCompactIcon />
              </IconButton>
            </Tooltip>
          </Box>
        </Stack>

        {/* Filters */}
        <Box sx={{ mt: 2 }}>
          <StaffFilters filters={filters} onFiltersChange={setFilters} />
        </Box>
      </Paper>

      {/* Table view */}
      {viewMode === 'table' && (
        filteredStaff.length > 100 ? (
          // Виртуализированная таблица для больших списков
          <VirtualizedTable
            data={filteredStaff}
            columns={[
              {
                key: 'name',
                label: 'Сотрудник',
                render: (member) => (
                  <Box 
                    sx={{ display: 'flex', alignItems: 'center', gap: 1 }}
                    onMouseEnter={() => prefetchStaff(member.id)}
                  >
                    <Avatar sx={{ bgcolor: 'primary.main' }}>{member.fullName[0]}</Avatar>
                    <Box>
                      <Typography variant="body2" fontWeight="medium">
                        {member.fullName}
                      </Typography>
                      {member.email && (
                        <Typography variant="caption" color="text.secondary">
                          {member.email}
                        </Typography>
                      )}
                    </Box>
                  </Box>
                ),
              },
              {
                key: 'position',
                label: 'Должность',
                render: (member) => (
                  <Chip label={member.position} size="small" color="primary" variant="outlined" />
                ),
              },
              {
                key: 'specialization',
                label: 'Специализация',
                render: (member) => member.specialization || '-',
              },
              {
                key: 'contacts',
                label: 'Контакты',
                render: (member) => (
                  <Box sx={{ display: 'flex', flexDirection: 'column', gap: 0.5 }}>
                    <Box sx={{ display: 'flex', alignItems: 'center', gap: 0.5 }}>
                      <PhoneIcon fontSize="small" color="action" />
                      <Typography variant="body2">{member.phone}</Typography>
                    </Box>
                    {member.email && (
                      <Box sx={{ display: 'flex', alignItems: 'center', gap: 0.5 }}>
                        <EmailIcon fontSize="small" color="action" />
                        <Typography variant="caption">{member.email}</Typography>
                      </Box>
                    )}
                  </Box>
                ),
              },
              {
                key: 'hireDate',
                label: 'Дата приема',
                render: (member) => format(parseISO(member.hireDate), 'dd.MM.yyyy', { locale: ru }),
              },
              {
                key: 'tenure',
                label: 'Стаж',
                render: (member) => {
                  const tenure = differenceInYears(new Date(), parseISO(member.hireDate))
                  return `${tenure} ${tenure === 1 ? 'год' : tenure < 5 ? 'года' : 'лет'}`
                },
              },
              {
                key: 'status',
                label: 'Статус',
                render: (member) => (
                  <Box sx={{ display: 'flex', gap: 0.5, flexWrap: 'wrap' }}>
                    <Chip
                      label={member.isActive ? 'Активен' : 'Неактивен'}
                      color={member.isActive ? 'success' : 'default'}
                      size="small"
                    />
                    {member.upcomingAbsences && member.upcomingAbsences > 0 && (
                      <Chip
                        label={`${member.upcomingAbsences} отсу.`}
                        color="warning"
                        size="small"
                      />
                    )}
                    {member.appointmentsCount && member.appointmentsCount > 0 && (
                      <Chip
                        label={`${member.appointmentsCount} приёмов`}
                        color="info"
                        size="small"
                      />
                    )}
                  </Box>
                ),
              },
              {
                key: 'actions',
                label: 'Действия',
                width: 120,
                render: (member) => (
                  <Box sx={{ display: 'flex', gap: 0.5, justifyContent: 'flex-end' }}>
                    <Tooltip title="Просмотр">
                      <IconButton size="small" onClick={() => handleView(member.id)}>
                        <VisibilityIcon fontSize="small" />
                      </IconButton>
                    </Tooltip>
                    <Tooltip title="Редактировать">
                      <IconButton size="small" onClick={() => handleEdit(member.id)}>
                        <EditIcon fontSize="small" />
                      </IconButton>
                    </Tooltip>
                    <IconButton size="small" onClick={(e) => handleOpenActionMenu(e, member)}>
                      <MoreVertIcon fontSize="small" />
                    </IconButton>
                  </Box>
                ),
              },
            ]}
            height={600}
            estimateSize={70}
          />
        ) : (
          // Обычная таблица для небольших списков
          <TableContainer component={Paper}>
          <Table>
            <TableHead>
              <TableRow>
                <TableCell>Сотрудник</TableCell>
                <TableCell>Должность</TableCell>
                <TableCell>Специализация</TableCell>
                <TableCell>Контакты</TableCell>
                <TableCell>Дата приема</TableCell>
                <TableCell>Стаж</TableCell>
                <TableCell>Статус</TableCell>
                <TableCell align="right">Действия</TableCell>
              </TableRow>
            </TableHead>
            <TableBody>
              {filteredStaff.map((member) => {
                const tenure = differenceInYears(new Date(), parseISO(member.hireDate))
                return (
                  <TableRow 
                    key={member.id} 
                    hover
                    onMouseEnter={() => prefetchStaff(member.id)}
                  >
                    <TableCell>
                      <Box sx={{ display: 'flex', alignItems: 'center', gap: 1 }}>
                        <Avatar sx={{ bgcolor: 'primary.main' }}>{member.fullName[0]}</Avatar>
                        <Box>
                          <Typography variant="body2" fontWeight="medium">
                            {member.fullName}
                          </Typography>
                          {member.email && (
                            <Typography variant="caption" color="text.secondary">
                              {member.email}
                            </Typography>
                          )}
                        </Box>
                      </Box>
                    </TableCell>
                    <TableCell>
                      <Chip label={member.position} size="small" color="primary" variant="outlined" />
                    </TableCell>
                    <TableCell>{member.specialization || '-'}</TableCell>
                    <TableCell>
                      <Box sx={{ display: 'flex', flexDirection: 'column', gap: 0.5 }}>
                        <Box sx={{ display: 'flex', alignItems: 'center', gap: 0.5 }}>
                          <PhoneIcon fontSize="small" color="action" />
                          <Typography variant="body2">{member.phone}</Typography>
                        </Box>
                        {member.email && (
                          <Box sx={{ display: 'flex', alignItems: 'center', gap: 0.5 }}>
                            <EmailIcon fontSize="small" color="action" />
                            <Typography variant="caption">{member.email}</Typography>
                          </Box>
                        )}
                      </Box>
                    </TableCell>
                    <TableCell>{format(parseISO(member.hireDate), 'dd.MM.yyyy', { locale: ru })}</TableCell>
                    <TableCell>{tenure} {tenure === 1 ? 'год' : tenure < 5 ? 'года' : 'лет'}</TableCell>
                    <TableCell>
                      <Box sx={{ display: 'flex', gap: 0.5, flexWrap: 'wrap' }}>
                        <Chip
                          label={member.isActive ? 'Активен' : 'Неактивен'}
                          color={member.isActive ? 'success' : 'default'}
                          size="small"
                        />
                        {member.upcomingAbsences && member.upcomingAbsences > 0 && (
                          <Chip
                            label={`${member.upcomingAbsences} отсу.`}
                            color="warning"
                            size="small"
                          />
                        )}
                        {member.appointmentsCount && member.appointmentsCount > 0 && (
                          <Chip
                            label={`${member.appointmentsCount} приёмов`}
                            color="info"
                            size="small"
                          />
                        )}
                      </Box>
                    </TableCell>
                    <TableCell align="right">
                      <Box sx={{ display: 'flex', gap: 0.5, justifyContent: 'flex-end' }}>
                        <Tooltip title="Просмотр">
                          <IconButton size="small" onClick={() => handleView(member.id)}>
                            <VisibilityIcon fontSize="small" />
                          </IconButton>
                        </Tooltip>
                        <Tooltip title="Редактировать">
                          <IconButton size="small" onClick={() => handleEdit(member.id)}>
                            <EditIcon fontSize="small" />
                          </IconButton>
                        </Tooltip>
                        <IconButton size="small" onClick={(e) => handleOpenActionMenu(e, member)}>
                          <MoreVertIcon fontSize="small" />
                        </IconButton>
                      </Box>
                    </TableCell>
                  </TableRow>
                )
              })}
            </TableBody>
          </Table>
        </TableContainer>
        )
      )}

      {/* Grid view */}
      {viewMode === 'grid' && (
        <Grid container spacing={3}>
          {filteredStaff.map((member) => {
            const tenure = differenceInYears(new Date(), parseISO(member.hireDate))
            return (
              <Grid item xs={12} sm={6} md={4} lg={3} key={member.id}>
                <Card
                  sx={{
                    height: '100%',
                    display: 'flex',
                    flexDirection: 'column',
                    cursor: 'pointer',
                    '&:hover': {
                      boxShadow: 6,
                      transform: 'translateY(-2px)',
                    },
                    transition: 'all 0.2s',
                  }}
                  onClick={() => handleView(member.id)}
                >
                  <CardContent sx={{ flexGrow: 1 }}>
                    <Box sx={{ display: 'flex', alignItems: 'start', mb: 2 }}>
                      <Avatar sx={{ width: 56, height: 56, bgcolor: 'primary.main', mr: 2 }}>
                        {member.fullName[0]}
                      </Avatar>
                      <Box sx={{ flexGrow: 1 }}>
                        <Typography variant="h6" gutterBottom>
                          {member.fullName}
                        </Typography>
                        <Chip label={member.position} size="small" color="primary" />
                      </Box>
                      <IconButton
                        size="small"
                        onClick={(e) => {
                          e.stopPropagation()
                          handleOpenActionMenu(e, member)
                        }}
                      >
                        <MoreVertIcon />
                      </IconButton>
                    </Box>

                    {member.specialization && (
                      <Typography variant="body2" color="text.secondary" gutterBottom>
                        {member.specialization}
                      </Typography>
                    )}

                    <Divider sx={{ my: 1.5 }} />

                    <Box sx={{ display: 'flex', flexDirection: 'column', gap: 1 }}>
                      <Box sx={{ display: 'flex', alignItems: 'center', gap: 1 }}>
                        <PhoneIcon fontSize="small" color="action" />
                        <Typography variant="body2">{member.phone}</Typography>
                      </Box>
                      {member.email && (
                        <Box sx={{ display: 'flex', alignItems: 'center', gap: 1 }}>
                          <EmailIcon fontSize="small" color="action" />
                          <Typography variant="body2" noWrap>
                            {member.email}
                          </Typography>
                        </Box>
                      )}
                      <Box sx={{ display: 'flex', alignItems: 'center', gap: 1 }}>
                        <CalendarTodayIcon fontSize="small" color="action" />
                        <Typography variant="body2">
                          Прием: {format(parseISO(member.hireDate), 'dd.MM.yyyy', { locale: ru })}
                        </Typography>
                      </Box>
                      <Box sx={{ display: 'flex', alignItems: 'center', gap: 1 }}>
                        <WorkIcon fontSize="small" color="action" />
                        <Typography variant="body2">Стаж: {tenure} {tenure === 1 ? 'год' : tenure < 5 ? 'года' : 'лет'}</Typography>
                      </Box>
                    </Box>

                    <Box sx={{ display: 'flex', gap: 0.5, mt: 2, flexWrap: 'wrap' }}>
                      <Chip
                        label={member.isActive ? 'Активен' : 'Неактивен'}
                        color={member.isActive ? 'success' : 'default'}
                        size="small"
                      />
                      {member.upcomingAbsences && member.upcomingAbsences > 0 && (
                        <Chip label={`${member.upcomingAbsences} отсу.`} color="warning" size="small" />
                      )}
                      {member.appointmentsCount && member.appointmentsCount > 0 && (
                        <Chip label={`${member.appointmentsCount} приёмов`} color="info" size="small" />
                      )}
                    </Box>
                  </CardContent>
                </Card>
              </Grid>
            )
          })}
        </Grid>
      )}

      {/* Compact list view */}
      {viewMode === 'compact' && (
        <TableContainer component={Paper}>
          <Table size="small">
            <TableHead>
              <TableRow>
                <TableCell>Сотрудник</TableCell>
                <TableCell>Должность</TableCell>
                <TableCell>Телефон</TableCell>
                <TableCell>Статус</TableCell>
                <TableCell align="right">Действия</TableCell>
              </TableRow>
            </TableHead>
            <TableBody>
              {filteredStaff.map((member) => (
                <TableRow key={member.id} hover>
                  <TableCell>
                    <Box sx={{ display: 'flex', alignItems: 'center', gap: 1 }}>
                      <Avatar sx={{ width: 32, height: 32, bgcolor: 'primary.main' }}>
                        {member.fullName[0]}
                      </Avatar>
                      <Typography variant="body2">{member.fullName}</Typography>
                    </Box>
                  </TableCell>
                  <TableCell>
                    <Typography variant="body2">{member.position}</Typography>
                  </TableCell>
                  <TableCell>
                    <Typography variant="body2">{member.phone}</Typography>
                  </TableCell>
                  <TableCell>
                    <Chip
                      label={member.isActive ? 'Активен' : 'Неактивен'}
                      color={member.isActive ? 'success' : 'default'}
                      size="small"
                    />
                  </TableCell>
                  <TableCell align="right">
                    <IconButton size="small" onClick={() => handleView(member.id)}>
                      <VisibilityIcon fontSize="small" />
                    </IconButton>
                  </TableCell>
                </TableRow>
              ))}
            </TableBody>
          </Table>
        </TableContainer>
      )}

        {/* Empty state */}
        {filteredStaff.length === 0 && (
          <Paper sx={{ mt: 2, overflow: 'hidden' }}>
            <EmptyState
              illustrationType="staff"
              title={
                filters.searchQuery || Object.values(filters).some((v) => v !== undefined && v !== false && v !== '')
                  ? 'Сотрудники не найдены'
                  : 'Нет сотрудников'
              }
              description={
                filters.searchQuery || Object.values(filters).some((v) => v !== undefined && v !== false && v !== '')
                  ? 'Попробуйте изменить параметры фильтрации'
                  : 'Начните работу, добавив первого сотрудника в систему'
              }
              action={
                filters.searchQuery || Object.values(filters).some((v) => v !== undefined && v !== false && v !== '') ? (
                  <Button
                    variant="outlined"
                    onClick={() => {
                      setFilters({
                        searchQuery: '',
                        position: '',
                        specialization: '',
                        isActive: undefined,
                      })
                    }}
                  >
                    Сбросить фильтры
                  </Button>
                ) : (
                  <Button variant="contained" startIcon={<AddIcon />} onClick={handleCreate}>
                    Добавить сотрудника
                  </Button>
                )
              }
              size="medium"
            />
          </Paper>
        )}
      </TabPanel>

      <TabPanel value={tabValue} index={1}>
        <RoomsPage />
      </TabPanel>

      <TabPanel value={tabValue} index={2}>
        <EquipmentPage />
      </TabPanel>

      <TabPanel value={tabValue} index={3}>
        <ServicesPage />
      </TabPanel>

      {/* Forms */}
      <StaffForm
        open={formOpen}
        onClose={() => {
          setFormOpen(false)
          setEditingStaffId(undefined)
        }}
        onSuccess={handleFormSuccess}
        staffId={editingStaffId}
      />

      {/* Action menu */}
      <Menu anchorEl={actionMenuAnchor} open={Boolean(actionMenuAnchor)} onClose={handleCloseActionMenu}>
        {actionMenuStaff && (
          <>
            <MenuItem onClick={() => actionMenuStaff && handleView(actionMenuStaff.id)}>
              <VisibilityIcon sx={{ mr: 1 }} fontSize="small" />
              Просмотр карточки
            </MenuItem>
            <MenuItem onClick={() => actionMenuStaff && handleEdit(actionMenuStaff.id)}>
              <EditIcon sx={{ mr: 1 }} fontSize="small" />
              Редактировать
            </MenuItem>
            <MenuItem onClick={() => actionMenuStaff && navigate(`/schedule?staffId=${actionMenuStaff.id}`)}>
              <CalendarTodayIcon sx={{ mr: 1 }} fontSize="small" />
              Расписание
            </MenuItem>
            <Divider />
            <MenuItem 
              onClick={handleDelete} 
              sx={{ color: 'error.main' }}
              disabled={deleteStaffMutation.isPending}
            >
              {deleteStaffMutation.isPending ? 'Удаление...' : 'Удалить'}
            </MenuItem>
          </>
        )}
      </Menu>
    </Box>
  )
}

export default StaffPage
