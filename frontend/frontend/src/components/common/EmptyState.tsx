import { Box, Typography, Button, alpha, useTheme } from '@mui/material'
import { ReactNode } from 'react'
import {
  EmptyPatientsIllustration,
  EmptyStaffIllustration,
  EmptyResourcesIllustration,
  EmptyServicesIllustration,
  EmptyReportsIllustration,
} from './EmptyStateIllustrations'

interface EmptyStateProps {
  icon?: ReactNode
  title: string
  description?: string
  action?: ReactNode
  image?: string
  size?: 'small' | 'medium' | 'large'
  illustrationType?: 'patients' | 'staff' | 'resources' | 'services' | 'reports'
}

export const EmptyState = ({
  icon,
  title,
  description,
  action,
  image,
  size = 'medium',
  illustrationType,
}: EmptyStateProps) => {
  const theme = useTheme()
  const isDark = theme.palette.mode === 'dark'

  const iconSize = {
    small: 64,
    medium: 96,
    large: 128,
  }[size]

  const titleVariant = {
    small: 'h6',
    medium: 'h5',
    large: 'h4',
  }[size] as 'h4' | 'h5' | 'h6'

  const getIllustration = () => {
    if (illustrationType) {
      const props = { sx: { fontSize: iconSize, color: theme.palette.primary.main, opacity: 0.6 } }
      switch (illustrationType) {
        case 'patients':
          return <EmptyPatientsIllustration {...props} />
        case 'staff':
          return <EmptyStaffIllustration {...props} />
        case 'resources':
          return <EmptyResourcesIllustration {...props} />
        case 'services':
          return <EmptyServicesIllustration {...props} />
        case 'reports':
          return <EmptyReportsIllustration {...props} />
      }
    }
    return null
  }

  return (
    <Box
      sx={{
        display: 'flex',
        flexDirection: 'column',
        alignItems: 'center',
        justifyContent: 'center',
        py: { xs: 4, sm: 6, md: 8 },
        px: 2,
        textAlign: 'center',
        minHeight: { xs: 300, sm: 400 },
      }}
    >
      {image ? (
        <Box
          component="img"
          src={image}
          alt={title}
          sx={{
            width: iconSize,
            height: iconSize,
            mb: 3,
            opacity: 0.8,
            animation: 'float 3s ease-in-out infinite',
            '@keyframes float': {
              '0%, 100%': {
                transform: 'translateY(0)',
              },
              '50%': {
                transform: 'translateY(-10px)',
              },
            },
          }}
        />
      ) : illustrationType ? (
        <Box
          sx={{
            width: iconSize,
            height: iconSize,
            mb: 3,
            display: 'flex',
            alignItems: 'center',
            justifyContent: 'center',
            animation: 'fadeInScale 0.5s ease-out',
            '@keyframes fadeInScale': {
              from: {
                opacity: 0,
                transform: 'scale(0.8)',
              },
              to: {
                opacity: 1,
                transform: 'scale(1)',
              },
            },
          }}
        >
          {getIllustration()}
        </Box>
      ) : icon ? (
        <Box
          sx={{
            width: iconSize,
            height: iconSize,
            borderRadius: '50%',
            background: `linear-gradient(135deg, ${alpha(theme.palette.primary.main, 0.1)} 0%, ${alpha(theme.palette.secondary.main, 0.05)} 100%)`,
            display: 'flex',
            alignItems: 'center',
            justifyContent: 'center',
            mb: 3,
            color: theme.palette.primary.main,
            animation: 'fadeInScale 0.5s ease-out',
            '@keyframes fadeInScale': {
              from: {
                opacity: 0,
                transform: 'scale(0.8)',
              },
              to: {
                opacity: 1,
                transform: 'scale(1)',
              },
            },
            '& svg': {
              fontSize: iconSize * 0.5,
            },
          }}
        >
          {icon}
        </Box>
      ) : null}

      <Typography
        variant={titleVariant}
        sx={{
          fontWeight: 700,
          mb: 1,
          color: isDark ? '#ffffff' : '#212121',
          animation: 'fadeInUp 0.5s ease-out 0.1s both',
          '@keyframes fadeInUp': {
            from: {
              opacity: 0,
              transform: 'translateY(20px)',
            },
            to: {
              opacity: 1,
              transform: 'translateY(0)',
            },
          },
        }}
      >
        {title}
      </Typography>

      {description && (
        <Typography
          variant="body1"
          sx={{
            color: 'text.secondary',
            mb: action ? 3 : 0,
            maxWidth: 500,
            mx: 'auto',
            animation: 'fadeInUp 0.5s ease-out 0.2s both',
          }}
        >
          {description}
        </Typography>
      )}

      {action && (
        <Box
          sx={{
            animation: 'fadeInUp 0.5s ease-out 0.3s both',
          }}
        >
          {action}
        </Box>
      )}
    </Box>
  )
}

