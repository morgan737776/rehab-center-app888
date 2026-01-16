import { Box, Grid, Card, CardContent, Typography, LinearProgress } from '@mui/material'
import HotelIcon from '@mui/icons-material/Hotel'
import EventIcon from '@mui/icons-material/Event'
import WarningIcon from '@mui/icons-material/Warning'

interface BedStatisticsProps {
  stats: {
    totalBeds: number
    occupiedBeds: number
    availableBeds: number
    maintenanceBeds: number
    occupancyRate: number
    upcomingDischarges: number
  }
}

export const BedStatistics = ({ stats }: BedStatisticsProps) => {
  const statsItems = [
    {
      label: 'Всего коек',
      value: stats.totalBeds,
      color: 'primary',
      icon: <HotelIcon />,
    },
    {
      label: 'Занято',
      value: stats.occupiedBeds,
      color: 'error',
      icon: <HotelIcon />,
    },
    {
      label: 'Свободно',
      value: stats.availableBeds,
      color: 'success',
      icon: <HotelIcon />,
    },
    {
      label: 'На обслуживании',
      value: stats.maintenanceBeds,
      color: 'warning',
      icon: <HotelIcon />,
    },
    {
      label: 'Загрузка',
      value: `${stats.occupancyRate.toFixed(1)}%`,
      color: stats.occupancyRate > 90 ? 'error' : stats.occupancyRate > 75 ? 'warning' : 'info',
      icon: null,
      progress: stats.occupancyRate,
    },
    {
      label: 'Выписки (≤3 дней)',
      value: stats.upcomingDischarges,
      color: 'warning',
      icon: <EventIcon />,
      warning: stats.upcomingDischarges > 0,
    },
  ]

  return (
    <Box sx={{ mb: 3 }}>
      <Grid container spacing={2}>
        {statsItems.map((item) => (
          <Grid item xs={12} sm={6} md={4} lg={2} key={item.label}>
            <Card>
              <CardContent sx={{ p: 2, '&:last-child': { pb: 2 } }}>
                <Box sx={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', mb: item.progress ? 1 : 0 }}>
                  <Box sx={{ flexGrow: 1 }}>
                    <Typography variant="caption" color="text.secondary" display="block" gutterBottom>
                      {item.label}
                    </Typography>
                    <Box sx={{ display: 'flex', alignItems: 'center', gap: 1 }}>
                      <Typography variant="h5" color={`${item.color}.main`}>
                        {item.value}
                      </Typography>
                      {item.warning && <WarningIcon fontSize="small" color="warning" />}
                    </Box>
                  </Box>
                  {item.icon && (
                    <Box sx={{ color: `${item.color}.main`, opacity: 0.3 }}>
                      {item.icon}
                    </Box>
                  )}
                </Box>
                {item.progress !== undefined && (
                  <LinearProgress
                    variant="determinate"
                    value={item.progress}
                    color={item.progress > 90 ? 'error' : item.progress > 75 ? 'warning' : 'info'}
                    sx={{ mt: 1, height: 6, borderRadius: 3 }}
                  />
                )}
              </CardContent>
            </Card>
          </Grid>
        ))}
      </Grid>
    </Box>
  )
}


