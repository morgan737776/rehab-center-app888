import { useState, useMemo } from 'react'
import { useQuery } from '@tanstack/react-query'
import {
  Box,
  Grid,
  Paper,
  Typography,
  Card,
  CardContent,
  Chip,
  Stack,
  Divider,
  Button,
  Menu,
  MenuItem,
  ListItemIcon,
  ListItemText,
  FormControl,
  InputLabel,
  Select,
  TextField,
} from '@mui/material'
import {
  PieChart,
  Pie,
  Cell,
  BarChart,
  Bar,
  LineChart,
  Line,
  ComposedChart,
  Area,
  XAxis,
  YAxis,
  CartesianGrid,
  Tooltip,
  Legend,
  ResponsiveContainer,
} from 'recharts'
import { contractsService } from '@/services/contracts.service'
import { ContractType, ContractTypeLabels, ReferralSourceLabels, DisabilityGroupLabels } from '@/types/contracts'
import { LoadingSpinner } from '../common/LoadingSpinner'
import { Alert } from '@mui/material'
import DownloadIcon from '@mui/icons-material/Download'
import PictureAsPdfIcon from '@mui/icons-material/PictureAsPdf'
import TableChartIcon from '@mui/icons-material/TableChart'
import DescriptionIcon from '@mui/icons-material/Description'
import { format, subWeeks, subMonths, startOfYear, startOfQuarter, startOfMonth } from 'date-fns'
import { ru } from 'date-fns/locale'
import { jsPDF } from 'jspdf'
import autoTable from 'jspdf-autotable'

const COLORS = ['#0088FE', '#00C49F', '#FFBB28', '#FF8042', '#8884d8', '#82CA9D', '#FF6B6B', '#4ECDC4']

interface EnhancedContractAnalyticsProps {
  contractType: ContractType
}

type PeriodType = 'week' | 'month' | 'quarter' | 'year' | 'custom'

export const EnhancedContractAnalytics: React.FC<EnhancedContractAnalyticsProps> = ({ contractType }) => {
  const [period, setPeriod] = useState<PeriodType>('month')
  const [startDate, setStartDate] = useState<Date | null>(null)
  const [endDate, setEndDate] = useState<Date | null>(null)
  const [exportMenuAnchor, setExportMenuAnchor] = useState<null | HTMLElement>(null)

  // Вычисляем диапазон дат
  const dateRange = useMemo(() => {
    const end = endDate || new Date()
    let start = startDate

    if (!start) {
      start = new Date()
      switch (period) {
        case 'week':
          start = subWeeks(start, 1)
          break
        case 'month':
          start = startOfMonth(subMonths(start, 1))
          break
        case 'quarter':
          start = startOfQuarter(subMonths(start, 3))
          break
        case 'year':
          start = startOfYear(subMonths(start, 12))
          break
        default:
          start = startOfMonth(subMonths(start, 1))
      }
    }

    start.setHours(0, 0, 0, 0)
    end.setHours(23, 59, 59, 999)

    return { start, end }
  }, [period, startDate, endDate])

  const { data, isLoading, error, refetch } = useQuery({
    queryKey: ['contracts-analytics', contractType, dateRange.start.toISOString(), dateRange.end.toISOString()],
    queryFn: () =>
      contractsService.getAnalytics(
        contractType,
        dateRange.start.toISOString(),
        dateRange.end.toISOString()
      ),
    staleTime: 5 * 60 * 1000,
  })

  // Определяем, какие данные использовать в зависимости от периода
  const trendData = useMemo(() => {
    if (!data) return { trend: {}, courses: {}, label: 'Месяц' }

    switch (period) {
      case 'week':
        return {
          trend: data.dailyTrend || {},
          courses: data.dailyCourses || {},
          label: 'День',
        }
      case 'month':
        return {
          trend: data.weeklyTrend || data.monthlyTrend || {},
          courses: data.weeklyCourses || data.monthlyCourses || {},
          label: 'Неделя',
        }
      case 'quarter':
        return {
          trend: data.monthlyTrend || {},
          courses: data.monthlyCourses || {},
          label: 'Месяц',
        }
      case 'year':
        return {
          trend: data.quarterlyTrend || data.monthlyTrend || {},
          courses: data.quarterlyCourses || data.monthlyCourses || {},
          label: 'Квартал',
        }
      default:
        return {
          trend: data.monthlyTrend || {},
          courses: data.monthlyCourses || {},
          label: 'Месяц',
        }
    }
  }, [data, period])

  // Подготовка данных для графиков
  const chartData = useMemo(() => {
    if (!data) return []
    const trendEntries = Object.entries(trendData.trend).sort(([a], [b]) => a.localeCompare(b))
    const coursesEntries = Object.entries(trendData.courses || {})
    const coursesMap = new Map(coursesEntries)

    return trendEntries.map(([key, value]) => ({
      период: key,
      договоры: value,
      курсы: coursesMap.get(key) || 0,
    }))
  }, [data, trendData])

  const referralData = useMemo(() => {
    if (!data) return []
    return Object.entries(data.referralSourceDistribution)
      .map(([key, value]) => ({
        name: ReferralSourceLabels[key as keyof typeof ReferralSourceLabels] || key,
        value,
      }))
      .sort((a, b) => b.value - a.value)
  }, [data])

  const disabilityData = useMemo(() => {
    if (!data) return []
    return Object.entries(data.disabilityGroupDistribution || {})
      .map(([key, value]) => ({
        name: DisabilityGroupLabels[key as keyof typeof DisabilityGroupLabels] || key,
        value,
      }))
      .sort((a, b) => b.value - a.value)
  }, [data])

  const genderData = useMemo(() => {
    if (!data?.genderDistribution) return []
    return Object.entries(data.genderDistribution)
      .map(([key, value]) => ({
        name: key === 'Male' ? 'Мужской' : 'Женский',
        value,
      }))
      .sort((a, b) => b.value - a.value)
  }, [data])

  const ageGroupData = useMemo(() => {
    if (!data?.ageGroupDistribution) return []
    return Object.entries(data.ageGroupDistribution)
      .map(([key, value]) => ({
        name: key,
        value,
      }))
      .sort((a, b) => {
        const order = ['0-18', '19-30', '31-50', '51-70', '71+']
        return order.indexOf(a.name) - order.indexOf(b.name)
      })
  }, [data])

  // Функция экспорта
  const handleExport = async (format: 'pdf' | 'excel' | 'csv') => {
    if (!data) return

    const typeLabel = ContractTypeLabels[contractType] || 'Договоры'
    const periodLabel =
      period === 'week'
        ? 'Неделя'
        : period === 'month'
        ? 'Месяц'
        : period === 'quarter'
        ? 'Квартал'
        : period === 'year'
        ? 'Год'
        : 'Произвольный период'
    const dateStr = format(new Date(), 'yyyy-MM-dd', { locale: ru })

    if (format === 'pdf') {
      const doc = new jsPDF('landscape', 'mm', 'a4')
      
      // Заголовок
      doc.setFontSize(18)
      doc.text(`Аналитика по договорам: ${typeLabel}`, 14, 15)
      doc.setFontSize(12)
      doc.text(`Период: ${periodLabel}`, 14, 22)
      doc.text(
        `Даты: ${format(dateRange.start, 'dd.MM.yyyy', { locale: ru })} - ${format(dateRange.end, 'dd.MM.yyyy', { locale: ru })}`,
        14,
        28
      )

      // Сводная статистика
      let yPos = 40
      doc.setFontSize(14)
      doc.text('Сводная статистика', 14, yPos)
      yPos += 8

      const summaryData = [
        ['Показатель', 'Значение'],
        ['Всего договоров', data.summary.totalContracts.toString()],
        ['Всего курсов', data.summary.totalCourses.toString()],
        ['Первичных курсов', data.summary.primaryCourses.toString()],
        ['Повторных курсов', data.summary.repeatCourses.toString()],
      ]

      if (data.summary.averageCoursesPerContract) {
        summaryData.push(['Среднее курсов на договор', data.summary.averageCoursesPerContract.toFixed(2)])
      }
      if (data.summary.averageAge) {
        summaryData.push(['Средний возраст пациентов', `${data.summary.averageAge.toFixed(1)} лет`])
      }
      if (data.summary.averageProceduresPerContract) {
        summaryData.push(['Среднее процедур на договор', data.summary.averageProceduresPerContract.toFixed(1)])
      }
      if (data.summary.primaryCoursesPercentage !== undefined) {
        summaryData.push(['Процент первичных курсов', `${data.summary.primaryCoursesPercentage.toFixed(1)}%`])
      }
      if (data.summary.repeatCoursesPercentage !== undefined) {
        summaryData.push(['Процент повторных курсов', `${data.summary.repeatCoursesPercentage.toFixed(1)}%`])
      }

      autoTable(doc, {
        head: [summaryData[0]],
        body: summaryData.slice(1),
        startY: yPos,
        theme: 'striped',
        headStyles: { fillColor: [66, 133, 202] },
      })

      yPos = (doc as any).lastAutoTable.finalY + 15

      // Распределение по источникам направления
      if (referralData.length > 0) {
        doc.setFontSize(14)
        doc.text('Распределение по источникам направления', 14, yPos)
        yPos += 8

        const referralTableData = [['Источник', 'Количество']]
        referralData.forEach((item) => {
          referralTableData.push([item.name, item.value.toString()])
        })

        autoTable(doc, {
          head: [referralTableData[0]],
          body: referralTableData.slice(1),
          startY: yPos,
          theme: 'striped',
          headStyles: { fillColor: [66, 133, 202] },
        })

        yPos = (doc as any).lastAutoTable.finalY + 15
      }

      // Распределение по группам инвалидности
      if (disabilityData.length > 0) {
        doc.setFontSize(14)
        doc.text('Распределение по группам инвалидности', 14, yPos)
        yPos += 8

        const disabilityTableData = [['Группа', 'Количество']]
        disabilityData.forEach((item) => {
          disabilityTableData.push([item.name, item.value.toString()])
        })

        autoTable(doc, {
          head: [disabilityTableData[0]],
          body: disabilityTableData.slice(1),
          startY: yPos,
          theme: 'striped',
          headStyles: { fillColor: [66, 133, 202] },
        })
      }

      doc.save(`analytics_${typeLabel.replace(/\s+/g, '_')}_${dateStr}.pdf`)
      setExportMenuAnchor(null)
      return
    }

    // CSV/Excel экспорт
    const headers = ['Период', 'Договоры', 'Курсы']
    const rows = chartData.map((row) => [
      row.период,
      row.договоры.toString(),
      row.курсы.toString(),
    ])

    const csvContent = [
      headers.join(';'),
      ...rows.map((row) => row.map((cell) => `"${String(cell).replace(/"/g, '""')}"`).join(';')),
    ].join('\n')

    const BOM = '\uFEFF'
    const blob = new Blob([BOM + csvContent], {
      type: format === 'csv' ? 'text/csv;charset=utf-8;' : 'application/vnd.ms-excel;charset=utf-8',
      endings: 'native',
    })

    const link = document.createElement('a')
    link.href = URL.createObjectURL(blob)
    const fileName = `analytics_${typeLabel.replace(/\s+/g, '_')}_${dateStr}.${format === 'csv' ? 'csv' : 'xlsx'}`
    link.download = fileName
    document.body.appendChild(link)
    link.click()
    document.body.removeChild(link)
    URL.revokeObjectURL(link.href)

    setExportMenuAnchor(null)
  }

  if (isLoading) {
    return <LoadingSpinner />
  }

  if (error) {
    return (
      <Alert severity="error">
        Ошибка при загрузке аналитики: {(error as Error).message}
      </Alert>
    )
  }

  if (!data) {
    return null
  }

  const { summary } = data

  return (
    <Box sx={{ mb: 3 }}>
      {/* Фильтры и экспорт */}
      <Paper sx={{ p: 2, mb: 2 }}>
        <Grid container spacing={2} alignItems="center">
          <Grid item xs={12} sm={6} md={4}>
            <FormControl fullWidth size="small">
              <InputLabel>Период</InputLabel>
              <Select
                value={period}
                label="Период"
                onChange={(e) => {
                  setPeriod(e.target.value as PeriodType)
                  if (e.target.value !== 'custom') {
                    setStartDate(null)
                    setEndDate(null)
                  }
                }}
              >
                <MenuItem value="week">Неделя</MenuItem>
                <MenuItem value="month">Месяц</MenuItem>
                <MenuItem value="quarter">Квартал</MenuItem>
                <MenuItem value="year">Год</MenuItem>
                <MenuItem value="custom">Произвольный период</MenuItem>
              </Select>
            </FormControl>
          </Grid>
          {period === 'custom' && (
            <>
              <Grid item xs={12} sm={6} md={3}>
                <TextField
                  fullWidth
                  size="small"
                  label="Дата начала"
                  type="date"
                  value={startDate ? format(startDate, 'yyyy-MM-dd') : ''}
                  onChange={(e) => setStartDate(e.target.value ? new Date(e.target.value) : null)}
                  InputLabelProps={{ shrink: true }}
                />
              </Grid>
              <Grid item xs={12} sm={6} md={3}>
                <TextField
                  fullWidth
                  size="small"
                  label="Дата окончания"
                  type="date"
                  value={endDate ? format(endDate, 'yyyy-MM-dd') : ''}
                  onChange={(e) => setEndDate(e.target.value ? new Date(e.target.value) : null)}
                  InputLabelProps={{ shrink: true }}
                />
              </Grid>
            </>
          )}
          <Grid item xs={12} sm={6} md={period === 'custom' ? 2 : 8}>
            <Stack direction="row" spacing={1} justifyContent="flex-end">
              <Button
                variant="outlined"
                startIcon={<DownloadIcon />}
                onClick={(e) => setExportMenuAnchor(e.currentTarget)}
              >
                Экспорт
              </Button>
            </Stack>
          </Grid>
        </Grid>
      </Paper>

      <Menu
        anchorEl={exportMenuAnchor}
        open={Boolean(exportMenuAnchor)}
        onClose={() => setExportMenuAnchor(null)}
      >
        <MenuItem onClick={() => handleExport('pdf')}>
          <ListItemIcon>
            <PictureAsPdfIcon fontSize="small" />
          </ListItemIcon>
          <ListItemText>Экспорт в PDF</ListItemText>
        </MenuItem>
        <MenuItem onClick={() => handleExport('excel')}>
          <ListItemIcon>
            <TableChartIcon fontSize="small" />
          </ListItemIcon>
          <ListItemText>Экспорт в Excel</ListItemText>
        </MenuItem>
        <MenuItem onClick={() => handleExport('csv')}>
          <ListItemIcon>
            <DescriptionIcon fontSize="small" />
          </ListItemIcon>
          <ListItemText>Экспорт в CSV</ListItemText>
        </MenuItem>
      </Menu>

      {/* Метрики */}
      <Grid container spacing={1.5} sx={{ mb: 2 }}>
        <Grid item xs={6} sm={4} md={2}>
          <Card sx={{ height: '100%', background: 'linear-gradient(135deg, #667eea 0%, #764ba2 100%)' }}>
            <CardContent sx={{ p: 1.5, '&:last-child': { pb: 1.5 } }}>
              <Typography variant="caption" color="rgba(255,255,255,0.8)" sx={{ display: 'block', mb: 0.5 }}>
                Договоров
              </Typography>
              <Typography variant="h5" sx={{ color: 'white', fontWeight: 'bold', lineHeight: 1.2 }}>
                {summary.totalContracts}
              </Typography>
            </CardContent>
          </Card>
        </Grid>
        <Grid item xs={6} sm={4} md={2}>
          <Card sx={{ height: '100%', background: 'linear-gradient(135deg, #4facfe 0%, #00f2fe 100%)' }}>
            <CardContent sx={{ p: 1.5, '&:last-child': { pb: 1.5 } }}>
              <Typography variant="caption" color="rgba(255,255,255,0.8)" sx={{ display: 'block', mb: 0.5 }}>
                Всего курсов
              </Typography>
              <Typography variant="h5" sx={{ color: 'white', fontWeight: 'bold', lineHeight: 1.2 }}>
                {summary.totalCourses}
              </Typography>
            </CardContent>
          </Card>
        </Grid>
        <Grid item xs={6} sm={4} md={2}>
          <Card sx={{ height: '100%', background: 'linear-gradient(135deg, #fa709a 0%, #fee140 100%)' }}>
            <CardContent sx={{ p: 1.5, '&:last-child': { pb: 1.5 } }}>
              <Typography variant="caption" color="rgba(255,255,255,0.8)" sx={{ display: 'block', mb: 0.5 }}>
                Средний возраст
              </Typography>
              <Typography variant="h5" sx={{ color: 'white', fontWeight: 'bold', lineHeight: 1.2 }}>
                {summary.averageAge
                  ? `${summary.averageAge.toFixed(1)} лет`
                  : '-'}
              </Typography>
            </CardContent>
          </Card>
        </Grid>
        <Grid item xs={6} sm={4} md={2}>
          <Card sx={{ height: '100%', background: 'linear-gradient(135deg, #30cfd0 0%, #330867 100%)' }}>
            <CardContent sx={{ p: 1.5, '&:last-child': { pb: 1.5 } }}>
              <Typography variant="caption" color="rgba(255,255,255,0.8)" sx={{ display: 'block', mb: 0.5 }}>
                Курсов/договор
              </Typography>
              <Typography variant="h5" sx={{ color: 'white', fontWeight: 'bold', lineHeight: 1.2 }}>
                {summary.averageCoursesPerContract
                  ? summary.averageCoursesPerContract.toFixed(2)
                  : summary.totalContracts > 0
                  ? (summary.totalCourses / summary.totalContracts).toFixed(2)
                  : '0.00'}
              </Typography>
            </CardContent>
          </Card>
        </Grid>
        <Grid item xs={6} sm={4} md={2}>
          <Card sx={{ height: '100%', background: 'linear-gradient(135deg, #a8edea 0%, #fed6e3 100%)' }}>
            <CardContent sx={{ p: 1.5, '&:last-child': { pb: 1.5 } }}>
              <Typography variant="caption" color="rgba(255,255,255,0.8)" sx={{ display: 'block', mb: 0.5 }}>
                Процедур/договор
              </Typography>
              <Typography variant="h5" sx={{ color: 'white', fontWeight: 'bold', lineHeight: 1.2 }}>
                {summary.averageProceduresPerContract
                  ? summary.averageProceduresPerContract.toFixed(1)
                  : '-'}
              </Typography>
            </CardContent>
          </Card>
        </Grid>
        <Grid item xs={6} sm={4} md={2}>
          <Card sx={{ height: '100%', background: 'linear-gradient(135deg, #ff9a9e 0%, #fecfef 100%)' }}>
            <CardContent sx={{ p: 1.5, '&:last-child': { pb: 1.5 } }}>
              <Typography variant="caption" color="rgba(255,255,255,0.8)" sx={{ display: 'block', mb: 0.5 }}>
                Первичных
              </Typography>
              <Typography variant="h5" sx={{ color: 'white', fontWeight: 'bold', lineHeight: 1.2 }}>
                {summary.primaryCourses}
                {summary.primaryCoursesPercentage !== undefined && (
                  <Typography component="span" variant="caption" sx={{ ml: 0.5, opacity: 0.9 }}>
                    ({summary.primaryCoursesPercentage.toFixed(1)}%)
                  </Typography>
                )}
              </Typography>
            </CardContent>
          </Card>
        </Grid>
      </Grid>

      {/* Графики */}
      <Grid container spacing={1.5}>
        {/* Динамика */}
        {chartData.length > 0 && (
          <Grid item xs={12} md={8}>
            <Paper sx={{ p: 2, height: '100%' }}>
              <Typography variant="h6" fontWeight="bold" gutterBottom>
                Динамика договоров и курсов
              </Typography>
              <ResponsiveContainer width="100%" height={300}>
                <ComposedChart data={chartData}>
                  <CartesianGrid strokeDasharray="3 3" stroke="#f0f0f0" />
                  <XAxis
                    dataKey="период"
                    tick={{ fontSize: 10 }}
                    angle={-45}
                    textAnchor="end"
                    height={80}
                  />
                  <YAxis yAxisId="left" tick={{ fontSize: 10 }} />
                  <YAxis yAxisId="right" orientation="right" tick={{ fontSize: 10 }} />
                  <Tooltip
                    formatter={(value: number, name: string) => {
                      if (name === 'договоры') return [`${value} договоров`, 'Договоры']
                      if (name === 'курсы') return [`${value} курсов`, 'Курсы']
                      return [value, name]
                    }}
                    labelStyle={{ fontSize: 11 }}
                    contentStyle={{ fontSize: 11 }}
                  />
                  <Legend wrapperStyle={{ fontSize: 11, paddingTop: 10 }} />
                  <Area
                    yAxisId="left"
                    type="monotone"
                    dataKey="договоры"
                    fill="#0088FE"
                    fillOpacity={0.3}
                    stroke="#0088FE"
                    strokeWidth={2}
                    name="Договоры"
                  />
                  <Bar
                    yAxisId="right"
                    dataKey="курсы"
                    fill="#00C49F"
                    name="Курсы"
                    radius={[4, 4, 0, 0]}
                  />
                </ComposedChart>
              </ResponsiveContainer>
            </Paper>
          </Grid>
        )}

        {/* Источники направления */}
        {referralData.length > 0 && (
          <Grid item xs={12} md={4}>
            <Paper sx={{ p: 2, height: '100%' }}>
              <Typography variant="h6" fontWeight="bold" gutterBottom>
                Источники направления
              </Typography>
              <ResponsiveContainer width="100%" height={300}>
                <PieChart>
                  <Pie
                    data={referralData}
                    cx="50%"
                    cy="50%"
                    labelLine={false}
                    label={({ name, percent }) => (percent > 0.05 ? `${(percent * 100).toFixed(0)}%` : '')}
                    outerRadius={80}
                    innerRadius={40}
                    fill="#8884d8"
                    dataKey="value"
                  >
                    {referralData.map((_, index) => (
                      <Cell key={`cell-${index}`} fill={COLORS[index % COLORS.length]} />
                    ))}
                  </Pie>
                  <Tooltip formatter={(value: number) => `${value} договоров`} />
                </PieChart>
              </ResponsiveContainer>
              <Box sx={{ mt: 1, display: 'flex', flexWrap: 'wrap', gap: 0.5, justifyContent: 'center' }}>
                {referralData.map((item, index) => (
                  <Chip
                    key={item.name}
                    label={`${item.name}: ${item.value}`}
                    size="small"
                    sx={{
                      bgcolor: COLORS[index % COLORS.length],
                      color: 'white',
                      fontSize: '0.7rem',
                      height: 20,
                    }}
                  />
                ))}
              </Box>
            </Paper>
          </Grid>
        )}

        {/* Группы инвалидности */}
        {disabilityData.length > 0 && (
          <Grid item xs={12} md={6}>
            <Paper sx={{ p: 2, height: '100%' }}>
              <Typography variant="h6" fontWeight="bold" gutterBottom>
                Группы инвалидности
              </Typography>
              <ResponsiveContainer width="100%" height={250}>
                <BarChart
                  data={disabilityData}
                  layout="vertical"
                  margin={{ top: 5, right: 10, left: 10, bottom: 5 }}
                >
                  <CartesianGrid strokeDasharray="3 3" stroke="#f0f0f0" />
                  <XAxis type="number" tick={{ fontSize: 10 }} />
                  <YAxis dataKey="name" type="category" tick={{ fontSize: 10 }} width={80} />
                  <Tooltip formatter={(value: number) => `${value} чел.`} />
                  <Bar dataKey="value" fill="#8884d8" radius={[0, 4, 4, 0]} />
                </BarChart>
              </ResponsiveContainer>
            </Paper>
          </Grid>
        )}

        {/* Распределение по полу */}
        {genderData.length > 0 && (
          <Grid item xs={12} md={6}>
            <Paper sx={{ p: 2, height: '100%' }}>
              <Typography variant="h6" fontWeight="bold" gutterBottom>
                Распределение по полу
              </Typography>
              <ResponsiveContainer width="100%" height={250}>
                <PieChart>
                  <Pie
                    data={genderData}
                    cx="50%"
                    cy="50%"
                    labelLine={false}
                    label={({ name, percent }) => `${name}: ${(percent * 100).toFixed(1)}%`}
                    outerRadius={80}
                    fill="#8884d8"
                    dataKey="value"
                  >
                    {genderData.map((_, index) => (
                      <Cell key={`cell-${index}`} fill={COLORS[index % COLORS.length]} />
                    ))}
                  </Pie>
                  <Tooltip formatter={(value: number) => `${value} чел.`} />
                </PieChart>
              </ResponsiveContainer>
            </Paper>
          </Grid>
        )}

        {/* Распределение по возрастам */}
        {ageGroupData.length > 0 && (
          <Grid item xs={12} md={6}>
            <Paper sx={{ p: 2, height: '100%' }}>
              <Typography variant="h6" fontWeight="bold" gutterBottom>
                Распределение по возрастам
              </Typography>
              <ResponsiveContainer width="100%" height={250}>
                <BarChart data={ageGroupData} margin={{ top: 5, right: 10, left: 10, bottom: 5 }}>
                  <CartesianGrid strokeDasharray="3 3" stroke="#f0f0f0" />
                  <XAxis dataKey="name" tick={{ fontSize: 10 }} />
                  <YAxis tick={{ fontSize: 10 }} />
                  <Tooltip formatter={(value: number) => `${value} чел.`} />
                  <Bar dataKey="value" fill="#4ECDC4" radius={[4, 4, 0, 0]} />
                </BarChart>
              </ResponsiveContainer>
            </Paper>
          </Grid>
        )}

        {/* Дополнительная статистика */}
        <Grid item xs={12} md={6}>
          <Paper sx={{ p: 2, height: '100%' }}>
            <Typography variant="h6" fontWeight="bold" gutterBottom>
              Дополнительная статистика
            </Typography>
            <Stack spacing={2}>
              <Box>
                <Typography variant="body2" color="text.secondary" gutterBottom>
                  Первичные курсы
                </Typography>
                <Box sx={{ display: 'flex', alignItems: 'center', gap: 1 }}>
                  <Typography variant="h6">{summary.primaryCourses}</Typography>
                  <Chip
                    label={
                      summary.primaryCoursesPercentage !== undefined
                        ? `${summary.primaryCoursesPercentage.toFixed(1)}%`
                        : summary.totalCourses > 0
                        ? `${Math.round((summary.primaryCourses / summary.totalCourses) * 100)}%`
                        : '0%'
                    }
                    size="small"
                    color="info"
                  />
                </Box>
              </Box>
              <Divider />
              <Box>
                <Typography variant="body2" color="text.secondary" gutterBottom>
                  Повторные курсы
                </Typography>
                <Box sx={{ display: 'flex', alignItems: 'center', gap: 1 }}>
                  <Typography variant="h6">{summary.repeatCourses}</Typography>
                  <Chip
                    label={
                      summary.repeatCoursesPercentage !== undefined
                        ? `${summary.repeatCoursesPercentage.toFixed(1)}%`
                        : summary.totalCourses > 0
                        ? `${Math.round((summary.repeatCourses / summary.totalCourses) * 100)}%`
                        : '0%'
                    }
                    size="small"
                    color="warning"
                  />
                </Box>
              </Box>
              {summary.minCourses !== undefined && summary.maxCourses !== undefined && (
                <>
                  <Divider />
                  <Box>
                    <Typography variant="body2" color="text.secondary" gutterBottom>
                      Диапазон курсов
                    </Typography>
                    <Typography variant="body2">
                      От {summary.minCourses} до {summary.maxCourses} курсов
                    </Typography>
                    {summary.medianCourses !== undefined && (
                      <Typography variant="body2" color="text.secondary">
                        Медиана: {summary.medianCourses} курсов
                      </Typography>
                    )}
                  </Box>
                </>
              )}
              {summary.averageAge !== undefined && (
                <>
                  <Divider />
                  <Box>
                    <Typography variant="body2" color="text.secondary" gutterBottom>
                      Средний возраст пациентов
                    </Typography>
                    <Typography variant="h6" color="primary">
                      {summary.averageAge.toFixed(1)} лет
                    </Typography>
                  </Box>
                </>
              )}
              {summary.averageProceduresPerContract !== undefined && (
                <>
                  <Divider />
                  <Box>
                    <Typography variant="body2" color="text.secondary" gutterBottom>
                      Среднее количество процедур на договор
                    </Typography>
                    <Typography variant="h6" color="primary">
                      {summary.averageProceduresPerContract.toFixed(1)}
                    </Typography>
                  </Box>
                </>
              )}
            </Stack>
          </Paper>
        </Grid>
      </Grid>
    </Box>
  )
}

