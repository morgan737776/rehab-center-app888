import React, { useState } from 'react'
import {
  Box,
  Autocomplete,
  TextField,
  Dialog,
  DialogTitle,
  DialogContent,
  DialogActions,
  Button,
  Typography,
  List,
  ListItem,
  ListItemText,
  ListItemIcon,
  Checkbox,
  Chip,
  Stack,
  Alert,
  CircularProgress,
  Divider,
} from '@mui/material'
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query'
import { orderSetsService } from '@/services/clinical/orderSets.service'
import type { OrderSetDto, ApplyOrderSetDto } from '@/types/clinical.types'
import { OrderType, OrderPriority } from '@/types/clinical.types'
import PlaylistAddIcon from '@mui/icons-material/PlaylistAdd'
import MedicationIcon from '@mui/icons-material/Medication'
import ScienceIcon from '@mui/icons-material/Science'
import LocalHospitalIcon from '@mui/icons-material/LocalHospital'
import { useSnackbar } from 'notistack'

interface OrderSetSelectorProps {
  encounterId: string
  suggestedICD10Code?: string
  onApplied?: (orders: any[]) => void
  compact?: boolean
}

const ORDER_TYPE_ICONS: Record<OrderType, React.ReactNode> = {
  [OrderType.Medication]: <MedicationIcon fontSize="small" />,
  [OrderType.Lab]: <ScienceIcon fontSize="small" />,
  [OrderType.Procedure]: <LocalHospitalIcon fontSize="small" />,
  [OrderType.Imaging]: <LocalHospitalIcon fontSize="small" />,
  [OrderType.Diet]: <LocalHospitalIcon fontSize="small" />,
  [OrderType.Regime]: <LocalHospitalIcon fontSize="small" />,
  [OrderType.Consultation]: <LocalHospitalIcon fontSize="small" />,
}

const ORDER_TYPE_LABELS: Record<OrderType, string> = {
  [OrderType.Medication]: 'Лекарство',
  [OrderType.Lab]: 'Анализ',
  [OrderType.Procedure]: 'Процедура',
  [OrderType.Imaging]: 'Исследование',
  [OrderType.Diet]: 'Диета',
  [OrderType.Regime]: 'Режим',
  [OrderType.Consultation]: 'Консультация',
}

/**
 * ⭐ ПАКЕТНЫЕ НАЗНАЧЕНИЯ (Order Sets v4.1)
 * Компонент для выбора и применения набора назначений
 */
export const OrderSetSelector: React.FC<OrderSetSelectorProps> = ({
  encounterId,
  suggestedICD10Code,
  onApplied,
  compact = false,
}) => {
  const { enqueueSnackbar } = useSnackbar()
  const queryClient = useQueryClient()
  const [selectedOrderSet, setSelectedOrderSet] = useState<OrderSetDto | null>(null)
  const [dialogOpen, setDialogOpen] = useState(false)
  const [excludedItemIds, setExcludedItemIds] = useState<Set<string>>(new Set())

  const { data: orderSets, isLoading } = useQuery({
    queryKey: ['order-sets', suggestedICD10Code],
    queryFn: () => orderSetsService.getAvailable(suggestedICD10Code),
  })

  const applyMutation = useMutation({
    mutationFn: (dto: ApplyOrderSetDto) =>
      orderSetsService.apply(selectedOrderSet!.id, dto),
    onSuccess: (result) => {
      queryClient.invalidateQueries({ queryKey: ['clinical-orders', encounterId] })
      enqueueSnackbar(
        `Применен набор назначений. Создано назначений: ${result.count}`,
        { variant: 'success' }
      )
      onApplied?.(result.orders)
      setDialogOpen(false)
      setSelectedOrderSet(null)
      setExcludedItemIds(new Set())
    },
    onError: (error: any) => {
      enqueueSnackbar(
        error.response?.data?.error || 'Ошибка при применении набора назначений',
        { variant: 'error' }
      )
    },
  })

  const handleApply = () => {
    if (!selectedOrderSet) return

    const dto: ApplyOrderSetDto = {
      encounterId,
      excludedItemIds: Array.from(excludedItemIds),
    }

    applyMutation.mutate(dto)
  }

  const handleOrderSetSelect = (orderSet: OrderSetDto | null) => {
    setSelectedOrderSet(orderSet)
    if (orderSet) {
      setDialogOpen(true)
      // Инициализируем исключенные элементы (только необязательные)
      const excluded = new Set<string>()
      orderSet.items
        .filter(item => !item.isRequired)
        .forEach(item => excluded.add(item.id))
      setExcludedItemIds(excluded)
    }
  }

  const toggleItemExclusion = (itemId: string) => {
    setExcludedItemIds(prev => {
      const newSet = new Set(prev)
      if (newSet.has(itemId)) {
        newSet.delete(itemId)
      } else {
        newSet.add(itemId)
      }
      return newSet
    })
  }

  if (compact) {
    return (
      <Autocomplete
        options={orderSets || []}
        loading={isLoading}
        getOptionLabel={(option) => option.name}
        renderOption={(props, option) => (
          <Box component="li" {...props}>
            <Box sx={{ flex: 1 }}>
              <Typography variant="body2">{option.name}</Typography>
              <Typography variant="caption" color="text.secondary">
                {option.description} • {option.itemsCount} назначений
              </Typography>
            </Box>
          </Box>
        )}
        onChange={(_, value) => handleOrderSetSelect(value)}
        renderInput={(params) => (
          <TextField
            {...params}
            label="Применить набор назначений"
            placeholder="Например: 'Поступление: инсульт'"
            size="small"
          />
        )}
      />
    )
  }

  return (
    <Box>
      <Button
        variant="outlined"
        startIcon={<PlaylistAddIcon />}
        onClick={() => setDialogOpen(true)}
        fullWidth
      >
        Применить набор назначений
      </Button>

      <Dialog
        open={dialogOpen}
        onClose={() => {
          setDialogOpen(false)
          setSelectedOrderSet(null)
          setExcludedItemIds(new Set())
        }}
        maxWidth="md"
        fullWidth
      >
        <DialogTitle>Выберите набор назначений</DialogTitle>
        <DialogContent>
          <Stack spacing={2} sx={{ mt: 1 }}>
            <Autocomplete
              options={orderSets || []}
              loading={isLoading}
              value={selectedOrderSet}
              onChange={(_, value) => setSelectedOrderSet(value)}
              getOptionLabel={(option) => option.name}
              renderOption={(props, option) => (
                <Box component="li" {...props}>
                  <Box sx={{ flex: 1 }}>
                    <Typography variant="body1" fontWeight="medium">
                      {option.name}
                    </Typography>
                    <Typography variant="caption" color="text.secondary">
                      {option.description || 'Без описания'} • {option.itemsCount} назначений
                      {option.category && ` • ${option.category}`}
                    </Typography>
                  </Box>
                </Box>
              )}
              renderInput={(params) => (
                <TextField
                  {...params}
                  label="Набор назначений"
                  placeholder="Например: 'Поступление: инсульт'"
                />
              )}
            />

            {selectedOrderSet && (
              <>
                <Divider />
                <Typography variant="subtitle2" fontWeight="bold">
                  Элементы набора ({selectedOrderSet.items.length}):
                </Typography>
                <List dense>
                  {selectedOrderSet.items.map((item) => {
                    const isExcluded = excludedItemIds.has(item.id)
                    const canExclude = !item.isRequired

                    return (
                      <ListItem
                        key={item.id}
                        secondaryAction={
                          canExclude && (
                            <Checkbox
                              edge="end"
                              checked={!isExcluded}
                              onChange={() => toggleItemExclusion(item.id)}
                            />
                          )
                        }
                      >
                        <ListItemIcon>
                          {ORDER_TYPE_ICONS[item.orderType]}
                        </ListItemIcon>
                        <ListItemText
                          primary={
                            <Stack direction="row" spacing={1} alignItems="center">
                              <Typography variant="body2">
                                {item.drugName || item.serviceName || item.labTestName || ORDER_TYPE_LABELS[item.orderType]}
                              </Typography>
                              {item.isRequired && (
                                <Chip label="Обязательно" size="small" color="primary" variant="outlined" />
                              )}
                              {isExcluded && (
                                <Chip label="Исключено" size="small" color="default" variant="outlined" />
                              )}
                            </Stack>
                          }
                          secondary={
                            <Typography variant="caption" color="text.secondary">
                              {item.instructions || 'Без инструкций'}
                            </Typography>
                          }
                        />
                      </ListItem>
                    )
                  })}
                </List>

                {selectedOrderSet.items.filter(item => excludedItemIds.has(item.id)).length > 0 && (
                  <Alert severity="info">
                    Исключено элементов: {selectedOrderSet.items.filter(item => excludedItemIds.has(item.id)).length} из {selectedOrderSet.items.length}
                  </Alert>
                )}
              </>
            )}
          </Stack>
        </DialogContent>
        <DialogActions>
          <Button onClick={() => {
            setDialogOpen(false)
            setSelectedOrderSet(null)
            setExcludedItemIds(new Set())
          }}>
            Отмена
          </Button>
          <Button
            variant="contained"
            onClick={handleApply}
            disabled={!selectedOrderSet || applyMutation.isPending}
            startIcon={applyMutation.isPending ? <CircularProgress size={16} /> : <PlaylistAddIcon />}
          >
            {applyMutation.isPending ? 'Применение...' : 'Применить'}
          </Button>
        </DialogActions>
      </Dialog>
    </Box>
  )
}

