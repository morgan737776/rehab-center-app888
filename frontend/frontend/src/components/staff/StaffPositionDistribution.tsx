import { Box, Card, CardContent, Typography } from '@mui/material'
import { PieChart, Pie, Cell, ResponsiveContainer, Legend, Tooltip } from 'recharts'
import { useMemo } from 'react'
import { StaffDto } from '@/services/staff.service'

interface StaffPositionDistributionProps {
  staff: StaffDto[]
}

const COLORS = ['#0088FE', '#00C49F', '#FFBB28', '#FF8042', '#8884d8', '#82ca9d', '#ffc658']

export const StaffPositionDistribution = ({ staff }: StaffPositionDistributionProps) => {
  const chartData = useMemo(() => {
    const positionCount: Record<string, number> = {}
    
    staff.forEach((s) => {
      positionCount[s.position] = (positionCount[s.position] || 0) + 1
    })

    return Object.entries(positionCount).map(([name, value]) => ({
      name,
      value,
    }))
  }, [staff])

  return (
    <Card>
      <CardContent>
        <Typography variant="h6" gutterBottom>
          Распределение по должностям
        </Typography>
        <ResponsiveContainer width="100%" height={300}>
          <PieChart>
            <Pie
              data={chartData}
              cx="50%"
              cy="50%"
              labelLine={false}
              label={({ name, percent }) => `${name}: ${(percent * 100).toFixed(0)}%`}
              outerRadius={80}
              fill="#8884d8"
              dataKey="value"
            >
              {chartData.map((entry, index) => (
                <Cell key={`cell-${index}`} fill={COLORS[index % COLORS.length]} />
              ))}
            </Pie>
            <Tooltip />
            <Legend />
          </PieChart>
        </ResponsiveContainer>
      </CardContent>
    </Card>
  )
}


