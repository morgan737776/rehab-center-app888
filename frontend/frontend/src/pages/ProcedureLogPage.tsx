import { useState } from 'react'
import {
  Box,
  Typography,
  Table,
  TableBody,
  TableCell,
  TableContainer,
  TableHead,
  TableRow,
  Paper,
  Alert,
  Button,
  IconButton,
  Chip,
  TextField,
  Grid,
  Card,
  CardContent,
  MenuItem,
} from '@mui/material'
import { useQuery, useQueryClient } from '@tanstack/react-query'
import { procedureLogsService, ProcedureLogDto } from '@/services/procedureLogs.service'
import { appointmentsService, AppointmentDto } from '@/services/appointments.service'
import { LoadingSpinner } from '@/components/common/LoadingSpinner'
import { ProcedureLogForm } from '@/components/forms/ProcedureLogForm'
import CheckCircleIcon from '@mui/icons-material/CheckCircle'
import VisibilityIcon from '@mui/icons-material/Visibility'
import MedicalServicesIcon from '@mui/icons-material/MedicalServices'

const ProcedureLogPage = () => {
  const queryClient = useQueryClient()
  const [formOpen, setFormOpen] = useState(false)
  const [selectedAppointment, setSelectedAppointment] = useState<AppointmentDto | null>(null)
  const [viewingLog, setViewingLog] = useState<ProcedureLogDto | null>(null)
  const [dateFilter, setDateFilter] = useState<string>(
    new Date().toISOString().split('T')[0]
  )

  // Получаем назначения без логов (которые можно залогировать)
  const { data: appointments = [], isLoading: isLoadingAppointments } = useQuery({
    queryKey: ['appointments-for-log', dateFilter],
    queryFn: async () => {
      const startDate = new Date(dateFilter)
      startDate.setHours(0, 0, 0, 0)
      const endDate = new Date(dateFilter)
      endDate.setHours(23, 59, 59, 999)
      const allAppointments = await appointmentsService.getAll(startDate, endDate)
      return allAppointments.filter(
        (a) => a.status === 'Scheduled' || a.status === 'InProgress'
      )
    },
  })

  // Получаем уже созданные логи
  const { data: logs = [], isLoading: isLoadingLogs } = useQuery({
    queryKey: ['procedure-logs', dateFilter],
    queryFn: () => {
      const startDate = new Date(dateFilter)
      startDate.setHours(0, 0, 0, 0)
      const endDate = new Date(dateFilter)
      endDate.setHours(23, 59, 59, 999)
      return procedureLogsService.getAll(startDate, endDate)
    },
  })

  const handleLogProcedure = (appointment: AppointmentDto) => {
    setSelectedAppointment(appointment)
    setFormOpen(true)
  }

  const handleFormSuccess = () => {
    queryClient.invalidateQueries({ queryKey: ['procedure-logs'] })
    queryClient.invalidateQueries({ queryKey: ['appointments'] })
    queryClient.invalidateQueries({ queryKey: ['appointments-for-log'] })
  }

  const isLoading = isLoadingAppointments || isLoadingLogs

  if (isLoading) {
    return <LoadingSpinner />
  }

  // Статистика за день
  const todayLogs = logs.filter((log) => {
    const logDate = new Date(log.completedDateTime).toISOString().split('T')[0]
    return logDate === dateFilter
  })
  const totalCompleted = todayLogs.length
  const avgDuration =
    todayLogs.length > 0
      ? Math.round(todayLogs.reduce((sum, log) => sum + log.actualDurationMinutes, 0) / todayLogs.length)
      : 0

  return (
    <Box>
      <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', mb: 3 }}>
        <Typography variant="h4">
          Журнал процедур
        </Typography>
        <TextField
          type="date"
          label="Дата"
          value={dateFilter}
          onChange={(e) => setDateFilter(e.target.value)}
          InputLabelProps={{ shrink: true }}
        />
      </Box>

      {/* Статистика */}
      <Grid container spacing={3} sx={{ mb: 3 }}>
        <Grid item xs={12} sm={4}>
          <Card>
            <CardContent>
              <Typography variant="h6" color="text.secondary">
                Выполнено за день
              </Typography>
              <Typography variant="h4">{totalCompleted}</Typography>
            </CardContent>
          </Card>
        </Grid>
        <Grid item xs={12} sm={4}>
          <Card>
            <CardContent>
              <Typography variant="h6" color="text.secondary">
                Средняя длительность
              </Typography>
              <Typography variant="h4">{avgDuration} мин</Typography>
            </CardContent>
          </Card>
        </Grid>
        <Grid item xs={12} sm={4}>
          <Card>
            <CardContent>
              <Typography variant="h6" color="text.secondary">
                Ожидают выполнения
              </Typography>
              <Typography variant="h4" color="warning.main">
                {appointments.length}
              </Typography>
            </CardContent>
          </Card>
        </Grid>
      </Grid>

      {/* Назначения, ожидающие выполнения */}
      {appointments.length > 0 && (
        <Box sx={{ mb: 4 }}>
          <Typography variant="h6" gutterBottom>
            Назначения, ожидающие выполнения
          </Typography>
          <TableContainer component={Paper}>
            <Table>
              <TableHead>
                <TableRow>
                  <TableCell>Время</TableCell>
                  <TableCell>Пациент</TableCell>
                  <TableCell>Услуга</TableCell>
                  <TableCell>Специалист</TableCell>
                  <TableCell>Действия</TableCell>
                </TableRow>
              </TableHead>
              <TableBody>
                {appointments.map((appointment) => (
                  <TableRow key={appointment.id} hover>
                    <TableCell>
                      {new Date(appointment.scheduledDateTime).toLocaleTimeString('ru-RU', {
                        hour: '2-digit',
                        minute: '2-digit',
                      })}
                    </TableCell>
                    <TableCell>{appointment.patientName}</TableCell>
                    <TableCell>{appointment.serviceName}</TableCell>
                    <TableCell>{appointment.staffName}</TableCell>
                    <TableCell>
                      <Button
                        variant="outlined"
                        size="small"
                        startIcon={<CheckCircleIcon />}
                        onClick={() => handleLogProcedure(appointment)}
                      >
                        Отметить выполнение
                      </Button>
                    </TableCell>
                  </TableRow>
                ))}
              </TableBody>
            </Table>
          </TableContainer>
        </Box>
      )}

      {/* Выполненные процедуры */}
      <Box>
        <Typography variant="h6" gutterBottom>
          Выполненные процедуры
        </Typography>
        {logs.length > 0 ? (
          <TableContainer component={Paper}>
            <Table>
              <TableHead>
                <TableRow>
                  <TableCell>Время</TableCell>
                  <TableCell>Пациент</TableCell>
                  <TableCell>Услуга</TableCell>
                  <TableCell>Длительность</TableCell>
                  <TableCell>Выполнил</TableCell>
                  <TableCell>Статус</TableCell>
                  <TableCell>Действия</TableCell>
                </TableRow>
              </TableHead>
              <TableBody>
                {logs.map((log) => (
                  <TableRow key={log.id} hover>
                    <TableCell>
                      {new Date(log.completedDateTime).toLocaleString('ru-RU', {
                        dateStyle: 'short',
                        timeStyle: 'short',
                      })}
                    </TableCell>
                    <TableCell>{log.patientName}</TableCell>
                    <TableCell>{log.serviceName}</TableCell>
                    <TableCell>
                      {log.actualDurationMinutes} мин
                      {log.actualDurationMinutes !== log.scheduledDurationMinutes && (
                        <Chip
                          label={
                            log.actualDurationMinutes > log.scheduledDurationMinutes
                              ? `+${log.actualDurationMinutes - log.scheduledDurationMinutes}`
                              : `${log.actualDurationMinutes - log.scheduledDurationMinutes}`
                          }
                          size="small"
                          color={
                            log.actualDurationMinutes > log.scheduledDurationMinutes
                              ? 'warning'
                              : 'success'
                          }
                          sx={{ ml: 1 }}
                        />
                      )}
                    </TableCell>
                    <TableCell>{log.completedByStaffName}</TableCell>
                    <TableCell>
                      <Chip label="Выполнено" color="success" size="small" />
                    </TableCell>
                    <TableCell>
                      <IconButton
                        size="small"
                        onClick={() => setViewingLog(log)}
                        title="Просмотр деталей"
                      >
                        <VisibilityIcon fontSize="small" />
                      </IconButton>
                    </TableCell>
                  </TableRow>
                ))}
              </TableBody>
            </Table>
          </TableContainer>
        ) : (
          <Alert severity="info">
            {appointments.length === 0
              ? 'На выбранную дату нет назначений'
              : 'Процедуры еще не выполнены'}
          </Alert>
        )}
      </Box>

      {/* Форма создания лога */}
      {selectedAppointment && (
        <ProcedureLogForm
          open={formOpen}
          onClose={() => {
            setFormOpen(false)
            setSelectedAppointment(null)
          }}
          onSuccess={handleFormSuccess}
          appointment={selectedAppointment}
        />
      )}

      {/* Диалог просмотра лога */}
      {viewingLog && (
        <ProcedureLogForm
          open={!!viewingLog}
          onClose={() => setViewingLog(null)}
          onSuccess={handleFormSuccess}
          log={viewingLog}
          readOnly
        />
      )}
    </Box>
  )
}

export default ProcedureLogPage
