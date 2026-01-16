import React, { useRef, useEffect, useState } from 'react'
import { Box, Button, Paper, Typography, Alert } from '@mui/material'
import ClearIcon from '@mui/icons-material/Clear'
import CheckIcon from '@mui/icons-material/Check'

interface SignatureCanvasProps {
  width?: number
  height?: number
  onSignatureChange?: (signatureData: string) => void
  value?: string
  label?: string
  required?: boolean
}

/**
 * Компонент для создания подписи на canvas
 */
export const SignatureCanvas: React.FC<SignatureCanvasProps> = ({
  width = 400,
  height = 200,
  onSignatureChange,
  value,
  label = 'Подпись',
  required = false,
}) => {
  const canvasRef = useRef<HTMLCanvasElement>(null)
  const [isDrawing, setIsDrawing] = useState(false)
  const [hasSignature, setHasSignature] = useState(false)

  useEffect(() => {
    const canvas = canvasRef.current
    if (!canvas) return

    const ctx = canvas.getContext('2d')
    if (!ctx) return

    // Настройка canvas
    canvas.width = width
    canvas.height = height
    ctx.strokeStyle = '#000'
    ctx.lineWidth = 2
    ctx.lineCap = 'round'
    ctx.lineJoin = 'round'

    // Загрузка существующей подписи
    if (value) {
      const img = new Image()
      img.onload = () => {
        ctx.drawImage(img, 0, 0, width, height)
        setHasSignature(true)
      }
      img.src = value
    }
  }, [width, height, value])

  const startDrawing = (e: React.MouseEvent<HTMLCanvasElement> | React.TouchEvent<HTMLCanvasElement>) => {
    const canvas = canvasRef.current
    if (!canvas) return

    const ctx = canvas.getContext('2d')
    if (!ctx) return

    setIsDrawing(true)

    const rect = canvas.getBoundingClientRect()
    const x = 'touches' in e 
      ? e.touches[0].clientX - rect.left
      : e.clientX - rect.left
    const y = 'touches' in e
      ? e.touches[0].clientY - rect.top
      : e.clientY - rect.top

    ctx.beginPath()
    ctx.moveTo(x, y)
  }

  const draw = (e: React.MouseEvent<HTMLCanvasElement> | React.TouchEvent<HTMLCanvasElement>) => {
    if (!isDrawing) return

    const canvas = canvasRef.current
    if (!canvas) return

    const ctx = canvas.getContext('2d')
    if (!ctx) return

    const rect = canvas.getBoundingClientRect()
    const x = 'touches' in e
      ? e.touches[0].clientX - rect.left
      : e.clientX - rect.left
    const y = 'touches' in e
      ? e.touches[0].clientY - rect.top
      : e.clientY - rect.top

    ctx.lineTo(x, y)
    ctx.stroke()

    setHasSignature(true)
    
    // Сохраняем подпись в base64
    if (onSignatureChange) {
      const signatureData = canvas.toDataURL('image/png')
      onSignatureChange(signatureData)
    }
  }

  const stopDrawing = () => {
    setIsDrawing(false)
  }

  const clear = () => {
    const canvas = canvasRef.current
    if (!canvas) return

    const ctx = canvas.getContext('2d')
    if (!ctx) return

    ctx.clearRect(0, 0, width, height)
    setHasSignature(false)
    
    if (onSignatureChange) {
      onSignatureChange('')
    }
  }

  return (
    <Box>
      <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', mb: 1 }}>
        <Typography variant="subtitle2">
          {label}
          {required && <span style={{ color: 'red' }}> *</span>}
        </Typography>
        {hasSignature && (
          <Button
            size="small"
            startIcon={<ClearIcon />}
            onClick={clear}
            color="error"
          >
            Очистить
          </Button>
        )}
      </Box>

      <Paper
        variant="outlined"
        sx={{
          p: 1,
          border: `2px dashed ${hasSignature ? 'success.main' : 'divider'}`,
          backgroundColor: '#fafafa',
        }}
      >
        <canvas
          ref={canvasRef}
          onMouseDown={startDrawing}
          onMouseMove={draw}
          onMouseUp={stopDrawing}
          onMouseLeave={stopDrawing}
          onTouchStart={startDrawing}
          onTouchMove={draw}
          onTouchEnd={stopDrawing}
          style={{
            cursor: 'crosshair',
            display: 'block',
            width: '100%',
            height: 'auto',
            border: '1px solid #ddd',
            borderRadius: 4,
          }}
        />
      </Paper>

      {!hasSignature && required && (
        <Alert severity="info" sx={{ mt: 1 }}>
          Нарисуйте подпись на canvas выше
        </Alert>
      )}

      {hasSignature && (
        <Box sx={{ mt: 1, display: 'flex', alignItems: 'center', gap: 1, color: 'success.main' }}>
          <CheckIcon fontSize="small" />
          <Typography variant="caption">Подпись сохранена</Typography>
        </Box>
      )}
    </Box>
  )
}






