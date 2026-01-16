import React, { useState } from 'react'
import {
  Box,
  Tabs,
  Tab,
  Paper,
  Typography,
  Stack,
  Chip,
  CircularProgress,
  Alert,
  List,
  ListItem,
  ListItemText,
  ListItemIcon,
  Divider,
  Card,
  CardContent,
} from '@mui/material'
import { useQuery } from '@tanstack/react-query'
import { format, parseISO } from 'date-fns'
import { ru } from 'date-fns/locale'
import HistoryIcon from '@mui/icons-material/History'
import ScienceIcon from '@mui/icons-material/Science'
import LocalHospitalIcon from '@mui/icons-material/LocalHospital'
import DescriptionIcon from '@mui/icons-material/Description'
import { clinicalDocumentsService } from '@/services/clinical/clinicalDocuments.service'
import { clinicalObservationsService } from '@/services/clinical/clinicalObservations.service'
import { medicalHistoryService } from '@/services/medicalHistory.service'
import type { ClinicalDocument } from '@/types/clinical.types'

interface DocumentHistoryPanelProps {
  patientId: string
  currentDocumentId?: string
  encounterId?: string
}

/**
 * ⭐ SPLIT VIEW (Разделенный экран v4.1)
 * Панель истории и лабораторных данных для правой части Split View
 */
export const DocumentHistoryPanel: React.FC<DocumentHistoryPanelProps> = ({
  patientId,
  currentDocumentId,
  encounterId,
}) => {
  const [activeTab, setActiveTab] = useState(0)

  // Загрузка истории документов
  const { data: documents, isLoading: documentsLoading } = useQuery({
    queryKey: ['clinical-documents', patientId, 'history'],
    queryFn: () => clinicalDocumentsService.getByPatientId(patientId),
    enabled: !!patientId,
  })

  // Загрузка лабораторных данных
  const { data: observations, isLoading: observationsLoading } = useQuery({
    queryKey: ['clinical-observations', patientId],
    queryFn: () => clinicalObservationsService.getByPatientId(patientId),
    enabled: !!patientId,
  })

  // Загрузка истории болезни
  const { data: medicalHistoryResponse, isLoading: historyLoading } = useQuery({
    queryKey: ['medical-history', patientId],
    queryFn: () => medicalHistoryService.getByPatient(patientId),
    enabled: !!patientId,
  })

  const medicalHistory = medicalHistoryResponse?.items || []

  const handleTabChange = (_event: React.SyntheticEvent, newValue: number) => {
    setActiveTab(newValue)
  }

  // Фильтруем документы, исключая текущий
  const filteredDocuments = documents?.filter((doc) => doc.id !== currentDocumentId) || []

  // Группируем наблюдения по категориям
  const vitalsObservations = observations?.filter((obs) => obs.category === 'Vitals') || []
  const labObservations = observations?.filter((obs) => obs.category === 'Lab') || []

  return (
    <Box sx={{ height: '100%', display: 'flex', flexDirection: 'column' }}>
      <Tabs value={activeTab} onChange={handleTabChange} variant="fullWidth">
        <Tab icon={<DescriptionIcon />} label="История документов" />
        <Tab icon={<ScienceIcon />} label="Лабораторные данные" />
        <Tab icon={<HistoryIcon />} label="История болезни" />
      </Tabs>

      <Box sx={{ flexGrow: 1, overflow: 'auto', p: 2 }}>
        {/* Вкладка: История документов */}
        {activeTab === 0 && (
          <Box>
            {documentsLoading ? (
              <CircularProgress />
            ) : filteredDocuments.length === 0 ? (
              <Alert severity="info">Нет других документов для отображения</Alert>
            ) : (
              <List>
                {filteredDocuments.map((doc, index) => (
                  <React.Fragment key={doc.id}>
                    <ListItem
                      sx={{
                        flexDirection: 'column',
                        alignItems: 'flex-start',
                        bgcolor: 'background.paper',
                        mb: 1,
                        borderRadius: 1,
                        border: '1px solid',
                        borderColor: 'divider',
                      }}
                    >
                      <Stack direction="row" spacing={1} alignItems="center" sx={{ width: '100%', mb: 1 }}>
                        <LocalHospitalIcon color="primary" fontSize="small" />
                        <Typography variant="subtitle1" fontWeight="bold">
                          {doc.title || doc.documentType}
                        </Typography>
                        <Chip label={doc.documentType} size="small" variant="outlined" />
                        {doc.isSigned && (
                          <Chip label="Подписан" size="small" color="success" />
                        )}
                      </Stack>
                      <Typography variant="body2" color="text.secondary">
                        Дата: {format(parseISO(doc.examinationDate), 'dd.MM.yyyy HH:mm', { locale: ru })}
                      </Typography>
                      {doc.signedByStaffName && (
                        <Typography variant="caption" color="text.secondary">
                          Подписал: {doc.signedByStaffName}
                        </Typography>
                      )}
                    </ListItem>
                    {index < filteredDocuments.length - 1 && <Divider />}
                  </React.Fragment>
                ))}
              </List>
            )}
          </Box>
        )}

        {/* Вкладка: Лабораторные данные */}
        {activeTab === 1 && (
          <Box>
            {observationsLoading ? (
              <CircularProgress />
            ) : observations?.length === 0 ? (
              <Alert severity="info">Нет лабораторных данных</Alert>
            ) : (
              <Stack spacing={2}>
                {/* Витальные показатели */}
                {vitalsObservations.length > 0 && (
                  <Card variant="outlined">
                    <CardContent>
                      <Typography variant="h6" gutterBottom>
                        Витальные показатели
                      </Typography>
                      <List dense>
                        {vitalsObservations.slice(0, 10).map((obs) => (
                          <ListItem key={obs.id}>
                            <ListItemIcon>
                              <ScienceIcon fontSize="small" />
                            </ListItemIcon>
                            <ListItemText
                              primary={obs.displayName || obs.code}
                              secondary={
                                <>
                                  <Typography variant="body2" component="span">
                                    {typeof obs.value === 'object' && obs.value !== null
                                      ? JSON.stringify(obs.value)
                                      : String(obs.value)}
                                  </Typography>
                                  <Typography variant="caption" component="span" sx={{ ml: 1 }}>
                                    {format(parseISO(obs.effectiveDateTime), 'dd.MM.yyyy HH:mm', { locale: ru })}
                                  </Typography>
                                </>
                              }
                            />
                          </ListItem>
                        ))}
                      </List>
                    </CardContent>
                  </Card>
                )}

                {/* Лабораторные анализы */}
                {labObservations.length > 0 && (
                  <Card variant="outlined">
                    <CardContent>
                      <Typography variant="h6" gutterBottom>
                        Лабораторные анализы
                      </Typography>
                      <List dense>
                        {labObservations.slice(0, 10).map((obs) => (
                          <ListItem key={obs.id}>
                            <ListItemIcon>
                              <ScienceIcon fontSize="small" />
                            </ListItemIcon>
                            <ListItemText
                              primary={obs.displayName || obs.code}
                              secondary={
                                <>
                                  <Typography variant="body2" component="span">
                                    {typeof obs.value === 'object' && obs.value !== null
                                      ? JSON.stringify(obs.value)
                                      : String(obs.value)}
                                  </Typography>
                                  {obs.interpretation && (
                                    <Chip
                                      label={obs.interpretation}
                                      size="small"
                                      color={
                                        obs.interpretation === 'high' || obs.interpretation === 'critical'
                                          ? 'error'
                                          : obs.interpretation === 'low'
                                          ? 'warning'
                                          : 'success'
                                      }
                                      sx={{ ml: 1 }}
                                    />
                                  )}
                                  <Typography variant="caption" component="span" sx={{ ml: 1 }}>
                                    {format(parseISO(obs.effectiveDateTime), 'dd.MM.yyyy HH:mm', { locale: ru })}
                                  </Typography>
                                </>
                              }
                            />
                          </ListItem>
                        ))}
                      </List>
                    </CardContent>
                  </Card>
                )}
              </Stack>
            )}
          </Box>
        )}

        {/* Вкладка: История болезни */}
        {activeTab === 2 && (
          <Box>
            {historyLoading ? (
              <CircularProgress />
            ) : !medicalHistory || medicalHistory.length === 0 ? (
              <Alert severity="info">Нет записей в истории болезни</Alert>
            ) : (
              <List>
                {medicalHistory.slice(0, 20).map((entry, index) => (
                  <React.Fragment key={entry.id}>
                    <ListItem
                      sx={{
                        flexDirection: 'column',
                        alignItems: 'flex-start',
                        bgcolor: 'background.paper',
                        mb: 1,
                        borderRadius: 1,
                        border: '1px solid',
                        borderColor: 'divider',
                      }}
                    >
                      <Stack direction="row" spacing={1} alignItems="center" sx={{ width: '100%', mb: 1 }}>
                        <HistoryIcon color="primary" fontSize="small" />
                        <Typography variant="subtitle1" fontWeight="bold">
                          {entry.title}
                        </Typography>
                        <Chip label={entry.entryType} size="small" variant="outlined" />
                      </Stack>
                      <Typography variant="body2" color="text.secondary">
                        Дата: {format(parseISO(entry.entryDate), 'dd.MM.yyyy HH:mm', { locale: ru })}
                      </Typography>
                      {entry.description && (
                        <Typography variant="body2" sx={{ mt: 1 }}>
                          {entry.description}
                        </Typography>
                      )}
                    </ListItem>
                    {index < medicalHistory.length - 1 && <Divider />}
                  </React.Fragment>
                ))}
              </List>
            )}
          </Box>
        )}
      </Box>
    </Box>
  )
}


