import { Card, CardContent, Typography, Box, Button, Grid } from '@mui/material'
import { useNavigate } from 'react-router-dom'
import PersonAddIcon from '@mui/icons-material/PersonAdd'
import CalendarTodayIcon from '@mui/icons-material/CalendarToday'
import HotelIcon from '@mui/icons-material/Hotel'
import AssignmentIcon from '@mui/icons-material/Assignment'
import AssessmentIcon from '@mui/icons-material/Assessment'
import FileDownloadIcon from '@mui/icons-material/FileDownload'

export const QuickActionsWidget = () => {
  const navigate = useNavigate()

  const actions = [
    {
      label: 'Добавить пациента',
      icon: <PersonAddIcon />,
      path: '/patients?action=create',
      color: 'primary',
    },
    {
      label: 'Создать назначение',
      icon: <CalendarTodayIcon />,
      path: '/schedule?action=create',
      color: 'info',
    },
    {
      label: 'Заселить в стационар',
      icon: <HotelIcon />,
      path: '/beds',
      color: 'success',
    },
    {
      label: 'Создать курс',
      icon: <AssignmentIcon />,
      path: '/patients?action=course',
      color: 'warning',
    },
    {
      label: 'Сформировать отчет',
      icon: <AssessmentIcon />,
      path: '/reports',
      color: 'secondary',
    },
    {
      label: 'Экспорт данных',
      icon: <FileDownloadIcon />,
      path: '/reports?action=export',
      color: 'default',
    },
  ]

  return (
    <Card
      sx={{
        borderRadius: 2,
        boxShadow: '0 2px 8px rgba(0,0,0,0.06)',
        border: '1px solid',
        borderColor: 'divider',
      }}
    >
      <CardContent sx={{ p: 1.5, '&:last-child': { pb: 1.5 } }}>
        <Typography variant="subtitle1" gutterBottom sx={{ fontWeight: 700, mb: 1.5, fontSize: '0.95rem' }}>
          Быстрые действия
        </Typography>
        <Grid container spacing={1}>
          {actions.map((action) => (
            <Grid item xs={12} sm={6} key={action.label}>
              <Button
                fullWidth
                variant="outlined"
                size="small"
                startIcon={action.icon}
                onClick={() => navigate(action.path)}
                sx={{
                  justifyContent: 'flex-start',
                  py: 0.75,
                  px: 1.5,
                  borderRadius: 1.5,
                  textTransform: 'none',
                  fontWeight: 600,
                  fontSize: '0.85rem',
                  borderWidth: 1,
                  transition: 'all 0.2s ease',
                  '& .MuiButton-startIcon': {
                    marginRight: 1,
                    '& svg': {
                      fontSize: '1.1rem',
                    },
                  },
                  '&:hover': {
                    borderWidth: 1,
                    transform: 'translateY(-1px)',
                    boxShadow: '0 2px 8px rgba(0,0,0,0.1)',
                  },
                }}
              >
                {action.label}
              </Button>
            </Grid>
          ))}
        </Grid>
      </CardContent>
    </Card>
  )
}
