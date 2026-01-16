import { api } from '../api'
import type {
  Encounter,
  CreateEncounterDto,
  UpdateEncounterDto
} from '../../types/clinical.types'

const BASE_URL = '/clinical/encounters'

export const encountersService = {
  /**
   * Создать новый случай обслуживания
   */
  async create(dto: CreateEncounterDto): Promise<Encounter> {
    const response = await api.post<Encounter>(BASE_URL, dto)
    return response.data
  },

  /**
   * Получить случай обслуживания по ID
   */
  async getById(id: string): Promise<Encounter> {
    const response = await api.get<Encounter>(`${BASE_URL}/${id}`)
    return response.data
  },

  /**
   * Получить все случаи обслуживания для пациента
   */
  async getByPatientId(patientId: string): Promise<Encounter[]> {
    const response = await api.get<Encounter[]>(`${BASE_URL}/patient/${patientId}`)
    return response.data
  },

  /**
   * Получить все случаи обслуживания (с опциональными фильтрами)
   */
  async getAll(filters?: {
    patientId?: string
    staffId?: string
    status?: number
    limit?: number
  }): Promise<Encounter[]> {
    const params = new URLSearchParams()
    if (filters?.patientId) params.append('patientId', filters.patientId)
    if (filters?.staffId) params.append('staffId', filters.staffId)
    if (filters?.status !== undefined) params.append('status', filters.status.toString())
    if (filters?.limit) params.append('limit', filters.limit.toString())
    
    const response = await api.get<Encounter[]>(BASE_URL + (params.toString() ? `?${params.toString()}` : ''))
    return response.data
  },

  /**
   * Получить активные случаи обслуживания для врача
   */
  async getActiveByStaffId(staffId: string): Promise<Encounter[]> {
    const response = await api.get<Encounter[]>(`${BASE_URL}/staff/${staffId}/active`)
    return response.data
  },

  /**
   * Обновить случай обслуживания
   */
  async update(id: string, dto: UpdateEncounterDto): Promise<Encounter> {
    const response = await api.put<Encounter>(`${BASE_URL}/${id}`, dto)
    return response.data
  },

  /**
   * Начать случай обслуживания
   */
  async start(id: string): Promise<Encounter> {
    const response = await api.post<Encounter>(`${BASE_URL}/${id}/start`)
    return response.data
  },

  /**
   * Завершить случай обслуживания
   */
  async complete(id: string, endTime?: string): Promise<Encounter> {
    const params = endTime ? { endTime } : {}
    const response = await api.post<Encounter>(`${BASE_URL}/${id}/complete`, null, { params })
    return response.data
  },

  /**
   * Подписать случай обслуживания
   */
  async sign(id: string): Promise<Encounter> {
    const response = await api.post<Encounter>(`${BASE_URL}/${id}/sign`)
    return response.data
  },

  /**
   * Отменить случай обслуживания
   */
  async cancel(id: string, reason: string): Promise<{ success: boolean; message: string }> {
    const response = await api.post<{ success: boolean; message: string }>(`${BASE_URL}/${id}/cancel`, reason)
    return response.data
  }
}

