import { Box, Grid, FormControl, InputLabel, Select, MenuItem, Chip, TextField, Checkbox, FormControlLabel, Button, Autocomplete, Stack } from '@mui/material'
import ClearIcon from '@mui/icons-material/Clear'

interface ScheduleFiltersProps {
  filters: {
    staffIds: string[]
    patientIds: string[]
    serviceIds: string[]
    resourceIds: string[]
    status: string
    searchQuery: string
    showCompleted: boolean
    showCancelled: boolean
  }
  onFiltersChange: (filters: any) => void
  onClearFilters: () => void
  staff: any[]
  patients: any[]
  services: any[]
  resources: any[]
}

export const ScheduleFilters = ({
  filters,
  onFiltersChange,
  onClearFilters,
  staff,
  patients,
  services,
  resources,
}: ScheduleFiltersProps) => {
  const updateFilter = (key: string, value: any) => {
    onFiltersChange({ ...filters, [key]: value })
  }

  return (
    <Grid container spacing={2}>
      <Grid item xs={12} sm={6} md={3}>
        <Autocomplete
          multiple
          size="small"
          options={staff}
          getOptionLabel={(option) => option.fullName || `${option.firstName || ''} ${option.lastName || ''}`.trim() || option.position || 'Не указано'}
          value={staff.filter((s) => filters.staffIds.includes(s.id))}
          onChange={(_, value) => updateFilter('staffIds', value.map((v) => v.id))}
          renderTags={(value, getTagProps) =>
            value.map((option, index) => (
              <Chip
                {...getTagProps({ index })}
                key={option.id}
                label={option.fullName || `${option.firstName || ''} ${option.lastName || ''}`.trim() || option.position || 'Не указано'}
                size="small"
              />
            ))
          }
          renderInput={(params) => <TextField {...params} label="Специалисты" />}
        />
      </Grid>

      <Grid item xs={12} sm={6} md={3}>
        <Autocomplete
          multiple
          size="small"
          options={patients}
          getOptionLabel={(option) => option.fullName || `${option.firstName || ''} ${option.lastName || ''}`.trim() || 'Не указано'}
          value={patients.filter((p) => filters.patientIds.includes(p.id))}
          onChange={(_, value) => updateFilter('patientIds', value.map((v) => v.id))}
          renderTags={(value, getTagProps) =>
            value.map((option, index) => (
              <Chip
                {...getTagProps({ index })}
                key={option.id}
                label={option.fullName || `${option.firstName || ''} ${option.lastName || ''}`.trim() || 'Не указано'}
                size="small"
              />
            ))
          }
          renderInput={(params) => <TextField {...params} label="Пациенты" />}
        />
      </Grid>

      <Grid item xs={12} sm={6} md={3}>
        <Autocomplete
          multiple
          size="small"
          options={services}
          getOptionLabel={(option) => option.name}
          value={services.filter((s) => filters.serviceIds.includes(s.id))}
          onChange={(_, value) => updateFilter('serviceIds', value.map((v) => v.id))}
          renderTags={(value, getTagProps) =>
            value.map((option, index) => (
              <Chip {...getTagProps({ index })} key={option.id} label={option.name} size="small" />
            ))
          }
          renderInput={(params) => <TextField {...params} label="Услуги" />}
        />
      </Grid>

      <Grid item xs={12} sm={6} md={3}>
        <Autocomplete
          multiple
          size="small"
          options={resources}
          getOptionLabel={(option) => option.name}
          value={resources.filter((r) => filters.resourceIds.includes(r.id))}
          onChange={(_, value) => updateFilter('resourceIds', value.map((v) => v.id))}
          renderTags={(value, getTagProps) =>
            value.map((option, index) => (
              <Chip {...getTagProps({ index })} key={option.id} label={option.name} size="small" />
            ))
          }
          renderInput={(params) => <TextField {...params} label="Ресурсы" />}
        />
      </Grid>

      <Grid item xs={12} sm={6} md={3}>
        <FormControl fullWidth size="small">
          <InputLabel>Статус</InputLabel>
          <Select
            value={filters.status}
            label="Статус"
            onChange={(e) => updateFilter('status', e.target.value)}
          >
            <MenuItem value="all">Все</MenuItem>
            <MenuItem value="scheduled">Запланировано</MenuItem>
            <MenuItem value="inProgress">В процессе</MenuItem>
            <MenuItem value="completed">Завершено</MenuItem>
            <MenuItem value="cancelled">Отменено</MenuItem>
          </Select>
        </FormControl>
      </Grid>

      <Grid item xs={12} sm={6} md={3}>
        <Stack direction="row" spacing={2}>
          <FormControlLabel
            control={
              <Checkbox
                checked={filters.showCompleted}
                onChange={(e) => updateFilter('showCompleted', e.target.checked)}
                size="small"
              />
            }
            label="Показать завершенные"
          />
          <FormControlLabel
            control={
              <Checkbox
                checked={filters.showCancelled}
                onChange={(e) => updateFilter('showCancelled', e.target.checked)}
                size="small"
              />
            }
            label="Показать отмененные"
          />
        </Stack>
      </Grid>

      <Grid item xs={12}>
        <Button
          startIcon={<ClearIcon />}
          onClick={onClearFilters}
          size="small"
          variant="outlined"
        >
          Очистить фильтры
        </Button>
      </Grid>
    </Grid>
  )
}

