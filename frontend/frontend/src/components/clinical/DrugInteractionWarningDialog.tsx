import React, { useState, useEffect } from 'react';
import {
  Dialog,
  DialogTitle,
  DialogContent,
  DialogActions,
  Button,
  Alert,
  List,
  ListItem,
  ListItemIcon,
  ListItemText,
  Typography,
  Box,
  Stack,
  Chip,
  Divider,
  Accordion,
  AccordionSummary,
  AccordionDetails,
  Checkbox,
  FormControlLabel,
} from '@mui/material';
import {
  Warning as WarningIcon,
  Error as ErrorIcon,
  Info as InfoIcon,
  CheckCircle as CheckCircleIcon,
  ExpandMore as ExpandMoreIcon,
} from '@mui/icons-material';
import type {
  DrugInteractionCheckResult,
  DrugInteractionSeverity,
} from '@/types/drugInteraction.types';
import {
  SEVERITY_LABELS,
  SEVERITY_COLORS,
} from '@/types/drugInteraction.types';

interface DrugInteractionWarningDialogProps {
  open: boolean;
  interactions: DrugInteractionCheckResult[];
  onClose: () => void;
  onConfirm: () => void;
  onCancel: () => void;
}

export const DrugInteractionWarningDialog: React.FC<DrugInteractionWarningDialogProps> = ({
  open,
  interactions,
  onClose,
  onConfirm,
  onCancel,
}) => {
  const [confirmedInteractions, setConfirmedInteractions] = useState<Set<string>>(new Set());
  const [forceConfirm, setForceConfirm] = useState(false);

  // Сброс подтверждений при изменении списка взаимодействий
  useEffect(() => {
    setConfirmedInteractions(new Set());
    setForceConfirm(false);
  }, [interactions]);

  // Группируем взаимодействия по уровню опасности
  const criticalInteractions = interactions.filter(
    (i) => i.severityLevel === DrugInteractionSeverity.Critical
  );
  const majorInteractions = interactions.filter(
    (i) => i.severityLevel === DrugInteractionSeverity.Major
  );
  const moderateInteractions = interactions.filter(
    (i) => i.severityLevel === DrugInteractionSeverity.Moderate
  );
  const minorInteractions = interactions.filter(
    (i) => i.severityLevel === DrugInteractionSeverity.Minor
  );

  // Определяем, можно ли подтвердить назначение
  const hasCriticalInteractions = criticalInteractions.length > 0;
  const canConfirm = forceConfirm || (!hasCriticalInteractions && confirmedInteractions.size === interactions.length);

  const handleToggleConfirmation = (interactionId: string) => {
    const newConfirmed = new Set(confirmedInteractions);
    if (newConfirmed.has(interactionId)) {
      newConfirmed.delete(interactionId);
    } else {
      newConfirmed.add(interactionId);
    }
    setConfirmedInteractions(newConfirmed);
  };

  const handleConfirm = () => {
    if (canConfirm) {
      onConfirm();
      onClose();
    }
  };

  const handleCancel = () => {
    onCancel();
    onClose();
  };

  const getSeverityIcon = (severity: DrugInteractionSeverity) => {
    switch (severity) {
      case DrugInteractionSeverity.Critical:
        return <ErrorIcon color="error" />;
      case DrugInteractionSeverity.Major:
        return <ErrorIcon color="error" />;
      case DrugInteractionSeverity.Moderate:
        return <WarningIcon color="warning" />;
      case DrugInteractionSeverity.Minor:
        return <InfoIcon color="info" />;
      default:
        return <InfoIcon />;
    }
  };

  const getSeverityAlert = (severity: DrugInteractionSeverity) => {
    switch (severity) {
      case DrugInteractionSeverity.Critical:
        return 'error';
      case DrugInteractionSeverity.Major:
        return 'error';
      case DrugInteractionSeverity.Moderate:
        return 'warning';
      case DrugInteractionSeverity.Minor:
        return 'info';
      default:
        return 'info';
    }
  };

  const renderInteractionItem = (interaction: DrugInteractionCheckResult, index: number) => {
    const interactionId = `${interaction.drug1Id}-${interaction.drug2Id}-${index}`;
    const isConfirmed = confirmedInteractions.has(interactionId);
    const severity = interaction.severityLevel as DrugInteractionSeverity;
    const isCritical = severity === DrugInteractionSeverity.Critical;

    return (
      <Accordion key={interactionId} defaultExpanded={isCritical}>
        <AccordionSummary expandIcon={<ExpandMoreIcon />}>
          <Stack direction="row" spacing={2} alignItems="center" sx={{ width: '100%' }}>
            <ListItemIcon sx={{ minWidth: 40 }}>
              {getSeverityIcon(severity)}
            </ListItemIcon>
            <Box sx={{ flexGrow: 1 }}>
              <Stack direction="row" spacing={1} alignItems="center">
                <Typography variant="body1" fontWeight="medium">
                  {interaction.drug1Name}
                </Typography>
                <Typography variant="body2" color="text.secondary">
                  +
                </Typography>
                <Typography variant="body1" fontWeight="medium">
                  {interaction.drug2Name}
                </Typography>
                <Chip
                  label={SEVERITY_LABELS[severity]}
                  color={SEVERITY_COLORS[severity]}
                  size="small"
                />
              </Stack>
            </Box>
            {!isCritical && (
              <FormControlLabel
                control={
                  <Checkbox
                    checked={isConfirmed}
                    onChange={() => handleToggleConfirmation(interactionId)}
                    onClick={(e) => e.stopPropagation()}
                  />
                }
                label="Подтверждено"
                onClick={(e) => e.stopPropagation()}
              />
            )}
          </Stack>
        </AccordionSummary>
        <AccordionDetails>
          <Alert severity={getSeverityAlert(severity)} sx={{ mb: 2 }}>
            <Typography variant="body2" fontWeight="medium" gutterBottom>
              {interaction.description}
            </Typography>
            {interaction.clinicalSignificance && (
              <Typography variant="caption" component="div" sx={{ mt: 1 }}>
                <strong>Клинические последствия:</strong> {interaction.clinicalSignificance}
              </Typography>
            )}
            {interaction.recommendations && (
              <Typography variant="caption" component="div" sx={{ mt: 1 }}>
                <strong>Рекомендации:</strong> {interaction.recommendations}
              </Typography>
            )}
            {interaction.requiresMonitoring && (
              <Chip
                label="Требуется мониторинг"
                size="small"
                color="warning"
                sx={{ mt: 1 }}
              />
            )}
            {interaction.canBeTakenTogetherWithAdjustment && (
              <Chip
                label="Возможно при корректировке дозировки"
                size="small"
                color="info"
                sx={{ mt: 1, ml: 1 }}
              />
            )}
            {interaction.source && (
              <Typography variant="caption" color="text.secondary" component="div" sx={{ mt: 1 }}>
                Источник: {interaction.source}
              </Typography>
            )}
          </Alert>
        </AccordionDetails>
      </Accordion>
    );
  };

  return (
    <Dialog open={open} onClose={handleCancel} maxWidth="md" fullWidth>
      <DialogTitle>
        <Stack direction="row" spacing={1} alignItems="center">
          <ErrorIcon color="error" />
          <Typography variant="h6">
            Предупреждение о лекарственных взаимодействиях
          </Typography>
        </Stack>
      </DialogTitle>

      <DialogContent>
        <Stack spacing={2}>
          {/* Общее предупреждение */}
          {hasCriticalInteractions ? (
            <Alert severity="error" icon={<ErrorIcon />}>
              <Typography variant="body1" fontWeight="medium" gutterBottom>
                Обнаружены критические взаимодействия!
              </Typography>
              <Typography variant="body2">
                Назначение этого лекарства может привести к серьезным побочным эффектам.
                Настоятельно рекомендуется отменить назначение или проконсультироваться с врачом.
              </Typography>
            </Alert>
          ) : (
            <Alert severity="warning" icon={<WarningIcon />}>
              <Typography variant="body1" fontWeight="medium" gutterBottom>
                Обнаружены потенциальные взаимодействия
              </Typography>
              <Typography variant="body2">
                При назначении этого лекарства возможно взаимодействие с уже назначенными препаратами.
                Пожалуйста, ознакомьтесь с деталями ниже.
              </Typography>
            </Alert>
          )}

          {/* Критические взаимодействия */}
          {criticalInteractions.length > 0 && (
            <Box>
              <Typography variant="subtitle1" fontWeight="bold" color="error" gutterBottom>
                Критические взаимодействия ({criticalInteractions.length})
              </Typography>
              <List>
                {criticalInteractions.map((interaction, index) =>
                  renderInteractionItem(interaction, index)
                )}
              </List>
            </Box>
          )}

          {/* Серьезные взаимодействия */}
          {majorInteractions.length > 0 && (
            <Box>
              <Typography variant="subtitle1" fontWeight="bold" color="error" gutterBottom>
                Серьезные взаимодействия ({majorInteractions.length})
              </Typography>
              <List>
                {majorInteractions.map((interaction, index) =>
                  renderInteractionItem(interaction, criticalInteractions.length + index)
                )}
              </List>
            </Box>
          )}

          {/* Умеренные взаимодействия */}
          {moderateInteractions.length > 0 && (
            <Box>
              <Typography variant="subtitle1" fontWeight="bold" color="warning.main" gutterBottom>
                Умеренные взаимодействия ({moderateInteractions.length})
              </Typography>
              <List>
                {moderateInteractions.map((interaction, index) =>
                  renderInteractionItem(
                    interaction,
                    criticalInteractions.length + majorInteractions.length + index
                  )
                )}
              </List>
            </Box>
          )}

          {/* Незначительные взаимодействия */}
          {minorInteractions.length > 0 && (
            <Box>
              <Typography variant="subtitle1" fontWeight="bold" color="info.main" gutterBottom>
                Незначительные взаимодействия ({minorInteractions.length})
              </Typography>
              <List>
                {minorInteractions.map((interaction, index) =>
                  renderInteractionItem(
                    interaction,
                    criticalInteractions.length +
                      majorInteractions.length +
                      moderateInteractions.length +
                      index
                  )
                )}
              </List>
            </Box>
          )}

          {/* Чекбокс для принудительного подтверждения (только если нет критических) */}
          {!hasCriticalInteractions && (
            <Alert severity="info">
              <FormControlLabel
                control={
                  <Checkbox
                    checked={forceConfirm}
                    onChange={(e) => setForceConfirm(e.target.checked)}
                  />
                }
                label="Я понимаю риски и подтверждаю назначение всех лекарств"
              />
            </Alert>
          )}
        </Stack>
      </DialogContent>

      <DialogActions>
        <Button onClick={handleCancel} variant="outlined" color="primary">
          Отменить назначение
        </Button>
        <Button
          onClick={handleConfirm}
          variant="contained"
          color={hasCriticalInteractions ? 'error' : 'warning'}
          disabled={!canConfirm}
          startIcon={hasCriticalInteractions ? <ErrorIcon /> : <WarningIcon />}
        >
          {hasCriticalInteractions
            ? 'Подтвердить несмотря на критические взаимодействия'
            : 'Подтвердить назначение'}
        </Button>
      </DialogActions>
    </Dialog>
  );
};

