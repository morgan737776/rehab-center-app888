import { api } from '../api'
import type {
  ClinicalOrder,
  CreateClinicalOrderDto,
  UpdateClinicalOrderDto,
  CancelClinicalOrderDto
} from '../../types/clinical.types'

const BASE_URL = '/clinical/clinicalorders'

export const clinicalOrdersService = {
  /**
   * Создать новое клиническое назначение
   */
  async create(dto: CreateClinicalOrderDto): Promise<ClinicalOrder> {
    const response = await api.post<ClinicalOrder>(BASE_URL, dto)
    return response.data
  },

  /**
   * Получить клиническое назначение по ID
   */
  async getById(id: string): Promise<ClinicalOrder> {
    const response = await api.get<ClinicalOrder>(`${BASE_URL}/${id}`)
    return response.data
  },

  /**
   * Получить все назначения для случая обслуживания
   */
  async getByEncounterId(encounterId: string): Promise<ClinicalOrder[]> {
    const response = await api.get<ClinicalOrder[]>(`${BASE_URL}/encounter/${encounterId}`)
    return response.data
  },

  /**
   * Получить активные назначения для пациента
   */
  async getActiveByPatientId(patientId: string): Promise<ClinicalOrder[]> {
    const response = await api.get<ClinicalOrder[]>(`${BASE_URL}/patient/${patientId}/active`)
    return response.data
  },

  /**
   * Обновить клиническое назначение
   */
  async update(id: string, dto: UpdateClinicalOrderDto): Promise<ClinicalOrder> {
    const response = await api.put<ClinicalOrder>(`${BASE_URL}/${id}`, dto)
    return response.data
  },

  /**
   * Отменить клиническое назначение
   */
  async cancel(id: string, reason: string, cancelledByStaffId: string): Promise<{ success: boolean; message: string }> {
    const dto: CancelClinicalOrderDto = {
      orderId: id,
      reason,
      cancelledByStaffId
    }
    const response = await api.post<{ success: boolean; message: string }>(`${BASE_URL}/${id}/cancel`, dto)
    return response.data
  }
}

