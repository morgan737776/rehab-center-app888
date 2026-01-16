import {
  Box,
  Chip,
  IconButton,
  Menu,
  MenuItem,
  ListItemIcon,
  ListItemText,
  Divider,
  TextField,
  Dialog,
  DialogTitle,
  DialogContent,
  DialogActions,
  Button,
  Typography,
  Alert,
} from '@mui/material'
import { useState } from 'react'
import BookmarkIcon from '@mui/icons-material/Bookmark'
import BookmarkBorderIcon from '@mui/icons-material/BookmarkBorder'
import DeleteIcon from '@mui/icons-material/Delete'
import EditIcon from '@mui/icons-material/Edit'
import AddIcon from '@mui/icons-material/Add'
import { ScheduleFilters } from '@/types/schedule'

interface SavedFilter {
  id: string
  name: string
  filters: ScheduleFilters
  createdAt: Date
}

interface SavedFiltersProps {
  filters: ScheduleFilters
  onApplyFilter: (filters: ScheduleFilters) => void
  onSaveFilter: (name: string, filters: ScheduleFilters) => void
}

export const SavedFilters = ({ filters, onApplyFilter, onSaveFilter }: SavedFiltersProps) => {
  const [anchorEl, setAnchorEl] = useState<null | HTMLElement>(null)
  const [saveDialogOpen, setSaveDialogOpen] = useState(false)
  const [filterName, setFilterName] = useState('')
  const [savedFilters, setSavedFilters] = useState<SavedFilter[]>(() => {
    // Загружаем сохраненные фильтры из localStorage
    try {
      const stored = localStorage.getItem('schedule_saved_filters')
      if (stored) {
        const parsed = JSON.parse(stored)
        return parsed.map((f: any) => ({
          ...f,
          createdAt: new Date(f.createdAt),
        }))
      }
    } catch (error) {
      console.error('Ошибка загрузки сохраненных фильтров:', error)
    }
    return []
  })

  const handleOpenMenu = (event: React.MouseEvent<HTMLElement>) => {
    setAnchorEl(event.currentTarget)
  }

  const handleCloseMenu = () => {
    setAnchorEl(null)
  }

  const handleSaveFilter = () => {
    if (!filterName.trim()) return

    const newFilter: SavedFilter = {
      id: Date.now().toString(),
      name: filterName.trim(),
      filters: { ...filters },
      createdAt: new Date(),
    }

    const updated = [...savedFilters, newFilter]
    setSavedFilters(updated)
    localStorage.setItem('schedule_saved_filters', JSON.stringify(updated))
    onSaveFilter(filterName, filters)
    setFilterName('')
    setSaveDialogOpen(false)
    handleCloseMenu()
  }

  const handleDeleteFilter = (id: string) => {
    const updated = savedFilters.filter((f) => f.id !== id)
    setSavedFilters(updated)
    localStorage.setItem('schedule_saved_filters', JSON.stringify(updated))
    handleCloseMenu()
  }

  const handleApplyFilter = (savedFilter: SavedFilter) => {
    onApplyFilter(savedFilter.filters)
    handleCloseMenu()
  }

  const hasActiveFilters =
    filters.staffIds.length > 0 ||
    filters.patientIds.length > 0 ||
    filters.serviceIds.length > 0 ||
    filters.resourceIds.length > 0 ||
    filters.status !== 'all' ||
    filters.searchQuery.trim() !== '' ||
    !filters.showCompleted ||
    filters.showCancelled

  return (
    <>
      <IconButton
        onClick={handleOpenMenu}
        color={hasActiveFilters ? 'primary' : 'default'}
        size="small"
        title="Сохраненные фильтры"
      >
        {savedFilters.length > 0 ? <BookmarkIcon /> : <BookmarkBorderIcon />}
      </IconButton>

      <Menu anchorEl={anchorEl} open={Boolean(anchorEl)} onClose={handleCloseMenu}>
        <MenuItem onClick={() => setSaveDialogOpen(true)}>
          <ListItemIcon>
            <AddIcon fontSize="small" />
          </ListItemIcon>
          <ListItemText>Сохранить текущие фильтры</ListItemText>
        </MenuItem>

        {savedFilters.length > 0 && <Divider />}

        {savedFilters.length === 0 ? (
          <MenuItem disabled>
            <Typography variant="body2" color="text.secondary">
              Нет сохраненных фильтров
            </Typography>
          </MenuItem>
        ) : (
          savedFilters.map((savedFilter) => (
            <MenuItem
              key={savedFilter.id}
              onClick={() => handleApplyFilter(savedFilter)}
              sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}
            >
              <Box sx={{ flex: 1, minWidth: 0 }}>
                <Typography variant="body2" noWrap>
                  {savedFilter.name}
                </Typography>
                <Typography variant="caption" color="text.secondary">
                  {new Date(savedFilter.createdAt).toLocaleDateString('ru-RU')}
                </Typography>
              </Box>
              <Box>
                <IconButton
                  size="small"
                  onClick={(e) => {
                    e.stopPropagation()
                    handleDeleteFilter(savedFilter.id)
                  }}
                  sx={{ ml: 1 }}
                >
                  <DeleteIcon fontSize="small" />
                </IconButton>
              </Box>
            </MenuItem>
          ))
        )}
      </Menu>

      <Dialog open={saveDialogOpen} onClose={() => setSaveDialogOpen(false)} maxWidth="sm" fullWidth>
        <DialogTitle>Сохранить фильтры</DialogTitle>
        <DialogContent>
          {!hasActiveFilters && (
            <Alert severity="info" sx={{ mb: 2 }}>
              Нет активных фильтров для сохранения
            </Alert>
          )}
          <TextField
            autoFocus
            fullWidth
            label="Название фильтра"
            value={filterName}
            onChange={(e) => setFilterName(e.target.value)}
            placeholder="Например: Мои назначения сегодня"
            sx={{ mt: 1 }}
            onKeyPress={(e) => {
              if (e.key === 'Enter' && filterName.trim() && hasActiveFilters) {
                handleSaveFilter()
              }
            }}
          />
        </DialogContent>
        <DialogActions>
          <Button onClick={() => setSaveDialogOpen(false)}>Отмена</Button>
          <Button
            onClick={handleSaveFilter}
            variant="contained"
            disabled={!filterName.trim() || !hasActiveFilters}
          >
            Сохранить
          </Button>
        </DialogActions>
      </Dialog>
    </>
  )
}

