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
  Alert,
  Chip,
  Switch,
  Dialog,
  DialogTitle,
  DialogContent,
  DialogActions,
  Autocomplete,
  TextField,
  Checkbox,
  CircularProgress,
} from '@mui/material'
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query'
import { servicesService, ServiceCategory, StaffServiceDto } from '@/services/services.service'
import { LoadingSpinner } from '@/components/common/LoadingSpinner'
import AddIcon from '@mui/icons-material/Add'
import MedicalServicesIcon from '@mui/icons-material/MedicalServices'

interface StaffServicesTabProps {
  staffId: string
}

export const StaffServicesTab = ({ staffId }: StaffServicesTabProps) => {
  const [addDialogOpen, setAddDialogOpen] = useState(false)
  const [selectedServices, setSelectedServices] = useState<string[]>([])
  const queryClient = useQueryClient()

  const { data: staffServices = [], isLoading } = useQuery({
    queryKey: ['staff-services', staffId],
    queryFn: () => servicesService.getByStaff(staffId, true),
  })

  const { data: allServices = [] } = useQuery({
    queryKey: ['services', 'all'],
    queryFn: () => servicesService.getAll(),
    enabled: addDialogOpen,
  })

  const assignMutation = useMutation({
    mutationFn: (serviceIds: string[]) =>
      servicesService.assignServicesToStaff(staffId, serviceIds, true),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['staff-services', staffId] })
      setAddDialogOpen(false)
      setSelectedServices([])
    },
  })

  const toggleActiveMutation = useMutation({
    mutationFn: ({ serviceId, isActive }: { serviceId: string; isActive: boolean }) =>
      servicesService.assignServicesToStaff(staffId, [serviceId], isActive),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['staff-services', staffId] })
    },
  })

  const unassignMutation = useMutation({
    mutationFn: (serviceId: string) => servicesService.unassignServiceFromStaff(staffId, serviceId),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['staff-services', staffId] })
    },
  })

  const handleAddServices = () => {
    if (selectedServices.length === 0) return
    assignMutation.mutate(selectedServices)
  }

  const handleToggleActive = (service: StaffServiceDto) => {
    toggleActiveMutation.mutate({
      serviceId: service.serviceId,
      isActive: !service.isActive,
    })
  }

  const handleUnassign = (serviceId: string) => {
    if (window.confirm('Отвязать услугу от сотрудника?')) {
      unassignMutation.mutate(serviceId)
    }
  }

  const getCategoryDisplayName = (category: string) => {
    const categoryMap: Record<string, string> = {
      Consultation: 'Консультации',
      Procedure: 'Процедуры',
      Diagnostics: 'Диагностика',
      Rehab: 'Реабилитация',
    }
    return categoryMap[category] || category
  }

  const availableServices = allServices.filter(
    (service) => !staffServices.some((ss) => ss.serviceId === service.id)
  )

  if (isLoading) {
    return <LoadingSpinner />
  }

  return (
    <Box>
      <Box sx={{ display: 'flex', justifyContent: 'space-between', mb: 2 }}>
        <Typography variant="h6">Услуги сотрудника</Typography>
        <Button
          variant="outlined"
          size="small"
          startIcon={<AddIcon />}
          onClick={() => setAddDialogOpen(true)}
        >
          Добавить услугу
        </Button>
      </Box>

      {staffServices.length > 0 ? (
        <TableContainer>
          <Table>
            <TableHead>
              <TableRow>
                <TableCell>Услуга</TableCell>
                <TableCell>Категория</TableCell>
                <TableCell>Длительность</TableCell>
                <TableCell>Цена</TableCell>
                <TableCell align="center">Активен</TableCell>
                <TableCell align="center">Действия</TableCell>
              </TableRow>
            </TableHead>
            <TableBody>
              {staffServices.map((service) => (
                <TableRow key={service.serviceId}>
                  <TableCell>
                    <Box sx={{ display: 'flex', alignItems: 'center', gap: 1 }}>
                      {service.color && (
                        <Box
                          sx={{
                            width: 16,
                            height: 16,
                            borderRadius: '50%',
                            backgroundColor: service.color,
                            border: '1px solid #ccc',
                          }}
                        />
                      )}
                      <Box>
                        <Typography variant="body2" fontWeight="medium">
                          {service.name}
                        </Typography>
                        {service.code && (
                          <Typography variant="caption" color="text.secondary">
                            {service.code}
                          </Typography>
                        )}
                      </Box>
                    </Box>
                  </TableCell>
                  <TableCell>
                    <Chip
                      label={getCategoryDisplayName(service.category)}
                      size="small"
                      color="primary"
                      variant="outlined"
                    />
                  </TableCell>
                  <TableCell>{service.durationMinutes} мин</TableCell>
                  <TableCell>
                    {service.price ? `${service.price.toLocaleString('ru-RU')} ₽` : '-'}
                  </TableCell>
                  <TableCell align="center">
                    <Switch
                      checked={service.isActive}
                      onChange={() => handleToggleActive(service)}
                      size="small"
                    />
                  </TableCell>
                  <TableCell align="center">
                    <Button
                      size="small"
                      color="error"
                      onClick={() => handleUnassign(service.serviceId)}
                      disabled={unassignMutation.isPending}
                    >
                      Отвязать
                    </Button>
                  </TableCell>
                </TableRow>
              ))}
            </TableBody>
          </Table>
        </TableContainer>
      ) : (
        <Alert severity="info">Сотруднику не назначены услуги</Alert>
      )}

      {/* Диалог добавления услуг */}
      <Dialog open={addDialogOpen} onClose={() => setAddDialogOpen(false)} maxWidth="md" fullWidth>
        <DialogTitle>Добавить услуги</DialogTitle>
        <DialogContent>
          <Autocomplete
            multiple
            options={availableServices}
            getOptionLabel={(option) => option.name}
            value={availableServices.filter((service) => selectedServices.includes(service.id))}
            onChange={(_, newValue) => {
              setSelectedServices(newValue.map((service) => service.id))
            }}
            filterSelectedOptions
            filterOptions={(options, { inputValue }) => {
              const searchValue = inputValue.toLowerCase().trim()
              if (!searchValue) return options
              
              return options.filter((option) => {
                const nameMatch = option.name.toLowerCase().includes(searchValue)
                const codeMatch = option.code?.toLowerCase().includes(searchValue)
                const categoryMatch = getCategoryDisplayName(option.category).toLowerCase().includes(searchValue)
                return nameMatch || codeMatch || categoryMatch
              })
            }}
            renderInput={(params) => (
              <TextField
                {...params}
                label="Поиск и выбор услуг"
                placeholder="Начните вводить название услуги..."
                sx={{ mt: 2 }}
              />
            )}
            renderOption={(props, option, { selected }) => (
              <li {...props} key={option.id}>
                <Checkbox checked={selected} sx={{ mr: 1 }} />
                {option.color && (
                  <Box
                    sx={{
                      width: 16,
                      height: 16,
                      borderRadius: '50%',
                      backgroundColor: option.color,
                      border: '1px solid #ccc',
                      mr: 1.5,
                    }}
                  />
                )}
                <Box sx={{ flexGrow: 1 }}>
                  <Typography variant="body2" fontWeight="medium">
                    {option.name}
                  </Typography>
                  <Typography variant="caption" color="text.secondary">
                    {getCategoryDisplayName(option.category)} • {option.durationMinutes} мин
                    {option.price && ` • ${option.price.toLocaleString('ru-RU')} ₽`}
                  </Typography>
                  {option.code && (
                    <Typography variant="caption" color="text.secondary" sx={{ display: 'block' }}>
                      Код: {option.code}
                    </Typography>
                  )}
                </Box>
              </li>
            )}
            renderTags={(value, getTagProps) =>
              value.map((option, index) => (
                <Chip
                  {...getTagProps({ index })}
                  key={option.id}
                  label={option.name}
                  size="small"
                  sx={{
                    '& .MuiChip-deleteIcon': {
                      fontSize: '1rem',
                    },
                  }}
                />
              ))
            }
            noOptionsText="Услуги не найдены"
            loading={false}
            sx={{ mt: 2 }}
          />
          {availableServices.length === 0 && (
            <Alert severity="info" sx={{ mt: 2 }}>
              Все доступные услуги уже назначены сотруднику
            </Alert>
          )}
        </DialogContent>
        <DialogActions>
          <Button onClick={() => setAddDialogOpen(false)}>Отмена</Button>
          <Button
            variant="contained"
            onClick={handleAddServices}
            disabled={selectedServices.length === 0 || assignMutation.isPending}
            startIcon={assignMutation.isPending ? <CircularProgress size={16} /> : <AddIcon />}
          >
            Добавить
          </Button>
        </DialogActions>
      </Dialog>
    </Box>
  )
}

