import { api } from '../api'
import type { DiagnosisDto, AddProblemToListDto } from '../../types/clinical.types'

const BASE_URL = '/patients'

export const problemListService = {
  /**
   * Получить активный список проблем пациента (Problem List)
   */
  async getProblemList(patientId: string): Promise<DiagnosisDto[]> {
    const response = await api.get<DiagnosisDto[]>(`${BASE_URL}/${patientId}/problem-list`)
    return response.data
  },

  /**
   * Добавить проблему в список или обновить существующую
   */
  async addToProblemList(
    patientId: string,
    dto: AddProblemToListDto
  ): Promise<DiagnosisDto> {
    const response = await api.post<DiagnosisDto>(`${BASE_URL}/${patientId}/problem-list`, dto)
    return response.data
  },

  /**
   * Разрешить проблему (пометить как неактивную)
   */
  async resolveProblem(problemId: string): Promise<{ success: boolean; message: string }> {
    const response = await api.post<{ success: boolean; message: string }>(
      `${BASE_URL}/problem-list/${problemId}/resolve`
    )
    return response.data
  },
}

