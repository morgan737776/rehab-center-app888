import { useState, useMemo, useCallback } from 'react'
import { useNavigate } from 'react-router-dom'
import {
  Box,
  Typography,
  Alert,
  Grid,
  Card,
  CardContent,
  Chip,
  Button,
  Tabs,
  Tab,
  Paper,
  IconButton,
  Tooltip,
  Dialog,
  DialogTitle,
  DialogContent,
  DialogActions,
  Table,
  TableBody,
  TableCell,
  TableContainer,
  TableHead,
  TableRow,
  TextField,
  InputAdornment,
  Stack,
  Menu,
  MenuItem,
  Select,
  FormControl,
  InputLabel,
  Badge,
  Divider,
  LinearProgress,
  Avatar,
  Autocomplete,
} from '@mui/material'
import { useQuery, useQueryClient } from '@tanstack/react-query'
import { api } from '@/services/api'
import { bedsService, WardDto, BedDto } from '@/services/beds.service'
import { patientsService } from '@/services/patients.service'
import { LoadingSpinner } from '@/components/common/LoadingSpinner'
import { BedOccupancyForm } from '@/components/forms/BedOccupancyForm'
import { BedTransferDialog } from '@/components/beds/BedTransferDialog'
import { BedQueueDialog } from '@/components/beds/BedQueueDialog'
import { BedSettingsDialog } from '@/components/beds/BedSettingsDialog'
import { WardSettingsDialog } from '@/components/beds/WardSettingsDialog'
import { BedStatistics } from '@/components/beds/BedStatistics'
import HotelIcon from '@mui/icons-material/Hotel'
import PersonAddIcon from '@mui/icons-material/PersonAdd'
import PersonRemoveIcon from '@mui/icons-material/PersonRemove'
import HistoryIcon from '@mui/icons-material/History'
import VisibilityIcon from '@mui/icons-material/Visibility'
import SwapHorizIcon from '@mui/icons-material/SwapHoriz'
import SettingsIcon from '@mui/icons-material/Settings'
import QueueIcon from '@mui/icons-material/Queue'
import SearchIcon from '@mui/icons-material/Search'
import FilterListIcon from '@mui/icons-material/FilterList'
import ViewListIcon from '@mui/icons-material/ViewList'
import ViewModuleIcon from '@mui/icons-material/ViewModule'
import AccountTreeIcon from '@mui/icons-material/AccountTree'
import AddIcon from '@mui/icons-material/Add'
import EditIcon from '@mui/icons-material/Edit'
import RefreshIcon from '@mui/icons-material/Refresh'
import WarningIcon from '@mui/icons-material/Warning'
import EventIcon from '@mui/icons-material/Event'
import MoreVertIcon from '@mui/icons-material/MoreVert'
import { format, differenceInDays, parseISO } from 'date-fns'
import { ru } from 'date-fns/locale'
import CheckCircleIcon from '@mui/icons-material/CheckCircle'
import BuildIcon from '@mui/icons-material/Build'
import BookmarkIcon from '@mui/icons-material/Bookmark'
import ColorLensIcon from '@mui/icons-material/ColorLens'
import DeleteIcon from '@mui/icons-material/Delete'
import { toast } from '@/components/common/Toast'

type ViewMode = 'grid' | 'list' | 'tree'
type BedStatusFilter = 'all' | 'available' | 'occupied' | 'maintenance' | 'reserved'

const BedsPage = () => {
  const navigate = useNavigate()
  const queryClient = useQueryClient()
  
  // State
  const [selectedWard, setSelectedWard] = useState<string | null>(null)
  const [viewMode, setViewMode] = useState<ViewMode>('grid')
  const [statusFilter, setStatusFilter] = useState<BedStatusFilter>('all')
  const [searchQuery, setSearchQuery] = useState('')
  const [admitFormOpen, setAdmitFormOpen] = useState(false)
  const [dischargeFormOpen, setDischargeFormOpen] = useState(false)
  const [transferDialogOpen, setTransferDialogOpen] = useState(false)
  const [queueDialogOpen, setQueueDialogOpen] = useState(false)
  const [bedSettingsOpen, setBedSettingsOpen] = useState(false)
  const [wardSettingsOpen, setWardSettingsOpen] = useState(false)
  const [historyDialogOpen, setHistoryDialogOpen] = useState(false)
  const [selectedBedId, setSelectedBedId] = useState<string | null>(null)
  const [selectedPatient, setSelectedPatient] = useState<{ id: string; name: string } | null>(null)
  const [occupancyHistory, setOccupancyHistory] = useState<any[]>([])
  const [actionMenuAnchor, setActionMenuAnchor] = useState<null | HTMLElement>(null)
  const [actionMenuBed, setActionMenuBed] = useState<BedDto | null>(null)

  // Load data
  const { data: wards, isLoading, error, refetch } = useQuery({
    queryKey: ['beds-wards'],
    queryFn: () => bedsService.getWards(),
    refetchInterval: 30000,
  })

  const { data: patients = [] } = useQuery({
    queryKey: ['patients'],
    queryFn: () => patientsService.getAll(),
  })

  // Filtered wards
  const filteredWards = useMemo(() => {
    if (!wards) return []
    
    let filtered = selectedWard ? wards.filter((w) => w.id === selectedWard) : wards
    
    if (searchQuery.trim()) {
      const query = searchQuery.toLowerCase()
      filtered = filtered.map((ward) => ({
        ...ward,
        beds: ward.beds.filter(
          (bed) =>
            bed.bedNumber.toLowerCase().includes(query) ||
            bed.currentOccupancy?.patientName.toLowerCase().includes(query)
        ),
      })).filter((ward) => ward.beds.length > 0 || ward.name.toLowerCase().includes(query))
    }
    
    if (statusFilter !== 'all') {
      filtered = filtered.map((ward) => ({
        ...ward,
        beds: ward.beds.filter((bed) => {
          const bedStatus = bed.status.toLowerCase()
          switch (statusFilter) {
            case 'available':
              return bedStatus === 'available'
            case 'occupied':
              return bedStatus === 'occupied'
            case 'maintenance':
              return bedStatus === 'maintenance'
            case 'reserved':
              return bedStatus === 'reserved'
            default:
              return true
          }
        }),
      }))
    }
    
    return filtered
  }, [wards, selectedWard, searchQuery, statusFilter])

  // Statistics
  const stats = useMemo(() => {
    if (!wards) return null
    
    const totalBeds = wards.reduce((sum, w) => sum + w.totalBeds, 0)
    const occupiedBeds = wards.reduce((sum, w) => sum + w.occupiedBeds, 0)
    const availableBeds = wards.reduce((sum, w) => sum + w.availableBeds, 0)
    const maintenanceBeds = wards.reduce(
      (sum, w) => sum + w.beds.filter((b) => b.status.toLowerCase() === 'maintenance').length,
      0
    )
    const occupancyRate = totalBeds > 0 ? (occupiedBeds / totalBeds) * 100 : 0
    
    // Ближайшие выписки (в течение 3 дней)
    const upcomingDischarges = wards.reduce((sum, ward) => {
      return (
        sum +
        ward.beds.filter((bed) => {
          if (bed.currentOccupancy?.plannedDischargeDate) {
            const daysUntilDischarge = differenceInDays(
              parseISO(bed.currentOccupancy.plannedDischargeDate),
              new Date()
            )
            return daysUntilDischarge >= 0 && daysUntilDischarge <= 3
          }
          return false
        }).length
      )
    }, 0)
    
    return {
      totalBeds,
      occupiedBeds,
      availableBeds,
      maintenanceBeds,
      occupancyRate,
      upcomingDischarges,
    }
  }, [wards])

  // Handlers
  const handleAdmit = (bedId: string) => {
    setSelectedBedId(bedId)
    setAdmitFormOpen(true)
  }

  const handleDischarge = (bedId: string, patientId: string, patientName: string) => {
    setSelectedBedId(bedId)
    setSelectedPatient({ id: patientId, name: patientName })
    setDischargeFormOpen(true)
  }

  const handleTransfer = (bedId: string, patientId: string) => {
    setSelectedBedId(bedId)
    setSelectedPatient({ id: patientId, name: '' })
    setTransferDialogOpen(true)
  }

  const handleViewHistory = async (bedId: string) => {
    setSelectedBedId(bedId)
    try {
      const response = await api.get(`/beds/${bedId}/occupancy-history`)
      setOccupancyHistory(response.data)
      setHistoryDialogOpen(true)
    } catch (err) {
      console.error('Ошибка загрузки истории:', err)
    }
  }

  const handleViewQueue = () => {
    setQueueDialogOpen(true)
  }

  const handleBedSettings = (bedId: string) => {
    setSelectedBedId(bedId)
    setBedSettingsOpen(true)
  }

  const handleDeleteBed = async (bedId: string) => {
    if (!confirm('Вы уверены, что хотите удалить эту койку? Занятую койку удалить нельзя.')) {
      return
    }
    try {
      await bedsService.deleteBed(bedId)
      await queryClient.invalidateQueries({ queryKey: ['beds-wards'] })
      await queryClient.refetchQueries({ queryKey: ['beds-wards'] })
      toast.success('Койка удалена')
      handleCloseActionMenu()
    } catch (err: any) {
      toast.error(err.response?.data?.message || 'Ошибка удаления койки')
    }
  }

  const handleWardSettings = (wardId: string) => {
    setSelectedWard(wardId)
    setWardSettingsOpen(true)
  }

  const handleFormSuccess = async () => {
    // Закрываем формы сначала
    setAdmitFormOpen(false)
    setDischargeFormOpen(false)
    setSelectedBedId(null)
    setSelectedPatient(null)
    
    // Инвалидируем и сразу перезапрашиваем данные
    await Promise.all([
      queryClient.invalidateQueries({ queryKey: ['beds-wards'] }),
      queryClient.invalidateQueries({ queryKey: ['dashboard-stats'] })
    ])
    
    // Явно перезапрашиваем данные
    await refetch()
  }

  const handleOpenActionMenu = (event: React.MouseEvent<HTMLElement>, bed: BedDto) => {
    setActionMenuAnchor(event.currentTarget)
    setActionMenuBed(bed)
  }

  const handleCloseActionMenu = () => {
    setActionMenuAnchor(null)
    setActionMenuBed(null)
  }

  // Быстрая смена статуса койки с оптимистичным обновлением
  const setBedStatus = async (bedId: string, status: 'Available' | 'Maintenance' | 'Reserved') => {
    if (!wards) return
    // Оптимистично обновим кэш
    queryClient.setQueryData<WardDto[] | undefined>(['beds-wards'], (old) => {
      if (!old) return old
      return old.map((w) => {
        const newBeds = w.beds.map((b) => (b.id === bedId ? { ...b, status } : b))
        return {
          ...w,
          beds: newBeds,
          totalBeds: newBeds.length,
          occupiedBeds: newBeds.filter((b) => b.status === 'Occupied').length,
          availableBeds: newBeds.filter((b) => b.status === 'Available').length,
        } as any
      })
    })
    try {
      await bedsService.updateBed(bedId, { statusString: status })
      // Гарантированно подтянем серверное состояние
      queryClient.invalidateQueries({ queryKey: ['beds-wards'] })
      toast.success('Статус койки обновлён')
    } catch (e) {
      // Откат при ошибке
      await queryClient.invalidateQueries({ queryKey: ['beds-wards'] })
      toast.error('Не удалось обновить статус койки')
    } finally {
      handleCloseActionMenu()
    }
  }

  const getBedStatusColor = (status: string) => {
    switch (status.toLowerCase()) {
      case 'available':
        return 'success'
      case 'occupied':
        return 'error'
      case 'maintenance':
        return 'warning'
      case 'reserved':
        return 'info'
      default:
        return 'default'
    }
  }

  const getBedStatusLabel = (status: string) => {
    const statusMap: Record<string, string> = {
      available: 'Свободна',
      occupied: 'Занята',
      maintenance: 'На обслуживании',
      reserved: 'Зарезервирована',
    }
    return statusMap[status.toLowerCase()] || status
  }

  const isDischargeDueSoon = (plannedDischargeDate?: string) => {
    if (!plannedDischargeDate) return false
    const daysUntil = differenceInDays(parseISO(plannedDischargeDate), new Date())
    return daysUntil >= 0 && daysUntil <= 3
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

  return (
    <Box>
      {/* Header */}
      <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', mb: 3, flexWrap: 'wrap', gap: 2 }}>
        <Typography variant="h4">Стационар - Управление койками</Typography>
        <Box sx={{ display: 'flex', gap: 1, flexWrap: 'wrap' }}>
          <Button variant="outlined" startIcon={<QueueIcon />} onClick={handleViewQueue} size="small">
            Очередь
          </Button>
          <Button 
            variant="outlined" 
            startIcon={<RefreshIcon />} 
            onClick={() => {
              refetch()
              queryClient.invalidateQueries({ queryKey: ['bed-queue'] })
            }} 
            size="small"
          >
            Обновить
          </Button>
          <Button
            variant="outlined"
            startIcon={<EventIcon />}
            onClick={async () => {
              try {
                const blob = await bedsService.exportBeds('csv')
                const url = window.URL.createObjectURL(blob)
                const a = document.createElement('a')
                a.href = url
                a.download = `beds_export_${new Date().toISOString().split('T')[0]}.csv`
                document.body.appendChild(a)
                a.click()
                window.URL.revokeObjectURL(url)
                document.body.removeChild(a)
              } catch (err) {
                console.error('Ошибка экспорта:', err)
                alert('Ошибка экспорта данных')
              }
            }}
            size="small"
          >
            Экспорт
          </Button>
          <Button variant="contained" startIcon={<AddIcon />} onClick={() => setWardSettingsOpen(true)}>
            Управление палатами
          </Button>
        </Box>
      </Box>

      {/* Statistics */}
      {stats && <BedStatistics stats={stats} />}

      {/* Toolbar */}
      <Paper sx={{ p: 2, mb: 3 }}>
        <Stack direction="row" spacing={2} alignItems="center" flexWrap="wrap">
          {/* Search */}
          <TextField
            size="small"
            placeholder="Поиск по номеру койки, пациенту..."
            value={searchQuery}
            onChange={(e) => setSearchQuery(e.target.value)}
            InputProps={{
              startAdornment: (
                <InputAdornment position="start">
                  <SearchIcon />
                </InputAdornment>
              ),
            }}
            sx={{ minWidth: 250, flexGrow: 1 }}
          />

          {/* Status filter */}
          <FormControl size="small" sx={{ minWidth: 150 }}>
            <InputLabel>Статус койки</InputLabel>
            <Select value={statusFilter} label="Статус койки" onChange={(e) => setStatusFilter(e.target.value as BedStatusFilter)}>
              <MenuItem value="all">Все</MenuItem>
              <MenuItem value="available">Свободные</MenuItem>
              <MenuItem value="occupied">Занятые</MenuItem>
              <MenuItem value="maintenance">На обслуживании</MenuItem>
              <MenuItem value="reserved">Зарезервированные</MenuItem>
            </Select>
          </FormControl>

          {/* View mode */}
          <Box sx={{ display: 'flex', gap: 0.5, border: 1, borderColor: 'divider', borderRadius: 1 }}>
            <Tooltip title="Сетка">
              <IconButton
                size="small"
                color={viewMode === 'grid' ? 'primary' : 'default'}
                onClick={() => setViewMode('grid')}
              >
                <ViewModuleIcon />
              </IconButton>
            </Tooltip>
            <Tooltip title="Список">
              <IconButton
                size="small"
                color={viewMode === 'list' ? 'primary' : 'default'}
                onClick={() => setViewMode('list')}
              >
                <ViewListIcon />
              </IconButton>
            </Tooltip>
            <Tooltip title="Дерево">
              <IconButton
                size="small"
                color={viewMode === 'tree' ? 'primary' : 'default'}
                onClick={() => setViewMode('tree')}
              >
                <AccountTreeIcon />
              </IconButton>
            </Tooltip>
          </Box>
        </Stack>

        {/* Wards tabs */}
        <Box sx={{ mt: 2 }}>
          <Tabs
            value={selectedWard || 'all'}
            onChange={(_, v) => setSelectedWard(v === 'all' ? null : v)}
          >
            <Tab label="Все палаты" value="all" />
            {wards?.map((ward) => (
              <Tab
                key={ward.id}
                label={
                  <Badge badgeContent={ward.occupiedBeds} color="error" max={999}>
                    {ward.name}
                  </Badge>
                }
                value={ward.id}
              />
            ))}
          </Tabs>
        </Box>
      </Paper>

      {/* Grid view */}
      {viewMode === 'grid' && (
        <Grid container spacing={3}>
          {filteredWards?.map((ward) => (
            <Grid item xs={12} key={ward.id}>
              <Card>
                <CardContent>
                  <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'start', mb: 2 }}>
                    <Box sx={{ flexGrow: 1 }}>
                      <Box sx={{ display: 'flex', alignItems: 'center', gap: 1, mb: 1 }}>
                        <HotelIcon sx={{ color: 'primary.main' }} />
                        <Typography variant="h6">{ward.name}</Typography>
                        <IconButton
                          size="small"
                          onClick={() => handleWardSettings(ward.id)}
                          sx={{ ml: 'auto' }}
                        >
                          <SettingsIcon fontSize="small" />
                        </IconButton>
                      </Box>
                      {ward.description && (
                        <Typography variant="body2" color="text.secondary" gutterBottom>
                          {ward.description}
                        </Typography>
                      )}
                      <Typography variant="body2" color="text.secondary">
                        {ward.building && `${ward.building}, `}
                        {ward.floor && `Этаж ${ward.floor}`}
                      </Typography>
                    </Box>
                    <Box sx={{ textAlign: 'right', ml: 2 }}>
                      <Typography variant="h4" color="primary">
                        {ward.occupiedBeds}/{ward.totalBeds}
                      </Typography>
                      <Typography variant="body2" color="text.secondary">
                        Занято коек
                      </Typography>
                      <LinearProgress
                        variant="determinate"
                        value={(ward.occupiedBeds / ward.totalBeds) * 100}
                        color={ward.occupiedBeds / ward.totalBeds > 0.9 ? 'error' : 'primary'}
                        sx={{ mt: 1, height: 8, borderRadius: 4 }}
                      />
                    </Box>
                  </Box>

                  <Divider sx={{ my: 2 }} />

                  <Box sx={{ display: 'flex', gap: 1, flexWrap: 'wrap', mt: 2 }}>
                    {ward.beds.map((bed) => (
                      <Card
                        key={bed.id}
                        sx={{
                          minWidth: 250,
                          maxWidth: 300,
                          border: '2px solid',
                          borderColor:
                            bed.status === 'Occupied'
                              ? 'error.main'
                              : bed.status === 'Maintenance'
                              ? 'warning.main'
                              : bed.status === 'Reserved'
                              ? 'info.main'
                              : 'success.main',
                          bgcolor:
                            bed.status === 'Occupied'
                              ? 'error.light'
                              : bed.status === 'Maintenance'
                              ? 'warning.light'
                              : bed.status === 'Reserved'
                              ? 'info.light'
                              : 'background.paper',
                          cursor: 'pointer',
                          position: 'relative',
                          '&:hover': {
                            boxShadow: 6,
                            transform: 'translateY(-2px)',
                          },
                          transition: 'all 0.2s',
                        }}
                        onClick={() => {
                          if (bed.currentOccupancy) {
                            navigate(`/patients/${bed.currentOccupancy.patientId}`)
                          }
                        }}
                      >
                        <CardContent sx={{ p: 2, '&:last-child': { pb: 2 } }}>
                          {/* Верхняя часть карточки с номером и статусом */}
                          <Box sx={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between' }}>
                            <Typography variant="h6" fontWeight={700}>
                              Койка {bed.bedNumber}
                            </Typography>
                            <Chip
                              size="small"
                              color={
                                bed.status === 'Occupied'
                                  ? 'error'
                                  : bed.status === 'Maintenance'
                                  ? 'warning'
                                  : bed.status === 'Reserved'
                                  ? 'info'
                                  : 'success'
                              }
                              label={
                                bed.status === 'Occupied'
                                  ? 'Занята'
                                  : bed.status === 'Maintenance'
                                  ? 'Обслуживание'
                                  : bed.status === 'Reserved'
                                  ? 'Резерв'
                                  : 'Свободна'
                              }
                            />
                          </Box>
                          {/* ... остальная разметка карточки ... */}
 
                          {/* Компактный селектор статуса и быстрые действия */}
                          <Box sx={{ mt: 2, display: 'flex', alignItems: 'center', gap: 1, flexWrap: 'wrap' }}>
                            {bed.status !== 'Occupied' && (
                              <Select
                                size="small"
                                value={bed.status}
                                onChange={(e) =>
                                  setBedStatus(bed.id, e.target.value as 'Available' | 'Maintenance' | 'Reserved')
                                }
                                sx={{ minWidth: 160, bgcolor: 'background.paper' }}
                              >
                                <MenuItem value="Available" disabled={!!bed.currentOccupancy}>Свободна</MenuItem>
                                <MenuItem value="Maintenance">На обслуживании</MenuItem>
                                <MenuItem value="Reserved">Зарезервирована</MenuItem>
                              </Select>
                            )}
 
                            {bed.status === 'Occupied' ? (
                              <Stack direction="row" spacing={1}>
                                <Button
                                  size="small"
                                  variant="outlined"
                                  onClick={(e) => {
                                    e.stopPropagation()
                                    if (bed.currentOccupancy) {
                                      handleDischarge(
                                        bed.id,
                                        bed.currentOccupancy!.patientId,
                                        bed.currentOccupancy!.patientName
                                      )
                                    } else {
                                      toast.error('Нет данных текущего пациента для выписки')
                                    }
                                  }}
                                >
                                  Выписать
                                </Button>
                                <Button
                                  size="small"
                                  variant="outlined"
                                  onClick={(e) => {
                                    e.stopPropagation()
                                    if (bed.currentOccupancy) {
                                      navigate(`/patients/${bed.currentOccupancy!.patientId}`)
                                    } else {
                                      toast.error('Нет данных пациента для перехода в ЭМК')
                                    }
                                  }}
                                >
                                  ЭМК
                                </Button>
                                <Button
                                  size="small"
                                  variant="outlined"
                                  onClick={(e) => {
                                    e.stopPropagation()
                                    if (bed.currentOccupancy) {
                                      handleTransfer(bed.id, bed.currentOccupancy!.patientId)
                                    } else {
                                      toast.error('Нет данных пациента для перевода')
                                    }
                                  }}
                                >
                                  Перевести
                                </Button>
                              </Stack>
                            ) : (
                              <Button
                                size="small"
                                variant="contained"
                                onClick={(e) => {
                                  e.stopPropagation()
                                  handleAdmit(bed.id)
                                }}
                              >
                                Заселить
                              </Button>
                            )}
                          </Box>
                        </CardContent>
                      </Card>
                    ))}
                  </Box>
                </CardContent>
              </Card>
            </Grid>
          ))}
        </Grid>
      )}

      {/* List view */}
      {viewMode === 'list' && (
        <TableContainer component={Paper}>
          <Table>
            <TableHead>
              <TableRow>
                <TableCell>Палата</TableCell>
                <TableCell>Номер койки</TableCell>
                <TableCell>Статус</TableCell>
                <TableCell>Пациент</TableCell>
                <TableCell>Дата заселения</TableCell>
                <TableCell>Плановая выписка</TableCell>
                <TableCell>Дней в стационаре</TableCell>
                <TableCell align="right">Действия</TableCell>
              </TableRow>
            </TableHead>
            <TableBody>
              {filteredWards?.flatMap((ward) =>
                ward.beds.map((bed) => (
                  <TableRow key={bed.id} hover>
                    <TableCell>{ward.name}</TableCell>
                    <TableCell>
                      <Typography variant="body2" fontWeight="medium">
                        {bed.bedNumber}
                      </Typography>
                    </TableCell>
                    <TableCell>
                      <Chip
                        label={getBedStatusLabel(bed.status)}
                        color={getBedStatusColor(bed.status) as any}
                        size="small"
                      />
                    </TableCell>
                    <TableCell>
                      {bed.currentOccupancy ? (
                        <Box sx={{ display: 'flex', alignItems: 'center', gap: 1 }}>
                          <Avatar sx={{ width: 32, height: 32, bgcolor: 'primary.main' }}>
                            {bed.currentOccupancy.patientName[0]}
                          </Avatar>
                          <Typography variant="body2">{bed.currentOccupancy.patientName}</Typography>
                        </Box>
                      ) : bed.status === 'Occupied' ? (
                        <Typography variant="body2" color="text.secondary">
                          Занята
                        </Typography>
                      ) : (
                        <Typography variant="body2" color="text.secondary">
                          Свободна
                        </Typography>
                      )}
                    </TableCell>
                    <TableCell>
                      {bed.currentOccupancy
                        ? format(parseISO(bed.currentOccupancy.admissionDate), 'dd.MM.yyyy', { locale: ru })
                        : '-'}
                    </TableCell>
                    <TableCell>
                      {bed.currentOccupancy?.plannedDischargeDate ? (
                        <Box sx={{ display: 'flex', alignItems: 'center', gap: 0.5 }}>
                          <Typography
                            variant="body2"
                            color={
                              isDischargeDueSoon(bed.currentOccupancy.plannedDischargeDate)
                                ? 'error.main'
                                : 'text.primary'
                            }
                          >
                            {format(parseISO(bed.currentOccupancy.plannedDischargeDate), 'dd.MM.yyyy', { locale: ru })}
                          </Typography>
                          {isDischargeDueSoon(bed.currentOccupancy.plannedDischargeDate) && (
                            <WarningIcon fontSize="small" color="error" />
                          )}
                        </Box>
                      ) : (
                        '-'
                      )}
                    </TableCell>
                    <TableCell>
                      {bed.currentOccupancy
                        ? differenceInDays(new Date(), parseISO(bed.currentOccupancy.admissionDate))
                        : '-'}
                    </TableCell>
                    <TableCell align="right">
                      <Box sx={{ display: 'flex', gap: 0.5, justifyContent: 'flex-end' }}>
                        {bed.status === 'Occupied' ? (
                          <>
                            <Tooltip title="Просмотр ЭМК">
                              <IconButton
                                size="small"
                                onClick={() =>
                                  bed.currentOccupancy
                                    ? navigate(`/patients/${bed.currentOccupancy!.patientId}`)
                                    : toast.error('Нет данных пациента для перехода в ЭМК')
                                }
                              >
                                <VisibilityIcon fontSize="small" />
                              </IconButton>
                            </Tooltip>
                            <Tooltip title="Переместить">
                              <IconButton
                                size="small"
                                onClick={() =>
                                  bed.currentOccupancy
                                    ? handleTransfer(bed.id, bed.currentOccupancy!.patientId)
                                    : toast.error('Нет данных пациента для перевода')
                                }
                              >
                                <SwapHorizIcon fontSize="small" />
                              </IconButton>
                            </Tooltip>
                            <Tooltip title="Выписать">
                              <IconButton
                                size="small"
                                color="error"
                                onClick={() => {
                                  if (bed.currentOccupancy) {
                                    handleDischarge(
                                      bed.id,
                                      bed.currentOccupancy!.patientId,
                                      bed.currentOccupancy!.patientName
                                    )
                                  } else {
                                    toast.error('Нет данных текущего пациента для выписки')
                                  }
                                }}
                              >
                                <PersonRemoveIcon fontSize="small" />
                              </IconButton>
                            </Tooltip>
                          </>
                        ) : (
                          <Button
                            size="small"
                            variant="outlined"
                            startIcon={<PersonAddIcon />}
                            onClick={() => handleAdmit(bed.id)}
                          >
                            Заселить
                          </Button>
                        )}
                        <IconButton
                          size="small"
                          onClick={(e) => handleOpenActionMenu(e, bed)}
                        >
                          <MoreVertIcon fontSize="small" />
                        </IconButton>
                      </Box>
                    </TableCell>
                  </TableRow>
                ))
              )}
            </TableBody>
          </Table>
        </TableContainer>
      )}

      {/* Tree view */}
      {viewMode === 'tree' && (
        <Paper sx={{ p: 2 }}>
          <Typography variant="h6" gutterBottom>
            Структура стационара
          </Typography>
          {filteredWards?.map((ward) => (
            <Box key={ward.id} sx={{ mb: 3 }}>
              <Card variant="outlined">
                <CardContent>
                  <Box sx={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', mb: 2 }}>
                    <Box>
                      <Typography variant="h6">{ward.name}</Typography>
                      <Typography variant="body2" color="text.secondary">
                        {ward.building && `${ward.building}, `}
                        {ward.floor && `Этаж ${ward.floor}`}
                      </Typography>
                    </Box>
                    <Box sx={{ textAlign: 'right' }}>
                      <Typography variant="h5" color="primary">
                        {ward.occupiedBeds}/{ward.totalBeds}
                      </Typography>
                    </Box>
                  </Box>
                  <Grid container spacing={1}>
                    {ward.beds.map((bed) => (
                      <Grid item xs={12} sm={6} md={4} lg={3} key={bed.id}>
                        <Paper
                          sx={{
                            p: 1.5,
                            border: '1px solid',
                            borderColor:
                              bed.status === 'Occupied'
                                ? 'error.main'
                                : bed.status === 'Maintenance'
                                ? 'warning.main'
                                : 'divider',
                            bgcolor:
                              bed.status === 'Occupied'
                                ? 'error.light'
                                : bed.status === 'Maintenance'
                                ? 'warning.light'
                                : 'background.paper',
                            cursor: 'pointer',
                            '&:hover': { boxShadow: 2 },
                          }}
                          onClick={() => {
                            if (bed.currentOccupancy) {
                              navigate(`/patients/${bed.currentOccupancy.patientId}`)
                            }
                          }}
                        >
                          <Box sx={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between' }}>
                            <Typography variant="body2" fontWeight="bold">
                              {bed.bedNumber}
                            </Typography>
                            <Chip
                              label={getBedStatusLabel(bed.status)}
                              color={getBedStatusColor(bed.status) as any}
                              size="small"
                            />
                          </Box>
                          {bed.currentOccupancy && (
                            <Typography variant="caption" display="block" sx={{ mt: 0.5 }}>
                              {bed.currentOccupancy.patientName}
                            </Typography>
                          )}
                        </Paper>
                      </Grid>
                    ))}
                  </Grid>
                </CardContent>
              </Card>
            </Box>
          ))}
        </Paper>
      )}

      {/* Empty state */}
      {filteredWards?.length === 0 && (
        <Alert severity="info" sx={{ mt: 2 }}>
          {searchQuery || statusFilter !== 'all'
            ? 'Койки не найдены по заданным фильтрам'
            : 'Палаты не найдены. Добавьте первую палату через управление палатами.'}
        </Alert>
      )}

      {/* Forms and dialogs */}
      {selectedBedId && (
        <>
          <BedOccupancyForm
            open={admitFormOpen}
            onClose={() => {
              setAdmitFormOpen(false)
              setSelectedBedId(null)
            }}
            onSuccess={handleFormSuccess}
            bedId={selectedBedId}
            mode="admit"
          />
          <BedOccupancyForm
            open={dischargeFormOpen}
            onClose={() => {
              setDischargeFormOpen(false)
              setSelectedBedId(null)
              setSelectedPatient(null)
            }}
            onSuccess={handleFormSuccess}
            bedId={selectedBedId}
            mode="discharge"
            currentPatientId={selectedPatient?.id}
            currentPatientName={selectedPatient?.name}
          />
        </>
      )}

      <BedTransferDialog
        open={transferDialogOpen}
        onClose={() => {
          setTransferDialogOpen(false)
          setSelectedBedId(null)
          setSelectedPatient(null)
        }}
        onSuccess={handleFormSuccess}
        sourceBedId={selectedBedId}
        patientId={selectedPatient?.id}
      />

      <BedQueueDialog
        open={queueDialogOpen}
        onClose={() => setQueueDialogOpen(false)}
        onSuccess={handleFormSuccess}
      />

      <BedSettingsDialog
        open={bedSettingsOpen}
        onClose={() => {
          setBedSettingsOpen(false)
          setSelectedBedId(null)
        }}
        onSuccess={handleFormSuccess}
        bedId={selectedBedId}
      />

      <WardSettingsDialog
        open={wardSettingsOpen}
        onClose={() => {
          setWardSettingsOpen(false)
          setSelectedWard(null)
        }}
        onSuccess={handleFormSuccess}
        wardId={selectedWard}
      />

      <Dialog open={historyDialogOpen} onClose={() => setHistoryDialogOpen(false)} maxWidth="md" fullWidth>
        <DialogTitle>История заселений</DialogTitle>
        <DialogContent>
          {occupancyHistory.length > 0 ? (
            <TableContainer>
              <Table>
                <TableHead>
                  <TableRow>
                    <TableCell>Пациент</TableCell>
                    <TableCell>Дата заселения</TableCell>
                    <TableCell>Дата выписки</TableCell>
                    <TableCell>Плановая выписка</TableCell>
                    <TableCell>Причина</TableCell>
                    <TableCell>Статус</TableCell>
                  </TableRow>
                </TableHead>
                <TableBody>
                  {occupancyHistory.map((occ) => (
                    <TableRow key={occ.id}>
                      <TableCell>{occ.patientName}</TableCell>
                      <TableCell>{format(parseISO(occ.admissionDate), 'dd.MM.yyyy HH:mm', { locale: ru })}</TableCell>
                      <TableCell>
                        {occ.dischargeDate ? format(parseISO(occ.dischargeDate), 'dd.MM.yyyy HH:mm', { locale: ru }) : '-'}
                      </TableCell>
                      <TableCell>
                        {occ.plannedDischargeDate
                          ? format(parseISO(occ.plannedDischargeDate), 'dd.MM.yyyy', { locale: ru })
                          : '-'}
                      </TableCell>
                      <TableCell>{occ.admissionReason || occ.dischargeReason || '-'}</TableCell>
                      <TableCell>
                        <Chip
                          label={occ.isCurrent ? 'Текущее' : 'Завершено'}
                          color={occ.isCurrent ? 'primary' : 'default'}
                          size="small"
                        />
                      </TableCell>
                    </TableRow>
                  ))}
                </TableBody>
              </Table>
            </TableContainer>
          ) : (
            <Alert severity="info">История заселений пуста</Alert>
          )}
        </DialogContent>
        <DialogActions>
          <Button onClick={() => setHistoryDialogOpen(false)}>Закрыть</Button>
        </DialogActions>
      </Dialog>

      {/* Action menu */}
      <Menu anchorEl={actionMenuAnchor} open={Boolean(actionMenuAnchor)} onClose={handleCloseActionMenu}>
        {actionMenuBed && actionMenuBed.currentOccupancy ? (
          <>
            <MenuItem onClick={() => actionMenuBed && navigate(`/patients/${actionMenuBed.currentOccupancy!.patientId}`)}>
              <VisibilityIcon sx={{ mr: 1 }} fontSize="small" />
              Просмотр ЭМК
            </MenuItem>
            <MenuItem
              onClick={() =>
                actionMenuBed &&
                handleTransfer(actionMenuBed.id, actionMenuBed.currentOccupancy!.patientId)
              }
            >
              <SwapHorizIcon sx={{ mr: 1 }} fontSize="small" />
              Переместить на другую койку
            </MenuItem>
            <MenuItem
              onClick={() =>
                actionMenuBed &&
                handleDischarge(
                  actionMenuBed.id,
                  actionMenuBed.currentOccupancy!.patientId,
                  actionMenuBed.currentOccupancy!.patientName
                )
              }
            >
              <PersonRemoveIcon sx={{ mr: 1 }} fontSize="small" />
              Выписать
            </MenuItem>
            <MenuItem onClick={() => actionMenuBed && handleViewHistory(actionMenuBed.id)}>
              <HistoryIcon sx={{ mr: 1 }} fontSize="small" />
              История заселений
            </MenuItem>
          </>
        ) : (
          <MenuItem onClick={() => actionMenuBed && handleAdmit(actionMenuBed.id)}>
            <PersonAddIcon sx={{ mr: 1 }} fontSize="small" />
            Заселить пациента
          </MenuItem>
        )}
        <Divider />
        {/* Быстрая смена статуса (только когда койка не занята) */}
        {actionMenuBed && !actionMenuBed.currentOccupancy && (
          <>
            <MenuItem onClick={() => actionMenuBed && setBedStatus(actionMenuBed.id, 'Available')}>
              <CheckCircleIcon sx={{ mr: 1 }} fontSize="small" color="success" />
              Пометить как свободна
            </MenuItem>
            <MenuItem onClick={() => actionMenuBed && setBedStatus(actionMenuBed.id, 'Maintenance')}>
              <BuildIcon sx={{ mr: 1 }} fontSize="small" color="warning" />
              На обслуживании
            </MenuItem>
            <MenuItem onClick={() => actionMenuBed && setBedStatus(actionMenuBed.id, 'Reserved')}>
              <BookmarkIcon sx={{ mr: 1 }} fontSize="small" color="info" />
              Зарезервировать
            </MenuItem>
            <Divider />
          </>
        )}
        <MenuItem onClick={() => actionMenuBed && handleBedSettings(actionMenuBed.id)}>
          <SettingsIcon sx={{ mr: 1 }} fontSize="small" />
          Настройки койки
        </MenuItem>
        <Divider />
        {actionMenuBed && !actionMenuBed.currentOccupancy && (
          <MenuItem
            onClick={() => actionMenuBed && handleDeleteBed(actionMenuBed.id)}
            sx={{ color: 'error.main' }}
          >
            <DeleteIcon sx={{ mr: 1 }} fontSize="small" />
            Удалить койку
          </MenuItem>
        )}
      </Menu>
    </Box>
  )
}

export default BedsPage
