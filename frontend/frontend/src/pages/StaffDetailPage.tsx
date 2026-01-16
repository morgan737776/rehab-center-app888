import { useParams, useNavigate } from 'react-router-dom'
import { useState } from 'react'
import {
  Box,
  Typography,
  Paper,
  Tabs,
  Tab,
  Grid,
  Card,
  CardContent,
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
} from '@mui/material'
import { useQuery, useQueryClient } from '@tanstack/react-query'
import { staffService } from '@/services/staff.service'
import { LoadingSpinner } from '@/components/common/LoadingSpinner'
import { AbsenceForm } from '@/components/forms/AbsenceForm'
import { StaffForm } from '@/components/forms/StaffForm'
import { WorkScheduleForm } from '@/components/forms/WorkScheduleForm'
import { StaffScheduleView } from '@/components/schedule/StaffScheduleView'
import { AppointmentForm } from '@/components/forms/AppointmentForm'
import ArrowBackIcon from '@mui/icons-material/ArrowBack'
import EditIcon from '@mui/icons-material/Edit'
import CalendarTodayIcon from '@mui/icons-material/CalendarToday'
import WorkIcon from '@mui/icons-material/Work'
import EventBusyIcon from '@mui/icons-material/EventBusy'
import MeetingRoomIcon from '@mui/icons-material/MeetingRoom'
import BuildIcon from '@mui/icons-material/Build'
import MedicalServicesIcon from '@mui/icons-material/MedicalServices'
import { roomsService } from '@/services/rooms.service'
import { equipmentService } from '@/services/equipment.service'
import { StaffServicesTab } from '@/components/staff/StaffServicesTab'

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

const StaffDetailPage = () => {
  const { id } = useParams<{ id: string }>()
  const navigate = useNavigate()
  const [tabValue, setTabValue] = useState(0)
  const [absenceFormOpen, setAbsenceFormOpen] = useState(false)
  const [staffFormOpen, setStaffFormOpen] = useState(false)
  const [workScheduleFormOpen, setWorkScheduleFormOpen] = useState(false)
  const [appointmentFormOpen, setAppointmentFormOpen] = useState(false)
  const [selectedAppointmentDate, setSelectedAppointmentDate] = useState<Date | null>(null)
  const [selectedAppointmentTime, setSelectedAppointmentTime] = useState<string | null>(null)
  const queryClient = useQueryClient()

  const { data: staff, isLoading, error } = useQuery({
    queryKey: ['staff', id, 'details'],
    queryFn: () => staffService.getById(id!),
    enabled: !!id,
  })

  const handleAbsenceSuccess = () => {
    queryClient.invalidateQueries({ queryKey: ['staff', id] })
  }

  const handleStaffFormSuccess = () => {
    queryClient.invalidateQueries({ queryKey: ['staff', id] })
    queryClient.invalidateQueries({ queryKey: ['staff', id, 'details'] })
  }

  if (isLoading) {
    return <LoadingSpinner />
  }

  if (error || !staff) {
    return (
      <Alert severity="error">
        {error instanceof Error ? error.message : 'Сотрудник не найден'}
      </Alert>
    )
  }

  return (
    <Box>
      <Box sx={{ display: 'flex', alignItems: 'center', gap: 2, mb: 3 }}>
        <Button startIcon={<ArrowBackIcon />} onClick={() => navigate('/staff')}>
          Назад
        </Button>
        <Typography variant="h4" sx={{ flexGrow: 1 }}>
          {staff.fullName}
        </Typography>
        <Button
          variant="contained"
          startIcon={<EditIcon />}
          onClick={() => setStaffFormOpen(true)}
        >
          Редактировать
        </Button>
      </Box>

      <Grid container spacing={3}>
        <Grid item xs={12} md={4}>
          <Card>
            <CardContent>
              <Typography variant="h6" gutterBottom>
                Персональные данные
              </Typography>
              <Divider sx={{ mb: 2 }} />
              <Grid container spacing={2}>
                <Grid item xs={12}>
                  <Typography variant="body2" color="text.secondary">
                    Должность
                  </Typography>
                  <Typography variant="body1">{staff.position}</Typography>
                </Grid>
                {staff.specialization && (
                  <Grid item xs={12}>
                    <Typography variant="body2" color="text.secondary">
                      Специализация
                    </Typography>
                    <Typography variant="body1">{staff.specialization}</Typography>
                  </Grid>
                )}
                {staff.address && (
                  <Grid item xs={12}>
                    <Typography variant="body2" color="text.secondary">
                      Адрес
                    </Typography>
                    <Typography variant="body1">{staff.address}</Typography>
                  </Grid>
                )}
                {staff.qualifications && (
                  <Grid item xs={12}>
                    <Typography variant="body2" color="text.secondary">
                      Квалификации
                    </Typography>
                    <Typography variant="body1">{staff.qualifications}</Typography>
                  </Grid>
                )}
                <Grid item xs={12}>
                  <Typography variant="body2" color="text.secondary">
                    Дата рождения
                  </Typography>
                  <Typography variant="body1">
                    {staff.dateOfBirth ? new Date(staff.dateOfBirth).toLocaleDateString('ru-RU') : '-'}
                    {staff.age && ` (${staff.age} лет)`}
                  </Typography>
                </Grid>
                <Grid item xs={12}>
                  <Typography variant="body2" color="text.secondary">
                    Телефон
                  </Typography>
                  <Typography variant="body1">{staff.phone}</Typography>
                </Grid>
                {staff.email && (
                  <Grid item xs={12}>
                    <Typography variant="body2" color="text.secondary">
                      Email
                    </Typography>
                    <Typography variant="body1">{staff.email}</Typography>
                  </Grid>
                )}
                {staff.userEmail && (
                  <Grid item xs={12}>
                    <Typography variant="body2" color="text.secondary">
                      Учетная запись
                    </Typography>
                    <Typography variant="body1">{staff.userEmail}</Typography>
                  </Grid>
                )}
                <Grid item xs={12}>
                  <Typography variant="body2" color="text.secondary">
                    Дата приема
                  </Typography>
                  <Typography variant="body1">
                    {new Date(staff.hireDate).toLocaleDateString('ru-RU')}
                  </Typography>
                </Grid>
                {staff.medicalLicense && (
                  <Grid item xs={12}>
                    <Typography variant="body2" color="text.secondary">
                      Медицинская лицензия
                    </Typography>
                    <Typography variant="body1">{staff.medicalLicense}</Typography>
                    {staff.licenseExpiryDate && (
                      <Typography variant="caption" color={new Date(staff.licenseExpiryDate) < new Date() ? 'error' : 'text.secondary'}>
                        Действует до: {new Date(staff.licenseExpiryDate).toLocaleDateString('ru-RU')}
                      </Typography>
                    )}
                  </Grid>
                )}
              </Grid>
            </CardContent>
          </Card>

          <Card sx={{ mt: 2 }}>
            <CardContent>
              <Typography variant="h6" gutterBottom>
                Статистика
              </Typography>
              <Divider sx={{ mb: 2 }} />
              <Grid container spacing={2}>
                <Grid item xs={6}>
                  <Typography variant="body2" color="text.secondary">
                    Всего назначений
                  </Typography>
                  <Typography variant="h5">{staff.totalAppointments}</Typography>
                </Grid>
                <Grid item xs={6}>
                  <Typography variant="body2" color="text.secondary">
                    Выполнено процедур
                  </Typography>
                  <Typography variant="h5">{staff.completedProcedures}</Typography>
                </Grid>
              </Grid>
            </CardContent>
          </Card>
        </Grid>

        <Grid item xs={12} md={8}>
          <Paper>
            <Tabs value={tabValue} onChange={(_, v) => setTabValue(v)}>
              <Tab icon={<WorkIcon />} iconPosition="start" label="График работы" />
              <Tab icon={<EventBusyIcon />} iconPosition="start" label="Отпуска и больничные" />
              <Tab icon={<CalendarTodayIcon />} iconPosition="start" label="Расписание" />
              <Tab icon={<MedicalServicesIcon />} iconPosition="start" label="Услуги" />
              <Tab icon={<MeetingRoomIcon />} iconPosition="start" label="Кабинеты" />
              <Tab icon={<BuildIcon />} iconPosition="start" label="Оборудование" />
            </Tabs>

            <TabPanel value={tabValue} index={0}>
              <Box sx={{ display: 'flex', justifyContent: 'space-between', mb: 2 }}>
                <Typography variant="h6">График работы</Typography>
                <Button
                  variant="outlined"
                  size="small"
                  onClick={() => setWorkScheduleFormOpen(true)}
                >
                  {staff.workScheduleJson ? 'Изменить график' : 'Настроить график'}
                </Button>
              </Box>
              {staff.workScheduleJson ? (
                <Alert severity="success">
                  График работы настроен. Время вне графика работы будет недоступно для назначений.
                </Alert>
              ) : (
                <Alert severity="warning">
                  График работы не настроен. Без графика работы сотрудник будет доступен в любое время.
                  Нажмите "Настроить график" для создания расписания.
                </Alert>
              )}
            </TabPanel>

            <TabPanel value={tabValue} index={1}>
              <Box sx={{ display: 'flex', justifyContent: 'space-between', mb: 2 }}>
                <Typography variant="h6">Отпуска и больничные</Typography>
                <Button variant="outlined" size="small" onClick={() => setAbsenceFormOpen(true)}>
                  Добавить отсутствие
                </Button>
              </Box>
              {staff.absences && staff.absences.length > 0 ? (
                <TableContainer>
                  <Table>
                    <TableHead>
                      <TableRow>
                        <TableCell>Тип</TableCell>
                        <TableCell>Начало</TableCell>
                        <TableCell>Окончание</TableCell>
                        <TableCell>Причина</TableCell>
                        <TableCell>Статус</TableCell>
                      </TableRow>
                    </TableHead>
                    <TableBody>
                      {staff.absences.map((absence) => (
                        <TableRow key={absence.id}>
                          <TableCell>{absence.absenceType}</TableCell>
                          <TableCell>
                            {new Date(absence.startDate).toLocaleDateString('ru-RU')}
                          </TableCell>
                          <TableCell>
                            {new Date(absence.endDate).toLocaleDateString('ru-RU')}
                          </TableCell>
                          <TableCell>{absence.reason || '-'}</TableCell>
                          <TableCell>
                            <Chip
                              label={
                                absence.absenceType === 'Vacation'
                                  ? 'Отпуск'
                                  : absence.absenceType === 'SickLeave'
                                  ? 'Больничный'
                                  : 'Другое'
                              }
                              size="small"
                              sx={{ mr: 1 }}
                            />
                            <Chip
                              label={absence.isApproved ? 'Одобрено' : 'Ожидает'}
                              color={absence.isApproved ? 'success' : 'warning'}
                              size="small"
                            />
                          </TableCell>
                        </TableRow>
                      ))}
                    </TableBody>
                  </Table>
                </TableContainer>
              ) : (
                <Alert severity="info">Отсутствия не добавлены</Alert>
              )}
            </TabPanel>

            <TabPanel value={tabValue} index={2}>
              {id && staff && (
                <StaffScheduleView
                  staffId={id}
                  staffName={staff.fullName}
                  onCreateAppointment={(date, time) => {
                    setSelectedAppointmentDate(date)
                    setSelectedAppointmentTime(time)
                    setAppointmentFormOpen(true)
                  }}
                  onTimeSlotClick={(date, time) => {
                    setSelectedAppointmentDate(date)
                    setSelectedAppointmentTime(time)
                    setAppointmentFormOpen(true)
                  }}
                />
              )}
            </TabPanel>

            <TabPanel value={tabValue} index={3}>
              <StaffServicesTab staffId={id!} />
            </TabPanel>

            <TabPanel value={tabValue} index={4}>
              <StaffRoomsTab staffId={id!} />
            </TabPanel>

            <TabPanel value={tabValue} index={5}>
              <StaffEquipmentTab staffId={id!} />
            </TabPanel>
          </Paper>
        </Grid>
      </Grid>

      {id && (
        <>
          <AbsenceForm
            open={absenceFormOpen}
            onClose={() => setAbsenceFormOpen(false)}
            onSuccess={handleAbsenceSuccess}
            staffId={id}
          />
          <StaffForm
            open={staffFormOpen}
            onClose={() => setStaffFormOpen(false)}
            onSuccess={handleStaffFormSuccess}
            staffId={id}
          />
          <WorkScheduleForm
            open={workScheduleFormOpen}
            onClose={() => setWorkScheduleFormOpen(false)}
            onSuccess={handleStaffFormSuccess}
            staffId={id}
            currentSchedule={staff?.workScheduleJson}
          />
          {/* Форма создания назначения */}
          {selectedAppointmentDate && selectedAppointmentTime && (
            <AppointmentForm
              open={appointmentFormOpen}
              onClose={() => {
                setAppointmentFormOpen(false)
                setSelectedAppointmentDate(null)
                setSelectedAppointmentTime(null)
              }}
              onSuccess={() => {
                queryClient.invalidateQueries({ queryKey: ['staff-appointments'] })
                setAppointmentFormOpen(false)
                setSelectedAppointmentDate(null)
                setSelectedAppointmentTime(null)
              }}
              staffId={id}
              initialDate={selectedAppointmentDate}
              initialHour={parseInt(selectedAppointmentTime.split(':')[0])}
              initialMinute={parseInt(selectedAppointmentTime.split(':')[1])}
              quickCreate={true}
            />
          )}
        </>
      )}
    </Box>
  )
}

// Компонент для отображения кабинетов сотрудника
const StaffRoomsTab = ({ staffId }: { staffId: string }) => {
  const { data: rooms = [], isLoading } = useQuery({
    queryKey: ['rooms', staffId],
    queryFn: () => roomsService.getAll({ staffId }),
  })

  if (isLoading) {
    return <LoadingSpinner />
  }

  return (
    <Box>
      <Box sx={{ display: 'flex', justifyContent: 'space-between', mb: 2 }}>
        <Typography variant="h6">Кабинеты сотрудника</Typography>
        <Button variant="outlined" size="small" onClick={() => window.open('/rooms', '_blank')}>
          Управление кабинетами
        </Button>
      </Box>
      {rooms.length > 0 ? (
        <Grid container spacing={2}>
          {rooms.map((room) => (
            <Grid item xs={12} sm={6} md={4} key={room.id}>
              <Card>
                <CardContent>
                  <Box sx={{ display: 'flex', alignItems: 'center', gap: 1, mb: 1 }}>
                    <MeetingRoomIcon color="primary" />
                    <Typography variant="h6">{room.name}</Typography>
                    {room.number && (
                      <Chip label={room.number} size="small" />
                    )}
                  </Box>
                  {room.building && room.floor && (
                    <Typography variant="body2" color="text.secondary" sx={{ mb: 1 }}>
                      {room.building}, {room.floor} этаж
                    </Typography>
                  )}
                  <Typography variant="body2" sx={{ mb: 1 }}>
                    Вместимость: {room.capacity} чел.
                  </Typography>
                  <Chip
                    label={room.primaryStaffId === staffId ? 'Основной кабинет' : 'Дополнительный'}
                    size="small"
                    color={room.primaryStaffId === staffId ? 'primary' : 'default'}
                  />
                  {room.equipment.length > 0 && (
                    <Typography variant="caption" display="block" sx={{ mt: 1 }}>
                      Оборудование: {room.equipment.length} единиц
                    </Typography>
                  )}
                </CardContent>
              </Card>
            </Grid>
          ))}
        </Grid>
      ) : (
        <Alert severity="info">Сотруднику не назначены кабинеты</Alert>
      )}
    </Box>
  )
}

// Компонент для отображения оборудования сотрудника
const StaffEquipmentTab = ({ staffId }: { staffId: string }) => {
  const { data: equipment = [], isLoading } = useQuery({
    queryKey: ['equipment', staffId],
    queryFn: () => equipmentService.getAll({ staffId }),
  })

  if (isLoading) {
    return <LoadingSpinner />
  }

  return (
    <Box>
      <Box sx={{ display: 'flex', justifyContent: 'space-between', mb: 2 }}>
        <Typography variant="h6">Оборудование сотрудника</Typography>
        <Button variant="outlined" size="small" onClick={() => window.open('/equipment', '_blank')}>
          Управление оборудованием
        </Button>
      </Box>
      {equipment.length > 0 ? (
        <TableContainer>
          <Table>
            <TableHead>
              <TableRow>
                <TableCell>Название</TableCell>
                <TableCell>Модель</TableCell>
                <TableCell>Серийный номер</TableCell>
                <TableCell>Расположение</TableCell>
                <TableCell>Статус</TableCell>
                <TableCell>Роль</TableCell>
              </TableRow>
            </TableHead>
            <TableBody>
              {equipment.map((eq) => (
                <TableRow key={eq.id}>
                  <TableCell>
                    <Box sx={{ display: 'flex', alignItems: 'center', gap: 1 }}>
                      <BuildIcon color="action" />
                      <Typography variant="body2">{eq.name}</Typography>
                    </Box>
                  </TableCell>
                  <TableCell>{eq.model || '-'}</TableCell>
                  <TableCell>{eq.serialNumber || '-'}</TableCell>
                  <TableCell>
                    {eq.roomName ? (
                      <Box sx={{ display: 'flex', alignItems: 'center', gap: 0.5 }}>
                        <MeetingRoomIcon fontSize="small" color="action" />
                        <Typography variant="body2">{eq.roomName}</Typography>
                      </Box>
                    ) : (
                      eq.location || '-'
                    )}
                  </TableCell>
                  <TableCell>
                    <Chip
                      label={
                        eq.status === 1
                          ? 'Доступно'
                          : eq.status === 2
                          ? 'В использовании'
                          : eq.status === 3
                          ? 'На обслуживании'
                          : 'Недоступно'
                      }
                      size="small"
                      color={
                        eq.status === 1
                          ? 'success'
                          : eq.status === 2
                          ? 'warning'
                          : eq.status === 3
                          ? 'info'
                          : 'error'
                      }
                    />
                  </TableCell>
                  <TableCell>
                    {eq.staff.find((s) => s.staffId === staffId)?.isResponsible ? (
                      <Chip label="Ответственный" size="small" color="primary" />
                    ) : (
                      <Chip label="Назначен" size="small" />
                    )}
                  </TableCell>
                </TableRow>
              ))}
            </TableBody>
          </Table>
        </TableContainer>
      ) : (
        <Alert severity="info">Сотруднику не назначено оборудование</Alert>
      )}
    </Box>
  )
}

export default StaffDetailPage


