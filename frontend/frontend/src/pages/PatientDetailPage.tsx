import { useParams, useNavigate, useSearchParams } from 'react-router-dom'
import { useState, useEffect } from 'react'
import {
  Box,
  Typography,
  Paper,
  Tabs,
  Tab,
  Grid,
  Card,
  CardContent,
  CardActions,
  Button,
  Chip,
  Table,
  TableBody,
  TableCell,
  TableContainer,
  TableHead,
  TableRow,
  Alert,
  Divider,
  IconButton,
  Menu,
  MenuItem,
  Dialog,
  DialogTitle,
  DialogContent,
  DialogActions,
} from '@mui/material'
import { PatientScheduleView } from '@/components/schedule/PatientScheduleView'
import { AppointmentForm } from '@/components/forms/AppointmentForm'
import CalendarTodayIcon from '@mui/icons-material/CalendarToday'
import { useQuery, useQueryClient } from '@tanstack/react-query'
import { api } from '@/services/api'
import { LoadingSpinner } from '@/components/common/LoadingSpinner'
import { DiagnosisForm } from '@/components/forms/DiagnosisForm'
import { ProgressMetricForm } from '@/components/forms/ProgressMetricForm'
import { RehabilitationCourseForm } from '@/components/forms/RehabilitationCourseForm'
import { ProgressMetricsChart } from '@/components/charts/ProgressMetricsChart'
import { MedicationsTab } from '@/components/patients/MedicationsTab'
import { MedicalHistoryTimeline } from '@/components/patients/MedicalHistoryTimeline'
import { DocumentsTab } from '@/components/patients/DocumentsTab'
import { CallRecordsHistoryTab } from '@/components/patients/CallRecordsHistoryTab'
import { rehabilitationCoursesService, RehabilitationCourseDto } from '@/services/rehabilitationCourses.service'
import { mobileBrigadesService } from '@/services/mobileBrigades.service'
import { CompleteCourseDialog } from '@/components/courses/CompleteCourseDialog'
import { AssignBrigadeDialog } from '@/components/courses/AssignBrigadeDialog'
import { RehabPlansTab } from '@/components/rehab/RehabPlansTab'
import { PatientForm } from '@/components/forms/PatientForm'
import { PatientExtendedDataTabs } from '@/components/patients/PatientExtendedDataTabs'
import { PatientContextBar } from '@/components/patients/PatientContextBar'
import { RehabHistoryTimeline } from '@/components/rehabilitation/RehabHistoryTimeline'
import ArrowBackIcon from '@mui/icons-material/ArrowBack'
import EditIcon from '@mui/icons-material/Edit'
import DeleteIcon from '@mui/icons-material/Delete'
import MoreVertIcon from '@mui/icons-material/MoreVert'
import CheckCircleIcon from '@mui/icons-material/CheckCircle'
import LocalHospitalIcon from '@mui/icons-material/LocalHospital'
import MedicalServicesIcon from '@mui/icons-material/MedicalServices'
import AssignmentIcon from '@mui/icons-material/Assignment'
import TrendingUpIcon from '@mui/icons-material/TrendingUp'
import InfoIcon from '@mui/icons-material/Info'
import PhoneIcon from '@mui/icons-material/Phone'
import PsychologyIcon from '@mui/icons-material/Psychology'
import Tooltip from '@mui/material/Tooltip'

interface TabPanelProps {
  children?: React.ReactNode
  index: number
  value: number
}

function TabPanel(props: TabPanelProps) {
  const { children, value, index, ...other } = props
  return (
    <div role="tabpanel" hidden={value !== index} {...other}>
      {value === index && <Box sx={{ p: 3 }}>{children}</Box>}
    </div>
  )
}

const PatientDetailPage = () => {
  const { id } = useParams<{ id: string }>()
  const navigate = useNavigate()
  const [searchParams] = useSearchParams()
  const [tabValue, setTabValue] = useState(() => {
    const tab = searchParams.get('tab')
    if (tab === 'diagnoses') return 0
    if (tab === 'courses') return 1
    if (tab === 'rehab-plans') return 2
    if (tab === 'metrics') return 3
    if (tab === 'medications') return 4
    if (tab === 'history') return 5
    if (tab === 'documents') return 6
    if (tab === 'schedule') return 7
    if (tab === 'calls') return 8
    if (tab === 'extended') return 9
    return 0
  })
  const [appointmentFormOpen, setAppointmentFormOpen] = useState(false)
  const [selectedAppointmentDate, setSelectedAppointmentDate] = useState<Date | null>(null)
  const [selectedAppointmentTime, setSelectedAppointmentTime] = useState<string | null>(null)
  const [diagnosisFormOpen, setDiagnosisFormOpen] = useState(false)
  const [editingDiagnosis, setEditingDiagnosis] = useState<any | null>(null)
  const [metricFormOpen, setMetricFormOpen] = useState(false)
  const [courseFormOpen, setCourseFormOpen] = useState(false)
  const [editingCourse, setEditingCourse] = useState<RehabilitationCourseDto | null>(null)
  const [deleteConfirmOpen, setDeleteConfirmOpen] = useState(false)
  const [courseToDelete, setCourseToDelete] = useState<RehabilitationCourseDto | null>(null)
  const [completeDialogOpen, setCompleteDialogOpen] = useState(false)
  const [courseToComplete, setCourseToComplete] = useState<RehabilitationCourseDto | null>(null)
  const [assignBrigadeDialogOpen, setAssignBrigadeDialogOpen] = useState(false)
  const [courseToAssignBrigade, setCourseToAssignBrigade] = useState<RehabilitationCourseDto | null>(null)
  const [courseMenuAnchor, setCourseMenuAnchor] = useState<null | HTMLElement>(null)
  const [selectedCourse, setSelectedCourse] = useState<RehabilitationCourseDto | null>(null)
  const [courseHistoryDialogOpen, setCourseHistoryDialogOpen] = useState(false)
  const [selectedCourseForHistory, setSelectedCourseForHistory] = useState<string | null>(null)
  const [patientFormOpen, setPatientFormOpen] = useState(false)
  const queryClient = useQueryClient()
  
  // Загружаем бригады для назначения
  const { data: brigades = [] } = useQuery({
    queryKey: ['mobile-brigades'],
    queryFn: () => mobileBrigadesService.getAll(),
    enabled: assignBrigadeDialogOpen,
  })

  const { data: patientData, isLoading, error } = useQuery({
    queryKey: ['patient-full', id],
    queryFn: async () => {
      const response = await api.get(`/patients/${id}/full`)
      return response.data
    },
    enabled: !!id,
  })

  // Нормализуем данные пациента (вычисляем до условных возвратов, но используем только если данные есть)
  const patient = patientData?.patient || patientData?.Patient
  const diagnosesRaw = patientData?.diagnoses || patientData?.Diagnoses
  const diagnoses = Array.isArray(diagnosesRaw) ? diagnosesRaw : []
  const courses = patientData?.courses || patientData?.Courses || []
  const metrics = patientData?.progressMetrics || patientData?.ProgressMetrics || []
  
  // Отладочный вывод для проверки структуры данных (должен быть до условных возвратов)
  useEffect(() => {
    if (patientData) {
      console.log('=== PatientData Debug ===')
      console.log('Full patientData:', patientData)
      console.log('Raw diagnoses:', diagnosesRaw)
      console.log('Normalized diagnoses array:', diagnoses)
      console.log('Diagnoses length:', diagnoses.length)
      if (diagnoses.length > 0) {
        const firstDiag = diagnoses[0]
        console.log('First diagnosis FULL:', JSON.stringify(firstDiag, null, 2))
        console.log('First diagnosis keys:', Object.keys(firstDiag || {}))
        console.log('First diagnosis ALL values:', {
          id: firstDiag.id || firstDiag.Id,
          icD10Code: firstDiag.icD10Code,
          ICD10Code: firstDiag.ICD10Code,
          icd10Code: firstDiag.icd10Code,
          icD10Description: firstDiag.icD10Description,
          ICD10Description: firstDiag.ICD10Description,
          icd10Description: firstDiag.icd10Description,
          diagnosisType: firstDiag.diagnosisType || firstDiag.DiagnosisType,
          diagnosisDate: firstDiag.diagnosisDate || firstDiag.DiagnosisDate,
        })
      } else {
        console.warn('No diagnoses found!')
      }
    }
  }, [patientData, diagnoses, diagnosesRaw])

  const handleDiagnosisSuccess = () => {
    queryClient.invalidateQueries({ queryKey: ['patient-full', id] })
  }

  if (isLoading) {
    return <LoadingSpinner />
  }

  if (error) {
    return (
      <Alert severity="error">
        Ошибка при загрузке данных пациента: {error instanceof Error ? error.message : 'Неизвестная ошибка'}
      </Alert>
    )
  }

  if (!patient) {
    return <Alert severity="warning">Пациент не найден</Alert>
  }

  return (
    <Box>
      <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', mb: 3 }}>
        <Button startIcon={<ArrowBackIcon />} onClick={() => navigate('/patients')}>
          Назад
        </Button>
        <Button
          variant="contained"
          startIcon={<EditIcon />}
          onClick={() => setPatientFormOpen(true)}
        >
          Редактировать
        </Button>
      </Box>

      <Typography variant="h4" component="h1" gutterBottom>
        {patient.lastName} {patient.firstName} {patient.middleName || ''} - ЭМК
      </Typography>

      {/* Контекстная панель пациента */}
      <PatientContextBar
        patient={{
          id: patient.id,
          lastName: patient.lastName || '',
          firstName: patient.firstName || '',
          middleName: patient.middleName,
          birthDate: patient.birthDate,
          bloodGroup: patient.bloodType || patient.bloodGroup,
          allergies: patient.allergies ? (typeof patient.allergies === 'string' ? [patient.allergies] : patient.allergies) : undefined,
          primaryDiagnosis: diagnosesRaw?.find((d: any) => {
            const type = d.diagnosisType || d.DiagnosisType
            return type === 'Основной' || type === 'Primary'
          })?.icD10Description || diagnosesRaw?.[0]?.icD10Description,
        }}
      />

      <Grid container spacing={3} sx={{ mt: 2 }}>
        <Grid item xs={12} md={4}>
          <Paper sx={{ p: 3 }}>
            <Typography variant="h6" gutterBottom>
              Персональные данные
            </Typography>
            <Divider sx={{ my: 2 }} />
            <Box sx={{ display: 'flex', flexDirection: 'column', gap: 1.5 }}>
              <Box>
                <Typography variant="body2" color="text.secondary">
                  Дата рождения
                </Typography>
                <Typography variant="body1">
                  {patient.dateOfBirth
                    ? new Date(patient.dateOfBirth).toLocaleDateString('ru-RU')
                    : '-'}{' '}
                  {patient.dateOfBirth
                    ? `(${Math.floor((new Date().getTime() - new Date(patient.dateOfBirth).getTime()) / (365.25 * 24 * 60 * 60 * 1000))} лет)`
                    : ''}
                </Typography>
              </Box>
              <Box>
                <Typography variant="body2" color="text.secondary">
                  Пол
                </Typography>
                <Typography variant="body1">
                  {patient.gender === 'Male' ? 'Мужской' : patient.gender === 'Female' ? 'Женский' : '-'}
                </Typography>
              </Box>
              <Box>
                <Typography variant="body2" color="text.secondary">
                  Телефон
                </Typography>
                <Typography variant="body1">{patient.phone || '-'}</Typography>
              </Box>
              <Box>
                <Typography variant="body2" color="text.secondary">
                  Email
                </Typography>
                <Typography variant="body1">{patient.email || '-'}</Typography>
              </Box>
              <Box>
                <Typography variant="body2" color="text.secondary">
                  СНИЛС
                </Typography>
                <Typography variant="body1">{patient.snils || '-'}</Typography>
              </Box>
              <Box>
                <Typography variant="body2" color="text.secondary">
                  Полис ОМС
                </Typography>
                <Typography variant="body1">{patient.medicalPolicy || '-'}</Typography>
              </Box>
              <Box>
                <Typography variant="body2" color="text.secondary">
                  Адрес регистрации
                </Typography>
                <Typography variant="body1">{patient.registeredAddress || '-'}</Typography>
              </Box>
              <Box>
                <Typography variant="body2" color="text.secondary">
                  Фактический адрес проживания
                </Typography>
                <Typography variant="body1">{patient.actualAddress || '-'}</Typography>
              </Box>
              <Box>
                <Typography variant="body2" color="text.secondary">
                  Паспорт
                </Typography>
                <Typography variant="body1">
                  {patient.passportSeries && patient.passportNumber
                    ? `${patient.passportSeries} ${patient.passportNumber}`
                    : '-'}
                  {patient.passportIssuedBy && (
                    <>
                      <br />
                      выдан: {patient.passportIssuedBy}
                      {patient.passportIssueDate && (
                        <>
                          <br />
                          дата: {new Date(patient.passportIssueDate).toLocaleDateString('ru-RU')}
                        </>
                      )}
                      {patient.passportSubdivisionCode && (
                        <>
                          <br />
                          код: {patient.passportSubdivisionCode}
                        </>
                      )}
                    </>
                  )}
                </Typography>
              </Box>
              <Box>
                <Typography variant="body2" color="text.secondary">
                  Правовой статус
                </Typography>
                <Typography variant="body1">
                  {patient.legalCapacityStatus || '-'}
                  {patient.disabilityGroup && `, инвалидность: ${patient.disabilityGroup} группа`}
                </Typography>
              </Box>
              <Box>
                <Typography variant="body2" color="text.secondary">
                  Группа крови
                </Typography>
                <Typography variant="body1">{patient.bloodType || '-'}</Typography>
              </Box>
              <Box>
                <Typography variant="body2" color="text.secondary">
                  Антропометрия
                </Typography>
                <Typography variant="body1">
                  Рост: {patient.height ? `${patient.height} см` : '-'}, Вес:{' '}
                  {patient.weight ? `${patient.weight} кг` : '-'}
                </Typography>
              </Box>
              {patient.allergies && (
                <Box>
                  <Typography variant="body2" color="text.secondary">
                    Аллергии
                  </Typography>
                  <Typography variant="body1">{patient.allergies}</Typography>
                </Box>
              )}
            </Box>
            {patient.medicalHistory && (
              <>
                <Divider sx={{ my: 2 }} />
                <Typography variant="h6" gutterBottom>
                  Анамнез
                </Typography>
                <Typography variant="body2">{patient.medicalHistory}</Typography>
              </>
            )}
          </Paper>
        </Grid>

        <Grid item xs={12} md={8}>
          <Paper sx={{ p: 3 }}>
            <Tabs value={tabValue} onChange={(_, newValue) => setTabValue(newValue)}>
              <Tab icon={<MedicalServicesIcon />} iconPosition="start" label="Диагнозы" />
              <Tab icon={<LocalHospitalIcon />} iconPosition="start" label="Курсы реабилитации" />
              <Tab icon={<PsychologyIcon />} iconPosition="start" label="Планы реабилитации" />
              <Tab icon={<TrendingUpIcon />} iconPosition="start" label="Метрики прогресса" />
              <Tab icon={<AssignmentIcon />} iconPosition="start" label="Лекарства" />
              <Tab icon={<InfoIcon />} iconPosition="start" label="История болезни" />
              <Tab icon={<AssignmentIcon />} iconPosition="start" label="Документы" />
              <Tab icon={<CalendarTodayIcon />} iconPosition="start" label="Расписание" />
              <Tab icon={<PhoneIcon />} iconPosition="start" label="История звонков" />
            </Tabs>

            <TabPanel value={tabValue} index={0}>
              <Box sx={{ display: 'flex', justifyContent: 'space-between', mb: 2 }}>
                <Typography variant="h6">Диагнозы (МКБ-10)</Typography>
                <Box sx={{ display: 'flex', gap: 1 }}>
                  {diagnoses.some((d: any) => {
                    const code = d.icD10Code || d.ICD10Code || d.icd10Code || ''
                    const desc = d.icD10Description || d.ICD10Description || d.icd10Description || ''
                    return !code && !desc
                  }) && (
                    <Alert severity="info" sx={{ mr: 2 }}>
                      Некоторые диагнозы не имеют кода и описания. Отредактируйте их для добавления данных из справочника МКБ-10.
                    </Alert>
                  )}
                  <Button variant="outlined" size="small" onClick={() => setDiagnosisFormOpen(true)}>
                    Добавить диагноз
                  </Button>
                </Box>
              </Box>
              {diagnoses.length > 0 ? (
                <TableContainer>
                  <Table>
                    <TableHead>
                      <TableRow>
                        <TableCell sx={{ minWidth: 100 }}>Дата</TableCell>
                        <TableCell sx={{ minWidth: 120 }}>Код МКБ-10</TableCell>
                        <TableCell sx={{ minWidth: 300 }}>Диагноз</TableCell>
                        <TableCell sx={{ minWidth: 120 }}>Тип</TableCell>
                        <TableCell sx={{ minWidth: 200 }}>Примечания</TableCell>
                        <TableCell sx={{ minWidth: 100 }}>Действия</TableCell>
                      </TableRow>
                    </TableHead>
                    <TableBody>
                      {diagnoses && Array.isArray(diagnoses) && diagnoses.length > 0 ? diagnoses.map((d: any, index: number) => {
                        if (!d) return null
                        
                        const diagnosisId = d.id || d.Id
                        if (!diagnosisId) return null
                        
                        // ФИНАЛЬНАЯ ВЕРСИЯ - данные приходят как icD10Code и icD10Description (CamelCase от бэкенда)
                        // Прямое обращение к полям - приоритет icD10Code (CamelCase версия)
                        const icd10Code = d.icD10Code || d.ICD10Code || d.icd10Code || "-"
                        const icd10Description = d.icD10Description || d.ICD10Description || d.icd10Description || "-"
                        const notes = d.notes || d.Notes || "-"
                        const diagnosisType = d.diagnosisType || d.DiagnosisType || "-"
                        const diagnosisDate = d.diagnosisDate || d.DiagnosisDate
                        
                        return (
                          <TableRow key={diagnosisId || `diagnosis-${index}`}>
                            <TableCell>
                              {diagnosisDate ? new Date(diagnosisDate).toLocaleDateString('ru-RU') : '-'}
                            </TableCell>
                            <TableCell>
                              {icd10Code !== "-" ? (
                                <Chip label={icd10Code} size="small" color="primary" />
                              ) : (
                                <Typography variant="body2" color="text.secondary">-</Typography>
                              )}
                            </TableCell>
                            <TableCell>
                              {icd10Description !== "-" ? (
                                <Typography variant="body2">{icd10Description}</Typography>
                              ) : (
                                <Typography variant="body2" color="text.secondary">Не указано</Typography>
                              )}
                            </TableCell>
                            <TableCell>
                              {diagnosisType !== "-" ? (
                                <Chip 
                                  label={diagnosisType} 
                                  size="small" 
                                  color={diagnosisType === 'Основной' ? 'primary' : 'default'}
                                />
                              ) : (
                                <Typography variant="body2" color="text.secondary">-</Typography>
                              )}
                            </TableCell>
                            <TableCell>
                              {notes !== "-" ? (
                                <Typography variant="body2">{notes}</Typography>
                              ) : (
                                <Typography variant="body2" color="text.secondary">-</Typography>
                              )}
                            </TableCell>
                            <TableCell>
                              <Box sx={{ display: 'flex', gap: 0.5 }}>
                                <IconButton
                                  size="small"
                                  onClick={() => {
                                    const editData = {
                                      id: diagnosisId,
                                      icd10Code: icd10Code !== "-" ? icd10Code : "",
                                      icd10Description: icd10Description !== "-" ? icd10Description : "",
                                      diagnosisType: diagnosisType !== "-" ? diagnosisType : "",
                                      diagnosisDate: diagnosisDate,
                                      notes: notes !== "-" ? notes : "",
                                      icd10ReferenceId: d.ICD10ReferenceId || d.icd10ReferenceId,
                                    }
                                    setEditingDiagnosis(editData)
                                    setDiagnosisFormOpen(true)
                                  }}
                                  color="primary"
                                >
                                  <EditIcon fontSize="small" />
                                </IconButton>
                                <IconButton
                                  size="small"
                                  onClick={async () => {
                                    if (window.confirm('Вы уверены, что хотите удалить этот диагноз?')) {
                                      try {
                                        await api.delete(`/patients/${id}/diagnoses/${diagnosisId}`)
                                        queryClient.invalidateQueries({ queryKey: ['patient-full', id] })
                                        queryClient.invalidateQueries({ queryKey: ['patient-diagnoses', id] })
                                      } catch (error: any) {
                                        console.error('Ошибка удаления диагноза:', error)
                                        alert(error.response?.data?.message || 'Ошибка при удалении диагноза')
                                      }
                                    }
                                  }}
                                  color="error"
                                >
                                  <DeleteIcon fontSize="small" />
                                </IconButton>
                              </Box>
                            </TableCell>
                          </TableRow>
                        )
                      }).filter(Boolean) : (
                        <TableRow>
                          <TableCell colSpan={6} align="center">
                            <Typography variant="body2" color="text.secondary">
                              Диагнозы не найдены
                            </Typography>
                          </TableCell>
                        </TableRow>
                      )}
                    </TableBody>
                  </Table>
                </TableContainer>
              ) : (
                <Alert severity="info">Диагнозы не добавлены</Alert>
              )}
            </TabPanel>

            <TabPanel value={tabValue} index={1}>
              <Box sx={{ display: 'flex', justifyContent: 'space-between', mb: 2 }}>
                <Typography variant="h6">Курсы реабилитации</Typography>
                <Button variant="outlined" size="small" onClick={() => {
                  setEditingCourse(null)
                  setCourseFormOpen(true)
                }}>
                  Создать курс
                </Button>
              </Box>
              {courses.length > 0 ? (
                <Grid container spacing={2}>
                  {courses.map((course: any) => (
                    <Grid item xs={12} md={6} key={course.id || course.Id}>
                      <Card>
                        <CardContent>
                          <Typography variant="h6" gutterBottom>
                            {course.diagnosis || course.Diagnosis || 'Диагноз не указан'}
                          </Typography>
                          <Typography variant="body2" color="text.secondary" gutterBottom>
                            {course.startDate
                              ? `Начало: ${new Date(course.startDate).toLocaleDateString('ru-RU')}`
                              : ''}
                            {course.endDate
                              ? ` - Конец: ${new Date(course.endDate).toLocaleDateString('ru-RU')}`
                              : ''}
                          </Typography>
                          <Chip
                            label={course.status || course.Status || 'Неизвестно'}
                            size="small"
                            color={course.status === 'Completed' || course.Status === 'Completed' ? 'success' : 'default'}
                            sx={{ mt: 1 }}
                          />
                        </CardContent>
                        <CardActions>
                          <Button 
                            size="small" 
                            onClick={() => {
                              const courseId = course.id || course.Id
                              setSelectedCourseForHistory(courseId)
                              setCourseHistoryDialogOpen(true)
                            }}
                          >
                            История
                          </Button>
                          <Button size="small" onClick={() => {
                            setSelectedCourse(course)
                            setCourseMenuAnchor(document.getElementById(`course-menu-${course.id || course.Id}`))
                          }}>
                            Действия
                          </Button>
                        </CardActions>
                      </Card>
                    </Grid>
                  ))}
                </Grid>
              ) : (
                <Alert severity="info">Курсы реабилитации не добавлены</Alert>
              )}
            </TabPanel>

            <TabPanel value={tabValue} index={2}>
              <RehabPlansTab 
                patientId={id!} 
                rehabilitationCourseId={searchParams.get('courseId') || undefined}
              />
            </TabPanel>

            <TabPanel value={tabValue} index={3}>
              <Box sx={{ display: 'flex', justifyContent: 'space-between', mb: 2 }}>
                <Typography variant="h6">Метрики прогресса</Typography>
                <Button variant="outlined" size="small" onClick={() => setMetricFormOpen(true)}>
                  Добавить метрику
                </Button>
              </Box>
              {metrics.length > 0 ? (
                <Box>
                  <ProgressMetricsChart metrics={metrics} />
                </Box>
              ) : (
                <Alert severity="info">Метрики прогресса не добавлены</Alert>
              )}
            </TabPanel>

            <TabPanel value={tabValue} index={4}>
              <MedicationsTab patientId={id!} />
            </TabPanel>

            <TabPanel value={tabValue} index={5}>
              <MedicalHistoryTimeline patientId={id!} />
            </TabPanel>

            <TabPanel value={tabValue} index={6}>
              <DocumentsTab patientId={id!} />
            </TabPanel>

            <TabPanel value={tabValue} index={7}>
              <PatientScheduleView patientId={id!} />
            </TabPanel>

            <TabPanel value={tabValue} index={8}>
              <CallRecordsHistoryTab patientId={id!} />
            </TabPanel>
          </Paper>
        </Grid>
      </Grid>

      <DiagnosisForm
        open={diagnosisFormOpen}
        onClose={() => {
          setDiagnosisFormOpen(false)
          setEditingDiagnosis(null)
        }}
        onSuccess={handleDiagnosisSuccess}
        patientId={id!}
        diagnosisId={editingDiagnosis?.id}
        initialData={editingDiagnosis}
      />

      <ProgressMetricForm
        open={metricFormOpen}
        onClose={() => setMetricFormOpen(false)}
        onSuccess={() => {
          queryClient.invalidateQueries({ queryKey: ['patient-full', id] })
        }}
        patientId={id!}
      />

      <RehabilitationCourseForm
        open={courseFormOpen}
        onClose={() => {
          setCourseFormOpen(false)
          setEditingCourse(null)
        }}
        onSuccess={() => {
          queryClient.invalidateQueries({ queryKey: ['patient-full', id] })
        }}
        patientId={id!}
        initialData={editingCourse}
      />

      <CompleteCourseDialog
        open={completeDialogOpen}
        onClose={() => {
          setCompleteDialogOpen(false)
          setCourseToComplete(null)
        }}
        course={courseToComplete!}
        onSuccess={() => {
          queryClient.invalidateQueries({ queryKey: ['patient-full', id] })
        }}
      />

      <Dialog
        open={courseHistoryDialogOpen}
        onClose={() => setCourseHistoryDialogOpen(false)}
        maxWidth="md"
        fullWidth
      >
        <DialogTitle>Журнал активности курса реабилитации</DialogTitle>
        <DialogContent>
          {selectedCourseForHistory && (
            <RehabHistoryTimeline courseId={selectedCourseForHistory} />
          )}
        </DialogContent>
        <DialogActions>
          <Button onClick={() => setCourseHistoryDialogOpen(false)}>Закрыть</Button>
        </DialogActions>
      </Dialog>

      <AssignBrigadeDialog
        open={assignBrigadeDialogOpen}
        onClose={() => {
          setAssignBrigadeDialogOpen(false)
          setCourseToAssignBrigade(null)
        }}
        course={courseToAssignBrigade!}
        brigades={brigades}
        onSuccess={() => {
          queryClient.invalidateQueries({ queryKey: ['patient-full', id] })
        }}
      />

      <PatientForm
        open={patientFormOpen}
        onClose={() => setPatientFormOpen(false)}
        onSuccess={() => {
          queryClient.invalidateQueries({ queryKey: ['patient-full', id] })
        }}
        patientId={id!}
        initialData={patient}
      />
    </Box>
  )
}

export default PatientDetailPage
