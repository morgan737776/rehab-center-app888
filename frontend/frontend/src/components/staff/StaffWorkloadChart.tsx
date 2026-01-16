import { Box, Card, CardContent, Typography } from '@mui/material'
import { BarChart, Bar, XAxis, YAxis, CartesianGrid, Tooltip, Legend, ResponsiveContainer } from 'recharts'
import { useQuery } from '@tanstack/react-query'
import { staffService } from '@/services/staff.service'

interface StaffWorkloadChartProps {
  staffId?: string
  dateRange?: { start: Date; end: Date }
}

export const StaffWorkloadChart = ({ staffId, dateRange }: StaffWorkloadChartProps) => {
  const { data: staff = [] } = useQuery({
    queryKey: ['staff'],
    queryFn: () => staffService.getAll(undefined, true),
  })

  const chartData = staff
    .filter((s) => !staffId || s.id === staffId)
    .map((s) => ({
      name: s.fullName,
      appointments: s.appointmentsCount || 0,
      active: s.isActive ? 1 : 0,
    }))
    .sort((a, b) => b.appointments - a.appointments)
    .slice(0, 10)

  return (
    <Card>
      <CardContent>
        <Typography variant="h6" gutterBottom>
          Нагрузка персонала (топ 10)
        </Typography>
        <ResponsiveContainer width="100%" height={300}>
          <BarChart data={chartData}>
            <CartesianGrid strokeDasharray="3 3" />
            <XAxis dataKey="name" angle={-45} textAnchor="end" height={100} />
            <YAxis />
            <Tooltip />
            <Legend />
            <Bar dataKey="appointments" fill="#8884d8" name="Приемов сегодня" />
          </BarChart>
        </ResponsiveContainer>
      </CardContent>
    </Card>
  )
}


