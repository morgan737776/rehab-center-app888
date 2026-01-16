import { useState, useCallback } from 'react'
import {
  Box,
  Button,
  Typography,
  Paper,
  List,
  ListItem,
  ListItemText,
  ListItemIcon,
  IconButton,
  LinearProgress,
  Alert,
} from '@mui/material'
import CloudUploadIcon from '@mui/icons-material/CloudUpload'
import InsertDriveFileIcon from '@mui/icons-material/InsertDriveFile'
import DeleteIcon from '@mui/icons-material/Delete'
import ImageIcon from '@mui/icons-material/Image'
import VideoFileIcon from '@mui/icons-material/VideoFile'
import PictureAsPdfIcon from '@mui/icons-material/PictureAsPdf'

interface FileUploaderProps {
  onFilesSelected?: (files: File[]) => void
  onUpload?: (files: File[]) => Promise<void>
  accept?: string
  multiple?: boolean
  maxSize?: number // в MB
  showPreview?: boolean
}

export const FileUploader = ({
  onFilesSelected,
  onUpload,
  accept = '*/*',
  multiple = true,
  maxSize = 100,
  showPreview = true,
}: FileUploaderProps) => {
  const [files, setFiles] = useState<File[]>([])
  const [dragActive, setDragActive] = useState(false)
  const [uploading, setUploading] = useState(false)
  const [uploadProgress, setUploadProgress] = useState(0)
  const [error, setError] = useState<string | null>(null)

  const validateFile = (file: File): boolean => {
    if (file.size > maxSize * 1024 * 1024) {
      setError(`Файл ${file.name} превышает максимальный размер ${maxSize}MB`)
      return false
    }
    return true
  }

  const handleFiles = useCallback(
    (selectedFiles: FileList | null) => {
      if (!selectedFiles) return

      const fileArray = Array.from(selectedFiles)
      const validFiles = fileArray.filter(validateFile)

      if (validFiles.length > 0) {
        setFiles((prev) => (multiple ? [...prev, ...validFiles] : validFiles))
        setError(null)
        onFilesSelected?.(validFiles)
      }
    },
    [multiple, maxSize, onFilesSelected]
  )

  const handleDrag = useCallback((e: React.DragEvent) => {
    e.preventDefault()
    e.stopPropagation()
    if (e.type === 'dragenter' || e.type === 'dragover') {
      setDragActive(true)
    } else if (e.type === 'dragleave') {
      setDragActive(false)
    }
  }, [])

  const handleDrop = useCallback(
    (e: React.DragEvent) => {
      e.preventDefault()
      e.stopPropagation()
      setDragActive(false)

      if (e.dataTransfer.files && e.dataTransfer.files.length > 0) {
        handleFiles(e.dataTransfer.files)
      }
    },
    [handleFiles]
  )

  const handleFileInput = useCallback(
    (e: React.ChangeEvent<HTMLInputElement>) => {
      handleFiles(e.target.files)
    },
    [handleFiles]
  )

  const removeFile = (index: number) => {
    setFiles((prev) => prev.filter((_, i) => i !== index))
  }

  const handleUpload = async () => {
    if (files.length === 0) return

    setUploading(true)
    setUploadProgress(0)
    setError(null)

    try {
      await onUpload?.(files)
      setUploadProgress(100)
      setFiles([])
    } catch (err: any) {
      setError(err.message || 'Ошибка загрузки файлов')
    } finally {
      setUploading(false)
    }
  }

  const getFileIcon = (file: File) => {
    const type = file.type.toLowerCase()
    if (type.startsWith('image/')) return <ImageIcon />
    if (type.startsWith('video/')) return <VideoFileIcon />
    if (type === 'application/pdf') return <PictureAsPdfIcon />
    return <InsertDriveFileIcon />
  }

  const formatFileSize = (bytes: number) => {
    if (bytes === 0) return '0 Bytes'
    const k = 1024
    const sizes = ['Bytes', 'KB', 'MB', 'GB']
    const i = Math.floor(Math.log(bytes) / Math.log(k))
    return Math.round(bytes / Math.pow(k, i) * 100) / 100 + ' ' + sizes[i]
  }

  return (
    <Box>
      <Paper
        sx={{
          p: 3,
          border: `2px dashed ${dragActive ? 'primary.main' : 'grey.300'}`,
          borderRadius: 2,
          backgroundColor: dragActive ? 'action.hover' : 'background.paper',
          transition: 'all 0.2s',
        }}
        onDragEnter={handleDrag}
        onDragLeave={handleDrag}
        onDragOver={handleDrag}
        onDrop={handleDrop}
      >
        <Box sx={{ textAlign: 'center', mb: 2 }}>
          <CloudUploadIcon sx={{ fontSize: 48, color: 'text.secondary', mb: 1 }} />
          <Typography variant="h6" gutterBottom>
            Перетащите файлы сюда или нажмите для выбора
          </Typography>
          <Typography variant="body2" color="text.secondary" sx={{ mb: 2 }}>
            Максимальный размер файла: {maxSize}MB
          </Typography>
          <Button variant="contained" component="label">
            Выбрать файлы
            <input
              type="file"
              hidden
              multiple={multiple}
              accept={accept}
              onChange={handleFileInput}
            />
          </Button>
        </Box>

        {error && (
          <Alert severity="error" sx={{ mb: 2 }} onClose={() => setError(null)}>
            {error}
          </Alert>
        )}

        {files.length > 0 && (
          <Box>
            <List>
              {files.map((file, index) => (
                <ListItem
                  key={index}
                  secondaryAction={
                    <IconButton edge="end" onClick={() => removeFile(index)}>
                      <DeleteIcon />
                    </IconButton>
                  }
                >
                  <ListItemIcon>{getFileIcon(file)}</ListItemIcon>
                  <ListItemText
                    primary={file.name}
                    secondary={formatFileSize(file.size)}
                  />
                </ListItem>
              ))}
            </List>

            {showPreview &&
              files
                .filter((f) => f.type.startsWith('image/'))
                .map((file, index) => (
                  <Box key={index} sx={{ mt: 2 }}>
                    <img
                      src={URL.createObjectURL(file)}
                      alt={file.name}
                      style={{ maxWidth: '100%', maxHeight: 200, borderRadius: 4 }}
                    />
                  </Box>
                ))}

            {onUpload && (
              <Box sx={{ mt: 2 }}>
                <Button
                  variant="contained"
                  fullWidth
                  onClick={handleUpload}
                  disabled={uploading}
                >
                  {uploading ? 'Загрузка...' : 'Загрузить файлы'}
                </Button>
                {uploading && (
                  <LinearProgress
                    variant="determinate"
                    value={uploadProgress}
                    sx={{ mt: 1 }}
                  />
                )}
              </Box>
            )}
          </Box>
        )}
      </Paper>
    </Box>
  )
}





