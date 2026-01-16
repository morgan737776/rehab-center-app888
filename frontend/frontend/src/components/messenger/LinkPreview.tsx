import { useState, useEffect, memo } from 'react'
import { Box, Paper, Typography, Link, CircularProgress, Skeleton } from '@mui/material'
import OpenInNewIcon from '@mui/icons-material/OpenInNew'

interface LinkPreviewProps {
  url: string
}

interface LinkMetadata {
  title?: string
  description?: string
  image?: string
  siteName?: string
}

export const LinkPreview = memo(({ url }: LinkPreviewProps) => {
  const [metadata, setMetadata] = useState<LinkMetadata | null>(null)
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState(false)

  useEffect(() => {
    const fetchMetadata = async () => {
      try {
        setLoading(true)
        setError(false)
        
        // Простой парсинг URL для получения базовой информации
        const urlObj = new URL(url)
        const hostname = urlObj.hostname.replace('www.', '')
        
        // Базовые метаданные (в реальном приложении можно использовать API для парсинга Open Graph)
        setMetadata({
          title: hostname,
          description: url,
          siteName: hostname.split('.')[0],
        })
      } catch (err) {
        console.error('Error fetching link metadata:', err)
        setError(true)
      } finally {
        setLoading(false)
      }
    }

    if (url) {
      fetchMetadata()
    }
  }, [url])

  if (error || !metadata) return null

  return (
    <Paper
      sx={{
        mt: 1,
        p: 1.5,
        border: 1,
        borderColor: 'divider',
        borderRadius: 1,
        '&:hover': {
          bgcolor: 'action.hover',
        },
        cursor: 'pointer',
      }}
      onClick={() => window.open(url, '_blank', 'noopener,noreferrer')}
    >
      {loading ? (
        <Box>
          <Skeleton variant="rectangular" height={60} sx={{ mb: 1 }} />
          <Skeleton variant="text" />
          <Skeleton variant="text" width="60%" />
        </Box>
      ) : (
        <Box>
          {metadata.image && (
            <Box
              component="img"
              src={metadata.image}
              alt={metadata.title}
              sx={{
                width: '100%',
                maxHeight: 200,
                objectFit: 'cover',
                borderRadius: 1,
                mb: 1,
              }}
            />
          )}
          <Typography variant="subtitle2" sx={{ fontWeight: 600, mb: 0.5 }}>
            {metadata.title}
          </Typography>
          {metadata.description && (
            <Typography variant="caption" color="text.secondary" sx={{ display: 'block', mb: 0.5 }}>
              {metadata.description}
            </Typography>
          )}
          <Box sx={{ display: 'flex', alignItems: 'center', gap: 0.5, mt: 0.5 }}>
            <Link
              href={url}
              target="_blank"
              rel="noopener noreferrer"
              sx={{
                fontSize: '0.75rem',
                color: 'text.secondary',
                textDecoration: 'none',
                display: 'flex',
                alignItems: 'center',
                gap: 0.5,
                '&:hover': {
                  textDecoration: 'underline',
                },
              }}
              onClick={(e) => e.stopPropagation()}
            >
              {metadata.siteName || new URL(url).hostname}
              <OpenInNewIcon fontSize="small" />
            </Link>
          </Box>
        </Box>
      )}
    </Paper>
  )
})

