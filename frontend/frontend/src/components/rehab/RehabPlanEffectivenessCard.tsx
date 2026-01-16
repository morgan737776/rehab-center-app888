import React from 'react';
import { Card, CardContent, Typography, Box, LinearProgress, Chip } from '@mui/material';
import TrendingUpIcon from '@mui/icons-material/TrendingUp';
import CheckCircleIcon from '@mui/icons-material/CheckCircle';
import { RehabPlanDto } from '@/types/rehab';

interface RehabPlanEffectivenessCardProps {
  plan: RehabPlanDto;
}

export const RehabPlanEffectivenessCard: React.FC<RehabPlanEffectivenessCardProps> = ({ plan }) => {
  const effectiveness = plan.effectivenessPercentage ?? 0;
  const totalGoals = plan.goals.length;
  const achievedGoals = plan.goals.filter((g) => g.isAchieved).length;
  const inProgressGoals = plan.goals.filter(
    (g) => !g.isAchieved && g.currentValue !== undefined && g.currentValue !== null
  ).length;
  const notStartedGoals = plan.goals.filter(
    (g) => !g.isAchieved && (g.currentValue === undefined || g.currentValue === null)
  ).length;

  const getEffectivenessColor = (): 'success' | 'warning' | 'error' => {
    if (effectiveness >= 80) return 'success';
    if (effectiveness >= 50) return 'warning';
    return 'error';
  };

  const getEffectivenessLabel = (): string => {
    if (effectiveness >= 80) return 'Отлично';
    if (effectiveness >= 50) return 'Хорошо';
    if (effectiveness >= 25) return 'Удовлетворительно';
    return 'Требует внимания';
  };

  return (
    <Card>
      <CardContent>
        <Box sx={{ display: 'flex', alignItems: 'center', gap: 1, mb: 2 }}>
          <TrendingUpIcon color="primary" />
          <Typography variant="h6">Эффективность реабилитации</Typography>
        </Box>

        {plan.status === RehabPlanStatus.Completed && plan.effectivenessPercentage !== null ? (
          <>
            <Box sx={{ mb: 2 }}>
              <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', mb: 1 }}>
                <Typography variant="h4" fontWeight="bold" color={`${getEffectivenessColor()}.main`}>
                  {effectiveness.toFixed(1)}%
                </Typography>
                <Chip label={getEffectivenessLabel()} color={getEffectivenessColor()} />
              </Box>
              <LinearProgress
                variant="determinate"
                value={effectiveness}
                color={getEffectivenessColor()}
                sx={{ height: 10, borderRadius: 1 }}
              />
            </Box>

            <Box sx={{ display: 'flex', gap: 2, flexWrap: 'wrap' }}>
              <Box>
                <Typography variant="caption" color="text.secondary">
                  Всего целей
                </Typography>
                <Typography variant="h6">{totalGoals}</Typography>
              </Box>
              <Box>
                <Typography variant="caption" color="text.secondary">
                  Достигнуто
                </Typography>
                <Typography variant="h6" color="success.main">
                  {achievedGoals}
                </Typography>
              </Box>
              <Box>
                <Typography variant="caption" color="text.secondary">
                  В процессе
                </Typography>
                <Typography variant="h6" color="warning.main">
                  {inProgressGoals}
                </Typography>
              </Box>
              <Box>
                <Typography variant="caption" color="text.secondary">
                  Не начато
                </Typography>
                <Typography variant="h6" color="text.secondary">
                  {notStartedGoals}
                </Typography>
              </Box>
            </Box>
          </>
        ) : (
          <Box>
            <Typography variant="body2" color="text.secondary" gutterBottom>
              Эффективность будет рассчитана при закрытии плана
            </Typography>
            <Box sx={{ mt: 2, display: 'flex', gap: 2, flexWrap: 'wrap' }}>
              <Box>
                <Typography variant="caption" color="text.secondary">
                  Всего целей
                </Typography>
                <Typography variant="h6">{totalGoals}</Typography>
              </Box>
              <Box>
                <Typography variant="caption" color="text.secondary">
                  Достигнуто
                </Typography>
                <Typography variant="h6" color="success.main">
                  {achievedGoals}
                </Typography>
              </Box>
              <Box>
                <Typography variant="caption" color="text.secondary">
                  В процессе
                </Typography>
                <Typography variant="h6" color="warning.main">
                  {inProgressGoals}
                </Typography>
              </Box>
            </Box>
          </Box>
        )}
      </CardContent>
    </Card>
  );
};

