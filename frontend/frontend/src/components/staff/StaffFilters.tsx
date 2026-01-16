import {
  Box,
  Grid,
  FormControl,
  InputLabel,
  Select,
  MenuItem,
  TextField,
  InputAdornment,
  Stack,
  Button,
  Chip,
  Paper,
  Typography,
} from '@mui/material'
import SearchIcon from '@mui/icons-material/Search'
import ClearIcon from '@mui/icons-material/Clear'

interface StaffFiltersProps {
  filters: {
    searchQuery: string
    position?: string
    specialization?: string
    isActive?: boolean
    gender?: number
    hireDateRange?: { start: string; end: string }
    hasUpcomingAbsence: boolean
    licenseExpiringSoon: boolean
  }
  onFiltersChange: (filters: any) => void
}

export const StaffFilters = ({ filters, onFiltersChange }: StaffFiltersProps) => {
  const updateFilter = (key: string, value: any) => {
    onFiltersChange({ ...filters, [key]: value })
  }

  const clearFilters = () => {
    onFiltersChange({
      searchQuery: '',
      position: undefined,
      specialization: undefined,
      isActive: undefined,
      gender: undefined,
      hireDateRange: undefined,
      hasUpcomingAbsence: false,
      licenseExpiringSoon: false,
    })
  }

  const hasActiveFilters =
    filters.searchQuery ||
    filters.position ||
    filters.specialization !== undefined ||
    filters.isActive !== undefined ||
    filters.gender !== undefined ||
    filters.hireDateRange ||
    filters.hasUpcomingAbsence ||
    filters.licenseExpiringSoon

  return (
    <Paper sx={{ p: 2, mb: 2 }}>
      <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', mb: 2 }}>
        <Typography variant="h6">Фильтры</Typography>
        {hasActiveFilters && (
          <Button size="small" startIcon={<ClearIcon />} onClick={clearFilters}>
            Очистить
          </Button>
        )}
      </Box>

      <Grid container spacing={2}>
        <Grid item xs={12} md={4}>
          <TextField
            fullWidth
            size="small"
            placeholder="Поиск по ФИО, телефону, email..."
            value={filters.searchQuery}
            onChange={(e) => updateFilter('searchQuery', e.target.value)}
            InputProps={{
              startAdornment: (
                <InputAdornment position="start">
                  <SearchIcon />
                </InputAdornment>
              ),
            }}
          />
        </Grid>

        <Grid item xs={12} sm={6} md={2}>
          <FormControl fullWidth size="small">
            <InputLabel>Должность</InputLabel>
            <Select
              value={filters.position || ''}
              label="Должность"
              onChange={(e) => updateFilter('position', e.target.value === '' ? undefined : e.target.value)}
            >
              <MenuItem value="">Все</MenuItem>
              <MenuItem value="Врач">Врач</MenuItem>
              <MenuItem value="Реабилитолог">Реабилитолог</MenuItem>
              <MenuItem value="Медсестра">Медсестра</MenuItem>
              <MenuItem value="Специалист ЛФК">Специалист ЛФК</MenuItem>
              <MenuItem value="Массажист">Массажист</MenuItem>
              <MenuItem value="Психолог">Психолог</MenuItem>
              <MenuItem value="Регистратор">Регистратор</MenuItem>
            </Select>
          </FormControl>
        </Grid>

        <Grid item xs={12} sm={6} md={2}>
          <FormControl fullWidth size="small">
            <InputLabel>Статус</InputLabel>
            <Select
              value={filters.isActive === undefined ? '' : filters.isActive ? 'active' : 'inactive'}
              label="Статус"
              onChange={(e) =>
                updateFilter('isActive', e.target.value === '' ? undefined : e.target.value === 'active')
              }
            >
              <MenuItem value="">Все</MenuItem>
              <MenuItem value="active">Активные</MenuItem>
              <MenuItem value="inactive">Неактивные</MenuItem>
            </Select>
          </FormControl>
        </Grid>

        <Grid item xs={12} sm={6} md={2}>
          <FormControl fullWidth size="small">
            <InputLabel>Пол</InputLabel>
            <Select
              value={filters.gender === undefined ? '' : filters.gender}
              label="Пол"
              onChange={(e) => updateFilter('gender', e.target.value === '' ? undefined : parseInt(e.target.value))}
            >
              <MenuItem value="">Все</MenuItem>
              <MenuItem value={0}>Мужской</MenuItem>
              <MenuItem value={1}>Женский</MenuItem>
            </Select>
          </FormControl>
        </Grid>

        <Grid item xs={12} sm={6} md={2}>
          <FormControl fullWidth size="small">
            <InputLabel>Дата приема</InputLabel>
            <Select
              value={filters.hireDateRange ? 'range' : ''}
              label="Дата приема"
              onChange={(e) => {
                if (e.target.value === '') {
                  updateFilter('hireDateRange', undefined)
                } else {
                  const now = new Date()
                  const start = new Date(now.getFullYear(), 0, 1).toISOString().split('T')[0]
                  const end = now.toISOString().split('T')[0]
                  updateFilter('hireDateRange', { start, end })
                }
              }}
            >
              <MenuItem value="">Все</MenuItem>
              <MenuItem value="range">Этот год</MenuItem>
            </Select>
          </FormControl>
        </Grid>
      </Grid>

      <Stack direction="row" spacing={1} sx={{ mt: 2, flexWrap: 'wrap', gap: 1 }}>
        <Chip
          label="С отсутствиями"
          color={filters.hasUpcomingAbsence ? 'primary' : 'default'}
          onClick={() => updateFilter('hasUpcomingAbsence', !filters.hasUpcomingAbsence)}
          clickable
        />
        <Chip
          label="Истекают лицензии"
          color={filters.licenseExpiringSoon ? 'warning' : 'default'}
          onClick={() => updateFilter('licenseExpiringSoon', !filters.licenseExpiringSoon)}
          clickable
        />
      </Stack>
    </Paper>
  )
}

