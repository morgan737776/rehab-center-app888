import React, { useState } from 'react';
import {
  Box,
  Typography,
  Button,
  Table,
  TableBody,
  TableCell,
  TableContainer,
  TableHead,
  TableRow,
  Paper,
  Chip,
  IconButton,
  LinearProgress,
  Tooltip,
  Alert,
} from '@mui/material';
import AddIcon from '@mui/icons-material/Add';
import EditIcon from '@mui/icons-material/Edit';
import DeleteIcon from '@mui/icons-material/Delete';
import CheckCircleIcon from '@mui/icons-material/CheckCircle';
import { RehabGoalDto, GoalType, RehabPlanStatus } from '@/types/rehab';
import { RehabGoalForm } from './RehabGoalForm';

interface RehabGoalsListProps {
  goals: RehabGoalDto[];
  planStatus: RehabPlanStatus;
  onAddGoal: (goal: any) => Promise<void>;
  onUpdateGoal: (goalId: string, goal: any) => Promise<void>;
  onDeleteGoal: (goalId: string) => Promise<void>;
  loading?: boolean;
}

export const RehabGoalsList: React.FC<RehabGoalsListProps> = ({
  goals,
  planStatus,
  onAddGoal,
  onUpdateGoal,
  onDeleteGoal,
  loading = false,
}) => {
  const [goalFormOpen, setGoalFormOpen] = useState(false);
  const [editingGoal, setEditingGoal] = useState<RehabGoalDto | null>(null);

  const handleEdit = (goal: RehabGoalDto) => {
    setEditingGoal(goal);
    setGoalFormOpen(true);
  };

  const handleAdd = () => {
    setEditingGoal(null);
    setGoalFormOpen(true);
  };

  const handleClose = () => {
    setGoalFormOpen(false);
    setEditingGoal(null);
  };

  const getProgress = (goal: RehabGoalDto): number => {
    if (goal.currentValue === undefined || goal.currentValue === null) return 0;
    const range = goal.targetValue - goal.initialValue;
    if (range === 0) return 100;
    const progress = ((goal.currentValue - goal.initialValue) / range) * 100;
    return Math.max(0, Math.min(100, progress));
  };

  const getStatusColor = (goal: RehabGoalDto): 'success' | 'warning' | 'default' => {
    if (goal.isAchieved) return 'success';
    if (goal.currentValue !== undefined && goal.currentValue !== null) return 'warning';
    return 'default';
  };

  const isReadOnly = planStatus === RehabPlanStatus.Completed || planStatus === RehabPlanStatus.Cancelled;

  return (
    <Box>
      <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', mb: 2 }}>
        <Typography variant="h6">Цели реабилитации ({goals.length})</Typography>
        {!isReadOnly && (
          <Button
            variant="contained"
            startIcon={<AddIcon />}
            onClick={handleAdd}
            size="small"
          >
            Добавить цель
          </Button>
        )}
      </Box>

      {goals.length === 0 ? (
        <Alert severity="info">Цели реабилитации не добавлены</Alert>
      ) : (
        <TableContainer component={Paper}>
          <Table>
            <TableHead>
              <TableRow>
                <TableCell>МКФ код</TableCell>
                <TableCell>Описание</TableCell>
                <TableCell>Тип</TableCell>
                <TableCell>Начальное</TableCell>
                <TableCell>Целевое</TableCell>
                <TableCell>Текущее</TableCell>
                <TableCell>Прогресс</TableCell>
                <TableCell>Статус</TableCell>
                <TableCell>Срок</TableCell>
                {!isReadOnly && <TableCell>Действия</TableCell>}
              </TableRow>
            </TableHead>
            <TableBody>
              {goals.map((goal) => {
                const progress = getProgress(goal);
                return (
                  <TableRow key={goal.id}>
                    <TableCell>
                      <Typography variant="body2" fontWeight="bold">
                        {goal.icfCode}
                      </Typography>
                      <Typography variant="caption" color="text.secondary">
                        {goal.icfCategory}
                      </Typography>
                    </TableCell>
                    <TableCell>
                      <Typography variant="body2">{goal.icfDescription}</Typography>
                      {goal.description && (
                        <Typography variant="caption" color="text.secondary">
                          {goal.description}
                        </Typography>
                      )}
                    </TableCell>
                    <TableCell>
                      <Chip
                        label={goal.type === GoalType.ShortTerm ? 'Краткосрочная' : 'Долгосрочная'}
                        size="small"
                        color={goal.type === GoalType.ShortTerm ? 'primary' : 'secondary'}
                      />
                    </TableCell>
                    <TableCell>{goal.initialValue}</TableCell>
                    <TableCell>{goal.targetValue}</TableCell>
                    <TableCell>
                      {goal.currentValue !== undefined && goal.currentValue !== null ? (
                        goal.currentValue
                      ) : (
                        <Typography variant="caption" color="text.secondary">
                          Не оценено
                        </Typography>
                      )}
                    </TableCell>
                    <TableCell>
                      <Box sx={{ display: 'flex', alignItems: 'center', gap: 1, minWidth: 100 }}>
                        <LinearProgress
                          variant="determinate"
                          value={progress}
                          sx={{ flexGrow: 1, height: 8, borderRadius: 1 }}
                          color={goal.isAchieved ? 'success' : 'primary'}
                        />
                        <Typography variant="caption" sx={{ minWidth: 35 }}>
                          {Math.round(progress)}%
                        </Typography>
                      </Box>
                    </TableCell>
                    <TableCell>
                      {goal.isAchieved ? (
                        <Chip
                          icon={<CheckCircleIcon />}
                          label="Достигнута"
                          color="success"
                          size="small"
                        />
                      ) : (
                        <Chip label="В процессе" color={getStatusColor(goal)} size="small" />
                      )}
                    </TableCell>
                    <TableCell>
                      {goal.deadline ? (
                        <Typography variant="body2">
                          {new Date(goal.deadline).toLocaleDateString('ru-RU')}
                        </Typography>
                      ) : (
                        <Typography variant="caption" color="text.secondary">
                          Не указан
                        </Typography>
                      )}
                    </TableCell>
                    {!isReadOnly && (
                      <TableCell>
                        <Box sx={{ display: 'flex', gap: 1 }}>
                          <Tooltip title="Редактировать">
                            <IconButton size="small" onClick={() => handleEdit(goal)}>
                              <EditIcon fontSize="small" />
                            </IconButton>
                          </Tooltip>
                          <Tooltip title="Удалить">
                            <IconButton size="small" onClick={() => onDeleteGoal(goal.id)} color="error">
                              <DeleteIcon fontSize="small" />
                            </IconButton>
                          </Tooltip>
                        </Box>
                      </TableCell>
                    )}
                  </TableRow>
                );
              })}
            </TableBody>
          </Table>
        </TableContainer>
      )}

      <RehabGoalForm
        open={goalFormOpen}
        onClose={handleClose}
        onSubmit={editingGoal ? (data) => onUpdateGoal(editingGoal.id, data) : onAddGoal}
        initialData={editingGoal}
        loading={loading}
      />
    </Box>
  );
};



