import { Box, Grid, Card, CardContent, Typography } from '@mui/material'
import { useMemo } from 'react'

interface ScheduleStatsProps {
  stats: {
    total: number
    scheduled: number
    inProgress: number
    completed: number
    cancelled: number
  }
}

export const ScheduleStats = ({ stats }: ScheduleStatsProps) => {
  const statsItems = useMemo(
    () => [
      { label: 'Всего', value: stats.total, color: 'primary' },
      { label: 'Запланировано', value: stats.scheduled, color: 'info' },
      { label: 'В процессе', value: stats.inProgress, color: 'warning' },
      { label: 'Завершено', value: stats.completed, color: 'success' },
      { label: 'Отменено', value: stats.cancelled, color: 'error' },
    ],
    [stats]
  )

  return (
    <Box sx={{ mb: 3 }}>
      <Grid container spacing={2}>
        {statsItems.map((item) => (
          <Grid item xs={12} sm={6} md={2.4} key={item.label}>
            <Card>
              <CardContent sx={{ p: 2, '&:last-child': { pb: 2 } }}>
                <Typography variant="caption" color="text.secondary" gutterBottom>
                  {item.label}
                </Typography>
                <Typography variant="h5" color={`${item.color}.main`}>
                  {item.value}
                </Typography>
              </CardContent>
            </Card>
          </Grid>
        ))}
      </Grid>
    </Box>
  )
}


