import React, { useState, useMemo, useEffect } from 'react'
import {
  Paper,
  Typography,
  Box,
  Stack,
  List,
  ListItem,
  ListItemButton,
  ListItemIcon,
  ListItemText,
  IconButton,
  alpha,
  useTheme,
  CircularProgress,
  Alert,
  Tooltip,
  Menu,
  MenuItem,
  Fab,
  TextField,
  InputAdornment,
  Chip,
  FormControl,
  InputLabel,
  Select,
  Tabs,
  Tab,
  Divider,
  Collapse,
} from '@mui/material'
import ExpandMoreIcon from '@mui/icons-material/ExpandMore'
import ExpandLessIcon from '@mui/icons-material/ExpandLess'
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query'
import { useNavigate } from 'react-router-dom'
import { format, parseISO } from 'date-fns'
import { ru } from 'date-fns/locale'
import DescriptionIcon from '@mui/icons-material/Description'
import FileCopyIcon from '@mui/icons-material/FileCopy'
import EditIcon from '@mui/icons-material/Edit'
import DeleteIcon from '@mui/icons-material/Delete'
import MoreVertIcon from '@mui/icons-material/MoreVert'
import AddIcon from '@mui/icons-material/Add'
import ContentCopyIcon from '@mui/icons-material/ContentCopy'
import SearchIcon from '@mui/icons-material/Search'
import FilterListIcon from '@mui/icons-material/FilterList'
import StarIcon from '@mui/icons-material/Star'
import HistoryIcon from '@mui/icons-material/History'
import { smartAssessmentsService } from '@/services/smartAssessments.service'
import { documentGenerationService, type DocumentTemplate } from '@/services/documentGeneration.service'
import type { DocTemplate } from '@/types/smartAssessments.types'
import { AssessmentSpecialty } from '@/types/smartAssessments.types'
import { toast } from '@/utils/toast'
import { TemplateUseDialog } from './TemplateUseDialog'
import { TemplateManagementDialog } from './TemplateManagementDialog'
import { getTemplateUsageStats, recordTemplateUsage, getTemplateUsage } from '@/utils/templateUsageTracker'
import { api } from '@/services/api'
import { useAuthStore } from '@/stores/authStore'

// Лейблы специальностей (импортируем из TemplateManagementDialog или создаем здесь)
const SPECIALTY_LABELS: Partial<Record<AssessmentSpecialty, string>> = {
  [AssessmentSpecialty.RehabDoctor]: 'Врач ФРМ',
  [AssessmentSpecialty.Logopedist]: 'Логопед',
  [AssessmentSpecialty.Psychologist]: 'Психолог',
  [AssessmentSpecialty.Ergotherapist]: 'Эрготерапевт',
  [AssessmentSpecialty.PhysicalTherapist]: 'Физический терапевт',
  [AssessmentSpecialty.Nurse]: 'Медсестра',
  [AssessmentSpecialty.Orthopedist]: 'Травматолог-ортопед',
  [AssessmentSpecialty.Neurologist]: 'Невролог',
  [AssessmentSpecialty.Therapist]: 'Терапевт',
  [AssessmentSpecialty.Pediatrician]: 'Педиатр',
  [AssessmentSpecialty.Cardiologist]: 'Кардиолог',
  [AssessmentSpecialty.Pulmonologist]: 'Пульмонолог',
  [AssessmentSpecialty.Endocrinologist]: 'Эндокринолог',
  [AssessmentSpecialty.Rheumatologist]: 'Ревматолог',
  [AssessmentSpecialty.Ophthalmologist]: 'Офтальмолог',
  [AssessmentSpecialty.Otolaryngologist]: 'Оториноларинголог',
  [AssessmentSpecialty.Urologist]: 'Уролог',
  [AssessmentSpecialty.Gynecologist]: 'Гинеколог',
  [AssessmentSpecialty.Psychiatrist]: 'Психиатр',
  [AssessmentSpecialty.Nutritionist]: 'Диетолог',
  [AssessmentSpecialty.SocialWorker]: 'Социальный работник',
  [AssessmentSpecialty.Other]: 'Другое',
}

export const TemplatesWidget = () => {
  const theme = useTheme()
  const navigate = useNavigate()
  const queryClient = useQueryClient()
  const { user } = useAuthStore()
  const [menuAnchor, setMenuAnchor] = useState<null | HTMLElement>(null)
  const [selectedTemplate, setSelectedTemplate] = useState<{ id: string; type: 'smart' | 'document' } | null>(null)
  const [useTemplateDialogOpen, setUseTemplateDialogOpen] = useState(false)
  const [templateToUse, setTemplateToUse] = useState<DocTemplate | null>(null)
  const [managementDialogOpen, setManagementDialogOpen] = useState(false)
  const [templateToManage, setTemplateToManage] = useState<DocTemplate | null>(null)
  const [managementMode, setManagementMode] = useState<'create' | 'edit'>('create')
  const [searchQuery, setSearchQuery] = useState('')
  const [selectedSpecialty, setSelectedSpecialty] = useState<AssessmentSpecialty | 'all'>('all')
  const [sortBy, setSortBy] = useState<'recent' | 'frequent' | 'name'>('recent')
  const [isSeeding, setIsSeeding] = useState(false)
  const [expanded, setExpanded] = useState(false)

  // Проверяем, является ли пользователь администратором
  const isAdminUser = user?.roles?.some(role => 
    role.toLowerCase() === 'admin' || role.toLowerCase() === 'administrator'
  ) || false

  // Загружаем шаблоны умных осмотров
  const { data: smartTemplates = [], isLoading: smartLoading } = useQuery({
    queryKey: ['smart-templates'],
    queryFn: () => smartAssessmentsService.getTemplates(),
  })

  // Загружаем шаблоны генерации документов
  const { data: documentTemplates = [], isLoading: documentLoading } = useQuery({
    queryKey: ['document-templates'],
    queryFn: () => documentGenerationService.getTemplates(),
  })

  const isLoading = smartLoading || documentLoading

  // Получаем статистику использования
  const usageStats = useMemo(() => getTemplateUsageStats(), [])

  // Объединяем шаблоны с данными об использовании
  const allTemplates = React.useMemo(() => {
    const smart = smartTemplates.map((t: DocTemplate) => {
      const usage = getTemplateUsage(t.id, 'smart')
      return {
        id: t.id,
        name: t.title,
        description: t.description,
        type: 'smart' as const,
        specialty: t.specialty,
        visitStage: t.visitStage,
        lastUsed: usage?.lastUsed || null,
        useCount: usage?.useCount || 0,
      }
    })

    const docs = documentTemplates.map((t: DocumentTemplate) => {
      const usage = getTemplateUsage(t.id, 'document')
      return {
        id: t.id,
        name: t.name,
        description: t.description,
        type: 'document' as const,
        category: t.category,
        lastUsed: usage?.lastUsed || null,
        useCount: usage?.useCount || 0,
      }
    })

    return [...smart, ...docs]
  }, [smartTemplates, documentTemplates])

  // Фильтрация и сортировка шаблонов
  const filteredAndSortedTemplates = useMemo(() => {
    let filtered = allTemplates

    // Поиск по названию и описанию
    if (searchQuery.trim()) {
      const query = searchQuery.toLowerCase().trim()
      filtered = filtered.filter(
        (t) =>
          t.name.toLowerCase().includes(query) ||
          (t.description && t.description.toLowerCase().includes(query))
      )
    }

    // Фильтрация по специальности
    if (selectedSpecialty !== 'all') {
      filtered = filtered.filter((t) => t.type === 'smart' && t.specialty === selectedSpecialty)
    }

    // Сортировка
    const sorted = [...filtered].sort((a, b) => {
      if (sortBy === 'recent') {
        if (!a.lastUsed && !b.lastUsed) return 0
        if (!a.lastUsed) return 1
        if (!b.lastUsed) return -1
        return new Date(b.lastUsed).getTime() - new Date(a.lastUsed).getTime()
      } else if (sortBy === 'frequent') {
        return (b.useCount || 0) - (a.useCount || 0)
      } else {
        // По имени
        return a.name.localeCompare(b.name, 'ru')
      }
    })

    return sorted
  }, [allTemplates, searchQuery, selectedSpecialty, sortBy])

  // Последние использованные (топ 5)
  const recentTemplates = useMemo(() => {
    return allTemplates
      .filter((t) => t.lastUsed)
      .sort((a, b) => new Date(b.lastUsed!).getTime() - new Date(a.lastUsed!).getTime())
      .slice(0, 5)
  }, [allTemplates])

  // Часто используемые (топ 5)
  const frequentTemplates = useMemo(() => {
    return allTemplates
      .filter((t) => t.useCount > 0)
      .sort((a, b) => (b.useCount || 0) - (a.useCount || 0))
      .slice(0, 5)
  }, [allTemplates])

  // Мутация для удаления шаблона
  const deleteMutation = useMutation({
    mutationFn: (id: string) => smartAssessmentsService.deleteTemplate(id),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['smart-templates'] })
      queryClient.invalidateQueries({ queryKey: ['smartAssessmentTemplates'] })
      toast.success('Шаблон успешно удален')
      setMenuAnchor(null)
    },
    onError: (error: any) => {
      toast.error(`Ошибка удаления шаблона: ${error.message || 'Неизвестная ошибка'}`)
    },
  })

  const handleUseTemplate = (template: typeof allTemplates[0]) => {
    // Записываем использование шаблона
    recordTemplateUsage(template.id, template.type)
    
    if (template.type === 'smart') {
      // Находим полный объект шаблона
      const fullTemplate = smartTemplates.find((t: DocTemplate) => t.id === template.id)
      if (fullTemplate) {
        setTemplateToUse(fullTemplate)
        setUseTemplateDialogOpen(true)
      } else {
        toast.warning('Шаблон не найден')
      }
    } else {
      // Для шаблонов документов переходим на страницу генерации
      navigate('/document-generation')
      toast.info('Шаблон готов к использованию')
    }
    setMenuAnchor(null)
  }

  const handleEditTemplate = (template: typeof allTemplates[0]) => {
    if (template.type === 'smart') {
      const fullTemplate = smartTemplates.find((t: DocTemplate) => t.id === template.id)
      if (fullTemplate) {
        setTemplateToManage(fullTemplate)
        setManagementMode('edit')
        setManagementDialogOpen(true)
      }
    } else {
      toast.warning('Редактирование шаблонов документов пока не поддерживается')
    }
    setMenuAnchor(null)
  }

  const handleDeleteTemplate = (template: typeof allTemplates[0]) => {
    if (template.type === 'smart') {
      if (window.confirm(`Вы уверены, что хотите удалить шаблон "${template.name}"?`)) {
        deleteMutation.mutate(template.id)
      }
    } else {
      toast.warning('Удаление шаблонов документов пока не поддерживается')
    }
    setMenuAnchor(null)
  }

  const handleCreateTemplate = () => {
    setTemplateToManage(null)
    setManagementMode('create')
    setManagementDialogOpen(true)
  }

  const handleDuplicateTemplate = async (template: typeof allTemplates[0]) => {
    if (template.type === 'smart') {
      try {
        // Загружаем полный шаблон
        const fullTemplate = await smartAssessmentsService.getTemplate(template.id)
        
        // Создаем копию с новыми данными
        const duplicatedTemplate: DocTemplate = {
          ...fullTemplate,
          id: '', // Новый ID будет создан при сохранении
          code: `${fullTemplate.code}_COPY_${Date.now()}`,
          title: `${fullTemplate.title} (Копия)`,
        }
        
        setTemplateToManage(duplicatedTemplate)
        setManagementMode('create')
        setManagementDialogOpen(true)
        toast.success('Шаблон скопирован. Заполните форму и сохраните.')
      } catch (error: any) {
        toast.error(`Ошибка дублирования шаблона: ${error.message || 'Неизвестная ошибка'}`)
      }
    } else {
      toast.warning('Дублирование шаблонов документов пока не поддерживается')
    }
    setMenuAnchor(null)
  }

  const handleMenuOpen = (event: React.MouseEvent<HTMLElement>, template: typeof allTemplates[0]) => {
    event.stopPropagation()
    setMenuAnchor(event.currentTarget)
    setSelectedTemplate({ id: template.id, type: template.type })
  }

  const handleMenuClose = () => {
    setMenuAnchor(null)
    setSelectedTemplate(null)
  }

  // Функция для запуска seeder шаблонов
  const handleSeedTemplates = async () => {
    if (!window.confirm('Загрузить все шаблоны из базы данных? Это добавит новые шаблоны для всех специалистов.')) {
      return
    }

    setIsSeeding(true)
    try {
      const response = await api.post('/seed/smart-templates')
      toast.success('Шаблоны успешно загружены!')
      // Обновляем список шаблонов
      queryClient.invalidateQueries({ queryKey: ['smart-templates'] })
    } catch (error: any) {
      console.error('Ошибка загрузки шаблонов:', error)
      toast.error(`Ошибка: ${error.response?.data?.error || error.message || 'Неизвестная ошибка'}`)
    } finally {
      setIsSeeding(false)
    }
  }

  return (
    <Paper
      elevation={2}
      sx={{
        p: 1.5,
        borderRadius: 2,
        background: `linear-gradient(135deg, ${alpha(theme.palette.warning.main, 0.05)} 0%, ${alpha(
          theme.palette.background.paper,
          1
        )} 100%)`,
      }}
    >
      {/* Компактный заголовок с кнопкой разворачивания */}
      <Stack 
        direction="row" 
        alignItems="center" 
        spacing={1}
        sx={{ 
          cursor: 'pointer',
          userSelect: 'none',
        }}
        onClick={() => setExpanded(!expanded)}
      >
        <DescriptionIcon color="warning" sx={{ fontSize: 20 }} />
        <Typography variant="body2" fontWeight={600} sx={{ flex: 1 }}>
          Шаблоны документов
        </Typography>
        <Chip 
          label={allTemplates.length} 
          size="small" 
          color="warning" 
          sx={{ height: 20, fontSize: '0.7rem' }} 
        />
        {isAdminUser && (
          <Tooltip title="Загрузить все шаблоны из базы данных">
            <IconButton
              onClick={(e) => {
                e.stopPropagation()
                handleSeedTemplates()
              }}
              disabled={isSeeding}
              color="primary"
              size="small"
              sx={{ p: 0.5 }}
            >
              {isSeeding ? <CircularProgress size={16} /> : <AddIcon sx={{ fontSize: 18 }} />}
            </IconButton>
          </Tooltip>
        )}
        {allTemplates.length > 0 && (
          <IconButton
            size="small"
            onClick={(e) => {
              e.stopPropagation()
              setExpanded(!expanded)
            }}
            sx={{ p: 0.5 }}
          >
            {expanded ? <ExpandLessIcon fontSize="small" /> : <ExpandMoreIcon fontSize="small" />}
          </IconButton>
        )}
      </Stack>

      {/* Выдвигающийся список */}
      <Collapse in={expanded || allTemplates.length === 0}>
        <Box sx={{ mt: 1 }}>

          {isLoading ? (
            <Box sx={{ display: 'flex', justifyContent: 'center', py: 2 }}>
              <CircularProgress size={24} />
            </Box>
          ) : allTemplates.length === 0 ? (
        <Stack spacing={2} sx={{ mt: 2 }}>
          <Alert severity="info">
            <Typography variant="body2" fontWeight={500} gutterBottom>
              Шаблоны документов не найдены
            </Typography>
            <Typography variant="body2">
              Создайте шаблон, нажав кнопку "+" в правом нижнем углу, или обратитесь к администратору.
            </Typography>
          </Alert>
          <Alert severity="success" icon={<DescriptionIcon />}>
            <Typography variant="body2" fontWeight={500} gutterBottom>
              Как использовать шаблоны:
            </Typography>
            <Typography variant="body2" component="div">
              <ol style={{ margin: 0, paddingLeft: 20 }}>
                <li>Выберите шаблон из списка</li>
                <li>Нажмите кнопку "Использовать" (иконка копии)</li>
                <li>Выберите пациента из ЭМК</li>
                <li>Документ будет создан автоматически</li>
              </ol>
            </Typography>
          </Alert>
        </Stack>
      ) : (
        <>
          {/* Поиск и фильтры */}
          <Stack spacing={2} sx={{ mb: 2 }}>
            <TextField
              fullWidth
              size="small"
              placeholder="Поиск шаблона по названию или описанию..."
              value={searchQuery}
              onChange={(e) => setSearchQuery(e.target.value)}
              InputProps={{
                startAdornment: (
                  <InputAdornment position="start">
                    <SearchIcon fontSize="small" />
                  </InputAdornment>
                ),
              }}
            />

            <Stack direction="row" spacing={2} alignItems="center" flexWrap="wrap">
              <FormControl size="small" sx={{ minWidth: 200 }}>
                <InputLabel>Специальность</InputLabel>
                <Select
                  value={selectedSpecialty}
                  label="Специальность"
                  onChange={(e) => setSelectedSpecialty(e.target.value as AssessmentSpecialty | 'all')}
                >
                  <MenuItem value="all">Все специальности</MenuItem>
                  {Object.entries(SPECIALTY_LABELS).map(([value, label]) => (
                    <MenuItem key={value} value={parseInt(value)}>
                      {label}
                    </MenuItem>
                  ))}
                </Select>
              </FormControl>

              <FormControl size="small" sx={{ minWidth: 200 }}>
                <InputLabel>Сортировка</InputLabel>
                <Select
                  value={sortBy}
                  label="Сортировка"
                  onChange={(e) => setSortBy(e.target.value as 'recent' | 'frequent' | 'name')}
                >
                  <MenuItem value="recent">
                    <Stack direction="row" spacing={1} alignItems="center">
                      <HistoryIcon fontSize="small" />
                      <span>Последние использованные</span>
                    </Stack>
                  </MenuItem>
                  <MenuItem value="frequent">
                    <Stack direction="row" spacing={1} alignItems="center">
                      <StarIcon fontSize="small" />
                      <span>Часто используемые</span>
                    </Stack>
                  </MenuItem>
                  <MenuItem value="name">По алфавиту</MenuItem>
                </Select>
              </FormControl>
            </Stack>
          </Stack>

          {/* Последние и часто используемые */}
          {(recentTemplates.length > 0 || frequentTemplates.length > 0) && (
            <Stack spacing={1} sx={{ mb: 2 }}>
              {recentTemplates.length > 0 && (
                <Box>
                  <Typography variant="caption" color="text.secondary" sx={{ mb: 0.5, display: 'block' }}>
                    <HistoryIcon fontSize="small" sx={{ verticalAlign: 'middle', mr: 0.5 }} />
                    Последние использованные:
                  </Typography>
                  <Stack direction="row" spacing={0.5} flexWrap="wrap">
                    {recentTemplates.map((t) => (
                      <Chip
                        key={`recent-${t.id}`}
                        label={t.name}
                        size="small"
                        onClick={() => handleUseTemplate(t)}
                        sx={{ cursor: 'pointer' }}
                      />
                    ))}
                  </Stack>
                </Box>
              )}
              {frequentTemplates.length > 0 && (
                <Box>
                  <Typography variant="caption" color="text.secondary" sx={{ mb: 0.5, display: 'block' }}>
                    <StarIcon fontSize="small" sx={{ verticalAlign: 'middle', mr: 0.5 }} />
                    Часто используемые:
                  </Typography>
                  <Stack direction="row" spacing={0.5} flexWrap="wrap">
                    {frequentTemplates.map((t) => (
                      <Chip
                        key={`frequent-${t.id}`}
                        label={`${t.name} (${t.useCount})`}
                        size="small"
                        onClick={() => handleUseTemplate(t)}
                        sx={{ cursor: 'pointer' }}
                      />
                    ))}
                  </Stack>
                </Box>
              )}
            </Stack>
          )}

          <Divider sx={{ my: 2 }} />

          <Typography variant="subtitle2" color="text.secondary" sx={{ mb: 1 }}>
            Найдено шаблонов: {filteredAndSortedTemplates.length} из {allTemplates.length}
          </Typography>
          <List sx={{ p: 0, maxHeight: '400px', overflow: 'auto' }}>
            {filteredAndSortedTemplates.length === 0 ? (
              <Alert severity="info" sx={{ mt: 2 }}>
                Шаблоны не найдены. Попробуйте изменить параметры поиска или фильтры.
              </Alert>
            ) : (
              filteredAndSortedTemplates.map((template) => (
              <ListItem
                key={`${template.type}-${template.id}`}
                disablePadding
                secondaryAction={
                  <Stack direction="row" spacing={0.5}>
                    <Tooltip title="Использовать шаблон">
                      <IconButton
                        edge="end"
                        size="small"
                        onClick={(e) => {
                          e.stopPropagation()
                          handleUseTemplate(template)
                        }}
                      >
                        <FileCopyIcon fontSize="small" />
                      </IconButton>
                    </Tooltip>
                    <IconButton
                      edge="end"
                      size="small"
                      onClick={(e) => handleMenuOpen(e, template)}
                    >
                      <MoreVertIcon fontSize="small" />
                    </IconButton>
                  </Stack>
                }
                sx={{
                  mb: 1,
                  borderRadius: 1,
                  border: `1px solid ${alpha(theme.palette.divider, 0.1)}`,
                  '&:hover': {
                    borderColor: theme.palette.primary.main,
                    backgroundColor: alpha(theme.palette.primary.main, 0.05),
                  },
                }}
              >
                <ListItemButton onClick={() => handleUseTemplate(template)}>
                  <ListItemIcon>
                    <DescriptionIcon color="action" />
                  </ListItemIcon>
                  <ListItemText
                    primary={
                      <Typography variant="subtitle2" fontWeight={600}>
                        {template.name}
                      </Typography>
                    }
                    secondary={
                      <Typography variant="caption" color="text.secondary" component="div">
                        {template.description || (template.type === 'smart' ? 'Умный осмотр' : 'Шаблон документа')}
                        {template.type === 'smart' && template.specialty && (
                          <Chip
                            label={SPECIALTY_LABELS[template.specialty] || `Специальность ${template.specialty}`}
                            size="small"
                            variant="outlined"
                            sx={{ height: 20, fontSize: '0.65rem', ml: 0.5, display: 'inline-flex' }}
                          />
                        )}
                        {template.lastUsed && (
                          <Typography variant="caption" color="text.secondary" component="span" sx={{ ml: 0.5 }}>
                            • {format(new Date(template.lastUsed), 'dd.MM.yyyy HH:mm', { locale: ru })}
                          </Typography>
                        )}
                        {template.useCount > 0 && (
                          <Typography variant="caption" color="primary" component="span" sx={{ ml: 0.5 }}>
                            • Использован {template.useCount} {template.useCount === 1 ? 'раз' : template.useCount < 5 ? 'раза' : 'раз'}
                          </Typography>
                        )}
                      </Typography>
                    }
                  />
                </ListItemButton>
              </ListItem>
              ))
            )}
          </List>

          <Box sx={{ mt: 2 }}>
            <Alert severity="info" sx={{ mb: 2 }}>
              <Typography variant="body2" fontWeight={500} gutterBottom>
                💡 Как использовать шаблон:
              </Typography>
              <Typography variant="body2" component="div">
                <ol style={{ margin: 0, paddingLeft: 20 }}>
                  <li>Нажмите кнопку <strong>"Использовать"</strong> (иконка копии) рядом с шаблоном</li>
                  <li>В открывшемся окне начните вводить ФИО пациента (минимум 2 символа)</li>
                  <li>Выберите пациента из списка</li>
                  <li>Нажмите <strong>"Создать документ"</strong> - система автоматически:
                    <ul style={{ marginTop: 4, paddingLeft: 20 }}>
                      <li>Создаст случай обслуживания (если нужно)</li>
                      <li>Заполнит данные из предыдущих осмотров</li>
                      <li>Сохранит документ в ЭМК, Клинику и Мой кабинет</li>
                    </ul>
                  </li>
                </ol>
              </Typography>
            </Alert>
            <Typography variant="body2" color="text.secondary" sx={{ textAlign: 'center', mt: 2 }}>
              Всего шаблонов: {allTemplates.length} | 
              Показано: {filteredAndSortedTemplates.length} | 
              Последних использованных: {recentTemplates.length} | 
              Часто используемых: {frequentTemplates.length}
            </Typography>
          </Box>
        </>
      )}
        </Box>
      </Collapse>

      {/* Меню действий с шаблоном */}
      <Menu
        anchorEl={menuAnchor}
        open={Boolean(menuAnchor)}
        onClose={handleMenuClose}
      >
        {selectedTemplate && (
          <>
            <MenuItem
              onClick={() => {
                const template = allTemplates.find(t => t.id === selectedTemplate.id && t.type === selectedTemplate.type)
                if (template) {
                  handleDuplicateTemplate(template)
                }
              }}
            >
              <ContentCopyIcon sx={{ mr: 1, fontSize: 18 }} />
              Дублировать
            </MenuItem>
            <MenuItem
              onClick={() => {
                const template = allTemplates.find(t => t.id === selectedTemplate.id && t.type === selectedTemplate.type)
                if (template) {
                  handleEditTemplate(template)
                }
              }}
            >
              <EditIcon sx={{ mr: 1, fontSize: 18 }} />
              Редактировать
            </MenuItem>
            <MenuItem
              onClick={() => {
                const template = allTemplates.find(t => t.id === selectedTemplate.id && t.type === selectedTemplate.type)
                if (template) {
                  handleDeleteTemplate(template)
                }
              }}
              sx={{ color: 'error.main' }}
              disabled={deleteMutation.isPending}
            >
              <DeleteIcon sx={{ mr: 1, fontSize: 18 }} />
              Удалить
            </MenuItem>
          </>
        )}
      </Menu>

      {/* Кнопка создания шаблона */}
      <Tooltip title="Создать новый шаблон">
        <Fab
          color="primary"
          size="medium"
          onClick={handleCreateTemplate}
          sx={{
            position: 'absolute',
            bottom: 16,
            right: 16,
            zIndex: 10,
          }}
        >
          <AddIcon />
        </Fab>
      </Tooltip>

      {/* Диалог использования шаблона */}
      <TemplateUseDialog
        open={useTemplateDialogOpen}
        template={templateToUse}
        onClose={() => {
          setUseTemplateDialogOpen(false)
          setTemplateToUse(null)
        }}
        onSuccess={() => {
          queryClient.invalidateQueries({ queryKey: ['my-draft-documents'] })
        }}
      />

      {/* Диалог управления шаблоном */}
      <TemplateManagementDialog
        open={managementDialogOpen}
        template={templateToManage}
        mode={managementMode}
        onClose={() => {
          setManagementDialogOpen(false)
          setTemplateToManage(null)
        }}
        onSuccess={() => {
          queryClient.invalidateQueries({ queryKey: ['smart-templates'] })
        }}
      />
    </Paper>
  )
}



