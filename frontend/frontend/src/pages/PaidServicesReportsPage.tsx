import { useState, useMemo } from 'react'
import {
  Box,
  Typography,
  Paper,
  Grid,
  Card,
  CardContent,
  Button,
  TextField,
  MenuItem,
  FormControl,
  InputLabel,
  Select,
  Table,
  TableBody,
  TableCell,
  TableContainer,
  TableHead,
  TableRow,
  Chip,
  Alert,
  Tabs,
  Tab,
  LinearProgress,
  Stack,
  Divider,
} from '@mui/material'
import { useQuery } from '@tanstack/react-query'
import { paidServicesReportsService, ReportPeriod, PaidServicesReportDto, ServicePopularityDto } from '@/services/paidServicesReports.service'
import { LoadingSpinner } from '@/components/common/LoadingSpinner'
import { EmptyState } from '@/components/common/EmptyState'
import DownloadIcon from '@mui/icons-material/Download'
import TrendingUpIcon from '@mui/icons-material/TrendingUp'
import TrendingDownIcon from '@mui/icons-material/TrendingDown'
import AssessmentIcon from '@mui/icons-material/Assessment'
import PeopleIcon from '@mui/icons-material/People'
import AttachMoneyIcon from '@mui/icons-material/AttachMoney'
import ReceiptIcon from '@mui/icons-material/Receipt'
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
import { format, subDays, subMonths, subWeeks } from 'date-fns'
import { ru } from 'date-fns/locale'

const COLORS = ['#0088FE', '#00C49F', '#FFBB28', '#FF8042', '#8884d8', '#82CA9D']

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

const PaidServicesReportsPage = () => {
  const [tabValue, setTabValue] = useState(0)
  const [startDate, setStartDate] = useState<string>(
    new Date(Date.now() - 30 * 24 * 60 * 60 * 1000).toISOString().split('T')[0]
  )
  const [endDate, setEndDate] = useState<string>(new Date().toISOString().split('T')[0])
  const [period, setPeriod] = useState<ReportPeriod>(ReportPeriod.Month)
  const [selectedPatientIds, setSelectedPatientIds] = useState<string[]>([])

  const dateRange = useMemo(() => {
    const start = new Date(startDate)
    const end = new Date(endDate)
    end.setHours(23, 59, 59, 999)
    return { start, end }
  }, [startDate, endDate])

  const { data: report, isLoading, error } = useQuery<PaidServicesReportDto>({
    queryKey: ['paid-services-report', startDate, endDate, period, selectedPatientIds],
    queryFn: () =>
      paidServicesReportsService.getPaidServicesReport(
        dateRange.start,
        dateRange.end,
        period,
        selectedPatientIds.length > 0 ? selectedPatientIds : undefined
      ),
  })

  const { data: popularity, isLoading: isLoadingPopularity } = useQuery<ServicePopularityDto[]>({
    queryKey: ['paid-services-popularity', startDate, endDate],
    queryFn: () => paidServicesReportsService.getServicePopularity(dateRange.start, dateRange.end),
  })

  const handleQuickDateRange = (range: 'today' | 'week' | 'month' | 'quarter') => {
    const today = new Date()
    switch (range) {
      case 'today':
        setStartDate(today.toISOString().split('T')[0])
        setEndDate(today.toISOString().split('T')[0])
        setPeriod(ReportPeriod.Day)
        break
      case 'week':
        setStartDate(subWeeks(today, 1).toISOString().split('T')[0])
        setEndDate(today.toISOString().split('T')[0])
        setPeriod(ReportPeriod.Week)
        break
      case 'month':
        setStartDate(subMonths(today, 1).toISOString().split('T')[0])
        setEndDate(today.toISOString().split('T')[0])
        setPeriod(ReportPeriod.Month)
        break
      case 'quarter':
        setStartDate(subMonths(today, 3).toISOString().split('T')[0])
        setEndDate(today.toISOString().split('T')[0])
        setPeriod(ReportPeriod.Month)
        break
    }
  }

  if (isLoading) {
    return <LoadingSpinner />
  }

  if (error) {
    return (
      <Alert severity="error">
        Ошибка загрузки отчета: {(error as Error).message}
      </Alert>
    )
  }

  return (
    <Box>
      <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', mb: 3 }}>
        <Typography variant="h4">Отчеты по платным услугам</Typography>
        <Button variant="outlined" startIcon={<DownloadIcon />}>
          Экспорт
        </Button>
      </Box>

      {/* Фильтры */}
      <Paper sx={{ p: 2, mb: 3 }}>
        <Grid container spacing={2} alignItems="center">
          <Grid item xs={12} sm={6} md={2}>
            <TextField
              fullWidth
              type="date"
              label="Начало периода"
              value={startDate}
              onChange={(e) => setStartDate(e.target.value)}
              InputLabelProps={{ shrink: true }}
            />
          </Grid>
          <Grid item xs={12} sm={6} md={2}>
            <TextField
              fullWidth
              type="date"
              label="Конец периода"
              value={endDate}
              onChange={(e) => setEndDate(e.target.value)}
              InputLabelProps={{ shrink: true }}
            />
          </Grid>
          <Grid item xs={12} sm={6} md={2}>
            <FormControl fullWidth>
              <InputLabel>Период</InputLabel>
              <Select value={period} label="Период" onChange={(e) => setPeriod(e.target.value as ReportPeriod)}>
                <MenuItem value={ReportPeriod.Day}>День</MenuItem>
                <MenuItem value={ReportPeriod.Week}>Неделя</MenuItem>
                <MenuItem value={ReportPeriod.Month}>Месяц</MenuItem>
                <MenuItem value={ReportPeriod.Custom}>Произвольный</MenuItem>
              </Select>
            </FormControl>
          </Grid>
          <Grid item xs={12} sm={6} md={6}>
            <Stack direction="row" spacing={1}>
              <Button size="small" variant="outlined" onClick={() => handleQuickDateRange('today')}>
                Сегодня
              </Button>
              <Button size="small" variant="outlined" onClick={() => handleQuickDateRange('week')}>
                Неделя
              </Button>
              <Button size="small" variant="outlined" onClick={() => handleQuickDateRange('month')}>
                Месяц
              </Button>
              <Button size="small" variant="outlined" onClick={() => handleQuickDateRange('quarter')}>
                Квартал
              </Button>
            </Stack>
          </Grid>
        </Grid>
      </Paper>

      {/* Общая статистика */}
      {report && (
        <Grid container spacing={3} sx={{ mb: 3 }}>
          <Grid item xs={12} sm={6} md={3}>
            <Card>
              <CardContent>
                <Typography variant="caption" color="text.secondary" gutterBottom>
                  Всего платных услуг
                </Typography>
                <Typography variant="h4">{report.totalPaidServices}</Typography>
                <Typography variant="body2" color="text.secondary">
                  Уникальных услуг: {report.uniqueServices}
                </Typography>
              </CardContent>
            </Card>
          </Grid>
          <Grid item xs={12} sm={6} md={3}>
            <Card>
              <CardContent>
                <Typography variant="caption" color="text.secondary" gutterBottom>
                  Выручка
                </Typography>
                <Typography variant="h4" color="success.main">
                  {report.totalRevenue.toLocaleString('ru-RU')} ₽
                </Typography>
                <Typography variant="body2" color="text.secondary">
                  Оплачено: {report.totalPaidAmount.toLocaleString('ru-RU')} ₽
                </Typography>
              </CardContent>
            </Card>
          </Grid>
          <Grid item xs={12} sm={6} md={3}>
            <Card>
              <CardContent>
                <Typography variant="caption" color="text.secondary" gutterBottom>
                  Пациентов
                </Typography>
                <Typography variant="h4">{report.uniquePatients}</Typography>
                <Typography variant="body2" color="text.secondary">
                  Получили платные услуги
                </Typography>
              </CardContent>
            </Card>
          </Grid>
          <Grid item xs={12} sm={6} md={3}>
            <Card>
              <CardContent>
                <Typography variant="caption" color="text.secondary" gutterBottom>
                  Счетов
                </Typography>
                <Typography variant="h4">{report.totalInvoices}</Typography>
                <Typography variant="body2" color="text.secondary">
                  Ожидает оплаты: {report.totalPendingAmount.toLocaleString('ru-RU')} ₽
                </Typography>
              </CardContent>
            </Card>
          </Grid>
        </Grid>
      )}

      {/* Вкладки */}
      <Paper>
        <Tabs value={tabValue} onChange={(_, v) => setTabValue(v)}>
          <Tab icon={<AssessmentIcon />} iconPosition="start" label="Обзор" />
          <Tab icon={<TrendingUpIcon />} iconPosition="start" label="Популярность" />
          <Tab icon={<PeopleIcon />} iconPosition="start" label="По пациентам" />
          <Tab icon={<ReceiptIcon />} iconPosition="start" label="Биллинг" />
        </Tabs>

        <TabPanel value={tabValue} index={0}>
          {/* Статистика по периодам */}
          {report && report.periodStatistics.length > 0 && (
            <Box sx={{ mb: 4 }}>
              <Typography variant="h6" gutterBottom>
                Динамика по периодам
              </Typography>
              <ResponsiveContainer width="100%" height={300}>
                <BarChart data={report.periodStatistics}>
                  <CartesianGrid strokeDasharray="3 3" />
                  <XAxis dataKey="periodLabel" />
                  <YAxis yAxisId="left" />
                  <YAxis yAxisId="right" orientation="right" />
                  <Tooltip />
                  <Legend />
                  <Bar yAxisId="left" dataKey="servicesCount" fill="#8884d8" name="Количество услуг" />
                  <Bar yAxisId="right" dataKey="revenue" fill="#82ca9d" name="Выручка (₽)" />
                </BarChart>
              </ResponsiveContainer>
            </Box>
          )}

          {/* Таблица по периодам */}
          {report && report.periodStatistics.length > 0 && (
            <TableContainer component={Paper}>
              <Table>
                <TableHead>
                  <TableRow>
                    <TableCell>Период</TableCell>
                    <TableCell align="right">Услуг</TableCell>
                    <TableCell align="right">Пациентов</TableCell>
                    <TableCell align="right">Выручка (₽)</TableCell>
                  </TableRow>
                </TableHead>
                <TableBody>
                  {report.periodStatistics.map((stat, idx) => (
                    <TableRow key={idx}>
                      <TableCell>{stat.periodLabel}</TableCell>
                      <TableCell align="right">{stat.servicesCount}</TableCell>
                      <TableCell align="right">{stat.patientsCount}</TableCell>
                      <TableCell align="right">{stat.revenue.toLocaleString('ru-RU')}</TableCell>
                    </TableRow>
                  ))}
                </TableBody>
              </Table>
            </TableContainer>
          )}
        </TabPanel>

        <TabPanel value={tabValue} index={1}>
          {/* Популярность услуг */}
          {isLoadingPopularity ? (
            <LoadingSpinner />
          ) : popularity && popularity.length > 0 ? (
            <>
              <Box sx={{ mb: 4 }}>
                <Typography variant="h6" gutterBottom>
                  Топ-10 самых популярных платных услуг
                </Typography>
                <ResponsiveContainer width="100%" height={400}>
                  <BarChart data={popularity.slice(0, 10)} layout="vertical">
                    <CartesianGrid strokeDasharray="3 3" />
                    <XAxis type="number" />
                    <YAxis dataKey="serviceName" type="category" width={200} />
                    <Tooltip />
                    <Legend />
                    <Bar dataKey="orderCount" fill="#8884d8" name="Количество заказов" />
                    <Bar dataKey="patientCount" fill="#82ca9d" name="Уникальных пациентов" />
                  </BarChart>
                </ResponsiveContainer>
              </Box>

              <TableContainer component={Paper}>
                <Table>
                  <TableHead>
                    <TableRow>
                      <TableCell>Услуга</TableCell>
                      <TableCell>Код</TableCell>
                      <TableCell align="right">Заказов</TableCell>
                      <TableCell align="right">Пациентов</TableCell>
                      <TableCell align="right">Выручка (₽)</TableCell>
                      <TableCell align="right">Средняя цена (₽)</TableCell>
                      <TableCell align="right">Популярность</TableCell>
                      <TableCell align="right">Тренд</TableCell>
                    </TableRow>
                  </TableHead>
                  <TableBody>
                    {popularity.map((service) => (
                      <TableRow key={service.serviceId}>
                        <TableCell>{service.serviceName}</TableCell>
                        <TableCell>
                          <Chip label={service.serviceCode} size="small" variant="outlined" />
                        </TableCell>
                        <TableCell align="right">{service.orderCount}</TableCell>
                        <TableCell align="right">{service.patientCount}</TableCell>
                        <TableCell align="right">{service.totalRevenue.toLocaleString('ru-RU')}</TableCell>
                        <TableCell align="right">{service.averagePrice.toLocaleString('ru-RU')}</TableCell>
                        <TableCell align="right">
                          <LinearProgress
                            variant="determinate"
                            value={service.popularityScore}
                            sx={{ height: 8, borderRadius: 4 }}
                          />
                          <Typography variant="caption" color="text.secondary">
                            {service.popularityScore.toFixed(1)}%
                          </Typography>
                        </TableCell>
                        <TableCell align="right">
                          <Box sx={{ display: 'flex', alignItems: 'center', justifyContent: 'flex-end', gap: 0.5 }}>
                            {service.demandTrend > 0 ? (
                              <TrendingUpIcon color="success" fontSize="small" />
                            ) : service.demandTrend < 0 ? (
                              <TrendingDownIcon color="error" fontSize="small" />
                            ) : null}
                            <Typography
                              variant="body2"
                              color={service.demandTrend > 0 ? 'success.main' : service.demandTrend < 0 ? 'error.main' : 'text.secondary'}
                            >
                              {service.demandTrend > 0 ? '+' : ''}
                              {service.demandTrend.toFixed(1)}%
                            </Typography>
                          </Box>
                        </TableCell>
                      </TableRow>
                    ))}
                  </TableBody>
                </Table>
              </TableContainer>
            </>
          ) : (
            <EmptyState
              illustrationType="reports"
              title="Нет данных о популярности"
              description="За выбранный период нет данных о популярности платных услуг"
            />
          )}
        </TabPanel>

        <TabPanel value={tabValue} index={2}>
          {/* По пациентам */}
          {report && report.patients && report.patients.length > 0 ? (
            <TableContainer component={Paper}>
              <Table>
                <TableHead>
                  <TableRow>
                    <TableCell>Пациент</TableCell>
                    <TableCell align="right">Услуг</TableCell>
                    <TableCell align="right">Сумма (₽)</TableCell>
                    <TableCell>Действия</TableCell>
                  </TableRow>
                </TableHead>
                <TableBody>
                  {report.patients.map((patient) => (
                    <TableRow key={patient.patientId}>
                      <TableCell>{patient.patientName}</TableCell>
                      <TableCell align="right">{patient.servicesCount}</TableCell>
                      <TableCell align="right">{patient.totalAmount.toLocaleString('ru-RU')}</TableCell>
                      <TableCell>
                        <Button size="small" variant="outlined">
                          Детали
                        </Button>
                      </TableCell>
                    </TableRow>
                  ))}
                </TableBody>
              </Table>
            </TableContainer>
          ) : (
            <EmptyState
              illustrationType="patients"
              title="Нет данных по пациентам"
              description="За выбранный период нет данных о платных услугах по пациентам"
            />
          )}
        </TabPanel>

        <TabPanel value={tabValue} index={3}>
          {/* Биллинг */}
          {report && report.invoices.length > 0 ? (
            <TableContainer component={Paper}>
              <Table>
                <TableHead>
                  <TableRow>
                    <TableCell>Номер счета</TableCell>
                    <TableCell>Пациент</TableCell>
                    <TableCell>Дата</TableCell>
                    <TableCell align="right">Сумма (₽)</TableCell>
                    <TableCell align="right">Оплачено (₽)</TableCell>
                    <TableCell>Статус</TableCell>
                    <TableCell align="right">Услуг</TableCell>
                  </TableRow>
                </TableHead>
                <TableBody>
                  {report.invoices.map((invoice) => (
                    <TableRow key={invoice.invoiceId}>
                      <TableCell>
                        <Chip label={invoice.invoiceNumber} size="small" variant="outlined" />
                      </TableCell>
                      <TableCell>{invoice.patientName}</TableCell>
                      <TableCell>{format(new Date(invoice.issueDate), 'dd.MM.yyyy', { locale: ru })}</TableCell>
                      <TableCell align="right">{invoice.totalAmount.toLocaleString('ru-RU')}</TableCell>
                      <TableCell align="right">{invoice.paidAmount.toLocaleString('ru-RU')}</TableCell>
                      <TableCell>
                        <Chip
                          label={invoice.status}
                          size="small"
                          color={
                            invoice.status === 'Paid'
                              ? 'success'
                              : invoice.status === 'PartiallyPaid'
                                ? 'warning'
                                : 'default'
                          }
                        />
                      </TableCell>
                      <TableCell align="right">{invoice.paidServicesCount}</TableCell>
                    </TableRow>
                  ))}
                </TableBody>
              </Table>
            </TableContainer>
          ) : (
            <EmptyState
              illustrationType="reports"
              title="Нет счетов"
              description="За выбранный период нет счетов по платным услугам"
            />
          )}
        </TabPanel>
      </Paper>
    </Box>
  )
}

export default PaidServicesReportsPage

