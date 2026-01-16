import { api } from '../api'
import type {
  EncounterDiagnosis,
  CreateEncounterDiagnosisDto,
  UpdateEncounterDiagnosisDto
} from '../../types/clinical.types'

const BASE_URL = '/clinical/encounterdiagnoses'

export const encounterDiagnosesService = {
  /**
   * Создать диагноз для случая обслуживания
   */
  async create(dto: CreateEncounterDiagnosisDto): Promise<EncounterDiagnosis> {
    const response = await api.post<EncounterDiagnosis>(BASE_URL, dto)
    return response.data
  },

  /**
   * Получить диагноз по ID
   */
  async getById(id: string): Promise<EncounterDiagnosis> {
    const response = await api.get<EncounterDiagnosis>(`${BASE_URL}/${id}`)
    return response.data
  },

  /**
   * Получить все диагнозы для случая обслуживания
   */
  async getByEncounterId(encounterId: string): Promise<EncounterDiagnosis[]> {
    const response = await api.get<EncounterDiagnosis[]>(`${BASE_URL}/encounter/${encounterId}`)
    return response.data
  },

  /**
   * Обновить диагноз
   */
  async update(id: string, dto: UpdateEncounterDiagnosisDto): Promise<EncounterDiagnosis> {
    const response = await api.put<EncounterDiagnosis>(`${BASE_URL}/${id}`, dto)
    return response.data
  },

  /**
   * Удалить диагноз
   */
  async delete(id: string): Promise<{ success: boolean; message: string }> {
    const response = await api.delete<{ success: boolean; message: string }>(`${BASE_URL}/${id}`)
    return response.data
  },

  /**
   * Установить основной диагноз
   */
  async setPrimary(id: string): Promise<EncounterDiagnosis> {
    const response = await api.post<EncounterDiagnosis>(`${BASE_URL}/${id}/set-primary`)
    return response.data
  }
}

