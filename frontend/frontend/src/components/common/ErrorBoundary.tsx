import React, { Component, ErrorInfo, ReactNode } from 'react'
import { Box, Typography, Button, Container, Alert, Stack } from '@mui/material'
import { Refresh, Home } from '@mui/icons-material'
import * as Sentry from '@sentry/react'

interface Props {
  children: ReactNode
  fallback?: ReactNode
  onReset?: () => void
  resetKeys?: Array<string | number>
  onError?: (error: Error, errorInfo: ErrorInfo) => void
}

interface State {
  hasError: boolean
  error: Error | null
  errorInfo: ErrorInfo | null
  retryCount: number
}

export class ErrorBoundary extends Component<Props, State> {
  private resetTimeoutId: NodeJS.Timeout | null = null

  public state: State = {
    hasError: false,
    error: null,
    errorInfo: null,
    retryCount: 0
  }

  public static getDerivedStateFromError(error: Error): Partial<State> {
    return { hasError: true, error }
  }

  public componentDidCatch(error: Error, errorInfo: ErrorInfo) {
    // Логирование ошибки
    console.error('ErrorBoundary caught an error:', error, errorInfo)
    
    // Сохраняем errorInfo для отображения
    this.setState({ errorInfo })

    // Вызываем callback если передан
    if (this.props.onError) {
      this.props.onError(error, errorInfo)
    }

    // Получаем Correlation ID для связи с backend логами
    const correlationId = sessionStorage.getItem('correlationId') || 
                         sessionStorage.getItem('lastCorrelationId') ||
                         'unknown'

    // Отправка ошибки в Sentry с полным контекстом (если Sentry инициализирован)
    try {
      Sentry.captureException(error, {
      contexts: {
        react: {
          componentStack: errorInfo.componentStack
        },
        request: {
          correlationId,
          url: window.location.href,
          userAgent: navigator.userAgent,
        }
      },
      tags: {
        errorBoundary: true,
        correlation_id: correlationId,
        retryCount: this.state.retryCount.toString(),
      },
      extra: {
        errorInfo: errorInfo.componentStack,
        retryCount: this.state.retryCount,
        timestamp: new Date().toISOString(),
      },
      level: 'error',
      })
    } catch (sentryError) {
      // Sentry не инициализирован или произошла ошибка - игнорируем
      console.warn('Не удалось отправить ошибку в Sentry:', sentryError)
    }

    // Логируем Correlation ID для отладки
    console.error(`[Correlation ID: ${correlationId}] Error caught by ErrorBoundary:`, {
      error: error.message,
      stack: error.stack,
      componentStack: errorInfo.componentStack,
    })
  }

  public componentDidUpdate(prevProps: Props) {
    // Сброс ошибки при изменении resetKeys
    if (this.state.hasError && this.props.resetKeys) {
      const hasResetKeyChanged = this.props.resetKeys.some(
        (key, index) => key !== prevProps.resetKeys?.[index]
      )
      
      if (hasResetKeyChanged) {
        this.resetErrorBoundary()
      }
    }
  }

  public componentWillUnmount() {
    if (this.resetTimeoutId) {
      clearTimeout(this.resetTimeoutId)
    }
  }

  private resetErrorBoundary = () => {
    if (this.resetTimeoutId) {
      clearTimeout(this.resetTimeoutId)
    }

    this.setState({
      hasError: false,
      error: null,
      errorInfo: null,
      retryCount: this.state.retryCount + 1
    })

    if (this.props.onReset) {
      this.props.onReset()
    }
  }

  private handleRetry = () => {
    this.resetErrorBoundary()
  }

  private handleGoHome = () => {
    window.location.href = '/dashboard'
  }

  private handleReload = () => {
    window.location.reload()
  }

  public render() {
    if (this.state.hasError) {
      // Если передан кастомный fallback, используем его
      if (this.props.fallback) {
        return this.props.fallback
      }

      const { error, errorInfo, retryCount } = this.state
      const isNetworkError = error?.message?.includes('fetch') || 
                            error?.message?.includes('network') ||
                            error?.message?.includes('Failed to fetch')
      const isChunkError = error?.message?.includes('chunk') ||
                          error?.message?.includes('Loading chunk')

      return (
        <Container maxWidth="md" sx={{ mt: 4, mb: 4 }}>
          <Stack spacing={3}>
            <Alert severity="error" sx={{ mb: 2 }}>
              <Typography variant="h5" gutterBottom>
                Произошла ошибка
              </Typography>
              <Typography variant="body2" color="text.secondary">
                {isNetworkError 
                  ? 'Проблема с подключением к серверу. Проверьте интернет-соединение.'
                  : isChunkError
                  ? 'Ошибка загрузки модуля. Попробуйте обновить страницу.'
                  : error?.message || 'Неизвестная ошибка'}
              </Typography>
            </Alert>

            {errorInfo && process.env.NODE_ENV === 'development' && (
              <Box
                sx={{
                  p: 2,
                  bgcolor: 'grey.100',
                  borderRadius: 1,
                  overflow: 'auto',
                  maxHeight: 300
                }}
              >
                <Typography variant="caption" component="pre" sx={{ fontFamily: 'monospace', fontSize: '0.75rem' }}>
                  {errorInfo.componentStack}
                </Typography>
              </Box>
            )}

            <Stack direction="row" spacing={2} justifyContent="center">
              <Button
                variant="contained"
                startIcon={<Refresh />}
                onClick={this.handleRetry}
                disabled={retryCount >= 3}
              >
                Попробовать снова {retryCount > 0 && `(${retryCount}/3)`}
              </Button>
              
              <Button
                variant="outlined"
                startIcon={<Home />}
                onClick={this.handleGoHome}
              >
                На главную
              </Button>
              
              <Button
                variant="outlined"
                onClick={this.handleReload}
              >
                Перезагрузить страницу
              </Button>
            </Stack>

            {retryCount >= 3 && (
              <Alert severity="warning">
                Превышено количество попыток. Рекомендуется перезагрузить страницу.
              </Alert>
            )}
          </Stack>
        </Container>
      )
    }

    return this.props.children
  }
}


