import React, { useState, useEffect, useRef } from 'react'
import {
  Dialog,
  DialogContent,
  TextField,
  List,
  ListItemButton,
  ListItemIcon,
  ListItemText,
  Typography,
  Box,
  Divider,
  alpha,
  useTheme,
  InputAdornment,
  Chip,
} from '@mui/material'
import { useNavigate } from 'react-router-dom'
import { useQuery } from '@tanstack/react-query'
import SearchIcon from '@mui/icons-material/Search'
import PersonIcon from '@mui/icons-material/Person'
import DescriptionIcon from '@mui/icons-material/Description'
import SettingsIcon from '@mui/icons-material/Settings'
import CalendarTodayIcon from '@mui/icons-material/CalendarToday'
import { patientsService } from '@/services/patients.service'
import { format } from 'date-fns'
import { ru } from 'date-fns/locale'

interface SearchResult {
  id: string
  type: 'page' | 'patient' | 'document' | 'action'
  title: string
  subtitle?: string
  icon: React.ReactNode
  path: string
}

const pages: Array<{ path: string; title: string; icon: React.ReactNode }> = [
  { path: '/dashboard', title: 'Панель управления', icon: <SettingsIcon /> },
  { path: '/patients', title: 'Пациенты', icon: <PersonIcon /> },
  { path: '/staff', title: 'Персонал', icon: <PersonIcon /> },
  { path: '/schedule', title: 'Расписание', icon: <CalendarTodayIcon /> },
  { path: '/clinical', title: 'Клиническая документация', icon: <DescriptionIcon /> },
  { path: '/messages', title: 'Сообщения', icon: <DescriptionIcon /> },
  { path: '/reports-analytics', title: 'Отчеты и аналитика', icon: <DescriptionIcon /> },
  { path: '/admin', title: 'Администрирование', icon: <SettingsIcon /> },
]

interface GlobalSearchBarProps {
  open: boolean
  onClose: () => void
}

export const GlobalSearchBar: React.FC<GlobalSearchBarProps> = ({ open, onClose }) => {
  const navigate = useNavigate()
  const theme = useTheme()
  const [query, setQuery] = useState('')
  const inputRef = useRef<HTMLInputElement>(null)

  const { data: patients = [] } = useQuery({
    queryKey: ['patients-search', query],
    queryFn: async () => {
      const result = await patientsService.getAll({ search: query, pageSize: 5 })
      return result.items || result.data || result || []
    },
    enabled: query.length >= 2 && open,
  })

  const results: SearchResult[] = React.useMemo(() => {
    const lowerQuery = query.toLowerCase().trim()
    if (!lowerQuery) return []

    const searchResults: SearchResult[] = []

    const matchedPages = pages.filter(
      (page) => page.title.toLowerCase().includes(lowerQuery)
    )
    matchedPages.forEach((page) => {
      searchResults.push({
        id: `page-${page.path}`,
        type: 'page',
        title: page.title,
        icon: page.icon,
        path: page.path,
      })
    })

    patients.forEach((patient: any) => {
      const fullName = `${patient.lastName || ''} ${patient.firstName || ''} ${patient.middleName || ''}`.trim()
      const birthDate = patient.birthDate || patient.dateOfBirth
      const formattedDate = birthDate
        ? format(new Date(birthDate), 'dd.MM.yyyy', { locale: ru })
        : ''
      searchResults.push({
        id: `patient-${patient.id}`,
        type: 'patient',
        title: fullName,
        subtitle: formattedDate ? `Дата рождения: ${formattedDate}` : undefined,
        icon: <PersonIcon />,
        path: `/patients/${patient.id}`,
      })
    })

    return searchResults
  }, [query, patients])

  useEffect(() => {
    if (open) {
      setTimeout(() => {
        inputRef.current?.focus()
      }, 100)
      setQuery('')
    }
  }, [open])

  useEffect(() => {
    const handleKeyDown = (e: KeyboardEvent) => {
      if ((e.ctrlKey || e.metaKey) && e.key === 'k') {
        e.preventDefault()
      }
      if (e.key === 'Escape' && open) {
        onClose()
      }
    }

    window.addEventListener('keydown', handleKeyDown)
    return () => window.removeEventListener('keydown', handleKeyDown)
  }, [open, onClose])

  const handleSelect = (result: SearchResult) => {
    navigate(result.path)
    onClose()
    setQuery('')
  }

  const groupedResults = React.useMemo(() => {
    const groups: Record<string, SearchResult[]> = {
      Страницы: [],
      Пациенты: [],
    }

    results.forEach((result) => {
      if (result.type === 'page') {
        groups['Страницы'].push(result)
      } else if (result.type === 'patient') {
        groups['Пациенты'].push(result)
      }
    })

    return Object.entries(groups).filter(([_, items]) => items.length > 0)
  }, [results])

  return (
    <Dialog
      open={open}
      onClose={onClose}
      maxWidth="md"
      fullWidth
      PaperProps={{
        sx: {
          borderRadius: 3,
          mt: 8,
          maxHeight: '80vh',
          overflow: 'hidden',
        },
      }}
    >
      <DialogContent sx={{ p: 0 }}>
        <Box sx={{ display: 'flex', flexDirection: 'column', height: '100%' }}>
          <Box sx={{ p: 2, borderBottom: `1px solid ${alpha(theme.palette.divider, 0.1)}`, flexShrink: 0 }}>
            <TextField
              inputRef={inputRef}
              fullWidth
              placeholder="Поиск по пациентам, страницам..."
              value={query}
              onChange={(e) => setQuery(e.target.value)}
              variant="outlined"
              size="small"
              InputProps={{
                startAdornment: (
                  <InputAdornment position="start">
                    <SearchIcon sx={{ color: 'text.secondary' }} />
                  </InputAdornment>
                ),
                endAdornment: query ? (
                  <InputAdornment position="end">
                    <Chip
                      label="Esc"
                      size="small"
                      sx={{ height: 20, fontSize: '0.7rem' }}
                    />
                  </InputAdornment>
                ) : undefined,
              }}
              sx={{
                '& .MuiOutlinedInput-root': {
                  borderRadius: 2,
                },
              }}
            />
          </Box>
          <Box sx={{ maxHeight: '60vh', overflow: 'auto', flex: 1 }}>
            {query.length < 2 ? (
              <Box sx={{ p: 3, textAlign: 'center' }}>
                <Typography variant="body2" color="text.secondary">
                  Введите минимум 2 символа для поиска
                </Typography>
              </Box>
            ) : results.length === 0 ? (
              <Box sx={{ p: 3, textAlign: 'center' }}>
                <Typography variant="body2" color="text.secondary">
                  Ничего не найдено
                </Typography>
              </Box>
            ) : (
              <>
                {groupedResults.map(([groupName, items], groupIndex) => (
                  <React.Fragment key={groupName}>
                    {groupIndex > 0 && <Divider />}
                    <Box sx={{ p: 1 }}>
                      <Typography
                        variant="caption"
                        sx={{
                          px: 2,
                          py: 1,
                          color: 'text.secondary',
                          fontWeight: 600,
                          textTransform: 'uppercase',
                          fontSize: '0.7rem',
                          letterSpacing: 1,
                        }}
                      >
                        {groupName}
                      </Typography>
                      <List sx={{ p: 0 }}>
                        {items.map((result) => (
                          <ListItemButton
                            key={result.id}
                            onClick={() => handleSelect(result)}
                            sx={{
                              borderRadius: 1,
                              mx: 1,
                              mb: 0.5,
                              '&:hover': {
                                backgroundColor: alpha(theme.palette.primary.main, 0.08),
                              },
                            }}
                          >
                            <ListItemIcon
                              sx={{
                                minWidth: 40,
                                color: theme.palette.primary.main,
                              }}
                            >
                              {result.icon}
                            </ListItemIcon>
                            <ListItemText
                              primary={result.title}
                              secondary={result.subtitle}
                              primaryTypographyProps={{
                                fontWeight: 500,
                              }}
                              secondaryTypographyProps={{
                                variant: 'caption',
                                color: 'text.secondary',
                              }}
                            />
                          </ListItemButton>
                        ))}
                      </List>
                    </Box>
                  </React.Fragment>
                ))}
              </>
            )}
          </Box>
        </Box>
      </DialogContent>
    </Dialog>
  )
}
