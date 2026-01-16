import React, { useState } from 'react';
import {
  Box,
  Typography,
  Button,
  Card,
  CardContent,
  Grid,
  Chip,
  IconButton,
  Table,
  TableBody,
  TableCell,
  TableContainer,
  TableHead,
  TableRow,
  Paper,
  Alert,
  Dialog,
  DialogTitle,
  DialogContent,
  DialogActions,
  MenuItem,
  FormControl,
  InputLabel,
  Select,
} from '@mui/material';
import AddIcon from '@mui/icons-material/Add';
import EditIcon from '@mui/icons-material/Edit';
import CheckCircleIcon from '@mui/icons-material/CheckCircle';
import CancelIcon from '@mui/icons-material/Cancel';
import SendIcon from '@mui/icons-material/Send';
import { useQuery, useQueryClient } from '@tanstack/react-query';
import { socialRequestsService } from '@/services/socialRequests.service';
import { SocialRequestDto, SocialRequestType, RequestPriority, RequestStatus } from '@/types/rehab';
import { LoadingSpinner } from '@/components/common/LoadingSpinner';

interface SocialRequestsTabProps {
  patientId: string;
}

export const SocialRequestsTab: React.FC<SocialRequestsTabProps> = ({ patientId }) => {
  const queryClient = useQueryClient();
  const [statusFilter, setStatusFilter] = useState<RequestStatus | 'all'>('all');

  const { data: requests, isLoading, error } = useQuery({
    queryKey: ['socialRequests', patientId, statusFilter],
    queryFn: () => socialRequestsService.getByPatientId(patientId),
  });

  const filteredRequests = requests?.filter(
    (r) => statusFilter === 'all' || r.status === statusFilter
  ) || [];

  const handleSubmit = async (requestId: string) => {
    await socialRequestsService.submit(requestId);
    queryClient.invalidateQueries({ queryKey: ['socialRequests', patientId] });
  };

  const handleApprove = async (requestId: string) => {
    await socialRequestsService.approve(requestId);
    queryClient.invalidateQueries({ queryKey: ['socialRequests', patientId] });
  };

  const handleReject = async (requestId: string) => {
    await socialRequestsService.reject(requestId);
    queryClient.invalidateQueries({ queryKey: ['socialRequests', patientId] });
  };

  const getRequestTypeLabel = (type: SocialRequestType): string => {
    const labels: Record<SocialRequestType, string> = {
      [SocialRequestType.Wheelchair]: 'Кресло-коляска',
      [SocialRequestType.Crutches]: 'Костыли',
      [SocialRequestType.HomeCare]: 'Уход на дому',
      [SocialRequestType.Prosthesis]: 'Протез',
      [SocialRequestType.HearingAid]: 'Слуховой аппарат',
      [SocialRequestType.VisionAid]: 'Средство для зрения',
      [SocialRequestType.HousingAdaptation]: 'Адаптация жилья',
      [SocialRequestType.Transportation]: 'Транспортные услуги',
      [SocialRequestType.Other]: 'Другое',
    };
    return labels[type] || 'Неизвестно';
  };

  const getPriorityColor = (priority: RequestPriority): 'error' | 'warning' | 'info' | 'default' => {
    switch (priority) {
      case RequestPriority.Urgent:
        return 'error';
      case RequestPriority.High:
        return 'warning';
      case RequestPriority.Medium:
        return 'info';
      default:
        return 'default';
    }
  };

  const getStatusColor = (status: RequestStatus): 'success' | 'warning' | 'error' | 'default' | 'info' => {
    switch (status) {
      case RequestStatus.Approved:
        return 'success';
      case RequestStatus.Submitted:
        return 'info';
      case RequestStatus.Rejected:
        return 'error';
      case RequestStatus.Completed:
        return 'success';
      default:
        return 'default';
    }
  };

  const getStatusLabel = (status: RequestStatus): string => {
    const labels: Record<RequestStatus, string> = {
      [RequestStatus.Draft]: 'Черновик',
      [RequestStatus.Submitted]: 'Отправлена',
      [RequestStatus.Approved]: 'Одобрена',
      [RequestStatus.Rejected]: 'Отклонена',
      [RequestStatus.Completed]: 'Выполнена',
    };
    return labels[status] || 'Неизвестно';
  };

  if (isLoading) return <LoadingSpinner />;
  if (error) return <Alert severity="error">Ошибка загрузки социальных заявок</Alert>;

  return (
    <Box>
      <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', mb: 3 }}>
        <Typography variant="h6">Социальные заявки</Typography>
        <Box sx={{ display: 'flex', gap: 2 }}>
          <FormControl size="small" sx={{ minWidth: 200 }}>
            <InputLabel>Фильтр по статусу</InputLabel>
            <Select
              value={statusFilter}
              onChange={(e) => setStatusFilter(e.target.value as RequestStatus | 'all')}
              label="Фильтр по статусу"
            >
              <MenuItem value="all">Все</MenuItem>
              <MenuItem value={RequestStatus.Draft}>Черновик</MenuItem>
              <MenuItem value={RequestStatus.Submitted}>Отправлена</MenuItem>
              <MenuItem value={RequestStatus.Approved}>Одобрена</MenuItem>
              <MenuItem value={RequestStatus.Rejected}>Отклонена</MenuItem>
              <MenuItem value={RequestStatus.Completed}>Выполнена</MenuItem>
            </Select>
          </FormControl>
          <Button variant="contained" startIcon={<AddIcon />}>
            Создать заявку
          </Button>
        </Box>
      </Box>

      {filteredRequests.length === 0 ? (
        <Alert severity="info">
          {statusFilter === 'all' ? 'Социальные заявки не созданы' : 'Заявки с выбранным статусом не найдены'}
        </Alert>
      ) : (
        <TableContainer component={Paper}>
          <Table>
            <TableHead>
              <TableRow>
                <TableCell>Тип заявки</TableCell>
                <TableCell>Приоритет</TableCell>
                <TableCell>Статус</TableCell>
                <TableCell>Описание</TableCell>
                <TableCell>Дата создания</TableCell>
                <TableCell>Действия</TableCell>
              </TableRow>
            </TableHead>
            <TableBody>
              {filteredRequests.map((request) => (
                <TableRow key={request.id}>
                  <TableCell>
                    <Typography variant="body2" fontWeight="bold">
                      {getRequestTypeLabel(request.requestType)}
                    </Typography>
                  </TableCell>
                  <TableCell>
                    <Chip
                      label={request.priority === RequestPriority.Urgent ? 'Срочно' : 
                             request.priority === RequestPriority.High ? 'Высокий' :
                             request.priority === RequestPriority.Medium ? 'Средний' : 'Низкий'}
                      size="small"
                      color={getPriorityColor(request.priority)}
                    />
                  </TableCell>
                  <TableCell>
                    <Chip
                      label={getStatusLabel(request.status)}
                      size="small"
                      color={getStatusColor(request.status)}
                    />
                  </TableCell>
                  <TableCell>
                    <Typography variant="body2" sx={{ maxWidth: 300 }}>
                      {request.description || '-'}
                    </Typography>
                  </TableCell>
                  <TableCell>
                    {new Date(request.createdAt).toLocaleDateString('ru-RU')}
                  </TableCell>
                  <TableCell>
                    <Box sx={{ display: 'flex', gap: 1 }}>
                      {request.status === RequestStatus.Draft && (
                        <IconButton
                          size="small"
                          onClick={() => handleSubmit(request.id)}
                          color="primary"
                          title="Отправить заявку"
                        >
                          <SendIcon fontSize="small" />
                        </IconButton>
                      )}
                      {request.status === RequestStatus.Submitted && (
                        <>
                          <IconButton
                            size="small"
                            onClick={() => handleApprove(request.id)}
                            color="success"
                            title="Одобрить"
                          >
                            <CheckCircleIcon fontSize="small" />
                          </IconButton>
                          <IconButton
                            size="small"
                            onClick={() => handleReject(request.id)}
                            color="error"
                            title="Отклонить"
                          >
                            <CancelIcon fontSize="small" />
                          </IconButton>
                        </>
                      )}
                    </Box>
                  </TableCell>
                </TableRow>
              ))}
            </TableBody>
          </Table>
        </TableContainer>
      )}
    </Box>
  );
};



