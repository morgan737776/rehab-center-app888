import React, { useState } from 'react'
import {
  Box,
  Paper,
  IconButton,
  Tooltip,
  Divider,
  Stack,
  Typography,
  useTheme,
  useMediaQuery,
} from '@mui/material'
import CloseIcon from '@mui/icons-material/Close'
import SwapHorizIcon from '@mui/icons-material/SwapHoriz'
import FullscreenIcon from '@mui/icons-material/Fullscreen'
import FullscreenExitIcon from '@mui/icons-material/FullscreenExit'
import HistoryIcon from '@mui/icons-material/History'
import ScienceIcon from '@mui/icons-material/Science'
import DescriptionIcon from '@mui/icons-material/Description'

interface SplitViewLayoutProps {
  leftContent: React.ReactNode
  rightContent: React.ReactNode
  leftTitle?: string
  rightTitle?: string
  onClose?: () => void
  defaultLeftWidth?: number // Процент ширины левой панели (0-100)
}

/**
 * ⭐ SPLIT VIEW (Разделенный экран v4.1)
 * Компонент для одновременного просмотра документа и истории/лабораторных данных
 */
export const SplitViewLayout: React.FC<SplitViewLayoutProps> = ({
  leftContent,
  rightContent,
  leftTitle = 'Документ',
  rightTitle = 'История и лабораторные данные',
  onClose,
  defaultLeftWidth = 50,
}) => {
  const theme = useTheme()
  const isMobile = useMediaQuery(theme.breakpoints.down('md'))
  const [leftWidth, setLeftWidth] = useState(defaultLeftWidth)
  const [isDragging, setIsDragging] = useState(false)
  const [isFullscreen, setIsFullscreen] = useState(false)
  const [showRight, setShowRight] = useState(true)

  // Обработка перетаскивания разделителя
  const handleMouseDown = (e: React.MouseEvent) => {
    e.preventDefault()
    setIsDragging(true)
  }

  React.useEffect(() => {
    if (!isDragging) return

    const handleMouseMove = (e: MouseEvent) => {
      if (isDragging) {
        const container = document.getElementById('split-view-container')
        if (container) {
          const rect = container.getBoundingClientRect()
          const newLeftWidth = ((e.clientX - rect.left) / rect.width) * 100
          // Ограничиваем ширину левой панели от 20% до 80%
          const clampedWidth = Math.max(20, Math.min(80, newLeftWidth))
          setLeftWidth(clampedWidth)
        }
      }
    }

    const handleMouseUp = () => {
      setIsDragging(false)
    }

    document.addEventListener('mousemove', handleMouseMove)
    document.addEventListener('mouseup', handleMouseUp)

    return () => {
      document.removeEventListener('mousemove', handleMouseMove)
      document.removeEventListener('mouseup', handleMouseUp)
    }
  }, [isDragging])

  // На мобильных устройствах показываем только одну панель
  if (isMobile) {
    return (
      <Box sx={{ height: '100%', display: 'flex', flexDirection: 'column' }}>
        <Paper
          sx={{
            p: 2,
            mb: 1,
            display: 'flex',
            justifyContent: 'space-between',
            alignItems: 'center',
          }}
        >
          <Typography variant="h6">{showRight ? rightTitle : leftTitle}</Typography>
          <Stack direction="row" spacing={1}>
            <Tooltip title={showRight ? 'Показать документ' : 'Показать историю'}>
              <IconButton size="small" onClick={() => setShowRight(!showRight)}>
                <SwapHorizIcon />
              </IconButton>
            </Tooltip>
            {onClose && (
              <Tooltip title="Закрыть">
                <IconButton size="small" onClick={onClose}>
                  <CloseIcon />
                </IconButton>
              </Tooltip>
            )}
          </Stack>
        </Paper>
        <Box sx={{ flexGrow: 1, overflow: 'auto' }}>
          {showRight ? rightContent : leftContent}
        </Box>
      </Box>
    )
  }

  return (
    <Box
      id="split-view-container"
      sx={{
        height: '100%',
        display: 'flex',
        flexDirection: 'column',
        position: 'relative',
        ...(isFullscreen && {
          position: 'fixed',
          top: 0,
          left: 0,
          right: 0,
          bottom: 0,
          zIndex: 1300,
          bgcolor: 'background.default',
        }),
      }}
    >
      {/* Заголовок */}
      <Paper
        sx={{
          p: 1.5,
          display: 'flex',
          justifyContent: 'space-between',
          alignItems: 'center',
          borderRadius: 0,
        }}
      >
        <Stack direction="row" spacing={2} alignItems="center">
          <DescriptionIcon color="primary" />
          <Typography variant="h6">{leftTitle}</Typography>
          <Divider orientation="vertical" flexItem />
          <HistoryIcon color="primary" />
          <Typography variant="h6">{rightTitle}</Typography>
        </Stack>
        <Stack direction="row" spacing={1}>
          <Tooltip title={isFullscreen ? 'Выйти из полноэкранного режима' : 'Полноэкранный режим'}>
            <IconButton size="small" onClick={() => setIsFullscreen(!isFullscreen)}>
              {isFullscreen ? <FullscreenExitIcon /> : <FullscreenIcon />}
            </IconButton>
          </Tooltip>
          {onClose && (
            <Tooltip title="Закрыть">
              <IconButton size="small" onClick={onClose}>
                <CloseIcon />
              </IconButton>
            </Tooltip>
          )}
        </Stack>
      </Paper>

      {/* Контент с разделителем */}
      <Box sx={{ flexGrow: 1, display: 'flex', overflow: 'hidden', position: 'relative' }}>
        {/* Левая панель */}
        <Box
          sx={{
            width: `${leftWidth}%`,
            display: 'flex',
            flexDirection: 'column',
            overflow: 'hidden',
            borderRight: `1px solid ${theme.palette.divider}`,
          }}
        >
          <Box sx={{ flexGrow: 1, overflow: 'auto', p: 2 }}>
            {leftContent}
          </Box>
        </Box>

        {/* Разделитель */}
        <Box
          onMouseDown={handleMouseDown}
          sx={{
            width: '4px',
            cursor: 'col-resize',
            bgcolor: isDragging ? 'primary.main' : 'divider',
            '&:hover': {
              bgcolor: 'primary.main',
            },
            transition: 'background-color 0.2s',
            position: 'relative',
            '&::before': {
              content: '""',
              position: 'absolute',
              left: '-2px',
              right: '-2px',
              top: 0,
              bottom: 0,
            },
          }}
        />

        {/* Правая панель */}
        <Box
          sx={{
            width: `${100 - leftWidth}%`,
            display: 'flex',
            flexDirection: 'column',
            overflow: 'hidden',
          }}
        >
          <Box sx={{ flexGrow: 1, overflow: 'auto', p: 2 }}>
            {rightContent}
          </Box>
        </Box>
      </Box>
    </Box>
  )
}

