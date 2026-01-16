import { useState, useMemo } from 'react'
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
  InputAdornment,
  Menu,
  MenuItem,
  Card,
  CardContent,
  Grid,
  Stack,
  Divider,
  Tooltip,
  Dialog,
  DialogTitle,
  DialogContent,
  DialogActions,
  Autocomplete,
  Checkbox as MuiCheckbox,
  FormControlLabel,
} from '@mui/material'
import { useQuery, useQueryClient } from '@tanstack/react-query'
import { equipmentService, EquipmentDto, EquipmentStatus } from '@/services/equipment.service'
import { staffService } from '@/services/staff.service'
import { roomsService } from '@/services/rooms.service'
import { LoadingSpinner } from '@/components/common/LoadingSpinner'
import AddIcon from '@mui/icons-material/Add'
import EditIcon from '@mui/icons-material/Edit'
import DeleteIcon from '@mui/icons-material/Delete'
import MoreVertIcon from '@mui/icons-material/MoreVert'
import SearchIcon from '@mui/icons-material/Search'
import RefreshIcon from '@mui/icons-material/Refresh'
import BuildIcon from '@mui/icons-material/Build'
import PersonIcon from '@mui/icons-material/Person'
import MeetingRoomIcon from '@mui/icons-material/MeetingRoom'
import { EquipmentForm } from '@/components/forms/EquipmentForm'
import { format } from 'date-fns'
import { ru } from 'date-fns/locale'

const EquipmentPage = () => {
  const queryClient = useQueryClient()
  const [searchQuery, setSearchQuery] = useState('')
  const [statusFilter, setStatusFilter] = useState<EquipmentStatus | undefined>()
  const [formOpen, setFormOpen] = useState(false)
  const [editingEquipmentId, setEditingEquipmentId] = useState<string | undefined>()
  const [actionMenuAnchor, setActionMenuAnchor] = useState<null | HTMLElement>(null)
  const [actionMenuEquipment, setActionMenuEquipment] = useState<EquipmentDto | null>(null)
  const [assignStaffDialogOpen, setAssignStaffDialogOpen] = useState(false)
  const [selectedEquipment, setSelectedEquipment] = useState<EquipmentDto | null>(null)

  const { data: equipment = [], isLoading, error, refetch } = useQuery({
    queryKey: ['equipment', statusFilter],
    queryFn: () => equipmentService.getAll({ status: statusFilter, isActive: true }),
  })

  const { data: staff = [] } = useQuery({
    queryKey: ['staff'],
    queryFn: () => staffService.getAll(),
  })

  const { data: rooms = [] } = useQuery({
    queryKey: ['rooms'],
    queryFn: () => roomsService.getAll({ isActive: true }),
  })

  const filteredEquipment = useMemo(() => {
    let filtered = equipment
    if (searchQuery.trim()) {
      const query = searchQuery.toLowerCase()
      filtered = filtered.filter(
        (e) =>
          e.name.toLowerCase().includes(query) ||
          e.model?.toLowerCase().includes(query) ||
          e.serialNumber?.toLowerCase().includes(query) ||
          e.manufacturer?.toLowerCase().includes(query) ||
          e.roomName?.toLowerCase().includes(query)
      )
    }
    return filtered
  }, [equipment, searchQuery])

  const handleFormSuccess = () => {
    queryClient.invalidateQueries({ queryKey: ['equipment'] })
    setFormOpen(false)
    setEditingEquipmentId(undefined)
  }

  const handleEdit = (id: string) => {
    setEditingEquipmentId(id)
    setFormOpen(true)
    setActionMenuAnchor(null)
  }

  const handleDelete = async (id: string) => {
    if (confirm('Вы уверены, что хотите удалить это оборудование?')) {
      try {
        await equipmentService.delete(id)
        queryClient.invalidateQueries({ queryKey: ['equipment'] })
      } catch (error) {
        console.error('Ошибка при удалении оборудования:', error)
        alert('Ошибка при удалении оборудования')
      }
    }
    setActionMenuAnchor(null)
  }

  const handleOpenActionMenu = (event: React.MouseEvent<HTMLElement>, equipment: EquipmentDto) => {
    setActionMenuAnchor(event.currentTarget)
    setActionMenuEquipment(equipment)
  }

  const handleCloseActionMenu = () => {
    setActionMenuAnchor(null)
    setActionMenuEquipment(null)
  }

  const handleAssignStaff = (equipment: EquipmentDto) => {
    setSelectedEquipment(equipment)
    setAssignStaffDialogOpen(true)
    setActionMenuAnchor(null)
  }

  const getStatusColor = (status: EquipmentStatus) => {
    switch (status) {
      case EquipmentStatus.Available:
        return 'success'
      case EquipmentStatus.InUse:
        return 'warning'
      case EquipmentStatus.Maintenance:
        return 'info'
      case EquipmentStatus.Unavailable:
        return 'error'
      default:
        return 'default'
    }
  }

  const getStatusLabel = (status: EquipmentStatus) => {
    switch (status) {
      case EquipmentStatus.Available:
        return 'Доступно'
      case EquipmentStatus.InUse:
        return 'В использовании'
      case EquipmentStatus.Maintenance:
        return 'На обслуживании'
      case EquipmentStatus.Unavailable:
        return 'Недоступно'
      default:
        return 'Неизвестно'
    }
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
      <Box sx={{ display: 'flex', justifyContent: 'flex-end', alignItems: 'center', mb: 3 }}>
        <Box sx={{ display: 'flex', gap: 1 }}>
          <Button
            variant="outlined"
            startIcon={<RefreshIcon />}
            onClick={() => refetch()}
            size="small"
          >
            Обновить
          </Button>
          <Button
            variant="contained"
            startIcon={<AddIcon />}
            onClick={() => {
              setEditingEquipmentId(undefined)
              setFormOpen(true)
            }}
          >
            Добавить оборудование
          </Button>
        </Box>
      </Box>

      {/* Поиск и фильтры */}
      <Paper sx={{ p: 2, mb: 3 }}>
        <Grid container spacing={2}>
          <Grid item xs={12} sm={8}>
            <TextField
              fullWidth
              placeholder="Поиск по названию, модели, серийному номеру, производителю, кабинету..."
              value={searchQuery}
              onChange={(e) => setSearchQuery(e.target.value)}
              InputProps={{
                startAdornment: (
                  <InputAdornment position="start">
                    <SearchIcon />
                  </InputAdornment>
                ),
              }}
            />
          </Grid>
          <Grid item xs={12} sm={4}>
            <TextField
              fullWidth
              select
              label="Статус"
              value={statusFilter || ''}
              onChange={(e) => setStatusFilter(e.target.value ? Number(e.target.value) : undefined)}
            >
              <MenuItem value="">Все</MenuItem>
              <MenuItem value={EquipmentStatus.Available}>Доступно</MenuItem>
              <MenuItem value={EquipmentStatus.InUse}>В использовании</MenuItem>
              <MenuItem value={EquipmentStatus.Maintenance}>На обслуживании</MenuItem>
              <MenuItem value={EquipmentStatus.Unavailable}>Недоступно</MenuItem>
            </TextField>
          </Grid>
        </Grid>
      </Paper>

      {/* Статистика */}
      <Grid container spacing={2} sx={{ mb: 3 }}>
        <Grid item xs={12} sm={3}>
          <Card>
            <CardContent>
              <Typography variant="body2" color="text.secondary">
                Всего оборудования
              </Typography>
              <Typography variant="h4">{equipment.length}</Typography>
            </CardContent>
          </Card>
        </Grid>
        <Grid item xs={12} sm={3}>
          <Card>
            <CardContent>
              <Typography variant="body2" color="text.secondary">
                Доступно
              </Typography>
              <Typography variant="h4" color="success.main">
                {equipment.filter((e) => e.status === EquipmentStatus.Available).length}
              </Typography>
            </CardContent>
          </Card>
        </Grid>
        <Grid item xs={12} sm={3}>
          <Card>
            <CardContent>
              <Typography variant="body2" color="text.secondary">
                В использовании
              </Typography>
              <Typography variant="h4" color="warning.main">
                {equipment.filter((e) => e.status === EquipmentStatus.InUse).length}
              </Typography>
            </CardContent>
          </Card>
        </Grid>
        <Grid item xs={12} sm={3}>
          <Card>
            <CardContent>
              <Typography variant="body2" color="text.secondary">
                На обслуживании
              </Typography>
              <Typography variant="h4" color="info.main">
                {equipment.filter((e) => e.status === EquipmentStatus.Maintenance).length}
              </Typography>
            </CardContent>
          </Card>
        </Grid>
      </Grid>

      {/* Таблица оборудования */}
      <TableContainer component={Paper}>
        <Table>
          <TableHead>
            <TableRow>
              <TableCell>Название</TableCell>
              <TableCell>Модель</TableCell>
              <TableCell>Серийный номер</TableCell>
              <TableCell>Производитель</TableCell>
              <TableCell>Расположение</TableCell>
              <TableCell>Кабинеты</TableCell>
              <TableCell>Сотрудники</TableCell>
              <TableCell>Статус</TableCell>
              <TableCell>Обслуживание</TableCell>
              <TableCell align="right">Действия</TableCell>
            </TableRow>
          </TableHead>
          <TableBody>
            {filteredEquipment.map((eq) => (
              <TableRow key={eq.id} hover>
                <TableCell>
                  <Box sx={{ display: 'flex', alignItems: 'center', gap: 1 }}>
                    <BuildIcon color="action" />
                    <Typography variant="body2" fontWeight="medium">
                      {eq.name}
                    </Typography>
                  </Box>
                </TableCell>
                <TableCell>{eq.model || '-'}</TableCell>
                <TableCell>{eq.serialNumber || '-'}</TableCell>
                <TableCell>{eq.manufacturer || '-'}</TableCell>
                <TableCell>
                  {eq.roomName ? (
                    <Box sx={{ display: 'flex', alignItems: 'center', gap: 0.5 }}>
                      <MeetingRoomIcon fontSize="small" color="action" />
                      <Typography variant="body2">{eq.roomName}</Typography>
                    </Box>
                  ) : (
                    eq.location || '-'
                  )}
                </TableCell>
                <TableCell>
                  <Tooltip
                    title={
                      <Box>
                        {eq.rooms.length > 0 ? (
                          eq.rooms.map((r) => (
                            <Typography key={r.roomId} variant="caption" display="block">
                              {r.roomName} {r.roomNumber && `(${r.roomNumber})`} {r.isPermanent && '(постоянное)'}
                            </Typography>
                          ))
                        ) : (
                          <Typography variant="caption">Нет установленных кабинетов</Typography>
                        )}
                      </Box>
                    }
                  >
                    <Chip
                      label={`${eq.rooms.length} кабинетов`}
                      size="small"
                      color={eq.rooms.length > 0 ? 'secondary' : 'default'}
                    />
                  </Tooltip>
                </TableCell>
                <TableCell>
                  <Tooltip
                    title={
                      <Box>
                        {eq.staff.length > 0 ? (
                          eq.staff.map((s) => (
                            <Typography key={s.staffId} variant="caption" display="block">
                              {s.staffName} {s.isResponsible && '(ответственный)'}
                            </Typography>
                          ))
                        ) : (
                          <Typography variant="caption">Нет назначенных сотрудников</Typography>
                        )}
                      </Box>
                    }
                  >
                    <Chip
                      label={`${eq.staff.length} сотрудников`}
                      size="small"
                      color={eq.staff.length > 0 ? 'primary' : 'default'}
                    />
                  </Tooltip>
                </TableCell>
                <TableCell>
                  <Chip
                    label={getStatusLabel(eq.status)}
                    size="small"
                    color={getStatusColor(eq.status) as any}
                  />
                </TableCell>
                <TableCell>
                  {eq.nextMaintenanceDate ? (
                    <Typography variant="caption" display="block">
                      Следующее: {format(new Date(eq.nextMaintenanceDate), 'dd.MM.yyyy', { locale: ru })}
                    </Typography>
                  ) : (
                    '-'
                  )}
                  {eq.lastMaintenanceDate && (
                    <Typography variant="caption" display="block" color="text.secondary">
                      Последнее: {format(new Date(eq.lastMaintenanceDate), 'dd.MM.yyyy', { locale: ru })}
                    </Typography>
                  )}
                </TableCell>
                <TableCell align="right">
                  <IconButton
                    size="small"
                    onClick={(e) => handleOpenActionMenu(e, eq)}
                  >
                    <MoreVertIcon />
                  </IconButton>
                </TableCell>
              </TableRow>
            ))}
          </TableBody>
        </Table>
      </TableContainer>

      {filteredEquipment.length === 0 && (
        <Alert severity="info" sx={{ mt: 2 }}>
          {searchQuery || statusFilter
            ? 'Оборудование не найдено по заданным критериям'
            : 'Оборудование не найдено. Добавьте первое оборудование.'}
        </Alert>
      )}

      {/* Форма оборудования */}
      <EquipmentForm
        open={formOpen}
        onClose={() => {
          setFormOpen(false)
          setEditingEquipmentId(undefined)
        }}
        onSuccess={handleFormSuccess}
        equipmentId={editingEquipmentId}
      />

      {/* Меню действий */}
      <Menu anchorEl={actionMenuAnchor} open={Boolean(actionMenuAnchor)} onClose={handleCloseActionMenu}>
        {actionMenuEquipment && (
          <>
            <MenuItem onClick={() => handleEdit(actionMenuEquipment.id)}>
              <EditIcon sx={{ mr: 1 }} fontSize="small" />
              Редактировать
            </MenuItem>
            <MenuItem onClick={() => handleAssignStaff(actionMenuEquipment)}>
              <PersonIcon sx={{ mr: 1 }} fontSize="small" />
              Назначить сотрудника
            </MenuItem>
            <Divider />
            <MenuItem onClick={() => handleDelete(actionMenuEquipment.id)} sx={{ color: 'error.main' }}>
              <DeleteIcon sx={{ mr: 1 }} fontSize="small" />
              Удалить
            </MenuItem>
          </>
        )}
      </Menu>

      {/* Диалог назначения сотрудника */}
      <AssignStaffDialog
        open={assignStaffDialogOpen}
        onClose={() => {
          setAssignStaffDialogOpen(false)
          setSelectedEquipment(null)
        }}
        equipment={selectedEquipment}
        onSuccess={() => {
          queryClient.invalidateQueries({ queryKey: ['equipment'] })
          setAssignStaffDialogOpen(false)
          setSelectedEquipment(null)
        }}
      />
    </Box>
  )
}

// Диалог назначения сотрудника оборудованию
const AssignStaffDialog = ({
  open,
  onClose,
  equipment,
  onSuccess,
}: {
  open: boolean
  onClose: () => void
  equipment: EquipmentDto | null
  onSuccess: () => void
}) => {
  const [selectedStaffId, setSelectedStaffId] = useState<string>('')
  const [isResponsible, setIsResponsible] = useState(false)
  const [loading, setLoading] = useState(false)

  const { data: staff = [] } = useQuery({
    queryKey: ['staff'],
    queryFn: () => staffService.getAll(),
  })

  const availableStaff = staff.filter(
    (s) => !equipment?.staff.some((es) => es.staffId === s.id)
  )

  const handleAssign = async () => {
    if (!equipment || !selectedStaffId) return

    setLoading(true)
    try {
      await equipmentService.assignStaff(equipment.id, selectedStaffId, { isResponsible })
      onSuccess()
    } catch (error) {
      console.error('Ошибка при назначении сотрудника:', error)
      alert('Ошибка при назначении сотрудника')
    } finally {
      setLoading(false)
    }
  }

  return (
    <Dialog open={open} onClose={onClose} maxWidth="sm" fullWidth>
      <DialogTitle>Назначить сотрудника оборудованию</DialogTitle>
      <DialogContent>
        <Box sx={{ pt: 2 }}>
          <Autocomplete
            options={availableStaff}
            getOptionLabel={(option) => option.fullName || `${option.lastName} ${option.firstName}`}
            value={availableStaff.find((s) => s.id === selectedStaffId) || null}
            onChange={(_, value) => setSelectedStaffId(value?.id || '')}
            renderInput={(params) => (
              <TextField {...params} label="Выберите сотрудника" required />
            )}
            sx={{ mb: 2 }}
          />
          <FormControlLabel
            control={
              <MuiCheckbox
                checked={isResponsible}
                onChange={(e) => setIsResponsible(e.target.checked)}
              />
            }
            label="Ответственный за оборудование"
          />
        </Box>
      </DialogContent>
      <DialogActions>
        <Button onClick={onClose}>Отмена</Button>
        <Button
          variant="contained"
          onClick={handleAssign}
          disabled={!selectedStaffId || loading}
        >
          Назначить
        </Button>
      </DialogActions>
    </Dialog>
  )
}

export default EquipmentPage

