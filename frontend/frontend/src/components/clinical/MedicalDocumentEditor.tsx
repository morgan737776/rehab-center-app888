import React, { useRef, useEffect, useState } from 'react'
import {
  Box,
  Paper,
  Toolbar,
  IconButton,
  Divider,
  Typography,
  Tooltip,
  Button,
  Stack,
  Menu,
  MenuItem,
  ListItemIcon,
  ListItemText,
} from '@mui/material'
import FormatBoldIcon from '@mui/icons-material/FormatBold'
import FormatItalicIcon from '@mui/icons-material/FormatItalic'
import FormatUnderlinedIcon from '@mui/icons-material/FormatUnderlined'
import TitleIcon from '@mui/icons-material/Title'
import ListIcon from '@mui/icons-material/List'
import FormatListBulletedIcon from '@mui/icons-material/FormatListBulleted'
import FormatListNumberedIcon from '@mui/icons-material/FormatListNumbered'
import UndoIcon from '@mui/icons-material/Undo'
import RedoIcon from '@mui/icons-material/Redo'
import { alpha } from '@mui/material/styles'

interface MedicalDocumentEditorProps {
  value: string
  onChange: (value: string) => void
  onBlur?: () => void
  placeholder?: string
  disabled?: boolean
  minHeight?: number
}

export const MedicalDocumentEditor: React.FC<MedicalDocumentEditorProps> = ({
  value,
  onChange,
  onBlur,
  placeholder = 'Введите текст осмотра...',
  disabled = false,
  minHeight = 400,
}) => {
  const editorRef = useRef<HTMLDivElement>(null)
  const [isFocused, setIsFocused] = useState(false)
  const [sectionsMenuAnchor, setSectionsMenuAnchor] = useState<null | HTMLElement>(null)

  useEffect(() => {
    if (editorRef.current) {
      const currentContent = editorRef.current.innerHTML.trim()
      const newContent = value || ''
      
      // Устанавливаем HTML только если он отличается от текущего
      // Это предотвращает сброс курсора при каждом обновлении
      if (currentContent !== newContent) {
        const selection = window.getSelection()
        const range = selection?.rangeCount ? selection.getRangeAt(0) : null
        const savedRange = range?.cloneRange()
        const cursorOffset = range?.startOffset || 0

        // Если значение пустое, устанавливаем пустой параграф для placeholder
        if (!newContent || newContent === '<br>' || newContent === '<p><br></p>') {
          editorRef.current.innerHTML = ''
        } else {
          editorRef.current.innerHTML = newContent
        }

        // Восстанавливаем позицию курсора
        if (savedRange && selection && editorRef.current) {
          try {
            // Пытаемся восстановить курсор в том же месте
            const textNodes = getTextNodes(editorRef.current)
            if (textNodes.length > 0) {
              const targetNode = textNodes[0]
              const offset = Math.min(cursorOffset, targetNode.textContent?.length || 0)
              const newRange = document.createRange()
              newRange.setStart(targetNode, offset)
              newRange.collapse(true)
              selection.removeAllRanges()
              selection.addRange(newRange)
            }
          } catch (e) {
            // Игнорируем ошибки восстановления курсора
          }
        }
      }
    }
  }, [value])

  // Вспомогательная функция для получения текстовых узлов
  const getTextNodes = (node: Node): Text[] => {
    const textNodes: Text[] = []
    const walker = document.createTreeWalker(node, NodeFilter.SHOW_TEXT, null)
    let textNode
    while ((textNode = walker.nextNode())) {
      textNodes.push(textNode as Text)
    }
    return textNodes
  }

  const handleInput = () => {
    if (editorRef.current) {
      let html = editorRef.current.innerHTML
      
      // Очищаем пустые параграфы и br теги для пустого контента
      if (!html || html === '<br>' || html === '<p><br></p>' || html.trim() === '<p></p>') {
        html = ''
      }
      
      onChange(html)
    }
  }

  const execCommand = (command: string, value?: string) => {
    document.execCommand(command, false, value)
    editorRef.current?.focus()
    handleInput()
  }

  const insertSection = (title: string) => {
    const selection = window.getSelection()
    if (!selection || !editorRef.current) return

    const range = selection.getRangeAt(0)
    const h3 = document.createElement('h3')
    h3.textContent = title
    h3.style.marginTop = '16px'
    h3.style.marginBottom = '8px'
    h3.style.fontWeight = '600'
    h3.style.fontSize = '1.1rem'

    range.insertNode(h3)
    range.setStartAfter(h3)
    range.collapse(true)
    selection.removeAllRanges()
    selection.addRange(range)

    // Добавляем пустой параграф после заголовка
    const p = document.createElement('p')
    p.innerHTML = '<br>'
    range.insertNode(p)
    range.setStart(p, 0)
    range.collapse(true)
    selection.removeAllRanges()
    selection.addRange(range)

    editorRef.current.focus()
    handleInput()
  }

  const medicalSections = [
    'Жалобы',
    'Анамнез заболевания',
    'Анамнез жизни',
    'Объективный статус',
    'Объем движений',
    'Данные инструментальных исследований',
    'Диагноз (МКБ-10)',
    'План лечения',
    'Рекомендации',
  ]

  return (
    <Paper
      elevation={isFocused ? 2 : 1}
      sx={{
        border: `2px solid ${isFocused ? 'primary.main' : 'divider'}`,
        borderRadius: 2,
        transition: 'all 0.2s',
        overflow: 'hidden',
      }}
    >
      {/* Панель инструментов */}
      <Toolbar
        variant="dense"
        sx={{
          bgcolor: 'background.default',
          borderBottom: 1,
          borderColor: 'divider',
          minHeight: 48,
          gap: 0.5,
          flexWrap: 'wrap',
        }}
      >
        {/* Форматирование текста */}
        <Tooltip title="Жирный (Ctrl+B)">
          <IconButton
            size="small"
            onClick={() => execCommand('bold')}
            disabled={disabled}
            sx={{
              bgcolor: (theme) =>
                document.queryCommandState('bold')
                  ? alpha(theme.palette.primary.main, 0.1)
                  : 'transparent',
            }}
          >
            <FormatBoldIcon fontSize="small" />
          </IconButton>
        </Tooltip>
        <Tooltip title="Курсив (Ctrl+I)">
          <IconButton
            size="small"
            onClick={() => execCommand('italic')}
            disabled={disabled}
            sx={{
              bgcolor: (theme) =>
                document.queryCommandState('italic')
                  ? alpha(theme.palette.primary.main, 0.1)
                  : 'transparent',
            }}
          >
            <FormatItalicIcon fontSize="small" />
          </IconButton>
        </Tooltip>
        <Tooltip title="Подчеркнутый (Ctrl+U)">
          <IconButton
            size="small"
            onClick={() => execCommand('underline')}
            disabled={disabled}
            sx={{
              bgcolor: (theme) =>
                document.queryCommandState('underline')
                  ? alpha(theme.palette.primary.main, 0.1)
                  : 'transparent',
            }}
          >
            <FormatUnderlinedIcon fontSize="small" />
          </IconButton>
        </Tooltip>

        <Divider orientation="vertical" flexItem sx={{ mx: 0.5 }} />

        {/* Заголовки */}
        <Tooltip title="Заголовок 2">
          <IconButton
            size="small"
            onClick={() => execCommand('formatBlock', 'h2')}
            disabled={disabled}
          >
            <TitleIcon fontSize="small" />
          </IconButton>
        </Tooltip>

        <Divider orientation="vertical" flexItem sx={{ mx: 0.5 }} />

        {/* Списки */}
        <Tooltip title="Маркированный список">
          <IconButton
            size="small"
            onClick={() => execCommand('insertUnorderedList')}
            disabled={disabled}
          >
            <FormatListBulletedIcon fontSize="small" />
          </IconButton>
        </Tooltip>
        <Tooltip title="Нумерованный список">
          <IconButton
            size="small"
            onClick={() => execCommand('insertOrderedList')}
            disabled={disabled}
          >
            <FormatListNumberedIcon fontSize="small" />
          </IconButton>
        </Tooltip>

        <Divider orientation="vertical" flexItem sx={{ mx: 0.5 }} />

        {/* Отмена/Повтор */}
        <Tooltip title="Отменить (Ctrl+Z)">
          <IconButton size="small" onClick={() => execCommand('undo')} disabled={disabled}>
            <UndoIcon fontSize="small" />
          </IconButton>
        </Tooltip>
        <Tooltip title="Повторить (Ctrl+Y)">
          <IconButton size="small" onClick={() => execCommand('redo')} disabled={disabled}>
            <RedoIcon fontSize="small" />
          </IconButton>
        </Tooltip>

        <Box sx={{ flex: 1 }} />

        {/* Быстрые разделы */}
        <Tooltip title="Добавить раздел осмотра">
          <>
            <Button
              size="small"
              startIcon={<ListIcon />}
              onClick={(e) => setSectionsMenuAnchor(e.currentTarget)}
              disabled={disabled}
              sx={{ textTransform: 'none' }}
            >
              Разделы
            </Button>
            <Menu
              anchorEl={sectionsMenuAnchor}
              open={Boolean(sectionsMenuAnchor)}
              onClose={() => setSectionsMenuAnchor(null)}
              PaperProps={{
                sx: { maxHeight: 400, width: 300 },
              }}
            >
              {medicalSections.map((section) => (
                <MenuItem
                  key={section}
                  onClick={() => {
                    insertSection(section)
                    setSectionsMenuAnchor(null)
                  }}
                >
                  <ListItemIcon>
                    <ListIcon fontSize="small" />
                  </ListItemIcon>
                  <ListItemText>{section}</ListItemText>
                </MenuItem>
              ))}
            </Menu>
          </>
        </Tooltip>
      </Toolbar>

      {/* Область редактирования */}
      <Box
        ref={editorRef}
        contentEditable={!disabled}
        onInput={handleInput}
        onFocus={() => setIsFocused(true)}
        onBlur={(e) => {
          setIsFocused(false)
          if (onBlur) {
            onBlur()
          }
        }}
        suppressContentEditableWarning
        sx={{
          minHeight: minHeight,
          maxHeight: 600,
          overflowY: 'auto',
          padding: 3,
          outline: 'none',
          fontSize: '1rem',
          lineHeight: 1.6,
          fontFamily: 'inherit',
          '&:empty:before': {
            content: `"${placeholder}"`,
            color: 'text.disabled',
            pointerEvents: 'none',
          },
          '& h2': {
            fontSize: '1.5rem',
            fontWeight: 600,
            marginTop: '24px',
            marginBottom: '12px',
            color: 'primary.main',
          },
          '& h3': {
            fontSize: '1.2rem',
            fontWeight: 600,
            marginTop: '16px',
            marginBottom: '8px',
            color: 'text.primary',
          },
          '& p': {
            marginBottom: '8px',
            minHeight: '1.5em',
          },
          '& ul, & ol': {
            marginLeft: '24px',
            marginBottom: '8px',
          },
          '& li': {
            marginBottom: '4px',
          },
          '& strong': {
            fontWeight: 600,
          },
          '& em': {
            fontStyle: 'italic',
          },
          '& u': {
            textDecoration: 'underline',
          },
        }}
      />
    </Paper>
  )
}

