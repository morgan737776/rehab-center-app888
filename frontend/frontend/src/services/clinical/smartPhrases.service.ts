import { api } from '../api'
import type {
  SmartPhraseDto,
  CreateSmartPhraseDto,
  UpdateSmartPhraseDto,
} from '../../types/clinical.types'

const BASE_URL = '/smart-phrases'

export const smartPhrasesService = {
  /**
   * Получить все умные фразы (глобальные и личные)
   */
  async getAll(category?: string): Promise<SmartPhraseDto[]> {
    const params = category ? { category } : {}
    const response = await api.get<SmartPhraseDto[]>(BASE_URL, { params })
    return response.data
  },

  /**
   * Получить умную фразу по ID
   */
  async getById(id: string): Promise<SmartPhraseDto> {
    const response = await api.get<SmartPhraseDto>(`${BASE_URL}/${id}`)
    return response.data
  },

  /**
   * Создать новую умную фразу
   */
  async create(dto: CreateSmartPhraseDto): Promise<SmartPhraseDto> {
    const response = await api.post<SmartPhraseDto>(BASE_URL, dto)
    return response.data
  },

  /**
   * Обновить умную фразу
   */
  async update(id: string, dto: UpdateSmartPhraseDto): Promise<SmartPhraseDto> {
    const response = await api.put<SmartPhraseDto>(`${BASE_URL}/${id}`, dto)
    return response.data
  },

  /**
   * Удалить умную фразу
   */
  async delete(id: string): Promise<void> {
    await api.delete(`${BASE_URL}/${id}`)
  },

  /**
   * Увеличить счетчик использования фразы
   */
  async incrementUsage(id: string): Promise<SmartPhraseDto> {
    const response = await api.post<SmartPhraseDto>(`${BASE_URL}/${id}/use`)
    return response.data
  },
}

