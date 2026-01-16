import React, { useState, useCallback, useRef } from 'react'
import { Box, Paper, Typography, Stack, Chip, IconButton, Tooltip, Button, TextField, Dialog, DialogTitle, DialogContent, DialogActions } from '@mui/material'
import { Clear as ClearIcon, Edit as EditIcon, Delete as DeleteIcon } from '@mui/icons-material'
import { SVGProps } from 'react'

/**
 * Компонент Body Map (Визуальный редактор схемы тела)
 * Позволяет врачам (травматологам, дерматологам, хирургам) отмечать на схеме тела патологические изменения
 */

export interface BodyAnnotation {
  id: string
  x: number // Координата X в процентах от ширины схемы
  y: number // Координата Y в процентах от высоты схемы
  side: 'front' | 'back' | 'left' | 'right'
  type: 'injury' | 'pain' | 'swelling' | 'hematoma' | 'wound' | 'tumor' | 'other'
  description: string
  size?: string // Размер (например, "5х5 см")
  color?: string
}

interface BodyMapProps {
  annotations: BodyAnnotation[]
  onAnnotationsChange: (annotations: BodyAnnotation[]) => void
  height?: number
  readOnly?: boolean
}

/**
 * Компонент Body Map для визуального редактирования схемы тела
 */
export const BodyMap: React.FC<BodyMapProps> = ({
  annotations,
  onAnnotationsChange,
  height = 600,
  readOnly = false,
}) => {
  const [selectedAnnotation, setSelectedAnnotation] = useState<BodyAnnotation | null>(null)
  const [editDialogOpen, setEditDialogOpen] = useState(false)
  const [editingAnnotation, setEditingAnnotation] = useState<BodyAnnotation | null>(null)
  const [currentSide, setCurrentSide] = useState<'front' | 'back'>('front')
  const svgRef = useRef<SVGSVGElement>(null)

  // Обработка клика на схеме
  const handleSvgClick = useCallback((event: React.MouseEvent<SVGSVGElement>) => {
    if (readOnly) return

    const svg = svgRef.current
    if (!svg) return

    const rect = svg.getBoundingClientRect()
    const x = ((event.clientX - rect.left) / rect.width) * 100
    const y = ((event.clientY - rect.top) / rect.height) * 100

    // Создаем новую аннотацию
    const newAnnotation: BodyAnnotation = {
      id: `annotation-${Date.now()}`,
      x,
      y,
      side: currentSide,
      type: 'injury',
      description: '',
      size: '',
    }

    setEditingAnnotation(newAnnotation)
    setEditDialogOpen(true)
  }, [readOnly, currentSide])

  // Обработка клика на существующей аннотации
  const handleAnnotationClick = (annotation: BodyAnnotation, event: React.MouseEvent) => {
    event.stopPropagation()
    if (readOnly) return

    setSelectedAnnotation(annotation)
    setEditingAnnotation(annotation)
    setEditDialogOpen(true)
  }

  // Удаление аннотации
  const handleDeleteAnnotation = (id: string) => {
    onAnnotationsChange(annotations.filter(a => a.id !== id))
    setSelectedAnnotation(null)
    setEditDialogOpen(false)
  }

  // Сохранение редактируемой аннотации
  const handleSaveAnnotation = () => {
    if (!editingAnnotation) return

    const existingIndex = annotations.findIndex(a => a.id === editingAnnotation.id)
    
    if (existingIndex >= 0) {
      // Обновляем существующую
      const updated = [...annotations]
      updated[existingIndex] = editingAnnotation
      onAnnotationsChange(updated)
    } else {
      // Добавляем новую
      onAnnotationsChange([...annotations, editingAnnotation])
    }

    setEditDialogOpen(false)
    setEditingAnnotation(null)
    setSelectedAnnotation(null)
  }

  // Получение цвета для типа аннотации
  const getAnnotationColor = (type: BodyAnnotation['type']): string => {
    switch (type) {
      case 'injury':
        return '#f44336' // Красный
      case 'pain':
        return '#ff9800' // Оранжевый
      case 'swelling':
        return '#9c27b0' // Фиолетовый
      case 'hematoma':
        return '#673ab7' // Глубокий фиолетовый
      case 'wound':
        return '#d32f2f' // Темно-красный
      case 'tumor':
        return '#e91e63' // Розовый
      default:
        return '#757575' // Серый
    }
  }

  // Получение текста для типа
  const getTypeLabel = (type: BodyAnnotation['type']): string => {
    switch (type) {
      case 'injury':
        return 'Травма'
      case 'pain':
        return 'Боль'
      case 'swelling':
        return 'Отек'
      case 'hematoma':
        return 'Гематома'
      case 'wound':
        return 'Рана'
      case 'tumor':
        return 'Опухоль'
      default:
        return 'Другое'
    }
  }

  // Фильтруем аннотации для текущей стороны
  const currentAnnotations = annotations.filter(a => a.side === currentSide)

  return (
    <Box>
      <Paper variant="outlined" sx={{ p: 2, mb: 2 }}>
        <Stack spacing={2}>
          <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
            <Typography variant="h6">Схема тела</Typography>
            {!readOnly && (
              <Stack direction="row" spacing={1}>
                <Button
                  variant={currentSide === 'front' ? 'contained' : 'outlined'}
                  size="small"
                  onClick={() => setCurrentSide('front')}
                >
                  Спереди
                </Button>
                <Button
                  variant={currentSide === 'back' ? 'contained' : 'outlined'}
                  size="small"
                  onClick={() => setCurrentSide('back')}
                >
                  Сзади
                </Button>
              </Stack>
            )}
          </Box>

          <Box
            sx={{
              position: 'relative',
              width: '100%',
              height: height,
              border: '1px solid',
              borderColor: 'divider',
              borderRadius: 1,
              overflow: 'hidden',
              bgcolor: 'background.default',
              cursor: readOnly ? 'default' : 'crosshair',
            }}
          >
            <svg
              ref={svgRef}
              width="100%"
              height="100%"
              viewBox="0 0 400 600"
              onClick={handleSvgClick}
              style={{ display: 'block' }}
            >
              {/* Простая схема тела (можно заменить на более детальную SVG) */}
              {/* Голова */}
              <ellipse cx="200" cy="50" rx="40" ry="50" fill="none" stroke="#333" strokeWidth="2" />
              
              {/* Туловище */}
              <rect x="170" y="100" width="60" height="200" fill="none" stroke="#333" strokeWidth="2" rx="5" />
              
              {/* Руки */}
              <path d="M 170 150 L 130 200 L 110 350" fill="none" stroke="#333" strokeWidth="2" />
              <path d="M 230 150 L 270 200 L 290 350" fill="none" stroke="#333" strokeWidth="2" />
              
              {/* Ноги */}
              <path d="M 185 300 L 175 500 L 165 550" fill="none" stroke="#333" strokeWidth="2" />
              <path d="M 215 300 L 225 500 L 235 550" fill="none" stroke="#333" strokeWidth="2" />
              
              {/* Аннотации */}
              {currentAnnotations.map((annotation) => {
                const x = (annotation.x / 100) * 400
                const y = (annotation.y / 100) * 600
                const color = annotation.color || getAnnotationColor(annotation.type)

                return (
                  <g key={annotation.id}>
                    {/* Круг-маркер */}
                    <circle
                      cx={x}
                      cy={y}
                      r="8"
                      fill={color}
                      stroke="#fff"
                      strokeWidth="2"
                      style={{ cursor: 'pointer' }}
                      onClick={(e) => handleAnnotationClick(annotation, e)}
                    />
                    {/* Линия к описанию */}
                    {annotation.description && (
                      <>
                        <line
                          x1={x}
                          y1={y}
                          x2={x + 30}
                          y2={y - 30}
                          stroke={color}
                          strokeWidth="1"
                          strokeDasharray="3,3"
                        />
                        {/* Текст описания */}
                        <foreignObject x={x + 35} y={y - 45} width="150" height="40">
                          <Box
                            component="div"
                            sx={{
                              p: 0.5,
                              borderRadius: 1,
                              bgcolor: 'background.paper',
                              border: `1px solid ${color}`,
                              fontSize: '10px',
                              maxWidth: 150,
                              overflow: 'hidden',
                              textOverflow: 'ellipsis',
                            }}
                          >
                            <Typography variant="caption" noWrap>
                              {annotation.description}
                            </Typography>
                          </Box>
                        </foreignObject>
                      </>
                    )}
                  </g>
                )
              })}
            </svg>
          </Box>

          {/* Легенда */}
          <Box>
            <Typography variant="caption" color="text.secondary" gutterBottom>
              Легенда:
            </Typography>
            <Stack direction="row" spacing={1} flexWrap="wrap">
              {(['injury', 'pain', 'swelling', 'hematoma', 'wound'] as BodyAnnotation['type'][]).map((type) => (
                <Chip
                  key={type}
                  label={getTypeLabel(type)}
                  size="small"
                  sx={{
                    bgcolor: getAnnotationColor(type),
                    color: 'white',
                    fontSize: '0.7rem',
                  }}
                />
              ))}
            </Stack>
          </Box>

          {/* Список аннотаций */}
          {currentAnnotations.length > 0 && (
            <Box>
              <Typography variant="subtitle2" gutterBottom>
                Отмеченные области:
              </Typography>
              <Stack spacing={1}>
                {currentAnnotations.map((annotation) => (
                  <Box
                    key={annotation.id}
                    sx={{
                      p: 1,
                      borderRadius: 1,
                      border: '1px solid',
                      borderColor: 'divider',
                      bgcolor: selectedAnnotation?.id === annotation.id ? 'action.selected' : 'background.paper',
                      cursor: 'pointer',
                    }}
                    onClick={() => setSelectedAnnotation(annotation)}
                  >
                    <Stack direction="row" spacing={1} alignItems="center">
                      <Box
                        sx={{
                          width: 12,
                          height: 12,
                          borderRadius: '50%',
                          bgcolor: annotation.color || getAnnotationColor(annotation.type),
                        }}
                      />
                      <Typography variant="body2" sx={{ flex: 1 }}>
                        <strong>{getTypeLabel(annotation.type)}</strong>
                        {annotation.description && `: ${annotation.description}`}
                        {annotation.size && ` (${annotation.size})`}
                      </Typography>
                      {!readOnly && (
                        <IconButton
                          size="small"
                          onClick={(e) => {
                            e.stopPropagation()
                            handleDeleteAnnotation(annotation.id)
                          }}
                        >
                          <DeleteIcon fontSize="small" />
                        </IconButton>
                      )}
                    </Stack>
                  </Box>
                ))}
              </Stack>
            </Box>
          )}

          {!readOnly && (
            <Typography variant="caption" color="text.secondary">
              💡 Подсказка: Кликните на схеме тела, чтобы отметить патологическое изменение
            </Typography>
          )}
        </Stack>
      </Paper>

      {/* Диалог редактирования аннотации */}
      <Dialog open={editDialogOpen} onClose={() => setEditDialogOpen(false)} maxWidth="sm" fullWidth>
        <DialogTitle>
          {editingAnnotation && annotations.some(a => a.id === editingAnnotation.id) 
            ? 'Редактировать аннотацию' 
            : 'Новая аннотация'}
        </DialogTitle>
        <DialogContent>
          {editingAnnotation && (
            <Stack spacing={2} sx={{ mt: 1 }}>
              <TextField
                select
                fullWidth
                label="Тип"
                value={editingAnnotation.type}
                onChange={(e) => setEditingAnnotation({
                  ...editingAnnotation,
                  type: e.target.value as BodyAnnotation['type'],
                  color: getAnnotationColor(e.target.value as BodyAnnotation['type']),
                })}
                SelectProps={{
                  native: true,
                }}
              >
                <option value="injury">Травма</option>
                <option value="pain">Боль</option>
                <option value="swelling">Отек</option>
                <option value="hematoma">Гематома</option>
                <option value="wound">Рана</option>
                <option value="tumor">Опухоль</option>
                <option value="other">Другое</option>
              </TextField>

              <TextField
                fullWidth
                label="Описание"
                multiline
                rows={3}
                value={editingAnnotation.description}
                onChange={(e) => setEditingAnnotation({
                  ...editingAnnotation,
                  description: e.target.value,
                })}
                placeholder="Например: Гематома 5х5 см в области колена"
              />

              <TextField
                fullWidth
                label="Размер (опционально)"
                value={editingAnnotation.size || ''}
                onChange={(e) => setEditingAnnotation({
                  ...editingAnnotation,
                  size: e.target.value,
                })}
                placeholder="Например: 5х5 см, диаметр 3 см"
              />
            </Stack>
          )}
        </DialogContent>
        <DialogActions>
          <Button onClick={() => {
            if (editingAnnotation) {
              handleDeleteAnnotation(editingAnnotation.id)
            } else {
              setEditDialogOpen(false)
            }
          }}>
            Удалить
          </Button>
          <Button onClick={() => setEditDialogOpen(false)}>Отмена</Button>
          <Button onClick={handleSaveAnnotation} variant="contained">
            Сохранить
          </Button>
        </DialogActions>
      </Dialog>
    </Box>
  )
}

