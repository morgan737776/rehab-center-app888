import { CircularProgress, Box, Typography, alpha, useTheme } from '@mui/material'

interface LoadingSpinnerProps {
  fullScreen?: boolean
  size?: number
  message?: string
}

export const LoadingSpinner = ({ fullScreen = false, size = 40, message }: LoadingSpinnerProps) => {
  const theme = useTheme()
  
  const spinner = (
    <Box sx={{ display: 'flex', flexDirection: 'column', alignItems: 'center', gap: 2 }}>
      <CircularProgress
        size={size}
        sx={{
          color: theme.palette.primary.main,
          animation: 'spin 1s linear infinite',
          '@keyframes spin': {
            '0%': { transform: 'rotate(0deg)' },
            '100%': { transform: 'rotate(360deg)' },
          },
        }}
      />
      {message && (
        <Typography variant="body2" color="text.secondary" sx={{ fontWeight: 500 }}>
          {message}
        </Typography>
      )}
    </Box>
  )

  if (fullScreen) {
    return (
      <Box
        sx={{
          display: 'flex',
          justifyContent: 'center',
          alignItems: 'center',
          minHeight: '100vh',
          background: `linear-gradient(135deg, ${alpha(theme.palette.primary.main, 0.02)} 0%, ${alpha(theme.palette.secondary.main, 0.01)} 100%)`,
        }}
      >
        {spinner}
      </Box>
    )
  }

  return (
    <Box
      sx={{
        display: 'flex',
        justifyContent: 'center',
        alignItems: 'center',
        p: 4,
      }}
    >
      {spinner}
    </Box>
  )
}


