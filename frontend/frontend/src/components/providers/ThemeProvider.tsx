import { useMemo, useEffect, useState } from 'react'
import { ThemeProvider as MuiThemeProvider, createTheme, alpha } from '@mui/material/styles'
import CssBaseline from '@mui/material/CssBaseline'
import { useThemeSettings as useThemeSettingsStore } from '@/stores/useThemeSettings'
import { createPremiumTheme } from '@/theme/premiumTheme'

const createAppTheme = (mode: 'light' | 'dark') => {
  return createTheme({
    palette: {
      mode,
      primary: {
        main: '#2563eb',
        light: '#3b82f6',
        dark: '#1e40af',
        contrastText: '#ffffff',
      },
      secondary: {
        main: '#7c3aed',
        light: '#8b5cf6',
        dark: '#6d28d9',
        contrastText: '#ffffff',
      },
      error: {
        main: '#d32f2f',
        light: '#ef5350',
        dark: '#c62828',
      },
      warning: {
        main: '#ed6c02',
        light: '#ff9800',
        dark: '#e65100',
      },
      info: {
        main: '#0288d1',
        light: '#03a9f4',
        dark: '#01579b',
      },
      success: {
        main: '#2e7d32',
        light: '#4caf50',
        dark: '#1b5e20',
      },
      background: {
        default: mode === 'dark' ? '#0f172a' : '#f8fafc',
        paper: mode === 'dark' ? '#1e293b' : '#ffffff',
      },
      text: {
        primary: mode === 'dark' ? '#ffffff' : '#1a202c',
        secondary: mode === 'dark' ? '#b0b0b0' : '#718096',
      },
    },
    typography: {
      fontFamily: [
        '-apple-system',
        'BlinkMacSystemFont',
        '"Segoe UI"',
        'Roboto',
        '"Helvetica Neue"',
        'Arial',
        'sans-serif',
        '"Apple Color Emoji"',
        '"Segoe UI Emoji"',
        '"Segoe UI Symbol"',
      ].join(','),
      h1: {
        fontSize: '2.5rem',
        fontWeight: 700,
        letterSpacing: '-0.02em',
      },
      h2: {
        fontSize: '2rem',
        fontWeight: 700,
        letterSpacing: '-0.01em',
      },
      h3: {
        fontSize: '1.75rem',
        fontWeight: 600,
        letterSpacing: '-0.01em',
      },
      h4: {
        fontSize: '1.5rem',
        fontWeight: 600,
      },
      h5: {
        fontSize: '1.25rem',
        fontWeight: 600,
      },
      h6: {
        fontSize: '1rem',
        fontWeight: 600,
      },
      button: {
        fontWeight: 600,
        letterSpacing: '0.02em',
      },
    },
    shape: {
      borderRadius: 12,
    },
    components: {
      MuiButton: {
        styleOverrides: {
          root: {
            textTransform: 'none',
            borderRadius: 10,
            padding: '10px 24px',
            fontWeight: 600,
            boxShadow: 'none',
            transition: 'all 0.3s cubic-bezier(0.4, 0, 0.2, 1)',
            minHeight: 44, // Для доступности (touch target)
            '&:hover': {
              boxShadow: '0 4px 12px rgba(0,0,0,0.15)',
              transform: 'translateY(-2px)',
            },
            '&:focus-visible': {
              outline: `3px solid ${alpha('#2563eb', 0.5)}`,
              outlineOffset: 2,
            },
          },
          contained: {
            background: `linear-gradient(135deg, ${alpha('#2563eb', 1)} 0%, ${alpha('#7c3aed', 1)} 100%)`,
            boxShadow: `0 4px 14px ${alpha('#2563eb', 0.4)}`,
            '&:hover': {
              background: `linear-gradient(135deg, ${alpha('#1e40af', 1)} 0%, ${alpha('#6d28d9', 1)} 100%)`,
              boxShadow: `0 6px 20px ${alpha('#2563eb', 0.6)}`,
            },
          },
          outlined: {
            borderWidth: 2,
            '&:hover': {
              borderWidth: 2,
              backgroundColor: alpha('#2563eb', 0.08),
            },
          },
        },
      },
      MuiCard: {
        styleOverrides: {
          root: {
            borderRadius: 16,
            boxShadow: mode === 'dark' 
              ? '0 2px 12px rgba(0,0,0,0.3)' 
              : '0 2px 12px rgba(0,0,0,0.08)',
            border: `1px solid ${alpha(mode === 'dark' ? '#ffffff' : '#000000', 0.08)}`,
            transition: 'all 0.3s cubic-bezier(0.4, 0, 0.2, 1)',
            background: mode === 'dark' ? '#1e293b' : '#ffffff',
            '&:hover': {
              boxShadow: mode === 'dark'
                ? '0 8px 24px rgba(0,0,0,0.5)'
                : '0 8px 24px rgba(0,0,0,0.12)',
              transform: 'translateY(-2px)',
            },
          },
        },
      },
      MuiTextField: {
        styleOverrides: {
          root: {
            '& .MuiOutlinedInput-root': {
              transition: 'all 0.3s cubic-bezier(0.4, 0, 0.2, 1)',
              backgroundColor: mode === 'dark' ? alpha('#ffffff', 0.05) : alpha('#ffffff', 0.8),
              '&:hover': {
                backgroundColor: mode === 'dark' ? alpha('#ffffff', 0.08) : alpha('#ffffff', 0.95),
                '& .MuiOutlinedInput-notchedOutline': {
                  borderColor: mode === 'dark' ? '#3b82f6' : '#2563eb',
                  borderWidth: 2,
                },
              },
              '&.Mui-focused': {
                backgroundColor: mode === 'dark' ? alpha('#ffffff', 0.1) : '#ffffff',
                boxShadow: `0 0 0 4px ${alpha(mode === 'dark' ? '#3b82f6' : '#2563eb', 0.1)}`,
                '& .MuiOutlinedInput-notchedOutline': {
                  borderWidth: 2,
                  borderColor: mode === 'dark' ? '#3b82f6' : '#2563eb',
                },
              },
              '&.Mui-error': {
                '& .MuiOutlinedInput-notchedOutline': {
                  borderColor: mode === 'dark' ? '#ef5350' : '#d32f2f',
                },
              },
            },
            '& .MuiInputLabel-root': {
              transition: 'all 0.3s cubic-bezier(0.4, 0, 0.2, 1)',
              '&.Mui-focused': {
                color: mode === 'dark' ? '#3b82f6' : '#2563eb',
                fontWeight: 600,
              },
            },
            '& .MuiFormHelperText-root': {
              marginTop: '4px',
              fontSize: '0.75rem',
              transition: 'all 0.2s ease',
            },
          },
        },
      },
      MuiPaper: {
        styleOverrides: {
          root: {
            backgroundImage: 'none',
            borderRadius: 16,
          },
          elevation1: {
            boxShadow: mode === 'dark'
              ? '0 1px 3px rgba(0,0,0,0.3)'
              : '0 1px 3px rgba(0,0,0,0.12)',
          },
          elevation2: {
            boxShadow: mode === 'dark'
              ? '0 2px 6px rgba(0,0,0,0.3)'
              : '0 2px 6px rgba(0,0,0,0.12)',
          },
          elevation3: {
            boxShadow: mode === 'dark'
              ? '0 4px 12px rgba(0,0,0,0.4)'
              : '0 4px 12px rgba(0,0,0,0.15)',
          },
        },
      },
      MuiTable: {
        styleOverrides: {
          root: {
            borderRadius: 2,
            overflow: 'hidden',
          },
        },
      },
      MuiTableHead: {
        styleOverrides: {
          root: {
            background: mode === 'dark'
              ? alpha('#ffffff', 0.06)
              : alpha('#2563eb', 0.05),
            borderBottom: `2px solid ${mode === 'dark' ? alpha('#ffffff', 0.1) : alpha('#2563eb', 0.2)}`,
            '& .MuiTableCell-head': {
              fontWeight: 700,
              fontSize: '0.8125rem',
              textTransform: 'uppercase',
              letterSpacing: '0.08em',
              color: mode === 'dark' ? '#ffffff' : '#2563eb',
              padding: '16px',
              whiteSpace: 'nowrap',
            },
          },
        },
      },
      MuiTableRow: {
        styleOverrides: {
          root: {
            transition: 'all 0.2s cubic-bezier(0.4, 0, 0.2, 1)',
            '&:nth-of-type(even)': {
              backgroundColor: mode === 'dark'
                ? alpha('#ffffff', 0.02)
                : alpha('#2563eb', 0.015),
            },
            '&:hover': {
              backgroundColor: mode === 'dark'
                ? alpha('#ffffff', 0.08)
                : alpha('#2563eb', 0.08),
              transform: 'translateX(2px)',
              boxShadow: mode === 'dark'
                ? '0 2px 8px rgba(0,0,0,0.2)'
                : '0 2px 8px rgba(37, 99, 235, 0.1)',
            },
            '&.Mui-selected': {
              backgroundColor: mode === 'dark'
                ? alpha('#2563eb', 0.15)
                : alpha('#2563eb', 0.12),
              '&:hover': {
                backgroundColor: mode === 'dark'
                  ? alpha('#2563eb', 0.2)
                  : alpha('#2563eb', 0.16),
              },
            },
            '&:last-child td': {
              borderBottom: 0,
            },
          },
        },
      },
      MuiTableCell: {
        styleOverrides: {
          root: {
            borderColor: alpha(mode === 'dark' ? '#ffffff' : '#000000', 0.08),
            padding: '14px 16px',
            fontSize: '0.875rem',
          },
        },
      },
      MuiChip: {
        styleOverrides: {
          root: {
            borderRadius: 2,
            fontWeight: 600,
            fontSize: '0.75rem',
            height: 24,
          },
        },
      },
      MuiDialog: {
        styleOverrides: {
          paper: {
            borderRadius: 3,
            boxShadow: mode === 'dark'
              ? '0 20px 60px rgba(0,0,0,0.5)'
              : '0 20px 60px rgba(0,0,0,0.15)',
            overflow: 'hidden',
          },
        },
      },
      MuiDialogTitle: {
        styleOverrides: {
          root: {
            fontWeight: 700,
            fontSize: '1.25rem',
            padding: '24px 24px 20px',
            background: `linear-gradient(135deg, ${alpha('#2563eb', 0.08)} 0%, ${alpha('#7c3aed', 0.04)} 100%)`,
            borderBottom: `2px solid ${alpha(mode === 'dark' ? '#ffffff' : '#000000', 0.08)}`,
            position: 'relative',
            '&::after': {
              content: '""',
              position: 'absolute',
              bottom: 0,
              left: 0,
              right: 0,
              height: 3,
              background: `linear-gradient(90deg, #2563eb, #7c3aed)`,
            },
          },
        },
      },
      MuiDialogContent: {
        styleOverrides: {
          root: {
            padding: '24px',
            '& .MuiDialogContent-dividers': {
              padding: '24px',
            },
            // Разрешаем прокрутку по умолчанию для длинных форм
            '&.MuiDialogContent-dividers': {
              overflowY: 'auto',
            },
          },
        },
      },
      MuiDialogActions: {
        styleOverrides: {
          root: {
            padding: '16px 24px',
            borderTop: `1px solid ${alpha(mode === 'dark' ? '#ffffff' : '#000000', 0.08)}`,
            background: mode === 'dark'
              ? alpha('#ffffff', 0.02)
              : alpha('#000000', 0.01),
          },
        },
      },
      MuiTabs: {
        styleOverrides: {
          root: {
            minHeight: 56,
            '& .MuiTabs-indicator': {
              height: 3,
              borderRadius: '3px 3px 0 0',
            },
          },
        },
      },
      MuiTab: {
        styleOverrides: {
          root: {
            textTransform: 'none',
            fontWeight: 600,
            fontSize: '0.95rem',
            minHeight: 56,
            '&.Mui-selected': {
              color: mode === 'dark' ? '#3b82f6' : '#2563eb',
            },
          },
        },
      },
      MuiAlert: {
        styleOverrides: {
          root: {
            borderRadius: 2,
            fontWeight: 500,
          },
        },
      },
      MuiTooltip: {
        styleOverrides: {
          tooltip: {
            borderRadius: 2,
            fontSize: '0.75rem',
            fontWeight: 500,
            padding: '8px 12px',
            boxShadow: mode === 'dark'
              ? '0 4px 12px rgba(0,0,0,0.4)'
              : '0 4px 12px rgba(0,0,0,0.15)',
          },
        },
      },
      MuiIconButton: {
        styleOverrides: {
          root: {
            transition: 'all 0.3s cubic-bezier(0.4, 0, 0.2, 1)',
            minWidth: 44, // Для доступности (touch target)
            minHeight: 44,
            '&:hover': {
              transform: 'scale(1.1)',
            },
            '&:focus-visible': {
              outline: `3px solid ${alpha('#2563eb', 0.5)}`,
              outlineOffset: 2,
            },
          },
        },
      },
      MuiDivider: {
        styleOverrides: {
          root: {
            borderColor: alpha(mode === 'dark' ? '#ffffff' : '#000000', 0.08),
          },
        },
      },
      MuiMenu: {
        styleOverrides: {
          paper: {
            borderRadius: 3,
            boxShadow: mode === 'dark'
              ? '0 8px 24px rgba(0,0,0,0.4)'
              : '0 8px 24px rgba(0,0,0,0.12)',
            border: `1px solid ${alpha(mode === 'dark' ? '#ffffff' : '#000000', 0.08)}`,
          },
        },
      },
      MuiMenuItem: {
        styleOverrides: {
          root: {
            borderRadius: 2,
            margin: '4px 8px',
            transition: 'all 0.2s ease',
            '&:hover': {
              backgroundColor: alpha('#2563eb', 0.1),
            },
          },
        },
      },
    },
  })
}

interface AppThemeProviderProps {
  children: React.ReactNode
}

export const AppThemeProvider = ({ children }: AppThemeProviderProps) => {
  const { mode } = useThemeSettingsStore()
  const [forceUpdate, setForceUpdate] = useState(0)

  // Слушаем событие изменения темы из настроек
  useEffect(() => {
    const handleThemeChange = () => {
      setForceUpdate((prev) => prev + 1)
    }

    window.addEventListener('theme-change', handleThemeChange)
    return () => window.removeEventListener('theme-change', handleThemeChange)
  }, [])

  // Определяем тему на основе выбранного режима
  const muiTheme = useMemo(() => {
    switch (mode) {
      case 'premium-light':
        return createPremiumTheme('light')
      case 'premium-dark':
        return createPremiumTheme('dark')
      case 'standard':
      default:
        // Для стандартной темы используем существующую функцию createAppTheme
        return createAppTheme('light')
    }
  }, [mode, forceUpdate])

  return (
    <MuiThemeProvider theme={muiTheme}>
      <CssBaseline />
      {children}
    </MuiThemeProvider>
  )
}

