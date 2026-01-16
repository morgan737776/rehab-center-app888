import React, { useState, useEffect } from 'react'
import {
  Box,
  Autocomplete,
  TextField,
  Button,
  Dialog,
  DialogTitle,
  DialogContent,
  DialogActions,
  Typography,
  Chip,
  Alert,
  CircularProgress,
} from '@mui/material'
import { useQuery } from '@tanstack/react-query'
import { emkService, PatientSearchResult, EMKPatientData } from '@/services/emk.service'
import { patientsService } from '@/services/patients.service'
import SearchIcon from '@mui/icons-material/Search'
import SyncIcon from '@mui/icons-material/Sync'
import PersonAddIcon from '@mui/icons-material/PersonAdd'

interface PatientEMKSelectorProps {
  value: { patientId?: string; externalEMKId?: string; patientName?: string } | null
  onChange: (value: { patientId?: string; externalEMKId?: string; patientName?: string } | null) => void
  onAddressChange?: (address?: string, latitude?: number, longitude?: number) => void
  disabled?: boolean
}

export const PatientEMKSelector: React.FC<PatientEMKSelectorProps> = ({
  value,
  onChange,
  onAddressChange,
  disabled = false,
}) => {
  const [searchTerm, setSearchTerm] = useState('')
  const [showEMKSearch, setShowEMKSearch] = useState(false)
  const [syncingPatient, setSyncingPatient] = useState(false)

  // Поиск в локальной БД
  const { data: localPatients = [], isLoading: loadingLocal } = useQuery({
    queryKey: ['patients', searchTerm],
    queryFn: () => patientsService.getAll({ search: searchTerm }),
    enabled: searchTerm.length >= 2,
  })

  // Поиск в ЭМК
  const {
    data: emkPatients = [],
    isLoading: loadingEMK,
    refetch: refetchEMK,
  } = useQuery({
    queryKey: ['emk-patients-search', searchTerm],
    queryFn: () => emkService.searchPatients(searchTerm),
    enabled: showEMKSearch && searchTerm.length >= 2,
  })

  // Полные данные пациента из ЭМК
  const [selectedEMKPatient, setSelectedEMKPatient] = useState<EMKPatientData | null>(null)

  const handleSyncFromEMK = async (externalEMKId: string) => {
    setSyncingPatient(true)
    try {
      const syncedPatient = await emkService.syncPatientFromEMK(externalEMKId)
      onChange({
        patientId: syncedPatient.id,
        patientName: `${syncedPatient.lastName} ${syncedPatient.firstName} ${syncedPatient.middleName || ''}`.trim(),
      })
      
      // Обновляем адрес, если есть координаты
      if (syncedPatient.address) {
        onAddressChange?.(
          syncedPatient.address,
          syncedPatient.addressLatitude,
          syncedPatient.addressLongitude
        )
      }

      setShowEMKSearch(false)
      setSearchTerm('')
    } catch (error: any) {
      console.error('Ошибка синхронизации пациента:', error)
    } finally {
      setSyncingPatient(false)
    }
  }

  const handleViewEMKDetails = async (externalEMKId: string) => {
    try {
      const patientData = await emkService.getPatientData(externalEMKId)
      setSelectedEMKPatient(patientData)
    } catch (error: any) {
      console.error('Ошибка получения данных пациента:', error)
    }
  }

  // Комбинированный список: сначала локальные, потом ЭМК
  const allPatients = [
    ...localPatients.map((p) => ({
      id: p.id,
      name: p.fullName,
      source: 'local' as const,
      patientId: p.id,
    })),
    ...emkPatients.map((p) => ({
      id: p.externalEMKId,
      name: `${p.lastName} ${p.firstName} ${p.middleName || ''}`.trim(),
      source: p.isSynced ? ('local' as const) : ('emk' as const),
      patientId: p.localPatientId,
      externalEMKId: p.externalEMKId,
      isSynced: p.isSynced,
    })),
  ]

  const selectedValue = value
    ? allPatients.find(
        (p) =>
          (value.patientId && p.patientId === value.patientId) ||
          (value.externalEMKId && p.externalEMKId === value.externalEMKId)
      ) || null
    : null

  return (
    <Box>
      <Box sx={{ display: 'flex', gap: 1, mb: 2 }}>
        <Autocomplete
          options={allPatients}
          getOptionLabel={(option) => option.name}
          value={selectedValue}
          onChange={(_, newValue) => {
            if (newValue) {
              if (newValue.source === 'emk' && !newValue.isSynced) {
                // Пациент из ЭМК, но не синхронизирован - нужно синхронизировать
                handleSyncFromEMK(newValue.externalEMKId!)
              } else {
                // Локальный пациент или уже синхронизированный
                onChange({
                  patientId: newValue.patientId,
                  externalEMKId: newValue.externalEMKId,
                  patientName: newValue.name,
                })
              }
            } else {
              onChange(null)
            }
          }}
          onInputChange={(_, newInputValue) => {
            setSearchTerm(newInputValue)
          }}
          loading={loadingLocal || loadingEMK}
          disabled={disabled || syncingPatient}
          renderInput={(params) => (
            <TextField
              {...params}
              label="Выберите пациента"
              placeholder="Начните вводить ФИО, СНИЛС или телефон..."
              helperText="Можно выбрать из локальной БД или синхронизировать из ЭМК"
            />
          )}
          renderOption={(props, option) => (
            <Box component="li" {...props}>
              <Box sx={{ display: 'flex', justifyContent: 'space-between', width: '100%', alignItems: 'center' }}>
                <Typography>{option.name}</Typography>
                {option.source === 'emk' && (
                  <Box sx={{ display: 'flex', gap: 1 }}>
                    {option.isSynced ? (
                      <Chip label="Синхронизирован" size="small" color="success" />
                    ) : (
                      <Chip
                        label="ЭМК"
                        size="small"
                        color="primary"
                        icon={<SyncIcon />}
                        onClick={(e) => {
                          e.stopPropagation()
                          handleSyncFromEMK(option.externalEMKId!)
                        }}
                      />
                    )}
                    <Button
                      size="small"
                      onClick={(e) => {
                        e.stopPropagation()
                        handleViewEMKDetails(option.externalEMKId!)
                      }}
                    >
                      Подробнее
                    </Button>
                  </Box>
                )}
              </Box>
            </Box>
          )}
          sx={{ flex: 1 }}
        />
        <Button
          variant="outlined"
          startIcon={<SearchIcon />}
          onClick={() => setShowEMKSearch(true)}
          disabled={disabled}
        >
          Поиск в ЭМК
        </Button>
      </Box>

      {syncingPatient && (
        <Alert severity="info" icon={<CircularProgress size={20} />}>
          Синхронизация пациента из ЭМК...
        </Alert>
      )}

      {/* Диалог поиска в ЭМК */}
      <Dialog open={showEMKSearch} onClose={() => setShowEMKSearch(false)} maxWidth="md" fullWidth>
        <DialogTitle>Поиск пациента в ЭМК</DialogTitle>
        <DialogContent>
          <TextField
            fullWidth
            label="Поиск по ФИО, СНИЛС или телефону"
            value={searchTerm}
            onChange={(e) => setSearchTerm(e.target.value)}
            sx={{ mb: 2 }}
            helperText="Введите минимум 2 символа для поиска"
          />

          {loadingEMK && (
            <Box sx={{ display: 'flex', justifyContent: 'center', p: 2 }}>
              <CircularProgress />
            </Box>
          )}

          {!loadingEMK && searchTerm.length >= 2 && emkPatients.length === 0 && (
            <Alert severity="info">Пациенты не найдены</Alert>
          )}

          {emkPatients.map((patient) => (
            <Box
              key={patient.externalEMKId}
              sx={{
                p: 2,
                mb: 1,
                border: '1px solid',
                borderColor: 'divider',
                borderRadius: 1,
                display: 'flex',
                justifyContent: 'space-between',
                alignItems: 'center',
              }}
            >
              <Box>
                <Typography variant="subtitle1">
                  {patient.lastName} {patient.firstName} {patient.middleName || ''}
                </Typography>
                <Typography variant="body2" color="text.secondary">
                  СНИЛС: {patient.snils || 'не указан'} | Адрес: {patient.address || 'не указан'}
                </Typography>
              </Box>
              <Box sx={{ display: 'flex', gap: 1 }}>
                {patient.isSynced ? (
                  <Chip label="Уже синхронизирован" color="success" />
                ) : (
                  <Button
                    variant="contained"
                    startIcon={<SyncIcon />}
                    onClick={() => handleSyncFromEMK(patient.externalEMKId)}
                    disabled={syncingPatient}
                  >
                    Синхронизировать
                  </Button>
                )}
              </Box>
            </Box>
          ))}
        </DialogContent>
        <DialogActions>
          <Button onClick={() => setShowEMKSearch(false)}>Закрыть</Button>
        </DialogActions>
      </Dialog>

      {/* Диалог детальной информации о пациенте из ЭМК */}
      <Dialog
        open={!!selectedEMKPatient}
        onClose={() => setSelectedEMKPatient(null)}
        maxWidth="md"
        fullWidth
      >
        <DialogTitle>Данные пациента из ЭМК</DialogTitle>
        <DialogContent>
          {selectedEMKPatient && (
            <Box sx={{ mt: 2 }}>
              <Typography variant="h6">Основная информация</Typography>
              <Typography>
                <strong>ФИО:</strong> {selectedEMKPatient.lastName} {selectedEMKPatient.firstName}{' '}
                {selectedEMKPatient.middleName || ''}
              </Typography>
              <Typography>
                <strong>Дата рождения:</strong> {new Date(selectedEMKPatient.dateOfBirth).toLocaleDateString()}
              </Typography>
              <Typography>
                <strong>Адрес:</strong> {selectedEMKPatient.address || 'не указан'}
              </Typography>
              {selectedEMKPatient.addressLatitude && selectedEMKPatient.addressLongitude && (
                <Typography variant="caption" color="text.secondary">
                  Координаты: {selectedEMKPatient.addressLatitude}, {selectedEMKPatient.addressLongitude}
                </Typography>
              )}

              {selectedEMKPatient.diagnoses.length > 0 && (
                <Box sx={{ mt: 2 }}>
                  <Typography variant="h6">Диагнозы</Typography>
                  {selectedEMKPatient.diagnoses.map((d, i) => (
                    <Typography key={i} variant="body2">
                      {d.code} - {d.name}
                    </Typography>
                  ))}
                </Box>
              )}

              {selectedEMKPatient.medications.length > 0 && (
                <Box sx={{ mt: 2 }}>
                  <Typography variant="h6">Лекарства</Typography>
                  {selectedEMKPatient.medications.map((m, i) => (
                    <Typography key={i} variant="body2">
                      {m.name} - {m.dosage} ({m.frequency})
                    </Typography>
                  ))}
                </Box>
              )}
            </Box>
          )}
        </DialogContent>
        <DialogActions>
          {selectedEMKPatient && (
            <Button
              variant="contained"
              startIcon={<SyncIcon />}
              onClick={() => handleSyncFromEMK(selectedEMKPatient.externalEMKId)}
              disabled={syncingPatient}
            >
              Синхронизировать в БД
            </Button>
          )}
          <Button onClick={() => setSelectedEMKPatient(null)}>Закрыть</Button>
        </DialogActions>
      </Dialog>
    </Box>
  )
}






