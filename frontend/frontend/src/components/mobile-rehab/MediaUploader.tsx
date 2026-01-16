import React, { useState, useRef } from 'react'
import {
  Box,
  Button,
  Typography,
  Grid,
  Paper,
  IconButton,
  Alert,
  LinearProgress,
  Dialog,
  DialogTitle,
  DialogContent,
  DialogActions,
} from '@mui/material'
import CloudUploadIcon from '@mui/icons-material/CloudUpload'
import ImageIcon from '@mui/icons-material/Image'
import VideoLibraryIcon from '@mui/icons-material/VideoLibrary'
import InsertDriveFileIcon from '@mui/icons-material/InsertDriveFile'
import DeleteIcon from '@mui/icons-material/Delete'
import VisibilityIcon from '@mui/icons-material/Visibility'

export interface MediaFile {
  id: string
  file: File
  preview?: string
  type: 'photo' | 'video' | 'audio' | 'document'
  uploaded?: boolean
  uploadProgress?: number
  error?: string
}

interface MediaUploaderProps {
  maxFiles?: number
  maxFileSize?: number // в байтах
  acceptedTypes?: string[]
  onFilesChange: (files: MediaFile[]) => void
  value?: MediaFile[]
  label?: string
  description?: string
}

/**
 * Компонент для загрузки медиа файлов (фото, видео, документы)
 */
export const MediaUploader: React.FC<MediaUploaderProps> = ({
  maxFiles = 10,
  maxFileSize = 100 * 1024 * 1024, // 100 MB
  acceptedTypes = ['*/*'], // Разрешаем все форматы по умолчанию
  onFilesChange,
  value = [],
  label = 'Медиа файлы',
  description,
}) => {
  const fileInputRef = useRef<HTMLInputElement>(null)
  const [previewDialog, setPreviewDialog] = useState<{ open: boolean; url: string; type: string }>({
    open: false,
    url: '',
    type: '',
  })

  const getFileType = (file: File): 'photo' | 'video' | 'audio' | 'document' => {
    if (file.type.startsWith('image/')) return 'photo'
    if (file.type.startsWith('video/')) return 'video'
    if (file.type.startsWith('audio/')) return 'audio'
    return 'document'
  }

  const getFileIcon = (type: string) => {
    switch (type) {
      case 'photo':
        return <ImageIcon />
      case 'video':
        return <VideoLibraryIcon />
      case 'audio':
        return <InsertDriveFileIcon />
      default:
        return <InsertDriveFileIcon />
    }
  }

  const handleFileSelect = async (e: React.ChangeEvent<HTMLInputElement>) => {
    const files = Array.from(e.target.files || [])
    const newFiles: MediaFile[] = []

    for (const file of files) {
      // Проверка размера
      if (file.size > maxFileSize) {
        alert(`Файл ${file.name} превышает максимальный размер ${maxFileSize / 1024 / 1024}MB`)
        continue
      }

      // Проверка типа
      // Если разрешены все форматы, пропускаем проверку
      const allowAllTypes = acceptedTypes.includes('*/*') || acceptedTypes.length === 0
      if (!allowAllTypes) {
        const isAccepted = acceptedTypes.some((type) => {
          if (type.endsWith('/*')) {
            return file.type.startsWith(type.slice(0, -2))
          }
          return file.type === type
        })
        if (!isAccepted) {
          alert(`Неподдерживаемый тип файла: ${file.name}`)
          continue
        }
      }

      const mediaFile: MediaFile = {
        id: Math.random().toString(36).substr(2, 9),
        file,
        type: getFileType(file),
      }

      // Создание preview для изображений
      if (mediaFile.type === 'photo') {
        const reader = new FileReader()
        reader.onload = (e) => {
          mediaFile.preview = e.target?.result as string
          newFiles.push(mediaFile)
          if (newFiles.length === files.length) {
            onFilesChange([...value, ...newFiles])
          }
        }
        reader.readAsDataURL(file)
      } else {
        newFiles.push(mediaFile)
      }
    }

    if (newFiles.length > 0 && !newFiles.some((f) => f.type === 'photo')) {
      onFilesChange([...value, ...newFiles])
    }

    // Сброс input
    if (fileInputRef.current) {
      fileInputRef.current.value = ''
    }
  }

  const handleRemove = (id: string) => {
    onFilesChange(value.filter((f) => f.id !== id))
  }

  const handlePreview = (file: MediaFile) => {
    if (file.preview) {
      setPreviewDialog({
        open: true,
        url: file.preview,
        type: file.type,
      })
    } else if (file.type === 'photo' || file.type === 'video') {
      const url = URL.createObjectURL(file.file)
      setPreviewDialog({
        open: true,
        url,
        type: file.type,
      })
    }
  }

  const formatFileSize = (bytes: number) => {
    if (bytes < 1024) return bytes + ' B'
    if (bytes < 1024 * 1024) return (bytes / 1024).toFixed(1) + ' KB'
    return (bytes / 1024 / 1024).toFixed(1) + ' MB'
  }

  return (
    <Box>
      <Box sx={{ mb: 2 }}>
        <Typography variant="subtitle2" gutterBottom>
          {label}
        </Typography>
        {description && (
          <Typography variant="caption" color="text.secondary">
            {description}
          </Typography>
        )}
        <Typography variant="caption" color="text.secondary" display="block">
          Максимум файлов: {maxFiles}, Максимальный размер: {formatFileSize(maxFileSize)}
        </Typography>
      </Box>

      {value.length >= maxFiles && (
        <Alert severity="warning" sx={{ mb: 2 }}>
          Достигнуто максимальное количество файлов ({maxFiles})
        </Alert>
      )}

      <Button
        variant="outlined"
        component="label"
        startIcon={<CloudUploadIcon />}
        disabled={value.length >= maxFiles}
        sx={{ mb: 2 }}
      >
        Загрузить файлы
        <input
          ref={fileInputRef}
          type="file"
          hidden
          multiple
          accept={acceptedTypes.join(',')}
          onChange={handleFileSelect}
        />
      </Button>

      {value.length > 0 && (
        <Grid container spacing={2} sx={{ mt: 1 }}>
          {value.map((mediaFile) => (
            <Grid item xs={12} sm={6} md={4} key={mediaFile.id}>
              <Paper
                sx={{
                  p: 1,
                  position: 'relative',
                  border: '1px solid',
                  borderColor: 'divider',
                }}
              >
                {mediaFile.preview && mediaFile.type === 'photo' ? (
                  <Box
                    component="img"
                    src={mediaFile.preview}
                    alt={mediaFile.file.name}
                    sx={{
                      width: '100%',
                      height: 150,
                      objectFit: 'cover',
                      borderRadius: 1,
                      cursor: 'pointer',
                    }}
                    onClick={() => handlePreview(mediaFile)}
                  />
                ) : (
                  <Box
                    sx={{
                      width: '100%',
                      height: 150,
                      display: 'flex',
                      alignItems: 'center',
                      justifyContent: 'center',
                      backgroundColor: 'grey.100',
                      borderRadius: 1,
                    }}
                  >
                    {getFileIcon(mediaFile.type)}
                  </Box>
                )}

                <Box sx={{ mt: 1 }}>
                  <Typography variant="caption" noWrap>
                    {mediaFile.file.name}
                  </Typography>
                  <Typography variant="caption" color="text.secondary" display="block">
                    {formatFileSize(mediaFile.file.size)}
                  </Typography>
                </Box>

                <Box sx={{ position: 'absolute', top: 8, right: 8, display: 'flex', gap: 0.5 }}>
                  {mediaFile.type === 'photo' && mediaFile.preview && (
                    <IconButton
                      size="small"
                      onClick={() => handlePreview(mediaFile)}
                      sx={{ backgroundColor: 'rgba(255,255,255,0.9)' }}
                    >
                      <VisibilityIcon fontSize="small" />
                    </IconButton>
                  )}
                  <IconButton
                    size="small"
                    onClick={() => handleRemove(mediaFile.id)}
                    sx={{ backgroundColor: 'rgba(255,255,255,0.9)' }}
                    color="error"
                  >
                    <DeleteIcon fontSize="small" />
                  </IconButton>
                </Box>

                {mediaFile.uploadProgress !== undefined && (
                  <LinearProgress
                    variant="determinate"
                    value={mediaFile.uploadProgress}
                    sx={{ mt: 1 }}
                  />
                )}

                {mediaFile.error && (
                  <Alert severity="error" sx={{ mt: 1 }}>
                    {mediaFile.error}
                  </Alert>
                )}
              </Paper>
            </Grid>
          ))}
        </Grid>
      )}

      {/* Диалог preview */}
      <Dialog
        open={previewDialog.open}
        onClose={() => setPreviewDialog({ open: false, url: '', type: '' })}
        maxWidth="md"
        fullWidth
      >
        <DialogTitle>Просмотр</DialogTitle>
        <DialogContent>
          {previewDialog.type === 'photo' && (
            <Box
              component="img"
              src={previewDialog.url}
              alt="Preview"
              sx={{ width: '100%', height: 'auto' }}
            />
          )}
          {previewDialog.type === 'video' && (
            <Box component="video" src={previewDialog.url} controls sx={{ width: '100%' }} />
          )}
        </DialogContent>
        <DialogActions>
          <Button onClick={() => setPreviewDialog({ open: false, url: '', type: '' })}>
            Закрыть
          </Button>
        </DialogActions>
      </Dialog>
    </Box>
  )
}






