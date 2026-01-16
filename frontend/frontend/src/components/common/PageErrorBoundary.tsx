import { ErrorBoundary } from './ErrorBoundary'
import { Box, Typography, Button } from '@mui/material'
import { Refresh } from '@mui/icons-material'

interface PageErrorBoundaryProps {
  children: React.ReactNode
  pageName?: string
  onReset?: () => void
}

/**
 * Специализированный ErrorBoundary для страниц
 * Предоставляет более контекстную информацию об ошибке
 */
export function PageErrorBoundary({ children, pageName, onReset }: PageErrorBoundaryProps) {
  return (
    <ErrorBoundary
      onReset={onReset}
      fallback={
        <Box
          sx={{
            display: 'flex',
            flexDirection: 'column',
            alignItems: 'center',
            justifyContent: 'center',
            minHeight: '60vh',
            p: 4,
            textAlign: 'center'
          }}
        >
          <Typography variant="h5" color="error" gutterBottom>
            Ошибка загрузки {pageName || 'страницы'}
          </Typography>
          <Typography variant="body2" color="text.secondary" sx={{ mb: 3 }}>
            Произошла ошибка при загрузке данных. Попробуйте обновить страницу.
          </Typography>
          <Button
            variant="contained"
            startIcon={<Refresh />}
            onClick={() => window.location.reload()}
          >
            Обновить страницу
          </Button>
        </Box>
      }
    >
      {children}
    </ErrorBoundary>
  )
}

