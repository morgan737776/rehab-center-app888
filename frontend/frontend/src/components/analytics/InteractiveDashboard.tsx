import { useState } from 'react'
import {
  Box,
  Grid,
  Card,
  CardContent,
  Typography,
  Button,
  Select,
  MenuItem,
  FormControl,
  InputLabel,
} from '@mui/material'
import {
  LineChart,
  Line,
  BarChart,
  Bar,
  PieChart,
  Pie,
  Cell,
  XAxis,
  YAxis,
  CartesianGrid,
  Tooltip,
  Legend,
  ResponsiveContainer,
} from 'recharts'
import DateRangeIcon from '@mui/icons-material/DateRange'

const COLORS = ['#0088FE', '#00C49F', '#FFBB28', '#FF8042', '#8884d8']

export const InteractiveDashboard = () => {
  const [dateRange, setDateRange] = useState('month')
  const [chartType, setChartType] = useState<'line' | 'bar'>('line')

  // Пример данных
  const patientData = [
    { name: 'Янв', пациенты: 120, курсы: 45 },
    { name: 'Фев', пациенты: 135, курсы: 52 },
    { name: 'Мар', пациенты: 150, курсы: 48 },
    { name: 'Апр', пациенты: 165, курсы: 60 },
    { name: 'Май', пациенты: 180, курсы: 65 },
  ]

  const serviceData = [
    { name: 'Физиотерапия', value: 35 },
    { name: 'ЛФК', value: 28 },
    { name: 'Массаж', value: 22 },
    { name: 'Другое', value: 15 },
  ]

  return (
    <Box>
      <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', mb: 3 }}>
        <Typography variant="h5">Интерактивная аналитика</Typography>
        <Box sx={{ display: 'flex', gap: 2 }}>
          <FormControl size="small" sx={{ minWidth: 150 }}>
            <InputLabel>Период</InputLabel>
            <Select value={dateRange} label="Период" onChange={(e) => setDateRange(e.target.value)}>
              <MenuItem value="week">Неделя</MenuItem>
              <MenuItem value="month">Месяц</MenuItem>
              <MenuItem value="quarter">Квартал</MenuItem>
              <MenuItem value="year">Год</MenuItem>
            </Select>
          </FormControl>
          <Button startIcon={<DateRangeIcon />} variant="outlined">
            Выбрать период
          </Button>
        </Box>
      </Box>

      <Grid container spacing={3}>
        {/* График пациентов */}
        <Grid item xs={12} md={8}>
          <Card>
            <CardContent>
              <Typography variant="h6" gutterBottom>
                Динамика пациентов и курсов
              </Typography>
              <ResponsiveContainer width="100%" height={300}>
                {chartType === 'line' ? (
                  <LineChart data={patientData}>
                    <CartesianGrid strokeDasharray="3 3" />
                    <XAxis dataKey="name" />
                    <YAxis />
                    <Tooltip />
                    <Legend />
                    <Line type="monotone" dataKey="пациенты" stroke="#8884d8" />
                    <Line type="monotone" dataKey="курсы" stroke="#82ca9d" />
                  </LineChart>
                ) : (
                  <BarChart data={patientData}>
                    <CartesianGrid strokeDasharray="3 3" />
                    <XAxis dataKey="name" />
                    <YAxis />
                    <Tooltip />
                    <Legend />
                    <Bar dataKey="пациенты" fill="#8884d8" />
                    <Bar dataKey="курсы" fill="#82ca9d" />
                  </BarChart>
                )}
              </ResponsiveContainer>
              <Box sx={{ mt: 2, display: 'flex', gap: 1 }}>
                <Button
                  size="small"
                  variant={chartType === 'line' ? 'contained' : 'outlined'}
                  onClick={() => setChartType('line')}
                >
                  Линейный
                </Button>
                <Button
                  size="small"
                  variant={chartType === 'bar' ? 'contained' : 'outlined'}
                  onClick={() => setChartType('bar')}
                >
                  Столбчатый
                </Button>
              </Box>
            </CardContent>
          </Card>
        </Grid>

        {/* Круговая диаграмма услуг */}
        <Grid item xs={12} md={4}>
          <Card>
            <CardContent>
              <Typography variant="h6" gutterBottom>
                Распределение услуг
              </Typography>
              <ResponsiveContainer width="100%" height={300}>
                <PieChart>
                  <Pie
                    data={serviceData}
                    cx="50%"
                    cy="50%"
                    labelLine={false}
                    label={({ name, percent }) => `${name} ${(percent * 100).toFixed(0)}%`}
                    outerRadius={80}
                    fill="#8884d8"
                    dataKey="value"
                  >
                    {serviceData.map((entry, index) => (
                      <Cell key={`cell-${index}`} fill={COLORS[index % COLORS.length]} />
                    ))}
                  </Pie>
                  <Tooltip />
                </PieChart>
              </ResponsiveContainer>
            </CardContent>
          </Card>
        </Grid>

        {/* Виджеты статистики */}
        <Grid item xs={12} md={3}>
          <Card>
            <CardContent>
              <Typography variant="h6">Всего пациентов</Typography>
              <Typography variant="h3" color="primary">
                1,250
              </Typography>
              <Typography variant="body2" color="text.secondary">
                +12% за месяц
              </Typography>
            </CardContent>
          </Card>
        </Grid>

        <Grid item xs={12} md={3}>
          <Card>
            <CardContent>
              <Typography variant="h6">Активных курсов</Typography>
              <Typography variant="h3" color="success.main">
                320
              </Typography>
              <Typography variant="body2" color="text.secondary">
                +8% за месяц
              </Typography>
            </CardContent>
          </Card>
        </Grid>

        <Grid item xs={12} md={3}>
          <Card>
            <CardContent>
              <Typography variant="h6">Средняя загрузка</Typography>
              <Typography variant="h3" color="info.main">
                85%
              </Typography>
              <Typography variant="body2" color="text.secondary">
                Отличный показатель
              </Typography>
            </CardContent>
          </Card>
        </Grid>

        <Grid item xs={12} md={3}>
          <Card>
            <CardContent>
              <Typography variant="h6">Успешность курсов</Typography>
              <Typography variant="h3" color="success.main">
                92%
              </Typography>
              <Typography variant="body2" color="text.secondary">
                Выше среднего
              </Typography>
            </CardContent>
          </Card>
        </Grid>
      </Grid>
    </Box>
  )
}





