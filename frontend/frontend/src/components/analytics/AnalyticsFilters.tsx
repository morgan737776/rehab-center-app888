import {
  Box,
  Paper,
  Grid,
  TextField,
  MenuItem,
  Button,
  Stack,
  Typography,
  Chip,
} from '@mui/material'
import ClearIcon from '@mui/icons-material/Clear'
import FilterListIcon from '@mui/icons-material/FilterList'

interface AnalyticsFiltersProps {
  period: 'week' | 'month' | 'quarter' | 'year' | 'custom'
  startDate: Date | null
  endDate: Date | null
  category?: string
  onPeriodChange: (period: 'week' | 'month' | 'quarter' | 'year' | 'custom') => void
  onDateRangeChange: (start: Date | null, end: Date | null) => void
  onCategoryChange?: (category: string) => void
}

export const AnalyticsFilters = ({
  period,
  startDate,
  endDate,
  category,
  onPeriodChange,
  onDateRangeChange,
  onCategoryChange,
}: AnalyticsFiltersProps) => {
  const handleQuickPeriod = (selectedPeriod: 'week' | 'month' | 'quarter' | 'year') => {
    const end = new Date()
    const start = new Date()

    switch (selectedPeriod) {
      case 'week':
        start.setDate(start.getDate() - 7)
        break
      case 'month':
        start.setMonth(start.getMonth() - 1)
        break
      case 'quarter':
        start.setMonth(start.getMonth() - 3)
        break
      case 'year':
        start.setFullYear(start.getFullYear() - 1)
        break
    }

    start.setHours(0, 0, 0, 0)
    end.setHours(23, 59, 59, 999)

    onDateRangeChange(start, end)
    onPeriodChange(selectedPeriod)
  }

  const clearFilters = () => {
    const end = new Date()
    const start = new Date()
    start.setMonth(start.getMonth() - 1)
    start.setHours(0, 0, 0, 0)
    end.setHours(23, 59, 59, 999)
    onDateRangeChange(start, end)
    onPeriodChange('month')
  }

  return (
    <Paper sx={{ p: 2, mb: 3 }}>
      <Box sx={{ display: 'flex', alignItems: 'center', gap: 1, mb: 2 }}>
        <FilterListIcon />
        <Typography variant="h6">Фильтры</Typography>
        <Button size="small" startIcon={<ClearIcon />} onClick={clearFilters} sx={{ ml: 'auto' }}>
          Сбросить
        </Button>
      </Box>

      <Grid container spacing={2}>
        <Grid item xs={12} md={4}>
          <TextField
            fullWidth
            select
            label="Период"
            value={period}
            onChange={(e) => onPeriodChange(e.target.value as any)}
            size="small"
          >
            <MenuItem value="week">Неделя</MenuItem>
            <MenuItem value="month">Месяц</MenuItem>
            <MenuItem value="quarter">Квартал</MenuItem>
            <MenuItem value="year">Год</MenuItem>
            <MenuItem value="custom">Произвольный</MenuItem>
          </TextField>
        </Grid>

        {period === 'custom' && (
          <>
            <Grid item xs={12} md={4}>
              <TextField
                fullWidth
                label="Начало периода"
                type="date"
                value={startDate ? startDate.toISOString().split('T')[0] : ''}
                onChange={(e) => {
                  const date = e.target.value ? new Date(e.target.value) : null
                  onDateRangeChange(date, endDate)
                }}
                InputLabelProps={{ shrink: true }}
                size="small"
              />
            </Grid>
            <Grid item xs={12} md={4}>
              <TextField
                fullWidth
                label="Конец периода"
                type="date"
                value={endDate ? endDate.toISOString().split('T')[0] : ''}
                onChange={(e) => {
                  const date = e.target.value ? new Date(e.target.value) : null
                  onDateRangeChange(startDate, date)
                }}
                InputLabelProps={{ shrink: true }}
                size="small"
              />
            </Grid>
          </>
        )}

        {onCategoryChange && (
          <Grid item xs={12} md={4}>
            <TextField
              fullWidth
              select
              label="Категория"
              value={category || ''}
              onChange={(e) => onCategoryChange(e.target.value)}
              size="small"
            >
              <MenuItem value="">Все</MenuItem>
              <MenuItem value="patients">Пациенты</MenuItem>
              <MenuItem value="staff">Персонал</MenuItem>
              <MenuItem value="programs">Программы</MenuItem>
              <MenuItem value="beds">Стационар</MenuItem>
            </TextField>
          </Grid>
        )}

        {period !== 'custom' && (
          <Grid item xs={12}>
            <Stack direction="row" spacing={1} flexWrap="wrap">
              <Chip
                label="Неделя"
                onClick={() => handleQuickPeriod('week')}
                color={period === 'week' ? 'primary' : 'default'}
                clickable
              />
              <Chip
                label="Месяц"
                onClick={() => handleQuickPeriod('month')}
                color={period === 'month' ? 'primary' : 'default'}
                clickable
              />
              <Chip
                label="Квартал"
                onClick={() => handleQuickPeriod('quarter')}
                color={period === 'quarter' ? 'primary' : 'default'}
                clickable
              />
              <Chip
                label="Год"
                onClick={() => handleQuickPeriod('year')}
                color={period === 'year' ? 'primary' : 'default'}
                clickable
              />
            </Stack>
          </Grid>
        )}
      </Grid>
    </Paper>
  )
}

