import React, { useState } from 'react'
import {
  Box,
  Container,
  Typography,
  TextField,
  Button,
  Paper,
  Table,
  TableBody,
  TableCell,
  TableContainer,
  TableHead,
  TableRow,
  Chip,
  Alert,
  CircularProgress,
  Accordion,
  AccordionSummary,
  AccordionDetails,
  Grid,
  Card,
  CardContent
} from '@mui/material'
import { useQuery } from '@tanstack/react-query'
import { tracingService, TraceResult } from '../services/tracing.service'
import ExpandMoreIcon from '@mui/icons-material/ExpandMore'
import SearchIcon from '@mui/icons-material/Search'
import TimelineIcon from '@mui/icons-material/Timeline'

const TraceViewerPage: React.FC = () => {
  const [correlationId, setCorrelationId] = useState('')
  const [searchCorrelationId, setSearchCorrelationId] = useState('')

  const { data: trace, isLoading, error, refetch } = useQuery<TraceResult>({
    queryKey: ['trace', searchCorrelationId],
    queryFn: () => tracingService.getTrace(searchCorrelationId),
    enabled: !!searchCorrelationId,
    retry: false
  })

  // Функция для извлечения Correlation ID из текста (например, из лога ошибки)
  const extractCorrelationId = (text: string): string | null => {
    // Паттерн: [Correlation ID: ...]
    const pattern1 = /\[Correlation ID:\s*([^\]]+)\]/i
    const match1 = text.match(pattern1)
    if (match1) return match1[1].trim()

    // Паттерн: X-Correlation-ID: ...
    const pattern2 = /X-Correlation-ID[:\s]+([^\s,}]+)/i
    const match2 = text.match(pattern2)
    if (match2) return match2[1].trim()

    // Паттерн: correlationId: "..."
    const pattern3 = /correlationId[:\s]+["']?([^"',\s}]+)["']?/i
    const match3 = text.match(pattern3)
    if (match3) return match3[1].trim()

    // Если текст похож на Correlation ID (формат: timestamp-random)
    const pattern4 = /(\d{13,}-\w+)/i
    const match4 = text.match(pattern4)
    if (match4 && match4[1].length > 15) return match4[1].trim()

    return null
  }

  const handleSearch = () => {
    const trimmed = correlationId.trim()
    if (!trimmed) return

    // Пытаемся извлечь Correlation ID из введенного текста
    const extracted = extractCorrelationId(trimmed)
    const finalId = extracted || trimmed

    if (finalId) {
      setSearchCorrelationId(finalId)
      sessionStorage.setItem('lastCorrelationId', finalId)
    }
  }

  const handleKeyPress = (e: React.KeyboardEvent) => {
    if (e.key === 'Enter') {
      handleSearch()
    }
  }

  const handlePaste = (e: React.ClipboardEvent) => {
    const pastedText = e.clipboardData.getData('text')
    const extracted = extractCorrelationId(pastedText)
    if (extracted) {
      e.preventDefault()
      setCorrelationId(extracted)
    }
  }

  // Получаем Correlation ID из текущей сессии (если есть)
  React.useEffect(() => {
    const lastCorrelationId = sessionStorage.getItem('lastCorrelationId')
    if (lastCorrelationId && !correlationId) {
      setCorrelationId(lastCorrelationId)
      setSearchCorrelationId(lastCorrelationId)
    }
  }, [])

  return (
    <Container maxWidth="xl" sx={{ mt: 4, mb: 4 }}>
      <Box sx={{ mb: 4 }}>
        <Typography variant="h4" gutterBottom>
          <TimelineIcon sx={{ mr: 1, verticalAlign: 'middle' }} />
          Просмотр трассировки по Correlation ID
        </Typography>
        <Typography variant="body2" color="text.secondary" sx={{ mt: 1 }}>
          Введите Correlation ID для просмотра всех связанных логов от frontend до backend
        </Typography>
      </Box>

      {/* Поиск */}
      <Paper sx={{ p: 3, mb: 3 }}>
        <Box sx={{ display: 'flex', gap: 2, alignItems: 'center' }}>
          <TextField
            fullWidth
            label="Correlation ID"
            value={correlationId}
            onChange={(e) => setCorrelationId(e.target.value)}
            onKeyPress={handleKeyPress}
            onPaste={handlePaste}
            placeholder="Введите или вставьте Correlation ID (например: 1762940387217-5klb2bd или [Correlation ID: ...])"
            helperText="Можно вставить весь текст ошибки - Correlation ID будет извлечен автоматически"
          />
          <Button
            variant="contained"
            onClick={handleSearch}
            startIcon={<SearchIcon />}
            sx={{ minWidth: 150 }}
            disabled={!correlationId.trim()}
          >
            Найти
          </Button>
          <Button
            variant="outlined"
            onClick={() => {
              const lastId = sessionStorage.getItem('lastCorrelationId')
              if (lastId) {
                setCorrelationId(lastId)
                setSearchCorrelationId(lastId)
              }
            }}
            disabled={!sessionStorage.getItem('lastCorrelationId')}
          >
            Последний ID
          </Button>
        </Box>
      </Paper>

      {/* Результаты */}
      {isLoading && (
        <Box sx={{ display: 'flex', justifyContent: 'center', p: 4 }}>
          <CircularProgress />
        </Box>
      )}

      {error && (
        <Alert severity="error" sx={{ mb: 3 }}>
          Ошибка при получении трассировки: {error instanceof Error ? error.message : 'Неизвестная ошибка'}
        </Alert>
      )}

      {trace && (
        <>
          {/* Сводка */}
          <Grid container spacing={3} sx={{ mb: 3 }}>
            <Grid item xs={12} md={4}>
              <Card>
                <CardContent>
                  <Typography color="text.secondary" gutterBottom>
                    Всего записей
                  </Typography>
                  <Typography variant="h4">{trace.totalRecords}</Typography>
                </CardContent>
              </Card>
            </Grid>
            <Grid item xs={12} md={4}>
              <Card>
                <CardContent>
                  <Typography color="text.secondary" gutterBottom>
                    Уникальных пользователей
                  </Typography>
                  <Typography variant="h4">{trace.summary.uniqueUsers}</Typography>
                </CardContent>
              </Card>
            </Grid>
            <Grid item xs={12} md={4}>
              <Card>
                <CardContent>
                  <Typography color="text.secondary" gutterBottom>
                    Длительность
                  </Typography>
                  <Typography variant="h4">
                    {trace.timeRange ? `${trace.timeRange.duration.toFixed(0)} мс` : 'N/A'}
                  </Typography>
                </CardContent>
              </Card>
            </Grid>
          </Grid>

          {/* Детали */}
          <Accordion defaultExpanded>
            <AccordionSummary expandIcon={<ExpandMoreIcon />}>
              <Typography variant="h6">Детали трассировки</Typography>
            </AccordionSummary>
            <AccordionDetails>
              <Box sx={{ mb: 2 }}>
                <Typography variant="body2" color="text.secondary">
                  <strong>Correlation ID:</strong> {trace.correlationId}
                </Typography>
                {trace.timeRange && (
                  <>
                    <Typography variant="body2" color="text.secondary">
                      <strong>Начало:</strong> {new Date(trace.timeRange.start).toLocaleString('ru-RU')}
                    </Typography>
                    <Typography variant="body2" color="text.secondary">
                      <strong>Конец:</strong> {new Date(trace.timeRange.end).toLocaleString('ru-RU')}
                    </Typography>
                  </>
                )}
              </Box>

              {/* Распределение действий */}
              <Box sx={{ mb: 2 }}>
                <Typography variant="subtitle2" gutterBottom>
                  Распределение действий:
                </Typography>
                <Box sx={{ display: 'flex', flexWrap: 'wrap', gap: 1 }}>
                  {trace.summary.actions.map((action) => (
                    <Chip
                      key={action.action}
                      label={`${action.action}: ${action.count}`}
                      size="small"
                      color="primary"
                      variant="outlined"
                    />
                  ))}
                </Box>
              </Box>

              {/* Уникальные сущности */}
              <Box sx={{ mb: 2 }}>
                <Typography variant="subtitle2" gutterBottom>
                  Затронутые сущности:
                </Typography>
                <Box sx={{ display: 'flex', flexWrap: 'wrap', gap: 1 }}>
                  {trace.summary.uniqueEntities.map((entity) => (
                    <Chip key={entity} label={entity} size="small" color="secondary" variant="outlined" />
                  ))}
                </Box>
              </Box>
            </AccordionDetails>
          </Accordion>

          {/* Таблица логов */}
          <TableContainer component={Paper} sx={{ mt: 3 }}>
            <Table>
              <TableHead>
                <TableRow>
                  <TableCell>Время</TableCell>
                  <TableCell>Действие</TableCell>
                  <TableCell>Тип сущности</TableCell>
                  <TableCell>ID сущности</TableCell>
                  <TableCell>Пользователь</TableCell>
                  <TableCell>IP адрес</TableCell>
                  <TableCell>Изменения</TableCell>
                </TableRow>
              </TableHead>
              <TableBody>
                {trace.logs.length === 0 ? (
                  <TableRow>
                    <TableCell colSpan={7} align="center">
                      Нет записей
                    </TableCell>
                  </TableRow>
                ) : (
                  trace.logs.map((log) => (
                    <TableRow key={log.id}>
                      <TableCell>
                        {new Date(log.timestamp).toLocaleString('ru-RU')}
                      </TableCell>
                      <TableCell>
                        <Chip label={log.action} size="small" color="primary" />
                      </TableCell>
                      <TableCell>{log.entityType}</TableCell>
                      <TableCell>
                        {log.entityId ? (
                          <Typography variant="body2" sx={{ fontFamily: 'monospace', fontSize: '0.75rem' }}>
                            {log.entityId.substring(0, 8)}...
                          </Typography>
                        ) : (
                          '-'
                        )}
                      </TableCell>
                      <TableCell>{log.userName || log.userId}</TableCell>
                      <TableCell>{log.ipAddress || '-'}</TableCell>
                      <TableCell>
                        {log.changesJson ? (
                          <Button
                            size="small"
                            onClick={() => {
                              const changes = JSON.parse(log.changesJson!)
                              alert(JSON.stringify(changes, null, 2))
                            }}
                          >
                            Показать
                          </Button>
                        ) : (
                          '-'
                        )}
                      </TableCell>
                    </TableRow>
                  ))
                )}
              </TableBody>
            </Table>
          </TableContainer>
        </>
      )}

      {!searchCorrelationId && !isLoading && (
        <Alert severity="info" sx={{ mt: 3 }}>
          <Typography variant="subtitle2" gutterBottom>
            Как найти Correlation ID:
          </Typography>
          <ul style={{ marginTop: 8, marginBottom: 8 }}>
            <li>
              <strong>В консоли браузера:</strong> Скопируйте строку с ошибкой, содержащую{' '}
              <code>[Correlation ID: ...]</code> и вставьте в поле выше
            </li>
            <li>
              <strong>Из последней ошибки:</strong> Нажмите кнопку "Последний ID" (если доступна)
            </li>
            <li>
              <strong>В заголовке ответа:</strong> Откройте DevTools → Network → выберите запрос → Headers → Response Headers → <code>X-Correlation-ID</code>
            </li>
            <li>
              <strong>Пример:</strong> <code>1762940387217-5klb2bd</code> или вставьте весь текст ошибки
            </li>
          </ul>
          <Typography variant="body2" color="text.secondary" sx={{ mt: 1 }}>
            💡 <strong>Совет:</strong> Можно вставить весь текст ошибки из консоли - Correlation ID будет извлечен автоматически!
          </Typography>
        </Alert>
      )}
    </Container>
  )
}

export default TraceViewerPage

