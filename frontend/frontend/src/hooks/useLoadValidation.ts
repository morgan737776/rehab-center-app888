import { useMutation } from '@tanstack/react-query'
import { loadValidationService } from '../services/rehab/loadValidation.service'
import type { ProposedRehabSession } from '../types/rehab.types'
import { useSnackbar } from 'notistack'

/**
 * ⭐ РАСЧЕТ НАГРУЗКИ (Workload Balancing v4.1)
 * Hook для валидации нагрузки реабилитации
 */
export const useLoadValidation = () => {
  const { enqueueSnackbar } = useSnackbar()

  const validateMutation = useMutation({
    mutationFn: async ({
      patientId,
      date,
      proposedSessions,
    }: {
      patientId: string
      date: string
      proposedSessions: ProposedRehabSession[]
    }) => {
      return await loadValidationService.validateDailyLoad(patientId, date, proposedSessions)
    },
    onError: (error: any) => {
      enqueueSnackbar(
        error.response?.data?.error || 'Ошибка при валидации нагрузки',
        { variant: 'error' }
      )
    },
  })

  return {
    validate: validateMutation.mutateAsync,
    isValidating: validateMutation.isPending,
    validationResult: validateMutation.data,
    reset: validateMutation.reset,
  }
}

