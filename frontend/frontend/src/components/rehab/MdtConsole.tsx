import React, { useState, useMemo } from 'react';
import {
  Box,
  Paper,
  Typography,
  Stack,
  Button,
  Alert,
  Grid,
  Card,
  CardContent,
  Chip,
  IconButton,
  Dialog,
  DialogTitle,
  DialogContent,
  DialogActions,
  TextField,
  FormControl,
  InputLabel,
  Select,
  MenuItem,
  Checkbox,
  FormControlLabel,
  Divider,
  List,
  ListItem,
  ListItemText,
  ListItemSecondaryAction,
  Avatar,
  Tooltip,
  CircularProgress,
  Tabs,
  Tab,
  Autocomplete,
  Badge,
} from '@mui/material';
import {
  Add as AddIcon,
  Edit as EditIcon,
  Delete as DeleteIcon,
  CheckCircle as CheckCircleIcon,
  Description as DescriptionIcon,
  PictureAsPdf as PdfIcon,
  People as PeopleIcon,
  Event as EventIcon,
  Assignment as AssignmentIcon,
  Close as CloseIcon,
  Save as SaveIcon,
  Print as PrintIcon,
} from '@mui/icons-material';
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import { DatePicker } from '@mui/x-date-pickers/DatePicker';
import { LocalizationProvider } from '@mui/x-date-pickers/LocalizationProvider';
import { AdapterDateFns } from '@mui/x-date-pickers/AdapterDateFns';
import { ru } from 'date-fns/locale';
import { mdtMeetingsService, CreateMdtMeetingDto, UpdateMdtMeetingDto } from '@/services/mdtMeetings.service';
import { MdtMeetingDto, MdtMeetingStatus, MdtParticipantDto } from '@/types/rehab';
import { staffService } from '@/services/staff.service';
import { useSnackbar } from 'notistack';
import { useAuthStore } from '@/stores/authStore';
import { LoadingSpinner } from '@/components/common/LoadingSpinner';

interface MdtConsoleProps {
  cycleId: string;
  encounterId?: string;
  readOnly?: boolean;
}

interface TabPanelProps {
  children?: React.ReactNode;
  index: number;
  value: number;
}

function TabPanel(props: TabPanelProps) {
  const { children, value, index, ...other } = props;

  return (
    <div
      role="tabpanel"
      hidden={value !== index}
      id={`mdt-tabpanel-${index}`}
      aria-labelledby={`mdt-tab-${index}`}
      {...other}
    >
      {value === index && <Box sx={{ p: 3 }}>{children}</Box>}
    </div>
  );
}

export const MdtConsole: React.FC<MdtConsoleProps> = ({
  cycleId,
  encounterId,
  readOnly = false,
}) => {
  const { user } = useAuthStore();
  const { enqueueSnackbar } = useSnackbar();
  const queryClient = useQueryClient();

  const [activeTab, setActiveTab] = useState(0);
  const [meetingFormOpen, setMeetingFormOpen] = useState(false);
  const [editingMeeting, setEditingMeeting] = useState<MdtMeetingDto | null>(null);
  const [selectedMeeting, setSelectedMeeting] = useState<MdtMeetingDto | null>(null);

  // Загрузка встреч МДБ
  const { data: meetings, isLoading: meetingsLoading } = useQuery({
    queryKey: ['mdtMeetings', cycleId],
    queryFn: () => mdtMeetingsService.getByCycle(cycleId),
  });

  // Загрузка сотрудников для выбора участников
  const { data: staffList } = useQuery({
    queryKey: ['staff'],
    queryFn: () => staffService.getAll(),
  });

  // Форма встречи
  const [formData, setFormData] = useState<{
    meetingDate: Date | null;
    participants: MdtParticipantDto[];
    conclusion: string;
    recommendations: string;
    discussedGoalIds: string[];
  }>({
    meetingDate: new Date(),
    participants: [],
    conclusion: '',
    recommendations: '',
    discussedGoalIds: [],
  });

  const createMeetingMutation = useMutation({
    mutationFn: (dto: CreateMdtMeetingDto) => mdtMeetingsService.create(dto),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['mdtMeetings', cycleId] });
      setMeetingFormOpen(false);
      resetForm();
      enqueueSnackbar('Встреча МДБ создана', { variant: 'success' });
    },
    onError: (error: any) => {
      enqueueSnackbar(
        error.response?.data?.message || 'Ошибка при создании встречи МДБ',
        { variant: 'error' }
      );
    },
  });

  const updateMeetingMutation = useMutation({
    mutationFn: ({ id, dto }: { id: string; dto: UpdateMdtMeetingDto }) =>
      mdtMeetingsService.update(id, dto),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['mdtMeetings', cycleId] });
      setMeetingFormOpen(false);
      setEditingMeeting(null);
      resetForm();
      enqueueSnackbar('Встреча МДБ обновлена', { variant: 'success' });
    },
    onError: (error: any) => {
      enqueueSnackbar(
        error.response?.data?.message || 'Ошибка при обновлении встречи МДБ',
        { variant: 'error' }
      );
    },
  });

  const signProtocolMutation = useMutation({
    mutationFn: (id: string) => mdtMeetingsService.signProtocol(id),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['mdtMeetings', cycleId] });
      enqueueSnackbar('Протокол МДБ подписан', { variant: 'success' });
    },
    onError: (error: any) => {
      enqueueSnackbar(
        error.response?.data?.message || 'Ошибка при подписании протокола',
        { variant: 'error' }
      );
    },
  });

  const handleGenerateProtocol = async (meetingId: string, format: 'pdf' | 'html' = 'pdf') => {
    try {
      const blob = await mdtMeetingsService.generateProtocol(meetingId, format);
      const url = window.URL.createObjectURL(blob);
      const a = document.createElement('a');
      a.href = url;
      a.download = `Протокол_МДБ_${meetingId}.${format}`;
      document.body.appendChild(a);
      a.click();
      window.URL.revokeObjectURL(url);
      document.body.removeChild(a);
      enqueueSnackbar('Протокол успешно сгенерирован', { variant: 'success' });
    } catch (error: any) {
      enqueueSnackbar(
        error.response?.data?.message || 'Ошибка при генерации протокола',
        { variant: 'error' }
      );
    }
  };

  const resetForm = () => {
    setFormData({
      meetingDate: new Date(),
      participants: [],
      conclusion: '',
      recommendations: '',
      discussedGoalIds: [],
    });
  };

  const handleOpenForm = (meeting?: MdtMeetingDto) => {
    if (meeting) {
      setEditingMeeting(meeting);
      setFormData({
        meetingDate: new Date(meeting.meetingDate),
        participants: meeting.participants || [],
        conclusion: meeting.conclusion || '',
        recommendations: meeting.recommendations || '',
        discussedGoalIds: meeting.discussedGoalIds || [],
      });
    } else {
      setEditingMeeting(null);
      resetForm();
    }
    setMeetingFormOpen(true);
  };

  const handleAddParticipant = (staffId: string) => {
    const staff = staffList?.find((s) => s.id === staffId);
    if (!staff) return;

    const existingParticipant = formData.participants.find((p) => p.staffId === staffId);
    if (existingParticipant) {
      enqueueSnackbar('Участник уже добавлен', { variant: 'warning' });
      return;
    }

    setFormData({
      ...formData,
      participants: [
        ...formData.participants,
        {
          staffId,
          staffName: staff.fullName,
          role: staff.position || 'Участник',
          isPresent: true,
        },
      ],
    });
  };

  const handleRemoveParticipant = (staffId: string) => {
    setFormData({
      ...formData,
      participants: formData.participants.filter((p) => p.staffId !== staffId),
    });
  };

  const handleToggleParticipantPresence = (staffId: string) => {
    setFormData({
      ...formData,
      participants: formData.participants.map((p) =>
        p.staffId === staffId ? { ...p, isPresent: !p.isPresent } : p
      ),
    });
  };

  const handleSubmitForm = () => {
    if (!formData.meetingDate) {
      enqueueSnackbar('Укажите дату встречи', { variant: 'error' });
      return;
    }

    if (formData.participants.length === 0) {
      enqueueSnackbar('Добавьте хотя бы одного участника', { variant: 'error' });
      return;
    }

    if (editingMeeting) {
      updateMeetingMutation.mutate({
        id: editingMeeting.id,
        dto: {
          meetingDate: formData.meetingDate.toISOString(),
          participants: formData.participants,
          conclusion: formData.conclusion || undefined,
          recommendations: formData.recommendations || undefined,
          discussedGoalIds: formData.discussedGoalIds,
        },
      });
    } else {
      createMeetingMutation.mutate({
        rehabCycleId: cycleId,
        meetingDate: formData.meetingDate.toISOString(),
        participants: formData.participants,
        conclusion: formData.conclusion || undefined,
        recommendations: formData.recommendations || undefined,
        discussedGoalIds: formData.discussedGoalIds,
      });
    }
  };

  const getStatusColor = (status: MdtMeetingStatus): 'default' | 'primary' | 'warning' | 'success' | 'error' => {
    switch (status) {
      case MdtMeetingStatus.Draft:
        return 'default';
      case MdtMeetingStatus.InProgress:
        return 'warning';
      case MdtMeetingStatus.Completed:
        return 'info';
      case MdtMeetingStatus.Signed:
        return 'success';
      case MdtMeetingStatus.Cancelled:
        return 'error';
      default:
        return 'default';
    }
  };

  const getStatusLabel = (status: MdtMeetingStatus): string => {
    switch (status) {
      case MdtMeetingStatus.Draft:
        return 'Черновик';
      case MdtMeetingStatus.InProgress:
        return 'Проводится';
      case MdtMeetingStatus.Completed:
        return 'Завершена';
      case MdtMeetingStatus.Signed:
        return 'Подписан';
      case MdtMeetingStatus.Cancelled:
        return 'Отменена';
      default:
        return 'Неизвестно';
    }
  };

  const availableStaff = useMemo(() => {
    if (!staffList) return [];
    const participantIds = formData.participants.map((p) => p.staffId);
    return staffList.filter((s) => !participantIds.includes(s.id));
  }, [staffList, formData.participants]);

  if (meetingsLoading) return <LoadingSpinner />;

  return (
    <Box>
      <Paper elevation={2} sx={{ p: 3 }}>
        <Stack direction="row" spacing={2} alignItems="center" justifyContent="space-between" sx={{ mb: 3 }}>
          <Box>
            <Typography variant="h5" gutterBottom>
              Консоль МДБ (Мультидисциплинарная Бригада)
            </Typography>
            <Typography variant="body2" color="text.secondary">
              Управление встречами МДБ согласно приказу Минздрава РФ 788н
            </Typography>
          </Box>
          {!readOnly && (
            <Button
              variant="contained"
              startIcon={<AddIcon />}
              onClick={() => handleOpenForm()}
            >
              Создать встречу
            </Button>
          )}
        </Stack>

        <Tabs value={activeTab} onChange={(_, newValue) => setActiveTab(newValue)}>
          <Tab label="Список встреч" />
          <Tab label="Статистика" />
        </Tabs>

        <TabPanel value={activeTab} index={0}>
          {!meetings || meetings.length === 0 ? (
            <Alert severity="info">
              Встречи МДБ не созданы. Создайте первую встречу для начала работы.
            </Alert>
          ) : (
            <Grid container spacing={2}>
              {meetings.map((meeting) => (
                <Grid item xs={12} md={6} key={meeting.id}>
                  <Card>
                    <CardContent>
                      <Stack direction="row" spacing={1} alignItems="center" justifyContent="space-between" sx={{ mb: 2 }}>
                        <Box>
                          <Typography variant="h6" gutterBottom>
                            {meeting.protocolNumber}
                          </Typography>
                          <Chip
                            label={getStatusLabel(meeting.status)}
                            color={getStatusColor(meeting.status)}
                            size="small"
                          />
                        </Box>
                        <Box>
                          {!readOnly && (
                            <>
                              <IconButton
                                size="small"
                                onClick={() => handleOpenForm(meeting)}
                                disabled={meeting.status === MdtMeetingStatus.Signed}
                              >
                                <EditIcon />
                              </IconButton>
                              <Tooltip title="Сгенерировать протокол PDF">
                                <IconButton
                                  size="small"
                                  onClick={() => handleGenerateProtocol(meeting.id, 'pdf')}
                                >
                                  <PdfIcon />
                                </IconButton>
                              </Tooltip>
                            </>
                          )}
                          {meeting.status === MdtMeetingStatus.Completed && !meeting.signedAt && !readOnly && (
                            <Tooltip title="Подписать протокол">
                              <IconButton
                                size="small"
                                color="success"
                                onClick={() => signProtocolMutation.mutate(meeting.id)}
                              >
                                <CheckCircleIcon />
                              </IconButton>
                            </Tooltip>
                          )}
                        </Box>
                      </Stack>

                      <Typography variant="body2" color="text.secondary" gutterBottom>
                        <EventIcon sx={{ fontSize: 16, verticalAlign: 'middle', mr: 0.5 }} />
                        {new Date(meeting.meetingDate).toLocaleString('ru-RU')}
                      </Typography>

                      <Typography variant="body2" color="text.secondary" gutterBottom>
                        <PeopleIcon sx={{ fontSize: 16, verticalAlign: 'middle', mr: 0.5 }} />
                        Участников: {meeting.participants?.length || 0}
                      </Typography>

                      {meeting.conclusion && (
                        <Typography variant="body2" sx={{ mt: 1, maxHeight: 60, overflow: 'hidden' }}>
                          <strong>Заключение:</strong> {meeting.conclusion.substring(0, 100)}
                          {meeting.conclusion.length > 100 ? '...' : ''}
                        </Typography>
                      )}

                      {meeting.signedAt && (
                        <Alert severity="success" sx={{ mt: 2 }} icon={<CheckCircleIcon />}>
                          <Typography variant="caption">
                            Подписан: {new Date(meeting.signedAt).toLocaleDateString('ru-RU')}
                            {meeting.signedByStaffName && ` (${meeting.signedByStaffName})`}
                          </Typography>
                        </Alert>
                      )}

                      <Button
                        size="small"
                        onClick={() => setSelectedMeeting(meeting)}
                        sx={{ mt: 2 }}
                      >
                        Подробнее
                      </Button>
                    </CardContent>
                  </Card>
                </Grid>
              ))}
            </Grid>
          )}
        </TabPanel>

        <TabPanel value={activeTab} index={1}>
          <Grid container spacing={2}>
            <Grid item xs={12} md={4}>
              <Card>
                <CardContent>
                  <Typography variant="h6" gutterBottom>
                    Всего встреч
                  </Typography>
                  <Typography variant="h3">
                    {meetings?.length || 0}
                  </Typography>
                </CardContent>
              </Card>
            </Grid>
            <Grid item xs={12} md={4}>
              <Card>
                <CardContent>
                  <Typography variant="h6" gutterBottom>
                    Подписано
                  </Typography>
                  <Typography variant="h3">
                    {meetings?.filter((m) => m.status === MdtMeetingStatus.Signed).length || 0}
                  </Typography>
                </CardContent>
              </Card>
            </Grid>
            <Grid item xs={12} md={4}>
              <Card>
                <CardContent>
                  <Typography variant="h6" gutterBottom>
                    В работе
                  </Typography>
                  <Typography variant="h3">
                    {meetings?.filter((m) => m.status === MdtMeetingStatus.InProgress).length || 0}
                  </Typography>
                </CardContent>
              </Card>
            </Grid>
          </Grid>
        </TabPanel>
      </Paper>

      {/* Форма создания/редактирования встречи */}
      <Dialog
        open={meetingFormOpen}
        onClose={() => {
          setMeetingFormOpen(false);
          setEditingMeeting(null);
          resetForm();
        }}
        maxWidth="md"
        fullWidth
      >
        <DialogTitle>
          {editingMeeting ? 'Редактировать встречу МДБ' : 'Создать встречу МДБ'}
        </DialogTitle>
        <DialogContent>
          <Stack spacing={3} sx={{ mt: 1 }}>
            <LocalizationProvider dateAdapter={AdapterDateFns} adapterLocale={ru}>
              <DatePicker
                label="Дата и время встречи"
                value={formData.meetingDate}
                onChange={(date) => setFormData({ ...formData, meetingDate: date })}
                slotProps={{ textField: { fullWidth: true } }}
                disabled={readOnly}
              />
            </LocalizationProvider>

            <Divider />

            <Box>
              <Typography variant="subtitle1" gutterBottom>
                Участники МДБ
              </Typography>
              {availableStaff.length > 0 && !readOnly && (
                <Autocomplete
                  options={availableStaff}
                  getOptionLabel={(option) => `${option.fullName} (${option.position || 'Сотрудник'})`}
                  onChange={(_, value) => {
                    if (value) handleAddParticipant(value.id);
                  }}
                  renderInput={(params) => (
                    <TextField {...params} label="Добавить участника" placeholder="Выберите сотрудника" />
                  )}
                  sx={{ mb: 2 }}
                />
              )}

              <List>
                {formData.participants.map((participant) => (
                  <ListItem key={participant.staffId}>
                    <ListItemText
                      primary={participant.staffName || 'Неизвестно'}
                      secondary={participant.role || 'Участник'}
                    />
                    <ListItemSecondaryAction>
                      <Stack direction="row" spacing={1}>
                        <FormControlLabel
                          control={
                            <Checkbox
                              checked={participant.isPresent}
                              onChange={() => handleToggleParticipantPresence(participant.staffId)}
                              disabled={readOnly}
                            />
                          }
                          label="Присутствовал"
                        />
                        {!readOnly && (
                          <IconButton
                            edge="end"
                            onClick={() => handleRemoveParticipant(participant.staffId)}
                          >
                            <DeleteIcon />
                          </IconButton>
                        )}
                      </Stack>
                    </ListItemSecondaryAction>
                  </ListItem>
                ))}
              </List>
            </Box>

            <Divider />

            <TextField
              label="Заключение МДБ"
              multiline
              rows={4}
              fullWidth
              value={formData.conclusion}
              onChange={(e) => setFormData({ ...formData, conclusion: e.target.value })}
              disabled={readOnly}
              placeholder="Введите заключение МДБ..."
            />

            <TextField
              label="Рекомендации МДБ"
              multiline
              rows={4}
              fullWidth
              value={formData.recommendations}
              onChange={(e) => setFormData({ ...formData, recommendations: e.target.value })}
              disabled={readOnly}
              placeholder="Введите рекомендации МДБ..."
            />
          </Stack>
        </DialogContent>
        <DialogActions>
          <Button onClick={() => {
            setMeetingFormOpen(false);
            setEditingMeeting(null);
            resetForm();
          }}>
            Отмена
          </Button>
          {!readOnly && (
            <Button
              variant="contained"
              onClick={handleSubmitForm}
              disabled={createMeetingMutation.isPending || updateMeetingMutation.isPending}
              startIcon={
                createMeetingMutation.isPending || updateMeetingMutation.isPending ? (
                  <CircularProgress size={20} />
                ) : (
                  <SaveIcon />
                )
              }
            >
              {editingMeeting ? 'Сохранить' : 'Создать'}
            </Button>
          )}
        </DialogActions>
      </Dialog>

      {/* Диалог просмотра встречи */}
      <Dialog
        open={!!selectedMeeting}
        onClose={() => setSelectedMeeting(null)}
        maxWidth="md"
        fullWidth
      >
        {selectedMeeting && (
          <>
            <DialogTitle>
              Протокол МДБ: {selectedMeeting.protocolNumber}
            </DialogTitle>
            <DialogContent>
              <Stack spacing={2} sx={{ mt: 1 }}>
                <Box>
                  <Typography variant="subtitle2" color="text.secondary">
                    Дата встречи
                  </Typography>
                  <Typography variant="body1">
                    {new Date(selectedMeeting.meetingDate).toLocaleString('ru-RU')}
                  </Typography>
                </Box>

                <Box>
                  <Typography variant="subtitle2" color="text.secondary" gutterBottom>
                    Участники ({selectedMeeting.participants?.length || 0})
                  </Typography>
                  <List>
                    {selectedMeeting.participants?.map((p) => (
                      <ListItem key={p.staffId}>
                        <ListItemText
                          primary={p.staffName || 'Неизвестно'}
                          secondary={p.role || 'Участник'}
                        />
                        <Chip
                          label={p.isPresent ? 'Присутствовал' : 'Отсутствовал'}
                          color={p.isPresent ? 'success' : 'default'}
                          size="small"
                        />
                      </ListItem>
                    ))}
                  </List>
                </Box>

                {selectedMeeting.conclusion && (
                  <Box>
                    <Typography variant="subtitle2" color="text.secondary" gutterBottom>
                      Заключение
                    </Typography>
                    <Typography variant="body1" sx={{ whiteSpace: 'pre-wrap' }}>
                      {selectedMeeting.conclusion}
                    </Typography>
                  </Box>
                )}

                {selectedMeeting.recommendations && (
                  <Box>
                    <Typography variant="subtitle2" color="text.secondary" gutterBottom>
                      Рекомендации
                    </Typography>
                    <Typography variant="body1" sx={{ whiteSpace: 'pre-wrap' }}>
                      {selectedMeeting.recommendations}
                    </Typography>
                  </Box>
                )}

                {selectedMeeting.signedAt && (
                  <Alert severity="success">
                    <Typography variant="body2">
                      <strong>Подписан:</strong> {new Date(selectedMeeting.signedAt).toLocaleString('ru-RU')}
                      {selectedMeeting.signedByStaffName && ` (${selectedMeeting.signedByStaffName})`}
                    </Typography>
                  </Alert>
                )}
              </Stack>
            </DialogContent>
            <DialogActions>
              <Button onClick={() => handleGenerateProtocol(selectedMeeting.id, 'pdf')} startIcon={<PdfIcon />}>
                Скачать PDF
              </Button>
              <Button onClick={() => setSelectedMeeting(null)}>Закрыть</Button>
            </DialogActions>
          </>
        )}
      </Dialog>
    </Box>
  );
};

