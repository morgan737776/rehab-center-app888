import { useState, useEffect, useRef } from 'react'
import { Box, CircularProgress, Alert } from '@mui/material'
import { api } from '@/services/api'

// Intersection Observer для lazy loading
const createIntersectionObserver = (
  callback: (isIntersecting: boolean) => void,
  rootMargin: string = '50px'
): IntersectionObserver | null => {
  if (typeof window === 'undefined' || !('IntersectionObserver' in window)) {
    return null
  }

  return new IntersectionObserver(
    (entries) => {
      entries.forEach((entry) => {
        callback(entry.isIntersecting)
      })
    },
    { rootMargin }
  )
}

interface AuthorizedImageProps {
  src: string
  alt?: string
  style?: React.CSSProperties
  className?: string
  onError?: (error: Event) => void
  onClick?: () => void
  maxWidth?: string | number
  maxHeight?: string | number
}

export const AuthorizedImage = ({
  src,
  alt = 'Image',
  style,
  className,
  onError,
  onClick,
  maxWidth = '100%',
  maxHeight = 300,
}: AuthorizedImageProps) => {
  const [imageUrl, setImageUrl] = useState<string | null>(null)
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState<string | null>(null)
  const [isInView, setIsInView] = useState(false)
  const imgRef = useRef<HTMLImageElement>(null)
  const containerRef = useRef<HTMLDivElement>(null)
  const objectUrlRef = useRef<string | null>(null)

  // Lazy loading: начинаем загрузку только когда элемент в viewport
  useEffect(() => {
    if (!containerRef.current) return

    const observer = createIntersectionObserver((isIntersecting) => {
      if (isIntersecting) {
        setIsInView(true)
      }
    }, '50px') // Начинаем загрузку за 50px до появления

    if (observer && containerRef.current) {
      observer.observe(containerRef.current)
    }

    return () => {
      if (observer && containerRef.current) {
        observer.unobserve(containerRef.current)
      }
    }
  }, [])

  useEffect(() => {
    // Не загружаем изображение, пока оно не в viewport
    if (!isInView) {
      return
    }

    // Проверяем, что src существует и не пустой
    if (!src || src.trim() === '') {
      console.warn('[AuthorizedImage] Пустой src:', src)
      setLoading(false)
      setError('URL изображения не указан')
      return
    }

    let isMounted = true

    // Очищаем предыдущий blob URL перед загрузкой нового
    if (objectUrlRef.current) {
      URL.revokeObjectURL(objectUrlRef.current)
      objectUrlRef.current = null
    }

    const loadImage = async () => {
      try {
        setLoading(true)
        setError(null)
        setImageUrl(null) // Сбрасываем предыдущее изображение

        console.log('[AuthorizedImage] Начало загрузки изображения, src:', src)

        // Если src уже является data URL или blob URL, используем его напрямую
        if (src.startsWith('data:') || src.startsWith('blob:')) {
          console.log('[AuthorizedImage] Используем data/blob URL напрямую')
          setImageUrl(src)
          setLoading(false)
          return
        }

        // Формируем правильный URL для загрузки
        let fetchUrl = src
        console.log('[AuthorizedImage] Исходный URL:', fetchUrl)
        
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
          
          console.log('[AuthorizedImage] Итоговый URL:', fetchUrl)
        }

        // Загружаем изображение через fetch с авторизацией
        const token = localStorage.getItem('accessToken')
        if (!token) {
          console.error('[AuthorizedImage] Токен авторизации отсутствует!')
          throw new Error('Токен авторизации отсутствует')
        }
        
        console.log('[AuthorizedImage] Загрузка изображения:', { url: fetchUrl, hasToken: !!token, tokenLength: token?.length })
        
        const response = await fetch(fetchUrl, {
          method: 'GET',
          headers: {
            'Authorization': `Bearer ${token}`,
            'Accept': 'image/*,*/*',
          },
          credentials: 'include',
        })
        
        console.log('[AuthorizedImage] Ответ сервера:', { status: response.status, statusText: response.statusText, ok: response.ok })
        
        if (!response.ok) {
          const errorText = await response.text().catch(() => '')
          console.error('[AuthorizedImage] Ошибка загрузки:', { status: response.status, statusText: response.statusText, errorText })
          throw new Error(`HTTP ${response.status}: ${response.statusText}`)
        }
        
        const blob = await response.blob()
        console.log('[AuthorizedImage] Blob получен:', { size: blob.size, type: blob.type })
        
        if (!isMounted) {
          // Если компонент размонтирован, очищаем blob
          URL.revokeObjectURL(URL.createObjectURL(blob))
          return
        }
        
        const objectUrl = URL.createObjectURL(blob)
        objectUrlRef.current = objectUrl
        setImageUrl(objectUrl)
        setLoading(false)
        console.log('[AuthorizedImage] Изображение успешно загружено, blob URL:', objectUrl)
      } catch (err: any) {
        if (!isMounted) return
        console.error('[AuthorizedImage] Error loading image:', err)
        setError(err.message || 'Ошибка загрузки изображения')
        setLoading(false)
        if (onError) {
          onError(err as Event)
        }
      }
    }

    loadImage()

    // Очистка при размонтировании или изменении src
    return () => {
      isMounted = false
      if (objectUrlRef.current) {
        console.log('[AuthorizedImage] Очистка blob URL:', objectUrlRef.current)
        URL.revokeObjectURL(objectUrlRef.current)
        objectUrlRef.current = null
        }
      }
    }, [src, isInView])

  // Показываем placeholder, если изображение еще не в viewport
  if (!isInView) {
    return (
      <Box
        ref={containerRef}
        sx={{
          display: 'flex',
          alignItems: 'center',
          justifyContent: 'center',
          minHeight: typeof maxHeight === 'number' ? maxHeight : 200,
          bgcolor: 'grey.100',
          ...style,
        }}
      >
        <CircularProgress size={24} />
      </Box>
    )
  }

  if (loading) {
    return (
      <Box
        ref={containerRef}
        sx={{
          display: 'flex',
          alignItems: 'center',
          justifyContent: 'center',
          minHeight: typeof maxHeight === 'number' ? maxHeight : 200,
          ...style,
        }}
      >
        <CircularProgress size={24} />
      </Box>
    )
  }

  if (error) {
    return (
      <Alert severity="error" sx={{ ...style }}>
        {error}
      </Alert>
    )
  }

  if (!imageUrl) {
    return null
  }

  return (
    <Box
      ref={containerRef}
      component="img"
      src={imageUrl || ''}
      alt={alt}
      className={className}
      onClick={onClick}
      onLoad={() => {
        console.log('[AuthorizedImage] Изображение успешно загружено в DOM')
      }}
      onError={(e) => {
        console.error('[AuthorizedImage] Ошибка отображения изображения:', e, {
          imageUrl,
          src,
          alt,
        })
        if (onError) {
          onError(e)
        }
      }}
      sx={{
        maxWidth,
        maxHeight,
        width: 'auto',
        height: 'auto',
        borderRadius: 1,
        cursor: onClick ? 'pointer' : 'default',
        display: imageUrl ? 'block' : 'none',
        objectFit: 'contain',
        ...style,
      }}
    />
  )
}

