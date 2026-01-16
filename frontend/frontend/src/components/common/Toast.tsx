import { Snackbar, Alert, alpha, useTheme, Slide, IconButton } from '@mui/material'
import { useState, useCallback } from 'react'
import CloseIcon from '@mui/icons-material/Close'
import CheckCircleIcon from '@mui/icons-material/CheckCircle'
import ErrorIcon from '@mui/icons-material/Error'
import WarningIcon from '@mui/icons-material/Warning'
import InfoIcon from '@mui/icons-material/Info'

interface ToastState {
  open: boolean
  message: string
  severity: 'success' | 'error' | 'warning' | 'info'
}

let toastState: ToastState = {
  open: false,
  message: '',
  severity: 'info',
}

let toastCallback: ((state: ToastState) => void) | null = null

const showToast = (message: string, severity: ToastState['severity'] = 'info') => {
  toastState = { open: true, message, severity }
  if (toastCallback) {
    toastCallback(toastState)
  }
}

export const toast = {
  success: (message: string) => showToast(message, 'success'),
  error: (message: string) => showToast(message, 'error'),
  warning: (message: string) => showToast(message, 'warning'),
  info: (message: string) => showToast(message, 'info'),
}

const getSeverityIcon = (severity: ToastState['severity']) => {
  switch (severity) {
    case 'success':
      return <CheckCircleIcon />
    case 'error':
      return <ErrorIcon />
    case 'warning':
      return <WarningIcon />
    case 'info':
      return <InfoIcon />
    default:
      return <InfoIcon />
  }
}

export const Toast = () => {
  const [state, setState] = useState<ToastState>(toastState)
  const theme = useTheme()

  toastCallback = useCallback((newState: ToastState) => {
    setState(newState)
  }, [])

  const handleClose = () => {
    setState({ ...state, open: false })
  }

  const getSeverityColor = (severity: ToastState['severity']) => {
    switch (severity) {
      case 'success':
        return theme.palette.success.main
      case 'error':
        return theme.palette.error.main
      case 'warning':
        return theme.palette.warning.main
      case 'info':
        return theme.palette.info.main
      default:
        return theme.palette.info.main
    }
  }

  const severityColor = getSeverityColor(state.severity)

  return (
    <Snackbar
      open={state.open}
      autoHideDuration={5000}
      onClose={handleClose}
      anchorOrigin={{ vertical: 'top', horizontal: 'right' }}
      TransitionComponent={Slide}
      TransitionProps={{ direction: 'left' }}
      sx={{
        mt: 2,
        mr: 2,
        zIndex: 1400,
      }}
    >
      <Alert
        onClose={handleClose}
        severity={state.severity}
        icon={getSeverityIcon(state.severity)}
        action={
          <IconButton
            aria-label="close"
            color="inherit"
            size="small"
            onClick={handleClose}
            sx={{
              '&:hover': {
                backgroundColor: alpha(severityColor, 0.1),
              },
            }}
          >
            <CloseIcon fontSize="small" />
          </IconButton>
        }
        sx={{
          width: '100%',
          minWidth: 320,
          maxWidth: 500,
          borderRadius: 3,
          boxShadow: `0 8px 24px ${alpha(severityColor, 0.3)}`,
          fontWeight: 500,
          fontSize: '0.875rem',
          borderLeft: `4px solid ${severityColor}`,
          backgroundColor: alpha(severityColor, 0.95),
          color: '#ffffff',
          backdropFilter: 'blur(10px)',
          animation: 'slideIn 0.3s ease-out',
          '@keyframes slideIn': {
            from: {
              transform: 'translateX(100%)',
              opacity: 0,
            },
            to: {
              transform: 'translateX(0)',
              opacity: 1,
            },
          },
          '& .MuiAlert-icon': {
            fontSize: '1.5rem',
            color: '#ffffff',
          },
          '& .MuiAlert-message': {
            color: '#ffffff',
            fontWeight: 500,
          },
          '& .MuiAlert-action': {
            paddingTop: 0,
            alignItems: 'center',
          },
        }}
        variant="filled"
      >
        {state.message}
      </Alert>
    </Snackbar>
  )
}


