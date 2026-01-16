import React, { useState, useEffect, useRef } from 'react'
import {
  Dialog,
  DialogTitle,
  DialogContent,
  DialogActions,
  Button,
  TextField,
  Box,
  Typography,
  Stack,
  FormControl,
  InputLabel,
  Select,
  MenuItem,
  Alert,
  CircularProgress,
  Divider,
  Grid,
  IconButton,
  Tooltip,
} from '@mui/material'
import { useMutation, useQueryClient } from '@tanstack/react-query'
import { smartAssessmentsService } from '@/services/smartAssessments.service'

// Fallback компонент для случая, если Monaco Editor не загружен
const EditorFallback = ({ value, onChange, height, ...props }: any) => {
  // Фильтруем props, которые не нужны для TextField
  const {
    defaultLanguage,
    onMount,
    theme,
    options,
    ...textFieldProps
  } = props

  return (
    <TextField
      multiline
      rows={Math.floor(parseInt(height?.replace('px', '') || '400') / 24) || 15}
      value={value}
      onChange={(e) => onChange?.(e.target.value)}
      sx={{
        fontFamily: 'monospace',
        fontSize: '0.875rem',
        '& .MuiInputBase-input': {
          fontFamily: 'monospace',
        },
      }}
      {...textFieldProps}
    />
  )
}

// Динамический импорт Monaco Editor
let Editor: any = EditorFallback
try {
  // @ts-ignore - Monaco Editor может быть не установлен
  const MonacoEditorModule = require('@monaco-editor/react')
  Editor = MonacoEditorModule.default || MonacoEditorModule
} catch (e) {
  // Используем fallback
  console.warn('Monaco Editor не найден, используется TextField fallback')
}
import { TemplateSchemaPreview } from './TemplateSchemaPreview'
import { ErrorBoundary } from '@/components/common/ErrorBoundary'
import type { DocTemplate } from '@/types/smartAssessments.types'
import { AssessmentSpecialty, VisitStage } from '@/types/smartAssessments.types'
import { toast } from '@/utils/toast'
import CheckCircleIcon from '@mui/icons-material/CheckCircle'
import ErrorIcon from '@mui/icons-material/Error'
import InfoIcon from '@mui/icons-material/Info'

interface TemplateManagementDialogProps {
  open: boolean
  template: DocTemplate | null
  mode: 'create' | 'edit'
  onClose: () => void
  onSuccess?: () => void
}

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

const VISIT_STAGE_LABELS: Record<VisitStage, string> = {
  [VisitStage.Initial]: 'Первичный',
  [VisitStage.FollowUp]: 'Повторный',
  [VisitStage.Discharge]: 'Заключительный',
}

export const TemplateManagementDialog: React.FC<TemplateManagementDialogProps> = ({
  open,
  template,
  mode,
  onClose,
  onSuccess,
}) => {
  const queryClient = useQueryClient()
  const [formData, setFormData] = useState({
    code: '',
    title: '',
    description: '',
    specialty: AssessmentSpecialty.RehabDoctor,
    visitStage: VisitStage.Initial,
    schema: '{}',
    printTemplate: '',
    displayOrder: 0,
  })
  const [schemaValidation, setSchemaValidation] = useState<{ valid: boolean; error?: string } | null>(null)
  const [previewSchema, setPreviewSchema] = useState<string>('{}')
  const editorRef = useRef<any>(null)

  useEffect(() => {
    if (template && mode === 'edit') {
      const schema = template.schema || '{}'
      // Форматируем JSON для лучшей читаемости
      try {
        const parsed = JSON.parse(schema)
        const formatted = JSON.stringify(parsed, null, 2)
        setFormData({
          code: template.code || '',
          title: template.title || '',
          description: template.description || '',
          specialty: template.specialty,
          visitStage: template.visitStage,
          schema: formatted,
          printTemplate: template.printTemplate || '',
          displayOrder: template.displayOrder || 0,
        })
        setPreviewSchema(formatted)
      } catch {
        setFormData({
          code: template.code || '',
          title: template.title || '',
          description: template.description || '',
          specialty: template.specialty,
          visitStage: template.visitStage,
          schema: schema,
          printTemplate: template.printTemplate || '',
          displayOrder: template.displayOrder || 0,
        })
        setPreviewSchema(schema)
      }
    } else {
      setFormData({
        code: '',
        title: '',
        description: '',
        specialty: AssessmentSpecialty.RehabDoctor,
        visitStage: VisitStage.Initial,
        schema: '{}',
        printTemplate: '',
        displayOrder: 0,
      })
      setPreviewSchema('{}')
    }
    setSchemaValidation(null)
  }, [template, mode, open])

  const createMutation = useMutation({
    mutationFn: (dto: any) => smartAssessmentsService.createTemplate(dto),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['smart-templates'] })
      queryClient.invalidateQueries({ queryKey: ['smartAssessmentTemplates'] })
      toast.success('Шаблон успешно создан')
      onSuccess?.()
      onClose()
    },
    onError: (error: any) => {
      toast.error(`Ошибка создания шаблона: ${error.message || 'Неизвестная ошибка'}`)
    },
  })

  const updateMutation = useMutation({
    mutationFn: ({ id, dto }: { id: string; dto: any }) => smartAssessmentsService.updateTemplate(id, dto),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['smart-templates'] })
      queryClient.invalidateQueries({ queryKey: ['smartAssessmentTemplates'] })
      queryClient.invalidateQueries({ queryKey: ['smartAssessmentTemplate', template?.id] })
      toast.success('Шаблон успешно обновлен')
      onSuccess?.()
      onClose()
    },
    onError: (error: any) => {
      toast.error(`Ошибка обновления шаблона: ${error.message || 'Неизвестная ошибка'}`)
    },
  })

  const handleValidateJSON = () => {
    try {
      const parsed = JSON.parse(formData.schema)
      
      // Проверяем базовую структуру JSON Schema
      if (parsed.type !== 'object') {
        setSchemaValidation({ valid: false, error: 'Корневой тип должен быть "object"' })
        toast.warning('JSON Schema должен иметь type: "object"')
        return
      }
      
      if (!parsed.properties || typeof parsed.properties !== 'object') {
        setSchemaValidation({ valid: false, error: 'Отсутствует свойство "properties"' })
        toast.warning('JSON Schema должен содержать свойство "properties"')
        return
      }

      setSchemaValidation({ valid: true })
      toast.success('JSON Schema валиден!')
    } catch (e: any) {
      setSchemaValidation({ valid: false, error: e.message })
      toast.error(`Ошибка валидации JSON: ${e.message}`)
    }
  }

  const handleSchemaChange = (value: string | undefined) => {
    if (value !== undefined) {
      setFormData({ ...formData, schema: value })
      setPreviewSchema(value)
      setSchemaValidation(null)
    }
  }

  const handleEditorDidMount = (editor: any, monaco: any) => {
    editorRef.current = editor
    // Автоформатирование при загрузке
    editor.getAction('editor.action.formatDocument')?.run()
  }

  const handleSubmit = () => {
    // Валидация
    if (!formData.code.trim()) {
      toast.warning('Код шаблона обязателен')
      return
    }
    if (!formData.title.trim()) {
      toast.warning('Название шаблона обязательно')
      return
    }

    // Валидация JSON Schema
    try {
      const parsed = JSON.parse(formData.schema)
      if (parsed.type !== 'object') {
        toast.warning('JSON Schema должен иметь type: "object"')
        return
      }
      if (!parsed.properties) {
        toast.warning('JSON Schema должен содержать свойство "properties"')
        return
      }
    } catch (e: any) {
      toast.warning(`JSON Schema должен быть валидным JSON: ${e.message}`)
      return
    }

    if (mode === 'create') {
      createMutation.mutate(formData)
    } else if (template) {
      updateMutation.mutate({ id: template.id, dto: formData })
    }
  }

  const handleClose = () => {
    setFormData({
      code: '',
      title: '',
      description: '',
      specialty: AssessmentSpecialty.RehabDoctor,
      visitStage: VisitStage.Initial,
      schema: '{}',
      printTemplate: '',
      displayOrder: 0,
    })
    onClose()
  }

  // Проверяем валидность schema для Preview
  let isSchemaValid = false
  try {
    const parsed = JSON.parse(previewSchema)
    isSchemaValid = parsed.type === 'object' && parsed.properties
  } catch {
    isSchemaValid = false
  }

  return (
    <Dialog open={open} onClose={handleClose} maxWidth="lg" fullWidth>
      <DialogTitle>
        <Stack direction="row" justifyContent="space-between" alignItems="center">
          <Typography variant="h6">
            {mode === 'create' ? 'Создать шаблон' : 'Редактировать шаблон'}
          </Typography>
          {schemaValidation && (
            <Stack direction="row" spacing={1} alignItems="center">
              {schemaValidation.valid ? (
                <>
                  <CheckCircleIcon color="success" fontSize="small" />
                  <Typography variant="caption" color="success.main">
                    Валидно
                  </Typography>
                </>
              ) : (
                <>
                  <ErrorIcon color="error" fontSize="small" />
                  <Typography variant="caption" color="error.main">
                    Ошибка
                  </Typography>
                </>
              )}
            </Stack>
          )}
        </Stack>
      </DialogTitle>

      <DialogContent dividers sx={{ p: 0 }}>
        <Stack spacing={2} sx={{ p: 3 }}>
          <Alert severity="info">
            <Typography variant="body2">
              {mode === 'create'
                ? 'Создайте новый шаблон для умных осмотров. JSON Schema определяет структуру формы.'
                : 'Измените параметры шаблона. Будьте осторожны при изменении JSON Schema - это может повлиять на существующие документы.'}
            </Typography>
          </Alert>

          <Grid container spacing={2}>
            <Grid item xs={12} sm={6}>
              <TextField
                fullWidth
                label="Код шаблона *"
                value={formData.code}
                onChange={(e) => setFormData({ ...formData, code: e.target.value })}
                required
                helperText="Уникальный идентификатор шаблона"
                disabled={mode === 'edit'}
                size="small"
              />
            </Grid>
            <Grid item xs={12} sm={6}>
              <TextField
                fullWidth
                label="Название шаблона *"
                value={formData.title}
                onChange={(e) => setFormData({ ...formData, title: e.target.value })}
                required
                helperText="Название для отображения"
                size="small"
              />
            </Grid>
          </Grid>

          <TextField
            fullWidth
            label="Описание"
            value={formData.description}
            onChange={(e) => setFormData({ ...formData, description: e.target.value })}
            multiline
            rows={2}
            helperText="Краткое описание назначения шаблона"
            size="small"
          />

          <Grid container spacing={2}>
            <Grid item xs={12} sm={6}>
              <FormControl fullWidth size="small">
                <InputLabel>Специальность *</InputLabel>
                <Select
                  value={formData.specialty}
                  label="Специальность *"
                  onChange={(e) => setFormData({ ...formData, specialty: e.target.value as AssessmentSpecialty })}
                >
                  {Object.entries(SPECIALTY_LABELS).map(([value, label]) => (
                    <MenuItem key={value} value={parseInt(value)}>
                      {label}
                    </MenuItem>
                  ))}
                </Select>
              </FormControl>
            </Grid>

            <Grid item xs={12} sm={6}>
              <FormControl fullWidth size="small">
                <InputLabel>Стадия визита *</InputLabel>
                <Select
                  value={formData.visitStage}
                  label="Стадия визита *"
                  onChange={(e) => setFormData({ ...formData, visitStage: e.target.value as VisitStage })}
                >
                  {Object.entries(VISIT_STAGE_LABELS).map(([value, label]) => (
                    <MenuItem key={value} value={parseInt(value)}>
                      {label}
                    </MenuItem>
                  ))}
                </Select>
              </FormControl>
            </Grid>
          </Grid>

          <Divider />

          {/* Split-View: Editor слева, Preview справа */}
          <Grid container spacing={2} sx={{ mt: 1 }}>
            <Grid item xs={12} md={6}>
              <Stack spacing={1}>
                <Stack direction="row" justifyContent="space-between" alignItems="center">
                  <Typography variant="subtitle2" fontWeight={600}>
                    JSON Schema *
                  </Typography>
                  <Button
                    size="small"
                    variant="outlined"
                    onClick={handleValidateJSON}
                    startIcon={schemaValidation?.valid ? <CheckCircleIcon /> : <ErrorIcon />}
                  >
                    Валидировать JSON
                  </Button>
                </Stack>
                {schemaValidation?.error && (
                  <Alert severity="error" sx={{ py: 0.5 }}>
                    <Typography variant="caption">{schemaValidation.error}</Typography>
                  </Alert>
                )}
                <Box
                  sx={{
                    border: '1px solid',
                    borderColor: schemaValidation?.valid === false ? 'error.main' : 'divider',
                    borderRadius: 1,
                    overflow: 'hidden',
                  }}
                >
                  <Editor
                    height="400px"
                    defaultLanguage="json"
                    theme="vs-dark"
                    value={formData.schema}
                    onChange={handleSchemaChange}
                    onMount={handleEditorDidMount}
                    options={{
                      minimap: { enabled: false },
                      formatOnPaste: true,
                      formatOnType: true,
                      scrollBeyondLastLine: false,
                      wordWrap: 'on',
                    }}
                  />
                </Box>
              </Stack>
            </Grid>

            <Grid item xs={12} md={6}>
              <Stack spacing={1}>
                <Typography variant="subtitle2" fontWeight={600}>
                  Предпросмотр формы
                </Typography>
                <Box
                  sx={{
                    border: '1px solid',
                    borderColor: 'divider',
                    borderRadius: 1,
                    minHeight: '400px',
                    maxHeight: '400px',
                    overflow: 'auto',
                    bgcolor: 'background.paper',
                  }}
                >
                  <ErrorBoundary
                    fallback={
                      <Alert severity="error" sx={{ m: 2 }}>
                        <Typography variant="body2">
                          Ошибка рендеринга формы. Проверьте корректность JSON Schema.
                        </Typography>
                      </Alert>
                    }
                  >
                    {isSchemaValid ? (
                      <TemplateSchemaPreview schema={previewSchema} />
                    ) : (
                      <Alert severity="warning" sx={{ m: 2 }}>
                        <Typography variant="body2">
                          Введите валидный JSON Schema для предпросмотра формы.
                        </Typography>
                      </Alert>
                    )}
                  </ErrorBoundary>
                </Box>
              </Stack>
            </Grid>
          </Grid>

          <Divider />

          <TextField
            fullWidth
            label="Шаблон печати (опционально)"
            value={formData.printTemplate}
            onChange={(e) => setFormData({ ...formData, printTemplate: e.target.value })}
            multiline
            rows={4}
            helperText="HTML шаблон для печати документа (опционально)"
            size="small"
          />

          <TextField
            fullWidth
            type="number"
            label="Порядок отображения"
            value={formData.displayOrder}
            onChange={(e) => setFormData({ ...formData, displayOrder: parseInt(e.target.value) || 0 })}
            helperText="Число для сортировки шаблонов (меньше = выше в списке)"
            size="small"
          />
        </Stack>
      </DialogContent>

      <DialogActions>
        <Button onClick={handleClose} disabled={createMutation.isPending || updateMutation.isPending}>
          Отмена
        </Button>
        <Button
          variant="contained"
          onClick={handleSubmit}
          disabled={createMutation.isPending || updateMutation.isPending}
          startIcon={
            createMutation.isPending || updateMutation.isPending ? (
              <CircularProgress size={16} />
            ) : null
          }
        >
          {createMutation.isPending || updateMutation.isPending
            ? 'Сохранение...'
            : mode === 'create'
            ? 'Создать'
            : 'Сохранить'}
        </Button>
      </DialogActions>
    </Dialog>
  )
}

