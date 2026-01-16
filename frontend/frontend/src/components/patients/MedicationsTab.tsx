import { useState } from 'react'
import {
  Box,
  Typography,
  Button,
  Table,
  TableBody,
  TableCell,
  TableContainer,
  TableHead,
  TableRow,
  Chip,
  IconButton,
  Dialog,
  DialogTitle,
  DialogContent,
  DialogActions,
  TextField,
  Grid,
  Alert,
  Menu,
  MenuItem,
  FormControlLabel,
  Switch,
  Stack,
  Tooltip,
  Card,
  CardContent,
} from '@mui/material'
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query'
import { medicationsService, MedicationDto, CreateMedicationDto, UpdateMedicationDto } from '@/services/medications.service'
import { LoadingSpinner } from '@/components/common/LoadingSpinner'
import AddIcon from '@mui/icons-material/Add'
import EditIcon from '@mui/icons-material/Edit'
import DeleteIcon from '@mui/icons-material/Delete'
import MoreVertIcon from '@mui/icons-material/MoreVert'
import MedicationIcon from '@mui/icons-material/Medication'
import WarningIcon from '@mui/icons-material/Warning'
import { format, parseISO, isAfter } from 'date-fns'
import { ru } from 'date-fns/locale'

interface MedicationsTabProps {
  patientId: string
}

export const MedicationsTab = ({ patientId }: MedicationsTabProps) => {
  const queryClient = useQueryClient()
  const [formOpen, setFormOpen] = useState(false)
  const [editMedication, setEditMedication] = useState<MedicationDto | null>(null)
  const [activeOnly, setActiveOnly] = useState(true)
  const [menuAnchor, setMenuAnchor] = useState<{ element: HTMLElement; medication: MedicationDto } | null>(null)
  const [formData, setFormData] = useState<CreateMedicationDto>({
    patientId,
    name: '',
    dosage: '',
    frequency: '',
    route: '',
    beforeMeal: false,
    afterMeal: false,
    withFood: false,
  })

  const { data: medications = [], isLoading } = useQuery({
    queryKey: ['medications', patientId, activeOnly],
    queryFn: () => medicationsService.getByPatient(patientId, activeOnly),
  })

  const createMutation = useMutation({
    mutationFn: (dto: CreateMedicationDto) => medicationsService.create(dto),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['medications', patientId] })
      setFormOpen(false)
      setFormData({ patientId, name: '', dosage: '', frequency: '', route: '', beforeMeal: false, afterMeal: false, withFood: false })
      alert('Лекарство успешно добавлено')
    },
    onError: (error: any) => {
      alert(error.response?.data?.message || 'Ошибка добавления лекарства')
    },
  })

  const updateMutation = useMutation({
    mutationFn: ({ id, dto }: { id: string; dto: UpdateMedicationDto }) => medicationsService.update(id, dto),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['medications', patientId] })
      setFormOpen(false)
      setEditMedication(null)
      alert('Лекарство успешно обновлено')
    },
    onError: (error: any) => {
      alert(error.response?.data?.message || 'Ошибка обновления лекарства')
    },
  })

  const deleteMutation = useMutation({
    mutationFn: (id: string) => medicationsService.delete(id),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['medications', patientId] })
      alert('Лекарство удалено')
    },
    onError: (error: any) => {
      alert(error.response?.data?.message || 'Ошибка удаления')
    },
  })

  const deactivateMutation = useMutation({
    mutationFn: ({ id, endDate, notes }: { id: string; endDate?: string; notes?: string }) =>
      medicationsService.deactivate(id, endDate, notes),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['medications', patientId] })
      alert('Лекарство деактивировано')
    },
    onError: (error: any) => {
      alert(error.response?.data?.message || 'Ошибка деактивации')
    },
  })

  const handleAdd = () => {
    setEditMedication(null)
    setFormData({
      patientId,
      name: '',
      dosage: '',
      frequency: '',
      route: '',
      beforeMeal: false,
      afterMeal: false,
      withFood: false,
    })
    setFormOpen(true)
  }

  const handleEdit = (medication: MedicationDto) => {
    setEditMedication(medication)
    setFormData({
      patientId,
      name: medication.name,
      dosage: medication.dosage || '',
      frequency: medication.frequency || '',
      route: medication.route || '',
      startDate: medication.startDate,
      endDate: medication.endDate,
      indication: medication.indication || '',
      notes: medication.notes || '',
      beforeMeal: medication.beforeMeal,
      afterMeal: medication.afterMeal,
      withFood: medication.withFood,
    })
    setFormOpen(true)
  }

  const handleSave = () => {
    if (editMedication) {
      updateMutation.mutate({ id: editMedication.id, dto: formData })
    } else {
      createMutation.mutate(formData)
    }
  }

  const handleDeactivate = (medication: MedicationDto) => {
    if (confirm(`Деактивировать лекарство "${medication.name}"?`)) {
      deactivateMutation.mutate({ id: medication.id })
    }
    setMenuAnchor(null)
  }

  const activeMedications = medications.filter((m) => m.isActive)
  const expiredMedications = medications.filter(
    (m) => m.endDate && isAfter(new Date(), parseISO(m.endDate))
  )

  return (
    <Box>
      <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', mb: 2 }}>
        <Typography variant="h6">Лекарственные препараты</Typography>
        <Stack direction="row" spacing={1}>
          <FormControlLabel
            control={<Switch checked={activeOnly} onChange={(e) => setActiveOnly(e.target.checked)} size="small" />}
            label="Только активные"
          />
          <Button variant="contained" startIcon={<AddIcon />} onClick={handleAdd} size="small">
            Добавить лекарство
          </Button>
        </Stack>
      </Box>

      {expiredMedications.length > 0 && activeMedications.length > 0 && (
        <Alert severity="warning" icon={<WarningIcon />} sx={{ mb: 2 }}>
          У пациента есть {expiredMedications.length} просроченных назначений лекарств
        </Alert>
      )}

      {isLoading ? (
        <LoadingSpinner />
      ) : medications.length === 0 ? (
        <Alert severity="info">Лекарства не назначены</Alert>
      ) : (
        <TableContainer>
          <Table>
            <TableHead>
              <TableRow>
                <TableCell>Название</TableCell>
                <TableCell>Дозировка</TableCell>
                <TableCell>Частота приёма</TableCell>
                <TableCell>Способ</TableCell>
                <TableCell>Период</TableCell>
                <TableCell>Статус</TableCell>
                <TableCell>Режим</TableCell>
                <TableCell align="right">Действия</TableCell>
              </TableRow>
            </TableHead>
            <TableBody>
              {medications.map((medication) => (
                <TableRow key={medication.id} hover>
                  <TableCell>
                    <Box sx={{ display: 'flex', alignItems: 'center', gap: 1 }}>
                      <MedicationIcon fontSize="small" color="primary" />
                      <Typography variant="body2" fontWeight="medium">
                        {medication.name}
                      </Typography>
                    </Box>
                    {medication.indication && (
                      <Typography variant="caption" color="text.secondary">
                        {medication.indication}
                      </Typography>
                    )}
                  </TableCell>
                  <TableCell>{medication.dosage || '-'}</TableCell>
                  <TableCell>{medication.frequency || '-'}</TableCell>
                  <TableCell>{medication.route || '-'}</TableCell>
                  <TableCell>
                    {medication.startDate && (
                      <Typography variant="body2" fontSize="0.875rem">
                        С: {format(parseISO(medication.startDate), 'dd.MM.yyyy', { locale: ru })}
                      </Typography>
                    )}
                    {medication.endDate && (
                      <Typography variant="body2" fontSize="0.875rem">
                        До: {format(parseISO(medication.endDate), 'dd.MM.yyyy', { locale: ru })}
                      </Typography>
                    )}
                    {!medication.endDate && medication.startDate && (
                      <Typography variant="caption" color="text.secondary">
                        Постоянный приём
                      </Typography>
                    )}
                  </TableCell>
                  <TableCell>
                    <Chip
                      label={medication.isActive ? 'Активно' : 'Неактивно'}
                      color={medication.isActive ? 'success' : 'default'}
                      size="small"
                    />
                    {medication.endDate && isAfter(new Date(), parseISO(medication.endDate)) && (
                      <Chip label="Просрочено" color="error" size="small" sx={{ ml: 0.5 }} />
                    )}
                  </TableCell>
                  <TableCell>
                    <Stack direction="row" spacing={0.5}>
                      {medication.beforeMeal && <Chip label="До еды" size="small" variant="outlined" />}
                      {medication.afterMeal && <Chip label="После еды" size="small" variant="outlined" />}
                      {medication.withFood && <Chip label="С едой" size="small" variant="outlined" />}
                      {!medication.beforeMeal && !medication.afterMeal && !medication.withFood && (
                        <Typography variant="caption" color="text.secondary">
                          Не указано
                        </Typography>
                      )}
                    </Stack>
                    {medication.prescribedBy && (
                      <Typography variant="caption" color="text.secondary" display="block">
                        Назначил: {medication.prescribedBy}
                      </Typography>
                    )}
                  </TableCell>
                  <TableCell align="right">
                    <Stack direction="row" spacing={0.5} justifyContent="flex-end">
                      <Tooltip title="Редактировать">
                        <IconButton size="small" onClick={() => handleEdit(medication)}>
                          <EditIcon fontSize="small" />
                        </IconButton>
                      </Tooltip>
                      <IconButton
                        size="small"
                        onClick={(e) => setMenuAnchor({ element: e.currentTarget, medication })}
                      >
                        <MoreVertIcon fontSize="small" />
                      </IconButton>
                    </Stack>
                  </TableCell>
                </TableRow>
              ))}
            </TableBody>
          </Table>
        </TableContainer>
      )}

      {/* Menu */}
      <Menu
        anchorEl={menuAnchor?.element}
        open={!!menuAnchor}
        onClose={() => setMenuAnchor(null)}
      >
        {menuAnchor?.medication.isActive && (
          <MenuItem onClick={() => handleDeactivate(menuAnchor.medication)}>Деактивировать</MenuItem>
        )}
        <MenuItem
          onClick={() => {
            if (confirm(`Удалить "${menuAnchor?.medication.name}"?`)) {
              deleteMutation.mutate(menuAnchor!.medication.id)
            }
            setMenuAnchor(null)
          }}
          sx={{ color: 'error.main' }}
        >
          Удалить
        </MenuItem>
      </Menu>

      {/* Dialog */}
      <Dialog open={formOpen} onClose={() => setFormOpen(false)} maxWidth="md" fullWidth>
        <DialogTitle>{editMedication ? 'Редактирование лекарства' : 'Добавление лекарства'}</DialogTitle>
        <DialogContent>
          <Grid container spacing={2} sx={{ mt: 1 }}>
            <Grid item xs={12}>
              <TextField
                fullWidth
                required
                label="Название препарата"
                value={formData.name}
                onChange={(e) => setFormData({ ...formData, name: e.target.value })}
                size="small"
              />
            </Grid>
            <Grid item xs={12} sm={6}>
              <TextField
                fullWidth
                label="Дозировка"
                value={formData.dosage}
                onChange={(e) => setFormData({ ...formData, dosage: e.target.value })}
                size="small"
                placeholder="Например: 500 мг"
              />
            </Grid>
            <Grid item xs={12} sm={6}>
              <TextField
                fullWidth
                label="Частота приёма"
                value={formData.frequency}
                onChange={(e) => setFormData({ ...formData, frequency: e.target.value })}
                size="small"
                placeholder="Например: 2 раза в день"
              />
            </Grid>
            <Grid item xs={12}>
              <TextField
                fullWidth
                label="Способ применения"
                value={formData.route}
                onChange={(e) => setFormData({ ...formData, route: e.target.value })}
                size="small"
                placeholder="перорально, внутримышечно, внутривенно и т.д."
              />
            </Grid>
            <Grid item xs={12} sm={6}>
              <TextField
                fullWidth
                label="Дата начала"
                type="date"
                value={formData.startDate ? formData.startDate.split('T')[0] : ''}
                onChange={(e) => setFormData({ ...formData, startDate: e.target.value || undefined })}
                size="small"
                InputLabelProps={{ shrink: true }}
              />
            </Grid>
            <Grid item xs={12} sm={6}>
              <TextField
                fullWidth
                label="Дата окончания"
                type="date"
                value={formData.endDate ? formData.endDate.split('T')[0] : ''}
                onChange={(e) => setFormData({ ...formData, endDate: e.target.value || undefined })}
                size="small"
                InputLabelProps={{ shrink: true }}
              />
            </Grid>
            <Grid item xs={12}>
              <TextField
                fullWidth
                label="Показание"
                value={formData.indication || ''}
                onChange={(e) => setFormData({ ...formData, indication: e.target.value })}
                size="small"
              />
            </Grid>
            <Grid item xs={12}>
              <TextField
                fullWidth
                label="Примечания"
                multiline
                rows={2}
                value={formData.notes || ''}
                onChange={(e) => setFormData({ ...formData, notes: e.target.value })}
                size="small"
              />
            </Grid>
            <Grid item xs={12}>
              <Typography variant="subtitle2" gutterBottom>
                Режим приёма:
              </Typography>
              <Stack direction="row" spacing={2}>
                <FormControlLabel
                  control={
                    <Switch
                      checked={formData.beforeMeal || false}
                      onChange={(e) => setFormData({ ...formData, beforeMeal: e.target.checked })}
                      size="small"
                    />
                  }
                  label="До еды"
                />
                <FormControlLabel
                  control={
                    <Switch
                      checked={formData.afterMeal || false}
                      onChange={(e) => setFormData({ ...formData, afterMeal: e.target.checked })}
                      size="small"
                    />
                  }
                  label="После еды"
                />
                <FormControlLabel
                  control={
                    <Switch
                      checked={formData.withFood || false}
                      onChange={(e) => setFormData({ ...formData, withFood: e.target.checked })}
                      size="small"
                    />
                  }
                  label="С едой"
                />
              </Stack>
            </Grid>
          </Grid>
        </DialogContent>
        <DialogActions>
          <Button onClick={() => setFormOpen(false)}>Отмена</Button>
          <Button
            variant="contained"
            onClick={handleSave}
            disabled={createMutation.isPending || updateMutation.isPending || !formData.name}
          >
            {editMedication ? 'Сохранить' : 'Добавить'}
          </Button>
        </DialogActions>
      </Dialog>
    </Box>
  )
}


