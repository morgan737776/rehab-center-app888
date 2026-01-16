import {
  Box,
  Grid,
  FormControl,
  InputLabel,
  Select,
  MenuItem,
  TextField,
  Checkbox,
  FormControlLabel,
  Button,
  Stack,
} from '@mui/material'
import ClearIcon from '@mui/icons-material/Clear'

interface PatientFiltersProps {
  filters: {
    searchQuery: string
    gender?: number
    ageRange?: { min: number; max: number }
    hasActiveCourses: boolean
    hasDiagnoses: boolean
    createdDateRange?: { start: Date | null; end: Date | null }
  }
  onFiltersChange: (filters: any) => void
}

export const PatientFilters = ({ filters, onFiltersChange }: PatientFiltersProps) => {
  const updateFilter = (key: string, value: any) => {
    onFiltersChange({ ...filters, [key]: value })
  }

  const clearFilters = () => {
    onFiltersChange({
      searchQuery: '',
      gender: undefined,
      ageRange: undefined,
      hasActiveCourses: false,
      hasDiagnoses: false,
      createdDateRange: { start: null, end: null },
    })
  }

  return (
    <Grid container spacing={2}>
      <Grid item xs={12} sm={6} md={3}>
        <FormControl fullWidth size="small">
          <InputLabel>Пол</InputLabel>
          <Select
            value={filters.gender ?? ''}
            label="Пол"
            onChange={(e) => updateFilter('gender', e.target.value === '' ? undefined : e.target.value)}
          >
            <MenuItem value="">Все</MenuItem>
            <MenuItem value={0}>Мужской</MenuItem>
            <MenuItem value={1}>Женский</MenuItem>
            <MenuItem value={2}>Другой</MenuItem>
          </Select>
        </FormControl>
      </Grid>

      <Grid item xs={12} sm={6} md={3}>
        <Box sx={{ display: 'flex', gap: 1, alignItems: 'center' }}>
          <TextField
            size="small"
            label="Возраст от"
            type="number"
            value={filters.ageRange?.min || ''}
            onChange={(e) =>
              updateFilter('ageRange', {
                min: e.target.value ? parseInt(e.target.value) : undefined,
                max: filters.ageRange?.max,
              })
            }
            sx={{ flex: 1 }}
          />
          <TextField
            size="small"
            label="до"
            type="number"
            value={filters.ageRange?.max || ''}
            onChange={(e) =>
              updateFilter('ageRange', {
                min: filters.ageRange?.min,
                max: e.target.value ? parseInt(e.target.value) : undefined,
              })
            }
            sx={{ flex: 1 }}
          />
        </Box>
      </Grid>

      <Grid item xs={12} sm={6} md={3}>
        <Stack>
          <FormControlLabel
            control={
              <Checkbox
                checked={filters.hasActiveCourses}
                onChange={(e) => updateFilter('hasActiveCourses', e.target.checked)}
                size="small"
              />
            }
            label="Только с активными курсами"
          />
          <FormControlLabel
            control={
              <Checkbox
                checked={filters.hasDiagnoses}
                onChange={(e) => updateFilter('hasDiagnoses', e.target.checked)}
                size="small"
              />
            }
            label="Только с диагнозами"
          />
        </Stack>
      </Grid>

      <Grid item xs={12} sm={6} md={3}>
        <Stack spacing={1}>
          <TextField
            label="Дата регистрации от"
            type="date"
            value={filters.createdDateRange?.start ? filters.createdDateRange.start.toISOString().split('T')[0] : ''}
            onChange={(e) =>
              updateFilter('createdDateRange', {
                start: e.target.value ? new Date(e.target.value) : null,
                end: filters.createdDateRange?.end,
              })
            }
            size="small"
            fullWidth
            InputLabelProps={{ shrink: true }}
          />
          <TextField
            label="до"
            type="date"
            value={filters.createdDateRange?.end ? filters.createdDateRange.end.toISOString().split('T')[0] : ''}
            onChange={(e) =>
              updateFilter('createdDateRange', {
                start: filters.createdDateRange?.start,
                end: e.target.value ? new Date(e.target.value) : null,
              })
            }
            size="small"
            fullWidth
            InputLabelProps={{ shrink: true }}
          />
        </Stack>
      </Grid>

      <Grid item xs={12}>
        <Button startIcon={<ClearIcon />} onClick={clearFilters} size="small" variant="outlined">
          Очистить фильтры
        </Button>
      </Grid>
    </Grid>
  )
}

