import { Box, Grid, Card, CardContent, Typography, LinearProgress, Avatar } from '@mui/material'
import PersonIcon from '@mui/icons-material/Person'
import WorkIcon from '@mui/icons-material/Work'
import EventBusyIcon from '@mui/icons-material/EventBusy'
import CheckCircleIcon from '@mui/icons-material/CheckCircle'
import TrendingUpIcon from '@mui/icons-material/TrendingUp'
import WarningIcon from '@mui/icons-material/Warning'
import CalendarTodayIcon from '@mui/icons-material/CalendarToday'

interface StaffStatisticsProps {
  stats: {
    totalStaff: number
    activeStaff: number
    inactiveStaff: number
    staffWithAbsences: number
    staffByPosition: Record<string, number>
    averageTenure: number
    upcomingLicenseExpiry: number
    totalAppointmentsToday: number
  }
}

export const StaffStatistics = ({ stats }: StaffStatisticsProps) => {
  const statsItems = [
    {
      label: 'Всего сотрудников',
      value: stats.totalStaff,
      color: 'primary',
      icon: <PersonIcon />,
    },
    {
      label: 'Активных',
      value: stats.activeStaff,
      color: 'success',
      icon: <CheckCircleIcon />,
    },
    {
      label: 'С отсутствиями',
      value: stats.staffWithAbsences,
      color: 'warning',
      icon: <EventBusyIcon />,
    },
    {
      label: 'Врачей',
      value: stats.staffByPosition['Врач'] || 0,
      color: 'info',
      icon: <WorkIcon />,
    },
    {
      label: 'Средний стаж',
      value: `${stats.averageTenure.toFixed(1)} лет`,
      color: 'primary',
      icon: <TrendingUpIcon />,
    },
    {
      label: 'Истекают лицензии (≤30 дн.)',
      value: stats.upcomingLicenseExpiry,
      color: stats.upcomingLicenseExpiry > 0 ? 'error' : 'success',
      icon: stats.upcomingLicenseExpiry > 0 ? <WarningIcon /> : <CheckCircleIcon />,
      warning: stats.upcomingLicenseExpiry > 0,
    },
    {
      label: 'Приемов сегодня',
      value: stats.totalAppointmentsToday,
      color: 'info',
      icon: <CalendarTodayIcon />,
    },
    {
      label: 'Активность',
      value: `${stats.totalStaff > 0 ? ((stats.activeStaff / stats.totalStaff) * 100).toFixed(0) : 0}%`,
      color: 'primary',
      progress: stats.totalStaff > 0 ? (stats.activeStaff / stats.totalStaff) * 100 : 0,
    },
  ]

  return (
    <Box sx={{ mb: 3 }}>
      <Grid container spacing={2}>
        {statsItems.map((item) => (
          <Grid item xs={12} sm={6} md={4} lg={3} key={item.label}>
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
                    color={item.progress > 90 ? 'success' : item.progress > 75 ? 'primary' : 'warning'}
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

