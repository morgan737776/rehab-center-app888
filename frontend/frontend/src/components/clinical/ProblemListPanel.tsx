import React, { useState } from 'react'
import {
  Box,
  Paper,
  Typography,
  List,
  ListItem,
  ListItemText,
  ListItemSecondaryAction,
  IconButton,
  Chip,
  Tooltip,
  Button,
  Alert,
  CircularProgress,
  Stack,
} from '@mui/material'
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query'
import { problemListService } from '@/services/clinical/problemList.service'
import type { DiagnosisDto } from '@/types/clinical.types'
import CheckCircleIcon from '@mui/icons-material/CheckCircle'
import CancelIcon from '@mui/icons-material/Cancel'
import { format, parseISO } from 'date-fns'
import { ru } from 'date-fns/locale'

interface ProblemListPanelProps {
  patientId: string
  encounterId?: string
  onSelectProblem?: (problem: DiagnosisDto) => void
  compact?: boolean
}

/**
 * ⭐ ПРОБЛЕМНЫЙ СПИСОК (Problem List Management v4.1)
 * Компонент для отображения активного списка проблем пациента
 */
export const ProblemListPanel: React.FC<ProblemListPanelProps> = ({
  patientId,
  encounterId,
  onSelectProblem,
  compact = false,
}) => {
  const queryClient = useQueryClient()
  const [selectedProblemId, setSelectedProblemId] = useState<string | null>(null)

  const { data: problems, isLoading, error } = useQuery({
    queryKey: ['patient-problem-list', patientId],
    queryFn: () => problemListService.getProblemList(patientId),
    enabled: !!patientId,
  })

  const resolveMutation = useMutation({
    mutationFn: (problemId: string) => problemListService.resolveProblem(problemId),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['patient-problem-list', patientId] })
    },
  })

  const handleSelectProblem = (problem: DiagnosisDto) => {
    setSelectedProblemId(problem.id)
    onSelectProblem?.(problem)
  }

  const handleResolveProblem = (problemId: string) => {
    if (window.confirm('Вы уверены, что хотите разрешить эту проблему?')) {
      resolveMutation.mutate(problemId)
    }
  }

  if (isLoading) {
    return (
      <Box sx={{ display: 'flex', justifyContent: 'center', p: 2 }}>
        <CircularProgress size={24} />
      </Box>
    )
  }

  if (error) {
    return (
      <Alert severity="error" sx={{ m: 2 }}>
        Ошибка загрузки списка проблем: {error instanceof Error ? error.message : 'Неизвестная ошибка'}
      </Alert>
    )
  }

  if (!problems || problems.length === 0) {
    return (
      <Paper sx={{ p: 2, m: compact ? 0 : 2 }}>
        <Typography variant={compact ? 'body2' : 'subtitle2'} color="text.secondary">
          Активные проблемы не найдены
        </Typography>
      </Paper>
    )
  }

  return (
    <Paper sx={{ p: compact ? 1 : 2, m: compact ? 0 : 2 }}>
      <Stack direction="row" justifyContent="space-between" alignItems="center" sx={{ mb: 1 }}>
        <Typography variant={compact ? 'body2' : 'subtitle1'} fontWeight="bold">
          Активные проблемы пациента
        </Typography>
        {!compact && (
          <Chip
            label={problems.length}
            size="small"
            color="primary"
            variant="outlined"
          />
        )}
      </Stack>

      <List dense={compact} sx={{ maxHeight: compact ? 200 : 400, overflow: 'auto' }}>
        {problems.map((problem) => (
          <ListItem
            key={problem.id}
            button={!!onSelectProblem}
            onClick={() => handleSelectProblem(problem)}
            selected={selectedProblemId === problem.id}
            sx={{
              borderLeft: selectedProblemId === problem.id ? 3 : 0,
              borderColor: 'primary.main',
              mb: 0.5,
              borderRadius: 1,
              '&:hover': {
                bgcolor: 'action.hover',
              },
            }}
          >
            <ListItemText
              primary={
                <Stack direction="row" spacing={1} alignItems="center">
                  <Typography variant={compact ? 'body2' : 'body1'} fontWeight="medium">
                    {problem.icd10Code}
                  </Typography>
                  {problem.isPrimary && (
                    <Chip label="Основной" size="small" color="primary" variant="outlined" />
                  )}
                </Stack>
              }
              secondary={
                <Box>
                  <Typography variant={compact ? 'caption' : 'body2'} color="text.secondary">
                    {problem.icd10Description || problem.icd10Code}
                  </Typography>
                  {!compact && (
                    <Typography variant="caption" color="text.secondary" display="block">
                      С {format(parseISO(problem.diagnosisDate), 'dd.MM.yyyy', { locale: ru })}
                    </Typography>
                  )}
                </Box>
              }
            />
            {!compact && (
              <ListItemSecondaryAction>
                <Tooltip title="Разрешить проблему">
                  <IconButton
                    edge="end"
                    size="small"
                    onClick={(e) => {
                      e.stopPropagation()
                      handleResolveProblem(problem.id)
                    }}
                    disabled={resolveMutation.isPending}
                  >
                    <CheckCircleIcon fontSize="small" color="success" />
                  </IconButton>
                </Tooltip>
              </ListItemSecondaryAction>
            )}
          </ListItem>
        ))}
      </List>

      {compact && problems.length > 3 && (
        <Button
          size="small"
          fullWidth
          onClick={() => {
            // TODO: Открыть полный список проблем
          }}
        >
          Показать все ({problems.length})
        </Button>
      )}
    </Paper>
  )
}

