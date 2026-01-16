import React, { useState, useEffect } from 'react'
import {
  Paper,
  Box,
  Avatar,
  Typography,
  IconButton,
  Button,
  Stack,
  alpha,
  useTheme,
  Slide,
} from '@mui/material'
import CloseIcon from '@mui/icons-material/Close'
import ReplyIcon from '@mui/icons-material/Reply'
import PersonIcon from '@mui/icons-material/Person'
import { useNavigate } from 'react-router-dom'

interface IncomingMessageToastProps {
  open: boolean
  message: {
    id: string
    content: string
    senderId: string
    senderName: string
    senderAvatar?: string
    conversationId: string
  }
  onClose: () => void
  onReply: () => void
}

// Простой звук уведомления (короткий beep)
const playNotificationSound = () => {
  try {
    // Создаем простой звук через Web Audio API
    const audioContext = new (window.AudioContext || (window as any).webkitAudioContext)()
    const oscillator = audioContext.createOscillator()
    const gainNode = audioContext.createGain()

    oscillator.connect(gainNode)
    gainNode.connect(audioContext.destination)

    oscillator.frequency.value = 800 // Частота в Гц
    oscillator.type = 'sine'

    gainNode.gain.setValueAtTime(0.3, audioContext.currentTime)
    gainNode.gain.exponentialRampToValueAtTime(0.01, audioContext.currentTime + 0.2)

    oscillator.start(audioContext.currentTime)
    oscillator.stop(audioContext.currentTime + 0.2)
  } catch (error) {
    console.warn('Failed to play notification sound:', error)
  }
}

export const IncomingMessageToast: React.FC<IncomingMessageToastProps> = ({
  open,
  message,
  onClose,
  onReply,
}) => {
  const navigate = useNavigate()
  const theme = useTheme()
  const [isVisible, setIsVisible] = useState(false)

  useEffect(() => {
    if (open) {
      setIsVisible(true)
      // Воспроизводим звук только один раз при открытии
      playNotificationSound()
    }
  }, [open])

  const handleReply = () => {
    onReply()
    navigate(`/messages?conversation=${message.conversationId}`)
    onClose()
  }

  const handleClose = () => {
    setIsVisible(false)
    setTimeout(() => {
      onClose()
    }, 300) // Ждем завершения анимации
  }

  if (!open && !isVisible) return null

  // Обрезаем текст сообщения до 100 символов
  const truncatedContent =
    message.content.length > 100 ? `${message.content.substring(0, 100)}...` : message.content

  return (
    <Slide direction="up" in={isVisible} mountOnEnter unmountOnExit>
      <Paper
        elevation={8}
        sx={{
          position: 'fixed',
          bottom: 24,
          right: 24,
          width: { xs: 'calc(100% - 48px)', sm: 380 },
          maxWidth: 380,
          zIndex: 9999, // Очень высокий z-index, чтобы быть поверх всего
          borderRadius: 3,
          overflow: 'hidden',
          background: `linear-gradient(135deg, ${theme.palette.background.paper} 0%, ${alpha(
            theme.palette.primary.main,
            0.05
          )} 100%)`,
          border: `1px solid ${alpha(theme.palette.primary.main, 0.2)}`,
          boxShadow: `0 8px 32px ${alpha(theme.palette.common.black, 0.15)}`,
          animation: 'slideInUp 0.3s ease-out',
          '@keyframes slideInUp': {
            from: {
              transform: 'translateY(100%)',
              opacity: 0,
            },
            to: {
              transform: 'translateY(0)',
              opacity: 1,
            },
          },
        }}
      >
        <Box sx={{ p: 2 }}>
          <Stack direction="row" spacing={2} alignItems="flex-start">
            <Avatar
              src={message.senderAvatar}
              sx={{
                width: 48,
                height: 48,
                bgcolor: theme.palette.primary.main,
                boxShadow: `0 4px 12px ${alpha(theme.palette.primary.main, 0.3)}`,
              }}
            >
              {message.senderName?.[0]?.toUpperCase() || <PersonIcon />}
            </Avatar>

            <Box sx={{ flex: 1, minWidth: 0 }}>
              <Typography
                variant="subtitle2"
                fontWeight={600}
                sx={{
                  mb: 0.5,
                  color: theme.palette.text.primary,
                  overflow: 'hidden',
                  textOverflow: 'ellipsis',
                  whiteSpace: 'nowrap',
                }}
              >
                {message.senderName}
              </Typography>
              <Typography
                variant="body2"
                sx={{
                  color: theme.palette.text.secondary,
                  mb: 1.5,
                  lineHeight: 1.4,
                  display: '-webkit-box',
                  WebkitLineClamp: 2,
                  WebkitBoxOrient: 'vertical',
                  overflow: 'hidden',
                }}
              >
                {truncatedContent}
              </Typography>

              <Stack direction="row" spacing={1}>
                <Button
                  variant="contained"
                  size="small"
                  startIcon={<ReplyIcon />}
                  onClick={handleReply}
                  sx={{
                    borderRadius: 2,
                    textTransform: 'none',
                    fontWeight: 600,
                    px: 2,
                  }}
                >
                  Ответить
                </Button>
                <IconButton
                  size="small"
                  onClick={handleClose}
                  sx={{
                    color: theme.palette.text.secondary,
                    '&:hover': {
                      backgroundColor: alpha(theme.palette.error.main, 0.1),
                      color: theme.palette.error.main,
                    },
                  }}
                >
                  <CloseIcon fontSize="small" />
                </IconButton>
              </Stack>
            </Box>
          </Stack>
        </Box>
      </Paper>
    </Slide>
  )
}

