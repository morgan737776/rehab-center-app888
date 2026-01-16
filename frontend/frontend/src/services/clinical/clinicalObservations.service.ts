import { api } from '../api'

const BASE_URL = '/clinical/observations'

export interface CreateClinicalObservationDto {
  encounterId: string
  category: string
  code: string
  displayName?: string
  value: string
  effectiveDateTime: string
  status?: string
  interpretation?: string
  referenceRange?: string
  metadata?: string
}

export interface ClinicalObservationDto {
  id: string
  encounterId: string
  category: string
  code: string
  displayName?: string
  value: any // JSON object
  effectiveDateTime: string
  performerId: string
  performerName?: string
  status: string
  interpretation?: string
  referenceRange?: any // JSON object
  createdAt: string
}

export const clinicalObservationsService = {
  /**
   * Создать клиническое наблюдение
   */
  async create(dto: CreateClinicalObservationDto): Promise<ClinicalObservationDto> {
    const response = await api.post<ClinicalObservationDto>(BASE_URL, dto)
    return response.data
  },

  /**
   * Получить наблюдения пациента
   */
  async getByPatientId(patientId: string): Promise<ClinicalObservationDto[]> {
    const response = await api.get<ClinicalObservationDto[]>(`${BASE_URL}/patient/${patientId}`)
    return response.data
  },
}

