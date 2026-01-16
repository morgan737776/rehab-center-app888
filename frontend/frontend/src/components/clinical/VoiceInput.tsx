import React, { useState, useEffect, useRef } from 'react'
import { IconButton, Tooltip, Badge, CircularProgress, Alert, Chip, Box, Typography } from '@mui/material'
import { Mic as MicIcon, MicOff as MicOffIcon, Stop as StopIcon } from '@mui/icons-material'

/**
 * Компонент голосового ввода (Voice-to-Text) через Web Speech API
 * Позволяет врачам наговаривать текст в микрофон, система переводит в текст
 */

interface VoiceInputProps {
  onTranscript: (text: string) => void
  onError?: (error: string) => void
  language?: string // Язык распознавания (по умолчанию 'ru-RU')
  disabled?: boolean
  continuous?: boolean // Непрерывное распознавание
  interimResults?: boolean // Показывать промежуточные результаты
  autoStart?: boolean // Автоматически начинать при монтировании
}

/**
 * Компонент для голосового ввода через Web Speech API
 */
export const VoiceInput: React.FC<VoiceInputProps> = ({
  onTranscript,
  onError,
  language = 'ru-RU',
  disabled = false,
  continuous = true,
  interimResults = true,
  autoStart = false,
}) => {
  const [isListening, setIsListening] = useState(false)
  const [isSupported, setIsSupported] = useState(false)
  const [transcript, setTranscript] = useState('')
  const [interimTranscript, setInterimTranscript] = useState('')
  const [error, setError] = useState<string | null>(null)
  const recognitionRef = useRef<SpeechRecognition | null>(null)

  // Проверяем поддержку Web Speech API
  useEffect(() => {
    const SpeechRecognition = 
      (window as any).SpeechRecognition || 
      (window as any).webkitSpeechRecognition

    if (!SpeechRecognition) {
      setIsSupported(false)
      setError('Голосовой ввод не поддерживается в вашем браузере. Используйте Chrome или Edge.')
      return
    }

    setIsSupported(true)

    // Создаем экземпляр распознавания речи
    const recognition = new SpeechRecognition()
    recognition.lang = language
    recognition.continuous = continuous
    recognition.interimResults = interimResults

    // Обработка результатов распознавания
    recognition.onresult = (event: SpeechRecognitionEvent) => {
      let finalTranscript = ''
      let interim = ''

      for (let i = event.resultIndex; i < event.results.length; i++) {
        const transcript = event.results[i][0].transcript
        
        if (event.results[i].isFinal) {
          finalTranscript += transcript + ' '
        } else {
          interim += transcript
        }
      }

      if (finalTranscript) {
        setTranscript(prev => prev + finalTranscript)
        onTranscript(finalTranscript.trim())
      }

      if (interim && interimResults) {
        setInterimTranscript(interim)
      } else {
        setInterimTranscript('')
      }
    }

    // Обработка ошибок
    recognition.onerror = (event: SpeechRecognitionErrorEvent) => {
      console.error('Speech recognition error:', event.error)
      
      let errorMessage = 'Ошибка распознавания речи'
      
      switch (event.error) {
        case 'no-speech':
          errorMessage = 'Речь не обнаружена. Попробуйте говорить громче.'
          break
        case 'audio-capture':
          errorMessage = 'Не удалось получить доступ к микрофону. Проверьте настройки браузера.'
          break
        case 'not-allowed':
          errorMessage = 'Доступ к микрофону запрещен. Разрешите использование микрофона в настройках браузера.'
          break
        case 'aborted':
          errorMessage = 'Распознавание речи прервано.'
          break
        case 'network':
          errorMessage = 'Ошибка сети. Проверьте подключение к интернету.'
          break
        default:
          errorMessage = `Ошибка: ${event.error}`
      }
      
      setError(errorMessage)
      setIsListening(false)
      
      if (onError) {
        onError(errorMessage)
      }
    }

    // Обработка окончания распознавания
    recognition.onend = () => {
      setIsListening(false)
      
      // Если включено непрерывное распознавание и мы не остановили вручную, перезапускаем
      if (continuous && isListening) {
        try {
          recognition.start()
        } catch (e) {
          console.error('Failed to restart recognition:', e)
        }
      }
    }

    // Обработка начала распознавания
    recognition.onstart = () => {
      setIsListening(true)
      setError(null)
    }

    recognitionRef.current = recognition

    // Автоматический запуск при монтировании, если включено
    if (autoStart && !disabled) {
      try {
        recognition.start()
      } catch (e) {
        console.error('Failed to start recognition:', e)
      }
    }

    // Очистка при размонтировании
    return () => {
      if (recognitionRef.current && isListening) {
        try {
          recognitionRef.current.stop()
        } catch (e) {
          // Игнорируем ошибки при остановке
        }
      }
    }
  }, [language, continuous, interimResults, onTranscript, onError, autoStart, disabled, isListening])

  const handleToggleListening = () => {
    if (!recognitionRef.current || !isSupported) return

    try {
      if (isListening) {
        recognitionRef.current.stop()
        setIsListening(false)
      } else {
        recognitionRef.current.start()
        setIsListening(true)
        setError(null)
      }
    } catch (error: any) {
      console.error('Error toggling recognition:', error)
      setError(error.message || 'Ошибка при запуске/остановке распознавания')
      
      if (onError) {
        onError(error.message || 'Ошибка при запуске/остановке распознавания')
      }
    }
  }

  const handleStop = () => {
    if (recognitionRef.current && isListening) {
      try {
        recognitionRef.current.stop()
        setIsListening(false)
      } catch (e) {
        console.error('Error stopping recognition:', e)
      }
    }
  }

  const handleClear = () => {
    setTranscript('')
    setInterimTranscript('')
    onTranscript('')
  }

  if (!isSupported) {
    return (
      <Alert severity="warning" sx={{ mb: 2 }}>
        {error || 'Голосовой ввод не поддерживается в вашем браузере. Используйте Chrome или Edge.'}
      </Alert>
    )
  }

  return (
    <Box sx={{ mb: 2 }}>
      <Box sx={{ display: 'flex', alignItems: 'center', gap: 1, flexWrap: 'wrap', mb: 1 }}>
        <Tooltip 
          title={
            isListening 
              ? 'Остановить запись (нажмите еще раз)' 
              : 'Начать голосовой ввод (нажмите и говорите)'
          }
          placement="top"
        >
          <Badge 
            badgeContent={isListening ? <CircularProgress size={10} color="error" /> : 0}
            color="error"
            overlap="circular"
          >
            <IconButton
              color={isListening ? 'error' : 'default'}
              onClick={handleToggleListening}
              disabled={disabled}
              size="small"
              sx={{
                bgcolor: isListening ? 'error.light' : 'background.paper',
                '&:hover': {
                  bgcolor: isListening ? 'error.dark' : 'action.hover',
                },
              }}
            >
              {isListening ? <StopIcon /> : <MicIcon />}
            </IconButton>
          </Badge>
        </Tooltip>

        {transcript && (
          <Tooltip title="Очистить текст">
            <Chip
              label={`${transcript.split(' ').length} слов`}
              size="small"
              onDelete={handleClear}
              variant="outlined"
            />
          </Tooltip>
        )}

        {isListening && (
          <Chip
            icon={<MicIcon />}
            label="Запись..."
            color="error"
            size="small"
            variant="filled"
          />
        )}
      </Box>

      {error && (
        <Alert severity="error" sx={{ mb: 1 }} onClose={() => setError(null)}>
          {error}
        </Alert>
      )}

      {interimTranscript && interimResults && (
        <Alert severity="info" sx={{ mb: 1, fontStyle: 'italic' }}>
          Распознается: {interimTranscript}
        </Alert>
      )}

      {transcript && (
        <Box
          sx={{
            p: 1.5,
            borderRadius: 1,
            border: '1px solid',
            borderColor: 'divider',
            bgcolor: 'background.default',
            maxHeight: 150,
            overflow: 'auto',
          }}
        >
          <Typography variant="body2" color="text.secondary">
            {transcript}
          </Typography>
        </Box>
      )}
    </Box>
  )
}

// Добавляем типы для TypeScript
declare global {
  interface Window {
    SpeechRecognition: typeof SpeechRecognition
    webkitSpeechRecognition: typeof SpeechRecognition
  }
}

interface SpeechRecognition extends EventTarget {
  lang: string
  continuous: boolean
  interimResults: boolean
  start(): void
  stop(): void
  abort(): void
  onresult: ((event: SpeechRecognitionEvent) => void) | null
  onerror: ((event: SpeechRecognitionErrorEvent) => void) | null
  onend: (() => void) | null
  onstart: (() => void) | null
}

interface SpeechRecognitionEvent {
  resultIndex: number
  results: SpeechRecognitionResultList
}

interface SpeechRecognitionResultList {
  length: number
  item(index: number): SpeechRecognitionResult
  [index: number]: SpeechRecognitionResult
}

interface SpeechRecognitionResult {
  length: number
  item(index: number): SpeechRecognitionAlternative
  [index: number]: SpeechRecognitionAlternative
  isFinal: boolean
}

interface SpeechRecognitionAlternative {
  transcript: string
  confidence: number
}

interface SpeechRecognitionErrorEvent extends Event {
  error: string
  message?: string
}

