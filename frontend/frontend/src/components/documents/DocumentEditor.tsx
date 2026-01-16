import React, { useState, useEffect, useRef } from 'react'
import {
  Box,
  Button,
  Dialog,
  DialogTitle,
  DialogContent,
  DialogActions,
  TextField,
  Toolbar,
  IconButton,
  Typography,
  Alert,
  Stack,
  Tabs,
  Tab,
  Paper,
} from '@mui/material'
import {
  FormatBold,
  FormatItalic,
  FormatUnderlined,
  FormatAlignLeft,
  FormatAlignCenter,
  FormatAlignRight,
  FormatListBulleted,
  FormatListNumbered,
  Undo,
  Redo,
  Save,
} from '@mui/icons-material'
import PrintIcon from '@mui/icons-material/Print'
import PreviewIcon from '@mui/icons-material/Preview'
import { documentGenerationService, GeneratedDocument } from '@/services/documentGeneration.service'

interface DocumentEditorProps {
  open: boolean
  document: GeneratedDocument | null
  onClose: () => void
  onSave: () => void
}

export const DocumentEditor: React.FC<DocumentEditorProps> = ({
  open,
  document,
  onClose,
  onSave,
}) => {
  const [content, setContent] = useState('')
  const [isEditing, setIsEditing] = useState(false)
  const [activeTab, setActiveTab] = useState(0)
  const editorRef = useRef<HTMLDivElement>(null)
  const previewFrameRef = useRef<HTMLIFrameElement>(null)
  const [history, setHistory] = useState<string[]>([])
  const [historyIndex, setHistoryIndex] = useState(-1)

  useEffect(() => {
    if (document) {
      setContent(document.generatedContent || '')
      setHistory([document.generatedContent || ''])
      setHistoryIndex(0)
      setIsEditing(false)
    }
  }, [document])

  const executeCommand = (command: string, value?: string) => {
    if (editorRef.current) {
      editorRef.current.focus()
      try {
        // Используем document.execCommand (deprecated, но работает)
        const success = document.execCommand(command, false, value)
        if (success) {
          updateContent()
        }
      } catch (error) {
        console.warn('Ошибка выполнения команды:', error)
      }
    }
  }

  const updateContent = () => {
    if (editorRef.current) {
      const newContent = editorRef.current.innerHTML
      setContent(newContent)
      
      // Сохраняем в историю
      const newHistory = history.slice(0, historyIndex + 1)
      newHistory.push(newContent)
      if (newHistory.length > 50) newHistory.shift() // Ограничиваем историю
      setHistory(newHistory)
      setHistoryIndex(newHistory.length - 1)
    }
  }

  const handleUndo = () => {
    if (historyIndex > 0) {
      const prevContent = history[historyIndex - 1]
      setContent(prevContent)
      if (editorRef.current) {
        editorRef.current.innerHTML = prevContent
      }
      setHistoryIndex(historyIndex - 1)
    }
  }

  const handleRedo = () => {
    if (historyIndex < history.length - 1) {
      const nextContent = history[historyIndex + 1]
      setContent(nextContent)
      if (editorRef.current) {
        editorRef.current.innerHTML = nextContent
      }
      setHistoryIndex(historyIndex + 1)
    }
  }

  const handleSave = async () => {
    if (!document) return

    try {
      await documentGenerationService.updateDocument(document.id, { content })
      onSave()
      setIsEditing(false)
    } catch (error) {
      console.error('Ошибка сохранения:', error)
      alert('Не удалось сохранить документ')
    }
  }

  const handlePrint = async () => {
    if (!document) return

    try {
      const previewHtml = await documentGenerationService.getPreview(document.id)
      const printWindow = window.open('', '_blank')
      if (printWindow) {
        printWindow.document.write(previewHtml)
        printWindow.document.close()
        setTimeout(() => {
          printWindow.print()
        }, 250)
      }
    } catch (error) {
      console.error('Ошибка печати:', error)
    }
  }

  const handlePreview = async () => {
    if (!document) return

    try {
      const previewHtml = await documentGenerationService.getPreview(document.id)
      if (previewFrameRef.current) {
        const frame = previewFrameRef.current
        frame.srcdoc = previewHtml
        setActiveTab(1)
      }
    } catch (error) {
      console.error('Ошибка предпросмотра:', error)
    }
  }

  if (!document) return null

  const canEdit = !document.isSigned

  return (
    <Dialog open={open} onClose={onClose} maxWidth="lg" fullWidth>
      <DialogTitle>
        <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
          <Typography variant="h6">
            {document.documentNumber} - {document.documentType}
          </Typography>
          <Stack direction="row" spacing={1}>
            <Button
              variant="outlined"
              size="small"
              startIcon={<PreviewIcon />}
              onClick={handlePreview}
            >
              Предпросмотр
            </Button>
            <Button
              variant="outlined"
              size="small"
              startIcon={<PrintIcon />}
              onClick={handlePrint}
            >
              Печать
            </Button>
          </Stack>
        </Box>
      </DialogTitle>
      <DialogContent>
        {!canEdit && (
          <Alert severity="warning" sx={{ mb: 2 }}>
            Документ подписан и не может быть отредактирован. Создайте новую версию для редактирования.
          </Alert>
        )}

        <Tabs value={activeTab} onChange={(_, v) => setActiveTab(v)} sx={{ mb: 2 }}>
          <Tab label="Редактирование" disabled={!canEdit} />
          <Tab label="Предпросмотр" />
        </Tabs>

        {activeTab === 0 && canEdit && (
          <Box>
            <Paper sx={{ border: '1px solid #e0e0e0', mb: 2 }}>
              <Toolbar variant="dense" sx={{ bgcolor: '#f5f5f5', borderBottom: '1px solid #e0e0e0' }}>
                <IconButton
                  size="small"
                  onClick={() => executeCommand('bold')}
                  title="Жирный"
                >
                  <FormatBold />
                </IconButton>
                <IconButton
                  size="small"
                  onClick={() => executeCommand('italic')}
                  title="Курсив"
                >
                  <FormatItalic />
                </IconButton>
                <IconButton
                  size="small"
                  onClick={() => executeCommand('underline')}
                  title="Подчёркнутый"
                >
                  <FormatUnderlined />
                </IconButton>
                <Box sx={{ width: 16 }} />
                <IconButton
                  size="small"
                  onClick={() => executeCommand('justifyLeft')}
                  title="Выровнять по левому краю"
                >
                  <FormatAlignLeft />
                </IconButton>
                <IconButton
                  size="small"
                  onClick={() => executeCommand('justifyCenter')}
                  title="Выровнять по центру"
                >
                  <FormatAlignCenter />
                </IconButton>
                <IconButton
                  size="small"
                  onClick={() => executeCommand('justifyRight')}
                  title="Выровнять по правому краю"
                >
                  <FormatAlignRight />
                </IconButton>
                <Box sx={{ width: 16 }} />
                <IconButton
                  size="small"
                  onClick={() => executeCommand('insertUnorderedList')}
                  title="Маркированный список"
                >
                  <FormatListBulleted />
                </IconButton>
                <IconButton
                  size="small"
                  onClick={() => executeCommand('insertOrderedList')}
                  title="Нумерованный список"
                >
                  <FormatListNumbered />
                </IconButton>
                <Box sx={{ flex: 1 }} />
                <IconButton
                  size="small"
                  onClick={handleUndo}
                  disabled={historyIndex <= 0}
                  title="Отменить"
                >
                  <Undo />
                </IconButton>
                <IconButton
                  size="small"
                  onClick={handleRedo}
                  disabled={historyIndex >= history.length - 1}
                  title="Повторить"
                >
                  <Redo />
                </IconButton>
              </Toolbar>
              <Box
                ref={editorRef}
                contentEditable
                onInput={updateContent}
                dangerouslySetInnerHTML={{ __html: content }}
                sx={{
                  minHeight: '400px',
                  maxHeight: '600px',
                  overflowY: 'auto',
                  padding: 2,
                  '&:focus': {
                    outline: '2px solid #1976d2',
                    outlineOffset: -2,
                  },
                }}
              />
            </Paper>
          </Box>
        )}

        {activeTab === 1 && (
          <Box>
            <iframe
              ref={previewFrameRef}
              style={{
                width: '100%',
                height: '600px',
                border: '1px solid #e0e0e0',
              }}
              title="Предпросмотр документа"
            />
          </Box>
        )}

        {!canEdit && activeTab === 0 && (
          <Box
            dangerouslySetInnerHTML={{ __html: content }}
            sx={{
              padding: 2,
              border: '1px solid #e0e0e0',
              borderRadius: 1,
              minHeight: '400px',
            }}
          />
        )}
      </DialogContent>
      <DialogActions>
        <Button onClick={onClose}>Закрыть</Button>
        {canEdit && activeTab === 0 && (
          <Button
            variant="contained"
            startIcon={<Save />}
            onClick={handleSave}
          >
            Сохранить
          </Button>
        )}
      </DialogActions>
    </Dialog>
  )
}

