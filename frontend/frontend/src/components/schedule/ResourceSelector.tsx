import { useState, useMemo } from 'react'
import {
  Box,
  Autocomplete,
  TextField,
  Chip,
  Typography,
  Paper,
  Stack,
  IconButton,
  Tooltip,
  Alert,
  Button,
  Dialog,
  DialogTitle,
  DialogContent,
  DialogActions,
  FormControlLabel,
  Checkbox,
} from '@mui/material'
import { ResourceType, ResourceAvailabilityStatus } from '@/services/resourcesSchedule.service'
import { ResourceDto } from '@/services/resources.service'
import AddIcon from '@mui/icons-material/Add'
import DeleteIcon from '@mui/icons-material/Delete'
import AutoAwesomeIcon from '@mui/icons-material/AutoAwesome'
import { resourcesScheduleService, ResourceAllocationRequestDto } from '@/services/resourcesSchedule.service'

interface ResourceSelectorProps {
  resources: ResourceDto[]
  selectedResources: SelectedResource[]
  onResourcesChange: (resources: SelectedResource[]) => void
  serviceId?: string
  preferredDateTime?: Date
  durationMinutes?: number
  onOptimize?: (optimized: any) => void
  disabled?: boolean
}

export interface SelectedResource {
  resourceId: string
  resourceName: string
  resourceType: ResourceType
  role: 'Primary' | 'Secondary' | 'Optional'
  startTime?: Date
  endTime?: Date
  notes?: string
}

const ResourceSelector: React.FC<ResourceSelectorProps> = ({
  resources,
  selectedResources,
  onResourcesChange,
  serviceId,
  preferredDateTime,
  durationMinutes = 30,
  onOptimize,
  disabled = false,
}) => {
  const [optimizeDialogOpen, setOptimizeDialogOpen] = useState(false)
  const [optimizing, setOptimizing] = useState(false)
  const [optimizeResult, setOptimizeResult] = useState<any>(null)

  // Группируем ресурсы по типам
  const resourcesByType = useMemo(() => {
    const grouped: Record<ResourceType, ResourceDto[]> = {
      [ResourceType.Staff]: [],
      [ResourceType.Room]: [],
      [ResourceType.Equipment]: [],
    }

    resources.forEach((resource) => {
      // Предполагаем, что тип ресурса соответствует ResourceType
      const type = (resource.type as any) as ResourceType
      if (grouped[type]) {
        grouped[type].push(resource)
      }
    })

    return grouped
  }, [resources])

  const getResourceTypeLabel = (type: ResourceType): string => {
    switch (type) {
      case ResourceType.Staff:
        return 'Сотрудник'
      case ResourceType.Room:
        return 'Кабинет'
      case ResourceType.Equipment:
        return 'Оборудование'
      default:
        return 'Неизвестно'
    }
  }

  const handleAddResource = (resource: ResourceDto) => {
    const newResource: SelectedResource = {
      resourceId: resource.id,
      resourceName: resource.name,
      resourceType: (resource.type as any) as ResourceType,
      role: 'Primary',
    }
    onResourcesChange([...selectedResources, newResource])
  }

  const handleRemoveResource = (resourceId: string) => {
    onResourcesChange(selectedResources.filter((r) => r.resourceId !== resourceId))
  }

  const handleRoleChange = (resourceId: string, role: 'Primary' | 'Secondary' | 'Optional') => {
    onResourcesChange(
      selectedResources.map((r) => (r.resourceId === resourceId ? { ...r, role } : r))
    )
  }

  const handleOptimize = async () => {
    if (!serviceId || !preferredDateTime) {
      return
    }

    setOptimizing(true)
    try {
      const requiredTypes = Array.from(
        new Set(selectedResources.map((r) => r.resourceType))
      ) as ResourceType[]

      const request: ResourceAllocationRequestDto = {
        serviceId,
        preferredDateTime: preferredDateTime.toISOString(),
        durationMinutes,
        requiredResourceTypes: requiredTypes,
        preferredResourceIds: selectedResources.map((r) => r.resourceId),
        searchRangeDays: 7,
        maxSuggestions: 5,
      }

      const result = await resourcesScheduleService.optimizeResourceAllocation(request)
      setOptimizeResult(result)
      if (onOptimize) {
        onOptimize(result)
      }
    } catch (error) {
      console.error('Ошибка оптимизации ресурсов:', error)
    } finally {
      setOptimizing(false)
    }
  }

  const availableResources = useMemo(() => {
    const selectedIds = new Set(selectedResources.map((r) => r.resourceId))
    return resources.filter((r) => !selectedIds.has(r.id) && r.isActive)
  }, [resources, selectedResources])

  return (
    <Box>
      <Stack direction="row" spacing={2} alignItems="center" sx={{ mb: 2 }}>
        <Typography variant="subtitle2">Выбранные ресурсы:</Typography>
        {serviceId && preferredDateTime && (
          <Tooltip title="Автоматически оптимизировать назначение ресурсов">
            <Button
              size="small"
              startIcon={<AutoAwesomeIcon />}
              onClick={() => setOptimizeDialogOpen(true)}
              disabled={disabled || !selectedResources.length}
            >
              Оптимизировать
            </Button>
          </Tooltip>
        )}
      </Stack>

      {selectedResources.length === 0 && (
        <Alert severity="info" sx={{ mb: 2 }}>
          Выберите ресурсы для назначения
        </Alert>
      )}

      {selectedResources.map((resource) => (
        <Paper key={resource.resourceId} sx={{ p: 2, mb: 1 }}>
          <Stack direction="row" spacing={2} alignItems="center">
            <Box sx={{ flex: 1 }}>
              <Typography variant="body2" fontWeight="medium">
                {resource.resourceName}
              </Typography>
              <Typography variant="caption" color="text.secondary">
                {getResourceTypeLabel(resource.resourceType)}
              </Typography>
            </Box>
            <TextField
              select
              size="small"
              value={resource.role}
              onChange={(e) =>
                handleRoleChange(
                  resource.resourceId,
                  e.target.value as 'Primary' | 'Secondary' | 'Optional'
                )
              }
              SelectProps={{
                native: true,
              }}
              sx={{ minWidth: 120 }}
              disabled={disabled}
            >
              <option value="Primary">Основной</option>
              <option value="Secondary">Вторичный</option>
              <option value="Optional">Опциональный</option>
            </TextField>
            <IconButton
              size="small"
              color="error"
              onClick={() => handleRemoveResource(resource.resourceId)}
              disabled={disabled}
            >
              <DeleteIcon />
            </IconButton>
          </Stack>
        </Paper>
      ))}

      <Autocomplete
        options={availableResources}
        getOptionLabel={(option) => option.name}
        renderInput={(params) => (
          <TextField
            {...params}
            label="Добавить ресурс"
            placeholder="Выберите ресурс..."
            size="small"
          />
        )}
        renderOption={(props, option) => (
          <Box component="li" {...props}>
            <Stack direction="row" spacing={1} alignItems="center" sx={{ width: '100%' }}>
              <Typography variant="body2">{option.name}</Typography>
              <Chip
                label={getResourceTypeLabel((option.type as any) as ResourceType)}
                size="small"
                variant="outlined"
              />
              {option.status && (
                <Chip
                  label={option.status}
                  size="small"
                  color={option.status === 'Available' ? 'success' : 'default'}
                />
              )}
            </Stack>
          </Box>
        )}
        onChange={(_, value) => {
          if (value) {
            handleAddResource(value)
          }
        }}
        disabled={disabled}
      />

      {/* Диалог оптимизации */}
      <Dialog open={optimizeDialogOpen} onClose={() => setOptimizeDialogOpen(false)} maxWidth="md">
        <DialogTitle>Оптимизация назначения ресурсов</DialogTitle>
        <DialogContent>
          {optimizing ? (
            <Box sx={{ p: 3, textAlign: 'center' }}>
              <Typography>Оптимизация ресурсов...</Typography>
            </Box>
          ) : optimizeResult ? (
            <Box>
              <Alert severity="success" sx={{ mb: 2 }}>
                Найдено оптимальное решение (оценка: {optimizeResult.qualityScore}/100)
              </Alert>
              <Typography variant="subtitle2" gutterBottom>
                Рекомендуемое время:
              </Typography>
              <Typography variant="body2" sx={{ mb: 2 }}>
                {new Date(optimizeResult.recommendedDateTime).toLocaleString('ru-RU')}
              </Typography>
              <Typography variant="subtitle2" gutterBottom>
                Причины:
              </Typography>
              <ul>
                {optimizeResult.reasons.map((reason: string, index: number) => (
                  <li key={index}>
                    <Typography variant="body2">{reason}</Typography>
                  </li>
                ))}
              </ul>
              {optimizeResult.alternatives && optimizeResult.alternatives.length > 0 && (
                <Box sx={{ mt: 2 }}>
                  <Typography variant="subtitle2" gutterBottom>
                    Альтернативные варианты:
                  </Typography>
                  {optimizeResult.alternatives.map((alt: any, index: number) => (
                    <Paper key={index} sx={{ p: 1, mb: 1 }}>
                      <Typography variant="body2">
                        {new Date(alt.recommendedDateTime).toLocaleString('ru-RU')} (оценка:{' '}
                        {alt.qualityScore})
                      </Typography>
                    </Paper>
                  ))}
                </Box>
              )}
            </Box>
          ) : (
            <Box>
              <Typography variant="body2" sx={{ mb: 2 }}>
                Автоматически найдет оптимальное время и ресурсы для назначения.
              </Typography>
              <FormControlLabel
                control={<Checkbox defaultChecked />}
                label="Использовать предпочтительные ресурсы"
              />
            </Box>
          )}
        </DialogContent>
        <DialogActions>
          <Button onClick={() => setOptimizeDialogOpen(false)}>Отмена</Button>
          {!optimizeResult && (
            <Button onClick={handleOptimize} variant="contained" disabled={optimizing}>
              Оптимизировать
            </Button>
          )}
          {optimizeResult && (
            <Button
              onClick={() => {
                if (onOptimize) {
                  onOptimize(optimizeResult)
                }
                setOptimizeDialogOpen(false)
              }}
              variant="contained"
            >
              Применить
            </Button>
          )}
        </DialogActions>
      </Dialog>
    </Box>
  )
}

export default ResourceSelector

import {
  Box,
  Autocomplete,
  TextField,
  Chip,
  Typography,
  Paper,
  Stack,
  IconButton,
  Tooltip,
  Alert,
  Button,
  Dialog,
  DialogTitle,
  DialogContent,
  DialogActions,
  FormControlLabel,
  Checkbox,
} from '@mui/material'
import { ResourceType, ResourceAvailabilityStatus } from '@/services/resourcesSchedule.service'
import { ResourceDto } from '@/services/resources.service'
import AddIcon from '@mui/icons-material/Add'
import DeleteIcon from '@mui/icons-material/Delete'
import AutoAwesomeIcon from '@mui/icons-material/AutoAwesome'
import { resourcesScheduleService, ResourceAllocationRequestDto } from '@/services/resourcesSchedule.service'

interface ResourceSelectorProps {
  resources: ResourceDto[]
  selectedResources: SelectedResource[]
  onResourcesChange: (resources: SelectedResource[]) => void
  serviceId?: string
  preferredDateTime?: Date
  durationMinutes?: number
  onOptimize?: (optimized: any) => void
  disabled?: boolean
}

export interface SelectedResource {
  resourceId: string
  resourceName: string
  resourceType: ResourceType
  role: 'Primary' | 'Secondary' | 'Optional'
  startTime?: Date
  endTime?: Date
  notes?: string
}

const ResourceSelector: React.FC<ResourceSelectorProps> = ({
  resources,
  selectedResources,
  onResourcesChange,
  serviceId,
  preferredDateTime,
  durationMinutes = 30,
  onOptimize,
  disabled = false,
}) => {
  const [optimizeDialogOpen, setOptimizeDialogOpen] = useState(false)
  const [optimizing, setOptimizing] = useState(false)
  const [optimizeResult, setOptimizeResult] = useState<any>(null)

  // Группируем ресурсы по типам
  const resourcesByType = useMemo(() => {
    const grouped: Record<ResourceType, ResourceDto[]> = {
      [ResourceType.Staff]: [],
      [ResourceType.Room]: [],
      [ResourceType.Equipment]: [],
    }

    resources.forEach((resource) => {
      // Предполагаем, что тип ресурса соответствует ResourceType
      const type = (resource.type as any) as ResourceType
      if (grouped[type]) {
        grouped[type].push(resource)
      }
    })

    return grouped
  }, [resources])

  const getResourceTypeLabel = (type: ResourceType): string => {
    switch (type) {
      case ResourceType.Staff:
        return 'Сотрудник'
      case ResourceType.Room:
        return 'Кабинет'
      case ResourceType.Equipment:
        return 'Оборудование'
      default:
        return 'Неизвестно'
    }
  }

  const handleAddResource = (resource: ResourceDto) => {
    const newResource: SelectedResource = {
      resourceId: resource.id,
      resourceName: resource.name,
      resourceType: (resource.type as any) as ResourceType,
      role: 'Primary',
    }
    onResourcesChange([...selectedResources, newResource])
  }

  const handleRemoveResource = (resourceId: string) => {
    onResourcesChange(selectedResources.filter((r) => r.resourceId !== resourceId))
  }

  const handleRoleChange = (resourceId: string, role: 'Primary' | 'Secondary' | 'Optional') => {
    onResourcesChange(
      selectedResources.map((r) => (r.resourceId === resourceId ? { ...r, role } : r))
    )
  }

  const handleOptimize = async () => {
    if (!serviceId || !preferredDateTime) {
      return
    }

    setOptimizing(true)
    try {
      const requiredTypes = Array.from(
        new Set(selectedResources.map((r) => r.resourceType))
      ) as ResourceType[]

      const request: ResourceAllocationRequestDto = {
        serviceId,
        preferredDateTime: preferredDateTime.toISOString(),
        durationMinutes,
        requiredResourceTypes: requiredTypes,
        preferredResourceIds: selectedResources.map((r) => r.resourceId),
        searchRangeDays: 7,
        maxSuggestions: 5,
      }

      const result = await resourcesScheduleService.optimizeResourceAllocation(request)
      setOptimizeResult(result)
      if (onOptimize) {
        onOptimize(result)
      }
    } catch (error) {
      console.error('Ошибка оптимизации ресурсов:', error)
    } finally {
      setOptimizing(false)
    }
  }

  const availableResources = useMemo(() => {
    const selectedIds = new Set(selectedResources.map((r) => r.resourceId))
    return resources.filter((r) => !selectedIds.has(r.id) && r.isActive)
  }, [resources, selectedResources])

  return (
    <Box>
      <Stack direction="row" spacing={2} alignItems="center" sx={{ mb: 2 }}>
        <Typography variant="subtitle2">Выбранные ресурсы:</Typography>
        {serviceId && preferredDateTime && (
          <Tooltip title="Автоматически оптимизировать назначение ресурсов">
            <Button
              size="small"
              startIcon={<AutoAwesomeIcon />}
              onClick={() => setOptimizeDialogOpen(true)}
              disabled={disabled || !selectedResources.length}
            >
              Оптимизировать
            </Button>
          </Tooltip>
        )}
      </Stack>

      {selectedResources.length === 0 && (
        <Alert severity="info" sx={{ mb: 2 }}>
          Выберите ресурсы для назначения
        </Alert>
      )}

      {selectedResources.map((resource) => (
        <Paper key={resource.resourceId} sx={{ p: 2, mb: 1 }}>
          <Stack direction="row" spacing={2} alignItems="center">
            <Box sx={{ flex: 1 }}>
              <Typography variant="body2" fontWeight="medium">
                {resource.resourceName}
              </Typography>
              <Typography variant="caption" color="text.secondary">
                {getResourceTypeLabel(resource.resourceType)}
              </Typography>
            </Box>
            <TextField
              select
              size="small"
              value={resource.role}
              onChange={(e) =>
                handleRoleChange(
                  resource.resourceId,
                  e.target.value as 'Primary' | 'Secondary' | 'Optional'
                )
              }
              SelectProps={{
                native: true,
              }}
              sx={{ minWidth: 120 }}
              disabled={disabled}
            >
              <option value="Primary">Основной</option>
              <option value="Secondary">Вторичный</option>
              <option value="Optional">Опциональный</option>
            </TextField>
            <IconButton
              size="small"
              color="error"
              onClick={() => handleRemoveResource(resource.resourceId)}
              disabled={disabled}
            >
              <DeleteIcon />
            </IconButton>
          </Stack>
        </Paper>
      ))}

      <Autocomplete
        options={availableResources}
        getOptionLabel={(option) => option.name}
        renderInput={(params) => (
          <TextField
            {...params}
            label="Добавить ресурс"
            placeholder="Выберите ресурс..."
            size="small"
          />
        )}
        renderOption={(props, option) => (
          <Box component="li" {...props}>
            <Stack direction="row" spacing={1} alignItems="center" sx={{ width: '100%' }}>
              <Typography variant="body2">{option.name}</Typography>
              <Chip
                label={getResourceTypeLabel((option.type as any) as ResourceType)}
                size="small"
                variant="outlined"
              />
              {option.status && (
                <Chip
                  label={option.status}
                  size="small"
                  color={option.status === 'Available' ? 'success' : 'default'}
                />
              )}
            </Stack>
          </Box>
        )}
        onChange={(_, value) => {
          if (value) {
            handleAddResource(value)
          }
        }}
        disabled={disabled}
      />

      {/* Диалог оптимизации */}
      <Dialog open={optimizeDialogOpen} onClose={() => setOptimizeDialogOpen(false)} maxWidth="md">
        <DialogTitle>Оптимизация назначения ресурсов</DialogTitle>
        <DialogContent>
          {optimizing ? (
            <Box sx={{ p: 3, textAlign: 'center' }}>
              <Typography>Оптимизация ресурсов...</Typography>
            </Box>
          ) : optimizeResult ? (
            <Box>
              <Alert severity="success" sx={{ mb: 2 }}>
                Найдено оптимальное решение (оценка: {optimizeResult.qualityScore}/100)
              </Alert>
              <Typography variant="subtitle2" gutterBottom>
                Рекомендуемое время:
              </Typography>
              <Typography variant="body2" sx={{ mb: 2 }}>
                {new Date(optimizeResult.recommendedDateTime).toLocaleString('ru-RU')}
              </Typography>
              <Typography variant="subtitle2" gutterBottom>
                Причины:
              </Typography>
              <ul>
                {optimizeResult.reasons.map((reason: string, index: number) => (
                  <li key={index}>
                    <Typography variant="body2">{reason}</Typography>
                  </li>
                ))}
              </ul>
              {optimizeResult.alternatives && optimizeResult.alternatives.length > 0 && (
                <Box sx={{ mt: 2 }}>
                  <Typography variant="subtitle2" gutterBottom>
                    Альтернативные варианты:
                  </Typography>
                  {optimizeResult.alternatives.map((alt: any, index: number) => (
                    <Paper key={index} sx={{ p: 1, mb: 1 }}>
                      <Typography variant="body2">
                        {new Date(alt.recommendedDateTime).toLocaleString('ru-RU')} (оценка:{' '}
                        {alt.qualityScore})
                      </Typography>
                    </Paper>
                  ))}
                </Box>
              )}
            </Box>
          ) : (
            <Box>
              <Typography variant="body2" sx={{ mb: 2 }}>
                Автоматически найдет оптимальное время и ресурсы для назначения.
              </Typography>
              <FormControlLabel
                control={<Checkbox defaultChecked />}
                label="Использовать предпочтительные ресурсы"
              />
            </Box>
          )}
        </DialogContent>
        <DialogActions>
          <Button onClick={() => setOptimizeDialogOpen(false)}>Отмена</Button>
          {!optimizeResult && (
            <Button onClick={handleOptimize} variant="contained" disabled={optimizing}>
              Оптимизировать
            </Button>
          )}
          {optimizeResult && (
            <Button
              onClick={() => {
                if (onOptimize) {
                  onOptimize(optimizeResult)
                }
                setOptimizeDialogOpen(false)
              }}
              variant="contained"
            >
              Применить
            </Button>
          )}
        </DialogActions>
      </Dialog>
    </Box>
  )
}

export default ResourceSelector

