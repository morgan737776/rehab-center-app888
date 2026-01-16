import { api } from './api'

export interface RoomDto {
  id: string
  name: string
  number?: string
  description?: string
  floor?: string
  building?: string
  location?: string
  capacity: number
  area?: number
  isActive: boolean
  availabilityStatus: number
  primaryStaffId?: string
  primaryStaffName?: string
  staff: RoomStaffDto[]
  equipment: RoomEquipmentDto[]
  totalAppointments: number
  upcomingAppointments: number
}

export interface RoomStaffDto {
  staffId: string
  staffName: string
  position?: string
  isPrimary: boolean
  assignedDate: string
}

export interface RoomEquipmentDto {
  equipmentId: string
  equipmentName: string
  model?: string
  isPermanent: boolean
  installedDate: string
}

export interface CreateRoomDto {
  name: string
  number?: string
  description?: string
  floor?: string
  building?: string
  location?: string
  capacity: number
  area?: number
  primaryStaffId?: string
  staffIds?: string[]
  equipmentIds?: string[]
}

export interface UpdateRoomDto {
  name: string
  number?: string
  description?: string
  floor?: string
  building?: string
  location?: string
  capacity: number
  area?: number
  isActive: boolean
  availabilityStatus: number
  primaryStaffId?: string
}

export interface AssignStaffToRoomDto {
  isPrimary?: boolean
  notes?: string
}

export interface InstallEquipmentDto {
  isPermanent?: boolean
  notes?: string
}

class RoomsService {
  private baseUrl = '/rooms'

  async getAll(params?: {
    isActive?: boolean
    availabilityStatus?: number
    staffId?: string
  }): Promise<RoomDto[]> {
    // Добавляем timestamp для предотвращения кэширования
    const response = await api.get<RoomDto[]>(this.baseUrl, { 
      params: {
        ...params,
        _t: Date.now() // Добавляем timestamp для предотвращения кэширования
      },
      headers: {
        'Cache-Control': 'no-cache, no-store, must-revalidate',
        'Pragma': 'no-cache',
        'Expires': '0'
      }
    })
    return response.data
  }

  async getById(id: string): Promise<RoomDto> {
    const response = await api.get<RoomDto>(`${this.baseUrl}/${id}`)
    return response.data
  }

  async create(dto: CreateRoomDto): Promise<{ id: string; message: string }> {
    const response = await api.post<{ id: string; message: string }>(this.baseUrl, dto)
    return response.data
  }

  async update(id: string, dto: UpdateRoomDto): Promise<{ id: string; message: string }> {
    const response = await api.put<{ id: string; message: string }>(`${this.baseUrl}/${id}`, dto)
    return response.data
  }

  async delete(id: string): Promise<void> {
    await api.delete(`${this.baseUrl}/${id}`)
  }

  async assignStaff(roomId: string, staffId: string, dto?: AssignStaffToRoomDto): Promise<void> {
    try {
      console.log('[roomsService] Назначение сотрудника кабинету', { 
        roomId, 
        staffId, 
        dto,
        url: `${this.baseUrl}/${roomId}/staff/${staffId}`
      })
      
      // Убеждаемся, что dto не undefined
      const requestBody = dto || { isPrimary: false }
      
      const response = await api.post(`${this.baseUrl}/${roomId}/staff/${staffId}`, requestBody, {
        headers: {
          'Content-Type': 'application/json'
        }
      })
      
      console.log('[roomsService] Ответ сервера:', response.data)
      return response.data
    } catch (error: any) {
      console.error('[roomsService] Ошибка при назначении сотрудника:', error)
      console.error('[roomsService] Детали ошибки:', {
        status: error?.response?.status,
        statusText: error?.response?.statusText,
        data: error?.response?.data,
        message: error?.message,
        url: error?.config?.url,
        method: error?.config?.method
      })
      throw error
    }
  }

  async unassignStaff(roomId: string, staffId: string): Promise<void> {
    await api.delete(`${this.baseUrl}/${roomId}/staff/${staffId}`)
  }

  async installEquipment(roomId: string, equipmentId: string, dto?: InstallEquipmentDto): Promise<void> {
    await api.post(`${this.baseUrl}/${roomId}/equipment/${equipmentId}`, dto)
  }

  async removeEquipment(roomId: string, equipmentId: string): Promise<void> {
    await api.delete(`${this.baseUrl}/${roomId}/equipment/${equipmentId}`)
  }
}

export const roomsService = new RoomsService()

