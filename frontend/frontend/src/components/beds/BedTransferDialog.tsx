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
  Grid,
  Alert,
  Box,
  Typography,
  Autocomplete,
  TextField,
} from '@mui/material'
import { useState, useEffect, useMemo } from 'react'
import { useQuery, useQueryClient } from '@tanstack/react-query'
import { api } from '@/services/api'
import { bedsService, WardDto, BedDto } from '@/services/beds.service'
import SwapHorizIcon from '@mui/icons-material/SwapHoriz'

interface BedTransferDialogProps {
  open: boolean
  onClose: () => void
  onSuccess: () => void
  sourceBedId: string | null
  patientId?: string | null
}

export const BedTransferDialog = ({
  open,
  onClose,
  onSuccess,
  sourceBedId,
  patientId,
}: BedTransferDialogProps) => {
  const queryClient = useQueryClient()
  const [selectedWardId, setSelectedWardId] = useState<string>('')
  const [selectedBedId, setSelectedBedId] = useState<string>('')
  const [transferReason, setTransferReason] = useState('')
  const [loading, setLoading] = useState(false)
  const [error, setError] = useState<string | null>(null)

  const { data: wards = [] } = useQuery({
    queryKey: ['beds-wards'],
    queryFn: () => bedsService.getWards(),
  })

  const availableBeds = useMemo(() => {
    if (!selectedWardId || !wards) return []
    const ward = wards.find((w) => w.id === selectedWardId)
    if (!ward) return []
    return ward.beds.filter((bed) => bed.status === 'Available' && bed.id !== sourceBedId)
  }, [selectedWardId, wards, sourceBedId])

  useEffect(() => {
    if (open) {
      setSelectedWardId('')
      setSelectedBedId('')
      setTransferReason('')
      setError(null)
    }
  }, [open])

  const handleTransfer = async () => {
    if (!selectedBedId) {
      setError('Выберите целевую койку')
      return
    }

    setLoading(true)
    setError(null)

    try {
      await api.post(`/beds/${sourceBedId}/transfer`, {
        targetBedId: selectedBedId,
        patientId: patientId,
        reason: transferReason,
      })
      queryClient.invalidateQueries({ queryKey: ['beds-wards'] })
      onSuccess()
      onClose()
    } catch (err: any) {
      setError(err.response?.data?.message || 'Ошибка перемещения пациента')
    } finally {
      setLoading(false)
    }
  }

  return (
    <Dialog open={open} onClose={onClose} maxWidth="sm" fullWidth>
      <DialogTitle>
        <Box sx={{ display: 'flex', alignItems: 'center', gap: 1 }}>
          <SwapHorizIcon />
          <Typography variant="h6">Перемещение пациента</Typography>
        </Box>
      </DialogTitle>
      <DialogContent dividers>
        {error && (
          <Alert severity="error" sx={{ mb: 2 }}>
            {error}
          </Alert>
        )}

        <Grid container spacing={2} sx={{ mt: 1 }}>
          <Grid item xs={12}>
            <FormControl fullWidth required>
              <InputLabel>Целевая палата</InputLabel>
              <Select
                value={selectedWardId}
                label="Целевая палата"
                onChange={(e) => {
                  setSelectedWardId(e.target.value)
                  setSelectedBedId('')
                }}
              >
                {wards
                  .filter((ward) => ward.availableBeds > 0)
                  .map((ward) => (
                    <MenuItem key={ward.id} value={ward.id}>
                      {ward.name} ({ward.availableBeds} свободно)
                    </MenuItem>
                  ))}
              </Select>
            </FormControl>
          </Grid>

          <Grid item xs={12}>
            <FormControl fullWidth required disabled={!selectedWardId}>
              <InputLabel>Целевая койка</InputLabel>
              <Select
                value={selectedBedId}
                label="Целевая койка"
                onChange={(e) => setSelectedBedId(e.target.value)}
              >
                {availableBeds.map((bed) => (
                  <MenuItem key={bed.id} value={bed.id}>
                    Койка {bed.bedNumber}
                  </MenuItem>
                ))}
              </Select>
            </FormControl>
          </Grid>

          <Grid item xs={12}>
            <TextField
              fullWidth
              label="Причина перемещения"
              multiline
              rows={3}
              value={transferReason}
              onChange={(e) => setTransferReason(e.target.value)}
              placeholder="Укажите причину перемещения пациента..."
            />
          </Grid>
        </Grid>
      </DialogContent>
      <DialogActions>
        <Button onClick={onClose} disabled={loading}>
          Отмена
        </Button>
        <Button onClick={handleTransfer} variant="contained" disabled={loading || !selectedBedId}>
          {loading ? 'Перемещение...' : 'Переместить'}
        </Button>
      </DialogActions>
    </Dialog>
  )
}

