import { api } from '../api'
import type { LoadValidationResult, ProposedRehabSession } from '../../types/rehab.types'

const BASE_URL = '/rehab/load-validation'

export const loadValidationService = {
  /**
   * Валидировать дневную нагрузку для пациента
   */
  async validateDailyLoad(
    patientId: string,
    date: string,
    proposedSessions: ProposedRehabSession[]
  ): Promise<LoadValidationResult> {
    const response = await api.post<LoadValidationResult>(
      `${BASE_URL}/validate-daily`,
      {
        patientId,
        date,
        proposedSessions,
      }
    )
    return response.data
  },
}

