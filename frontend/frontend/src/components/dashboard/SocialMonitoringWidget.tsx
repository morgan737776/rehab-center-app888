import { Card, CardContent, Typography, Box, Chip, Button } from '@mui/material'
import PhoneIcon from '@mui/icons-material/Phone'
import ListAltIcon from '@mui/icons-material/ListAlt'
import EventIcon from '@mui/icons-material/Event'
import { useNavigate } from 'react-router-dom'

interface SocialMonitoringWidgetProps {
  callRecordsToday?: number
  waitingListEntries?: number
  committeeAppointmentsToday?: number
}

export const SocialMonitoringWidget = ({
  callRecordsToday = 0,
  waitingListEntries = 0,
  committeeAppointmentsToday = 0,
}: SocialMonitoringWidgetProps) => {
  const navigate = useNavigate()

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
          Социальный мониторинг
        </Typography>
        <Box sx={{ display: 'flex', flexDirection: 'column', gap: 1.5 }}>
          <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
            <Box sx={{ display: 'flex', alignItems: 'center', gap: 0.75 }}>
              <PhoneIcon color="info" sx={{ fontSize: '1.1rem' }} />
              <Typography variant="caption" sx={{ fontSize: '0.8rem' }}>Звонков сегодня</Typography>
            </Box>
            <Chip
              label={callRecordsToday}
              color="info"
              size="small"
              sx={{ height: 20, fontSize: '0.7rem', minHeight: 20 }}
            />
          </Box>
          <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
            <Box sx={{ display: 'flex', alignItems: 'center', gap: 0.75 }}>
              <ListAltIcon color="warning" sx={{ fontSize: '1.1rem' }} />
              <Typography variant="caption" sx={{ fontSize: '0.8rem' }}>В листе ожидания</Typography>
            </Box>
            <Chip
              label={waitingListEntries}
              color="warning"
              size="small"
              sx={{ height: 20, fontSize: '0.7rem', minHeight: 20 }}
            />
          </Box>
          <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
            <Box sx={{ display: 'flex', alignItems: 'center', gap: 0.75 }}>
              <EventIcon color="primary" sx={{ fontSize: '1.1rem' }} />
              <Typography variant="caption" sx={{ fontSize: '0.8rem' }}>Комиссии сегодня</Typography>
            </Box>
            <Chip
              label={committeeAppointmentsToday || 0}
              color="primary"
              size="small"
              sx={{ height: 20, fontSize: '0.7rem', minHeight: 20 }}
            />
          </Box>
          <Button
            variant="outlined"
            size="small"
            fullWidth
            onClick={() => navigate('/social-monitoring')}
            sx={{ mt: 0.5, fontSize: '0.75rem', py: 0.5 }}
          >
            Открыть мониторинг
          </Button>
        </Box>
      </CardContent>
    </Card>
  )
}


