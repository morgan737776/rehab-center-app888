import { Box, Grid, Card, CardContent, Typography } from '@mui/material'
import PeopleIcon from '@mui/icons-material/People'
import AssignmentIcon from '@mui/icons-material/Assignment'
import MedicalServicesIcon from '@mui/icons-material/MedicalServices'
import PersonAddIcon from '@mui/icons-material/PersonAdd'

interface PatientStatsProps {
  stats: {
    total: number
    withActiveCourses: number
    withDiagnoses: number
    newThisMonth: number
  }
}

export const PatientStats = ({ stats }: PatientStatsProps) => {
  const statsItems = [
    {
      label: 'Всего пациентов',
      value: stats.total,
      color: 'primary',
      icon: <PeopleIcon />,
    },
    {
      label: 'С активными курсами',
      value: stats.withActiveCourses,
      color: 'success',
      icon: <AssignmentIcon />,
    },
    {
      label: 'С диагнозами',
      value: stats.withDiagnoses,
      color: 'info',
      icon: <MedicalServicesIcon />,
    },
    {
      label: 'Новых за месяц',
      value: stats.newThisMonth,
      color: 'warning',
      icon: <PersonAddIcon />,
    },
  ]

  return (
    <Box sx={{ mb: 3 }}>
      <Grid container spacing={2}>
        {statsItems.map((item) => (
          <Grid item xs={12} sm={6} md={3} key={item.label}>
            <Card>
              <CardContent>
                <Box sx={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between' }}>
                  <Box>
                    <Typography variant="caption" color="text.secondary" display="block" gutterBottom>
                      {item.label}
                    </Typography>
                    <Typography variant="h4" color={`${item.color}.main`}>
                      {item.value}
                    </Typography>
                  </Box>
                  <Box sx={{ color: `${item.color}.main`, opacity: 0.3 }}>
                    {item.icon}
                  </Box>
                </Box>
              </CardContent>
            </Card>
          </Grid>
        ))}
      </Grid>
    </Box>
  )
}


