import React, { useState, useRef } from 'react'
import {
  Card,
  CardContent,
  Typography,
  Stack,
  Chip,
  IconButton,
  Box,
  Avatar,
  Tooltip,
  Button,
} from '@mui/material'
// Используем нативный обработчик свайпов (без внешней библиотеки)
import { format, parseISO } from 'date-fns'
import { ru } from 'date-fns/locale'
import PersonIcon from '@mui/icons-material/Person'
import FavoriteIcon from '@mui/icons-material/Favorite'
import MonitorHeartIcon from '@mui/icons-material/MonitorHeart'
import OpenInNewIcon from '@mui/icons-material/OpenInNew'
import CheckCircleIcon from '@mui/icons-material/CheckCircle'
import WarningIcon from '@mui/icons-material/Warning'
import EventNoteIcon from '@mui/icons-material/EventNote'
import HistoryIcon from '@mui/icons-material/History'
import type { PatientDto } from '@/types/patients.types'

interface SwipeablePatientCardProps {
  patient: PatientDto
  onSwipeRight: () => void
  onSwipeLeft: () => void
  onQuickVitals: () => void
  onObservationDiary: () => void
  onObservationDiaryHistory: () => void
  onOpen: () => void
  compact?: boolean // Компактный режим для плитки
  status?: 'stable' | 'requires_examination' | null // Текущий статус пациента
}

/**
 * ⭐ РЕЖИМ ОБХОД (Ward Round Mode v4.1)
 * Карточка пациента с поддержкой свайпов
 */
export const SwipeablePatientCard: React.FC<SwipeablePatientCardProps> = ({
  patient,
  onSwipeRight,
  onSwipeLeft,
  onQuickVitals,
  onObservationDiary,
  onObservationDiaryHistory,
  onOpen,
  compact = false,
  status = null,
}) => {
  const [swipeOffset, setSwipeOffset] = useState(0)
  const [isSwiping, setIsSwiping] = useState(false)
  const cardRef = useRef<HTMLDivElement>(null)

  // Обработчики для свайпов (нативный подход)
  const handleTouchStart = (e: React.TouchEvent) => {
    const touch = e.touches[0]
    const startX = touch.clientX
    const startY = touch.clientY
    
    const handleTouchMove = (e: TouchEvent) => {
      const touch = e.touches[0]
      const deltaX = touch.clientX - startX
      const deltaY = Math.abs(touch.clientY - startY)
      
      // Если горизонтальный свайп больше вертикального, обрабатываем его
      if (Math.abs(deltaX) > deltaY) {
        setIsSwiping(true)
        setSwipeOffset(deltaX)
      }
    }
    
    const handleTouchEnd = () => {
      if (Math.abs(swipeOffset) > 100) {
        if (swipeOffset > 0) {
          onSwipeRight()
        } else {
          onSwipeLeft()
        }
      }
      setSwipeOffset(0)
      setIsSwiping(false)
      document.removeEventListener('touchmove', handleTouchMove)
      document.removeEventListener('touchend', handleTouchEnd)
    }
    
    document.addEventListener('touchmove', handleTouchMove)
    document.addEventListener('touchend', handleTouchEnd)
  }

  // Обработчики для мыши (для тестирования на десктопе)
  const handleMouseDown = (e: React.MouseEvent) => {
    const startX = e.clientX
    const startY = e.clientY
    
    const handleMouseMove = (e: MouseEvent) => {
      const deltaX = e.clientX - startX
      const deltaY = Math.abs(e.clientY - startY)
      
      if (Math.abs(deltaX) > deltaY && Math.abs(deltaX) > 10) {
        setIsSwiping(true)
        setSwipeOffset(deltaX)
      }
    }
    
    const handleMouseUp = () => {
      if (Math.abs(swipeOffset) > 100) {
        if (swipeOffset > 0) {
          onSwipeRight()
        } else {
          onSwipeLeft()
        }
      }
      setSwipeOffset(0)
      setIsSwiping(false)
      document.removeEventListener('mousemove', handleMouseMove)
      document.removeEventListener('mouseup', handleMouseUp)
    }
    
    document.addEventListener('mousemove', handleMouseMove)
    document.addEventListener('mouseup', handleMouseUp)
  }

  const handlers = {
    onTouchStart: handleTouchStart,
    onMouseDown: handleMouseDown,
  }

  const getSwipeColor = () => {
    if (swipeOffset > 50) return 'success.main' // Свайп вправо (стабилен)
    if (swipeOffset < -50) return 'warning.main' // Свайп влево (требуется осмотр)
    return 'background.paper'
  }

  const getSwipeIcon = () => {
    if (swipeOffset > 50) return <CheckCircleIcon sx={{ fontSize: 40, color: 'success.main' }} />
    if (swipeOffset < -50) return <WarningIcon sx={{ fontSize: 40, color: 'warning.main' }} />
    return null
  }

  const getSwipeText = () => {
    if (swipeOffset > 50) return 'Стабилен'
    if (swipeOffset < -50) return 'Требуется осмотр'
    return ''
  }

  return (
    <Box
      ref={cardRef}
      sx={{
        position: 'relative',
        overflow: 'visible',
      }}
    >
      {/* Фоновый индикатор свайпа */}
      {(isSwiping || Math.abs(swipeOffset) > 10) && (
        <Box
          sx={{
            position: 'absolute',
            top: 0,
            left: 0,
            right: 0,
            bottom: 0,
            display: 'flex',
            alignItems: 'center',
            justifyContent: swipeOffset > 0 ? 'flex-start' : 'flex-end',
            px: 3,
            zIndex: 0,
            bgcolor: getSwipeColor(),
            opacity: Math.min(Math.abs(swipeOffset) / 150, 0.3),
            borderRadius: 2,
          }}
        >
          {getSwipeIcon()}
          {Math.abs(swipeOffset) > 50 && (
            <Typography
              variant="h6"
              fontWeight="bold"
              color={swipeOffset > 0 ? 'success.main' : 'warning.main'}
              sx={{ ml: swipeOffset > 0 ? 2 : 0, mr: swipeOffset < 0 ? 2 : 0 }}
            >
              {getSwipeText()}
            </Typography>
          )}
        </Box>
      )}

      {/* Карточка пациента */}
      <Card
        {...handlers}
        sx={{
          position: 'relative',
          zIndex: 1,
          transform: `translateX(${swipeOffset}px)`,
          transition: isSwiping ? 'none' : 'transform 0.3s ease-out',
          cursor: 'grab',
          height: compact ? '100%' : 'auto',
          display: compact ? 'flex' : 'block',
          flexDirection: compact ? 'column' : 'row',
          '&:active': {
            cursor: 'grabbing',
          },
          '&:hover': {
            boxShadow: 4,
          },
        }}
      >
        <CardContent sx={{ width: '100%', display: 'flex', flexDirection: compact ? 'column' : 'row', flexGrow: 1 }}>
          {compact ? (
            /* Компактный режим для плитки */
            <Stack spacing={1.5} sx={{ width: '100%', flexGrow: 1 }}>
              <Stack direction="row" spacing={1} alignItems="center" justifyContent="space-between">
                <Avatar sx={{ bgcolor: 'primary.main', width: 40, height: 40 }}>
                  <PersonIcon />
                </Avatar>
                <Stack direction="row" spacing={0.5}>
                  <Tooltip title="Дневник">
                    <IconButton
                      color="primary"
                      size="small"
                      onClick={(e) => {
                        e.stopPropagation()
                        onObservationDiary()
                      }}
                    >
                      <EventNoteIcon fontSize="small" />
                    </IconButton>
                  </Tooltip>
                  <Tooltip title="История">
                    <IconButton
                      color="primary"
                      size="small"
                      onClick={(e) => {
                        e.stopPropagation()
                        onObservationDiaryHistory()
                      }}
                    >
                      <HistoryIcon fontSize="small" />
                    </IconButton>
                  </Tooltip>
                  <Tooltip title="Показатели">
                    <IconButton
                      color="primary"
                      size="small"
                      onClick={(e) => {
                        e.stopPropagation()
                        onQuickVitals()
                      }}
                    >
                      <MonitorHeartIcon fontSize="small" />
                    </IconButton>
                  </Tooltip>
                </Stack>
              </Stack>

              <Box>
                <Typography variant="subtitle1" fontWeight="bold" noWrap sx={{ mb: 0.5 }}>
                  {patient.lastName} {patient.firstName}
                </Typography>
                {patient.middleName && (
                  <Typography variant="body2" color="text.secondary" noWrap sx={{ mb: 0.5 }}>
                    {patient.middleName}
                  </Typography>
                )}
                <Stack direction="row" spacing={0.5} flexWrap="wrap">
                  {patient.dateOfBirth && (
                    <Chip
                      label={`${new Date().getFullYear() - new Date(patient.dateOfBirth).getFullYear()} лет`}
                      size="small"
                      variant="outlined"
                      sx={{ fontSize: '0.7rem', height: 20 }}
                    />
                  )}
                  {patient.gender !== undefined && (
                    <Chip
                      label={patient.gender === 0 ? 'М' : 'Ж'}
                      size="small"
                      variant="outlined"
                      sx={{ fontSize: '0.7rem', height: 20 }}
                    />
                  )}
                  {status === 'stable' && (
                    <Chip
                      icon={<CheckCircleIcon />}
                      label="Стабилен"
                      size="small"
                      color="success"
                      variant="filled"
                      sx={{ fontSize: '0.7rem', height: 20 }}
                    />
                  )}
                  {status === 'requires_examination' && (
                    <Chip
                      icon={<WarningIcon />}
                      label="Требуется осмотр"
                      size="small"
                      color="warning"
                      variant="filled"
                      sx={{ fontSize: '0.7rem', height: 20 }}
                    />
                  )}
                </Stack>
              </Box>

              <Box sx={{ mt: 'auto', pt: 1 }}>
                <Button
                  fullWidth
                  size="small"
                  variant="outlined"
                  startIcon={<OpenInNewIcon />}
                  onClick={(e) => {
                    e.stopPropagation()
                    onOpen()
                  }}
                >
                  Открыть карточку
                </Button>
              </Box>
            </Stack>
          ) : (
            /* Полный режим для списка */
            <Stack direction="row" spacing={2} alignItems="center" sx={{ width: '100%' }}>
              {/* Аватар */}
              <Avatar sx={{ bgcolor: 'primary.main', width: 56, height: 56 }}>
                <PersonIcon />
              </Avatar>

              {/* Информация о пациенте */}
              <Box sx={{ flexGrow: 1, minWidth: 0 }}>
                <Stack direction="row" spacing={1} alignItems="center" sx={{ mb: 0.5 }}>
                  <Typography variant="h6" noWrap>
                    {patient.lastName} {patient.firstName} {patient.middleName}
                  </Typography>
                  {patient.dateOfBirth && (
                    <Chip
                      label={`${new Date().getFullYear() - new Date(patient.dateOfBirth).getFullYear()} лет`}
                      size="small"
                      variant="outlined"
                    />
                  )}
                </Stack>

                <Stack direction="row" spacing={1} flexWrap="wrap">
                  {patient.gender !== undefined && (
                    <Chip
                      label={patient.gender === 0 ? 'М' : 'Ж'}
                      size="small"
                      variant="outlined"
                    />
                  )}
                  {patient.bloodType && (
                    <Chip
                      label={`Группа крови: ${patient.bloodType}`}
                      size="small"
                      variant="outlined"
                    />
                  )}
                  {status === 'stable' && (
                    <Chip
                      icon={<CheckCircleIcon />}
                      label="Стабилен"
                      size="small"
                      color="success"
                      variant="filled"
                    />
                  )}
                  {status === 'requires_examination' && (
                    <Chip
                      icon={<WarningIcon />}
                      label="Требуется осмотр"
                      size="small"
                      color="warning"
                      variant="filled"
                    />
                  )}
                </Stack>

                {/* Подсказка для свайпов */}
                <Typography variant="caption" color="text.secondary" sx={{ mt: 1, display: 'block' }}>
                  ← Требуется осмотр | Стабилен →
                </Typography>
              </Box>

              {/* Действия */}
              <Stack direction="column" spacing={1}>
                <Tooltip title="Новый дневник наблюдения">
                  <IconButton
                    color="primary"
                    size="small"
                    onClick={(e) => {
                      e.stopPropagation()
                      onObservationDiary()
                    }}
                  >
                    <EventNoteIcon />
                  </IconButton>
                </Tooltip>
                <Tooltip title="История дневников">
                  <IconButton
                    color="primary"
                    size="small"
                    onClick={(e) => {
                      e.stopPropagation()
                      onObservationDiaryHistory()
                    }}
                  >
                    <HistoryIcon />
                  </IconButton>
                </Tooltip>
                <Tooltip title="Быстрый ввод показателей">
                  <IconButton
                    color="primary"
                    size="small"
                    onClick={(e) => {
                      e.stopPropagation()
                      onQuickVitals()
                    }}
                  >
                    <MonitorHeartIcon />
                  </IconButton>
                </Tooltip>
                <Tooltip title="Открыть карточку">
                  <IconButton
                    color="primary"
                    size="small"
                    onClick={(e) => {
                      e.stopPropagation()
                      onOpen()
                    }}
                  >
                    <OpenInNewIcon />
                  </IconButton>
                </Tooltip>
              </Stack>
            </Stack>
          )}
        </CardContent>
      </Card>
    </Box>
  )
}

