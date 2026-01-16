import React, { useState, useRef, useEffect, useCallback } from 'react'
import {
  TextField,
  TextFieldProps,
  Box,
  Button,
  Popover,
  Paper,
  List,
  ListItem,
  ListItemText,
  ListItemButton,
  Typography,
  Stack,
  IconButton,
  Tooltip,
  CircularProgress,
  Alert,
  Dialog,
  DialogTitle,
  DialogContent,
  DialogActions,
  Chip,
} from '@mui/material'
import ContentCopyIcon from '@mui/icons-material/ContentCopy'
import HistoryIcon from '@mui/icons-material/History'
import { useQuery, useMutation } from '@tanstack/react-query'
import { smartPhrasesService } from '@/services/clinical/smartPhrases.service'
import { clinicalDocumentsService } from '@/services/clinical/clinicalDocuments.service'
import type { SmartPhraseDto, LastDocumentValuesDto } from '@/types/clinical.types'
// Удаляем зависимость от diff, так как она может не быть установлена
// Вместо этого просто показываем текст из предыдущего осмотра

interface SmartTextAreaProps extends Omit<TextFieldProps, 'onChange' | 'value'> {
  value: string
  onChange: (value: string) => void
  patientId?: string
  excludeDocumentId?: string
  onCopyLast?: (lastValues: LastDocumentValuesDto) => void
}

export const SmartTextArea: React.FC<SmartTextAreaProps> = ({
  value,
  onChange,
  patientId,
  excludeDocumentId,
  onCopyLast,
  ...textFieldProps
}) => {
  const [anchorEl, setAnchorEl] = useState<HTMLElement | null>(null)
  const [selectedPhraseIndex, setSelectedPhraseIndex] = useState(0)
  const [currentDotPosition, setCurrentDotPosition] = useState<{ start: number; end: number } | null>(null)
  const [showCopyLastDialog, setShowCopyLastDialog] = useState(false)
  const [lastValues, setLastValues] = useState<LastDocumentValuesDto | null>(null)
  const inputRef = useRef<HTMLTextAreaElement>(null)

  // Загрузка Smart Phrases
  const { data: smartPhrases = [], isLoading: phrasesLoading } = useQuery({
    queryKey: ['smart-phrases'],
    queryFn: () => smartPhrasesService.getAll(),
    enabled: true,
  })

  // Загрузка последних значений из предыдущего осмотра
  const { data: lastValuesData, isLoading: lastValuesLoading } = useQuery({
    queryKey: ['last-document-values', patientId, excludeDocumentId],
    queryFn: () => {
      if (!patientId) throw new Error('PatientId is required')
      return clinicalDocumentsService.getLastValues(patientId, excludeDocumentId)
    },
    enabled: !!patientId,
  })

  // Мутация для увеличения счетчика использования фразы
  const incrementUsageMutation = useMutation({
    mutationFn: (phraseId: string) => smartPhrasesService.incrementUsage(phraseId),
  })

  // Фильтрация фраз по введенному тексту после точки
  const filteredPhrases = React.useMemo(() => {
    if (!currentDotPosition) return []
    
    const textAfterDot = value.substring(currentDotPosition.start + 1, currentDotPosition.end).toLowerCase()
    
    if (!textAfterDot) {
      // Если после точки ничего не введено, показываем популярные фразы
      return smartPhrases
        .sort((a, b) => b.usageCount - a.usageCount)
        .slice(0, 10)
    }

    // Фильтруем по ShortCode или FullText
    return smartPhrases
      .filter(phrase => 
        phrase.shortCode.toLowerCase().includes(textAfterDot) ||
        phrase.fullText.toLowerCase().includes(textAfterDot)
      )
      .sort((a, b) => {
        // Сначала по совпадению в начале ShortCode
        const aStarts = a.shortCode.toLowerCase().startsWith(textAfterDot)
        const bStarts = b.shortCode.toLowerCase().startsWith(textAfterDot)
        if (aStarts && !bStarts) return -1
        if (!aStarts && bStarts) return 1
        // Затем по популярности
        return b.usageCount - a.usageCount
      })
      .slice(0, 10)
  }, [smartPhrases, currentDotPosition, value])

  // Обработка изменения текста
  const handleChange = (e: React.ChangeEvent<HTMLInputElement | HTMLTextAreaElement>) => {
    const newValue = e.target.value
    onChange(newValue)

    // Проверяем, есть ли точка в тексте
    const cursorPosition = e.target.selectionStart || 0
    const textBeforeCursor = newValue.substring(0, cursorPosition)
    const lastDotIndex = textBeforeCursor.lastIndexOf('.')

    if (lastDotIndex !== -1) {
      // Проверяем, что после точки нет пробела или переноса строки
      const textAfterDot = textBeforeCursor.substring(lastDotIndex + 1)
      if (!textAfterDot.includes(' ') && !textAfterDot.includes('\n')) {
        // Находим конец слова после точки
        const textAfter = newValue.substring(cursorPosition)
        const spaceIndex = textAfter.search(/[\s\n]/)
        const endPosition = spaceIndex === -1 ? cursorPosition + textAfter.length : cursorPosition + spaceIndex

        setCurrentDotPosition({ start: lastDotIndex, end: endPosition })
        
        // Открываем Popover
        if (e.target instanceof HTMLElement) {
          setAnchorEl(e.target)
        }
        setSelectedPhraseIndex(0)
      } else {
        // Закрываем Popover, если после точки есть пробел
        setAnchorEl(null)
        setCurrentDotPosition(null)
      }
    } else {
      // Закрываем Popover, если точки нет
      setAnchorEl(null)
      setCurrentDotPosition(null)
    }
  }

  // Обработка выбора фразы
  const handleSelectPhrase = (phrase: SmartPhraseDto) => {
    if (!currentDotPosition || !inputRef.current) return

    const textBefore = value.substring(0, currentDotPosition.start)
    const textAfter = value.substring(currentDotPosition.end)
    const newValue = textBefore + phrase.fullText + textAfter

    onChange(newValue)
    setAnchorEl(null)
    setCurrentDotPosition(null)

    // Увеличиваем счетчик использования
    incrementUsageMutation.mutate(phrase.id)

    // Устанавливаем курсор после вставленного текста
    setTimeout(() => {
      if (inputRef.current) {
        const newCursorPosition = currentDotPosition.start + phrase.fullText.length
        inputRef.current.setSelectionRange(newCursorPosition, newCursorPosition)
        inputRef.current.focus()
      }
    }, 0)
  }

  // Обработка нажатия клавиш в Popover
  const handleKeyDown = (e: React.KeyboardEvent) => {
    if (!anchorEl || filteredPhrases.length === 0) return

    switch (e.key) {
      case 'ArrowDown':
        e.preventDefault()
        setSelectedPhraseIndex(prev => (prev + 1) % filteredPhrases.length)
        break
      case 'ArrowUp':
        e.preventDefault()
        setSelectedPhraseIndex(prev => (prev - 1 + filteredPhrases.length) % filteredPhrases.length)
        break
      case 'Enter':
      case 'Tab':
        e.preventDefault()
        if (filteredPhrases[selectedPhraseIndex]) {
          handleSelectPhrase(filteredPhrases[selectedPhraseIndex])
        }
        break
      case 'Escape':
        e.preventDefault()
        setAnchorEl(null)
        setCurrentDotPosition(null)
        break
    }
  }

  // Обработка кнопки "Copy Last"
  const handleCopyLastClick = () => {
    if (lastValuesData) {
      setLastValues(lastValuesData)
      setShowCopyLastDialog(true)
    }
  }

  // Обработка подтверждения копирования
  const handleConfirmCopy = () => {
    if (!lastValues) return

    // Копируем textContent из предыдущего осмотра
    if (lastValues.textContent) {
      onChange(lastValues.textContent)
    }

    // Вызываем callback, если передан
    if (onCopyLast) {
      onCopyLast(lastValues)
    }

    setShowCopyLastDialog(false)
    setLastValues(null)
  }

  // Diff не используется, просто показываем текст из предыдущего осмотра

  const open = Boolean(anchorEl) && filteredPhrases.length > 0

  return (
    <Box>
      {/* Кнопка "Copy Last" */}
      {patientId && (
        <Stack direction="row" spacing={1} sx={{ mb: 1, alignItems: 'center' }}>
          <Tooltip title="Копировать данные из предыдущего осмотра">
            <Button
              size="small"
              variant="outlined"
              startIcon={<HistoryIcon />}
              onClick={handleCopyLastClick}
              disabled={lastValuesLoading || !lastValuesData}
            >
              Копировать из пред. осмотра
            </Button>
          </Tooltip>
          {phrasesLoading && (
            <CircularProgress size={16} />
          )}
        </Stack>
      )}

      {/* TextField с автодополнением */}
      <TextField
        {...textFieldProps}
        inputRef={inputRef}
        value={value}
        onChange={handleChange}
        onKeyDown={handleKeyDown}
        multiline
        fullWidth
      />

      {/* Popover с автодополнением Smart Phrases */}
      <Popover
        open={open}
        anchorEl={anchorEl}
        onClose={() => {
          setAnchorEl(null)
          setCurrentDotPosition(null)
        }}
        anchorOrigin={{
          vertical: 'bottom',
          horizontal: 'left',
        }}
        transformOrigin={{
          vertical: 'top',
          horizontal: 'left',
        }}
        sx={{
          mt: 0.5,
        }}
      >
        <Paper
          sx={{
            maxHeight: 300,
            overflow: 'auto',
            minWidth: 300,
            maxWidth: 500,
          }}
        >
          <Box sx={{ p: 1, borderBottom: 1, borderColor: 'divider' }}>
            <Typography variant="caption" color="text.secondary">
              Smart Phrases ({filteredPhrases.length})
            </Typography>
          </Box>
          <List dense>
            {filteredPhrases.map((phrase, index) => (
              <ListItem
                key={phrase.id}
                disablePadding
                selected={index === selectedPhraseIndex}
              >
                <ListItemButton
                  onClick={() => handleSelectPhrase(phrase)}
                  onMouseEnter={() => setSelectedPhraseIndex(index)}
                >
                  <ListItemText
                    primary={
                      <Box>
                        <Typography variant="body2" fontWeight={600}>
                          .{phrase.shortCode}
                        </Typography>
                        <Typography variant="caption" color="text.secondary">
                          {phrase.fullText.length > 100
                            ? phrase.fullText.substring(0, 100) + '...'
                            : phrase.fullText}
                        </Typography>
                      </Box>
                    }
                    secondary={
                      <Stack direction="row" spacing={1} sx={{ mt: 0.5 }}>
                        {phrase.category && (
                          <Chip label={phrase.category} size="small" variant="outlined" />
                        )}
                        <Typography variant="caption" color="text.secondary">
                          Использовано: {phrase.usageCount}
                        </Typography>
                      </Stack>
                    }
                  />
                </ListItemButton>
              </ListItem>
            ))}
          </List>
          {filteredPhrases.length === 0 && !phrasesLoading && (
            <Box sx={{ p: 2, textAlign: 'center' }}>
              <Typography variant="body2" color="text.secondary">
                Фразы не найдены
              </Typography>
            </Box>
          )}
        </Paper>
      </Popover>

      {/* Диалог копирования из предыдущего осмотра */}
      <Dialog
        open={showCopyLastDialog}
        onClose={() => setShowCopyLastDialog(false)}
        maxWidth="md"
        fullWidth
      >
        <DialogTitle>
          <Stack direction="row" spacing={1} alignItems="center">
            <ContentCopyIcon />
            <Typography variant="h6">Копирование из предыдущего осмотра</Typography>
          </Stack>
        </DialogTitle>
        <DialogContent>
          {lastValues ? (
            <Stack spacing={2}>
              <Alert severity="info">
                Будет скопировано содержимое из предыдущего осмотра от{' '}
                {lastValues.lastExaminationDate
                  ? new Date(lastValues.lastExaminationDate).toLocaleDateString('ru-RU')
                  : 'неизвестной даты'}
                . Вы можете отредактировать данные после копирования.
              </Alert>

              {lastValues.vitals && (
                <Box>
                  <Typography variant="subtitle2" gutterBottom>
                    Витальные показатели из предыдущего осмотра:
                  </Typography>
                  <Stack direction="row" spacing={1} flexWrap="wrap">
                    {lastValues.vitals.bloodPressureSystolic && lastValues.vitals.bloodPressureDiastolic && (
                      <Chip
                        label={`АД: ${lastValues.vitals.bloodPressureSystolic}/${lastValues.vitals.bloodPressureDiastolic}`}
                        size="small"
                      />
                    )}
                    {lastValues.vitals.heartRate && (
                      <Chip label={`Пульс: ${lastValues.vitals.heartRate}`} size="small" />
                    )}
                    {lastValues.vitals.temperature && (
                      <Chip label={`Температура: ${lastValues.vitals.temperature}°C`} size="small" />
                    )}
                  </Stack>
                </Box>
              )}

              {lastValues.primaryDiagnosisICD10 && (
                <Box>
                  <Typography variant="subtitle2" gutterBottom>
                    Диагноз из предыдущего осмотра:
                  </Typography>
                  <Typography variant="body2">
                    {lastValues.primaryDiagnosisICD10}
                    {lastValues.primaryDiagnosisDescription && ` - ${lastValues.primaryDiagnosisDescription}`}
                  </Typography>
                </Box>
              )}

              {lastValues.textContent && (
                <Box>
                  <Typography variant="subtitle2" gutterBottom>
                    Текст предыдущего осмотра:
                  </Typography>
                  <Box
                    sx={{
                      p: 2,
                      bgcolor: 'background.default',
                      borderRadius: 1,
                      maxHeight: 300,
                      overflow: 'auto',
                      border: 1,
                      borderColor: 'divider',
                    }}
                  >
                    <Typography
                      variant="body2"
                      component="pre"
                      sx={{
                        whiteSpace: 'pre-wrap',
                        fontFamily: 'inherit',
                        m: 0,
                      }}
                    >
                      {lastValues.textContent}
                    </Typography>
                  </Box>
                </Box>
              )}

              {!lastValues.textContent && (
                <Alert severity="warning">
                  В предыдущем осмотре нет текстового содержимого для копирования.
                </Alert>
              )}
            </Stack>
          ) : (
            <Alert severity="info">Предыдущий осмотр не найден.</Alert>
          )}
        </DialogContent>
        <DialogActions>
          <Button onClick={() => setShowCopyLastDialog(false)}>Отмена</Button>
          <Button
            variant="contained"
            onClick={handleConfirmCopy}
            disabled={!lastValues?.textContent}
            startIcon={<ContentCopyIcon />}
          >
            Копировать
          </Button>
        </DialogActions>
      </Dialog>
    </Box>
  )
}

