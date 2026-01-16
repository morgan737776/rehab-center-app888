import { BottomNavigation as MuiBottomNavigation, BottomNavigationAction, Paper, useTheme, alpha } from '@mui/material'
import { useLocation, useNavigate } from 'react-router-dom'
import DashboardIcon from '@mui/icons-material/Dashboard'
import PeopleIcon from '@mui/icons-material/People'
import PersonIcon from '@mui/icons-material/Person'
import CalendarTodayIcon from '@mui/icons-material/CalendarToday'
import AssessmentIcon from '@mui/icons-material/Assessment'
import WorkIcon from '@mui/icons-material/Work'
import { useMediaQuery } from '@mui/material'

export const BottomNavigation = () => {
  const location = useLocation()
  const navigate = useNavigate()
  const theme = useTheme()
  const isMobile = useMediaQuery(theme.breakpoints.down('md'))

  if (!isMobile) {
    return null
  }

  const getValue = () => {
    const path = location.pathname
    if (path.startsWith('/dashboard')) return 0
    if (path.startsWith('/patients')) return 1
    if (path.startsWith('/staff') || path.startsWith('/my-schedule')) return 2
    if (path.startsWith('/schedule')) return 3
    if (path.startsWith('/reports-analytics')) return 4
    return -1
  }

  const handleChange = (_: React.SyntheticEvent, newValue: number) => {
    switch (newValue) {
      case 0:
        navigate('/dashboard')
        break
      case 1:
        navigate('/patients')
        break
      case 2:
        navigate('/staff')
        break
      case 3:
        navigate('/schedule')
        break
      case 4:
        navigate('/reports-analytics')
        break
    }
  }

  return (
    <Paper
      sx={{
        position: 'fixed',
        bottom: 0,
        left: 0,
        right: 0,
        zIndex: 1000,
        borderTop: `1px solid ${alpha(theme.palette.divider, 0.1)}`,
        boxShadow: '0 -4px 20px rgba(0,0,0,0.1)',
        display: { xs: 'block', md: 'none' },
      }}
      elevation={3}
    >
      <MuiBottomNavigation
        value={getValue()}
        onChange={handleChange}
        sx={{
          background: `linear-gradient(135deg, ${alpha(theme.palette.background.paper, 0.95)} 0%, ${alpha(theme.palette.background.paper, 0.98)} 100%)`,
          backdropFilter: 'blur(10px)',
          '& .MuiBottomNavigationAction-root': {
            color: 'text.secondary',
            minWidth: 0,
            padding: '6px 12px',
            '&.Mui-selected': {
              color: theme.palette.primary.main,
              fontWeight: 600,
            },
          },
        }}
      >
        <BottomNavigationAction
          label="Главная"
          icon={<DashboardIcon />}
          sx={{
            '& .MuiBottomNavigationAction-label': {
              fontSize: '0.75rem',
              mt: 0.5,
            },
          }}
        />
        <BottomNavigationAction
          label="Пациенты"
          icon={<PeopleIcon />}
          sx={{
            '& .MuiBottomNavigationAction-label': {
              fontSize: '0.75rem',
              mt: 0.5,
            },
          }}
        />
        <BottomNavigationAction
          label="Персонал"
          icon={<PersonIcon />}
          sx={{
            '& .MuiBottomNavigationAction-label': {
              fontSize: '0.75rem',
              mt: 0.5,
            },
          }}
        />
        <BottomNavigationAction
          label="Расписание"
          icon={<CalendarTodayIcon />}
          sx={{
            '& .MuiBottomNavigationAction-label': {
              fontSize: '0.75rem',
              mt: 0.5,
            },
          }}
        />
        <BottomNavigationAction
          label="Отчеты"
          icon={<AssessmentIcon />}
          sx={{
            '& .MuiBottomNavigationAction-label': {
              fontSize: '0.75rem',
              mt: 0.5,
            },
          }}
        />
      </MuiBottomNavigation>
    </Paper>
  )
}

