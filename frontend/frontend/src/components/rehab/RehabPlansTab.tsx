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
  Dialog,
  DialogTitle,
  DialogContent,
  DialogActions,
  Alert,
  Divider,
} from '@mui/material';
import AddIcon from '@mui/icons-material/Add';
import EditIcon from '@mui/icons-material/Edit';
import DeleteIcon from '@mui/icons-material/Delete';
import CheckCircleIcon from '@mui/icons-material/CheckCircle';
import AssignmentIcon from '@mui/icons-material/Assignment';
import OpenInNewIcon from '@mui/icons-material/OpenInNew';
import { useQuery, useQueryClient } from '@tanstack/react-query';
import { useNavigate } from 'react-router-dom';
import { rehabPlansService } from '@/services/rehabPlans.service';
import { RehabPlanDto, RehabPlanStatus } from '@/types/rehab';
import { RehabPlanForm } from './RehabPlanForm';
import { RehabGoalsList } from './RehabGoalsList';
import { RehabPlanEffectivenessCard } from './RehabPlanEffectivenessCard';
import { LoadingSpinner } from '@/components/common/LoadingSpinner';

interface RehabPlansTabProps {
  patientId: string;
  rehabilitationCourseId?: string;
  encounterId?: string;
}

export const RehabPlansTab: React.FC<RehabPlansTabProps> = ({
  patientId,
  rehabilitationCourseId,
  encounterId,
}) => {
  const queryClient = useQueryClient();
  const navigate = useNavigate();
  const [planFormOpen, setPlanFormOpen] = useState(false);
  const [editingPlan, setEditingPlan] = useState<RehabPlanDto | null>(null);
  const [selectedPlan, setSelectedPlan] = useState<RehabPlanDto | null>(null);
  const [closeConfirmOpen, setCloseConfirmOpen] = useState(false);
  const [planToClose, setPlanToClose] = useState<RehabPlanDto | null>(null);

  const { data: plans, isLoading, error } = useQuery({
    queryKey: ['rehabPlans', patientId, rehabilitationCourseId],
    queryFn: () => {
      if (rehabilitationCourseId) {
        return rehabPlansService.getByCourseId(rehabilitationCourseId).then((plan) => (plan ? [plan] : []));
      }
      return rehabPlansService.getByPatientId(patientId);
    },
  });

  const handleCreatePlan = async (data: any) => {
    await rehabPlansService.create(data);
    queryClient.invalidateQueries({ queryKey: ['rehabPlans', patientId, rehabilitationCourseId] });
    setPlanFormOpen(false);
  };

  const handleUpdatePlan = async (planId: string, data: any) => {
    await rehabPlansService.update(planId, data);
    queryClient.invalidateQueries({ queryKey: ['rehabPlans', patientId, rehabilitationCourseId] });
    setPlanFormOpen(false);
    setEditingPlan(null);
  };

  const handleClosePlan = async () => {
    if (planToClose) {
      await rehabPlansService.close(planToClose.id);
      queryClient.invalidateQueries({ queryKey: ['rehabPlans', patientId, rehabilitationCourseId] });
      setCloseConfirmOpen(false);
      setPlanToClose(null);
    }
  };

  const handleAddGoal = async (planId: string, goalData: any) => {
    await rehabPlansService.addGoal(planId, goalData);
    queryClient.invalidateQueries({ queryKey: ['rehabPlans', patientId, rehabilitationCourseId] });
  };

  const handleUpdateGoal = async (planId: string, goalId: string, goalData: any) => {
    await rehabPlansService.updateGoal(planId, goalId, goalData);
    queryClient.invalidateQueries({ queryKey: ['rehabPlans', patientId, rehabilitationCourseId] });
  };

  const handleDeleteGoal = async (planId: string, goalId: string) => {
    await rehabPlansService.deleteGoal(planId, goalId);
    queryClient.invalidateQueries({ queryKey: ['rehabPlans', patientId, rehabilitationCourseId] });
  };

  if (isLoading) return <LoadingSpinner />;
  if (error) return <Alert severity="error">Ошибка загрузки планов реабилитации</Alert>;

  const activePlans = plans?.filter((p) => p.status === RehabPlanStatus.Active) || [];
  const completedPlans = plans?.filter((p) => p.status === RehabPlanStatus.Completed) || [];
  const cancelledPlans = plans?.filter((p) => p.status === RehabPlanStatus.Cancelled) || [];

  return (
    <Box>
      <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', mb: 3 }}>
        <Typography variant="h6">Планы реабилитации</Typography>
        <Button
          variant="contained"
          startIcon={<AddIcon />}
          onClick={() => {
            // Переход на страницу создания плана с параметрами
            const params = new URLSearchParams();
            if (patientId) params.set('patientId', patientId);
            if (rehabilitationCourseId) params.set('courseId', rehabilitationCourseId);
            navigate(`/rehab-plan?${params.toString()}`);
          }}
        >
          Создать план
        </Button>
      </Box>

      {plans && plans.length === 0 ? (
        <Alert severity="info">
          {rehabilitationCourseId
            ? 'План реабилитации для этого курса не создан'
            : 'Планы реабилитации не созданы'}
        </Alert>
      ) : (
        <Grid container spacing={3}>
          {/* Активные планы */}
          {activePlans.map((plan) => (
            <Grid item xs={12} key={plan.id}>
              <Card>
                <CardContent>
                  <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'flex-start', mb: 2 }}>
                    <Box>
                      <Typography variant="h6" gutterBottom>
                        План реабилитации
                      </Typography>
                      <Box sx={{ display: 'flex', gap: 1, mb: 1 }}>
                        <Chip
                          label={plan.status === RehabPlanStatus.Active ? 'Активен' : 'Завершен'}
                          color={plan.status === RehabPlanStatus.Active ? 'success' : 'default'}
                          size="small"
                        />
                        <Chip
                          label={`${plan.goals.length} целей`}
                          size="small"
                          variant="outlined"
                        />
                      </Box>
                      <Typography variant="body2" color="text.secondary">
                        Начало: {new Date(plan.startDate).toLocaleDateString('ru-RU')}
                      </Typography>
                      {plan.plannedEndDate && (
                        <Typography variant="body2" color="text.secondary">
                          Планируемое окончание: {new Date(plan.plannedEndDate).toLocaleDateString('ru-RU')}
                        </Typography>
                      )}
                      {plan.prognosis && (
                        <Typography variant="body2" color="text.secondary" sx={{ mt: 1 }}>
                          Прогноз: {plan.prognosis}
                        </Typography>
                      )}
                    </Box>
                    <Box>
                      <IconButton
                        size="small"
                        onClick={() => {
                          setEditingPlan(plan);
                          setPlanFormOpen(true);
                        }}
                      >
                        <EditIcon fontSize="small" />
                      </IconButton>
                      <IconButton
                        size="small"
                        onClick={() => {
                          setPlanToClose(plan);
                          setCloseConfirmOpen(true);
                        }}
                        color="success"
                      >
                        <CheckCircleIcon fontSize="small" />
                      </IconButton>
                    </Box>
                  </Box>

                  <Divider sx={{ my: 2 }} />

                  <RehabGoalsList
                    goals={plan.goals}
                    planStatus={plan.status}
                    onAddGoal={(goalData) => handleAddGoal(plan.id, goalData)}
                    onUpdateGoal={(goalId, goalData) => handleUpdateGoal(plan.id, goalId, goalData)}
                    onDeleteGoal={(goalId) => handleDeleteGoal(plan.id, goalId)}
                  />
                </CardContent>
              </Card>
            </Grid>
          ))}

          {/* Завершенные планы */}
          {completedPlans.map((plan) => (
            <Grid item xs={12} md={6} key={plan.id}>
              <Card>
                <CardContent>
                  <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'flex-start', mb: 2 }}>
                    <Box>
                      <Typography variant="h6" gutterBottom>
                        План реабилитации (Завершен)
                      </Typography>
                      <Chip label="Завершен" color="default" size="small" />
                    </Box>
                    <IconButton
                      size="small"
                      onClick={() => setSelectedPlan(plan)}
                    >
                      <AssignmentIcon fontSize="small" />
                    </IconButton>
                  </Box>

                  {plan.effectivenessPercentage !== null && (
                    <RehabPlanEffectivenessCard plan={plan} />
                  )}

                  <Typography variant="body2" color="text.secondary" sx={{ mt: 2 }}>
                    Начало: {new Date(plan.startDate).toLocaleDateString('ru-RU')}
                  </Typography>
                  {plan.endDate && (
                    <Typography variant="body2" color="text.secondary">
                      Окончание: {new Date(plan.endDate).toLocaleDateString('ru-RU')}
                    </Typography>
                  )}
                </CardContent>
              </Card>
            </Grid>
          ))}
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
        rehabilitationCourseId={rehabilitationCourseId}
        encounterId={encounterId}
        patientId={patientId}
      />

      {/* Диалог подтверждения закрытия плана */}
      <Dialog open={closeConfirmOpen} onClose={() => setCloseConfirmOpen(false)}>
        <DialogTitle>Закрыть план реабилитации?</DialogTitle>
        <DialogContent>
          <Typography>
            При закрытии плана будет рассчитана эффективность реабилитации на основе достигнутых целей.
            Это действие нельзя отменить.
          </Typography>
        </DialogContent>
        <DialogActions>
          <Button onClick={() => setCloseConfirmOpen(false)}>Отмена</Button>
          <Button onClick={handleClosePlan} variant="contained" color="success">
            Закрыть план
          </Button>
        </DialogActions>
      </Dialog>

      {/* Диалог просмотра завершенного плана */}
      {selectedPlan && (
        <Dialog
          open={!!selectedPlan}
          onClose={() => setSelectedPlan(null)}
          maxWidth="lg"
          fullWidth
        >
          <DialogTitle>План реабилитации (Завершен)</DialogTitle>
          <DialogContent>
            <RehabPlanEffectivenessCard plan={selectedPlan} />
            <Box sx={{ mt: 3 }}>
              <RehabGoalsList
                goals={selectedPlan.goals}
                planStatus={selectedPlan.status}
                onAddGoal={async () => {}}
                onUpdateGoal={async () => {}}
                onDeleteGoal={async () => {}}
              />
            </Box>
          </DialogContent>
          <DialogActions>
            <Button onClick={() => setSelectedPlan(null)}>Закрыть</Button>
          </DialogActions>
        </Dialog>
      )}
    </Box>
  );
};



