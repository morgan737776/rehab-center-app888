import React, { useState, useEffect, useRef } from 'react'
import { TextField, TextFieldProps, Popper, Paper, List, ListItem, ListItemText, Box, Typography } from '@mui/material'
import { SUBJECTIVE_TEMPLATES, type QuickTextTemplate } from './QuickTextMacros'

/**
 * Расширенный TextField с поддержкой автозамены макросов
 * Поддерживает ввод ".орви" + Tab -> разворачивание в полный текст
 */
interface TextAutoCompleteProps extends Omit<TextFieldProps, 'onChange'> {
  value: string
  onChange: (value: string) => void
  templates?: QuickTextTemplate[]
  enableMacroExpansion?: boolean // Включить автозамену макросов
  fieldType?: 'subjective' | 'objective' | 'assessment' | 'plan'
}

export const TextAutoComplete: React.FC<TextAutoCompleteProps> = ({
  value,
  onChange,
  templates = SUBJECTIVE_TEMPLATES,
  enableMacroExpansion = true,
  fieldType = 'subjective',
  ...textFieldProps
}) => {
  const [anchorEl, setAnchorEl] = useState<HTMLElement | null>(null)
  const [suggestions, setSuggestions] = useState<QuickTextTemplate[]>([])
  const [cursorPosition, setCursorPosition] = useState(0)
  const inputRef = useRef<HTMLInputElement | HTMLTextAreaElement>(null)

  // Обработка ввода с поиском макросов
  const handleChange = (e: React.ChangeEvent<HTMLInputElement | HTMLTextAreaElement>) => {
    const newValue = e.target.value
    const position = e.target.selectionStart || 0
    
    setCursorPosition(position)
    onChange(newValue)

    if (!enableMacroExpansion) {
      return
    }

    // Ищем макросы перед курсором (начинающиеся с точки)
    const textBeforeCursor = newValue.substring(0, position)
    const lastDotIndex = textBeforeCursor.lastIndexOf('.')
    
    if (lastDotIndex >= 0) {
      const macroText = textBeforeCursor.substring(lastDotIndex)
      const wordBefore = textBeforeCursor.substring(0, lastDotIndex).split(/\s+/).pop() || ''
      
      // Если это начало макроса (после точки нет пробела и меньше 30 символов)
      if (!macroText.includes(' ') && macroText.length < 30 && macroText.length > 1) {
        // Фильтруем шаблоны по совпадению
        const filtered = templates.filter(t => 
          t.label.toLowerCase().includes(macroText.toLowerCase()) ||
          t.label.toLowerCase().startsWith(macroText.toLowerCase())
        )
        
        if (filtered.length > 0) {
          setSuggestions(filtered)
          setAnchorEl(e.target as HTMLElement)
          return
        }
      }
    }

    // Скрываем подсказки, если не найдено совпадений
    setSuggestions([])
    setAnchorEl(null)
  }

  // Обработка нажатия Tab для разворачивания макроса
  const handleKeyDown = (e: React.KeyboardEvent<HTMLInputElement | HTMLTextAreaElement>) => {
    if (e.key === 'Tab' && suggestions.length > 0 && anchorEl) {
      e.preventDefault()
      const textBeforeCursor = value.substring(0, cursorPosition)
      const lastDotIndex = textBeforeCursor.lastIndexOf('.')
      
      if (lastDotIndex >= 0) {
        // Заменяем макрос на первый подходящий шаблон
        const selectedTemplate = suggestions[0]
        const textBeforeMacro = value.substring(0, lastDotIndex)
        const textAfterCursor = value.substring(cursorPosition)
        const newValue = textBeforeMacro + selectedTemplate.text + ' ' + textAfterCursor
        
        onChange(newValue)
        setSuggestions([])
        setAnchorEl(null)
        
        // Устанавливаем курсор после вставленного текста
        setTimeout(() => {
          if (inputRef.current) {
            const newPosition = lastDotIndex + selectedTemplate.text.length + 1
            if (inputRef.current.setSelectionRange) {
              inputRef.current.setSelectionRange(newPosition, newPosition)
            } else if ('selectionStart' in inputRef.current) {
              inputRef.current.selectionStart = newPosition
              inputRef.current.selectionEnd = newPosition
            }
            inputRef.current.focus()
          }
        }, 0)
      }
    } else if (e.key === 'Escape') {
      setSuggestions([])
      setAnchorEl(null)
    }
  }

  const handleSelectSuggestion = (template: QuickTextTemplate) => {
    const textBeforeCursor = value.substring(0, cursorPosition)
    const lastDotIndex = textBeforeCursor.lastIndexOf('.')
    
    if (lastDotIndex >= 0) {
      const textBeforeMacro = value.substring(0, lastDotIndex)
      const textAfterCursor = value.substring(cursorPosition)
      const newValue = textBeforeMacro + template.text + ' ' + textAfterCursor
      
      onChange(newValue)
      setSuggestions([])
      setAnchorEl(null)
    }
  }

  const open = Boolean(anchorEl) && suggestions.length > 0

  return (
    <>
      <TextField
        {...textFieldProps}
        inputRef={inputRef}
        value={value}
        onChange={handleChange}
        onKeyDown={handleKeyDown}
        onBlur={() => {
          // Не скрываем подсказки сразу, чтобы можно было кликнуть
          setTimeout(() => {
            setSuggestions([])
            setAnchorEl(null)
          }, 200)
        }}
      />
      <Popper
        open={open}
        anchorEl={anchorEl}
        placement="bottom-start"
        style={{ zIndex: 1300, width: anchorEl?.offsetWidth || 'auto' }}
      >
        <Paper elevation={3}>
          <List dense>
            {suggestions.map((template, index) => (
              <ListItem
                key={template.id}
                button
                onClick={() => handleSelectSuggestion(template)}
                selected={index === 0}
              >
                <ListItemText
                  primary={template.label}
                  secondary={
                    <Typography variant="caption" noWrap>
                      {template.text.substring(0, 80)}
                      {template.text.length > 80 ? '...' : ''}
                    </Typography>
                  }
                />
              </ListItem>
            ))}
          </List>
          <Box sx={{ p: 1, bgcolor: 'grey.100', borderTop: 1, borderColor: 'divider' }}>
            <Typography variant="caption" color="text.secondary">
              Нажмите Tab для выбора первого варианта или кликните для выбора
            </Typography>
          </Box>
        </Paper>
      </Popper>
    </>
  )
}

