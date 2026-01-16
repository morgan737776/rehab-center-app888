import { useQuery } from '@tanstack/react-query'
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
  Chip,
  Alert,
} from '@mui/material'
import { LoadingSpinner } from '@/components/common/LoadingSpinner'
import { socialMonitoringService, CallRecord, CallRecordStatus } from '@/services/socialMonitoring.service'
import { format } from 'date-fns'
import { ru } from 'date-fns/locale'
import PhoneIcon from '@mui/icons-material/Phone'

const STATUS_COLORS: Record<CallRecordStatus, 'default' | 'primary' | 'success' | 'error' | 'warning'> = {
  [CallRecordStatus.New]: 'default',
  [CallRecordStatus.ScreeningAssigned]: 'primary',
  [CallRecordStatus.ScreeningPassed]: 'success',
  [CallRecordStatus.ScreeningRejected]: 'error',
  [CallRecordStatus.MedicalCommissionAssigned]: 'primary',
  [CallRecordStatus.MedicalCommissionPassed]: 'success',
  [CallRecordStatus.MedicalCommissionRejected]: 'error',
  [CallRecordStatus.Blacklisted]: 'error',
  [CallRecordStatus.Cancelled]: 'warning',
}

const STATUS_LABELS: Record<CallRecordStatus, string> = {
  [CallRecordStatus.New]: 'Новый',
  [CallRecordStatus.ScreeningAssigned]: 'Назначена ОК',
  [CallRecordStatus.ScreeningPassed]: 'ОК пройдена',
  [CallRecordStatus.ScreeningRejected]: 'ОК отклонена',
  [CallRecordStatus.MedicalCommissionAssigned]: 'Назначена ВК',
  [CallRecordStatus.MedicalCommissionPassed]: 'ВК пройдена',
  [CallRecordStatus.MedicalCommissionRejected]: 'ВК отклонена',
  [CallRecordStatus.Blacklisted]: 'В чёрном списке',
  [CallRecordStatus.Cancelled]: 'Отменено',
}

interface CallRecordsHistoryTabProps {
  patientId: string
}

export const CallRecordsHistoryTab = ({ patientId }: CallRecordsHistoryTabProps) => {
  const { data: callRecords = [], isLoading, error } = useQuery({
    queryKey: ['call-records-history', patientId],
    queryFn: () => socialMonitoringService.getCallRecordsByPatientId(patientId),
  })

  if (isLoading) {
    return (
      <Box sx={{ display: 'flex', justifyContent: 'center', py: 4 }}>
        <LoadingSpinner />
      </Box>
    )
  }

  if (error) {
    return (
      <Alert severity="error" sx={{ mt: 2 }}>
        Ошибка при загрузке истории звонков
      </Alert>
    )
  }

  if (callRecords.length === 0) {
    return (
      <Box sx={{ textAlign: 'center', py: 4 }}>
        <PhoneIcon sx={{ fontSize: 64, color: 'text.secondary', mb: 2 }} />
        <Typography variant="h6" color="text.secondary" gutterBottom>
          История звонков пуста
        </Typography>
        <Typography variant="body2" color="text.secondary">
          Для данного пациента нет записей звонков
        </Typography>
      </Box>
    )
  }

  return (
    <Box>
      <Typography variant="h6" gutterBottom sx={{ mb: 3, display: 'flex', alignItems: 'center', gap: 1 }}>
        <PhoneIcon />
        История звонков ({callRecords.length})
      </Typography>

      <TableContainer component={Paper}>
        <Table>
          <TableHead>
            <TableRow>
              <TableCell sx={{ fontWeight: 'bold' }}>№ звонка</TableCell>
              <TableCell sx={{ fontWeight: 'bold' }}>Дата и время</TableCell>
              <TableCell sx={{ fontWeight: 'bold' }}>Оператор</TableCell>
              <TableCell sx={{ fontWeight: 'bold' }}>Статус</TableCell>
              <TableCell sx={{ fontWeight: 'bold' }}>Телефон</TableCell>
              <TableCell sx={{ fontWeight: 'bold' }}>Адрес</TableCell>
              <TableCell sx={{ fontWeight: 'bold' }}>Примечания</TableCell>
            </TableRow>
          </TableHead>
          <TableBody>
            {callRecords.map((record: CallRecord) => (
              <TableRow key={record.id} hover>
                <TableCell>
                  <Typography variant="body2" fontWeight="medium">
                    {record.callNumber}
                  </Typography>
                </TableCell>
                <TableCell>
                  {format(new Date(record.callDateTime), 'dd.MM.yyyy HH:mm', { locale: ru })}
                </TableCell>
                <TableCell>
                  {record.operator
                    ? `${record.operator.firstName} ${record.operator.lastName}`
                    : '-'}
                </TableCell>
                <TableCell>
                  <Chip
                    label={STATUS_LABELS[record.status]}
                    color={STATUS_COLORS[record.status]}
                    size="small"
                  />
                </TableCell>
                <TableCell>{record.phone || '-'}</TableCell>
                <TableCell>{record.address || '-'}</TableCell>
                <TableCell>
                  <Typography
                    variant="body2"
                    sx={{
                      maxWidth: 300,
                      overflow: 'hidden',
                      textOverflow: 'ellipsis',
                      whiteSpace: 'nowrap',
                    }}
                    title={record.notes || ''}
                  >
                    {record.notes || '-'}
                  </Typography>
                </TableCell>
              </TableRow>
            ))}
          </TableBody>
        </Table>
      </TableContainer>
    </Box>
  )
}

