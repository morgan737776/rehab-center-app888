import { api } from '../api'
import type { PatientClinicalContextDto } from '../../types/clinical.types'

const BASE_URL = '/patients'

export const patientContextService = {
  /**
   * Получить агрегированный клинический контекст пациента
   */
  async getClinicalContext(patientId: string): Promise<PatientClinicalContextDto> {
    const response = await api.get<PatientClinicalContextDto>(`${BASE_URL}/${patientId}/clinical-context`)
    return response.data
  },
}

