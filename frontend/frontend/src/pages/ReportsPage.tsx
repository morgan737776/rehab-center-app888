import React, { useState, useMemo } from 'react'
import {
  Box,
  Typography,
  Paper,
  Tabs,
  Tab,
  Grid,
  Card,
  CardContent,
  Button,
  TextField,
  MenuItem,
  FormControl,
  InputLabel,
  Select,
  Alert,
  Chip,
  Divider,
} from '@mui/material'
import { useQuery } from '@tanstack/react-query'
import { reportsService } from '@/services/reports.service'
import { LoadingSpinner } from '@/components/common/LoadingSpinner'
import DownloadIcon from '@mui/icons-material/Download'
import PictureAsPdfIcon from '@mui/icons-material/PictureAsPdf'
import DescriptionIcon from '@mui/icons-material/Description'
import AssessmentIcon from '@mui/icons-material/Assessment'
import LocalHospitalIcon from '@mui/icons-material/LocalHospital'
import PeopleIcon from '@mui/icons-material/People'
import MedicalServicesIcon from '@mui/icons-material/MedicalServices'
import PrecisionManufacturingIcon from '@mui/icons-material/PrecisionManufacturing'
import CalendarTodayIcon from '@mui/icons-material/CalendarToday'
import PhoneIcon from '@mui/icons-material/Phone'
import ReceiptIcon from '@mui/icons-material/Receipt'
import DescriptionIcon2 from '@mui/icons-material/Description'
import ArticleIcon from '@mui/icons-material/Article'
import { InpatientReportsTab } from '@/components/reports/InpatientReportsTab'
import { MobileRehabReportsTab } from '@/components/reports/MobileRehabReportsTab'
import { PatientsReportsTab } from '@/components/reports/PatientsReportsTab'
import { StaffReportsTab } from '@/components/reports/StaffReportsTab'
import { EquipmentReportsTab } from '@/components/reports/EquipmentReportsTab'
import { appointmentsService } from '@/services/appointments.service'
import { socialMonitoringService } from '@/services/socialMonitoring.service'
import { billingService } from '@/services/billing.service'
import { usePatientsList, useStaffList } from '@/hooks/useReferenceData'
import { bedsService } from '@/services/beds.service'
import { mobileVisitsService } from '@/services/mobileVisits.service'
import { mobileBrigadesService } from '@/services/mobileBrigades.service'
import {
  BarChart,
  Bar,
  XAxis,
  YAxis,
  CartesianGrid,
  Tooltip,
  Legend,
  ResponsiveContainer,
  LineChart,
  Line,
  PieChart,
  Pie,
  Cell,
} from 'recharts'

interface TabPanelProps {
  children?: React.ReactNode
  index: number
  value: number
}

function TabPanel(props: TabPanelProps) {
  const { children, value, index, ...other } = props
  return (
    <div role="tabpanel" hidden={value !== index} {...other}>
      {value === index && <Box sx={{ p: 3 }}>{children}</Box>}
    </div>
  )
}

const COLORS = ['#0088FE', '#00C49F', '#FFBB28', '#FF8042', '#8884d8', '#82ca9d', '#ffc658']

// Компонент для отображения статистики по расписанию
const ScheduleReportsTab = ({ startDate, endDate }: { startDate: string; endDate: string }) => {
  const start = useMemo(() => new Date(startDate), [startDate])
  const end = useMemo(() => {
    const date = new Date(endDate)
    date.setHours(23, 59, 59, 999)
    return date
  }, [endDate])

  const { data: appointments = [], isLoading } = useQuery({
    queryKey: ['appointments-report', startDate, endDate],
    queryFn: () => appointmentsService.getAll(start, end),
  })

  const { data: staff = [] } = useStaffList(true)

  const stats = useMemo(() => {
    if (!appointments.length) return null

    const total = appointments.length
    const byStatus = appointments.reduce((acc, apt) => {
      const status = apt.status || 'Unknown'
      acc[status] = (acc[status] || 0) + 1
      return acc
    }, {} as Record<string, number>)

    const byDay = appointments.reduce((acc, apt) => {
      const date = new Date(apt.scheduledDateTime).toLocaleDateString('ru-RU', { weekday: 'short' })
      acc[date] = (acc[date] || 0) + 1
      return acc
    }, {} as Record<string, number>)

    const byStaff = appointments.reduce((acc, apt) => {
      const staffName = apt.staffName || 'Не назначен'
      acc[staffName] = (acc[staffName] || 0) + 1
      return acc
    }, {} as Record<string, number>)

    const completed = byStatus['Completed'] || byStatus['completed'] || 0
    const cancelled = byStatus['Cancelled'] || byStatus['cancelled'] || 0
    const scheduled = byStatus['Scheduled'] || byStatus['scheduled'] || 0

    return {
      total,
      completed,
      cancelled,
      scheduled,
      completionRate: total > 0 ? ((completed / total) * 100).toFixed(1) : '0',
      byStatus: Object.entries(byStatus).map(([status, count]) => ({ status, count })),
      byDay: Object.entries(byDay).map(([day, count]) => ({ day, count })),
      byStaff: Object.entries(byStaff)
        .map(([name, count]) => ({ name, count }))
        .sort((a, b) => b.count - a.count)
        .slice(0, 10),
    }
  }, [appointments])

  if (isLoading) return <LoadingSpinner />

  if (!stats) {
    return <Alert severity="info">Нет данных за выбранный период</Alert>
  }

  return (
    <Grid container spacing={3}>
      <Grid item xs={12} md={3}>
        <Card>
          <CardContent>
            <Typography variant="h6" gutterBottom>
              Всего назначений
            </Typography>
            <Typography variant="h4" color="primary">
              {stats.total}
            </Typography>
          </CardContent>
        </Card>
      </Grid>
      <Grid item xs={12} md={3}>
        <Card>
          <CardContent>
            <Typography variant="h6" gutterBottom>
              Завершено
            </Typography>
            <Typography variant="h4" color="success.main">
              {stats.completed}
            </Typography>
          </CardContent>
        </Card>
      </Grid>
      <Grid item xs={12} md={3}>
        <Card>
          <CardContent>
            <Typography variant="h6" gutterBottom>
              Отменено
            </Typography>
            <Typography variant="h4" color="error.main">
              {stats.cancelled}
            </Typography>
          </CardContent>
        </Card>
      </Grid>
      <Grid item xs={12} md={3}>
        <Card>
          <CardContent>
            <Typography variant="h6" gutterBottom>
              Процент выполнения
            </Typography>
            <Typography variant="h4" color="info.main">
              {stats.completionRate}%
            </Typography>
          </CardContent>
        </Card>
      </Grid>

      <Grid item xs={12} md={6}>
        <Card>
          <CardContent>
            <Typography variant="h6" gutterBottom>
              Распределение по статусам
            </Typography>
            <ResponsiveContainer width="100%" height={300}>
              <PieChart>
                <Pie
                  data={stats.byStatus}
                  dataKey="count"
                  nameKey="status"
                  cx="50%"
                  cy="50%"
                  outerRadius={80}
                  label
                >
                  {stats.byStatus.map((entry, index) => (
                    <Cell key={`cell-${index}`} fill={COLORS[index % COLORS.length]} />
                  ))}
                </Pie>
                <Tooltip />
                <Legend />
              </PieChart>
            </ResponsiveContainer>
          </CardContent>
        </Card>
      </Grid>

      <Grid item xs={12} md={6}>
        <Card>
          <CardContent>
            <Typography variant="h6" gutterBottom>
              Назначения по дням недели
            </Typography>
            <ResponsiveContainer width="100%" height={300}>
              <BarChart data={stats.byDay}>
                <CartesianGrid strokeDasharray="3 3" />
                <XAxis dataKey="day" />
                <YAxis />
                <Tooltip />
                <Legend />
                <Bar dataKey="count" fill="#8884d8" />
              </BarChart>
            </ResponsiveContainer>
          </CardContent>
        </Card>
      </Grid>

      <Grid item xs={12}>
        <Card>
          <CardContent>
            <Typography variant="h6" gutterBottom>
              Топ-10 специалистов по количеству назначений
            </Typography>
            <Box sx={{ mt: 2 }}>
              {stats.byStaff.map((item, index) => (
                <Box key={index} sx={{ display: 'flex', justifyContent: 'space-between', mb: 1 }}>
                  <Typography>{item.name}</Typography>
                  <Chip label={item.count} color="primary" size="small" />
                </Box>
              ))}
            </Box>
          </CardContent>
        </Card>
      </Grid>
    </Grid>
  )
}

// Компонент для отображения статистики по социальному мониторингу
const SocialMonitoringReportsTab = ({ startDate, endDate }: { startDate: string; endDate: string }) => {
  const start = useMemo(() => new Date(startDate), [startDate])
  const end = useMemo(() => {
    const date = new Date(endDate)
    date.setHours(23, 59, 59, 999)
    return date
  }, [endDate])

  const { data: callRecordsData, isLoading: isLoadingCalls } = useQuery({
    queryKey: ['call-records-report', startDate, endDate],
    queryFn: () =>
      socialMonitoringService.getCallRecords({
        startDate: start,
        endDate: end,
        page: 1,
        pageSize: 10000,
      }),
  })

  const { data: waitingList = [], isLoading: isLoadingWaiting } = useQuery({
    queryKey: ['waiting-list-report'],
    queryFn: () => socialMonitoringService.getWaitingList({ onlyActive: true }),
  })

  const { data: schedule = [], isLoading: isLoadingSchedule } = useQuery({
    queryKey: ['committee-schedule-report', startDate, endDate],
    queryFn: () =>
      socialMonitoringService.getSchedule({
        startDate: start,
        endDate: end,
      }),
  })

  const isLoading = isLoadingCalls || isLoadingWaiting || isLoadingSchedule

  const callRecords = callRecordsData?.data || []

  const stats = useMemo(() => {
    const totalCalls = callRecords.length
    const byStatus = callRecords.reduce((acc, call) => {
      const status = call.status?.toString() || 'Unknown'
      acc[status] = (acc[status] || 0) + 1
      return acc
    }, {} as Record<string, number>)

    return {
      totalCalls,
      waitingListCount: waitingList.length,
      committeeAppointments: schedule.length,
      byStatus: Object.entries(byStatus).map(([status, count]) => ({ status, count })),
    }
  }, [callRecords, waitingList, schedule])

  if (isLoading) return <LoadingSpinner />

  return (
    <Grid container spacing={3}>
      <Grid item xs={12} md={4}>
        <Card>
          <CardContent>
            <Typography variant="h6" gutterBottom>
              Всего звонков
            </Typography>
            <Typography variant="h4" color="primary">
              {stats.totalCalls}
            </Typography>
          </CardContent>
        </Card>
      </Grid>
      <Grid item xs={12} md={4}>
        <Card>
          <CardContent>
            <Typography variant="h6" gutterBottom>
              В листе ожидания
            </Typography>
            <Typography variant="h4" color="warning.main">
              {stats.waitingListCount}
            </Typography>
          </CardContent>
        </Card>
      </Grid>
      <Grid item xs={12} md={4}>
        <Card>
          <CardContent>
            <Typography variant="h6" gutterBottom>
              Комиссий запланировано
            </Typography>
            <Typography variant="h4" color="info.main">
              {stats.committeeAppointments}
            </Typography>
          </CardContent>
        </Card>
      </Grid>

      {stats.byStatus.length > 0 && (
        <Grid item xs={12} md={6}>
          <Card>
            <CardContent>
              <Typography variant="h6" gutterBottom>
                Звонки по статусам
              </Typography>
              <ResponsiveContainer width="100%" height={300}>
                <PieChart>
                  <Pie
                    data={stats.byStatus}
                    dataKey="count"
                    nameKey="status"
                    cx="50%"
                    cy="50%"
                    outerRadius={80}
                    label
                  >
                    {stats.byStatus.map((entry, index) => (
                      <Cell key={`cell-${index}`} fill={COLORS[index % COLORS.length]} />
                    ))}
                  </Pie>
                  <Tooltip />
                  <Legend />
                </PieChart>
              </ResponsiveContainer>
            </CardContent>
          </Card>
        </Grid>
      )}
    </Grid>
  )
}

// Компонент для отображения статистики по биллингу
const BillingReportsTab = ({ startDate, endDate }: { startDate: string; endDate: string }) => {
  const start = useMemo(() => new Date(startDate), [startDate])
  const end = useMemo(() => {
    const date = new Date(endDate)
    date.setHours(23, 59, 59, 999)
    return date
  }, [endDate])

  const { data: invoices = [], isLoading } = useQuery({
    queryKey: ['invoices-report', startDate, endDate],
    queryFn: () => billingService.getInvoices({ startDate: start, endDate: end }),
  })

  const stats = useMemo(() => {
    if (!invoices.length) return null

    const totalAmount = invoices.reduce((sum, inv) => sum + (inv.totalAmount || 0), 0)
    const paidAmount = invoices.reduce((sum, inv) => sum + (inv.paidAmount || 0), 0)
    const remainingAmount = invoices.reduce((sum, inv) => sum + (inv.remainingAmount || 0), 0)

    const byStatus = invoices.reduce((acc, inv) => {
      const status = inv.status || 'Unknown'
      acc[status] = (acc[status] || 0) + 1
      return acc
    }, {} as Record<string, number>)

    const overdue = invoices.filter((inv) => inv.isOverdue).length

    return {
      totalInvoices: invoices.length,
      totalAmount,
      paidAmount,
      remainingAmount,
      overdue,
      byStatus: Object.entries(byStatus).map(([status, count]) => ({ status, count })),
    }
  }, [invoices])

  if (isLoading) return <LoadingSpinner />

  if (!stats) {
    return <Alert severity="info">Нет данных за выбранный период</Alert>
  }

  return (
    <Grid container spacing={3}>
      <Grid item xs={12} md={3}>
        <Card>
          <CardContent>
            <Typography variant="h6" gutterBottom>
              Всего счетов
            </Typography>
            <Typography variant="h4" color="primary">
              {stats.totalInvoices}
            </Typography>
          </CardContent>
        </Card>
      </Grid>
      <Grid item xs={12} md={3}>
        <Card>
          <CardContent>
            <Typography variant="h6" gutterBottom>
              Общая сумма
            </Typography>
            <Typography variant="h4" color="success.main">
              {stats.totalAmount.toLocaleString('ru-RU')} ₽
            </Typography>
          </CardContent>
        </Card>
      </Grid>
      <Grid item xs={12} md={3}>
        <Card>
          <CardContent>
            <Typography variant="h6" gutterBottom>
              Оплачено
            </Typography>
            <Typography variant="h4" color="info.main">
              {stats.paidAmount.toLocaleString('ru-RU')} ₽
            </Typography>
          </CardContent>
        </Card>
      </Grid>
      <Grid item xs={12} md={3}>
        <Card>
          <CardContent>
            <Typography variant="h6" gutterBottom>
              Остаток к оплате
            </Typography>
            <Typography variant="h4" color="warning.main">
              {stats.remainingAmount.toLocaleString('ru-RU')} ₽
            </Typography>
          </CardContent>
        </Card>
      </Grid>

      {stats.byStatus.length > 0 && (
        <Grid item xs={12} md={6}>
          <Card>
            <CardContent>
              <Typography variant="h6" gutterBottom>
                Счета по статусам
              </Typography>
              <ResponsiveContainer width="100%" height={300}>
                <PieChart>
                  <Pie
                    data={stats.byStatus}
                    dataKey="count"
                    nameKey="status"
                    cx="50%"
                    cy="50%"
                    outerRadius={80}
                    label
                  >
                    {stats.byStatus.map((entry, index) => (
                      <Cell key={`cell-${index}`} fill={COLORS[index % COLORS.length]} />
                    ))}
                  </Pie>
                  <Tooltip />
                  <Legend />
                </PieChart>
              </ResponsiveContainer>
            </CardContent>
          </Card>
        </Grid>
      )}
    </Grid>
  )
}

// Компонент для общей статистики по всем модулям
const OverviewTab = ({ startDate, endDate }: { startDate: string; endDate: string }) => {
  const start = useMemo(() => new Date(startDate), [startDate])
  const end = useMemo(() => {
    const date = new Date(endDate)
    date.setHours(23, 59, 59, 999)
    return date
  }, [endDate])

  const { data: patients = [] } = usePatientsList()
  const { data: staff = [] } = useStaffList(true)
  const { data: wards = [] } = useQuery({
    queryKey: ['beds-wards'],
    queryFn: () => bedsService.getWards(),
  })
  const { data: appointments = [] } = useQuery({
    queryKey: ['appointments-overview', startDate, endDate],
    queryFn: () => appointmentsService.getAll(start, end),
  })
  const { data: callRecordsData } = useQuery({
    queryKey: ['call-records-overview', startDate, endDate],
    queryFn: () =>
      socialMonitoringService.getCallRecords({
        startDate: start,
        endDate: end,
        page: 1,
        pageSize: 1000,
      }),
  })
  const { data: mobileVisits = [] } = useQuery({
    queryKey: ['mobile-visits-overview', startDate, endDate],
    queryFn: () =>
      mobileVisitsService.getAll({
        dateFrom: start.toISOString(),
        dateTo: end.toISOString(),
      }),
  })
  const { data: mobileBrigades = [] } = useQuery({
    queryKey: ['mobile-brigades-overview'],
    queryFn: () => mobileBrigadesService.getAll(true),
  })
  const { data: invoices = [] } = useQuery({
    queryKey: ['invoices-overview', startDate, endDate],
    queryFn: () => billingService.getInvoices({ startDate: start, endDate: end }),
  })

  const callRecords = callRecordsData?.data || []

  const totalBeds = wards.reduce((sum, w) => sum + (w.totalBeds || 0), 0)
  const occupiedBeds = wards.reduce((sum, w) => {
    return sum + (w.beds?.filter((b) => b.currentOccupancy).length || 0)
  }, 0)

  const totalRevenue = invoices.reduce((sum, inv) => sum + (inv.paidAmount || 0), 0)

  return (
    <Grid container spacing={3}>
      <Grid item xs={12}>
        <Typography variant="h5" gutterBottom>
          Общая статистика по всем модулям
        </Typography>
        <Divider sx={{ my: 2 }} />
      </Grid>

      <Grid item xs={12} sm={6} md={3}>
        <Card>
          <CardContent>
            <Typography variant="h6" gutterBottom>
              Пациенты
            </Typography>
            <Typography variant="h4" color="primary">
              {patients.length}
            </Typography>
          </CardContent>
        </Card>
      </Grid>

      <Grid item xs={12} sm={6} md={3}>
        <Card>
          <CardContent>
            <Typography variant="h6" gutterBottom>
              Сотрудники
            </Typography>
            <Typography variant="h4" color="primary">
              {staff.length}
            </Typography>
          </CardContent>
        </Card>
      </Grid>

      <Grid item xs={12} sm={6} md={3}>
        <Card>
          <CardContent>
            <Typography variant="h6" gutterBottom>
              Назначения
            </Typography>
            <Typography variant="h4" color="info.main">
              {appointments.length}
            </Typography>
          </CardContent>
        </Card>
      </Grid>

      <Grid item xs={12} sm={6} md={3}>
        <Card>
          <CardContent>
            <Typography variant="h6" gutterBottom>
              Занято коек
            </Typography>
            <Typography variant="h4" color="warning.main">
              {occupiedBeds}/{totalBeds}
            </Typography>
          </CardContent>
        </Card>
      </Grid>

      <Grid item xs={12} sm={6} md={3}>
        <Card>
          <CardContent>
            <Typography variant="h6" gutterBottom>
              Звонки
            </Typography>
            <Typography variant="h4" color="success.main">
              {callRecords.length}
            </Typography>
          </CardContent>
        </Card>
      </Grid>

      <Grid item xs={12} sm={6} md={3}>
        <Card>
          <CardContent>
            <Typography variant="h6" gutterBottom>
              Мобильные визиты
            </Typography>
            <Typography variant="h4" color="success.main">
              {mobileVisits.length}
            </Typography>
          </CardContent>
        </Card>
      </Grid>

      <Grid item xs={12} sm={6} md={3}>
        <Card>
          <CardContent>
            <Typography variant="h6" gutterBottom>
              Мобильные бригады
            </Typography>
            <Typography variant="h4" color="info.main">
              {mobileBrigades.length}
            </Typography>
          </CardContent>
        </Card>
      </Grid>

      <Grid item xs={12} sm={6} md={3}>
        <Card>
          <CardContent>
            <Typography variant="h6" gutterBottom>
              Выручка
            </Typography>
            <Typography variant="h4" color="success.main">
              {totalRevenue.toLocaleString('ru-RU')} ₽
            </Typography>
          </CardContent>
        </Card>
      </Grid>
    </Grid>
  )
}

const ReportsPage = () => {
  const [tabValue, setTabValue] = useState(0)
  const [startDate, setStartDate] = useState<string>(
    new Date(Date.now() - 30 * 24 * 60 * 60 * 1000).toISOString().split('T')[0]
  )
  const [endDate, setEndDate] = useState<string>(new Date().toISOString().split('T')[0])
  const [exportFormat, setExportFormat] = useState<'excel' | 'pdf'>('excel')

  const handleExport = async () => {
    const reportTypes = [
      'overview',
      'inpatient',
      'mobile-rehab',
      'patients',
      'staff',
      'equipment',
      'schedule',
      'social-monitoring',
      'billing',
    ]
    const reportType = reportTypes[tabValue] || 'overview'
    try {
      const start = startDate ? new Date(startDate) : undefined
      const end = endDate ? new Date(endDate) : undefined

      const reportData = await reportsService.exportReport(reportType, start, end, exportFormat)

      // Проверяем, что получили blob
      if (!(reportData instanceof Blob)) {
        throw new Error('Некорректный формат данных от сервера')
      }

      if (reportData.size === 0) {
        alert('Отчет пуст. Нет данных для экспорта.')
        return
      }

      // Создаем blob и скачиваем
      const url = window.URL.createObjectURL(reportData)
      const link = document.createElement('a')
      link.href = url
      const fileName = `report-${reportType}-${startDate || 'all'}-${endDate || 'all'}.${exportFormat === 'pdf' ? 'pdf' : 'xlsx'}`
      link.download = fileName
      document.body.appendChild(link)
      link.click()
      document.body.removeChild(link)
      window.URL.revokeObjectURL(url)
    } catch (error: any) {
      console.error('Ошибка экспорта:', error)
      if (error.response?.data) {
        // Если ответ содержит JSON с сообщением об ошибке
        try {
          const reader = new FileReader()
          reader.onload = () => {
            try {
              const json = JSON.parse(reader.result as string)
              alert(json.message || 'Ошибка при экспорте отчета')
            } catch {
              alert('Ошибка при экспорте отчета')
            }
          }
          error.response.data.text().then((text: string) => {
            try {
              const json = JSON.parse(text)
              alert(json.message || 'Ошибка при экспорте отчета')
            } catch {
              alert('Ошибка при экспорте отчета')
            }
          })
        } catch {
          alert(error.response?.data?.message || 'Ошибка при экспорте отчета')
        }
      } else {
        alert(error.message || 'Ошибка при экспорте отчета. Проверьте подключение к серверу.')
      }
    }
  }

  return (
    <Box>
      <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', mb: 3 }}>
        <Box>
          <Typography variant="h4" gutterBottom>
            Отчеты
          </Typography>
          <Typography variant="body2" color="text.secondary">
            Подробная аналитика по всем модулям системы
          </Typography>
        </Box>
        <Box sx={{ display: 'flex', gap: 2, alignItems: 'center' }}>
          <FormControl size="small" sx={{ minWidth: 120 }}>
            <InputLabel>Формат</InputLabel>
            <Select
              value={exportFormat}
              label="Формат"
              onChange={(e) => setExportFormat(e.target.value as 'excel' | 'pdf')}
            >
              <MenuItem value="excel">Excel</MenuItem>
              <MenuItem value="pdf">PDF</MenuItem>
            </Select>
          </FormControl>
          <Button
            variant="contained"
            startIcon={exportFormat === 'pdf' ? <PictureAsPdfIcon /> : <DescriptionIcon />}
            onClick={handleExport}
          >
            Экспортировать
          </Button>
        </Box>
      </Box>

      {/* Фильтры по датам */}
      <Paper sx={{ p: 2, mb: 3 }}>
        <Grid container spacing={2} alignItems="center">
          <Grid item xs={12} sm={4}>
            <TextField
              fullWidth
              type="date"
              label="Дата начала"
              value={startDate}
              onChange={(e) => setStartDate(e.target.value)}
              InputLabelProps={{ shrink: true }}
            />
          </Grid>
          <Grid item xs={12} sm={4}>
            <TextField
              fullWidth
              type="date"
              label="Дата окончания"
              value={endDate}
              onChange={(e) => setEndDate(e.target.value)}
              InputLabelProps={{ shrink: true }}
            />
          </Grid>
          <Grid item xs={12} sm={4}>
            <Button
              fullWidth
              variant="outlined"
              onClick={() => {
                const today = new Date()
                const lastMonth = new Date(today.getTime() - 30 * 24 * 60 * 60 * 1000)
                setStartDate(lastMonth.toISOString().split('T')[0])
                setEndDate(today.toISOString().split('T')[0])
              }}
            >
              Последний месяц
            </Button>
          </Grid>
        </Grid>
      </Paper>

      {/* Вкладки отчетов */}
      <Paper>
        <Tabs
          value={tabValue}
          onChange={(_, v) => setTabValue(v)}
          variant="scrollable"
          scrollButtons="auto"
          sx={{ borderBottom: 1, borderColor: 'divider' }}
        >
          <Tab
            icon={<AssessmentIcon />}
            iconPosition="start"
            label="Обзор"
            id="reports-tab-0"
            aria-controls="reports-tabpanel-0"
          />
          <Tab
            icon={<LocalHospitalIcon />}
            iconPosition="start"
            label="Стационар"
            id="reports-tab-1"
            aria-controls="reports-tabpanel-1"
          />
          <Tab
            icon={<AssessmentIcon />}
            iconPosition="start"
            label="Мобильная реабилитация"
            id="reports-tab-2"
            aria-controls="reports-tabpanel-2"
          />
          <Tab
            icon={<PeopleIcon />}
            iconPosition="start"
            label="Пациенты"
            id="reports-tab-3"
            aria-controls="reports-tabpanel-3"
          />
          <Tab
            icon={<MedicalServicesIcon />}
            iconPosition="start"
            label="Сотрудники"
            id="reports-tab-4"
            aria-controls="reports-tabpanel-4"
          />
          <Tab
            icon={<PrecisionManufacturingIcon />}
            iconPosition="start"
            label="Оборудование"
            id="reports-tab-5"
            aria-controls="reports-tabpanel-5"
          />
          <Tab
            icon={<CalendarTodayIcon />}
            iconPosition="start"
            label="Расписание"
            id="reports-tab-6"
            aria-controls="reports-tabpanel-6"
          />
          <Tab
            icon={<PhoneIcon />}
            iconPosition="start"
            label="Социальный мониторинг"
            id="reports-tab-7"
            aria-controls="reports-tabpanel-7"
          />
          <Tab
            icon={<ReceiptIcon />}
            iconPosition="start"
            label="Биллинг"
            id="reports-tab-8"
            aria-controls="reports-tabpanel-8"
          />
        </Tabs>

        <TabPanel value={tabValue} index={0}>
          <OverviewTab startDate={startDate} endDate={endDate} />
        </TabPanel>

        <TabPanel value={tabValue} index={1}>
          <InpatientReportsTab startDate={startDate} endDate={endDate} />
        </TabPanel>

        <TabPanel value={tabValue} index={2}>
          <MobileRehabReportsTab startDate={startDate} endDate={endDate} />
        </TabPanel>

        <TabPanel value={tabValue} index={3}>
          <PatientsReportsTab startDate={startDate} endDate={endDate} />
        </TabPanel>

        <TabPanel value={tabValue} index={4}>
          <StaffReportsTab startDate={startDate} endDate={endDate} />
        </TabPanel>

        <TabPanel value={tabValue} index={5}>
          <EquipmentReportsTab startDate={startDate} endDate={endDate} />
        </TabPanel>

        <TabPanel value={tabValue} index={6}>
          <ScheduleReportsTab startDate={startDate} endDate={endDate} />
        </TabPanel>

        <TabPanel value={tabValue} index={7}>
          <SocialMonitoringReportsTab startDate={startDate} endDate={endDate} />
        </TabPanel>

        <TabPanel value={tabValue} index={8}>
          <BillingReportsTab startDate={startDate} endDate={endDate} />
        </TabPanel>
      </Paper>
    </Box>
  )
}

export default ReportsPage
