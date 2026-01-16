import { alpha } from '@mui/material/styles'

/**
 * Современные утилиты стилей для приложения
 * Используйте эти функции для создания консистентных стилей
 */

// Градиенты
export const gradients = {
  primary: 'linear-gradient(135deg, #2563eb 0%, #7c3aed 100%)',
  secondary: 'linear-gradient(135deg, #8b5cf6 0%, #ec4899 100%)',
  success: 'linear-gradient(135deg, #10b981 0%, #34d399 100%)',
  error: 'linear-gradient(135deg, #ef4444 0%, #f87171 100%)',
  warning: 'linear-gradient(135deg, #f59e0b 0%, #fbbf24 100%)',
  info: 'linear-gradient(135deg, #06b6d4 0%, #22d3ee 100%)',
  
  // Специальные градиенты
  sunset: 'linear-gradient(135deg, #667eea 0%, #764ba2 100%)',
  ocean: 'linear-gradient(135deg, #4facfe 0%, #00f2fe 100%)',
  fire: 'linear-gradient(135deg, #f093fb 0%, #f5576c 100%)',
  emerald: 'linear-gradient(135deg, #5ee7df 0%, #b490ca 100%)',
  
  // Радиальные градиенты
  radialPrimary: 'radial-gradient(circle at top right, #2563eb, #7c3aed)',
  radialSecondary: 'radial-gradient(circle at top left, #8b5cf6, #ec4899)',
}

// Glassmorphism эффект
export const glassmorphism = (isDark = false) => ({
  backdropFilter: 'blur(10px)',
  backgroundColor: isDark 
    ? 'rgba(30, 41, 59, 0.8)'
    : 'rgba(255, 255, 255, 0.8)',
  border: `1px solid ${isDark ? 'rgba(255, 255, 255, 0.18)' : 'rgba(0, 0, 0, 0.08)'}`,
  boxShadow: isDark
    ? '0 8px 32px rgba(0, 0, 0, 0.37)'
    : '0 8px 32px rgba(31, 38, 135, 0.15)',
})

// Neumorphism эффект (опционально, для специфических случаев)
export const neumorphism = (isDark = false) => ({
  background: isDark ? '#1e293b' : '#f8fafc',
  boxShadow: isDark
    ? '20px 20px 60px #151d2a, -20px -20px 60px #27354c'
    : '20px 20px 60px #d1d5db, -20px -20px 60px #ffffff',
})

// Тени для карточек
export const cardShadows = {
  light: {
    default: '0 2px 8px rgba(0, 0, 0, 0.08)',
    hover: '0 8px 24px rgba(0, 0, 0, 0.12)',
    active: '0 4px 12px rgba(0, 0, 0, 0.10)',
  },
  dark: {
    default: '0 2px 12px rgba(0, 0, 0, 0.3)',
    hover: '0 8px 24px rgba(0, 0, 0, 0.5)',
    active: '0 4px 16px rgba(0, 0, 0, 0.4)',
  },
}

// Анимации
export const animations = {
  fadeIn: {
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
    animation: 'fadeIn 0.3s ease-out',
  },
  
  slideInRight: {
    '@keyframes slideInRight': {
      from: {
        opacity: 0,
        transform: 'translateX(20px)',
      },
      to: {
        opacity: 1,
        transform: 'translateX(0)',
      },
    },
    animation: 'slideInRight 0.3s ease-out',
  },
  
  slideInLeft: {
    '@keyframes slideInLeft': {
      from: {
        opacity: 0,
        transform: 'translateX(-20px)',
      },
      to: {
        opacity: 1,
        transform: 'translateX(0)',
      },
    },
    animation: 'slideInLeft 0.3s ease-out',
  },
  
  scaleIn: {
    '@keyframes scaleIn': {
      from: {
        opacity: 0,
        transform: 'scale(0.9)',
      },
      to: {
        opacity: 1,
        transform: 'scale(1)',
      },
    },
    animation: 'scaleIn 0.3s ease-out',
  },
  
  pulse: {
    '@keyframes pulse': {
      '0%, 100%': {
        opacity: 1,
      },
      '50%': {
        opacity: 0.5,
      },
    },
    animation: 'pulse 2s cubic-bezier(0.4, 0, 0.6, 1) infinite',
  },
  
  float: {
    '@keyframes float': {
      '0%, 100%': {
        transform: 'translateY(0)',
      },
      '50%': {
        transform: 'translateY(-10px)',
      },
    },
    animation: 'float 3s ease-in-out infinite',
  },
}

// Transition утилиты
export const transitions = {
  fast: 'all 0.15s ease',
  normal: 'all 0.2s ease',
  slow: 'all 0.3s ease',
  smooth: 'all 0.3s cubic-bezier(0.4, 0, 0.2, 1)',
}

// Hover эффекты для кнопок
export const buttonHoverEffects = {
  lift: {
    transition: transitions.smooth,
    '&:hover': {
      transform: 'translateY(-2px)',
      boxShadow: '0 6px 20px rgba(37, 99, 235, 0.4)',
    },
    '&:active': {
      transform: 'translateY(0)',
    },
  },
  
  scale: {
    transition: transitions.smooth,
    '&:hover': {
      transform: 'scale(1.05)',
    },
    '&:active': {
      transform: 'scale(0.98)',
    },
  },
  
  glow: {
    transition: transitions.smooth,
    '&:hover': {
      boxShadow: '0 0 20px rgba(37, 99, 235, 0.6)',
    },
  },
}

// Hover эффекты для карточек
export const cardHoverEffects = {
  lift: (isDark = false) => ({
    transition: transitions.smooth,
    '&:hover': {
      transform: 'translateY(-4px)',
      boxShadow: isDark
        ? '0 12px 32px rgba(0, 0, 0, 0.5)'
        : '0 12px 32px rgba(0, 0, 0, 0.12)',
    },
  }),
  
  tilt: {
    transition: transitions.smooth,
    '&:hover': {
      transform: 'perspective(1000px) rotateX(2deg)',
    },
  },
  
  border: (color = '#2563eb') => ({
    transition: transitions.smooth,
    '&:hover': {
      borderColor: color,
      boxShadow: `0 0 0 2px ${alpha(color, 0.2)}`,
    },
  }),
}

// Focus состояния для доступности
export const focusStyles = (color = '#2563eb') => ({
  '&:focus-visible': {
    outline: `3px solid ${alpha(color, 0.5)}`,
    outlineOffset: 2,
  },
})

// Градиентный текст
export const gradientText = (gradient: string) => ({
  background: gradient,
  WebkitBackgroundClip: 'text',
  WebkitTextFillColor: 'transparent',
  backgroundClip: 'text',
})

// Стили для скроллбара
export const customScrollbar = (isDark = false) => ({
  '&::-webkit-scrollbar': {
    width: '8px',
    height: '8px',
  },
  '&::-webkit-scrollbar-track': {
    background: isDark ? 'rgba(255, 255, 255, 0.05)' : 'rgba(0, 0, 0, 0.05)',
    borderRadius: '4px',
  },
  '&::-webkit-scrollbar-thumb': {
    background: isDark ? 'rgba(255, 255, 255, 0.2)' : 'rgba(0, 0, 0, 0.2)',
    borderRadius: '4px',
    '&:hover': {
      background: isDark ? 'rgba(255, 255, 255, 0.3)' : 'rgba(0, 0, 0, 0.3)',
    },
  },
})

// Badge стили
export const badgeStyles = {
  success: {
    background: gradients.success,
    color: '#ffffff',
    padding: '4px 12px',
    borderRadius: '12px',
    fontWeight: 600,
    fontSize: '0.75rem',
  },
  error: {
    background: gradients.error,
    color: '#ffffff',
    padding: '4px 12px',
    borderRadius: '12px',
    fontWeight: 600,
    fontSize: '0.75rem',
  },
  warning: {
    background: gradients.warning,
    color: '#ffffff',
    padding: '4px 12px',
    borderRadius: '12px',
    fontWeight: 600,
    fontSize: '0.75rem',
  },
  info: {
    background: gradients.info,
    color: '#ffffff',
    padding: '4px 12px',
    borderRadius: '12px',
    fontWeight: 600,
    fontSize: '0.75rem',
  },
}

// Утилита для создания красивых фонов с паттернами
export const patternBackgrounds = {
  dots: (isDark = false) => ({
    backgroundImage: isDark
      ? 'radial-gradient(circle, rgba(255, 255, 255, 0.1) 1px, transparent 1px)'
      : 'radial-gradient(circle, rgba(0, 0, 0, 0.05) 1px, transparent 1px)',
    backgroundSize: '20px 20px',
  }),
  
  grid: (isDark = false) => ({
    backgroundImage: isDark
      ? `linear-gradient(rgba(255, 255, 255, 0.05) 1px, transparent 1px),
         linear-gradient(90deg, rgba(255, 255, 255, 0.05) 1px, transparent 1px)`
      : `linear-gradient(rgba(0, 0, 0, 0.03) 1px, transparent 1px),
         linear-gradient(90deg, rgba(0, 0, 0, 0.03) 1px, transparent 1px)`,
    backgroundSize: '20px 20px',
  }),
}

// Spacing система (для консистентности)
export const spacing = {
  xs: 4,
  sm: 8,
  md: 16,
  lg: 24,
  xl: 32,
  xxl: 48,
  xxxl: 64,
}

// Border radius система
export const borderRadius = {
  sm: 4,
  md: 8,
  lg: 12,
  xl: 16,
  xxl: 24,
  full: 9999,
}

export default {
  gradients,
  glassmorphism,
  neumorphism,
  cardShadows,
  animations,
  transitions,
  buttonHoverEffects,
  cardHoverEffects,
  focusStyles,
  gradientText,
  customScrollbar,
  badgeStyles,
  patternBackgrounds,
  spacing,
  borderRadius,
}


