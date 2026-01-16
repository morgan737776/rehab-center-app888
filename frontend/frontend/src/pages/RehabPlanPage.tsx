import React, { useState, useMemo } from 'react';
import {
  Box,
  Typography,
  Paper,
  Grid,
  Card,
  CardContent,
  Chip,
  Button,
  IconButton,
  Dialog,
  DialogTitle,
  DialogContent,
  DialogActions,
  Alert,
  Divider,
  Stack,
  Tooltip,
  LinearProgress,
} from '@mui/material';
import { DndProvider } from 'react-dnd';
import { HTML5Backend } from 'react-dnd-html5-backend';
import { useDrag, useDrop } from 'react-dnd';
import { useQuery, useQueryClient } from '@tanstack/react-query';
import { useParams, useNavigate, useSearchParams } from 'react-router-dom';
import AddIcon from '@mui/icons-material/Add';
import EditIcon from '@mui/icons-material/Edit';
import DeleteIcon from '@mui/icons-material/Delete';
import CheckCircleIcon from '@mui/icons-material/CheckCircle';
import DragIndicatorIcon from '@mui/icons-material/DragIndicator';
import { rehabPlansService } from '@/services/rehabPlans.service';
import { rehabCyclesService } from '@/services/rehabCycles.service';
import { RehabPlanDto, RehabGoalDto, RehabPlanStatus, GoalType, RehabCycleDto } from '@/types/rehab';
import { RehabPlanForm } from '@/components/rehab/RehabPlanForm';
import { RehabGoalForm } from '@/components/rehab/RehabGoalForm';
import { LoadingSpinner } from '@/components/common/LoadingSpinner';
import { useSnackbar } from 'notistack';

// Типы для drag & drop
const GOAL_ITEM_TYPE = 'rehab-goal';
const CYCLE_ITEM_TYPE = 'rehab-cycle';

interface DraggableGoalProps {
  goal: RehabGoalDto;
  onEdit: (goal: RehabGoalDto) => void;
  onDelete: (goalId: string) => void;
  isReadOnly?: boolean;
}

// Компонент перетаскиваемой цели
const DraggableGoal: React.FC<DraggableGoalProps> = ({ goal, onEdit, onDelete, isReadOnly }) => {
  const [{ isDragging }, drag] = useDrag(() => ({
    type: GOAL_ITEM_TYPE,
    item: { goal },
    collect: (monitor) => ({
      isDragging: monitor.isDragging(),
    }),
  }));

  const getProgress = (): number => {
    if (goal.currentValue === undefined || goal.currentValue === null) return 0;
    const range = goal.targetValue - goal.initialValue;
    if (range === 0) return 100;
    const progress = ((goal.currentValue - goal.initialValue) / range) * 100;
    return Math.max(0, Math.min(100, progress));
  };

  const getStatusColor = (): 'success' | 'warning' | 'default' => {
    if (goal.isAchieved) return 'success';
    if (goal.currentValue !== undefined && goal.currentValue !== null) return 'warning';
    return 'default';
  };

  return (
    <Card
      ref={drag}
      sx={{
        mb: 1,
        opacity: isDragging ? 0.5 : 1,
        cursor: isDragging ? 'grabbing' : 'grab',
        '&:hover': {
          boxShadow: 3,
        },
      }}
    >
      <CardContent sx={{ p: 2, '&:last-child': { pb: 2 } }}>
        <Stack direction="row" spacing={1} alignItems="center" sx={{ mb: 1 }}>
          <DragIndicatorIcon sx={{ color: 'text.secondary', fontSize: 20 }} />
          <Chip
            label={goal.type === GoalType.ShortTerm ? 'Краткосрочная' : 'Долгосрочная'}
            size="small"
            color={goal.type === GoalType.ShortTerm ? 'primary' : 'secondary'}
          />
          <Chip
            label={goal.isAchieved ? 'Достигнута' : 'В процессе'}
            size="small"
            color={getStatusColor()}
          />
          {!isReadOnly && (
            <>
              <IconButton size="small" onClick={() => onEdit(goal)}>
                <EditIcon fontSize="small" />
              </IconButton>
              <IconButton size="small" onClick={() => onDelete(goal.id)} color="error">
                <DeleteIcon fontSize="small" />
              </IconButton>
            </>
          )}
        </Stack>
        <Typography variant="subtitle2" gutterBottom>
          {goal.icfCode} - {goal.icfDescription}
        </Typography>
        {goal.description && (
          <Typography variant="body2" color="text.secondary" sx={{ mb: 1 }}>
            {goal.description}
          </Typography>
        )}
        <Box sx={{ mb: 1 }}>
          <Stack direction="row" spacing={2} alignItems="center">
            <Typography variant="caption" color="text.secondary">
              Начало: {goal.initialValue}
            </Typography>
            <Typography variant="caption" color="text.secondary">
              Цель: {goal.targetValue}
            </Typography>
            {goal.currentValue !== undefined && goal.currentValue !== null && (
              <Typography variant="caption" color="text.secondary">
                Текущее: {goal.currentValue}
              </Typography>
            )}
          </Stack>
          <LinearProgress
            variant="determinate"
            value={getProgress()}
            sx={{ mt: 0.5, height: 6, borderRadius: 3 }}
          />
        </Box>
        {goal.deadline && (
          <Typography variant="caption" color="text.secondary">
            Срок: {new Date(goal.deadline).toLocaleDateString('ru-RU')}
          </Typography>
        )}
      </CardContent>
    </Card>
  );
};

interface GoalDropZoneProps {
  title: string;
  goals: RehabGoalDto[];
  onDrop: (goal: RehabGoalDto) => void;
  onEdit: (goal: RehabGoalDto) => void;
  onDelete: (goalId: string) => void;
  isReadOnly?: boolean;
  color?: 'primary' | 'secondary' | 'success' | 'warning' | 'error';
}

// Компонент зоны для перетаскивания целей
const GoalDropZone: React.FC<GoalDropZoneProps> = ({
  title,
  goals,
  onDrop,
  onEdit,
  onDelete,
  isReadOnly,
  color = 'primary',
}) => {
  const [{ isOver, canDrop }, drop] = useDrop(() => ({
    accept: GOAL_ITEM_TYPE,
    drop: (item: { goal: RehabGoalDto }) => {
      onDrop(item.goal);
    },
    collect: (monitor) => ({
      isOver: monitor.isOver(),
      canDrop: monitor.canDrop(),
    }),
  }));

  return (
    <Paper
      ref={drop}
      elevation={2}
      sx={{
        p: 2,
        minHeight: 200,
        bgcolor: isOver
          ? canDrop
            ? `${color}.light`
            : 'error.light'
          : 'background.paper',
        border: isOver
          ? canDrop
            ? `2px dashed ${color === 'primary' ? '#1976d2' : color === 'success' ? '#2e7d32' : '#ed6c02'}`
            : '2px dashed #d32f2f'
          : '1px solid',
        borderColor: 'divider',
        transition: 'all 0.2s ease-in-out',
      }}
    >
      <Typography variant="h6" gutterBottom color={color}>
        {title} ({goals.length})
      </Typography>
      <Divider sx={{ mb: 2 }} />
      {goals.length === 0 ? (
        <Box
          sx={{
            textAlign: 'center',
            py: 4,
            color: 'text.secondary',
            border: '2px dashed',
            borderColor: 'divider',
            borderRadius: 1,
          }}
        >
          <Typography variant="body2">Перетащите цель сюда</Typography>
        </Box>
      ) : (
        goals.map((goal) => (
          <DraggableGoal
            key={goal.id}
            goal={goal}
            onEdit={onEdit}
            onDelete={onDelete}
            isReadOnly={isReadOnly}
          />
        ))
      )}
    </Paper>
  );
};

export default function RehabPlanPage() {
  const { planId } = useParams<{ planId?: string }>();
  const [searchParams] = useSearchParams();
  const navigate = useNavigate();
  const queryClient = useQueryClient();
  const { enqueueSnackbar } = useSnackbar();

  // Получаем patientId и courseId из query параметров (как в ClinicalPage)
  // Валидируем, что это реальные UUID, а не плейсхолдеры
  const patientIdParam = searchParams.get('patientId');
  const courseIdParam = searchParams.get('courseId');
  
  // Проверяем, что это валидные UUID (не плейсхолдеры типа <ID>)
  const isValidUUID = (str: string | null): boolean => {
    if (!str) return false;
    // UUID формат: 8-4-4-4-12 символов (hex)
    const uuidRegex = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i;
    return uuidRegex.test(str) && !str.includes('<') && !str.includes('>');
  };
  
  const patientId = isValidUUID(patientIdParam) ? patientIdParam : undefined;
  const courseId = isValidUUID(courseIdParam) ? courseIdParam : undefined;

  const [planFormOpen, setPlanFormOpen] = useState(false);
  const [goalFormOpen, setGoalFormOpen] = useState(false);
  const [editingPlan, setEditingPlan] = useState<RehabPlanDto | null>(null);
  const [editingGoal, setEditingGoal] = useState<RehabGoalDto | null>(null);
  const [selectedPlan, setSelectedPlan] = useState<RehabPlanDto | null>(null);

  // Загрузка плана
  const { data: plan, isLoading: planLoading } = useQuery({
    queryKey: ['rehabPlan', planId],
    queryFn: () => rehabPlansService.getById(planId!),
    enabled: !!planId,
  });

  // Загрузка списка планов (если нет конкретного planId)
  const { data: plansList, isLoading: plansListLoading, error: plansListError } = useQuery({
    queryKey: ['rehabPlans', patientId, courseId],
    queryFn: () => {
      if (courseId) {
        return rehabPlansService.getByCourseId(courseId).then(plan => plan ? [plan] : []);
      }
      if (patientId) {
        return rehabPlansService.getByPatientId(patientId);
      }
      // Если нет фильтров, возвращаем пустой массив
      return Promise.resolve([]);
    },
    enabled: !planId && !!(patientId || courseId), // Загружаем список только если есть фильтры и нет конкретного плана
  });

  // Загрузка циклов
  const { data: cycles, isLoading: cyclesLoading } = useQuery({
    queryKey: ['rehabCycles', patientId, courseId],
    queryFn: () => rehabCyclesService.getAll(patientId, courseId),
    enabled: !!(patientId || courseId),
  });

  // Группировка целей по статусу
  const goalsByStatus = useMemo(() => {
    if (!plan) return { todo: [], inProgress: [], completed: [] };

    const todo: RehabGoalDto[] = [];
    const inProgress: RehabGoalDto[] = [];
    const completed: RehabGoalDto[] = [];

    plan.goals.forEach((goal) => {
      if (goal.isAchieved) {
        completed.push(goal);
      } else if (goal.currentValue !== undefined && goal.currentValue !== null) {
        inProgress.push(goal);
      } else {
        todo.push(goal);
      }
    });

    return { todo, inProgress, completed };
  }, [plan]);

  const handleCreatePlan = async (data: any) => {
    try {
      const newPlan = await rehabPlansService.create(data);
      queryClient.invalidateQueries({ queryKey: ['rehabPlans'] });
      setPlanFormOpen(false);
      
      // Сохраняем параметры при навигации
      const params = new URLSearchParams();
      if (patientId) params.set('patientId', patientId);
      if (courseId) params.set('courseId', courseId);
      const queryString = params.toString();
      navigate(`/rehab-plan/${newPlan.id}${queryString ? `?${queryString}` : ''}`);
      enqueueSnackbar('План реабилитации создан', { variant: 'success' });
    } catch (error: any) {
      enqueueSnackbar(error.response?.data?.message || 'Ошибка при создании плана', { variant: 'error' });
    }
  };

  const handleUpdatePlan = async (planId: string, data: any) => {
    try {
      await rehabPlansService.update(planId, data);
      queryClient.invalidateQueries({ queryKey: ['rehabPlan', planId] });
      setPlanFormOpen(false);
      setEditingPlan(null);
      enqueueSnackbar('План реабилитации обновлен', { variant: 'success' });
    } catch (error: any) {
      enqueueSnackbar(error.response?.data?.message || 'Ошибка при обновлении плана', { variant: 'error' });
    }
  };

  const handleAddGoal = async (planId: string, goalData: any) => {
    try {
      await rehabPlansService.addGoal(planId, goalData);
      queryClient.invalidateQueries({ queryKey: ['rehabPlan', planId] });
      setGoalFormOpen(false);
      enqueueSnackbar('Цель добавлена', { variant: 'success' });
    } catch (error: any) {
      enqueueSnackbar(error.response?.data?.message || 'Ошибка при добавлении цели', { variant: 'error' });
    }
  };

  const handleUpdateGoal = async (planId: string, goalId: string, goalData: any) => {
    try {
      await rehabPlansService.updateGoal(planId, goalId, goalData);
      queryClient.invalidateQueries({ queryKey: ['rehabPlan', planId] });
      setGoalFormOpen(false);
      setEditingGoal(null);
      enqueueSnackbar('Цель обновлена', { variant: 'success' });
    } catch (error: any) {
      enqueueSnackbar(error.response?.data?.message || 'Ошибка при обновлении цели', { variant: 'error' });
    }
  };

  const handleDeleteGoal = async (planId: string, goalId: string) => {
    try {
      await rehabPlansService.deleteGoal(planId, goalId);
      queryClient.invalidateQueries({ queryKey: ['rehabPlan', planId] });
      enqueueSnackbar('Цель удалена', { variant: 'success' });
    } catch (error: any) {
      enqueueSnackbar(error.response?.data?.message || 'Ошибка при удалении цели', { variant: 'error' });
    }
  };

  const handleGoalDrop = async (goal: RehabGoalDto, newStatus: 'todo' | 'inProgress' | 'completed') => {
    if (!plan) return;

    const updateData: any = {};
    if (newStatus === 'completed') {
      updateData.isAchieved = true;
      updateData.achievedDate = new Date().toISOString();
    } else if (newStatus === 'inProgress' && goal.currentValue === undefined) {
      updateData.currentValue = goal.initialValue;
    }

    try {
      await rehabPlansService.updateGoal(plan.id, goal.id, updateData);
      queryClient.invalidateQueries({ queryKey: ['rehabPlan', plan.id] });
      enqueueSnackbar('Статус цели обновлен', { variant: 'success' });
    } catch (error: any) {
      enqueueSnackbar(error.response?.data?.message || 'Ошибка при обновлении статуса цели', { variant: 'error' });
    }
  };

  if (planLoading || cyclesLoading || plansListLoading) return <LoadingSpinner />;

  if (!plan && planId) {
    return (
      <Box sx={{ p: 3 }}>
        <Alert severity="error">План реабилитации не найден</Alert>
      </Box>
    );
  }

  // Показываем список планов, если нет конкретного плана
  if (!plan && !planId) {
    return (
      <Box sx={{ p: 3 }}>
        <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', mb: 3 }}>
          <Typography variant="h4">Планы реабилитации</Typography>
          <Button
            variant="contained"
            startIcon={<AddIcon />}
            onClick={() => {
              if (!courseId && !patientId) {
                enqueueSnackbar('Для создания плана реабилитации необходимо открыть страницу из карточки пациента или указать курс реабилитации', { 
                  variant: 'warning',
                  autoHideDuration: 5000 
                });
                return;
              }
              setPlanFormOpen(true);
            }}
            disabled={!courseId && !patientId}
          >
            Создать план реабилитации
          </Button>
        </Box>

        {plansListError && (
          <Alert severity="error" sx={{ mb: 2 }}>
            Ошибка загрузки планов: {plansListError instanceof Error ? plansListError.message : 'Неизвестная ошибка'}
          </Alert>
        )}

        {!patientId && !courseId ? (
          <Alert severity="info">
            <Typography variant="body1" gutterBottom>
              Для просмотра планов реабилитации:
            </Typography>
            <Typography variant="body2" component="ul" sx={{ mt: 1, pl: 2 }}>
              <li>Откройте страницу из карточки пациента (вкладка "План реабилитации")</li>
              <li>Или укажите параметры в URL: <code>?patientId=...&courseId=...</code></li>
            </Typography>
          </Alert>
        ) : plansListLoading ? (
          <LoadingSpinner />
        ) : (plansList && plansList.length > 0) ? (
          <Grid container spacing={2}>
            {plansList.map((planItem) => (
              <Grid item xs={12} md={6} lg={4} key={planItem.id}>
                <Card
                  sx={{
                    cursor: 'pointer',
                    '&:hover': {
                      boxShadow: 4,
                    },
                  }}
                  onClick={() => {
                    const params = new URLSearchParams();
                    if (patientId) params.set('patientId', patientId);
                    if (courseId) params.set('courseId', courseId);
                    const queryString = params.toString();
                    navigate(`/rehab-plan/${planItem.id}${queryString ? `?${queryString}` : ''}`);
                  }}
                >
                  <CardContent>
                    <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'start', mb: 2 }}>
                      <Typography variant="h6" gutterBottom>
                        План реабилитации
                      </Typography>
                      <Chip
                        label={
                          planItem.status === RehabPlanStatus.Active
                            ? 'Активен'
                            : planItem.status === RehabPlanStatus.Completed
                            ? 'Завершен'
                            : 'Отменен'
                        }
                        color={
                          planItem.status === RehabPlanStatus.Active
                            ? 'success'
                            : planItem.status === RehabPlanStatus.Completed
                            ? 'default'
                            : 'error'
                        }
                        size="small"
                      />
                    </Box>
                    <Typography variant="body2" color="text.secondary" gutterBottom>
                      Начало: {new Date(planItem.startDate).toLocaleDateString('ru-RU')}
                    </Typography>
                    {planItem.plannedEndDate && (
                      <Typography variant="body2" color="text.secondary" gutterBottom>
                        Планируемое окончание: {new Date(planItem.plannedEndDate).toLocaleDateString('ru-RU')}
                      </Typography>
                    )}
                    <Typography variant="body2" color="text.secondary" gutterBottom>
                      Целей: {planItem.goals?.length || 0}
                    </Typography>
                    {planItem.effectivenessPercentage !== undefined && planItem.effectivenessPercentage !== null && (
                      <Typography variant="body2" color="primary" sx={{ mt: 1 }}>
                        Эффективность: {planItem.effectivenessPercentage.toFixed(1)}%
                      </Typography>
                    )}
                  </CardContent>
                </Card>
              </Grid>
            ))}
          </Grid>
        ) : (
          <Alert severity="info">
            Планы реабилитации не найдены. Создайте новый план, используя кнопку выше.
          </Alert>
        )}

        {/* Форма создания плана */}
        <RehabPlanForm
          open={planFormOpen}
          onClose={() => {
            setPlanFormOpen(false);
            setEditingPlan(null);
          }}
          onSubmit={handleCreatePlan}
          initialData={undefined}
          rehabilitationCourseId={courseId}
          patientId={patientId}
        />
      </Box>
    );
  }

  const isReadOnly = plan?.status === RehabPlanStatus.Completed || plan?.status === RehabPlanStatus.Cancelled;

  return (
    <DndProvider backend={HTML5Backend}>
      <Box sx={{ p: 3 }}>
        {/* Заголовок и действия */}
        <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', mb: 3 }}>
          <Box>
            <Typography variant="h4" gutterBottom>
              План реабилитации
            </Typography>
            {plan && (
              <Box sx={{ display: 'flex', gap: 1, mt: 1 }}>
                <Chip
                  label={
                    plan.status === RehabPlanStatus.Active
                      ? 'Активен'
                      : plan.status === RehabPlanStatus.Completed
                      ? 'Завершен'
                      : 'Отменен'
                  }
                  color={
                    plan.status === RehabPlanStatus.Active
                      ? 'success'
                      : plan.status === RehabPlanStatus.Completed
                      ? 'default'
                      : 'error'
                  }
                  size="small"
                />
                <Chip label={`${plan.goals.length} целей`} size="small" variant="outlined" />
                {plan.effectivenessPercentage !== undefined && plan.effectivenessPercentage !== null && (
                  <Chip
                    label={`Эффективность: ${plan.effectivenessPercentage.toFixed(1)}%`}
                    size="small"
                    color="primary"
                  />
                )}
              </Box>
            )}
          </Box>
          {plan && !isReadOnly && (
            <Box>
              <Button
                variant="outlined"
                startIcon={<EditIcon />}
                onClick={() => {
                  setEditingPlan(plan);
                  setPlanFormOpen(true);
                }}
                sx={{ mr: 1 }}
              >
                Редактировать план
              </Button>
              <Button
                variant="contained"
                startIcon={<AddIcon />}
                onClick={() => {
                  setEditingGoal(null);
                  setGoalFormOpen(true);
                }}
              >
                Добавить цель
              </Button>
            </Box>
          )}
        </Box>

        {/* Информация о плане */}
        {plan && (
          <Card sx={{ mb: 3 }}>
            <CardContent>
              <Grid container spacing={2}>
                <Grid item xs={12} md={6}>
                  <Typography variant="body2" color="text.secondary">
                    Начало: {new Date(plan.startDate).toLocaleDateString('ru-RU')}
                  </Typography>
                  {plan.plannedEndDate && (
                    <Typography variant="body2" color="text.secondary">
                      Планируемое окончание: {new Date(plan.plannedEndDate).toLocaleDateString('ru-RU')}
                    </Typography>
                  )}
                  {plan.endDate && (
                    <Typography variant="body2" color="text.secondary">
                      Окончание: {new Date(plan.endDate).toLocaleDateString('ru-RU')}
                    </Typography>
                  )}
                </Grid>
                <Grid item xs={12} md={6}>
                  {plan.prognosis && (
                    <Typography variant="body2" color="text.secondary">
                      Прогноз: {plan.prognosis}
                    </Typography>
                  )}
                </Grid>
              </Grid>
            </CardContent>
          </Card>
        )}

        {/* Drag & Drop зоны для целей */}
        {plan && (
          <Grid container spacing={3}>
            <Grid item xs={12} md={4}>
              <GoalDropZone
                title="К выполнению"
                goals={goalsByStatus.todo}
                onDrop={(goal) => handleGoalDrop(goal, 'todo')}
                onEdit={(goal) => {
                  setEditingGoal(goal);
                  setGoalFormOpen(true);
                }}
                onDelete={(goalId) => handleDeleteGoal(plan.id, goalId)}
                isReadOnly={isReadOnly}
                color="primary"
              />
            </Grid>
            <Grid item xs={12} md={4}>
              <GoalDropZone
                title="В процессе"
                goals={goalsByStatus.inProgress}
                onDrop={(goal) => handleGoalDrop(goal, 'inProgress')}
                onEdit={(goal) => {
                  setEditingGoal(goal);
                  setGoalFormOpen(true);
                }}
                onDelete={(goalId) => handleDeleteGoal(plan.id, goalId)}
                isReadOnly={isReadOnly}
                color="warning"
              />
            </Grid>
            <Grid item xs={12} md={4}>
              <GoalDropZone
                title="Достигнуто"
                goals={goalsByStatus.completed}
                onDrop={(goal) => handleGoalDrop(goal, 'completed')}
                onEdit={(goal) => {
                  setEditingGoal(goal);
                  setGoalFormOpen(true);
                }}
                onDelete={(goalId) => handleDeleteGoal(plan.id, goalId)}
                isReadOnly={isReadOnly}
                color="success"
              />
            </Grid>
          </Grid>
        )}

        {/* Форма создания/редактирования плана */}
        <RehabPlanForm
          open={planFormOpen}
          onClose={() => {
            setPlanFormOpen(false);
            setEditingPlan(null);
          }}
          onSubmit={editingPlan ? (data) => handleUpdatePlan(editingPlan.id, data) : handleCreatePlan}
          initialData={editingPlan || undefined}
          rehabilitationCourseId={courseId}
          patientId={patientId}
        />

        {/* Форма создания/редактирования цели */}
        {plan && (
          <RehabGoalForm
            open={goalFormOpen}
            onClose={() => {
              setGoalFormOpen(false);
              setEditingGoal(null);
            }}
            onSubmit={
              editingGoal
                ? (data) => handleUpdateGoal(plan.id, editingGoal.id, data)
                : (data) => handleAddGoal(plan.id, data)
            }
            initialData={editingGoal || undefined}
            encounterId={plan.encounterId}
            patientId={patientId}
          />
        )}
      </Box>
    </DndProvider>
  );
}

