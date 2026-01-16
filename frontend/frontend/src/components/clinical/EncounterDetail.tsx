import { useState } from 'react'
import {
  Box,
  Typography,
  Paper,
  Tabs,
  Tab,
  Button,
  Stack,
  Chip,
  Card,
  CardContent,
  Divider,
  Alert,
  IconButton,
  Dialog,
  DialogTitle,
  DialogContent,
  DialogActions,
} from '@mui/material'
import { useQuery } from '@tanstack/react-query'
import { LoadingSpinner } from '@/components/common/LoadingSpinner'
import { encountersService } from '@/services/clinical/encounters.service'
import { EncounterStatus } from '@/types/clinical.types'
import type { Encounter } from '@/types/clinical.types'
import { EncountersList } from './EncountersList'
import { ClinicalDocumentsList } from './ClinicalDocumentsList'
import { ClinicalOrdersList } from './ClinicalOrdersList'
import { EncounterDiagnosesList } from './EncounterDiagnosesList'
import { SmartAssessmentForm } from './SmartAssessmentForm'
import { PatientContextBar } from './PatientContextBar'
import { ProblemListPanel } from './ProblemListPanel'
import { OrderSetSelector } from './OrderSetSelector'
import { format, parseISO } from 'date-fns'
import { ru } from 'date-fns/locale'
import CloseIcon from '@mui/icons-material/Close'
import PersonIcon from '@mui/icons-material/Person'
import AccessTimeIcon from '@mui/icons-material/AccessTime'
import LocalHospitalIcon from '@mui/icons-material/LocalHospital'
import AssessmentIcon from '@mui/icons-material/Assessment'

interface EncounterDetailProps {
  encounterId: string
  onClose?: () => void
}

const ENCOUNTER_STATUS_LABELS: Record<EncounterStatus, string> = {
  [EncounterStatus.Scheduled]: 'Запланирован',
  [EncounterStatus.InProgress]: 'В процессе',
  [EncounterStatus.Completed]: 'Завершен',
  [EncounterStatus.Signed]: 'Подписан',
  [EncounterStatus.Cancelled]: 'Отменен',
}

export const EncounterDetail: React.FC<EncounterDetailProps> = ({ encounterId, onClose }) => {
  const [activeTab, setActiveTab] = useState(0)
  const [showSmartAssessmentDialog, setShowSmartAssessmentDialog] = useState(false)

  const { data: encounter, isLoading, error } = useQuery({
    queryKey: ['encounter', encounterId],
    queryFn: () => encountersService.getById(encounterId),
  })

  if (isLoading) return <LoadingSpinner />

  if (error || !encounter) {
    return (
      <Alert severity="error">
        Ошибка при загрузке случая обслуживания: {error instanceof Error ? error.message : 'Неизвестная ошибка'}
      </Alert>
    )
  }

  return (
    <Box>
      {/* Patient Context Bar - показывается когда открыт encounter с patientId */}
      {encounter.patientId && (
        <Box sx={{ mb: 2 }}>
          <PatientContextBar patientId={encounter.patientId} />
        </Box>
      )}

      {/* ⭐ ПРОБЛЕМНЫЙ СПИСОК (Problem List Management v4.1) - показывается перед вкладками */}
      {encounter.patientId && (
        <Box sx={{ mb: 2 }}>
          <ProblemListPanel
            patientId={encounter.patientId}
            encounterId={encounterId}
            compact={false}
            onSelectProblem={(problem) => {
              // При выборе проблемы из списка, можно автоматически заполнить форму диагноза
              // Это будет обработано в EncounterDiagnosesList
            }}
          />
        </Box>
      )}
      <Paper sx={{ p: 2, mb: 2 }}>
        <Stack direction="row" justifyContent="space-between" alignItems="flex-start" sx={{ mb: 2 }}>
          <Box>
            <Typography variant="h5" gutterBottom>
              Случай обслуживания
            </Typography>
            <Stack direction="row" spacing={2} sx={{ mt: 1 }}>
              <Chip
                icon={<PersonIcon />}
                label={`Пациент: ${encounter.patientName || '-'}`}
                variant="outlined"
              />
              <Chip
                icon={<AccessTimeIcon />}
                label={`${format(parseISO(encounter.startTime), 'dd.MM.yyyy HH:mm', { locale: ru })}`}
                variant="outlined"
              />
              <Chip
                label={ENCOUNTER_STATUS_LABELS[encounter.status] || encounter.status}
                color={encounter.status === EncounterStatus.InProgress ? 'primary' : 'default'}
              />
            </Stack>
          </Box>
          {onClose && (
            <IconButton onClick={onClose}>
              <CloseIcon />
            </IconButton>
          )}
        </Stack>

        <Divider sx={{ my: 2 }} />

        {/* Кнопка создания умного осмотра */}
        <Stack direction="row" spacing={2} sx={{ mb: 2 }}>
          <Button
            variant="contained"
            startIcon={<AssessmentIcon />}
            onClick={() => setShowSmartAssessmentDialog(true)}
            disabled={encounter.status === EncounterStatus.Signed}
          >
            Создать умный осмотр
          </Button>
        </Stack>

        {/* Информация о случае обслуживания */}
        <Stack spacing={2}>
          <Card variant="outlined">
            <CardContent>
              <Typography variant="subtitle2" color="text.secondary" gutterBottom>
                Информация о случае обслуживания
              </Typography>
              <Stack spacing={1} sx={{ mt: 1 }}>
                <Box>
                  <Typography variant="body2" color="text.secondary">
                    Врач:
                  </Typography>
                  <Typography variant="body1">{encounter.staffName || '-'}</Typography>
                </Box>
                {encounter.chiefComplaint && (
                  <Box>
                    <Typography variant="body2" color="text.secondary">
                      Причина обращения:
                    </Typography>
                    <Typography variant="body1">{encounter.chiefComplaint}</Typography>
                  </Box>
                )}
                {encounter.duration && (
                  <Box>
                    <Typography variant="body2" color="text.secondary">
                      Длительность:
                    </Typography>
                    <Typography variant="body1">
                      {Math.floor(parseInt(encounter.duration) / 60)} мин
                    </Typography>
                  </Box>
                )}
              </Stack>
            </CardContent>
          </Card>
        </Stack>
      </Paper>

      {/* Вкладки с содержимым */}
      <Paper>
        <Tabs value={activeTab} onChange={(_, newValue) => setActiveTab(newValue)}>
          <Tab label="Диагнозы" />
          <Tab label="Документы" />
          <Tab label="Назначения" />
        </Tabs>

        <Box sx={{ p: 2 }}>
          {activeTab === 0 && <EncounterDiagnosesList encounterId={encounterId} />}
          {activeTab === 1 && <ClinicalDocumentsList encounterId={encounterId} />}
          {activeTab === 2 && <ClinicalOrdersList encounterId={encounterId} />}
        </Box>
      </Paper>

      {/* Диалог создания умного осмотра */}
      <Dialog
        open={showSmartAssessmentDialog}
        onClose={() => setShowSmartAssessmentDialog(false)}
        maxWidth="md"
        fullWidth
        PaperProps={{
          sx: { maxHeight: '90vh' }
        }}
      >
        <DialogTitle>
          Создать умный осмотр
        </DialogTitle>
        <DialogContent dividers>
          <SmartAssessmentForm
            encounterId={encounterId}
            onSuccess={() => {
              setShowSmartAssessmentDialog(false)
              // Обновляем список документов
              window.location.reload()
            }}
            onCancel={() => setShowSmartAssessmentDialog(false)}
          />
        </DialogContent>
      </Dialog>
    </Box>
  )
}

