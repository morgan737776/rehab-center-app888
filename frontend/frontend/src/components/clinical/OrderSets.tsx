import React, { useMemo } from 'react'
import { Box, Chip, Stack, Typography, Button, Checkbox, FormControlLabel, Alert, Divider, Paper } from '@mui/material'
import { CheckCircle as CheckIcon, Assignment as OrderIcon, LocalPharmacy as MedicationIcon } from '@mui/icons-material'

/**
 * Интеллектуальные подсказки - Order Sets (наборы назначений) по диагнозу
 * При выборе диагноза система предлагает типовые назначения
 */

export interface OrderSet {
  id: string
  name: string
  description: string
  category: 'medication' | 'lab' | 'procedure' | 'imaging' | 'diet' | 'other'
  items: OrderSetItem[]
  icd10Codes?: string[] // Коды МКБ-10, для которых актуален этот набор
}

export interface OrderSetItem {
  id: string
  name: string
  type: 'medication' | 'lab' | 'procedure' | 'imaging' | 'diet' | 'instruction'
  details?: string // Дополнительная информация (дозировка, кратность и т.д.)
  isDefault?: boolean // По умолчанию выбран
  required?: boolean // Обязательное назначение
}

// Стандартные наборы назначений по диагнозам
export const DIAGNOSIS_ORDER_SETS: Record<string, OrderSet[]> = {
  // ОРВИ, Острые респираторные инфекции
  'J00': [
    {
      id: 'orvi-standard',
      name: 'Стандартный набор при ОРВИ',
      description: 'Типовые назначения при острых респираторных вирусных инфекциях',
      category: 'medication',
      icd10Codes: ['J00', 'J06.9', 'J11.1'],
      items: [
        {
          id: 'bed-rest',
          name: 'Постельный режим',
          type: 'instruction',
          details: 'До нормализации температуры тела',
          isDefault: true,
        },
        {
          id: 'paracetamol',
          name: 'Парацетамол 500 мг',
          type: 'medication',
          details: 'По 1 таблетке 3-4 раза в день после еды. При температуре выше 38°C',
          isDefault: true,
        },
        {
          id: 'plenty-fluids',
          name: 'Обильное питье',
          type: 'instruction',
          details: 'Теплое питье: чай, морс, компот. До 2-2.5 л в сутки',
          isDefault: true,
        },
        {
          id: 'sick-leave',
          name: 'Больничный лист',
          type: 'instruction',
          details: 'Срок действия: до клинического выздоровления',
          isDefault: true,
        },
      ],
    },
  ],
  
  // Артериальная гипертензия
  'I10': [
    {
      id: 'hypertension-standard',
      name: 'Наблюдение при гипертензии',
      description: 'Стандартный набор назначений при артериальной гипертензии',
      category: 'medication',
      icd10Codes: ['I10', 'I11', 'I12', 'I13'],
      items: [
        {
          id: 'bp-monitoring',
          name: 'Самоконтроль АД',
          type: 'instruction',
          details: 'Дважды в день: утром и вечером. Ведение дневника',
          isDefault: true,
        },
        {
          id: 'ecg',
          name: 'ЭКГ',
          type: 'imaging',
          details: 'Электрокардиограмма для оценки состояния сердца',
          isDefault: true,
        },
        {
          id: 'uac',
          name: 'Общий анализ крови',
          type: 'lab',
          details: 'ОАК для исключения анемии',
          isDefault: false,
        },
        {
          id: 'uam',
          name: 'Общий анализ мочи',
          type: 'lab',
          details: 'ОАМ для оценки функции почек',
          isDefault: false,
        },
        {
          id: 'diet-low-salt',
          name: 'Диета с ограничением соли',
          type: 'diet',
          details: 'Ограничение поваренной соли до 5 г/сутки',
          isDefault: true,
        },
      ],
    },
  ],

  // Остеохондроз позвоночника
  'M42': [
    {
      id: 'osteochondrosis-standard',
      name: 'Комплексное лечение остеохондроза',
      description: 'Стандартный набор назначений при остеохондрозе позвоночника',
      category: 'procedure',
      icd10Codes: ['M42', 'M54'],
      items: [
        {
          id: 'nsaid',
          name: 'НПВС (Ибупрофен, Диклофенак)',
          type: 'medication',
          details: 'По 1 таблетке 2-3 раза в день после еды. Курс 5-7 дней',
          isDefault: true,
        },
        {
          id: 'massage',
          name: 'Лечебный массаж',
          type: 'procedure',
          details: 'Массаж пораженного отдела позвоночника. Курс 10 процедур',
          isDefault: true,
        },
        {
          id: 'physiotherapy',
          name: 'Физиотерапия',
          type: 'procedure',
          details: 'Электрофорез, магнитотерапия. Курс 10 процедур',
          isDefault: false,
        },
        {
          id: 'spine-xray',
          name: 'Рентгенография позвоночника',
          type: 'imaging',
          details: 'Для оценки состояния позвонков и межпозвонковых дисков',
          isDefault: false,
        },
      ],
    },
  ],
}

interface OrderSetsProps {
  diagnosisICD10?: string
  onSelectItems: (items: OrderSetItem[]) => void
  selectedItems?: string[] // ID выбранных элементов
}

/**
 * Компонент для отображения наборов назначений по диагнозу
 */
export const OrderSets: React.FC<OrderSetsProps> = ({
  diagnosisICD10,
  onSelectItems,
  selectedItems = [],
}) => {
  // Находим подходящие наборы назначений для выбранного диагноза
  const availableOrderSets = useMemo(() => {
    if (!diagnosisICD10) return []

    // Ищем наборы, которые соответствуют коду МКБ-10
    const matchingSets: OrderSet[] = []
    
    // Проверяем точное совпадение кода
    for (const [code, sets] of Object.entries(DIAGNOSIS_ORDER_SETS)) {
      if (diagnosisICD10.startsWith(code)) {
        matchingSets.push(...sets)
      }
    }

    // Также проверяем наборы, которые содержат код в списке icd10Codes
    for (const sets of Object.values(DIAGNOSIS_ORDER_SETS)) {
      for (const set of sets) {
        if (set.icd10Codes?.some(code => diagnosisICD10.startsWith(code))) {
          if (!matchingSets.find(s => s.id === set.id)) {
            matchingSets.push(set)
          }
        }
      }
    }

    return matchingSets
  }, [diagnosisICD10])

  const [selectedItemIds, setSelectedItemIds] = React.useState<Set<string>>(
    new Set(selectedItems)
  )

  // Автоматически выбираем элементы по умолчанию
  React.useEffect(() => {
    if (availableOrderSets.length > 0 && selectedItemIds.size === 0) {
      const defaultItems = availableOrderSets
        .flatMap(set => set.items)
        .filter(item => item.isDefault)
        .map(item => item.id)
      
      setSelectedItemIds(new Set(defaultItems))
      
      // Уведомляем родительский компонент о выбранных элементах по умолчанию
      const defaultItemsObjects = availableOrderSets
        .flatMap(set => set.items)
        .filter(item => item.isDefault)
      
      if (defaultItemsObjects.length > 0) {
        onSelectItems(defaultItemsObjects)
      }
    }
  }, [availableOrderSets, selectedItemIds.size, onSelectItems])

  const handleToggleItem = (item: OrderSetItem) => {
    const newSelected = new Set(selectedItemIds)
    if (newSelected.has(item.id)) {
      newSelected.delete(item.id)
    } else {
      newSelected.add(item.id)
    }
    setSelectedItemIds(newSelected)

    // Находим все выбранные элементы и передаем их родителю
    const selectedItemsObjects = availableOrderSets
      .flatMap(set => set.items)
      .filter(item => newSelected.has(item.id))
    
    onSelectItems(selectedItemsObjects)
  }

  const handleSelectAll = (set: OrderSet) => {
    const allItemIds = new Set(selectedItemIds)
    set.items.forEach(item => allItemIds.add(item.id))
    setSelectedItemIds(allItemIds)

    const allItems = availableOrderSets
      .flatMap(set => set.items)
      .filter(item => allItemIds.has(item.id))
    
    onSelectItems(allItems)
  }

  const handleDeselectAll = (set: OrderSet) => {
    const newSelected = new Set(selectedItemIds)
    set.items.forEach(item => newSelected.delete(item.id))
    setSelectedItemIds(newSelected)

    const selectedItemsObjects = availableOrderSets
      .flatMap(set => set.items)
      .filter(item => newSelected.has(item.id))
    
    onSelectItems(selectedItemsObjects)
  }

  if (availableOrderSets.length === 0) {
    return null
  }

  const getItemIcon = (type: OrderSetItem['type']) => {
    switch (type) {
      case 'medication':
        return <MedicationIcon fontSize="small" />
      case 'lab':
      case 'procedure':
      case 'imaging':
      case 'diet':
      case 'instruction':
      default:
        return <OrderIcon fontSize="small" />
    }
  }

  const getItemColor = (type: OrderSetItem['type']) => {
    switch (type) {
      case 'medication':
        return 'primary'
      case 'lab':
        return 'secondary'
      case 'procedure':
        return 'success'
      case 'imaging':
        return 'info'
      case 'diet':
        return 'warning'
      default:
        return 'default'
    }
  }

  return (
    <Box sx={{ mb: 2 }}>
      <Alert severity="info" icon={<OrderIcon />} sx={{ mb: 2 }}>
        <Typography variant="subtitle2" gutterBottom>
          Доступны типовые наборы назначений для выбранного диагноза
        </Typography>
        <Typography variant="body2">
          Выберите нужные назначения из списка. Элементы, отмеченные как "По умолчанию", уже выбраны.
        </Typography>
      </Alert>

      {availableOrderSets.map((orderSet) => (
        <Paper key={orderSet.id} variant="outlined" sx={{ p: 2, mb: 2 }}>
          <Stack spacing={2}>
            <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
              <Box>
                <Typography variant="subtitle1" fontWeight="bold">
                  {orderSet.name}
                </Typography>
                {orderSet.description && (
                  <Typography variant="body2" color="text.secondary">
                    {orderSet.description}
                  </Typography>
                )}
              </Box>
              <Stack direction="row" spacing={1}>
                <Button
                  size="small"
                  variant="outlined"
                  onClick={() => handleSelectAll(orderSet)}
                >
                  Выбрать все
                </Button>
                <Button
                  size="small"
                  variant="outlined"
                  onClick={() => handleDeselectAll(orderSet)}
                >
                  Снять все
                </Button>
              </Stack>
            </Box>

            <Divider />

            <Stack spacing={1}>
              {orderSet.items.map((item) => (
                <Box
                  key={item.id}
                  sx={{
                    p: 1.5,
                    borderRadius: 1,
                    border: '1px solid',
                    borderColor: selectedItemIds.has(item.id) ? 'primary.main' : 'divider',
                    bgcolor: selectedItemIds.has(item.id) ? 'action.selected' : 'background.paper',
                  }}
                >
                  <FormControlLabel
                    control={
                      <Checkbox
                        checked={selectedItemIds.has(item.id)}
                        onChange={() => handleToggleItem(item)}
                        disabled={item.required}
                      />
                    }
                    label={
                      <Box sx={{ display: 'flex', alignItems: 'center', gap: 1, flexWrap: 'wrap' }}>
                        {getItemIcon(item.type)}
                        <Typography variant="body2" fontWeight={item.isDefault ? 'bold' : 'normal'}>
                          {item.name}
                        </Typography>
                        {item.isDefault && (
                          <Chip
                            label="По умолчанию"
                            size="small"
                            color="primary"
                            variant="outlined"
                          />
                        )}
                        {item.required && (
                          <Chip
                            label="Обязательно"
                            size="small"
                            color="error"
                            variant="outlined"
                          />
                        )}
                      </Box>
                    }
                  />
                  {item.details && (
                    <Typography
                      variant="caption"
                      color="text.secondary"
                      sx={{ ml: 4.5, display: 'block', mt: 0.5 }}
                    >
                      {item.details}
                    </Typography>
                  )}
                </Box>
              ))}
            </Stack>
          </Stack>
        </Paper>
      ))}
    </Box>
  )
}

