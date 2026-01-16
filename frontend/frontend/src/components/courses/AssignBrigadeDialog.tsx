import { useState, useEffect } from 'react'
import {
  Dialog,
  DialogTitle,
  DialogContent,
  DialogActions,
  Button,
  FormControl,
  InputLabel,
  Select,
  MenuItem,
  Alert,
} from '@mui/material'
import { RehabilitationCourseDto } from '@/services/rehabilitationCourses.service'
import { MobileBrigadeDto } from '@/services/mobileBrigades.service'

interface AssignBrigadeDialogProps {
  open: boolean
  onClose: () => void
  course: RehabilitationCourseDto | null
  brigades: MobileBrigadeDto[]
  onAssign: (brigadeId?: string) => void
}

export const AssignBrigadeDialog = ({
  open,
  onClose,
  course,
  brigades,
  onAssign,
}: AssignBrigadeDialogProps) => {
  const [selectedBrigadeId, setSelectedBrigadeId] = useState<string>('')

  useEffect(() => {
    if (open && course) {
      setSelectedBrigadeId(course.assignedMobileBrigadeId || '')
    }
  }, [open, course])

  const handleSubmit = () => {
    onAssign(selectedBrigadeId || undefined)
    setSelectedBrigadeId('')
  }

  if (!course) return null

  return (
    <Dialog open={open} onClose={onClose} maxWidth="sm" fullWidth>
      <DialogTitle>
        {course.assignedMobileBrigadeId ? 'Изменить бригаду' : 'Назначить бригаду'}
      </DialogTitle>
      <DialogContent dividers>
        <FormControl fullWidth sx={{ mt: 2 }}>
          <InputLabel>Мобильная бригада</InputLabel>
          <Select
            value={selectedBrigadeId}
            label="Мобильная бригада"
            onChange={(e) => setSelectedBrigadeId(e.target.value)}
          >
            <MenuItem value="">Не назначать</MenuItem>
            {brigades
              .filter((b) => b.isActive)
              .map((b) => (
                <MenuItem key={b.id} value={b.id}>
                  {b.name} ({b.leaderName})
                </MenuItem>
              ))}
          </Select>
        </FormControl>
        {selectedBrigadeId && (
          <Alert severity="info" sx={{ mt: 2 }}>
            После назначения бригады автоматически будут созданы плановые выезды для этого курса.
          </Alert>
        )}
        {!selectedBrigadeId && course.assignedMobileBrigadeId && (
          <Alert severity="warning" sx={{ mt: 2 }}>
            Вы собираетесь снять назначение бригады с курса. Это не удалит уже созданные выезды.
          </Alert>
        )}
      </DialogContent>
      <DialogActions>
        <Button onClick={onClose}>Отмена</Button>
        <Button onClick={handleSubmit} variant="contained" color="primary">
          {course.assignedMobileBrigadeId ? 'Изменить' : 'Назначить'}
        </Button>
      </DialogActions>
    </Dialog>
  )
}






