import { Card, CardContent, Box, alpha, useTheme, Typography, Skeleton, Tooltip } from '@mui/material'
import { ReactNode } from 'react'
import TrendingUpIcon from '@mui/icons-material/TrendingUp'
import TrendingDownIcon from '@mui/icons-material/TrendingDown'
import ErrorOutlineIcon from '@mui/icons-material/ErrorOutline'

interface StatCardProps {
  label: string
  value: string | number
  icon?: ReactNode
  color?: 'primary' | 'success' | 'warning' | 'error' | 'info'
  trend?: {
    value: number
    isPositive: boolean
  }
  onClick?: () => void
  isLoading?: boolean
  error?: string | null
  subtitle?: string
}

export const StatCard = ({ 
  label, 
  value, 
  icon, 
  color = 'primary', 
  trend, 
  onClick,
  isLoading = false,
  error = null,
  subtitle,
}: StatCardProps) => {
  const theme = useTheme()
  const colorValue = theme.palette[color]?.main || theme.palette.primary.main
  const isDark = theme.palette.mode === 'dark'
  const textColor = isDark ? '#ffffff' : '#212121'

  // Форматируем значение для отображения
  const formatValue = (val: string | number): string => {
    if (typeof val === 'number') {
      // Для больших чисел используем сокращения
      if (val >= 1000000) {
        return `${(val / 1000000).toFixed(1)}M`
      }
      if (val >= 1000) {
        return `${(val / 1000).toFixed(1)}K`
      }
      return val.toString()
    }
    return val
  }

  return (
    <Card
      sx={{
        height: '100%',
        cursor: onClick ? 'pointer' : 'default',
        transition: 'all 0.3s cubic-bezier(0.4, 0, 0.2, 1)',
        position: 'relative',
        overflow: 'hidden',
        background: error
          ? `linear-gradient(135deg, ${alpha(theme.palette.error.main, 0.08)} 0%, ${alpha(theme.palette.error.main, 0.02)} 100%)`
          : `linear-gradient(135deg, ${alpha(colorValue, 0.08)} 0%, ${alpha(colorValue, 0.02)} 100%)`,
        border: `1px solid ${error ? alpha(theme.palette.error.main, 0.3) : alpha(colorValue, 0.15)}`,
        borderRadius: 1.5,
        boxShadow: `0 2px 8px ${alpha(colorValue, 0.08)}`,
        animation: 'fadeIn 0.5s ease-out',
        '@keyframes fadeIn': {
          from: {
            opacity: 0,
            transform: 'translateY(10px)',
          },
          to: {
            opacity: 1,
            transform: 'translateY(0)',
          },
        },
        '&:hover': onClick && !isLoading && !error
          ? {
              boxShadow: `0 8px 24px ${alpha(colorValue, 0.25)}`,
              transform: 'translateY(-4px) scale(1.02)',
              borderColor: alpha(colorValue, 0.4),
              background: `linear-gradient(135deg, ${alpha(colorValue, 0.15)} 0%, ${alpha(colorValue, 0.06)} 100%)`,
              '&::after': {
                transform: 'scale(1.2)',
                opacity: 0.3,
              },
              '& .stat-icon': {
                transform: 'scale(1.1) rotate(5deg)',
              },
              '& .stat-value': {
                transform: 'scale(1.05)',
              },
            }
          : {},
        '&::before': {
          content: '""',
          position: 'absolute',
          top: 0,
          left: 0,
          right: 0,
          height: 3,
          background: error
            ? `linear-gradient(90deg, ${theme.palette.error.main}, ${alpha(theme.palette.error.main, 0.6)})`
            : `linear-gradient(90deg, ${colorValue}, ${alpha(colorValue, 0.6)})`,
          borderRadius: '6px 6px 0 0',
        },
        '&::after': {
          content: '""',
          position: 'absolute',
          top: -20,
          right: -20,
          width: 60,
          height: 60,
          background: `radial-gradient(circle, ${alpha(colorValue, 0.1)} 0%, transparent 70%)`,
          borderRadius: '50%',
          transition: 'all 0.3s cubic-bezier(0.4, 0, 0.2, 1)',
          animation: 'float 3s ease-in-out infinite',
          '@keyframes float': {
            '0%, 100%': {
              transform: 'translateY(0)',
            },
            '50%': {
              transform: 'translateY(-10px)',
            },
          },
        },
      }}
      onClick={onClick && !isLoading && !error ? onClick : undefined}
    >
      <CardContent 
        sx={{ 
          p: 1.5, 
          '&:last-child': { pb: 1.5 },
          position: 'relative',
        }}
      >
        <Box sx={{ display: 'flex', alignItems: 'flex-start', justifyContent: 'space-between', mb: 1 }}>
          <Box sx={{ flex: 1, minWidth: 0 }}>
            <Typography
              variant="caption"
              sx={{
                display: 'block',
                color: textColor,
                opacity: 0.9,
                fontWeight: 600,
                fontSize: { xs: '0.7rem', sm: '0.75rem' },
                textTransform: 'uppercase',
                letterSpacing: '0.05em',
                lineHeight: 1.2,
                WebkitFontSmoothing: 'antialiased',
                MozOsxFontSmoothing: 'grayscale',
                mb: subtitle ? 0.25 : 0,
              }}
            >
              {label}
            </Typography>
            {subtitle && (
              <Typography
                variant="caption"
                sx={{
                  display: 'block',
                  color: textColor,
                  opacity: 0.7,
                  fontSize: '0.65rem',
                  lineHeight: 1.2,
                }}
              >
                {subtitle}
              </Typography>
            )}
          </Box>
          {error ? (
            <Tooltip title={error}>
              <ErrorOutlineIcon 
                sx={{ 
                  color: theme.palette.error.main,
                  fontSize: { xs: '1rem', sm: '1.2rem' },
                }} 
              />
            </Tooltip>
          ) : icon && (
            <Box
              className="stat-icon"
              sx={{
                color: colorValue,
                opacity: 0.9,
                p: 0.5,
                borderRadius: 1,
                background: `linear-gradient(135deg, ${alpha(colorValue, 0.15)} 0%, ${alpha(colorValue, 0.08)} 100%)`,
                display: 'flex',
                alignItems: 'center',
                justifyContent: 'center',
                boxShadow: `0 2px 4px ${alpha(colorValue, 0.2)}`,
                transition: 'all 0.3s cubic-bezier(0.4, 0, 0.2, 1)',
                '& svg': {
                  fontSize: { xs: '1rem', sm: '1.2rem' },
                },
              }}
            >
              {icon}
            </Box>
          )}
        </Box>
        
        {isLoading ? (
          <Skeleton 
            variant="text" 
            width="60%" 
            height={40}
            sx={{ 
              mb: trend ? 1 : 0,
              bgcolor: alpha(colorValue, 0.1),
            }}
          />
        ) : error ? (
          <Typography
            variant="body2"
            sx={{
              color: theme.palette.error.main,
              fontWeight: 600,
              fontSize: '0.85rem',
            }}
          >
            Ошибка загрузки
          </Typography>
        ) : (
          <Typography
            className="stat-value"
            variant="h4"
            component="div"
            sx={{
              display: 'block',
              color: textColor,
              fontWeight: 700,
              fontSize: { xs: '1.75rem', sm: '2rem' },
              mb: trend ? 0.75 : 0,
              lineHeight: 1.1,
              WebkitFontSmoothing: 'antialiased',
              MozOsxFontSmoothing: 'grayscale',
              fontVariantNumeric: 'tabular-nums',
              transition: 'all 0.3s cubic-bezier(0.4, 0, 0.2, 1)',
              animation: 'pulse 2s ease-in-out infinite',
              '@keyframes pulse': {
                '0%, 100%': {
                  opacity: 1,
                },
                '50%': {
                  opacity: 0.9,
                },
              },
            }}
          >
            {formatValue(value)}
          </Typography>
        )}
        {trend && !isLoading && !error && Math.abs(trend.value) > 0.01 && (
          <Box
            sx={{
              display: 'flex',
              alignItems: 'center',
              gap: 0.5,
              mt: 0.75,
              pt: 0.75,
              borderTop: `1px solid ${alpha(theme.palette.divider, 0.15)}`,
            }}
          >
            {trend.isPositive ? (
              <TrendingUpIcon 
                sx={{ 
                  fontSize: { xs: '0.75rem', sm: '0.85rem' }, 
                  color: theme.palette.success.main,
                }} 
              />
            ) : (
              <TrendingDownIcon 
                sx={{ 
                  fontSize: { xs: '0.75rem', sm: '0.85rem' }, 
                  color: theme.palette.error.main,
                }} 
              />
            )}
            <Typography
              variant="caption"
              sx={{
                color: trend.isPositive ? theme.palette.success.main : theme.palette.error.main,
                fontWeight: 600,
                fontSize: { xs: '0.7rem', sm: '0.75rem' },
                WebkitFontSmoothing: 'antialiased',
                MozOsxFontSmoothing: 'grayscale',
                fontVariantNumeric: 'tabular-nums',
              }}
            >
              {trend.isPositive ? '+' : ''}
              {Math.abs(trend.value).toFixed(1)}%
            </Typography>
          </Box>
        )}
      </CardContent>
    </Card>
  )
}

