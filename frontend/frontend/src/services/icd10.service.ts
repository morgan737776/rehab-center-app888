import { api } from './api'

export interface ICD10CodeDto {
  id: string
  code: string
  description: string
}

export const icd10Service = {
  async search(query?: string, limit: number = 20): Promise<ICD10CodeDto[]> {
    const response = await api.get<ICD10CodeDto[]>('/icd10/search', {
      params: { query, limit },
    })
    return response.data
  },

  async getById(id: string): Promise<ICD10CodeDto> {
    const response = await api.get<ICD10CodeDto>(`/icd10/${id}`)
    return response.data
  },
}


