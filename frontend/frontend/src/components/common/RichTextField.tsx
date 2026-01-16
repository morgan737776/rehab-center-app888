import React, { useState, useRef, useEffect, useCallback } from 'react'
import { TextField, TextFieldProps, Popper, Paper, List, ListItemButton, ListItemText, Typography, Box, Chip } from '@mui/material'
import { useTextMacros, extractMacroQuery, textMacroManager } from '@/utils/textMacros'
import { toast } from '@/utils/toast'

interface RichTextFieldProps extends Omit<TextFieldProps, 'onChange' | 'value' | 'onBlur'> {
  value?: string
  onChange?: (value: string) => void
  onBlur?: () => void
  // Поддержка react-hook-form через Controller
  inputRef?: React.Ref<HTMLTextAreaElement | HTMLInputElement>
}

/**
 * Текстовое поле с поддержкой автодополнения макросов
 * При вводе `.` или `/` показывается выпадающий список доступных макросов
 */
export const RichTextField: React.FC<RichTextFieldProps> = ({
  value = '',
  onChange,
  onBlur,
  inputRef,
  ...textFieldProps
}) => {
  const { macros } = useTextMacros()
  const [anchorEl, setAnchorEl] = useState<HTMLElement | null>(null)
  const [suggestions, setSuggestions] = useState<typeof macros>([])
  const [selectedIndex, setSelectedIndex] = useState(0)
  const [macroQuery, setMacroQuery] = useState<{ query: string; startPosition: number } | null>(null)
  const internalInputRef = useRef<HTMLTextAreaElement | HTMLInputElement>(null)
  const popperRef = useRef<HTMLDivElement>(null)
  
  // Используем внешний ref, если передан, иначе внутренний
  const currentInputRef = inputRef || internalInputRef

  // Обработка изменений текста
  const handleChange = useCallback(
    (e: React.ChangeEvent<HTMLInputElement | HTMLTextAreaElement>) => {
      const newValue = e.target.value
      const cursorPosition = e.target.selectionStart || 0

      if (onChange) {
        onChange(newValue)
      }

      // Проверяем, нужно ли показать автодополнение
      const query = extractMacroQuery(newValue, cursorPosition)

      if (query && query.query.length >= 0) {
        setMacroQuery(query)
        const matches = textMacroManager.searchMacros(query.query)
        setSuggestions(matches.slice(0, 10)) // Показываем максимум 10 результатов
        setSelectedIndex(0)

        // Устанавливаем anchor для Popper
        const refElement = typeof currentInputRef === 'function' ? null : (currentInputRef as React.RefObject<HTMLTextAreaElement | HTMLInputElement>)?.current
        if (refElement) {
          setAnchorEl(refElement)
        }
      } else {
        setMacroQuery(null)
        setSuggestions([])
        setAnchorEl(null)
      }
    },
    [onChange]
  )

  // Обработка нажатий клавиш
  const handleKeyDown = useCallback(
    (e: React.KeyboardEvent<HTMLInputElement | HTMLTextAreaElement>) => {
      // Если открыт список автодополнения
      if (anchorEl && suggestions.length > 0) {
        if (e.key === 'ArrowDown') {
          e.preventDefault()
          setSelectedIndex((prev) => (prev + 1) % suggestions.length)
          return
        }

        if (e.key === 'ArrowUp') {
          e.preventDefault()
          setSelectedIndex((prev) => (prev - 1 + suggestions.length) % suggestions.length)
          return
        }

        if (e.key === 'Enter' || e.key === 'Tab') {
          e.preventDefault()
          if (suggestions[selectedIndex] && macroQuery) {
            insertMacro(suggestions[selectedIndex], macroQuery)
          }
          return
        }

        if (e.key === 'Escape') {
          e.preventDefault()
          setAnchorEl(null)
          setSuggestions([])
          setMacroQuery(null)
          return
        }
      }

      // Обработка Enter для замены макроса (если список не открыт)
      if (e.key === 'Enter' && !e.shiftKey && !anchorEl) {
        const lines = value.split('\n')
        const lastLine = lines[lines.length - 1] || ''
        const macro = textMacroManager.findMacro(lastLine.trim())

        if (macro) {
          e.preventDefault()
          lines[lines.length - 1] = macro.text
          onChange(lines.join('\n'))
          toast.success(`Макрос "${macro.shortcut}" применен`)
        }
      }
    },
    [anchorEl, suggestions, selectedIndex, macroQuery, value, onChange]
  )

  // Вставка макроса в текст
  const insertMacro = useCallback(
    (macro: typeof macros[0], query: { query: string; startPosition: number }) => {
      const beforeMacro = value.substring(0, query.startPosition)
      const afterMacro = value.substring(query.startPosition + query.query.length + 1) // +1 для триггера

      // Определяем, нужно ли добавить пробел после макроса
      const needsSpace = afterMacro && !afterMacro.startsWith(' ') && !afterMacro.startsWith('\n')
      const newValue = beforeMacro + macro.text + (needsSpace ? ' ' : '') + afterMacro

      if (onChange) {
        onChange(newValue)
      }

      // Закрываем список автодополнения
      setAnchorEl(null)
      setSuggestions([])
      setMacroQuery(null)

      // Фокусируемся обратно на поле ввода
      setTimeout(() => {
        const refElement = typeof currentInputRef === 'function' ? null : (currentInputRef as React.RefObject<HTMLTextAreaElement | HTMLInputElement>)?.current
        if (refElement) {
          const newCursorPosition = beforeMacro.length + macro.text.length + (needsSpace ? 1 : 0)
          refElement.setSelectionRange(newCursorPosition, newCursorPosition)
          refElement.focus()
        }
      }, 0)

      toast.success(`Макрос "${macro.shortcut}" применен`)
    },
    [value, onChange]
  )

  // Обработка выбора макроса мышью
  const handleSuggestionClick = useCallback(
    (macro: typeof macros[0]) => {
      if (macroQuery) {
        insertMacro(macro, macroQuery)
      }
    },
    [macroQuery, insertMacro]
  )

  // Закрытие списка при потере фокуса
  const handleBlur = useCallback(
    (e: React.FocusEvent<HTMLInputElement | HTMLTextAreaElement>) => {
      // Не закрываем, если фокус перешел на Popper
      if (popperRef.current?.contains(e.relatedTarget as Node)) {
        return
      }

      setAnchorEl(null)
      setSuggestions([])
      setMacroQuery(null)

      if (onBlur) {
        onBlur()
      }
    },
    [onBlur]
  )

  return (
    <>
      <TextField
        {...textFieldProps}
        inputRef={currentInputRef}
        value={value}
        onChange={handleChange}
        onKeyDown={handleKeyDown}
        onBlur={handleBlur}
      />

      <Popper
        open={Boolean(anchorEl && suggestions.length > 0)}
        anchorEl={anchorEl}
        placement="bottom-start"
        style={{ zIndex: 1300, maxWidth: '500px' }}
        modifiers={[
          {
            name: 'offset',
            options: {
              offset: [0, 4],
            },
          },
        ]}
      >
        <Paper
          ref={popperRef}
          elevation={3}
          sx={{
            maxHeight: '300px',
            overflow: 'auto',
            mt: 1,
          }}
        >
          <List dense sx={{ p: 0 }}>
            {suggestions.map((macro, index) => (
              <ListItemButton
                key={`${macro.shortcut}-${index}`}
                selected={index === selectedIndex}
                onClick={() => handleSuggestionClick(macro)}
                onMouseEnter={() => setSelectedIndex(index)}
                sx={{
                  '&.Mui-selected': {
                    backgroundColor: 'primary.light',
                    '&:hover': {
                      backgroundColor: 'primary.main',
                    },
                  },
                }}
              >
                <ListItemText
                  primary={
                    <Box sx={{ display: 'flex', alignItems: 'center', gap: 1 }}>
                      <Chip
                        label={macro.shortcut}
                        size="small"
                        color="primary"
                        variant="outlined"
                        sx={{ height: 20, fontSize: '0.7rem' }}
                      />
                      <Typography variant="body2" sx={{ fontWeight: 500 }}>
                        {macro.description || macro.shortcut}
                      </Typography>
                    </Box>
                  }
                  secondary={
                    <Typography
                      variant="caption"
                      color="text.secondary"
                      sx={{
                        mt: 0.5,
                        display: 'block',
                        overflow: 'hidden',
                        textOverflow: 'ellipsis',
                        whiteSpace: 'nowrap',
                      }}
                    >
                      {macro.text.length > 80 ? `${macro.text.substring(0, 80)}...` : macro.text}
                    </Typography>
                  }
                />
              </ListItemButton>
            ))}
          </List>
        </Paper>
      </Popper>
    </>
  )
}

