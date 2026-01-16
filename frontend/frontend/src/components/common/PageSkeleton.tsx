import { Box, Skeleton, Stack } from '@mui/material'

interface PageSkeletonProps {
  variant?: 'default' | 'table' | 'dashboard' | 'form'
  showHeader?: boolean
  showFilters?: boolean
}

/**
 * Skeleton компонент для загрузки страниц
 * Показывает структуру страницы во время lazy loading
 */
export const PageSkeleton = ({ 
  variant = 'default', 
  showHeader = true,
  showFilters = false 
}: PageSkeletonProps) => {
  if (variant === 'dashboard') {
    return (
      <Box sx={{ p: 3 }}>
        {showHeader && (
          <Stack spacing={2} sx={{ mb: 4 }}>
            <Skeleton variant="text" width="40%" height={40} />
            <Skeleton variant="rectangular" width="100%" height={200} sx={{ borderRadius: 2 }} />
          </Stack>
        )}
        <Stack spacing={2}>
          <Skeleton variant="rectangular" width="100%" height={150} sx={{ borderRadius: 2 }} />
          <Skeleton variant="rectangular" width="100%" height={150} sx={{ borderRadius: 2 }} />
          <Skeleton variant="rectangular" width="100%" height={150} sx={{ borderRadius: 2 }} />
        </Stack>
      </Box>
    )
  }

  if (variant === 'table') {
    return (
      <Box sx={{ p: 3 }}>
        {showHeader && (
          <Stack direction="row" spacing={2} sx={{ mb: 3, justifyContent: 'space-between' }}>
            <Skeleton variant="text" width="30%" height={40} />
            <Skeleton variant="rectangular" width={120} height={40} sx={{ borderRadius: 1 }} />
          </Stack>
        )}
        {showFilters && (
          <Stack direction="row" spacing={2} sx={{ mb: 3 }}>
            <Skeleton variant="rectangular" width={200} height={40} sx={{ borderRadius: 1 }} />
            <Skeleton variant="rectangular" width={200} height={40} sx={{ borderRadius: 1 }} />
            <Skeleton variant="rectangular" width={150} height={40} sx={{ borderRadius: 1 }} />
          </Stack>
        )}
        <Stack spacing={1}>
          {[...Array(8)].map((_, i) => (
            <Skeleton key={i} variant="rectangular" width="100%" height={60} sx={{ borderRadius: 1 }} />
          ))}
        </Stack>
      </Box>
    )
  }

  if (variant === 'form') {
    return (
      <Box sx={{ p: 3, maxWidth: 800, mx: 'auto' }}>
        {showHeader && (
          <Skeleton variant="text" width="50%" height={40} sx={{ mb: 4 }} />
        )}
        <Stack spacing={3}>
          <Skeleton variant="rectangular" width="100%" height={56} sx={{ borderRadius: 1 }} />
          <Skeleton variant="rectangular" width="100%" height={56} sx={{ borderRadius: 1 }} />
          <Skeleton variant="rectangular" width="100%" height={120} sx={{ borderRadius: 1 }} />
          <Skeleton variant="rectangular" width="100%" height={56} sx={{ borderRadius: 1 }} />
          <Stack direction="row" spacing={2} sx={{ mt: 2 }}>
            <Skeleton variant="rectangular" width={120} height={40} sx={{ borderRadius: 1 }} />
            <Skeleton variant="rectangular" width={120} height={40} sx={{ borderRadius: 1 }} />
          </Stack>
        </Stack>
      </Box>
    )
  }

  // Default variant
  return (
    <Box sx={{ p: 3 }}>
      {showHeader && (
        <Stack direction="row" spacing={2} sx={{ mb: 3, justifyContent: 'space-between', alignItems: 'center' }}>
          <Skeleton variant="text" width="30%" height={40} />
          <Stack direction="row" spacing={1}>
            <Skeleton variant="rectangular" width={100} height={40} sx={{ borderRadius: 1 }} />
            <Skeleton variant="rectangular" width={100} height={40} sx={{ borderRadius: 1 }} />
          </Stack>
        </Stack>
      )}
      <Stack spacing={2}>
        <Skeleton variant="rectangular" width="100%" height={200} sx={{ borderRadius: 2 }} />
        <Skeleton variant="rectangular" width="100%" height={200} sx={{ borderRadius: 2 }} />
        <Skeleton variant="rectangular" width="100%" height={200} sx={{ borderRadius: 2 }} />
      </Stack>
    </Box>
  )
}

