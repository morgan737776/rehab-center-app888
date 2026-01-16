/**
 * Компонент для управления текстовыми макросами
 * Позволяет врачам создавать и использовать шорткаты для быстрой вставки текста
 */

import React, { useState } from 'react'
import {
  Dialog,
  DialogTitle,
  DialogContent,
  DialogActions,
  Button,
  TextField,
  Box,
  Typography,
  Chip,
  List,
  ListItem,
  ListItemText,
  IconButton,
  Divider,
  Alert,
} from '@mui/material'
import { Add, Delete, Edit, ContentCopy } from '@mui/icons-material'
import { useTextMacros, TextMacro } from '../../utils/textMacros'

interface TextMacroEditorProps {
  open: boolean
  onClose: () => void
}

export const TextMacroEditor: React.FC<TextMacroEditorProps> = ({ open, onClose }) => {
  const { macros, addMacro, removeMacro, getByCategory } = useTextMacros()
  const [editingMacro, setEditingMacro] = useState<TextMacro | null>(null)
  const [formData, setFormData] = useState<Partial<TextMacro>>({
    shortcut: '',
    text: '',
    description: '',
    category: 'Осмотр',
  })

  const categories = ['Осмотр', 'Диагноз', 'Лечение', 'Другое']

  const handleSave = () => {
    if (!formData.shortcut || !formData.text) {
      return
    }

    if (editingMacro) {
      // Обновление существующего макроса
      removeMacro(editingMacro.shortcut)
    }

    addMacro({
      shortcut: formData.shortcut,
      text: formData.text,
      description: formData.description || '',
      category: formData.category || 'Другое',
    })

    setFormData({ shortcut: '', text: '', description: '', category: 'Осмотр' })
    setEditingMacro(null)
  }

  const handleEdit = (macro: TextMacro) => {
    setEditingMacro(macro)
    setFormData(macro)
  }

  const handleDelete = (shortcut: string) => {
    if (window.confirm('Удалить этот макрос?')) {
      removeMacro(shortcut)
      if (editingMacro?.shortcut === shortcut) {
        setEditingMacro(null)
        setFormData({ shortcut: '', text: '', description: '', category: 'Осмотр' })
      }
    }
  }

  const handleCopy = (text: string) => {
    navigator.clipboard.writeText(text)
  }

  return (
    <Dialog open={open} onClose={onClose} maxWidth="md" fullWidth>
      <DialogTitle>Управление текстовыми макросами</DialogTitle>
      <DialogContent>
        <Alert severity="info" sx={{ mb: 2 }}>
          Используйте шорткаты для быстрой вставки текста. Введите `.` или `/` в поле текста документа, чтобы увидеть список доступных макросов. Нажмите Enter для применения.
        </Alert>

        <Box sx={{ mb: 3 }}>
          <Typography variant="h6" gutterBottom>
            {editingMacro ? 'Редактировать макрос' : 'Создать новый макрос'}
          </Typography>
          <TextField
            fullWidth
            label="Шорткат (например, .осмотр или /осмотр)"
            value={formData.shortcut}
            onChange={(e) => setFormData({ ...formData, shortcut: e.target.value })}
            margin="normal"
            placeholder=".осмотр или /осмотр"
            helperText="Начните с . или / для удобства. Можно создать оба варианта для одного макроса."
          />
          <TextField
            fullWidth
            label="Текст макроса"
            value={formData.text}
            onChange={(e) => setFormData({ ...formData, text: e.target.value })}
            margin="normal"
            multiline
            rows={4}
            placeholder="Введите текст, который будет вставлен при использовании шортката"
          />
          <TextField
            fullWidth
            label="Описание (необязательно)"
            value={formData.description}
            onChange={(e) => setFormData({ ...formData, description: e.target.value })}
            margin="normal"
          />
          <Box sx={{ mt: 2 }}>
            <Typography variant="body2" gutterBottom>
              Категория:
            </Typography>
            <Box sx={{ display: 'flex', gap: 1, flexWrap: 'wrap' }}>
              {categories.map((cat) => (
                <Chip
                  key={cat}
                  label={cat}
                  onClick={() => setFormData({ ...formData, category: cat })}
                  color={formData.category === cat ? 'primary' : 'default'}
                  variant={formData.category === cat ? 'filled' : 'outlined'}
                />
              ))}
            </Box>
          </Box>
          <Button
            variant="contained"
            startIcon={<Add />}
            onClick={handleSave}
            sx={{ mt: 2 }}
            disabled={!formData.shortcut || !formData.text}
          >
            {editingMacro ? 'Обновить' : 'Создать'}
          </Button>
          {editingMacro && (
            <Button
              variant="outlined"
              onClick={() => {
                setEditingMacro(null)
                setFormData({ shortcut: '', text: '', description: '', category: 'Осмотр' })
              }}
              sx={{ mt: 2, ml: 2 }}
            >
              Отмена
            </Button>
          )}
        </Box>

        <Divider sx={{ my: 3 }} />

        <Typography variant="h6" gutterBottom>
          Доступные макросы
        </Typography>

        {categories.map((category) => {
          const categoryMacros = getByCategory(category)
          if (categoryMacros.length === 0) return null

          return (
            <Box key={category} sx={{ mb: 3 }}>
              <Typography variant="subtitle1" color="primary" gutterBottom>
                {category}
              </Typography>
              <List>
                {categoryMacros.map((macro) => (
                  <ListItem
                    key={macro.shortcut}
                    secondaryAction={
                      <Box>
                        <IconButton
                          edge="end"
                          onClick={() => handleCopy(macro.text)}
                          title="Копировать текст"
                        >
                          <ContentCopy />
                        </IconButton>
                        <IconButton
                          edge="end"
                          onClick={() => handleEdit(macro)}
                          title="Редактировать"
                        >
                          <Edit />
                        </IconButton>
                        {!defaultMacros.find((m) => m.shortcut === macro.shortcut) && (
                          <IconButton
                            edge="end"
                            onClick={() => handleDelete(macro.shortcut)}
                            title="Удалить"
                            color="error"
                          >
                            <Delete />
                          </IconButton>
                        )}
                      </Box>
                    }
                  >
                    <ListItemText
                      primary={
                        <Box sx={{ display: 'flex', alignItems: 'center', gap: 1 }}>
                          <Chip label={macro.shortcut} size="small" color="primary" />
                          {macro.description && (
                            <Typography variant="body2" color="text.secondary">
                              {macro.description}
                            </Typography>
                          )}
                        </Box>
                      }
                      secondary={
                        <Typography
                          variant="body2"
                          color="text.secondary"
                          sx={{
                            mt: 1,
                            maxHeight: 60,
                            overflow: 'hidden',
                            textOverflow: 'ellipsis',
                          }}
                        >
                          {macro.text}
                        </Typography>
                      }
                    />
                  </ListItem>
                ))}
              </List>
            </Box>
          )
        })}
      </DialogContent>
      <DialogActions>
        <Button onClick={onClose}>Закрыть</Button>
      </DialogActions>
    </Dialog>
  )
}

import { defaultMacros } from '../../utils/textMacros'

