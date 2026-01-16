import React, { useState } from 'react'
import {
  Box,
  Typography,
  Button,
  Dialog,
  DialogTitle,
  DialogContent,
  DialogActions,
  Table,
  TableBody,
  TableCell,
  TableContainer,
  TableHead,
  TableRow,
  Paper,
  IconButton,
  Chip,
  TextField,
  MenuItem,
  Alert,
} from '@mui/material'
import { useQuery, useQueryClient } from '@tanstack/react-query'
import { mobileBrigadeMembersService, MobileBrigadeMemberDto } from '@/services/mobileBrigadeMembers.service'
import { staffService } from '@/services/staff.service'
import AddIcon from '@mui/icons-material/Add'
import DeleteIcon from '@mui/icons-material/Delete'
import EditIcon from '@mui/icons-material/Edit'
import { LoadingSpinner } from '@/components/common/LoadingSpinner'

interface BrigadeMembersManagerProps {
  brigadeId: string
  readOnly?: boolean
}

export const BrigadeMembersManager: React.FC<BrigadeMembersManagerProps> = ({
  brigadeId,
  readOnly = false,
}) => {
  const queryClient = useQueryClient()
  const [formOpen, setFormOpen] = useState(false)
  const [editingMember, setEditingMember] = useState<MobileBrigadeMemberDto | null>(null)
  const [formData, setFormData] = useState({
    staffId: '',
    role: '',
    startDate: new Date().toISOString().split('T')[0],
    endDate: '',
    notes: '',
  })

  const { data: members = [], isLoading } = useQuery({
    queryKey: ['mobile-brigade-members', brigadeId],
    queryFn: () => mobileBrigadeMembersService.getBrigadeMembers(brigadeId),
  })

  const { data: staff = [] } = useQuery({
    queryKey: ['staff'],
    queryFn: () => staffService.getAll(undefined, true),
    enabled: formOpen,
  })

  const handleOpenForm = (member?: MobileBrigadeMemberDto) => {
    if (member) {
      setEditingMember(member)
      setFormData({
        staffId: member.staffId,
        role: member.role,
        startDate: member.startDate.split('T')[0],
        endDate: member.endDate?.split('T')[0] || '',
        notes: member.notes || '',
      })
    } else {
      setEditingMember(null)
      setFormData({
        staffId: '',
        role: '',
        startDate: new Date().toISOString().split('T')[0],
        endDate: '',
        notes: '',
      })
    }
    setFormOpen(true)
  }

  const handleCloseForm = () => {
    setFormOpen(false)
    setEditingMember(null)
  }

  const handleSubmit = async () => {
    try {
      if (editingMember) {
        await mobileBrigadeMembersService.updateMember(editingMember.id, {
          role: formData.role,
          startDate: formData.startDate,
          endDate: formData.endDate || undefined,
          notes: formData.notes || undefined,
        })
      } else {
        await mobileBrigadeMembersService.addMember({
          mobileBrigadeId: brigadeId,
          staffId: formData.staffId,
          role: formData.role,
          startDate: formData.startDate,
          endDate: formData.endDate || undefined,
          notes: formData.notes || undefined,
        })
      }
      queryClient.invalidateQueries({ queryKey: ['mobile-brigade-members', brigadeId] })
      handleCloseForm()
    } catch (error: any) {
      console.error('Ошибка сохранения участника:', error)
      alert('Ошибка сохранения участника: ' + (error.response?.data?.message || error.message))
    }
  }

  const handleRemove = async (memberId: string) => {
    if (!confirm('Вы уверены, что хотите удалить участника из бригады?')) return

    try {
      await mobileBrigadeMembersService.removeMember(memberId)
      queryClient.invalidateQueries({ queryKey: ['mobile-brigade-members', brigadeId] })
    } catch (error: any) {
      console.error('Ошибка удаления участника:', error)
      alert('Ошибка удаления участника: ' + (error.response?.data?.message || error.message))
    }
  }

  const availableStaff = staff.filter(
    (s) => !members.find((m) => m.staffId === s.id && m.isActive) || (editingMember && editingMember.staffId === s.id)
  )

  const roleOptions = ['Врач', 'Медсестра', 'Водитель', 'Реабилитолог', 'Физиотерапевт', 'Психолог', 'Другое']

  if (isLoading) return <LoadingSpinner />

  return (
    <Box>
      <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', mb: 2 }}>
        <Typography variant="h6">Участники бригады</Typography>
        {!readOnly && (
          <Button variant="contained" startIcon={<AddIcon />} onClick={() => handleOpenForm()}>
            Добавить участника
          </Button>
        )}
      </Box>

      {members.length === 0 ? (
        <Alert severity="info">Участники бригады не добавлены</Alert>
      ) : (
        <TableContainer component={Paper}>
          <Table>
            <TableHead>
              <TableRow>
                <TableCell>ФИО</TableCell>
                <TableCell>Должность</TableCell>
                <TableCell>Роль в бригаде</TableCell>
                <TableCell>Статус</TableCell>
                <TableCell>Дата начала</TableCell>
                <TableCell>Дата окончания</TableCell>
                {!readOnly && <TableCell>Действия</TableCell>}
              </TableRow>
            </TableHead>
            <TableBody>
              {members.map((member) => (
                <TableRow key={member.id}>
                  <TableCell>{member.staffName}</TableCell>
                  <TableCell>{member.staffPosition}</TableCell>
                  <TableCell>
                    <Chip label={member.role} size="small" />
                  </TableCell>
                  <TableCell>
                    <Chip
                      label={member.isActive ? 'Активен' : 'Неактивен'}
                      color={member.isActive ? 'success' : 'default'}
                      size="small"
                    />
                  </TableCell>
                  <TableCell>{new Date(member.startDate).toLocaleDateString()}</TableCell>
                  <TableCell>{member.endDate ? new Date(member.endDate).toLocaleDateString() : '-'}</TableCell>
                  {!readOnly && (
                    <TableCell>
                      <IconButton size="small" onClick={() => handleOpenForm(member)}>
                        <EditIcon />
                      </IconButton>
                      <IconButton size="small" color="error" onClick={() => handleRemove(member.id)}>
                        <DeleteIcon />
                      </IconButton>
                    </TableCell>
                  )}
                </TableRow>
              ))}
            </TableBody>
          </Table>
        </TableContainer>
      )}

      {/* Диалог добавления/редактирования участника */}
      <Dialog open={formOpen} onClose={handleCloseForm} maxWidth="sm" fullWidth>
        <DialogTitle>{editingMember ? 'Редактировать участника' : 'Добавить участника'}</DialogTitle>
        <DialogContent>
          <Box sx={{ display: 'flex', flexDirection: 'column', gap: 2, mt: 1 }}>
            <TextField
              select
              fullWidth
              label="Сотрудник"
              value={formData.staffId}
              onChange={(e) => setFormData({ ...formData, staffId: e.target.value })}
              disabled={!!editingMember}
              required
            >
              {availableStaff.map((s) => (
                <MenuItem key={s.id} value={s.id}>
                  {s.fullName} - {s.position}
                </MenuItem>
              ))}
            </TextField>

            <TextField
              select
              fullWidth
              label="Роль в бригаде"
              value={formData.role}
              onChange={(e) => setFormData({ ...formData, role: e.target.value })}
              required
            >
              {roleOptions.map((role) => (
                <MenuItem key={role} value={role}>
                  {role}
                </MenuItem>
              ))}
            </TextField>

            <TextField
              fullWidth
              type="date"
              label="Дата начала участия"
              value={formData.startDate}
              onChange={(e) => setFormData({ ...formData, startDate: e.target.value })}
              InputLabelProps={{ shrink: true }}
              required
            />

            <TextField
              fullWidth
              type="date"
              label="Дата окончания участия (необязательно)"
              value={formData.endDate}
              onChange={(e) => setFormData({ ...formData, endDate: e.target.value })}
              InputLabelProps={{ shrink: true }}
            />

            <TextField
              fullWidth
              multiline
              rows={3}
              label="Заметки"
              value={formData.notes}
              onChange={(e) => setFormData({ ...formData, notes: e.target.value })}
            />
          </Box>
        </DialogContent>
        <DialogActions>
          <Button onClick={handleCloseForm}>Отмена</Button>
          <Button variant="contained" onClick={handleSubmit}>
            {editingMember ? 'Сохранить' : 'Добавить'}
          </Button>
        </DialogActions>
      </Dialog>
    </Box>
  )
}






