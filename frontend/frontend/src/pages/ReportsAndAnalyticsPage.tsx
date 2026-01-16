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
  Stack,
  LinearProgress,
} from '@mui/material'
import { useQuery } from '@tanstack/react-query'
import { reportsAndAnalyticsService } from '@/services/reportsAndAnalytics.service'
import { LoadingSpinner } from '@/components/common/LoadingSpinner'
import { EmptyState } from '@/components/common/EmptyState'
import DownloadIcon from '@mui/icons-material/Download'
import RefreshIcon from '@mui/icons-material/Refresh'
import TrendingUpIcon from '@mui/icons-material/TrendingUp'
import TrendingDownIcon from '@mui/icons-material/TrendingDown'
import AssessmentIcon from '@mui/icons-material/Assessment'
import LocalHospitalIcon from '@mui/icons-material/LocalHospital'
import PeopleIcon from '@mui/icons-material/People'
import MedicalServicesIcon from '@mui/icons-material/MedicalServices'
import PrecisionManufacturingIcon from '@mui/icons-material/PrecisionManufacturing'
import CalendarTodayIcon from '@mui/icons-material/CalendarToday'
import PhoneIcon from '@mui/icons-material/Phone'
import ReceiptIcon from '@mui/icons-material/Receipt'
import ChecklistIcon from '@mui/icons-material/Checklist'
import { InpatientReportsTab } from '@/components/reports/InpatientReportsTab'
import { MobileRehabReportsTab } from '@/components/reports/MobileRehabReportsTab'
import { PatientsReportsTab } from '@/components/reports/PatientsReportsTab'
import { StaffReportsTab } from '@/components/reports/StaffReportsTab'
import { EquipmentReportsTab } from '@/components/reports/EquipmentReportsTab'
import { OperationalDashboard } from '@/components/analytics/OperationalDashboard'
import { ClinicalOutcomes } from '@/components/analytics/ClinicalOutcomes'
import { StaffPerformance } from '@/components/analytics/StaffPerformance'
import { useNavigate } from 'react-router-dom'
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
  AreaChart,
  Area,
  ComposedChart,
} from 'recharts'
import { format, subDays, subMonths, subWeeks, subYears } from 'date-fns'
import { ru } from 'date-fns/locale'

const COLORS = ['#0088FE', '#00C49F', '#FFBB28', '#FF8042', '#8884d8', '#82CA9D', '#FFC658', '#FF6B6B']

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

interface ReportsAndAnalyticsPageProps {
  defaultTab?: 'operational' | 'clinical' | 'staff' | 'financial' | 'quality'
}

const ReportsAndAnalyticsPage = ({ defaultTab = 'operational' }: ReportsAndAnalyticsPageProps = {}) => {
  const navigate = useNavigate()
  
  // Map defaultTab to tab index
  const getTabIndex = (tab?: string) => {
    switch (tab) {
      case 'operational': return 0
      case 'clinical': return 1
      case 'staff': return 2
      case 'financial': return 3
      case 'quality': return 4
      default: return 0
    }
  }
  
  const [tabValue, setTabValue] = useState(getTabIndex(defaultTab))
  const [startDate, setStartDate] = useState<string>(
    new Date(Date.now() - 30 * 24 * 60 * 60 * 1000).toISOString().split('T')[0]
  )
  const [endDate, setEndDate] = useState<string>(new Date().toISOString().split('T')[0])
  const [exportFormat, setExportFormat] = useState<'excel' | 'pdf'>('excel')

  const dateRange = useMemo(() => {
    const start = new Date(startDate)
    const end = new Date(endDate)
    end.setHours(23, 59, 59, 999)
    return { start, end }
  }, [startDate, endDate])

  // Загрузка обзора
  const { data: overview, isLoading: isLoadingOverview, refetch: refetchOverview } = useQuery({
    queryKey: ['reports-analytics-overview', startDate, endDate],
    queryFn: () => reportsAndAnalyticsService.getOverview(dateRange.start, dateRange.end),
    staleTime: 5 * 60 * 1000,
  })

  // Загрузка данных для различных вкладок
  const { data: programEffectiveness = [], isLoading: isLoadingPrograms } = useQuery({
    queryKey: ['reports-analytics-programs', startDate, endDate],
    queryFn: () => reportsAndAnalyticsService.getProgramEffectiveness(dateRange.start, dateRange.end),
    staleTime: 5 * 60 * 1000,
  })

  const { data: staffWorkload = [], isLoading: isLoadingStaff } = useQuery({
    queryKey: ['reports-analytics-staff', startDate, endDate],
    queryFn: () => reportsAndAnalyticsService.getStaffWorkload(dateRange.start, dateRange.end),
    staleTime: 5 * 60 * 1000,
  })

  const { data: bedStats, isLoading: isLoadingBeds } = useQuery({
    queryKey: ['reports-analytics-beds', startDate, endDate],
    queryFn: () => reportsAndAnalyticsService.getBedStatistics(dateRange.start, dateRange.end),
    staleTime: 5 * 60 * 1000,
  })

  const { data: financialData, isLoading: isLoadingFinancial } = useQuery({
    queryKey: ['reports-analytics-financial', startDate, endDate],
    queryFn: () => reportsAndAnalyticsService.getFinancialAnalytics(dateRange.start, dateRange.end),
    staleTime: 5 * 60 * 1000,
  })

  const { data: mobileRehabData, isLoading: isLoadingMobileRehab } = useQuery({
    queryKey: ['reports-analytics-mobile-rehab', startDate, endDate],
    queryFn: () => reportsAndAnalyticsService.getMobileRehabAnalytics(dateRange.start, dateRange.end),
    staleTime: 5 * 60 * 1000,
  })

  const { data: equipmentData, isLoading: isLoadingEquipment } = useQuery({
    queryKey: ['reports-analytics-equipment'],
    queryFn: () => reportsAndAnalyticsService.getEquipmentAnalytics(),
    staleTime: 5 * 60 * 1000,
  })

  const { data: trendsData = [], isLoading: isLoadingTrends } = useQuery({
    queryKey: ['reports-analytics-trends', startDate, endDate],
    queryFn: () => reportsAndAnalyticsService.getTrends(dateRange.start, dateRange.end),
    staleTime: 5 * 60 * 1000,
  })

  const { data: riskPatients = [], isLoading: isLoadingRisks } = useQuery({
    queryKey: ['reports-analytics-risks'],
    queryFn: () => reportsAndAnalyticsService.getRiskPatients(),
    staleTime: 2 * 60 * 1000,
  })

  const handleExport = async () => {
    // Маппинг вкладок на типы отчетов
    const reportTypes = [
      'operational',  // Операционный дашборд
      'clinical',     // Клинические результаты
      'staff',        // Эффективность персонала
      'financial',    // Финансы и биллинг
      'quality',      // Контроль качества (используем operational как fallback)
    ]
    const reportType = reportTypes[tabValue] || 'operational'
    try {
      const start = startDate ? new Date(startDate) : undefined
      const end = endDate ? new Date(endDate) : undefined

      const reportData = await reportsAndAnalyticsService.exportReport(reportType, start, end, exportFormat)

      if (!(reportData instanceof Blob)) {
        throw new Error('Некорректный формат данных от сервера')
      }

      if (reportData.size === 0) {
        alert('Отчет пуст. Нет данных для экспорта.')
        return
      }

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
      alert(error.response?.data?.message || 'Ошибка при экспорте отчета')
    }
  }

  const trendData = useMemo(() => {
    if (trendsData.length === 0) {
      const data = []
      for (let i = 29; i >= 0; i--) {
        const date = subDays(new Date(), i)
        data.push({
          date: format(date, 'dd.MM', { locale: ru }),
          patients: Math.floor(Math.random() * 10) + 20,
          appointments: Math.floor(Math.random() * 30) + 50,
          courses: Math.floor(Math.random() * 5) + 10,
        })
      }
      return data
    }

    const grouped: Record<string, any> = {}
    trendsData.forEach((item: any) => {
      const dateKey = format(new Date(item.date), 'dd.MM', { locale: ru })
      if (!grouped[dateKey]) {
        grouped[dateKey] = { date: dateKey, patients: 0, appointments: 0, courses: 0 }
      }
      if (item.metric === 'patients') grouped[dateKey].patients = item.patients || 0
      if (item.metric === 'appointments') {
        grouped[dateKey].appointments = item.appointments || 0
      }
      if (item.metric === 'courses') grouped[dateKey].courses = item.courses || 0
    })

    return Object.values(grouped).sort((a: any, b: any) => {
      const dateA = new Date(a.date.split('.').reverse().join('-'))
      const dateB = new Date(b.date.split('.').reverse().join('-'))
      return dateA.getTime() - dateB.getTime()
    })
  }, [trendsData])

  return (
    <Box>
      <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', mb: 3, flexWrap: 'wrap', gap: 2 }}>
        <Box>
          <Typography variant="h4" gutterBottom>
            Отчеты и аналитика
          </Typography>
          <Typography variant="body2" color="text.secondary">
            Комплексная аналитика и отчетность по всем параметрам системы
          </Typography>
        </Box>
        <Stack direction="row" spacing={1} flexWrap="wrap">
          <Button
            variant="contained"
            color="primary"
            onClick={() => navigate('/paid-services-reports')}
            size="small"
          >
            Отчеты по платным услугам
          </Button>
          <Button variant="outlined" startIcon={<RefreshIcon />} onClick={() => refetchOverview()} size="small">
            Обновить
          </Button>
          <FormControl size="small" sx={{ minWidth: 120 }}>
            <InputLabel>Формат</InputLabel>
            <Select value={exportFormat} onChange={(e) => setExportFormat(e.target.value as 'excel' | 'pdf')} label="Формат">
              <MenuItem value="excel">Excel</MenuItem>
              <MenuItem value="pdf">PDF</MenuItem>
            </Select>
          </FormControl>
          <Button variant="contained" startIcon={<DownloadIcon />} onClick={handleExport} size="small">
            Экспорт
          </Button>
        </Stack>
      </Box>

      {/* Фильтры дат */}
      <Paper sx={{ p: 2, mb: 3 }}>
        <Grid container spacing={2} alignItems="center">
          <Grid item xs={12} sm={4}>
            <TextField
              label="Начало периода"
              type="date"
              value={startDate}
              onChange={(e) => setStartDate(e.target.value)}
              fullWidth
              InputLabelProps={{ shrink: true }}
            />
          </Grid>
          <Grid item xs={12} sm={4}>
            <TextField
              label="Конец периода"
              type="date"
              value={endDate}
              onChange={(e) => setEndDate(e.target.value)}
              fullWidth
              InputLabelProps={{ shrink: true }}
            />
          </Grid>
        </Grid>
      </Paper>

      {/* Вкладки */}
      <Paper>
        <Tabs
          value={tabValue}
          onChange={(_, v) => setTabValue(v)}
          variant="scrollable"
          scrollButtons="auto"
          sx={{ borderBottom: 1, borderColor: 'divider' }}
        >
          <Tab icon={<AssessmentIcon />} iconPosition="start" label="Операционный дашборд" />
          <Tab icon={<LocalHospitalIcon />} iconPosition="start" label="Клинические результаты" />
          <Tab icon={<MedicalServicesIcon />} iconPosition="start" label="Эффективность персонала" />
          <Tab icon={<ReceiptIcon />} iconPosition="start" label="Финансы и биллинг" />
          <Tab icon={<ChecklistIcon />} iconPosition="start" label="Контроль качества" />
        </Tabs>

        {/* Operational Dashboard */}
        <TabPanel value={tabValue} index={0}>
          <OperationalDashboard startDate={dateRange.start} endDate={dateRange.end} />
        </TabPanel>

        {/* Clinical Outcomes */}
        <TabPanel value={tabValue} index={1}>
          <ClinicalOutcomes startDate={dateRange.start} endDate={dateRange.end} />
        </TabPanel>

        {/* Staff Performance */}
        <TabPanel value={tabValue} index={2}>
          <StaffPerformance startDate={dateRange.start} endDate={dateRange.end} />
        </TabPanel>

        {/* Financial & Billing */}
        <TabPanel value={tabValue} index={3}>
          {isLoadingOverview ? (
            <LoadingSpinner />
          ) : overview ? (
            <Grid container spacing={3}>
              <Grid item xs={12} sm={6} md={3}>
                <Card>
                  <CardContent>
                    <Typography variant="caption" color="text.secondary" gutterBottom>
                      Всего пациентов
                    </Typography>
                    <Typography variant="h4">{overview.patients.total}</Typography>
                    <Box sx={{ display: 'flex', alignItems: 'center', gap: 0.5, mt: 1 }}>
                      <TrendingUpIcon fontSize="small" color="success" />
                      <Typography variant="caption" color="success.main">
                        Активных: {overview.patients.active}
                      </Typography>
                    </Box>
                  </CardContent>
                </Card>
              </Grid>
              <Grid item xs={12} sm={6} md={3}>
                <Card>
                  <CardContent>
                    <Typography variant="caption" color="text.secondary" gutterBottom>
                      Назначений
                    </Typography>
                    <Typography variant="h4">{overview.appointments.total}</Typography>
                    <Typography variant="body2" color="text.secondary">
                      Завершено: {overview.appointments.completed} ({overview.appointments.completionRate}%)
                    </Typography>
                    {overview.appointments.uniquePatientsMedicalServices !== undefined && (
                      <Box sx={{ mt: 1 }}>
                        <Typography variant="caption" color="text.secondary" display="block">
                          Медицинские услуги: {overview.appointments.uniquePatientsMedicalServices} чел.
                        </Typography>
                        <Typography variant="caption" color="text.secondary" display="block">
                          Социальные услуги: {overview.appointments.uniquePatientsSocialServices || 0} чел.
                        </Typography>
                      </Box>
                    )}
                  </CardContent>
                </Card>
              </Grid>
              <Grid item xs={12} sm={6} md={3}>
                <Card>
                  <CardContent>
                    <Typography variant="caption" color="text.secondary" gutterBottom>
                      Доход
                    </Typography>
                    <Typography variant="h4" color="success.main">
                      {overview.financial.totalRevenue.toLocaleString('ru-RU')} ₽
                    </Typography>
                  </CardContent>
                </Card>
              </Grid>
              <Grid item xs={12} sm={6} md={3}>
                <Card>
                  <CardContent>
                    <Typography variant="caption" color="text.secondary" gutterBottom>
                      Загрузка коек
                    </Typography>
                    <Typography variant="h4">
                      {overview.beds.occupied} / {overview.beds.total}
                    </Typography>
                    <LinearProgress
                      variant="determinate"
                      value={overview.beds.occupancyRate}
                      sx={{ mt: 1, height: 8, borderRadius: 4 }}
                    />
                    <Typography variant="caption" color="text.secondary">
                      {overview.beds.occupancyRate.toFixed(1)}%
                    </Typography>
                  </CardContent>
                </Card>
              </Grid>
              <Grid item xs={12}>
                <Card>
                  <CardContent>
                    <Typography variant="h6" gutterBottom>
                      Динамика показателей (30 дней)
                    </Typography>
                    <ResponsiveContainer width="100%" height={300}>
                      <ComposedChart data={trendData}>
                        <CartesianGrid strokeDasharray="3 3" />
                        <XAxis dataKey="date" />
                        <YAxis yAxisId="left" />
                        <YAxis yAxisId="right" orientation="right" />
                        <Tooltip />
                        <Legend />
                        <Area
                          yAxisId="left"
                          type="monotone"
                          dataKey="patients"
                          fill="#8884d8"
                          fillOpacity={0.3}
                          stroke="#8884d8"
                          name="Пациенты"
                        />
                        <Bar yAxisId="right" dataKey="appointments" fill="#82ca9d" name="Назначения" />
                        <Line
                          yAxisId="left"
                          type="monotone"
                          dataKey="courses"
                          stroke="#ffc658"
                          strokeWidth={2}
                          name="Курсы"
                        />
                      </ComposedChart>
                    </ResponsiveContainer>
                  </CardContent>
                </Card>
              </Grid>
            </Grid>
          ) : (
            <Paper sx={{ mt: 2, overflow: 'hidden' }}>
              <EmptyState
                illustrationType="reports"
                title="Нет данных для отображения"
                description="Выберите другой период или проверьте наличие данных в системе"
                size="medium"
              />
            </Paper>
          )}
        </TabPanel>

        {/* Стационар */}
        <TabPanel value={tabValue} index={1}>
          <InpatientReportsTab startDate={startDate} endDate={endDate} />
        </TabPanel>

        {/* Пациенты */}
        <TabPanel value={tabValue} index={2}>
          <PatientsReportsTab startDate={startDate} endDate={endDate} />
        </TabPanel>

        {/* Персонал */}
        <TabPanel value={tabValue} index={3}>
          <StaffReportsTab startDate={startDate} endDate={endDate} />
        </TabPanel>

        {/* Программы */}
        <TabPanel value={tabValue} index={4}>
          {isLoadingPrograms ? (
            <LoadingSpinner />
          ) : programEffectiveness.length > 0 ? (
            <Grid container spacing={3}>
              <Grid item xs={12}>
                <Card>
                  <CardContent>
                    <Typography variant="h6" gutterBottom>
                      Эффективность программ реабилитации
                    </Typography>
                    <ResponsiveContainer width="100%" height={400}>
                      <BarChart data={programEffectiveness}>
                        <CartesianGrid strokeDasharray="3 3" />
                        <XAxis
                          dataKey="programName"
                          angle={-45}
                          textAnchor="end"
                          height={120}
                          tick={{ fontSize: 11 }}
                        />
                        <YAxis />
                        <Tooltip />
                        <Legend />
                        <Bar dataKey="totalCourses" fill="#8884d8" name="Всего курсов" />
                        <Bar dataKey="completedCourses" fill="#82ca9d" name="Завершено" />
                        <Bar dataKey="activeCourses" fill="#ffc658" name="Активных" />
                      </BarChart>
                    </ResponsiveContainer>
                  </CardContent>
                </Card>
              </Grid>
            </Grid>
          ) : (
            <Paper sx={{ mt: 2, overflow: 'hidden' }}>
              <EmptyState
                illustrationType="reports"
                title="Нет данных о программах"
                description="Выберите другой период или проверьте наличие программ в системе"
                size="medium"
              />
            </Paper>
          )}
        </TabPanel>

        {/* Оборудование */}
        <TabPanel value={tabValue} index={5}>
          <EquipmentReportsTab startDate={startDate} endDate={endDate} />
        </TabPanel>

        {/* Расписание */}
        <TabPanel value={tabValue} index={6}>
          <Alert severity="info">Отчеты по расписанию в разработке</Alert>
        </TabPanel>

        {/* Социальный мониторинг */}
        <TabPanel value={tabValue} index={7}>
          <Alert severity="info">Отчеты по социальному мониторингу в разработке</Alert>
        </TabPanel>

        {/* Финансы */}
        <TabPanel value={tabValue} index={8}>
          {isLoadingFinancial ? (
            <LoadingSpinner />
          ) : financialData ? (
            <Grid container spacing={3}>
              <Grid item xs={12} md={4}>
                <Card>
                  <CardContent>
                    <Typography variant="h6" color="text.secondary" gutterBottom>
                      Общий доход
                    </Typography>
                    <Typography variant="h3" color="success.main">
                      {financialData.totalRevenue?.toLocaleString('ru-RU')} ₽
                    </Typography>
                  </CardContent>
                </Card>
              </Grid>
              <Grid item xs={12} md={4}>
                <Card>
                  <CardContent>
                    <Typography variant="h6" color="text.secondary" gutterBottom>
                      Общие расходы
                    </Typography>
                    <Typography variant="h3" color="error.main">
                      {financialData.totalExpenses?.toLocaleString('ru-RU')} ₽
                    </Typography>
                  </CardContent>
                </Card>
              </Grid>
              <Grid item xs={12} md={4}>
                <Card>
                  <CardContent>
                    <Typography variant="h6" color="text.secondary" gutterBottom>
                      Чистая прибыль
                    </Typography>
                    <Typography variant="h3" color={financialData.netProfit >= 0 ? 'success.main' : 'error.main'}>
                      {financialData.netProfit?.toLocaleString('ru-RU')} ₽
                    </Typography>
                  </CardContent>
                </Card>
              </Grid>
              {financialData.revenueByMonth && financialData.revenueByMonth.length > 0 && (
                <Grid item xs={12}>
                  <Card>
                    <CardContent>
                      <Typography variant="h6" gutterBottom>
                        Доходы и расходы по месяцам
                      </Typography>
                      <ResponsiveContainer width="100%" height={400}>
                        <ComposedChart data={financialData.revenueByMonth}>
                          <CartesianGrid strokeDasharray="3 3" />
                          <XAxis dataKey="month" />
                          <YAxis yAxisId="left" />
                          <YAxis yAxisId="right" orientation="right" />
                          <Tooltip formatter={(value: any) => `${value?.toLocaleString('ru-RU')} ₽`} />
                          <Legend />
                          <Bar yAxisId="left" dataKey="revenue" fill="#00C49F" name="Доходы" />
                          <Bar yAxisId="left" dataKey="expenses" fill="#FF8042" name="Расходы" />
                          <Line yAxisId="right" type="monotone" dataKey="profit" stroke="#8884d8" strokeWidth={2} name="Прибыль" />
                        </ComposedChart>
                      </ResponsiveContainer>
                    </CardContent>
                  </Card>
                </Grid>
              )}
            </Grid>
          ) : (
            <Alert severity="info">Нет финансовых данных за выбранный период</Alert>
          )}
        </TabPanel>
      </Paper>
    </Box>
  )
}

export default ReportsAndAnalyticsPage

