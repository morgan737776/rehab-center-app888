import { api } from './api'

export enum ServiceCategory {
  Consultation = 1,
  Procedure = 2,
  Diagnostics = 3,
  Rehab = 4,
}

export enum ServiceType {
  Medical = 1,
  Social = 2,
}

export interface ServiceDto {
  id: string
  code?: string
  name: string
  category: string
  categoryValue?: number
  description?: string
  durationMinutes: number
  requiredQualification?: string
  price?: number
  color?: string
  serviceType?: string
  serviceTypeValue?: number
  isPaid?: boolean
  isActive: boolean
}

export interface CreateServiceDto {
  code?: string
  name: string
  category: ServiceCategory
  description?: string
  durationMinutes: number
  requiredQualification?: string
  price?: number
  color?: string
  serviceType?: ServiceType
  isPaid?: boolean
}

export interface StaffServiceDto {
  serviceId: string
  code?: string
  name: string
  category: string
  categoryValue?: number
  durationMinutes: number
  price?: number
  color?: string
  isActive: boolean
  assignedDate: string
}

export const servicesService = {
  async getAll(): Promise<ServiceDto[]> {
    try {
      const response = await api.get<unknown>('/services')
      const data = (response as any).data
      if (Array.isArray(data)) return data as ServiceDto[]
      if (data && Array.isArray((data as any).items)) return (data as any).items as ServiceDto[]
      return []
    } catch (error: any) {
      if (error?.response?.status === 404 || error?.response?.status === 500) {
        return []
      }
      throw error
    }
  },

  async getById(id: string): Promise<ServiceDto> {
    const response = await api.get<ServiceDto>(`/services/${id}`)
    return response.data
  },

  async create(data: CreateServiceDto): Promise<ServiceDto> {
    const response = await api.post<ServiceDto>('/services', data)
    return response.data
  },

  async update(id: string, data: Partial<CreateServiceDto>): Promise<ServiceDto> {
    const response = await api.put<ServiceDto>(`/services/${id}`, data)
    return response.data
  },

  async delete(id: string): Promise<void> {
    await api.delete(`/services/${id}`)
  },

  async getByStaff(staffId: string, isActive?: boolean): Promise<StaffServiceDto[]> {
    const params = new URLSearchParams()
    if (isActive !== undefined) {
      params.append('isActive', isActive.toString())
    }
    const response = await api.get<StaffServiceDto[]>(`/services/by-staff/${staffId}?${params.toString()}`)
    return response.data
  },

  async assignServicesToStaff(staffId: string, serviceIds: string[], isActive?: boolean): Promise<void> {
    await api.post(`/services/staff/${staffId}/services`, {
      serviceIds,
      isActive,
    })
  },

  async unassignServiceFromStaff(staffId: string, serviceId: string): Promise<void> {
    await api.delete(`/services/staff/${staffId}/services/${serviceId}`)
  },

  async getCategories(): Promise<Array<{ value: number; name: string; displayName: string }>> {
    const response = await api.get('/services/categories')
    return response.data
  },
}

