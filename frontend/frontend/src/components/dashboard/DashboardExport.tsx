import {
  Button,
  Menu,
  MenuItem,
  ListItemIcon,
  ListItemText,
  Dialog,
  DialogTitle,
  DialogContent,
  DialogActions,
  FormControl,
  InputLabel,
  Select,
  Checkbox,
  FormControlLabel,
  Box,
  Typography,
} from '@mui/material'
import { useState } from 'react'
import FileDownloadIcon from '@mui/icons-material/FileDownload'
import PictureAsPdfIcon from '@mui/icons-material/PictureAsPdf'
import TableChartIcon from '@mui/icons-material/TableChart'
import DescriptionIcon from '@mui/icons-material/Description'
import { format } from 'date-fns'
import { ru } from 'date-fns/locale'

interface DashboardExportProps {
  data: any
  dateRange?: {
    start: Date | null
    end: Date | null
  }
}

export const DashboardExport = ({ data, dateRange }: DashboardExportProps) => {
  const [anchorEl, setAnchorEl] = useState<null | HTMLElement>(null)
  const [dialogOpen, setDialogOpen] = useState(false)
  const [exportFormat, setExportFormat] = useState<'csv' | 'excel' | 'pdf'>('excel')
  const [includeCharts, setIncludeCharts] = useState(true)
  const [includeStats, setIncludeStats] = useState(true)

  const handleExport = (format: 'csv' | 'excel' | 'pdf') => {
    setExportFormat(format)
    setDialogOpen(true)
    setAnchorEl(null)
  }

  const executeExport = () => {
    const dateRangeStr =
      dateRange?.start && dateRange?.end
        ? `${format(dateRange.start, 'dd.MM.yyyy', { locale: ru })} - ${format(dateRange.end, 'dd.MM.yyyy', { locale: ru })}`
        : format(new Date(), 'dd.MM.yyyy', { locale: ru })

    switch (exportFormat) {
      case 'csv':
        exportToCSV(data, dateRangeStr)
        break
      case 'excel':
        exportToExcel(data, dateRangeStr)
        break
      case 'pdf':
        exportToPDF(data, dateRangeStr)
        break
    }
    setDialogOpen(false)
  }

  const exportToCSV = (data: any, dateRange: string) => {
    // Простой экспорт в CSV
    const csv = [
      ['Период', dateRange],
      [''],
      ['Метрика', 'Значение'],
      ['Всего пациентов', data.totalPatients || 0],
      ['Назначений сегодня', data.appointmentsToday || 0],
      ['Активных курсов', data.activeCourses || 0],
      ['Занято коек', data.occupiedBeds || 0],
    ]
      .map((row) => row.join(','))
      .join('\n')

    const blob = new Blob([csv], { type: 'text/csv;charset=utf-8;' })
    const link = document.createElement('a')
    link.href = URL.createObjectURL(blob)
    link.download = `dashboard_${format(new Date(), 'yyyy-MM-dd')}.csv`
    link.click()
    URL.revokeObjectURL(link.href)
  }

  const exportToExcel = (data: any, dateRange: string) => {
    // Для Excel нужна библиотека, пока используем CSV с расширением .xlsx
    exportToCSV(data, dateRange)
  }

  const exportToPDF = (data: any, dateRange: string) => {
    // Для PDF нужна библиотека, пока показываем сообщение
    alert('Экспорт в PDF будет доступен в следующей версии')
  }

  return (
    <>
      <Button
        variant="outlined"
        startIcon={<FileDownloadIcon />}
        onClick={(e) => setAnchorEl(e.currentTarget)}
        size="small"
        sx={{
          borderRadius: 2,
          textTransform: 'none',
          fontWeight: 600,
        }}
      >
        Экспорт
      </Button>

      <Menu anchorEl={anchorEl} open={Boolean(anchorEl)} onClose={() => setAnchorEl(null)}>
        <MenuItem onClick={() => handleExport('csv')}>
          <ListItemIcon>
            <TableChartIcon fontSize="small" />
          </ListItemIcon>
          <ListItemText>CSV</ListItemText>
        </MenuItem>
        <MenuItem onClick={() => handleExport('excel')}>
          <ListItemIcon>
            <TableChartIcon fontSize="small" />
          </ListItemIcon>
          <ListItemText>Excel</ListItemText>
        </MenuItem>
        <MenuItem onClick={() => handleExport('pdf')}>
          <ListItemIcon>
            <PictureAsPdfIcon fontSize="small" />
          </ListItemIcon>
          <ListItemText>PDF</ListItemText>
        </MenuItem>
      </Menu>

      <Dialog open={dialogOpen} onClose={() => setDialogOpen(false)} maxWidth="sm" fullWidth>
        <DialogTitle>Настройки экспорта</DialogTitle>
        <DialogContent>
          <Box sx={{ display: 'flex', flexDirection: 'column', gap: 2, mt: 1 }}>
            <FormControl fullWidth>
              <InputLabel>Формат</InputLabel>
              <Select value={exportFormat} onChange={(e) => setExportFormat(e.target.value as any)} label="Формат">
                <MenuItem value="csv">CSV</MenuItem>
                <MenuItem value="excel">Excel</MenuItem>
                <MenuItem value="pdf">PDF</MenuItem>
              </Select>
            </FormControl>

            <FormControlLabel
              control={<Checkbox checked={includeStats} onChange={(e) => setIncludeStats(e.target.checked)} />}
              label="Включить статистику"
            />
            <FormControlLabel
              control={<Checkbox checked={includeCharts} onChange={(e) => setIncludeCharts(e.target.checked)} />}
              label="Включить графики"
            />
          </Box>
        </DialogContent>
        <DialogActions>
          <Button onClick={() => setDialogOpen(false)}>Отмена</Button>
          <Button onClick={executeExport} variant="contained" startIcon={<FileDownloadIcon />}>
            Экспортировать
          </Button>
        </DialogActions>
      </Dialog>
    </>
  )
}

