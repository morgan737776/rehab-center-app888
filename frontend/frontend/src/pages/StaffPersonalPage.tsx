import React, { useState, useEffect } from 'react';
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import {
  Box,
  Container,
  Typography,
  Card,
  CardContent,
  Grid,
  Button,
  IconButton,
  Chip,
  Dialog,
  DialogTitle,
  DialogContent,
  DialogActions,
  TextField,
  MenuItem,
  Alert,
  Tabs,
  Tab,
  Paper,
  Table,
  TableBody,
  TableCell,
  TableContainer,
  TableHead,
  TableRow,
  Divider,
  CircularProgress,
  ToggleButton,
  ToggleButtonGroup,
  Tooltip,
  Badge,
} from '@mui/material';
import {
  CalendarToday as CalendarIcon,
  CheckCircle as CompleteIcon,
  Cancel as CancelIcon,
  PersonOff as NoShowIcon,
  Description as ConclusionIcon,
  Edit as EditIcon,
  Delete as DeleteIcon,
  Refresh as RefreshIcon,
  Add as AddIcon,
  Assessment as StatisticsIcon,
  Person as PersonIcon,
  AccessTime as TimeIcon,
  Room as RoomIcon,
  Phone as PhoneIcon,
  EventNote as NoteIcon,
  AttachFile as AttachFileIcon,
  CloudUpload as CloudUploadIcon,
  InsertDriveFile as FileIcon,
  Close as CloseIcon,
} from '@mui/icons-material';
import { format, parseISO, startOfDay, startOfWeek, startOfMonth, endOfDay, endOfWeek, endOfMonth, addDays, subDays } from 'date-fns';
import { ru } from 'date-fns/locale';
import staffPersonalService, {
  PersonalAppointment,
  StaffProfile,
  ProcedureConclusion,
} from '../services/staffPersonal.service';
import { AppointmentStatus } from '../types/schedule';
import { LoadingSpinner } from '../components/common/LoadingSpinner';

type ViewMode = 'day' | 'week' | 'month';

// Компонент для отображения заключения с файлами
const ConclusionCard: React.FC<{ conclusion: ProcedureConclusion }> = ({ conclusion }) => {
  const [attachments, setAttachments] = React.useState<any[]>([]);
  const [loadingAttachments, setLoadingAttachments] = React.useState(false);

  React.useEffect(() => {
    const loadAttachments = async () => {
      setLoadingAttachments(true);
      try {
        const data = await staffPersonalService.getConclusionAttachments(conclusion.id);
        setAttachments(data);
      } catch (error) {
        console.error('Ошибка при загрузке файлов:', error);
      } finally {
        setLoadingAttachments(false);
      }
    };
    loadAttachments();
  }, [conclusion.id]);

  const handleDownload = async (documentId: string, fileName: string) => {
    try {
      // Используем сервис для скачивания (как в других местах приложения)
      const blob = await staffPersonalService.downloadDocument(documentId);
      
      // Создаем blob URL и скачиваем файл
      const url = window.URL.createObjectURL(blob);
      const a = document.createElement('a');
      a.href = url;
      a.download = fileName;
      a.style.display = 'none';
      document.body.appendChild(a);
      a.click();
      
      // Очищаем URL после небольшой задержки
      setTimeout(() => {
        window.URL.revokeObjectURL(url);
        document.body.removeChild(a);
      }, 100);
    } catch (error) {
      console.error('Ошибка при скачивании файла:', error);
      // Fallback: открываем в новой вкладке
      window.open(`/api/documents/${documentId}/download`, '_blank');
    }
  };

  const formatFileSize = (bytes: number) => {
    if (bytes < 1024) return bytes + ' Б';
    if (bytes < 1024 * 1024) return (bytes / 1024).toFixed(2) + ' КБ';
    return (bytes / (1024 * 1024)).toFixed(2) + ' МБ';
  };

  return (
    <Card sx={{ mb: 2 }}>
      <CardContent>
        <Box sx={{ display: 'flex', justifyContent: 'space-between', mb: 1 }}>
          <Chip label={conclusion.conclusionType} color="primary" size="small" />
          <Typography variant="caption" color="text.secondary">
            {format(parseISO(conclusion.conclusionDateTime), 'dd.MM.yyyy HH:mm')}
          </Typography>
        </Box>
        <Typography variant="body2" fontWeight="medium" gutterBottom>
          {conclusion.staffName} • {conclusion.staffPosition}
        </Typography>
        <Typography variant="body2" paragraph>
          {conclusion.conclusionText}
        </Typography>
        {conclusion.patientComplaints && (
          <Box sx={{ mt: 1 }}>
            <Typography variant="caption" color="text.secondary">
              Жалобы:
            </Typography>
            <Typography variant="body2">{conclusion.patientComplaints}</Typography>
          </Box>
        )}
        {conclusion.objectiveData && (
          <Box sx={{ mt: 1 }}>
            <Typography variant="caption" color="text.secondary">
              Объективные данные:
            </Typography>
            <Typography variant="body2">{conclusion.objectiveData}</Typography>
          </Box>
        )}
        {conclusion.recommendations && (
          <Box sx={{ mt: 1 }}>
            <Typography variant="caption" color="text.secondary">
              Рекомендации:
            </Typography>
            <Typography variant="body2">{conclusion.recommendations}</Typography>
          </Box>
        )}

        {/* Прикрепленные файлы */}
        {loadingAttachments ? (
          <Box sx={{ mt: 2, display: 'flex', justifyContent: 'center' }}>
            <CircularProgress size={20} />
          </Box>
        ) : attachments.length > 0 && (
          <Box sx={{ mt: 2 }}>
            <Divider sx={{ mb: 1.5 }} />
            <Typography variant="caption" color="text.secondary" sx={{ mb: 1, display: 'block' }}>
              <AttachFileIcon sx={{ mr: 0.5, verticalAlign: 'middle', fontSize: 16 }} />
              Прикрепленные документы ({attachments.length}):
            </Typography>
            {attachments.map((doc: any) => (
              <Card
                key={doc.id}
                variant="outlined"
                sx={{
                  mb: 1,
                  p: 1,
                  display: 'flex',
                  alignItems: 'center',
                  justifyContent: 'space-between',
                  bgcolor: 'grey.50',
                  cursor: 'pointer',
                  '&:hover': {
                    bgcolor: 'grey.100',
                  },
                }}
                onClick={() => handleDownload(doc.id, doc.originalFileName)}
              >
                <Box sx={{ display: 'flex', alignItems: 'center', flex: 1, minWidth: 0 }}>
                  <FileIcon sx={{ mr: 1, color: 'primary.main' }} />
                  <Box sx={{ flex: 1, minWidth: 0 }}>
                    <Typography variant="body2" noWrap sx={{ fontWeight: 500 }}>
                      {doc.originalFileName}
                    </Typography>
                    <Typography variant="caption" color="text.secondary">
                      {formatFileSize(doc.fileSizeBytes)} • {doc.description || 'Без описания'}
                    </Typography>
                  </Box>
                </Box>
                <CloudUploadIcon sx={{ ml: 1, color: 'primary.main' }} fontSize="small" />
              </Card>
            ))}
          </Box>
        )}
      </CardContent>
    </Card>
  );
};

const StaffPersonalPage: React.FC = () => {
  const queryClient = useQueryClient();
  const [currentDate, setCurrentDate] = useState<Date>(new Date());
  const [viewMode, setViewMode] = useState<ViewMode>('day');
  const [selectedAppointment, setSelectedAppointment] = useState<PersonalAppointment | null>(null);
  const [statusDialogOpen, setStatusDialogOpen] = useState(false);
  const [conclusionDialogOpen, setConclusionDialogOpen] = useState(false);
  const [conclusionsViewOpen, setConclusionsViewOpen] = useState(false);
  const [selectedStatus, setSelectedStatus] = useState<AppointmentStatus>(AppointmentStatus.Completed);
  const [statusNotes, setStatusNotes] = useState('');
  const [cancellationReason, setCancellationReason] = useState('');

  // Заключение
  const [conclusionType, setConclusionType] = useState('Заключение специалиста');
  const [conclusionText, setConclusionText] = useState('');
  const [patientComplaints, setPatientComplaints] = useState('');
  const [objectiveData, setObjectiveData] = useState('');
  const [recommendations, setRecommendations] = useState('');
  const [autoComplete, setAutoComplete] = useState(true);
  const [selectedFiles, setSelectedFiles] = useState<File[]>([]);
  const [fileDescriptions, setFileDescriptions] = useState<Record<string, string>>({});
  const [savedConclusionId, setSavedConclusionId] = useState<string | null>(null);

  // Получение профиля
  const { data: profile, isLoading: profileLoading } = useQuery<StaffProfile>({
    queryKey: ['staff-profile'],
    queryFn: staffPersonalService.getProfile,
  });

  // Вычисление диапазона дат
  const getDateRange = () => {
    let start: Date;
    let end: Date;

    switch (viewMode) {
      case 'day':
        start = startOfDay(currentDate);
        end = endOfDay(currentDate);
        break;
      case 'week':
        start = startOfWeek(currentDate, { locale: ru });
        end = endOfWeek(currentDate, { locale: ru });
        break;
      case 'month':
        start = startOfMonth(currentDate);
        end = endOfMonth(currentDate);
        break;
      default:
        start = startOfDay(currentDate);
        end = endOfDay(currentDate);
    }

    return {
      start: start.toISOString(),
      end: end.toISOString(),
    };
  };

  const { start, end } = getDateRange();

  // Получение расписания
  const {
    data: scheduleData,
    isLoading: scheduleLoading,
    refetch: refetchSchedule,
  } = useQuery({
    queryKey: ['staff-schedule', start, end, viewMode],
    queryFn: () => staffPersonalService.getMySchedule(start, end, viewMode),
  });

  // Получение заключений
  const { data: conclusions, refetch: refetchConclusions } = useQuery<ProcedureConclusion[]>({
    queryKey: ['appointment-conclusions', selectedAppointment?.id],
    queryFn: () => staffPersonalService.getConclusions(selectedAppointment!.id),
    enabled: !!selectedAppointment && conclusionsViewOpen,
  });

  // Мутация обновления статуса
  const updateStatusMutation = useMutation({
    mutationFn: ({ id, status, notes, cancellationReason }: any) =>
      staffPersonalService.updateAppointmentStatus(id, {
        status,
        notes,
        cancellationReason,
      }),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['staff-schedule'] });
      setStatusDialogOpen(false);
      setSelectedAppointment(null);
      resetStatusForm();
    },
    onError: (error: any) => {
      console.error('Ошибка при обновлении статуса:', error);
    },
  });

  // Мутация добавления заключения
  const addConclusionMutation = useMutation({
    mutationFn: ({ id, data }: any) =>
      staffPersonalService.addConclusion(id, data),
    onSuccess: async (data: any) => {
      const conclusionId = data.conclusionId;
      setSavedConclusionId(conclusionId);
      
      // Загружаем файлы, если они есть
      if (selectedFiles.length > 0 && conclusionId) {
        try {
          for (const file of selectedFiles) {
            const description = fileDescriptions[file.name] || '';
            await staffPersonalService.attachFileToConclusion(conclusionId, file, description);
          }
        } catch (error) {
          console.error('Ошибка при загрузке файлов:', error);
        }
      }
      
      queryClient.invalidateQueries({ queryKey: ['staff-schedule'] });
      queryClient.invalidateQueries({ queryKey: ['appointment-conclusions'] });
      setConclusionDialogOpen(false);
      setSelectedAppointment(null);
      resetConclusionForm();
    },
    onError: (error: any) => {
      console.error('Ошибка при добавлении заключения:', error);
    },
  });

  const resetStatusForm = () => {
    setSelectedStatus(AppointmentStatus.Completed);
    setStatusNotes('');
    setCancellationReason('');
  };

  const resetConclusionForm = () => {
    setConclusionType('Заключение специалиста');
    setConclusionText('');
    setPatientComplaints('');
    setObjectiveData('');
    setRecommendations('');
    setAutoComplete(true);
    setSelectedFiles([]);
    setFileDescriptions({});
    setSavedConclusionId(null);
  };

  const handleFileSelect = (event: React.ChangeEvent<HTMLInputElement>) => {
    const files = Array.from(event.target.files || []);
    setSelectedFiles((prev) => [...prev, ...files]);
    files.forEach((file) => {
      if (!fileDescriptions[file.name]) {
        setFileDescriptions((prev) => ({ ...prev, [file.name]: '' }));
      }
    });
  };

  const handleRemoveFile = (fileName: string) => {
    setSelectedFiles((prev) => prev.filter((f) => f.name !== fileName));
    setFileDescriptions((prev) => {
      const newDesc = { ...prev };
      delete newDesc[fileName];
      return newDesc;
    });
  };

  const formatFileSize = (bytes: number) => {
    if (bytes < 1024) return bytes + ' Б';
    if (bytes < 1024 * 1024) return (bytes / 1024).toFixed(2) + ' КБ';
    return (bytes / (1024 * 1024)).toFixed(2) + ' МБ';
  };

  const handleOpenStatusDialog = (appointment: PersonalAppointment) => {
    setSelectedAppointment(appointment);
    setSelectedStatus(AppointmentStatus.Completed);
    setStatusDialogOpen(true);
  };

  const handleOpenConclusionDialog = (appointment: PersonalAppointment) => {
    setSelectedAppointment(appointment);
    setConclusionDialogOpen(true);
  };

  const handleViewConclusions = (appointment: PersonalAppointment) => {
    setSelectedAppointment(appointment);
    setConclusionsViewOpen(true);
  };

  const handleUpdateStatus = () => {
    if (!selectedAppointment) return;

    // Убеждаемся, что статус отправляется как строка (enum value)
    const statusValue = selectedStatus as string;
    
    updateStatusMutation.mutate({
      id: selectedAppointment.id,
      status: statusValue,
      notes: statusNotes || undefined,
      cancellationReason:
        selectedStatus === AppointmentStatus.Cancelled ? cancellationReason : undefined,
    });
  };

  const handleAddConclusion = () => {
    if (!selectedAppointment || !conclusionText) return;

    addConclusionMutation.mutate({
      id: selectedAppointment.id,
      data: {
        conclusionType,
        conclusionText,
        patientComplaints: patientComplaints || undefined,
        objectiveData: objectiveData || undefined,
        recommendations: recommendations || undefined,
        autoComplete,
      },
    });
  };

  const handlePrevious = () => {
    switch (viewMode) {
      case 'day':
        setCurrentDate(subDays(currentDate, 1));
        break;
      case 'week':
        setCurrentDate(subDays(currentDate, 7));
        break;
      case 'month':
        setCurrentDate(new Date(currentDate.getFullYear(), currentDate.getMonth() - 1, 1));
        break;
    }
  };

  const handleNext = () => {
    switch (viewMode) {
      case 'day':
        setCurrentDate(addDays(currentDate, 1));
        break;
      case 'week':
        setCurrentDate(addDays(currentDate, 7));
        break;
      case 'month':
        setCurrentDate(new Date(currentDate.getFullYear(), currentDate.getMonth() + 1, 1));
        break;
    }
  };

  const handleToday = () => {
    setCurrentDate(new Date());
  };

  // Получить цвет фона для строки процедуры
  const getStatusBackgroundColor = (status: AppointmentStatus) => {
    switch (status) {
      case AppointmentStatus.Scheduled:
        return '#ffffff'; // Белый - по плану
      case AppointmentStatus.InProgress:
        return '#ffebee'; // Мягкий красный - не выполнено
      case AppointmentStatus.Cancelled:
        return '#ffebee'; // Мягкий красный - не выполнено
      case AppointmentStatus.Completed:
        return '#e8f5e9'; // Мягкий зеленый - выполнена
      case AppointmentStatus.NoShow:
        return '#fff3e0'; // Мягкий оранжевый - неявка
      default:
        return '#ffffff';
    }
  };

  // Получить цвет для Chip статуса
  const getStatusColor = (status: AppointmentStatus) => {
    switch (status) {
      case AppointmentStatus.Scheduled:
        return 'default';
      case AppointmentStatus.InProgress:
        return 'error';
      case AppointmentStatus.Cancelled:
        return 'error';
      case AppointmentStatus.Completed:
        return 'success';
      case AppointmentStatus.NoShow:
        return 'warning';
      default:
        return 'default';
    }
  };

  const getStatusIcon = (status: AppointmentStatus) => {
    switch (status) {
      case AppointmentStatus.Completed:
        return <CompleteIcon />;
      case AppointmentStatus.Cancelled:
        return <CancelIcon />;
      case AppointmentStatus.NoShow:
        return <NoShowIcon />;
      default:
        return <CalendarIcon />;
    }
  };

  const getCurrentPeriodLabel = () => {
    switch (viewMode) {
      case 'day':
        return format(currentDate, 'd MMMM yyyy, EEEE', { locale: ru });
      case 'week':
        const weekStart = startOfWeek(currentDate, { locale: ru });
        const weekEnd = endOfWeek(currentDate, { locale: ru });
        return `${format(weekStart, 'd MMM', { locale: ru })} - ${format(weekEnd, 'd MMM yyyy', { locale: ru })}`;
      case 'month':
        return format(currentDate, 'LLLL yyyy', { locale: ru });
    }
  };

  if (profileLoading || scheduleLoading) {
    return <LoadingSpinner />;
  }

  return (
    <Box
      sx={{
        width: '100%',
        height: '100%',
        display: 'flex',
        flexDirection: 'column',
        overflow: 'auto',
        py: 2,
        px: 0, // Убираем боковые отступы для полной ширины
      }}
    >
      <Box sx={{ flex: 1, overflow: 'auto', px: 0, width: '100%' }}>
        <Box sx={{ py: 2, px: { xs: 2, sm: 3, md: 4 } }}>
        {/* Заголовок и профиль */}
        <Box sx={{ mb: 3 }}>
          <Grid container spacing={2} alignItems="center">
            <Grid item xs={12} md={6}>
              <Typography variant="h4" gutterBottom>
                <PersonIcon sx={{ mr: 1, verticalAlign: 'middle' }} />
                Мой кабинет
              </Typography>
              {profile && (
                <Typography variant="subtitle1" color="text.secondary">
                  {profile.fullName} • {profile.position}
                </Typography>
              )}
            </Grid>
            <Grid item xs={12} md={6} sx={{ textAlign: { md: 'right' } }}>
              {scheduleData && (
                <Box>
                  <Typography variant="body2" color="text.secondary">
                    Всего процедур: {scheduleData.statistics.total}
                  </Typography>
                  <Typography variant="body2" color="success.main">
                    Выполнено: {scheduleData.statistics.completed}
                  </Typography>
                </Box>
              )}
            </Grid>
          </Grid>
        </Box>

        {/* Навигация по датам */}
        <Card sx={{ mb: 3 }}>
          <CardContent>
            <Grid container spacing={2} alignItems="center">
              <Grid item xs={12} md={4}>
                <ToggleButtonGroup
                  value={viewMode}
                  exclusive
                  onChange={(e, newMode) => newMode && setViewMode(newMode)}
                  size="small"
                  fullWidth
                >
                  <ToggleButton value="day">День</ToggleButton>
                  <ToggleButton value="week">Неделя</ToggleButton>
                  <ToggleButton value="month">Месяц</ToggleButton>
                </ToggleButtonGroup>
              </Grid>
              <Grid item xs={12} md={4} sx={{ textAlign: 'center' }}>
                <Box sx={{ display: 'flex', alignItems: 'center', justifyContent: 'center', gap: 1 }}>
                  <Button onClick={handlePrevious} variant="outlined" size="small">
                    ←
                  </Button>
                  <Button onClick={handleToday} variant="outlined" size="small">
                    Сегодня
                  </Button>
                  <Button onClick={handleNext} variant="outlined" size="small">
                    →
                  </Button>
                </Box>
              </Grid>
              <Grid item xs={12} md={4} sx={{ textAlign: { md: 'right' } }}>
                <Typography variant="h6">{getCurrentPeriodLabel()}</Typography>
              </Grid>
            </Grid>
          </CardContent>
        </Card>

        {/* Статистика */}
        {scheduleData && (
          <Grid container spacing={2} sx={{ mb: 3 }}>
            <Grid item xs={6} sm={3}>
              <Card 
                sx={{ 
                  background: 'linear-gradient(135deg, #667eea 0%, #764ba2 100%)',
                  color: 'white',
                  transition: 'transform 0.2s, box-shadow 0.2s',
                  '&:hover': { 
                    transform: 'translateY(-4px)',
                    boxShadow: '0 8px 24px rgba(102, 126, 234, 0.4)',
                  },
                }}
              >
                <CardContent>
                  <Box sx={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between' }}>
                    <Box>
                      <Typography variant="h4" fontWeight="bold">
                        {scheduleData.statistics.total}
                      </Typography>
                      <Typography variant="body2" sx={{ opacity: 0.9, mt: 0.5 }}>
                        Всего процедур
                      </Typography>
                    </Box>
                    <CalendarIcon sx={{ fontSize: 40, opacity: 0.3 }} />
                  </Box>
                </CardContent>
              </Card>
            </Grid>
            <Grid item xs={6} sm={3}>
              <Card 
                sx={{ 
                  background: 'linear-gradient(135deg, #11998e 0%, #38ef7d 100%)',
                  color: 'white',
                  transition: 'transform 0.2s, box-shadow 0.2s',
                  '&:hover': { 
                    transform: 'translateY(-4px)',
                    boxShadow: '0 8px 24px rgba(17, 153, 142, 0.4)',
                  },
                }}
              >
                <CardContent>
                  <Box sx={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between' }}>
                    <Box>
                      <Typography variant="h4" fontWeight="bold">
                        {scheduleData.statistics.completed}
                      </Typography>
                      <Typography variant="body2" sx={{ opacity: 0.9, mt: 0.5 }}>
                        Выполнено
                      </Typography>
                    </Box>
                    <CompleteIcon sx={{ fontSize: 40, opacity: 0.3 }} />
                  </Box>
                </CardContent>
              </Card>
            </Grid>
            <Grid item xs={6} sm={3}>
              <Card 
                sx={{ 
                  background: 'linear-gradient(135deg, #f093fb 0%, #f5576c 100%)',
                  color: 'white',
                  transition: 'transform 0.2s, box-shadow 0.2s',
                  '&:hover': { 
                    transform: 'translateY(-4px)',
                    boxShadow: '0 8px 24px rgba(245, 87, 108, 0.4)',
                  },
                }}
              >
                <CardContent>
                  <Box sx={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between' }}>
                    <Box>
                      <Typography variant="h4" fontWeight="bold">
                        {scheduleData.statistics.noShow}
                      </Typography>
                      <Typography variant="body2" sx={{ opacity: 0.9, mt: 0.5 }}>
                        Неявки
                      </Typography>
                    </Box>
                    <NoShowIcon sx={{ fontSize: 40, opacity: 0.3 }} />
                  </Box>
                </CardContent>
              </Card>
            </Grid>
            <Grid item xs={6} sm={3}>
              <Card 
                sx={{ 
                  background: 'linear-gradient(135deg, #4facfe 0%, #00f2fe 100%)',
                  color: 'white',
                  transition: 'transform 0.2s, box-shadow 0.2s',
                  '&:hover': { 
                    transform: 'translateY(-4px)',
                    boxShadow: '0 8px 24px rgba(79, 172, 254, 0.4)',
                  },
                }}
              >
                <CardContent>
                  <Box sx={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between' }}>
                    <Box>
                      <Typography variant="h4" fontWeight="bold">
                        {scheduleData.statistics.withConclusions}
                      </Typography>
                      <Typography variant="body2" sx={{ opacity: 0.9, mt: 0.5 }}>
                        С заключениями
                      </Typography>
                    </Box>
                    <ConclusionIcon sx={{ fontSize: 40, opacity: 0.3 }} />
                  </Box>
                </CardContent>
              </Card>
            </Grid>
          </Grid>
        )}

        {/* Список процедур */}
        <Paper 
          elevation={2}
          sx={{
            borderRadius: 2,
            overflow: 'hidden',
          }}
        >
          <Box 
            sx={{ 
              p: 2, 
              display: 'flex', 
              alignItems: 'center', 
              justifyContent: 'space-between',
              background: 'linear-gradient(135deg, #f5f7fa 0%, #c3cfe2 100%)',
            }}
          >
            <Typography variant="h6" fontWeight="600">
              Расписание процедур
            </Typography>
            <IconButton 
              onClick={() => refetchSchedule()} 
              size="small"
              sx={{
                bgcolor: 'white',
                '&:hover': { bgcolor: 'grey.100' },
              }}
            >
              <RefreshIcon />
            </IconButton>
          </Box>
          <Divider />
          {scheduleData && scheduleData.appointments.length > 0 ? (
            <TableContainer>
              <Table>
                <TableHead>
                  <TableRow sx={{ bgcolor: 'grey.100' }}>
                    <TableCell sx={{ fontWeight: 600 }}>Время</TableCell>
                    <TableCell sx={{ fontWeight: 600 }}>Пациент</TableCell>
                    <TableCell sx={{ fontWeight: 600 }}>Процедура</TableCell>
                    <TableCell sx={{ fontWeight: 600 }}>Кабинет</TableCell>
                    <TableCell sx={{ fontWeight: 600 }}>Статус</TableCell>
                    <TableCell sx={{ fontWeight: 600 }}>Заключения</TableCell>
                    <TableCell align="right" sx={{ fontWeight: 600 }}>Действия</TableCell>
                  </TableRow>
                </TableHead>
                <TableBody>
                  {scheduleData.appointments.map((appointment, index) => (
                    <TableRow
                      key={appointment.id}
                      sx={{
                        backgroundColor: getStatusBackgroundColor(appointment.status),
                        '&:hover': {
                          bgcolor: 'action.hover',
                          cursor: 'pointer',
                          opacity: 0.9,
                        },
                        transition: 'background-color 0.2s',
                        borderLeft: `4px solid ${
                          appointment.status === AppointmentStatus.Scheduled
                            ? '#e0e0e0'
                            : appointment.status === AppointmentStatus.Completed
                            ? '#4caf50'
                            : appointment.status === AppointmentStatus.NoShow
                            ? '#ff9800'
                            : '#f44336'
                        }`,
                      }}
                    >
                      <TableCell>
                        <Box>
                          <Typography variant="body2" fontWeight="medium">
                            {format(parseISO(appointment.scheduledDateTime), 'HH:mm')}
                          </Typography>
                          <Typography variant="caption" color="text.secondary">
                            {appointment.durationMinutes} мин
                          </Typography>
                        </Box>
                      </TableCell>
                      <TableCell>
                        <Box>
                          <Typography variant="body2" fontWeight="medium">
                            {appointment.patientName}
                          </Typography>
                          <Typography variant="caption" color="text.secondary">
                            <PhoneIcon sx={{ fontSize: 12, mr: 0.5 }} />
                            {appointment.patientPhone}
                          </Typography>
                        </Box>
                      </TableCell>
                      <TableCell>
                        <Typography variant="body2">{appointment.serviceName}</Typography>
                        <Chip
                          label={appointment.formTypeName}
                          size="small"
                          sx={{ mt: 0.5 }}
                        />
                      </TableCell>
                      <TableCell>
                        {appointment.roomName && (
                          <Chip
                            icon={<RoomIcon />}
                            label={appointment.roomName}
                            size="small"
                            variant="outlined"
                          />
                        )}
                      </TableCell>
                      <TableCell>
                        <Chip
                          icon={getStatusIcon(appointment.status)}
                          label={appointment.statusName}
                          color={getStatusColor(appointment.status)}
                          size="small"
                        />
                      </TableCell>
                      <TableCell>
                        <Badge badgeContent={appointment.conclusionCount} color="primary">
                          <IconButton
                            size="small"
                            onClick={() => handleViewConclusions(appointment)}
                            disabled={!appointment.hasConclusion}
                          >
                            <ConclusionIcon />
                          </IconButton>
                        </Badge>
                      </TableCell>
                      <TableCell align="right">
                        <Box sx={{ display: 'flex', gap: 0.5, justifyContent: 'flex-end' }}>
                          {appointment.canComplete && (
                            <Tooltip title="Обновить статус">
                              <IconButton
                                size="small"
                                color="primary"
                                onClick={() => handleOpenStatusDialog(appointment)}
                              >
                                <EditIcon />
                              </IconButton>
                            </Tooltip>
                          )}
                          <Tooltip title="Добавить заключение">
                            <IconButton
                              size="small"
                              color="success"
                              onClick={() => handleOpenConclusionDialog(appointment)}
                              disabled={appointment.status === AppointmentStatus.Cancelled}
                            >
                              <AddIcon />
                            </IconButton>
                          </Tooltip>
                        </Box>
                      </TableCell>
                    </TableRow>
                  ))}
                </TableBody>
              </Table>
            </TableContainer>
          ) : (
            <Box sx={{ p: 4, textAlign: 'center' }}>
              <Typography variant="body1" color="text.secondary">
                На выбранный период процедур не найдено
              </Typography>
            </Box>
          )}
        </Paper>
        </Box>
      </Box>

      {/* Диалоги */}
      <>
      {/* Диалог обновления статуса */}
      <Dialog
        open={statusDialogOpen}
        onClose={() => setStatusDialogOpen(false)}
        maxWidth="sm"
        fullWidth
        PaperProps={{
          sx: {
            borderRadius: 2,
            boxShadow: '0 8px 32px rgba(0,0,0,0.12)',
          },
        }}
      >
        <DialogTitle sx={{ 
          pb: 1,
          background: 'linear-gradient(135deg, #667eea 0%, #764ba2 100%)',
          color: 'white',
          fontWeight: 600,
        }}>
          Обновить статус процедуры
        </DialogTitle>
        <DialogContent sx={{ pt: 3 }}>
          {selectedAppointment && (
            <Box>
              <Card variant="outlined" sx={{ mb: 3, bgcolor: 'grey.50' }}>
                <CardContent>
                  <Box sx={{ display: 'flex', alignItems: 'center', mb: 1 }}>
                    <PersonIcon sx={{ mr: 1, color: 'primary.main' }} />
                    <Typography variant="subtitle1" fontWeight="medium">
                      {selectedAppointment.patientName}
                    </Typography>
                  </Box>
                  <Box sx={{ display: 'flex', alignItems: 'center', mb: 1 }}>
                    <NoteIcon sx={{ mr: 1, fontSize: 18, color: 'text.secondary' }} />
                    <Typography variant="body2" color="text.secondary">
                      {selectedAppointment.serviceName}
                    </Typography>
                  </Box>
                  <Box sx={{ display: 'flex', alignItems: 'center' }}>
                    <TimeIcon sx={{ mr: 1, fontSize: 18, color: 'text.secondary' }} />
                    <Typography variant="body2" color="text.secondary">
                      {format(parseISO(selectedAppointment.scheduledDateTime), 'dd.MM.yyyy HH:mm')}
                    </Typography>
                  </Box>
                </CardContent>
              </Card>

              <TextField
                select
                fullWidth
                label="Новый статус"
                value={selectedStatus}
                onChange={(e) => setSelectedStatus(e.target.value as AppointmentStatus)}
                sx={{ mb: 2 }}
                required
              >
                <MenuItem value={AppointmentStatus.Completed}>
                  <Box sx={{ display: 'flex', alignItems: 'center' }}>
                    <CompleteIcon sx={{ mr: 1, color: 'success.main' }} />
                    Выполнено
                  </Box>
                </MenuItem>
                <MenuItem value={AppointmentStatus.NoShow}>
                  <Box sx={{ display: 'flex', alignItems: 'center' }}>
                    <NoShowIcon sx={{ mr: 1, color: 'error.main' }} />
                    Пациент не пришел
                  </Box>
                </MenuItem>
                <MenuItem value={AppointmentStatus.Cancelled}>
                  <Box sx={{ display: 'flex', alignItems: 'center' }}>
                    <CancelIcon sx={{ mr: 1, color: 'error.main' }} />
                    Отменено
                  </Box>
                </MenuItem>
              </TextField>
              
              {updateStatusMutation.isError && (
                <Alert severity="error" sx={{ mb: 2 }}>
                  Ошибка при обновлении статуса. Попробуйте еще раз.
                </Alert>
              )}

              {selectedStatus === AppointmentStatus.Cancelled && (
                <TextField
                  fullWidth
                  label="Причина отмены"
                  multiline
                  rows={2}
                  value={cancellationReason}
                  onChange={(e) => setCancellationReason(e.target.value)}
                  sx={{ mb: 2 }}
                />
              )}

              <TextField
                fullWidth
                label="Примечания (опционально)"
                multiline
                rows={3}
                value={statusNotes}
                onChange={(e) => setStatusNotes(e.target.value)}
              />
            </Box>
          )}
        </DialogContent>
        <DialogActions sx={{ px: 3, pb: 2 }}>
          <Button 
            onClick={() => setStatusDialogOpen(false)}
            variant="outlined"
            disabled={updateStatusMutation.isPending}
          >
            Отмена
          </Button>
          <Button
            onClick={handleUpdateStatus}
            variant="contained"
            disabled={updateStatusMutation.isPending}
            startIcon={updateStatusMutation.isPending ? <CircularProgress size={20} /> : <CompleteIcon />}
            sx={{
              background: 'linear-gradient(135deg, #667eea 0%, #764ba2 100%)',
              '&:hover': {
                background: 'linear-gradient(135deg, #5568d3 0%, #653a8f 100%)',
              },
            }}
          >
            {updateStatusMutation.isPending ? 'Сохранение...' : 'Сохранить'}
          </Button>
        </DialogActions>
      </Dialog>

      {/* Диалог добавления заключения */}
      <Dialog
        open={conclusionDialogOpen}
        onClose={() => setConclusionDialogOpen(false)}
        maxWidth="md"
        fullWidth
        PaperProps={{
          sx: {
            borderRadius: 2,
            boxShadow: '0 8px 32px rgba(0,0,0,0.12)',
          },
        }}
      >
        <DialogTitle sx={{ 
          pb: 1,
          background: 'linear-gradient(135deg, #11998e 0%, #38ef7d 100%)',
          color: 'white',
          fontWeight: 600,
        }}>
          <Box sx={{ display: 'flex', alignItems: 'center' }}>
            <ConclusionIcon sx={{ mr: 1 }} />
            Добавить заключение
          </Box>
        </DialogTitle>
        <DialogContent sx={{ pt: 3 }}>
          {selectedAppointment && (
            <Box>
              <Card variant="outlined" sx={{ mb: 3, bgcolor: 'grey.50' }}>
                <CardContent>
                  <Box sx={{ display: 'flex', alignItems: 'center', mb: 1 }}>
                    <PersonIcon sx={{ mr: 1, color: 'primary.main' }} />
                    <Typography variant="subtitle1" fontWeight="medium">
                      {selectedAppointment.patientName}
                    </Typography>
                  </Box>
                  <Box sx={{ display: 'flex', alignItems: 'center' }}>
                    <NoteIcon sx={{ mr: 1, fontSize: 18, color: 'text.secondary' }} />
                    <Typography variant="body2" color="text.secondary">
                      {selectedAppointment.serviceName}
                    </Typography>
                  </Box>
                </CardContent>
              </Card>
              
              {addConclusionMutation.isError && (
                <Alert severity="error" sx={{ mb: 2 }}>
                  Ошибка при добавлении заключения. Попробуйте еще раз.
                </Alert>
              )}

              <TextField
                select
                fullWidth
                label="Тип заключения"
                value={conclusionType}
                onChange={(e) => setConclusionType(e.target.value)}
                sx={{ mb: 2 }}
              >
                <MenuItem value="Осмотр врача">Осмотр врача</MenuItem>
                <MenuItem value="Заключение специалиста">Заключение специалиста</MenuItem>
                <MenuItem value="Рекомендации">Рекомендации</MenuItem>
              </TextField>

              <TextField
                fullWidth
                label="Текст заключения *"
                multiline
                rows={4}
                value={conclusionText}
                onChange={(e) => setConclusionText(e.target.value)}
                required
                placeholder="Введите текст заключения..."
                helperText={!conclusionText ? "Поле обязательно для заполнения" : ""}
                error={!conclusionText}
                sx={{ mb: 2 }}
              />

              <TextField
                fullWidth
                label="Жалобы пациента"
                multiline
                rows={2}
                value={patientComplaints}
                onChange={(e) => setPatientComplaints(e.target.value)}
                sx={{ mb: 2 }}
              />

              <TextField
                fullWidth
                label="Объективные данные (осмотр)"
                multiline
                rows={3}
                value={objectiveData}
                onChange={(e) => setObjectiveData(e.target.value)}
                sx={{ mb: 2 }}
              />

              <TextField
                fullWidth
                label="Рекомендации"
                multiline
                rows={3}
                value={recommendations}
                onChange={(e) => setRecommendations(e.target.value)}
                sx={{ mb: 2 }}
              />

              <Alert severity="info" sx={{ mt: 2, mb: 2 }}>
                {autoComplete
                  ? 'Процедура будет автоматически отмечена как выполненная'
                  : 'Процедура останется в текущем статусе'}
              </Alert>

              <Divider sx={{ my: 2 }} />

              {/* Загрузка файлов */}
              <Box sx={{ mb: 2 }}>
                <Typography variant="subtitle2" gutterBottom sx={{ mb: 1, fontWeight: 600 }}>
                  <AttachFileIcon sx={{ mr: 1, verticalAlign: 'middle', fontSize: 20 }} />
                  Прикрепить документы
                </Typography>
                
                <input
                  accept="*/*"
                  style={{ display: 'none' }}
                  id="file-upload"
                  type="file"
                  multiple
                  onChange={handleFileSelect}
                />
                <label htmlFor="file-upload">
                  <Button
                    variant="outlined"
                    component="span"
                    startIcon={<CloudUploadIcon />}
                    fullWidth
                    sx={{
                      mb: 2,
                      py: 1.5,
                      borderStyle: 'dashed',
                      borderWidth: 2,
                      '&:hover': {
                        borderStyle: 'dashed',
                        borderWidth: 2,
                        bgcolor: 'action.hover',
                      },
                    }}
                  >
                    Выбрать файлы для прикрепления
                  </Button>
                </label>

                {selectedFiles.length > 0 && (
                  <Box>
                    <Typography variant="caption" color="text.secondary" sx={{ mb: 1, display: 'block' }}>
                      Выбрано файлов: {selectedFiles.length}
                    </Typography>
                    {selectedFiles.map((file) => (
                      <Card
                        key={file.name}
                        variant="outlined"
                        sx={{
                          mb: 1,
                          p: 1.5,
                          display: 'flex',
                          alignItems: 'center',
                          justifyContent: 'space-between',
                          bgcolor: 'grey.50',
                          '&:hover': {
                            bgcolor: 'grey.100',
                          },
                        }}
                      >
                        <Box sx={{ display: 'flex', alignItems: 'center', flex: 1, minWidth: 0 }}>
                          <FileIcon sx={{ mr: 1, color: 'primary.main' }} />
                          <Box sx={{ flex: 1, minWidth: 0 }}>
                            <Typography variant="body2" noWrap sx={{ fontWeight: 500 }}>
                              {file.name}
                            </Typography>
                            <Typography variant="caption" color="text.secondary">
                              {formatFileSize(file.size)}
                            </Typography>
                          </Box>
                        </Box>
                        <IconButton
                          size="small"
                          onClick={() => handleRemoveFile(file.name)}
                          sx={{ ml: 1 }}
                        >
                          <CloseIcon fontSize="small" />
                        </IconButton>
                      </Card>
                    ))}
                  </Box>
                )}
              </Box>
            </Box>
          )}
        </DialogContent>
        <DialogActions sx={{ px: 3, pb: 2 }}>
          <Button 
            onClick={() => setConclusionDialogOpen(false)}
            variant="outlined"
            disabled={addConclusionMutation.isPending}
          >
            Отмена
          </Button>
          <Tooltip 
            title={!conclusionText ? "Введите текст заключения для активации кнопки" : ""}
            placement="top"
          >
            <span>
              <Button
                onClick={handleAddConclusion}
                variant="contained"
                disabled={addConclusionMutation.isPending || !conclusionText.trim()}
                startIcon={addConclusionMutation.isPending ? <CircularProgress size={20} /> : <AddIcon />}
                sx={{
                  background: !conclusionText.trim() 
                    ? 'grey.400' 
                    : 'linear-gradient(135deg, #11998e 0%, #38ef7d 100%)',
                  '&:hover': {
                    background: !conclusionText.trim()
                      ? 'grey.400'
                      : 'linear-gradient(135deg, #0d7a73 0%, #2dd16a 100%)',
                  },
                  '&.Mui-disabled': {
                    background: 'grey.400',
                  },
                }}
              >
                {addConclusionMutation.isPending ? 'Сохранение...' : 'Добавить заключение'}
              </Button>
            </span>
          </Tooltip>
        </DialogActions>
      </Dialog>

      {/* Диалог просмотра заключений */}
      <Dialog
        open={conclusionsViewOpen}
        onClose={() => setConclusionsViewOpen(false)}
        maxWidth="md"
        fullWidth
      >
        <DialogTitle>Заключения по процедуре</DialogTitle>
        <DialogContent>
          {selectedAppointment && (
            <Box sx={{ pt: 2 }}>
              <Typography variant="subtitle2" gutterBottom>
                Пациент: {selectedAppointment.patientName}
              </Typography>
              <Typography variant="body2" color="text.secondary" gutterBottom>
                Процедура: {selectedAppointment.serviceName}
              </Typography>
              <Divider sx={{ my: 2 }} />

              {conclusions && conclusions.length > 0 ? (
                conclusions.map((conclusion) => (
                  <ConclusionCard
                    key={conclusion.id}
                    conclusion={conclusion}
                  />
                ))
              ) : (
                <Alert severity="info">Заключений пока нет</Alert>
              )}
            </Box>
          )}
        </DialogContent>
        <DialogActions>
          <Button onClick={() => setConclusionsViewOpen(false)}>Закрыть</Button>
        </DialogActions>
      </Dialog>
      </>
    </Box>
  );
};

export default StaffPersonalPage;


