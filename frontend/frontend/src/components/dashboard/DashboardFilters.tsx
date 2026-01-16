import {
  Box,
  Button,
  ButtonGroup,
  Menu,
  MenuItem,
  TextField,
  Stack,
  Chip,
  IconButton,
  Tooltip,
} from '@mui/material'
import { useState } from 'react'
import DateRangeIcon from '@mui/icons-material/DateRange'
import FilterListIcon from '@mui/icons-material/FilterList'
import ClearIcon from '@mui/icons-material/Clear'
import { DatePicker } from '@mui/x-date-pickers/DatePicker'
import { LocalizationProvider } from '@mui/x-date-pickers/LocalizationProvider'
import { AdapterDateFns } from '@mui/x-date-pickers/AdapterDateFns'
import { ru } from 'date-fns/locale'
import { format, subDays, startOfDay, endOfDay } from 'date-fns'

export type DateRangePreset = 'today' | 'week' | 'month' | 'quarter' | 'year' | 'custom'

interface DashboardFiltersProps {
  dateRange: {
    start: Date | null
    end: Date | null
  }
  preset: DateRangePreset
  onDateRangeChange: (start: Date | null, end: Date | null) => void
  onPresetChange: (preset: DateRangePreset) => void
  onClear: () => void
}

export const DashboardFilters = ({
  dateRange,
  preset,
  onDateRangeChange,
  onPresetChange,
  onClear,
}: DashboardFiltersProps) => {
  const [anchorEl, setAnchorEl] = useState<null | HTMLElement>(null)

  const handlePresetClick = (newPreset: DateRangePreset) => {
    const now = new Date()
    let start: Date | null = null
    let end: Date | null = null

    switch (newPreset) {
      case 'today':
        start = startOfDay(now)
        end = endOfDay(now)
        break
      case 'week':
        start = startOfDay(subDays(now, 7))
        end = endOfDay(now)
        break
      case 'month':
        start = startOfDay(subDays(now, 30))
        end = endOfDay(now)
        break
      case 'quarter':
        start = startOfDay(subDays(now, 90))
        end = endOfDay(now)
        break
      case 'year':
        start = startOfDay(subDays(now, 365))
        end = endOfDay(now)
        break
      case 'custom':
        setAnchorEl(null)
        return
    }

    onPresetChange(newPreset)
    onDateRangeChange(start, end)
    setAnchorEl(null)
  }

  const hasActiveFilters = preset !== 'month' || dateRange.start || dateRange.end

  return (
    <LocalizationProvider dateAdapter={AdapterDateFns} adapterLocale={ru}>
      <Stack direction="row" spacing={2} alignItems="center" flexWrap="wrap">
        <ButtonGroup variant="outlined" size="small">
          <Button
            variant={preset === 'today' ? 'contained' : 'outlined'}
            onClick={() => handlePresetClick('today')}
          >
            Сегодня
          </Button>
          <Button
            variant={preset === 'week' ? 'contained' : 'outlined'}
            onClick={() => handlePresetClick('week')}
          >
            Неделя
          </Button>
          <Button
            variant={preset === 'month' ? 'contained' : 'outlined'}
            onClick={() => handlePresetClick('month')}
          >
            Месяц
          </Button>
          <Button
            variant={preset === 'quarter' ? 'contained' : 'outlined'}
            onClick={() => handlePresetClick('quarter')}
          >
            Квартал
          </Button>
          <Button
            variant={preset === 'year' ? 'contained' : 'outlined'}
            onClick={() => handlePresetClick('year')}
          >
            Год
          </Button>
        </ButtonGroup>

        <Tooltip title="Выбрать период">
          <IconButton
            size="small"
            onClick={(e) => setAnchorEl(e.currentTarget)}
            sx={{
              border: '1px solid',
              borderColor: 'divider',
            }}
          >
            <DateRangeIcon />
          </IconButton>
        </Tooltip>

        {preset === 'custom' && (
          <Stack direction="row" spacing={1} alignItems="center">
            <DatePicker
              label="Начало"
              value={dateRange.start}
              onChange={(newValue) => onDateRangeChange(newValue, dateRange.end)}
              slotProps={{
                textField: {
                  size: 'small',
                  sx: { width: 150 },
                },
              }}
            />
            <DatePicker
              label="Конец"
              value={dateRange.end}
              onChange={(newValue) => onDateRangeChange(dateRange.start, newValue)}
              slotProps={{
                textField: {
                  size: 'small',
                  sx: { width: 150 },
                },
              }}
            />
          </Stack>
        )}

        {hasActiveFilters && (
          <Chip
            label={
              preset === 'custom' && dateRange.start && dateRange.end
                ? `${format(dateRange.start, 'dd.MM.yyyy')} - ${format(dateRange.end, 'dd.MM.yyyy')}`
                : preset
            }
            onDelete={onClear}
            deleteIcon={<ClearIcon />}
            color="primary"
            variant="outlined"
          />
        )}

        <Menu anchorEl={anchorEl} open={Boolean(anchorEl)} onClose={() => setAnchorEl(null)}>
          <MenuItem onClick={() => handlePresetClick('custom')}>Произвольный период</MenuItem>
        </Menu>
      </Stack>
    </LocalizationProvider>
  )
}

