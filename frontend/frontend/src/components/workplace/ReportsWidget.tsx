import React, { useState } from 'react'
import {
  Paper,
  Typography,
  Box,
  Stack,
  Button,
  alpha,
  useTheme,
  Dialog,
  DialogTitle,
  DialogContent,
  DialogActions,
  TextField,
  MenuItem,
  Select,
  FormControl,
  InputLabel,
  Chip,
  Alert,
  CircularProgress,
} from '@mui/material'
import { useMutation } from '@tanstack/react-query'
import FileDownloadIcon from '@mui/icons-material/FileDownload'
import AssessmentIcon from '@mui/icons-material/Assessment'
import { useNavigate } from 'react-router-dom'
import { format, startOfMonth, endOfMonth, startOfWeek, endOfWeek, subMonths } from 'date-fns'
import { ru } from 'date-fns/locale'
import { api } from '@/services/api'
import { useAuthStore } from '@/stores/authStore'
import { toast } from '@/utils/toast'

type ReportType = 'work' | 'patients' | 'documents' | 'appointments'
type ReportFormat = 'pdf' | 'excel' | 'word'
type ReportPeriod = 'week' | 'month' | 'quarter' | 'year' | 'custom'

interface ReportConfig {
  type: ReportType
  format: ReportFormat
  period: ReportPeriod
  dateFrom?: string
  dateTo?: string
}

export const ReportsWidget = () => {
  const navigate = useNavigate()
  const theme = useTheme()
  const { user } = useAuthStore()
  const [dialogOpen, setDialogOpen] = useState(false)
  const [reportConfig, setReportConfig] = useState<ReportConfig>({
    type: 'work',
    format: 'pdf',
    period: 'month',
  })

  const generateReportMutation = useMutation({
    mutationFn: async (config: ReportConfig) => {
      const params: any = {
        type: config.type,
        format: config.format,
        period: config.period,
      }

      if (config.period === 'custom') {
        params.dateFrom = config.dateFrom
        params.dateTo = config.dateTo
      } else {
        // Автоматически вычисляем даты для периода
        const now = new Date()
        let start: Date, end: Date

        switch (config.period) {
          case 'week':
            start = startOfWeek(now, { weekStartsOn: 1 })
            end = endOfWeek(now, { weekStartsOn: 1 })
            break
          case 'month':
            start = startOfMonth(now)
            end = endOfMonth(now)
            break
          case 'quarter': {
            const quarter = Math.floor(now.getMonth() / 3)
            start = new Date(now.getFullYear(), quarter * 3, 1)
            end = new Date(now.getFullYear(), (quarter + 1) * 3, 0, 23, 59, 59)
            break
          }
          case 'year':
            start = new Date(now.getFullYear(), 0, 1)
            end = new Date(now.getFullYear(), 11, 31, 23, 59, 59)
            break
          default:
            start = startOfMonth(now)
            end = endOfMonth(now)
        }

        params.dateFrom = start.toISOString()
        params.dateTo = end.toISOString()
      }

      const response = await api.post('/reports/generate', params, {
        responseType: 'blob',
      })

      // Создаем ссылку для скачивания
      const url = window.URL.createObjectURL(new Blob([response.data]))
      const link = document.createElement('a')
      link.href = url
      const extension = config.format === 'pdf' ? 'pdf' : config.format === 'excel' ? 'xlsx' : 'docx'
      link.setAttribute('download', `report_${config.type}_${format(new Date(), 'yyyy-MM-dd')}.${extension}`)
      document.body.appendChild(link)
      link.click()
      link.remove()
      window.URL.revokeObjectURL(url)
    },
    onSuccess: () => {
      toast.success('Отчет успешно сгенерирован и загружен')
      setDialogOpen(false)
    },
    onError: (error: any) => {
      if (error.response?.status === 404) {
        toast.warning('Endpoint генерации отчетов не доступен. Используйте экспорт через страницу аналитики.')
      } else {
        toast.error('Ошибка при генерации отчета')
      }
    },
  })

  const handleGenerate = () => {
    generateReportMutation.mutate(reportConfig)
  }

  const quickReports = [
    {
      label: 'Отчет о работе',
      type: 'work' as ReportType,
      description: 'Статистика приемов и документов',
    },
    {
      label: 'По пациентам',
      type: 'patients' as ReportType,
      description: 'Список пациентов и их статусы',
    },
    {
      label: 'Документы',
      type: 'documents' as ReportType,
      description: 'Список созданных документов',
    },
  ]

  return (
    <>
      <Paper
        elevation={2}
        sx={{
          p: 2.5,
          height: '100%',
          borderRadius: 2,
          background: `linear-gradient(135deg, ${alpha(theme.palette.secondary.main, 0.05)} 0%, ${alpha(
            theme.palette.background.paper,
            1
          )} 100%)`,
        }}
      >
        <Stack direction="row" alignItems="center" spacing={1} sx={{ mb: 2 }}>
          <AssessmentIcon color="secondary" />
          <Typography variant="h6" fontWeight={700}>
            Экспорт и отчеты
          </Typography>
        </Stack>

        <Stack spacing={1.5}>
          {quickReports.map((report) => (
            <Button
              key={report.type}
              variant="outlined"
              fullWidth
              startIcon={<FileDownloadIcon />}
              onClick={() => {
                setReportConfig({ ...reportConfig, type: report.type })
                setDialogOpen(true)
              }}
              sx={{
                justifyContent: 'flex-start',
                textAlign: 'left',
                py: 1.5,
              }}
            >
              <Box sx={{ flex: 1, textAlign: 'left' }}>
                <Typography variant="body2" fontWeight={500}>
                  {report.label}
                </Typography>
                <Typography variant="caption" color="text.secondary">
                  {report.description}
                </Typography>
              </Box>
            </Button>
          ))}
        </Stack>

        <Button
          fullWidth
          variant="contained"
          color="secondary"
          startIcon={<AssessmentIcon />}
          onClick={() => navigate('/reports-analytics')}
          sx={{ mt: 2 }}
        >
          Расширенная аналитика
        </Button>
      </Paper>

      {/* Диалог генерации отчета */}
      <Dialog open={dialogOpen} onClose={() => setDialogOpen(false)} maxWidth="sm" fullWidth>
        <DialogTitle>Создать отчет</DialogTitle>
        <DialogContent>
          <Stack spacing={2} sx={{ mt: 1 }}>
            <FormControl fullWidth>
              <InputLabel>Тип отчета</InputLabel>
              <Select
                value={reportConfig.type}
                onChange={(e) => setReportConfig({ ...reportConfig, type: e.target.value as ReportType })}
                label="Тип отчета"
              >
                <MenuItem value="work">Отчет о работе</MenuItem>
                <MenuItem value="patients">По пациентам</MenuItem>
                <MenuItem value="documents">Документы</MenuItem>
                <MenuItem value="appointments">Приемы</MenuItem>
              </Select>
            </FormControl>

            <FormControl fullWidth>
              <InputLabel>Формат</InputLabel>
              <Select
                value={reportConfig.format}
                onChange={(e) => setReportConfig({ ...reportConfig, format: e.target.value as ReportFormat })}
                label="Формат"
              >
                <MenuItem value="pdf">PDF</MenuItem>
                <MenuItem value="excel">Excel</MenuItem>
                <MenuItem value="word">Word</MenuItem>
              </Select>
            </FormControl>

            <FormControl fullWidth>
              <InputLabel>Период</InputLabel>
              <Select
                value={reportConfig.period}
                onChange={(e) => setReportConfig({ ...reportConfig, period: e.target.value as ReportPeriod })}
                label="Период"
              >
                <MenuItem value="week">Неделя</MenuItem>
                <MenuItem value="month">Месяц</MenuItem>
                <MenuItem value="quarter">Квартал</MenuItem>
                <MenuItem value="year">Год</MenuItem>
                <MenuItem value="custom">Произвольный период</MenuItem>
              </Select>
            </FormControl>

            {reportConfig.period === 'custom' && (
              <>
                <TextField
                  fullWidth
                  label="Дата начала"
                  type="date"
                  value={reportConfig.dateFrom || ''}
                  onChange={(e) => setReportConfig({ ...reportConfig, dateFrom: e.target.value })}
                  InputLabelProps={{ shrink: true }}
                />
                <TextField
                  fullWidth
                  label="Дата окончания"
                  type="date"
                  value={reportConfig.dateTo || ''}
                  onChange={(e) => setReportConfig({ ...reportConfig, dateTo: e.target.value })}
                  InputLabelProps={{ shrink: true }}
                />
              </>
            )}
          </Stack>
        </DialogContent>
        <DialogActions>
          <Button onClick={() => setDialogOpen(false)}>Отмена</Button>
          <Button
            variant="contained"
            onClick={handleGenerate}
            disabled={generateReportMutation.isPending || (reportConfig.period === 'custom' && (!reportConfig.dateFrom || !reportConfig.dateTo))}
            startIcon={generateReportMutation.isPending ? <CircularProgress size={16} /> : <FileDownloadIcon />}
          >
            Создать отчет
          </Button>
        </DialogActions>
      </Dialog>
    </>
  )
}

