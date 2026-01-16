import { createTheme, Theme } from '@mui/material/styles'

export type PremiumThemeMode = 'premium-light' | 'premium-dark'

/**
 * Premium Enterprise Theme
 * Современная тема с использованием шрифта Inter и улучшенной типографикой
 */
export const createPremiumTheme = (mode: 'light' | 'dark' = 'light'): Theme => {
  const isLight = mode === 'light'

  return createTheme({
    palette: {
      mode,
      primary: {
        main: '#2563EB',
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
        main: '#dc2626',
        light: '#ef4444',
        dark: '#b91c1c',
      },
      warning: {
        main: '#f59e0b',
        light: '#fbbf24',
        dark: '#d97706',
      },
      info: {
        main: '#0288d1',
        light: '#03a9f4',
        dark: '#01579b',
      },
      success: {
        main: '#10b981',
        light: '#34d399',
        dark: '#059669',
      },
      background: {
        default: isLight ? '#F8FAFC' : '#0f172a',
        paper: isLight ? '#FFFFFF' : '#1e293b',
      },
      text: {
        primary: isLight ? '#1a202c' : '#f1f5f9',
        secondary: isLight ? '#64748b' : '#94a3b8',
      },
      divider: isLight ? '#e2e8f0' : '#334155',
    },
    transitions: {
      duration: {
        shortest: 150,
        shorter: 200,
        short: 250,
        standard: 300,
        complex: 375,
        enteringScreen: 225,
        leavingScreen: 195,
      },
      easing: {
        easeInOut: 'cubic-bezier(0.4, 0, 0.2, 1)',
        easeOut: 'cubic-bezier(0.0, 0, 0.2, 1)',
        easeIn: 'cubic-bezier(0.4, 0, 1, 1)',
        sharp: 'cubic-bezier(0.4, 0, 0.6, 1)',
      },
    },
    typography: {
      fontFamily: [
        'Inter',
        '-apple-system',
        'BlinkMacSystemFont',
        '"Segoe UI"',
        'Roboto',
        '"Helvetica Neue"',
        'Arial',
        'sans-serif',
      ].join(','),
      h1: {
        fontSize: '2.5rem',
        fontWeight: 600, // SemiBold
        lineHeight: 1.2,
        letterSpacing: '-0.02em',
      },
      h2: {
        fontSize: '2rem',
        fontWeight: 600, // SemiBold
        lineHeight: 1.3,
        letterSpacing: '-0.01em',
      },
      h3: {
        fontSize: '1.75rem',
        fontWeight: 600, // SemiBold
        lineHeight: 1.3,
        letterSpacing: '-0.01em',
      },
      h4: {
        fontSize: '1.5rem',
        fontWeight: 600, // SemiBold
        lineHeight: 1.4,
      },
      h5: {
        fontSize: '1.25rem',
        fontWeight: 600, // SemiBold
        lineHeight: 1.4,
      },
      h6: {
        fontSize: '1rem',
        fontWeight: 600, // SemiBold
        lineHeight: 1.5,
      },
      body1: {
        fontSize: '1rem',
        lineHeight: 1.6,
        fontWeight: 400,
      },
      body2: {
        fontSize: '0.875rem',
        lineHeight: 1.6,
        fontWeight: 400,
      },
      button: {
        fontWeight: 500,
        textTransform: 'none',
        letterSpacing: '0.02em',
      },
    },
    shape: {
      borderRadius: 8,
    },
    shadows: [
      'none',
      '0 1px 2px 0 rgba(0, 0, 0, 0.05)', // 1 - Tailwind shadow-sm
      '0 1px 3px 0 rgba(0, 0, 0, 0.1), 0 1px 2px 0 rgba(0, 0, 0, 0.06)', // 2 - Tailwind shadow
      '0 4px 6px -1px rgba(0, 0, 0, 0.1), 0 2px 4px -1px rgba(0, 0, 0, 0.06)', // 3 - Tailwind shadow-md
      '0 10px 15px -3px rgba(0, 0, 0, 0.1), 0 4px 6px -2px rgba(0, 0, 0, 0.05)', // 4 - Tailwind shadow-lg
      '0 20px 25px -5px rgba(0, 0, 0, 0.1), 0 10px 10px -5px rgba(0, 0, 0, 0.04)', // 5 - Tailwind shadow-xl
      '0 25px 50px -12px rgba(0, 0, 0, 0.25)', // 6 - Tailwind shadow-2xl
      '0 25px 50px -12px rgba(0, 0, 0, 0.25)',
      '0 25px 50px -12px rgba(0, 0, 0, 0.25)',
      '0 25px 50px -12px rgba(0, 0, 0, 0.25)',
      '0 25px 50px -12px rgba(0, 0, 0, 0.25)',
      '0 25px 50px -12px rgba(0, 0, 0, 0.25)',
      '0 25px 50px -12px rgba(0, 0, 0, 0.25)',
      '0 25px 50px -12px rgba(0, 0, 0, 0.25)',
      '0 25px 50px -12px rgba(0, 0, 0, 0.25)',
      '0 25px 50px -12px rgba(0, 0, 0, 0.25)',
      '0 25px 50px -12px rgba(0, 0, 0, 0.25)',
      '0 25px 50px -12px rgba(0, 0, 0, 0.25)',
      '0 25px 50px -12px rgba(0, 0, 0, 0.25)',
      '0 25px 50px -12px rgba(0, 0, 0, 0.25)',
      '0 25px 50px -12px rgba(0, 0, 0, 0.25)',
      '0 25px 50px -12px rgba(0, 0, 0, 0.25)',
      '0 25px 50px -12px rgba(0, 0, 0, 0.25)',
      '0 25px 50px -12px rgba(0, 0, 0, 0.25)',
      '0 25px 50px -12px rgba(0, 0, 0, 0.25)',
    ],
    components: {
      MuiButton: {
        styleOverrides: {
          root: {
            textTransform: 'none',
            borderRadius: 8,
            padding: '10px 24px',
            fontWeight: 600,
            boxShadow: 'none',
            minHeight: 44,
            transition: 'all 0.2s cubic-bezier(0.4, 0, 0.2, 1)',
            '&:hover': {
              transform: 'translateY(-2px)',
            },
            '&:active': {
              transform: 'translateY(0)',
            },
            '&:focus-visible': {
              outline: `3px solid ${isLight ? 'rgba(37, 99, 235, 0.5)' : 'rgba(59, 130, 246, 0.5)'}`,
              outlineOffset: 2,
            },
          },
          contained: {
            background: isLight 
              ? 'linear-gradient(135deg, #2563eb 0%, #7c3aed 100%)'
              : 'linear-gradient(135deg, #3b82f6 0%, #8b5cf6 100%)',
            boxShadow: isLight 
              ? '0 4px 14px rgba(37, 99, 235, 0.4)'
              : '0 4px 14px rgba(59, 130, 246, 0.4)',
            '&:hover': {
              background: isLight
                ? 'linear-gradient(135deg, #1e40af 0%, #6d28d9 100%)'
                : 'linear-gradient(135deg, #2563eb 0%, #7c3aed 100%)',
              boxShadow: isLight
                ? '0 6px 20px rgba(37, 99, 235, 0.6)'
                : '0 6px 20px rgba(59, 130, 246, 0.6)',
            },
          },
          outlined: {
            borderWidth: 2,
            '&:hover': {
              borderWidth: 2,
              backgroundColor: isLight ? 'rgba(37, 99, 235, 0.08)' : 'rgba(59, 130, 246, 0.08)',
            },
          },
        },
      },
      MuiCard: {
        styleOverrides: {
          root: {
            borderRadius: 16,
            boxShadow: isLight
              ? '0 2px 8px rgba(0, 0, 0, 0.08)'
              : '0 2px 12px rgba(0, 0, 0, 0.3)',
            border: isLight ? '1px solid #e2e8f0' : '1px solid rgba(255, 255, 255, 0.08)',
            transition: 'all 0.3s cubic-bezier(0.4, 0, 0.2, 1)',
            background: isLight ? '#ffffff' : '#1e293b',
            '&:hover': {
              boxShadow: isLight
                ? '0 8px 24px rgba(0, 0, 0, 0.12)'
                : '0 8px 24px rgba(0, 0, 0, 0.5)',
              transform: 'translateY(-4px)',
            },
          },
        },
      },
      MuiTextField: {
        styleOverrides: {
          root: {
            '& .MuiOutlinedInput-root': {
              borderRadius: 8,
              backgroundColor: isLight 
                ? 'rgba(255, 255, 255, 0.8)'
                : 'rgba(255, 255, 255, 0.05)',
              transition: 'all 0.2s ease',
              '&:hover': {
                backgroundColor: isLight
                  ? 'rgba(255, 255, 255, 0.95)'
                  : 'rgba(255, 255, 255, 0.08)',
                '& .MuiOutlinedInput-notchedOutline': {
                  borderColor: isLight ? '#2563eb' : '#3b82f6',
                  borderWidth: 2,
                },
              },
              '&.Mui-focused': {
                backgroundColor: isLight ? '#ffffff' : 'rgba(255, 255, 255, 0.1)',
                boxShadow: isLight
                  ? '0 0 0 4px rgba(37, 99, 235, 0.1)'
                  : '0 0 0 4px rgba(59, 130, 246, 0.1)',
                '& .MuiOutlinedInput-notchedOutline': {
                  borderWidth: 2,
                  borderColor: isLight ? '#2563eb' : '#3b82f6',
                },
              },
            },
            '& .MuiInputLabel-root': {
              transition: 'all 0.2s ease',
              '&.Mui-focused': {
                color: isLight ? '#2563eb' : '#3b82f6',
                fontWeight: 600,
              },
            },
          },
        },
      },
      MuiPaper: {
        styleOverrides: {
          root: {
            borderRadius: 12,
            backgroundImage: 'none',
          },
          elevation1: {
            boxShadow: isLight
              ? '0 1px 2px 0 rgba(0, 0, 0, 0.05)'
              : '0 1px 3px rgba(0, 0, 0, 0.3)',
          },
          elevation2: {
            boxShadow: isLight
              ? '0 1px 3px 0 rgba(0, 0, 0, 0.1), 0 1px 2px 0 rgba(0, 0, 0, 0.06)'
              : '0 2px 6px rgba(0, 0, 0, 0.3)',
          },
          elevation3: {
            boxShadow: isLight
              ? '0 4px 6px -1px rgba(0, 0, 0, 0.1), 0 2px 4px -1px rgba(0, 0, 0, 0.06)'
              : '0 4px 12px rgba(0, 0, 0, 0.4)',
          },
        },
      },
      MuiTableHead: {
        styleOverrides: {
          root: {
            background: isLight
              ? 'rgba(37, 99, 235, 0.05)'
              : 'rgba(255, 255, 255, 0.06)',
            borderBottom: isLight
              ? '2px solid rgba(37, 99, 235, 0.2)'
              : '2px solid rgba(255, 255, 255, 0.1)',
            '& .MuiTableCell-head': {
              fontWeight: 700,
              fontSize: '0.8125rem',
              textTransform: 'uppercase',
              letterSpacing: '0.08em',
              color: isLight ? '#2563eb' : '#ffffff',
              padding: '16px',
            },
          },
        },
      },
      MuiTableRow: {
        styleOverrides: {
          root: {
            transition: 'all 0.2s ease',
            '&:nth-of-type(even)': {
              backgroundColor: isLight
                ? 'rgba(37, 99, 235, 0.015)'
                : 'rgba(255, 255, 255, 0.02)',
            },
            '&:hover': {
              backgroundColor: isLight
                ? 'rgba(37, 99, 235, 0.08)'
                : 'rgba(255, 255, 255, 0.08)',
              transform: 'translateX(2px)',
            },
          },
        },
      },
      MuiIconButton: {
        styleOverrides: {
          root: {
            transition: 'all 0.2s ease',
            minWidth: 44,
            minHeight: 44,
            '&:hover': {
              transform: 'scale(1.1)',
            },
          },
        },
      },
      MuiDialog: {
        styleOverrides: {
          paper: {
            borderRadius: 16,
            boxShadow: isLight
              ? '0 20px 60px rgba(0, 0, 0, 0.15)'
              : '0 20px 60px rgba(0, 0, 0, 0.5)',
          },
        },
      },
      MuiDialogTitle: {
        styleOverrides: {
          root: {
            fontWeight: 700,
            fontSize: '1.25rem',
            padding: '24px 24px 20px',
            background: isLight
              ? 'linear-gradient(135deg, rgba(37, 99, 235, 0.08) 0%, rgba(124, 58, 237, 0.04) 100%)'
              : 'linear-gradient(135deg, rgba(59, 130, 246, 0.08) 0%, rgba(139, 92, 246, 0.04) 100%)',
            borderBottom: isLight
              ? '2px solid rgba(0, 0, 0, 0.08)'
              : '2px solid rgba(255, 255, 255, 0.08)',
          },
        },
      },
      MuiChip: {
        styleOverrides: {
          root: {
            borderRadius: 8,
            fontWeight: 600,
            fontSize: '0.75rem',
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
              color: isLight ? '#2563eb' : '#3b82f6',
            },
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
      MuiAlert: {
        styleOverrides: {
          root: {
            borderRadius: 8,
            fontWeight: 500,
          },
        },
      },
      MuiTooltip: {
        styleOverrides: {
          tooltip: {
            borderRadius: 8,
            fontSize: '0.75rem',
            fontWeight: 500,
            padding: '8px 12px',
            boxShadow: isLight
              ? '0 4px 12px rgba(0, 0, 0, 0.15)'
              : '0 4px 12px rgba(0, 0, 0, 0.4)',
          },
        },
      },
    },
  })
}

