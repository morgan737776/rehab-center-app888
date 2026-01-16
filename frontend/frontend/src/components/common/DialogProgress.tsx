import { Box, LinearProgress, Typography, alpha, useTheme } from '@mui/material'
import CheckCircleIcon from '@mui/icons-material/CheckCircle'

interface DialogProgressProps {
  steps: string[]
  currentStep: number
}

export const DialogProgress = ({ steps, currentStep }: DialogProgressProps) => {
  const theme = useTheme()
  const progress = ((currentStep + 1) / steps.length) * 100

  return (
    <Box sx={{ mb: 3 }}>
      <Box sx={{ display: 'flex', justifyContent: 'space-between', mb: 1 }}>
        {steps.map((step, index) => (
          <Box
            key={index}
            sx={{
              flex: 1,
              display: 'flex',
              flexDirection: 'column',
              alignItems: 'center',
              position: 'relative',
              '&::after': {
                content: '""',
                position: 'absolute',
                top: 12,
                left: '50%',
                width: index < steps.length - 1 ? '100%' : 0,
                height: 2,
                background:
                  index < currentStep
                    ? theme.palette.primary.main
                    : alpha(theme.palette.divider, 0.3),
                zIndex: 0,
              },
            }}
          >
            <Box
              sx={{
                width: 24,
                height: 24,
                borderRadius: '50%',
                display: 'flex',
                alignItems: 'center',
                justifyContent: 'center',
                background:
                  index <= currentStep
                    ? theme.palette.primary.main
                    : alpha(theme.palette.divider, 0.3),
                color: index <= currentStep ? '#ffffff' : 'text.secondary',
                zIndex: 1,
                position: 'relative',
                fontWeight: 600,
                fontSize: '0.75rem',
                transition: 'all 0.3s ease',
              }}
            >
              {index < currentStep ? (
                <CheckCircleIcon sx={{ fontSize: 16 }} />
              ) : (
                index + 1
              )}
            </Box>
            <Typography
              variant="caption"
              sx={{
                mt: 0.5,
                fontSize: '0.7rem',
                textAlign: 'center',
                color: index <= currentStep ? 'text.primary' : 'text.secondary',
                fontWeight: index === currentStep ? 600 : 400,
                maxWidth: 80,
                overflow: 'hidden',
                textOverflow: 'ellipsis',
              }}
            >
              {step}
            </Typography>
          </Box>
        ))}
      </Box>
      <LinearProgress
        variant="determinate"
        value={progress}
        sx={{
          height: 4,
          borderRadius: 2,
          background: alpha(theme.palette.divider, 0.1),
          '& .MuiLinearProgress-bar': {
            borderRadius: 2,
            background: `linear-gradient(90deg, ${theme.palette.primary.main}, ${theme.palette.secondary.main})`,
          },
        }}
      />
    </Box>
  )
}

