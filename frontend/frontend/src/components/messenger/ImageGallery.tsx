import { useState, useEffect } from 'react'
import {
  Dialog,
  DialogContent,
  IconButton,
  Box,
  Typography,
  Stack,
  Chip,
  CircularProgress,
} from '@mui/material'
import CloseIcon from '@mui/icons-material/Close'
import ArrowBackIcon from '@mui/icons-material/ArrowBack'
import ArrowForwardIcon from '@mui/icons-material/ArrowForward'
import ZoomInIcon from '@mui/icons-material/ZoomIn'
import ZoomOutIcon from '@mui/icons-material/ZoomOut'
import DownloadIcon from '@mui/icons-material/Download'

interface ImageGalleryProps {
  images: Array<{ url: string; fileName?: string; id: string }>
  currentIndex: number
  open: boolean
  onClose: () => void
  onNavigate: (index: number) => void
}

export const ImageGallery = ({
  images,
  currentIndex,
  open,
  onClose,
  onNavigate,
}: ImageGalleryProps) => {
  const [zoom, setZoom] = useState(1)
  const [imageUrl, setImageUrl] = useState<string | null>(null)
  const [loading, setLoading] = useState(true)
  const currentImage = images[currentIndex]

  // Загружаем изображение при изменении currentIndex
  useEffect(() => {
    if (!currentImage) return

    let objectUrl: string | null = null
    let isMounted = true

    const loadImage = async () => {
      try {
        setLoading(true)
        setImageUrl(null)

        // Формируем правильный URL для загрузки
        let fetchUrl = currentImage.url
        
        if (!fetchUrl.startsWith('http://') && !fetchUrl.startsWith('https://')) {
          // Если это относительный путь, используем как есть для прокси Vite
          // Путь должен начинаться с /api/ для правильной маршрутизации
          if (!fetchUrl.startsWith('/api/') && !fetchUrl.startsWith('/')) {
            // Если путь не начинается с /, добавляем /api/
            fetchUrl = `/api${fetchUrl.startsWith('/') ? '' : '/'}${fetchUrl}`
          } else if (fetchUrl.startsWith('/') && !fetchUrl.startsWith('/api/')) {
            // Если путь начинается с /, но не с /api/, добавляем /api
            fetchUrl = `/api${fetchUrl}`
          }
          // Если уже начинается с /api/, оставляем как есть
        }

        // Загружаем изображение через fetch с авторизацией
        const token = localStorage.getItem('accessToken')
        const response = await fetch(fetchUrl, {
          headers: token ? { Authorization: `Bearer ${token}` } : {},
        })
        
        if (!response.ok) {
          throw new Error(`HTTP ${response.status}: ${response.statusText}`)
        }
        
        const blob = await response.blob()

        if (!isMounted) return

        // Создаем blob URL
        objectUrl = URL.createObjectURL(blob)
        setImageUrl(objectUrl)
        setLoading(false)
        setZoom(1) // Сбрасываем зум при смене изображения
      } catch (error) {
        if (!isMounted) return
        console.error('Error loading image:', error)
        setLoading(false)
      }
    }

    loadImage()

    return () => {
      isMounted = false
      if (objectUrl) {
        URL.revokeObjectURL(objectUrl)
      }
    }
  }, [currentImage])

  const handleZoomIn = () => {
    setZoom((prev) => Math.min(prev + 0.25, 3))
  }

  const handleZoomOut = () => {
    setZoom((prev) => Math.max(prev - 0.25, 0.5))
  }

  const handleResetZoom = () => {
    setZoom(1)
  }

  const handleDownload = async () => {
    if (!currentImage || !imageUrl) return
    try {
      // Формируем правильный URL для загрузки
      let fetchUrl = currentImage.url
      
      if (!fetchUrl.startsWith('http://') && !fetchUrl.startsWith('https://')) {
        // Если это относительный путь, формируем полный URL
        const API_BASE_URL = (import.meta.env.VITE_API_URL || '/api').replace(/\/$/, '') // Убираем trailing slash
        
        // Если путь уже начинается с /api/, используем его как есть
        if (fetchUrl.startsWith('/api/')) {
          // URL уже правильный, просто добавляем базовый URL без /api
          const BASE_URL = API_BASE_URL.replace('/api', '') // Убираем /api из базового URL
          fetchUrl = `${BASE_URL}${fetchUrl}`
        } else if (fetchUrl.startsWith('/')) {
          // Если путь начинается с /, но не с /api/, добавляем базовый URL
          fetchUrl = `${API_BASE_URL}${fetchUrl}`
        } else {
          // Если путь не начинается с /, добавляем его
          fetchUrl = `${API_BASE_URL}/${fetchUrl}`
        }
      }

      // Загружаем через fetch с авторизацией
      const token = localStorage.getItem('accessToken')
      const response = await fetch(fetchUrl, {
        headers: token ? { Authorization: `Bearer ${token}` } : {},
      })
      
      if (!response.ok) {
        throw new Error(`HTTP ${response.status}: ${response.statusText}`)
      }
      
      const blob = await response.blob()
      const downloadUrl = window.URL.createObjectURL(blob)
      const a = document.createElement('a')
      a.href = downloadUrl
      a.download = currentImage.fileName || 'image.jpg'
      document.body.appendChild(a)
      a.click()
      window.URL.revokeObjectURL(downloadUrl)
      document.body.removeChild(a)
    } catch (error) {
      console.error('Error downloading image:', error)
    }
  }

  const handlePrevious = () => {
    if (currentIndex > 0) {
      onNavigate(currentIndex - 1)
      setZoom(1)
    }
  }

  const handleNext = () => {
    if (currentIndex < images.length - 1) {
      onNavigate(currentIndex + 1)
      setZoom(1)
    }
  }

  const handleKeyDown = (e: React.KeyboardEvent) => {
    if (e.key === 'ArrowLeft') handlePrevious()
    if (e.key === 'ArrowRight') handleNext()
    if (e.key === 'Escape') onClose()
    if (e.key === '+') handleZoomIn()
    if (e.key === '-') handleZoomOut()
  }

  if (!currentImage) return null

  return (
    <Dialog
      open={open}
      onClose={onClose}
      maxWidth={false}
      fullWidth
      PaperProps={{
        sx: {
          m: 0,
          width: '100vw',
          height: '100vh',
          maxWidth: '100vw',
          maxHeight: '100vh',
          bgcolor: 'rgba(0, 0, 0, 0.9)',
        },
      }}
      onKeyDown={handleKeyDown}
    >
      <DialogContent
        sx={{
          p: 0,
          display: 'flex',
          flexDirection: 'column',
          height: '100%',
          position: 'relative',
        }}
      >
        {/* Заголовок */}
        <Box
          sx={{
            position: 'absolute',
            top: 0,
            left: 0,
            right: 0,
            zIndex: 10,
            p: 2,
            display: 'flex',
            justifyContent: 'space-between',
            alignItems: 'center',
            bgcolor: 'rgba(0, 0, 0, 0.5)',
          }}
        >
          <Typography variant="h6" sx={{ color: 'white' }}>
            {currentImage.fileName || `Изображение ${currentIndex + 1} из ${images.length}`}
          </Typography>
          <Stack direction="row" spacing={1}>
            <Chip
              label={`${currentIndex + 1} / ${images.length}`}
              size="small"
              sx={{ bgcolor: 'rgba(255, 255, 255, 0.2)', color: 'white' }}
            />
            <IconButton onClick={handleDownload} sx={{ color: 'white' }} disabled={!imageUrl}>
              <DownloadIcon />
            </IconButton>
            <IconButton onClick={onClose} sx={{ color: 'white' }}>
              <CloseIcon />
            </IconButton>
          </Stack>
        </Box>

        {/* Изображение */}
        <Box
          sx={{
            flex: 1,
            display: 'flex',
            alignItems: 'center',
            justifyContent: 'center',
            overflow: 'hidden',
            position: 'relative',
          }}
          onClick={handleResetZoom}
        >
          {loading ? (
            <CircularProgress sx={{ color: 'white' }} />
          ) : imageUrl ? (
            <Box
              component="img"
              src={imageUrl}
              alt={currentImage.fileName || 'Image'}
              sx={{
                maxWidth: '100%',
                maxHeight: '100%',
                transform: `scale(${zoom})`,
                transition: 'transform 0.3s',
                cursor: zoom > 1 ? 'zoom-out' : 'zoom-in',
                objectFit: 'contain',
              }}
              onClick={(e) => e.stopPropagation()}
            />
          ) : (
            <Typography variant="h6" sx={{ color: 'white' }}>
              Ошибка загрузки изображения
            </Typography>
          )}

          {/* Навигация */}
          {currentIndex > 0 && (
            <IconButton
              onClick={handlePrevious}
              sx={{
                position: 'absolute',
                left: 16,
                color: 'white',
                bgcolor: 'rgba(0, 0, 0, 0.5)',
                '&:hover': { bgcolor: 'rgba(0, 0, 0, 0.7)' },
              }}
            >
              <ArrowBackIcon />
            </IconButton>
          )}
          {currentIndex < images.length - 1 && (
            <IconButton
              onClick={handleNext}
              sx={{
                position: 'absolute',
                right: 16,
                color: 'white',
                bgcolor: 'rgba(0, 0, 0, 0.5)',
                '&:hover': { bgcolor: 'rgba(0, 0, 0, 0.7)' },
              }}
            >
              <ArrowForwardIcon />
            </IconButton>
          )}
        </Box>

        {/* Панель управления */}
        <Box
          sx={{
            position: 'absolute',
            bottom: 0,
            left: 0,
            right: 0,
            p: 2,
            display: 'flex',
            justifyContent: 'center',
            gap: 1,
            bgcolor: 'rgba(0, 0, 0, 0.5)',
          }}
        >
          <IconButton onClick={handleZoomOut} sx={{ color: 'white' }} disabled={zoom <= 0.5}>
            <ZoomOutIcon />
          </IconButton>
          <Chip
            label={`${Math.round(zoom * 100)}%`}
            size="small"
            sx={{ bgcolor: 'rgba(255, 255, 255, 0.2)', color: 'white' }}
          />
          <IconButton onClick={handleZoomIn} sx={{ color: 'white' }} disabled={zoom >= 3}>
            <ZoomInIcon />
          </IconButton>
        </Box>
      </DialogContent>
    </Dialog>
  )
}

