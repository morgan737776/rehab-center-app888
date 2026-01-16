import { api } from './api'

export interface FeatureFlag {
  id: string
  name: string
  description?: string
  isEnabled: boolean
  type: number // 0: Global, 1: User, 2: Region, 3: Role, 4: Percentage
  configuration?: string
  priority: number
  startDate?: string
  endDate?: string
  percentage?: number
  createdAt: string
  updatedAt?: string
}

export interface CreateFeatureFlagDto {
  name: string
  description?: string
  isEnabled?: boolean
  type?: number
  configuration?: string
  priority?: number
  startDate?: string
  endDate?: string
  percentage?: number
}

export interface UpdateFeatureFlagDto {
  description?: string
  isEnabled?: boolean
  type?: number
  configuration?: string
  priority?: number
  startDate?: string
  endDate?: string
  percentage?: number
}

export interface FeatureFlagCheckResponse {
  name: string
  enabled: boolean
  userId?: string
  region?: string
  roles?: string[]
}

export const featureFlagsService = {
  /**
   * Получить все Feature Flags
   */
  async getAll(): Promise<FeatureFlag[]> {
    const response = await api.get<FeatureFlag[]>('/featureflags')
    return response.data
  },

  /**
   * Получить Feature Flag по имени
   */
  async getByName(name: string): Promise<FeatureFlag> {
    const response = await api.get<FeatureFlag>(`/featureflags/${name}`)
    return response.data
  },

  /**
   * Проверить, включен ли флаг для текущего пользователя
   */
  async check(name: string): Promise<boolean> {
    try {
      const response = await api.get<FeatureFlagCheckResponse>(`/featureflags/${name}/check`)
      return response.data.enabled
    } catch (error) {
      console.error(`Error checking feature flag ${name}:`, error)
      return false
    }
  },

  /**
   * Создать новый Feature Flag
   */
  async create(dto: CreateFeatureFlagDto): Promise<FeatureFlag> {
    const response = await api.post<FeatureFlag>('/featureflags', dto)
    return response.data
  },

  /**
   * Обновить Feature Flag
   */
  async update(name: string, dto: UpdateFeatureFlagDto): Promise<FeatureFlag> {
    const response = await api.put<FeatureFlag>(`/featureflags/${name}`, dto)
    return response.data
  },

  /**
   * Включить Feature Flag
   */
  async enable(name: string): Promise<void> {
    await api.post(`/featureflags/${name}/enable`)
  },

  /**
   * Выключить Feature Flag
   */
  async disable(name: string): Promise<void> {
    await api.post(`/featureflags/${name}/disable`)
  },

  /**
   * Удалить Feature Flag (мягкое удаление)
   */
  async delete(name: string): Promise<void> {
    await api.delete(`/featureflags/${name}`)
  },

  /**
   * Получить список пользователей для которых включен флаг
   */
  async getEnabledUsers(name: string): Promise<string[]> {
    const response = await api.get<string[]>(`/featureflags/${name}/users`)
    return response.data
  },
}


