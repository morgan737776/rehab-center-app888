import { useState, useMemo, useEffect } from 'react'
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
  Checkbox,
  FormControlLabel,
} from '@mui/material'
import { useQuery, useQueryClient } from '@tanstack/react-query'
import { roomsService, RoomDto } from '@/services/rooms.service'
import { staffService } from '@/services/staff.service'
import { equipmentService } from '@/services/equipment.service'
import { LoadingSpinner } from '@/components/common/LoadingSpinner'
import { signalRService } from '@/services/signalr.service'
import { useSignalR } from '@/hooks/useSignalR'
import AddIcon from '@mui/icons-material/Add'
import EditIcon from '@mui/icons-material/Edit'
import DeleteIcon from '@mui/icons-material/Delete'
import MoreVertIcon from '@mui/icons-material/MoreVert'
import SearchIcon from '@mui/icons-material/Search'
import RefreshIcon from '@mui/icons-material/Refresh'
import MeetingRoomIcon from '@mui/icons-material/MeetingRoom'
import PersonIcon from '@mui/icons-material/Person'
import BuildIcon from '@mui/icons-material/Build'
import { RoomForm } from '@/components/forms/RoomForm'
import { format } from 'date-fns'
import { ru } from 'date-fns/locale'

const RoomsPage = () => {
  const queryClient = useQueryClient()
  const { notificationConnection } = useSignalR()
  const [searchQuery, setSearchQuery] = useState('')
  const [formOpen, setFormOpen] = useState(false)
  const [editingRoomId, setEditingRoomId] = useState<string | undefined>()
  const [actionMenuAnchor, setActionMenuAnchor] = useState<null | HTMLElement>(null)
  const [actionMenuRoom, setActionMenuRoom] = useState<RoomDto | null>(null)
  const [assignStaffDialogOpen, setAssignStaffDialogOpen] = useState(false)
  const [installEquipmentDialogOpen, setInstallEquipmentDialogOpen] = useState(false)
  const [selectedRoom, setSelectedRoom] = useState<RoomDto | null>(null)

  const { data: rooms = [], isLoading, error, refetch } = useQuery({
    queryKey: ['rooms'],
    queryFn: () => roomsService.getAll(),
    staleTime: 0, // Данные считаются устаревшими сразу
    cacheTime: 0, // Не кэшируем данные
    refetchOnWindowFocus: true, // Обновляем при фокусе окна
  })

  // Подписка на SignalR обновления кабинетов
  useEffect(() => {
    if (!notificationConnection) {
      console.warn('[RoomsPage] SignalR не подключен, real-time обновления недоступны')
      return
    }

    const handleRoomCreated = () => {
      console.log('[RoomsPage] Кабинет создан, принудительно обновляем список')
      // Принудительно обновляем данные, игнорируя кэш
      queryClient.invalidateQueries({ queryKey: ['rooms'] })
      refetch()
    }

    const handleRoomUpdated = () => {
      console.log('[RoomsPage] Кабинет обновлен, принудительно обновляем список')
      queryClient.invalidateQueries({ queryKey: ['rooms'] })
      refetch()
    }

    const handleRoomDeleted = () => {
      console.log('[RoomsPage] Кабинет удален, принудительно обновляем список')
      queryClient.invalidateQueries({ queryKey: ['rooms'] })
      refetch()
    }

    signalRService.onRoomCreated(handleRoomCreated)
    signalRService.onRoomUpdated(handleRoomUpdated)
    signalRService.onRoomDeleted(handleRoomDeleted)

    return () => {
      // Cleanup не требуется, так как используем window events
    }
  }, [notificationConnection, queryClient, refetch])

  const { data: staff = [] } = useQuery({
    queryKey: ['staff'],
    queryFn: () => staffService.getAll(),
  })

  const { data: equipment = [] } = useQuery({
    queryKey: ['equipment'],
    queryFn: () => equipmentService.getAll(),
  })

  const filteredRooms = useMemo(() => {
    if (!searchQuery.trim()) return rooms
    const query = searchQuery.toLowerCase()
    return rooms.filter(
      (r) =>
        r.name.toLowerCase().includes(query) ||
        r.number?.toLowerCase().includes(query) ||
        r.building?.toLowerCase().includes(query) ||
        r.floor?.toLowerCase().includes(query) ||
        r.primaryStaffName?.toLowerCase().includes(query)
    )
  }, [rooms, searchQuery])

  const handleFormSuccess = () => {
    queryClient.invalidateQueries({ queryKey: ['rooms'] })
    setFormOpen(false)
    setEditingRoomId(undefined)
  }

  const handleEdit = (id: string) => {
    setEditingRoomId(id)
    setFormOpen(true)
    setActionMenuAnchor(null)
  }

  const handleDelete = async (id: string) => {
    if (confirm('Вы уверены, что хотите удалить этот кабинет?')) {
      try {
        await roomsService.delete(id)
        queryClient.invalidateQueries({ queryKey: ['rooms'] })
      } catch (error) {
        console.error('Ошибка при удалении кабинета:', error)
        alert('Ошибка при удалении кабинета')
      }
    }
    setActionMenuAnchor(null)
  }

  const handleOpenActionMenu = (event: React.MouseEvent<HTMLElement>, room: RoomDto) => {
    setActionMenuAnchor(event.currentTarget)
    setActionMenuRoom(room)
  }

  const handleCloseActionMenu = () => {
    setActionMenuAnchor(null)
    setActionMenuRoom(null)
  }

  const handleAssignStaff = (room: RoomDto) => {
    setSelectedRoom(room)
    setAssignStaffDialogOpen(true)
    setActionMenuAnchor(null)
  }

  const handleInstallEquipment = (room: RoomDto) => {
    setSelectedRoom(room)
    setInstallEquipmentDialogOpen(true)
    setActionMenuAnchor(null)
  }

  const getAvailabilityStatusColor = (status: number) => {
    switch (status) {
      case 1: return 'success' // Available
      case 2: return 'warning' // InUse
      case 3: return 'info' // Maintenance
      case 4: return 'error' // Unavailable
      default: return 'default'
    }
  }

  const getAvailabilityStatusLabel = (status: number) => {
    switch (status) {
      case 1: return 'Доступен'
      case 2: return 'В использовании'
      case 3: return 'На обслуживании'
      case 4: return 'Недоступен'
      default: return 'Неизвестно'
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
              setEditingRoomId(undefined)
              setFormOpen(true)
            }}
          >
            Добавить кабинет
          </Button>
        </Box>
      </Box>

      {/* Поиск */}
      <Paper sx={{ p: 2, mb: 3 }}>
        <TextField
          fullWidth
          placeholder="Поиск по названию, номеру, зданию, этажу, сотруднику..."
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
      </Paper>

      {/* Статистика */}
      <Grid container spacing={2} sx={{ mb: 3 }}>
        <Grid item xs={12} sm={4}>
          <Card>
            <CardContent>
              <Typography variant="body2" color="text.secondary">
                Всего кабинетов
              </Typography>
              <Typography variant="h4">{rooms.length}</Typography>
            </CardContent>
          </Card>
        </Grid>
        <Grid item xs={12} sm={4}>
          <Card>
            <CardContent>
              <Typography variant="body2" color="text.secondary">
                Активных
              </Typography>
              <Typography variant="h4" color="success.main">
                {rooms.filter((r) => r.isActive).length}
              </Typography>
            </CardContent>
          </Card>
        </Grid>
        <Grid item xs={12} sm={4}>
          <Card>
            <CardContent>
              <Typography variant="body2" color="text.secondary">
                Доступных
              </Typography>
              <Typography variant="h4" color="primary.main">
                {rooms.filter((r) => r.availabilityStatus === 1).length}
              </Typography>
            </CardContent>
          </Card>
        </Grid>
      </Grid>

      {/* Таблица кабинетов */}
      <TableContainer component={Paper}>
        <Table>
          <TableHead>
            <TableRow>
              <TableCell>Название</TableCell>
              <TableCell>Номер</TableCell>
              <TableCell>Расположение</TableCell>
              <TableCell>Вместимость</TableCell>
              <TableCell>Основной сотрудник</TableCell>
              <TableCell>Сотрудники</TableCell>
              <TableCell>Оборудование</TableCell>
              <TableCell>Статус</TableCell>
              <TableCell>Назначения</TableCell>
              <TableCell align="right">Действия</TableCell>
            </TableRow>
          </TableHead>
          <TableBody>
            {filteredRooms.map((room) => (
              <TableRow key={room.id} hover>
                <TableCell>
                  <Box sx={{ display: 'flex', alignItems: 'center', gap: 1 }}>
                    <MeetingRoomIcon color="action" />
                    <Typography variant="body2" fontWeight="medium">
                      {room.name}
                    </Typography>
                  </Box>
                </TableCell>
                <TableCell>{room.number || '-'}</TableCell>
                <TableCell>
                  {room.building && room.floor
                    ? `${room.building}, ${room.floor} этаж`
                    : room.building || room.floor || '-'}
                  {room.location && (
                    <Typography variant="caption" display="block" color="text.secondary">
                      {room.location}
                    </Typography>
                  )}
                </TableCell>
                <TableCell>{room.capacity} чел.</TableCell>
                <TableCell>
                  {room.primaryStaffName ? (
                    <Box sx={{ display: 'flex', alignItems: 'center', gap: 0.5 }}>
                      <PersonIcon fontSize="small" color="action" />
                      <Typography variant="body2">{room.primaryStaffName}</Typography>
                    </Box>
                  ) : (
                    '-'
                  )}
                </TableCell>
                <TableCell>
                  <Tooltip
                    title={
                      <Box>
                        {room.staff.length > 0 ? (
                          room.staff.map((s) => (
                            <Typography key={s.staffId} variant="caption" display="block">
                              {s.staffName} {s.isPrimary && '(основной)'}
                            </Typography>
                          ))
                        ) : (
                          <Typography variant="caption">Нет назначенных сотрудников</Typography>
                        )}
                      </Box>
                    }
                  >
                    <Chip
                      label={`${room.staff.length} сотрудников`}
                      size="small"
                      color={room.staff.length > 0 ? 'primary' : 'default'}
                    />
                  </Tooltip>
                </TableCell>
                <TableCell>
                  <Tooltip
                    title={
                      <Box>
                        {room.equipment.length > 0 ? (
                          room.equipment.map((e) => (
                            <Typography key={e.equipmentId} variant="caption" display="block">
                              {e.equipmentName} {e.isPermanent && '(постоянное)'}
                            </Typography>
                          ))
                        ) : (
                          <Typography variant="caption">Нет оборудования</Typography>
                        )}
                      </Box>
                    }
                  >
                    <Chip
                      label={`${room.equipment.length} единиц`}
                      size="small"
                      color={room.equipment.length > 0 ? 'secondary' : 'default'}
                    />
                  </Tooltip>
                </TableCell>
                <TableCell>
                  <Chip
                    label={getAvailabilityStatusLabel(room.availabilityStatus)}
                    size="small"
                    color={getAvailabilityStatusColor(room.availabilityStatus) as any}
                  />
                  {!room.isActive && (
                    <Chip label="Неактивен" size="small" color="default" sx={{ ml: 0.5 }} />
                  )}
                </TableCell>
                <TableCell>
                  <Typography variant="body2">
                    Всего: {room.totalAppointments}
                  </Typography>
                  <Typography variant="caption" color="text.secondary">
                    Предстоящих: {room.upcomingAppointments}
                  </Typography>
                </TableCell>
                <TableCell align="right">
                  <IconButton
                    size="small"
                    onClick={(e) => handleOpenActionMenu(e, room)}
                  >
                    <MoreVertIcon />
                  </IconButton>
                </TableCell>
              </TableRow>
            ))}
          </TableBody>
        </Table>
      </TableContainer>

      {filteredRooms.length === 0 && (
        <Alert severity="info" sx={{ mt: 2 }}>
          {searchQuery
            ? 'Кабинеты не найдены по заданным критериям'
            : 'Кабинеты не найдены. Добавьте первый кабинет.'}
        </Alert>
      )}

      {/* Форма кабинета */}
      <RoomForm
        open={formOpen}
        onClose={() => {
          setFormOpen(false)
          setEditingRoomId(undefined)
        }}
        onSuccess={handleFormSuccess}
        roomId={editingRoomId}
      />

      {/* Меню действий */}
      <Menu anchorEl={actionMenuAnchor} open={Boolean(actionMenuAnchor)} onClose={handleCloseActionMenu}>
        {actionMenuRoom && (
          <>
            <MenuItem onClick={() => handleEdit(actionMenuRoom.id)}>
              <EditIcon sx={{ mr: 1 }} fontSize="small" />
              Редактировать
            </MenuItem>
            <MenuItem onClick={() => handleAssignStaff(actionMenuRoom)}>
              <PersonIcon sx={{ mr: 1 }} fontSize="small" />
              Назначить сотрудника
            </MenuItem>
            <MenuItem onClick={() => handleInstallEquipment(actionMenuRoom)}>
              <BuildIcon sx={{ mr: 1 }} fontSize="small" />
              Установить оборудование
            </MenuItem>
            <Divider />
            <MenuItem onClick={() => handleDelete(actionMenuRoom.id)} sx={{ color: 'error.main' }}>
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
          setSelectedRoom(null)
        }}
        room={selectedRoom}
        onSuccess={() => {
          queryClient.invalidateQueries({ queryKey: ['rooms'] })
          setAssignStaffDialogOpen(false)
          setSelectedRoom(null)
        }}
      />

      {/* Диалог установки оборудования */}
      <InstallEquipmentDialog
        open={installEquipmentDialogOpen}
        onClose={() => {
          setInstallEquipmentDialogOpen(false)
          setSelectedRoom(null)
        }}
        room={selectedRoom}
        onSuccess={() => {
          queryClient.invalidateQueries({ queryKey: ['rooms'] })
          setInstallEquipmentDialogOpen(false)
          setSelectedRoom(null)
        }}
      />
    </Box>
  )
}

// Диалог назначения сотрудника кабинету
const AssignStaffDialog = ({
  open,
  onClose,
  room,
  onSuccess,
}: {
  open: boolean
  onClose: () => void
  room: RoomDto | null
  onSuccess: () => void
}) => {
  const queryClient = useQueryClient()
  const [selectedStaffId, setSelectedStaffId] = useState<string>('')
  const [isPrimary, setIsPrimary] = useState(false)
  const [loading, setLoading] = useState(false)

  // Загружаем всех сотрудников (включая неактивных) и обновляем при открытии диалога
  const { data: staff = [], refetch: refetchStaff, isLoading: isLoadingStaff } = useQuery({
    queryKey: ['staff', 'all'], // Отдельный ключ для всех сотрудников
    queryFn: async () => {
      console.log('[AssignStaffDialog] Загрузка сотрудников...')
      const result = await staffService.getAll(undefined, undefined)
      console.log('[AssignStaffDialog] Загружено сотрудников:', result.length)
      return result
    }, // Без фильтров - загружаем всех
    enabled: open, // Загружаем только при открытии диалога
    staleTime: 0, // Данные считаются устаревшими сразу
    cacheTime: 0, // Не кэшируем
  })

  // Обновляем список сотрудников при открытии диалога
  useEffect(() => {
    if (open) {
      // Инвалидируем кэш и обновляем данные
      queryClient.invalidateQueries({ queryKey: ['staff'] })
      queryClient.invalidateQueries({ queryKey: ['staff', 'all'] })
      refetchStaff()
      // Сбрасываем выбранного сотрудника
      setSelectedStaffId('')
      setIsPrimary(false)
    }
  }, [open, queryClient, refetchStaff])

  const availableStaff = staff.filter(
    (s) => !room?.staff.some((rs) => rs.staffId === s.id)
  )

  const handleAssign = async () => {
    if (!room || !selectedStaffId) {
      console.warn('[AssignStaffDialog] Не выбран сотрудник или кабинет', { room, selectedStaffId })
      return
    }

    setLoading(true)
    try {
      console.log('[AssignStaffDialog] Назначение сотрудника', {
        roomId: room.id,
        staffId: selectedStaffId,
        isPrimary
      })
      await roomsService.assignStaff(room.id, selectedStaffId, { isPrimary })
      console.log('[AssignStaffDialog] Сотрудник успешно назначен')
      onSuccess()
    } catch (error: any) {
      console.error('[AssignStaffDialog] Ошибка при назначении сотрудника:', error)
      const errorMessage = error?.response?.data?.message || error?.message || 'Ошибка при назначении сотрудника'
      alert(`Ошибка при назначении сотрудника: ${errorMessage}`)
    } finally {
      setLoading(false)
    }
  }

  return (
    <Dialog open={open} onClose={onClose} maxWidth="sm" fullWidth>
      <DialogTitle>Назначить сотрудника кабинету</DialogTitle>
      <DialogContent>
        <Box sx={{ pt: 2 }}>
          {isLoadingStaff && (
            <Alert severity="info" sx={{ mb: 2 }}>
              Загрузка сотрудников...
            </Alert>
          )}
          {!isLoadingStaff && availableStaff.length === 0 && staff.length > 0 && (
            <Alert severity="info" sx={{ mb: 2 }}>
              Все сотрудники уже назначены этому кабинету
            </Alert>
          )}
          {!isLoadingStaff && staff.length === 0 && (
            <Alert severity="warning" sx={{ mb: 2 }}>
              Сотрудники не найдены. Убедитесь, что в системе есть сотрудники.
            </Alert>
          )}
          <Autocomplete
            options={availableStaff}
            getOptionLabel={(option) => option.fullName || `${option.lastName} ${option.firstName}`}
            value={availableStaff.find((s) => s.id === selectedStaffId) || null}
            onChange={(_, value) => {
              console.log('[AssignStaffDialog] Выбран сотрудник:', value)
              setSelectedStaffId(value?.id || '')
            }}
            renderInput={(params) => (
              <TextField {...params} label="Выберите сотрудника" required />
            )}
            sx={{ mb: 2 }}
            disabled={loading || staff.length === 0}
            loading={staff.length === 0 && open}
            noOptionsText={availableStaff.length === 0 ? "Нет доступных сотрудников" : "Сотрудники не найдены"}
          />
          <FormControlLabel
            control={
              <Checkbox
                checked={isPrimary}
                onChange={(e) => setIsPrimary(e.target.checked)}
              />
            }
            label="Основной сотрудник кабинета"
          />
        </Box>
      </DialogContent>
      <DialogActions>
        <Button onClick={onClose} disabled={loading}>Отмена</Button>
        <Button
          variant="contained"
          onClick={handleAssign}
          disabled={!selectedStaffId || loading || availableStaff.length === 0}
        >
          {loading ? 'Назначение...' : 'Назначить'}
        </Button>
      </DialogActions>
      {selectedStaffId && (
        <Box sx={{ p: 2, pt: 0 }}>
          <Typography variant="caption" color="text.secondary">
            Выбран сотрудник: {availableStaff.find(s => s.id === selectedStaffId)?.fullName || selectedStaffId}
          </Typography>
        </Box>
      )}
    </Dialog>
  )
}

// Диалог установки оборудования в кабинет
const InstallEquipmentDialog = ({
  open,
  onClose,
  room,
  onSuccess,
}: {
  open: boolean
  onClose: () => void
  room: RoomDto | null
  onSuccess: () => void
}) => {
  const [selectedEquipmentId, setSelectedEquipmentId] = useState<string>('')
  const [isPermanent, setIsPermanent] = useState(false)
  const [loading, setLoading] = useState(false)

  const { data: equipment = [] } = useQuery({
    queryKey: ['equipment'],
    queryFn: () => equipmentService.getAll({ isActive: true }),
  })

  const availableEquipment = equipment.filter(
    (e) => !room?.equipment.some((re) => re.equipmentId === e.id)
  )

  const handleInstall = async () => {
    if (!room || !selectedEquipmentId) return

    setLoading(true)
    try {
      await roomsService.installEquipment(room.id, selectedEquipmentId, { isPermanent })
      onSuccess()
    } catch (error) {
      console.error('Ошибка при установке оборудования:', error)
      alert('Ошибка при установке оборудования')
    } finally {
      setLoading(false)
    }
  }

  return (
    <Dialog open={open} onClose={onClose} maxWidth="sm" fullWidth>
      <DialogTitle>Установить оборудование в кабинет</DialogTitle>
      <DialogContent>
        <Box sx={{ pt: 2 }}>
          <Autocomplete
            options={availableEquipment}
            getOptionLabel={(option) => `${option.name}${option.model ? ` (${option.model})` : ''}`}
            value={availableEquipment.find((e) => e.id === selectedEquipmentId) || null}
            onChange={(_, value) => setSelectedEquipmentId(value?.id || '')}
            renderInput={(params) => (
              <TextField {...params} label="Выберите оборудование" required />
            )}
            sx={{ mb: 2 }}
          />
          <FormControlLabel
            control={
              <Checkbox
                checked={isPermanent}
                onChange={(e) => setIsPermanent(e.target.checked)}
              />
            }
            label="Постоянное оборудование"
          />
        </Box>
      </DialogContent>
      <DialogActions>
        <Button onClick={onClose}>Отмена</Button>
        <Button
          variant="contained"
          onClick={handleInstall}
          disabled={!selectedEquipmentId || loading}
        >
          Установить
        </Button>
      </DialogActions>
    </Dialog>
  )
}

export default RoomsPage

