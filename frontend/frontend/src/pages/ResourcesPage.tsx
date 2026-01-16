import React, { useState, useEffect } from 'react'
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
  Dialog,
  DialogTitle,
  DialogContent,
  DialogActions,
  Skeleton,
} from '@mui/material'
import { useQuery, useQueryClient } from '@tanstack/react-query'
import { resourcesService, ResourceDto, CreateResourceDto } from '@/services/resources.service'
import { LoadingSpinner } from '@/components/common/LoadingSpinner'
import { TableSkeleton } from '@/components/common/TableSkeleton'
import { EmptyState } from '@/components/common/EmptyState'
import AddIcon from '@mui/icons-material/Add'
import EditIcon from '@mui/icons-material/Edit'
import DeleteIcon from '@mui/icons-material/Delete'
import MeetingRoomIcon from '@mui/icons-material/MeetingRoom'

const ResourcesPage = () => {
  const queryClient = useQueryClient()
  const [formOpen, setFormOpen] = useState(false)
  const [editingResource, setEditingResource] = useState<ResourceDto | null>(null)
  const [typeFilter, setTypeFilter] = useState<string>('')

  const { data: resources, isLoading, error } = useQuery({
    queryKey: ['resources', typeFilter],
    queryFn: () => resourcesService.getAll(typeFilter || undefined),
  })

  const filteredResources = resources?.filter((r) => !typeFilter || r.type === typeFilter)

  const handleCreate = () => {
    setEditingResource(null)
    setFormOpen(true)
  }

  const handleEdit = (resource: ResourceDto) => {
    setEditingResource(resource)
    setFormOpen(true)
  }

  const handleDelete = async (id: string) => {
    if (window.confirm('Вы уверены, что хотите удалить этот ресурс?')) {
      await resourcesService.delete(id)
      queryClient.invalidateQueries({ queryKey: ['resources'] })
    }
  }

  const handleFormSuccess = () => {
    queryClient.invalidateQueries({ queryKey: ['resources'] })
  }

  if (isLoading) {
    return (
      <Box>
        <Box sx={{ mb: 3 }}>
          <Skeleton variant="rectangular" width={200} height={40} sx={{ borderRadius: 2, mb: 2 }} />
          <TableSkeleton rows={10} columns={6} />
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

  // Статистика
  const totalResources = resources?.length || 0
  const availableResources = resources?.filter((r) => r.isActive && (r.availableCount || 0) > 0).length || 0
  const occupiedResources = resources?.filter((r) => (r.occupiedCount || 0) > 0).length || 0

  return (
    <Box>
      <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', mb: 3 }}>
        <Typography variant="h4">
          Ресурсы
        </Typography>
        <Button variant="contained" startIcon={<AddIcon />} onClick={handleCreate}>
          Добавить ресурс
        </Button>
      </Box>

      {/* Статистика */}
      <Grid container spacing={3} sx={{ mb: 3 }}>
        <Grid item xs={12} sm={4}>
          <Card>
            <CardContent>
              <Typography variant="h6" color="text.secondary">
                Всего ресурсов
              </Typography>
              <Typography variant="h4">{totalResources}</Typography>
            </CardContent>
          </Card>
        </Grid>
        <Grid item xs={12} sm={4}>
          <Card>
            <CardContent>
              <Typography variant="h6" color="text.secondary">
                Доступно
              </Typography>
              <Typography variant="h4" color="success.main">
                {availableResources}
              </Typography>
            </CardContent>
          </Card>
        </Grid>
        <Grid item xs={12} sm={4}>
          <Card>
            <CardContent>
              <Typography variant="h6" color="text.secondary">
                Занято
              </Typography>
              <Typography variant="h4" color="warning.main">
                {occupiedResources}
              </Typography>
            </CardContent>
          </Card>
        </Grid>
      </Grid>

      {/* Фильтры */}
      <Box sx={{ mb: 2 }}>
        <TextField
          select
          label="Тип ресурса"
          value={typeFilter}
          onChange={(e) => setTypeFilter(e.target.value)}
          sx={{ minWidth: 200 }}
        >
          <MenuItem value="">Все типы</MenuItem>
          <MenuItem value="Кабинет">Кабинет</MenuItem>
          <MenuItem value="Оборудование">Оборудование</MenuItem>
          <MenuItem value="Транспорт">Транспорт</MenuItem>
          <MenuItem value="Другое">Другое</MenuItem>
        </TextField>
      </Box>

      {filteredResources && filteredResources.length > 0 ? (
        <TableContainer component={Paper}>
          <Table>
            <TableHead>
              <TableRow>
                <TableCell>Название</TableCell>
                <TableCell>Тип</TableCell>
                <TableCell>Вместимость</TableCell>
                <TableCell>Занято/Доступно</TableCell>
                <TableCell>Местоположение</TableCell>
                <TableCell>Статус</TableCell>
                <TableCell>Действия</TableCell>
              </TableRow>
            </TableHead>
            <TableBody>
              {filteredResources.map((resource) => (
                <TableRow key={resource.id} hover>
                  <TableCell>
                    <Box sx={{ display: 'flex', alignItems: 'center', gap: 1 }}>
                      <MeetingRoomIcon color="action" />
                      {resource.name}
                    </Box>
                  </TableCell>
                  <TableCell>{resource.type}</TableCell>
                  <TableCell>{resource.capacity}</TableCell>
                  <TableCell>
                    <Chip
                      label={`${resource.occupiedCount || 0}/${resource.capacity}`}
                      color={
                        (resource.occupiedCount || 0) === resource.capacity
                          ? 'error'
                          : (resource.occupiedCount || 0) > 0
                          ? 'warning'
                          : 'success'
                      }
                      size="small"
                    />
                  </TableCell>
                  <TableCell>{resource.location || '-'}</TableCell>
                  <TableCell>
                    <Chip
                      label={resource.status}
                      color={
                        resource.status === 'Available'
                          ? 'success'
                          : resource.status === 'Occupied'
                          ? 'error'
                          : 'default'
                      }
                      size="small"
                    />
                  </TableCell>
                  <TableCell>
                    <Box sx={{ display: 'flex', gap: 1 }}>
                      <IconButton size="small" onClick={() => handleEdit(resource)}>
                        <EditIcon fontSize="small" />
                      </IconButton>
                      <IconButton size="small" onClick={() => handleDelete(resource.id)}>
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
        <Paper sx={{ mt: 2, overflow: 'hidden' }}>
          <EmptyState
            illustrationType="resources"
            title={typeFilter ? 'Ресурсы не найдены' : 'Нет ресурсов'}
            description={
              typeFilter
                ? 'Попробуйте изменить параметры фильтрации'
                : 'Начните работу, добавив первый ресурс в систему'
            }
            action={
              typeFilter ? (
                <Button variant="outlined" onClick={() => setTypeFilter('')}>
                  Сбросить фильтр
                </Button>
              ) : (
                <Button variant="contained" startIcon={<AddIcon />} onClick={handleCreate}>
                  Добавить ресурс
                </Button>
              )
            }
            size="medium"
          />
        </Paper>
      )}

      <ResourceForm
        open={formOpen}
        onClose={() => {
          setFormOpen(false)
          setEditingResource(null)
        }}
        onSuccess={handleFormSuccess}
        resource={editingResource}
      />
    </Box>
  )
}

interface ResourceFormProps {
  open: boolean
  onClose: () => void
  onSuccess: () => void
  resource: ResourceDto | null
}

const ResourceForm = ({ open, onClose, onSuccess, resource }: ResourceFormProps) => {
  const [formData, setFormData] = useState<CreateResourceDto>({
    name: '',
    type: 'Кабинет',
    capacity: 1,
    status: 'Available',
    location: '',
    description: '',
  })
  const [loading, setLoading] = useState(false)
  const [error, setError] = useState<string | null>(null)

  React.useEffect(() => {
    if (resource) {
      setFormData({
        name: resource.name,
        type: resource.type,
        capacity: resource.capacity,
        status: resource.status,
        location: resource.location || '',
        description: resource.description || '',
      })
    } else {
      setFormData({
        name: '',
        type: 'Кабинет',
        capacity: 1,
        status: 'Available',
        location: '',
        description: '',
      })
    }
    setError(null)
  }, [resource, open])

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault()
    setLoading(true)
    setError(null)

    try {
      if (resource) {
        await resourcesService.update(resource.id, formData)
      } else {
        await resourcesService.create(formData)
      }
      onSuccess()
      onClose()
    } catch (err: any) {
      setError(err.response?.data?.message || err.message || 'Ошибка при сохранении')
    } finally {
      setLoading(false)
    }
  }

  return (
    <Dialog open={open} onClose={onClose} maxWidth="sm" fullWidth>
      <form onSubmit={handleSubmit}>
        <DialogTitle>{resource ? 'Редактировать ресурс' : 'Добавить ресурс'}</DialogTitle>
        <DialogContent dividers>
          {error && (
            <Alert severity="error" sx={{ mb: 2 }}>
              {error}
            </Alert>
          )}

          <Grid container spacing={2} sx={{ mt: 1 }}>
            <Grid item xs={12}>
              <TextField
                fullWidth
                required
                label="Название"
                value={formData.name}
                onChange={(e) => setFormData((prev) => ({ ...prev, name: e.target.value }))}
              />
            </Grid>
            <Grid item xs={12} sm={6}>
              <TextField
                fullWidth
                required
                select
                label="Тип"
                value={formData.type}
                onChange={(e) => setFormData((prev) => ({ ...prev, type: e.target.value }))}
              >
                <MenuItem value="Кабинет">Кабинет</MenuItem>
                <MenuItem value="Оборудование">Оборудование</MenuItem>
                <MenuItem value="Транспорт">Транспорт</MenuItem>
                <MenuItem value="Другое">Другое</MenuItem>
              </TextField>
            </Grid>
            <Grid item xs={12} sm={6}>
              <TextField
                fullWidth
                required
                type="number"
                label="Вместимость"
                value={formData.capacity}
                onChange={(e) =>
                  setFormData((prev) => ({ ...prev, capacity: parseInt(e.target.value) || 1 }))
                }
              />
            </Grid>
            <Grid item xs={12} sm={6}>
              <TextField
                fullWidth
                required
                select
                label="Статус"
                value={formData.status}
                onChange={(e) => setFormData((prev) => ({ ...prev, status: e.target.value }))}
              >
                <MenuItem value="Available">Доступен</MenuItem>
                <MenuItem value="Occupied">Занят</MenuItem>
                <MenuItem value="Maintenance">На обслуживании</MenuItem>
                <MenuItem value="Reserved">Зарезервирован</MenuItem>
              </TextField>
            </Grid>
            <Grid item xs={12} sm={6}>
              <TextField
                fullWidth
                label="Местоположение"
                value={formData.location}
                onChange={(e) => setFormData((prev) => ({ ...prev, location: e.target.value }))}
              />
            </Grid>
            <Grid item xs={12}>
              <TextField
                fullWidth
                label="Описание"
                multiline
                rows={3}
                value={formData.description}
                onChange={(e) => setFormData((prev) => ({ ...prev, description: e.target.value }))}
              />
            </Grid>
          </Grid>
        </DialogContent>
        <DialogActions>
          <Button onClick={onClose} disabled={loading}>
            Отмена
          </Button>
          <Button type="submit" variant="contained" disabled={loading}>
            {loading ? 'Сохранение...' : 'Сохранить'}
          </Button>
        </DialogActions>
      </form>
    </Dialog>
  )
}

export default ResourcesPage
