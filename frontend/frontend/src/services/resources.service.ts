import { api } from './api'

export interface ResourceDto {
  id: string
  name: string
  type: string
  capacity: number
  status: string
  location?: string
  description?: string
  isActive: boolean
  occupiedCount?: number
  availableCount?: number
}

export interface CreateResourceDto {
  name: string
  type: string
  capacity: number
  status: string
  location?: string
  description?: string
}

export const resourcesService = {
  async getAll(type?: string, status?: string, isActive?: boolean): Promise<ResourceDto[]> {
    try {
      const response = await api.get<unknown>('/resources', {
        params: { type, status, isActive },
      })
      const data = (response as any).data
      if (Array.isArray(data)) return data as ResourceDto[]
      if (data && Array.isArray((data as any).items)) return (data as any).items as ResourceDto[]
      return []
    } catch (error: any) {
      if (error?.response?.status === 404 || error?.response?.status === 500) {
        return []
      }
      throw error
    }
  },

  async getById(id: string): Promise<ResourceDto> {
    const response = await api.get<ResourceDto>(`/resources/${id}`)
    return response.data
  },

  async create(data: CreateResourceDto): Promise<ResourceDto> {
    const response = await api.post<ResourceDto>('/resources', data)
    return response.data
  },

  async update(id: string, data: Partial<CreateResourceDto>): Promise<ResourceDto> {
    const response = await api.put<ResourceDto>(`/resources/${id}`, data)
    return response.data
  },

  async delete(id: string): Promise<void> {
    await api.delete(`/resources/${id}`)
  },
}


