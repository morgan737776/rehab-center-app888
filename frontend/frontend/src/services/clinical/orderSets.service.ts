import { api } from '../api'
import type {
  OrderSetDto,
  CreateOrderSetDto,
  ApplyOrderSetDto,
  ApplyOrderSetResultDto
} from '../../types/clinical.types'

const BASE_URL = '/clinical/order-sets'

export const orderSetsService = {
  /**
   * Получить доступные наборы назначений
   */
  async getAvailable(
    suggestedICD10Code?: string,
    category?: string
  ): Promise<OrderSetDto[]> {
    const params = new URLSearchParams()
    if (suggestedICD10Code) params.set('suggestedICD10Code', suggestedICD10Code)
    if (category) params.set('category', category)

    const response = await api.get<OrderSetDto[]>(
      `${BASE_URL}?${params.toString()}`
    )
    return response.data
  },

  /**
   * Получить набор назначений по ID
   */
  async getById(id: string): Promise<OrderSetDto> {
    const response = await api.get<OrderSetDto>(`${BASE_URL}/${id}`)
    return response.data
  },

  /**
   * Создать новый набор назначений
   */
  async create(dto: CreateOrderSetDto): Promise<OrderSetDto> {
    const response = await api.post<OrderSetDto>(BASE_URL, dto)
    return response.data
  },

  /**
   * Применить набор назначений к Encounter
   */
  async apply(
    orderSetId: string,
    dto: ApplyOrderSetDto
  ): Promise<ApplyOrderSetResultDto> {
    const response = await api.post<ApplyOrderSetResultDto>(
      `${BASE_URL}/${orderSetId}/apply`,
      dto
    )
    return response.data
  },
}

