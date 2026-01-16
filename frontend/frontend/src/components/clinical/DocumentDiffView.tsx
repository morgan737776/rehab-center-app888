import React, { useMemo } from 'react'
import {
  Box,
  Paper,
  Typography,
  Stack,
  Chip,
  Divider,
  Alert,
  Grid,
  Card,
  CardContent,
} from '@mui/material'
import { CompareArrows as CompareIcon, Add as AddIcon, Remove as RemoveIcon, Edit as EditIcon } from '@mui/icons-material'
import { format, parseISO } from 'date-fns'
import { ru } from 'date-fns/locale'

/**
 * Компонент для сравнения документов в динамике (Diff View)
 * Позволяет врачам в стационаре сравнивать вчерашний и сегодняшний дневники
 */

export interface DocumentField {
  name: string
  label: string
  oldValue?: string | number | null
  newValue?: string | number | null
  type?: 'text' | 'number' | 'date' | 'vital' // Тип поля
}

interface DocumentDiffViewProps {
  oldDocument?: {
    id: string
    examinationDate: string
    staffName?: string
    [key: string]: any
  }
  newDocument?: {
    id: string
    examinationDate: string
    staffName?: string
    [key: string]: any
  }
  fields: DocumentField[]
  title?: string
}

/**
 * Компонент для отображения различий между двумя документами
 */
export const DocumentDiffView: React.FC<DocumentDiffViewProps> = ({
  oldDocument,
  newDocument,
  fields,
  title = 'Сравнение документов',
}) => {
  // Вычисляем изменения для каждого поля
  const changes = useMemo(() => {
    return fields
      .map((field) => {
        const oldValue = oldDocument?.[field.name] ?? field.oldValue
        const newValue = newDocument?.[field.name] ?? field.newValue

        const hasChanged = oldValue !== newValue && (oldValue !== undefined || newValue !== undefined)

        return {
          ...field,
          oldValue,
          newValue,
          hasChanged,
        }
      })
      .filter((field) => field.hasChanged || field.oldValue !== undefined || field.newValue !== undefined)
  }, [oldDocument, newDocument, fields])

  // Определяем тип изменения
  const getChangeType = (field: typeof changes[0]): 'added' | 'removed' | 'modified' | 'unchanged' => {
    if (field.oldValue === undefined && field.newValue !== undefined) {
      return 'added'
    }
    if (field.oldValue !== undefined && field.newValue === undefined) {
      return 'removed'
    }
    if (field.hasChanged) {
      return 'modified'
    }
    return 'unchanged'
  }

  // Получаем цвет для типа изменения
  const getChangeColor = (changeType: ReturnType<typeof getChangeType>): 'success' | 'error' | 'warning' | 'default' => {
    switch (changeType) {
      case 'added':
        return 'success'
      case 'removed':
        return 'error'
      case 'modified':
        return 'warning'
      default:
        return 'default'
    }
  }

  // Получаем иконку для типа изменения
  const getChangeIcon = (changeType: ReturnType<typeof getChangeType>) => {
    switch (changeType) {
      case 'added':
        return <AddIcon fontSize="small" />
      case 'removed':
        return <RemoveIcon fontSize="small" />
      case 'modified':
        return <EditIcon fontSize="small" />
      default:
        return null
    }
  }

  // Форматируем значение для отображения
  const formatValue = (value: any, type?: DocumentField['type']): string => {
    if (value === null || value === undefined || value === '') {
      return '(не указано)'
    }

    if (type === 'date' && typeof value === 'string') {
      try {
        return format(parseISO(value), 'dd.MM.yyyy HH:mm', { locale: ru })
      } catch {
        return value
      }
    }

    if (type === 'number' && typeof value === 'number') {
      return value.toLocaleString('ru-RU')
    }

    return String(value)
  }

  if (!oldDocument && !newDocument) {
    return (
      <Alert severity="info">
        Выберите документы для сравнения
      </Alert>
    )
  }

  const changesCount = changes.filter(c => c.hasChanged).length

  return (
    <Box>
      <Paper variant="outlined" sx={{ p: 2 }}>
        <Stack spacing={2}>
          {/* Заголовок */}
          <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
            <Typography variant="h6" sx={{ display: 'flex', alignItems: 'center', gap: 1 }}>
              <CompareIcon />
              {title}
            </Typography>
            {changesCount > 0 && (
              <Chip
                label={`Изменений: ${changesCount}`}
                color="primary"
                size="small"
              />
            )}
          </Box>

          <Divider />

          {/* Информация о документах */}
          <Grid container spacing={2}>
            {oldDocument && (
              <Grid item xs={12} md={6}>
                <Card variant="outlined">
                  <CardContent>
                    <Typography variant="subtitle2" color="text.secondary" gutterBottom>
                      Предыдущий документ
                    </Typography>
                    <Typography variant="body2">
                      Дата: {format(parseISO(oldDocument.examinationDate), 'dd.MM.yyyy HH:mm', { locale: ru })}
                    </Typography>
                    {oldDocument.staffName && (
                      <Typography variant="body2" color="text.secondary">
                        Врач: {oldDocument.staffName}
                      </Typography>
                    )}
                  </CardContent>
                </Card>
              </Grid>
            )}

            {newDocument && (
              <Grid item xs={12} md={6}>
                <Card variant="outlined">
                  <CardContent>
                    <Typography variant="subtitle2" color="text.secondary" gutterBottom>
                      Текущий документ
                    </Typography>
                    <Typography variant="body2">
                      Дата: {format(parseISO(newDocument.examinationDate), 'dd.MM.yyyy HH:mm', { locale: ru })}
                    </Typography>
                    {newDocument.staffName && (
                      <Typography variant="body2" color="text.secondary">
                        Врач: {newDocument.staffName}
                      </Typography>
                    )}
                  </CardContent>
                </Card>
              </Grid>
            )}
          </Grid>

          <Divider />

          {/* Список изменений */}
          {changes.length > 0 ? (
            <Stack spacing={2}>
              <Typography variant="subtitle1">
                Изменения:
              </Typography>

              {changes.map((field, index) => {
                const changeType = getChangeType(field)
                const changeColor = getChangeColor(changeType)
                const changeIcon = getChangeIcon(changeType)

                return (
                  <Box
                    key={field.name || index}
                    sx={{
                      p: 2,
                      borderRadius: 1,
                      border: '1px solid',
                      borderColor: changeType !== 'unchanged' ? `${changeColor}.main` : 'divider',
                      bgcolor: changeType !== 'unchanged' ? `${changeColor}.lighter` : 'background.paper',
                    }}
                  >
                    <Stack spacing={1}>
                      {/* Заголовок поля */}
                      <Box sx={{ display: 'flex', alignItems: 'center', gap: 1, flexWrap: 'wrap' }}>
                        <Typography variant="subtitle2" fontWeight="bold">
                          {field.label}
                        </Typography>
                        {changeType !== 'unchanged' && (
                          <Chip
                            icon={changeIcon}
                            label={
                              changeType === 'added' ? 'Добавлено' :
                              changeType === 'removed' ? 'Удалено' :
                              'Изменено'
                            }
                            color={changeColor}
                            size="small"
                            variant="outlined"
                          />
                        )}
                      </Box>

                      {/* Значения */}
                      <Grid container spacing={2}>
                        {field.oldValue !== undefined && (
                          <Grid item xs={12} sm={6}>
                            <Typography variant="caption" color="text.secondary">
                              Было:
                            </Typography>
                            <Typography
                              variant="body2"
                              sx={{
                                textDecoration: changeType === 'removed' || changeType === 'modified' ? 'line-through' : 'none',
                                color: changeType === 'removed' ? 'error.main' : 'text.primary',
                              }}
                            >
                              {formatValue(field.oldValue, field.type)}
                            </Typography>
                          </Grid>
                        )}

                        {field.newValue !== undefined && (
                          <Grid item xs={12} sm={6}>
                            <Typography variant="caption" color="text.secondary">
                              Стало:
                            </Typography>
                            <Typography
                              variant="body2"
                              sx={{
                                fontWeight: changeType === 'added' || changeType === 'modified' ? 'bold' : 'normal',
                                color: changeType === 'added' ? 'success.main' : 'text.primary',
                              }}
                            >
                              {formatValue(field.newValue, field.type)}
                            </Typography>
                          </Grid>
                        )}
                      </Grid>
                    </Stack>
                  </Box>
                )
              })}
            </Stack>
          ) : (
            <Alert severity="success">
              Изменений не обнаружено. Документы идентичны.
            </Alert>
          )}
        </Stack>
      </Paper>
    </Box>
  )
}

