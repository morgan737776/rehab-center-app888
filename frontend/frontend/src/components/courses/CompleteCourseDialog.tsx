import { useState, useEffect } from 'react'
import {
  Dialog,
  DialogTitle,
  DialogContent,
  DialogActions,
  Button,
  TextField,
  Grid,
} from '@mui/material'
import { RehabilitationCourseDto } from '@/services/rehabilitationCourses.service'

interface CompleteCourseDialogProps {
  open: boolean
  onClose: () => void
  course: RehabilitationCourseDto | null
  onComplete: (endDate?: string, outcomeNotes?: string, recommendations?: string) => void
}

export const CompleteCourseDialog = ({
  open,
  onClose,
  course,
  onComplete,
}: CompleteCourseDialogProps) => {
  const [endDate, setEndDate] = useState('')
  const [outcomeNotes, setOutcomeNotes] = useState('')
  const [recommendations, setRecommendations] = useState('')

  useEffect(() => {
    if (open && course) {
      setEndDate(course.endDate ? new Date(course.endDate).toISOString().split('T')[0] : '')
      setOutcomeNotes(course.outcomeNotes || '')
      setRecommendations(course.recommendations || '')
    } else if (open && !course) {
      setEndDate('')
      setOutcomeNotes('')
      setRecommendations('')
    }
  }, [open, course])

  const handleSubmit = () => {
    onComplete(
      endDate || undefined,
      outcomeNotes || undefined,
      recommendations || undefined
    )
    setEndDate('')
    setOutcomeNotes('')
    setRecommendations('')
  }

  return (
    <Dialog open={open} onClose={onClose} maxWidth="md" fullWidth>
      <DialogTitle>Завершить курс реабилитации</DialogTitle>
      <DialogContent dividers>
        <Grid container spacing={2} sx={{ mt: 1 }}>
          <Grid item xs={12} sm={6}>
            <TextField
              fullWidth
              label="Дата окончания"
              type="date"
              value={endDate}
              onChange={(e) => setEndDate(e.target.value)}
              InputLabelProps={{ shrink: true }}
            />
          </Grid>
          <Grid item xs={12}>
            <TextField
              fullWidth
              label="Результаты реабилитации"
              multiline
              rows={4}
              value={outcomeNotes}
              onChange={(e) => setOutcomeNotes(e.target.value)}
              placeholder="Опишите результаты реабилитации"
            />
          </Grid>
          <Grid item xs={12}>
            <TextField
              fullWidth
              label="Рекомендации"
              multiline
              rows={4}
              value={recommendations}
              onChange={(e) => setRecommendations(e.target.value)}
              placeholder="Дальнейшие рекомендации для пациента"
            />
          </Grid>
        </Grid>
      </DialogContent>
      <DialogActions>
        <Button onClick={onClose}>Отмена</Button>
        <Button onClick={handleSubmit} variant="contained" color="primary">
          Завершить курс
        </Button>
      </DialogActions>
    </Dialog>
  )
}

