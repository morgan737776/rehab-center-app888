import { useState } from 'react'
import {
  Box,
  Typography,
  Card,
  CardContent,
  Table,
  TableBody,
  TableCell,
  TableContainer,
  TableHead,
  TableRow,
  Paper,
  Chip,
  IconButton,
  Button,
  Dialog,
  DialogTitle,
  DialogContent,
  DialogActions,
  TextField,
  Switch,
  FormControlLabel,
  MenuItem,
  Select,
  FormControl,
  InputLabel,
  Stack,
  Alert,
  Tooltip,
  alpha,
  useTheme,
} from '@mui/material'
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query'
import { featureFlagsService, FeatureFlag, CreateFeatureFlagDto, UpdateFeatureFlagDto } from '@/services/featureFlags.service'
import { LoadingSpinner } from '../common/LoadingSpinner'
import AddIcon from '@mui/icons-material/Add'
import EditIcon from '@mui/icons-material/Edit'
import DeleteIcon from '@mui/icons-material/Delete'
import PowerSettingsNewIcon from '@mui/icons-material/PowerSettingsNew'
import PowerOffIcon from '@mui/icons-material/PowerOff'
import RefreshIcon from '@mui/icons-material/Refresh'

const FEATURE_FLAG_TYPES = [
  { value: 0, label: 'Глобальный' },
  { value: 1, label: 'Для пользователей' },
  { value: 2, label: 'Для регионов' },
  { value: 3, label: 'Для ролей' },
  { value: 4, label: 'Процентный (Canary)' },
]

export const FeatureFlagsTab = () => {
  const theme = useTheme()
  const queryClient = useQueryClient()
  const [createDialogOpen, setCreateDialogOpen] = useState(false)
  const [editDialogOpen, setEditDialogOpen] = useState(false)
  const [selectedFlag, setSelectedFlag] = useState<FeatureFlag | null>(null)
  const [formData, setFormData] = useState<CreateFeatureFlagDto>({
    name: '',
    description: '',
    isEnabled: false,
    type: 0,
    priority: 0,
  })

  const { data: flags, isLoading, error } = useQuery({
    queryKey: ['featureFlags'],
    queryFn: () => featureFlagsService.getAll(),
  })

  const createMutation = useMutation({
    mutationFn: (dto: CreateFeatureFlagDto) => featureFlagsService.create(dto),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['featureFlags'] })
      setCreateDialogOpen(false)
      setFormData({ name: '', description: '', isEnabled: false, type: 0, priority: 0 })
    },
  })

  const updateMutation = useMutation({
    mutationFn: ({ name, dto }: { name: string; dto: UpdateFeatureFlagDto }) =>
      featureFlagsService.update(name, dto),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['featureFlags'] })
      setEditDialogOpen(false)
      setSelectedFlag(null)
    },
  })

  const enableMutation = useMutation({
    mutationFn: (name: string) => featureFlagsService.enable(name),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['featureFlags'] })
    },
  })

  const disableMutation = useMutation({
    mutationFn: (name: string) => featureFlagsService.disable(name),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['featureFlags'] })
    },
  })

  const deleteMutation = useMutation({
    mutationFn: (name: string) => featureFlagsService.delete(name),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['featureFlags'] })
    },
  })

  const handleCreate = () => {
    createMutation.mutate(formData)
  }

  const handleEdit = (flag: FeatureFlag) => {
    setSelectedFlag(flag)
    setFormData({
      description: flag.description || '',
      isEnabled: flag.isEnabled,
      type: flag.type,
      priority: flag.priority,
      percentage: flag.percentage,
      startDate: flag.startDate,
      endDate: flag.endDate,
    })
    setEditDialogOpen(true)
  }

  const handleUpdate = () => {
    if (!selectedFlag) return
    updateMutation.mutate({ name: selectedFlag.name, dto: formData as UpdateFeatureFlagDto })
  }

  const handleEnable = (name: string) => {
    enableMutation.mutate(name)
  }

  const handleDisable = (name: string) => {
    disableMutation.mutate(name)
  }

  const handleDelete = (name: string) => {
    if (confirm(`Вы уверены, что хотите удалить флаг "${name}"?`)) {
      deleteMutation.mutate(name)
    }
  }

  if (isLoading) return <LoadingSpinner />
  if (error) return <Alert severity="error">Ошибка загрузки Feature Flags</Alert>

  return (
    <Box>
      <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', mb: 3 }}>
        <Typography variant="h5" sx={{ fontWeight: 700 }}>
          Feature Flags
        </Typography>
        <Stack direction="row" spacing={2}>
          <Button
            variant="contained"
            startIcon={<AddIcon />}
            onClick={() => {
              setFormData({ name: '', description: '', isEnabled: false, type: 0, priority: 0 })
              setCreateDialogOpen(true)
            }}
          >
            Создать флаг
          </Button>
          <IconButton onClick={() => queryClient.invalidateQueries({ queryKey: ['featureFlags'] })}>
            <RefreshIcon />
          </IconButton>
        </Stack>
      </Box>

      <TableContainer component={Paper}>
        <Table>
          <TableHead>
            <TableRow>
              <TableCell>Имя</TableCell>
              <TableCell>Описание</TableCell>
              <TableCell>Тип</TableCell>
              <TableCell>Статус</TableCell>
              <TableCell>Приоритет</TableCell>
              <TableCell align="right">Действия</TableCell>
            </TableRow>
          </TableHead>
          <TableBody>
            {flags?.map((flag) => (
              <TableRow key={flag.id}>
                <TableCell>
                  <Typography variant="body2" sx={{ fontWeight: 600 }}>
                    {flag.name}
                  </Typography>
                </TableCell>
                <TableCell>
                  <Typography variant="body2" color="text.secondary">
                    {flag.description || '-'}
                  </Typography>
                </TableCell>
                <TableCell>
                  <Chip
                    label={FEATURE_FLAG_TYPES.find((t) => t.value === flag.type)?.label || 'Неизвестно'}
                    size="small"
                    color="default"
                  />
                </TableCell>
                <TableCell>
                  <Chip
                    label={flag.isEnabled ? 'Включен' : 'Выключен'}
                    size="small"
                    color={flag.isEnabled ? 'success' : 'default'}
                  />
                </TableCell>
                <TableCell>{flag.priority}</TableCell>
                <TableCell align="right">
                  <Stack direction="row" spacing={1} justifyContent="flex-end">
                    <Tooltip title="Редактировать">
                      <IconButton size="small" onClick={() => handleEdit(flag)}>
                        <EditIcon fontSize="small" />
                      </IconButton>
                    </Tooltip>
                    {flag.isEnabled ? (
                      <Tooltip title="Выключить">
                        <IconButton size="small" color="warning" onClick={() => handleDisable(flag.name)}>
                          <PowerOffIcon fontSize="small" />
                        </IconButton>
                      </Tooltip>
                    ) : (
                      <Tooltip title="Включить">
                        <IconButton size="small" color="success" onClick={() => handleEnable(flag.name)}>
                          <PowerSettingsNewIcon fontSize="small" />
                        </IconButton>
                      </Tooltip>
                    )}
                    <Tooltip title="Удалить">
                      <IconButton size="small" color="error" onClick={() => handleDelete(flag.name)}>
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

      {/* Create Dialog */}
      <Dialog open={createDialogOpen} onClose={() => setCreateDialogOpen(false)} maxWidth="sm" fullWidth>
        <DialogTitle>Создать Feature Flag</DialogTitle>
        <DialogContent>
          <Stack spacing={2} sx={{ mt: 1 }}>
            <TextField
              label="Имя флага"
              value={formData.name}
              onChange={(e) => setFormData({ ...formData, name: e.target.value })}
              required
              fullWidth
            />
            <TextField
              label="Описание"
              value={formData.description}
              onChange={(e) => setFormData({ ...formData, description: e.target.value })}
              multiline
              rows={2}
              fullWidth
            />
            <FormControl fullWidth>
              <InputLabel>Тип</InputLabel>
              <Select
                value={formData.type}
                label="Тип"
                onChange={(e) => setFormData({ ...formData, type: Number(e.target.value) })}
              >
                {FEATURE_FLAG_TYPES.map((type) => (
                  <MenuItem key={type.value} value={type.value}>
                    {type.label}
                  </MenuItem>
                ))}
              </Select>
            </FormControl>
            <TextField
              label="Приоритет"
              type="number"
              value={formData.priority}
              onChange={(e) => setFormData({ ...formData, priority: Number(e.target.value) })}
              fullWidth
            />
            {formData.type === 4 && (
              <TextField
                label="Процент (0-100)"
                type="number"
                value={formData.percentage || 0}
                onChange={(e) => setFormData({ ...formData, percentage: Number(e.target.value) })}
                fullWidth
                inputProps={{ min: 0, max: 100 }}
              />
            )}
            <FormControlLabel
              control={
                <Switch
                  checked={formData.isEnabled || false}
                  onChange={(e) => setFormData({ ...formData, isEnabled: e.target.checked })}
                />
              }
              label="Включен"
            />
          </Stack>
        </DialogContent>
        <DialogActions>
          <Button onClick={() => setCreateDialogOpen(false)}>Отмена</Button>
          <Button variant="contained" onClick={handleCreate} disabled={!formData.name || createMutation.isPending}>
            Создать
          </Button>
        </DialogActions>
      </Dialog>

      {/* Edit Dialog */}
      <Dialog open={editDialogOpen} onClose={() => setEditDialogOpen(false)} maxWidth="sm" fullWidth>
        <DialogTitle>Редактировать Feature Flag: {selectedFlag?.name}</DialogTitle>
        <DialogContent>
          <Stack spacing={2} sx={{ mt: 1 }}>
            <TextField
              label="Описание"
              value={formData.description}
              onChange={(e) => setFormData({ ...formData, description: e.target.value })}
              multiline
              rows={2}
              fullWidth
            />
            <FormControl fullWidth>
              <InputLabel>Тип</InputLabel>
              <Select
                value={formData.type}
                label="Тип"
                onChange={(e) => setFormData({ ...formData, type: Number(e.target.value) })}
              >
                {FEATURE_FLAG_TYPES.map((type) => (
                  <MenuItem key={type.value} value={type.value}>
                    {type.label}
                  </MenuItem>
                ))}
              </Select>
            </FormControl>
            <TextField
              label="Приоритет"
              type="number"
              value={formData.priority}
              onChange={(e) => setFormData({ ...formData, priority: Number(e.target.value) })}
              fullWidth
            />
            {formData.type === 4 && (
              <TextField
                label="Процент (0-100)"
                type="number"
                value={formData.percentage || 0}
                onChange={(e) => setFormData({ ...formData, percentage: Number(e.target.value) })}
                fullWidth
                inputProps={{ min: 0, max: 100 }}
              />
            )}
            <FormControlLabel
              control={
                <Switch
                  checked={formData.isEnabled || false}
                  onChange={(e) => setFormData({ ...formData, isEnabled: e.target.checked })}
                />
              }
              label="Включен"
            />
          </Stack>
        </DialogContent>
        <DialogActions>
          <Button onClick={() => setEditDialogOpen(false)}>Отмена</Button>
          <Button variant="contained" onClick={handleUpdate} disabled={updateMutation.isPending}>
            Сохранить
          </Button>
        </DialogActions>
      </Dialog>
    </Box>
  )
}


