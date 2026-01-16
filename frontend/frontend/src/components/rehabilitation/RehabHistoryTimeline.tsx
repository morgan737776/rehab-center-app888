import React from 'react'
import {
  Box,
  Typography,
  Paper,
  Chip,
  useTheme,
  alpha,
} from '@mui/material'
import {
  Timeline,
  TimelineItem,
  TimelineSeparator,
  TimelineConnector,
  TimelineContent,
  TimelineDot,
} from '@mui/lab'
import { useQuery } from '@tanstack/react-query'
import { format, parseISO } from 'date-fns'
import { ru } from 'date-fns/locale'
import PlayCircleFilledIcon from '@mui/icons-material/PlayCircleFilled'
import FlagIcon from '@mui/icons-material/Flag'
import TrendingUpIcon from '@mui/icons-material/TrendingUp'
import TrendingDownIcon from '@mui/icons-material/TrendingDown'
import AssessmentIcon from '@mui/icons-material/Assessment'
import CheckCircleIcon from '@mui/icons-material/CheckCircle'
import { api } from '@/services/api'
import { LoadingSpinner } from '@/components/common/LoadingSpinner'
import { Alert } from '@mui/material'

interface RehabHistoryTimelineProps {
  courseId: string
}

interface EventHistoryItemDto {
  eventId: string
  eventType: string
  timestamp: string
  icon: string
  doctorName: string
  description: string
  changedByStaffId?: string
  reasonForChange?: string
  data?: any
}

interface CourseHistoryDto {
  courseId: string
  patientId: string
  events: EventHistoryItemDto[]
}

const getEventIcon = (iconName: string, theme: any) => {
  const iconProps = { fontSize: 'small' as const }
  
  switch (iconName) {
    case 'play_circle':
      return <PlayCircleFilledIcon {...iconProps} />
    case 'flag':
      return <FlagIcon {...iconProps} />
    case 'trending_up':
      return <TrendingUpIcon {...iconProps} />
    case 'trending_down':
      return <TrendingDownIcon {...iconProps} />
    case 'assessment':
      return <AssessmentIcon {...iconProps} />
    case 'check_circle':
      return <CheckCircleIcon {...iconProps} />
    default:
      return <PlayCircleFilledIcon {...iconProps} />
  }
}

const getEventColor = (eventType: string, theme: any): 'primary' | 'info' | 'warning' | 'success' | 'secondary' => {
  switch (eventType) {
    case 'CourseStarted':
      return 'primary'
    case 'GoalAdded':
      return 'info'
    case 'WorkloadChanged':
      return 'warning'
    case 'ProgressRecorded':
      return 'success'
    case 'CourseCompleted':
      return 'secondary'
    default:
      return 'primary'
  }
}

export const RehabHistoryTimeline: React.FC<RehabHistoryTimelineProps> = ({ courseId }) => {
  const theme = useTheme()

  const { data, isLoading, error } = useQuery<CourseHistoryDto>({
    queryKey: ['rehab-course-history', courseId],
    queryFn: async () => {
      const response = await api.get(`/api/rehabilitation/courses/${courseId}/history`)
      return response.data
    },
    enabled: !!courseId,
  })

  if (isLoading) {
    return (
      <Box sx={{ display: 'flex', justifyContent: 'center', p: 4 }}>
        <LoadingSpinner />
      </Box>
    )
  }

  if (error) {
    return (
      <Alert severity="error">
        Ошибка загрузки истории курса реабилитации
      </Alert>
    )
  }

  if (!data || !data.events || data.events.length === 0) {
    return (
      <Paper sx={{ p: 3 }}>
        <Typography variant="body2" color="text.secondary">
          История событий курса реабилитации пуста
        </Typography>
      </Paper>
    )
  }

  const events = data.events.sort((a, b) => 
    new Date(a.timestamp).getTime() - new Date(b.timestamp).getTime()
  )

  return (
    <Paper sx={{ p: 3 }}>
      <Typography variant="h6" gutterBottom>
        Журнал активности курса реабилитации
      </Typography>
      <Timeline>
        {events.map((event, index) => {
          const eventColor = getEventColor(event.eventType, theme)
          const isLast = index === events.length - 1

          return (
            <TimelineItem key={event.eventId}>
              <TimelineSeparator>
                <TimelineDot color={eventColor}>
                  {getEventIcon(event.icon, theme)}
                </TimelineDot>
                {!isLast && <TimelineConnector />}
              </TimelineSeparator>
              <TimelineContent>
                <Paper
                  elevation={1}
                  sx={{
                    p: 2,
                    backgroundColor: alpha(theme.palette[eventColor].main, 0.05),
                    borderLeft: `4px solid ${theme.palette[eventColor].main}`,
                  }}
                >
                  <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'start', mb: 1 }}>
                    <Typography variant="subtitle1" fontWeight="medium">
                      {event.description}
                    </Typography>
                    <Typography variant="caption" color="text.secondary">
                      {format(parseISO(event.timestamp), 'dd.MM.yyyy HH:mm', { locale: ru })}
                    </Typography>
                  </Box>
                  
                  {event.doctorName && (
                    <Box sx={{ display: 'flex', gap: 1, mb: 1, flexWrap: 'wrap' }}>
                      <Chip
                        label={`Врач: ${event.doctorName}`}
                        size="small"
                        variant="outlined"
                      />
                    </Box>
                  )}
                  
                  {event.reasonForChange && (
                    <Box sx={{ mt: 1 }}>
                      <Typography variant="body2" color="text.secondary">
                        <strong>Причина изменения:</strong> {event.reasonForChange}
                      </Typography>
                    </Box>
                  )}
                </Paper>
              </TimelineContent>
            </TimelineItem>
          )
        })}
      </Timeline>
    </Paper>
  )
}


