import { api } from './api'

export enum EquipmentStatus {
  Available = 1,
  InUse = 2,
  Maintenance = 3,
  Unavailable = 4
}

export interface EquipmentDto {
  id: string
  name: string
  model?: string
  serialNumber?: string
  manufacturer?: string
  description?: string
  purchaseDate?: string
  lastMaintenanceDate?: string
  nextMaintenanceDate?: string
  warrantyExpiryDate?: string
  status: EquipmentStatus
  isActive: boolean
  location?: string
  roomId?: string
  roomName?: string
  rooms?: EquipmentRoomDto[]
  staff?: EquipmentStaffDto[]
}

export interface EquipmentRoomDto {
  roomId: string
  roomName: string
  roomNumber?: string
  isPermanent: boolean
  installedDate: string
}

export interface EquipmentStaffDto {
  staffId: string
  staffName: string
  position?: string
  isResponsible: boolean
  assignedDate: string
}

export interface CreateEquipmentDto {
  name: string
  model?: string
  serialNumber?: string
  manufacturer?: string
  description?: string
  purchaseDate?: string
  lastMaintenanceDate?: string
  nextMaintenanceDate?: string
  warrantyExpiryDate?: string
  status: EquipmentStatus
  location?: string
  roomId?: string
  roomIds?: string[]
  staffIds?: string[]
}

export interface UpdateEquipmentDto {
  name: string
  model?: string
  serialNumber?: string
  manufacturer?: string
  description?: string
  purchaseDate?: string
  lastMaintenanceDate?: string
  nextMaintenanceDate?: string
  warrantyExpiryDate?: string
  status: EquipmentStatus
  isActive: boolean
  location?: string
  roomId?: string
}

export interface AssignEquipmentToStaffDto {
  isResponsible?: boolean
  notes?: string
}

class EquipmentService {
  private baseUrl = '/equipment'

  async getAll(params?: {
    status?: EquipmentStatus
    isActive?: boolean
    roomId?: string
    staffId?: string
  }): Promise<EquipmentDto[]> {
    const response = await api.get<EquipmentDto[]>(this.baseUrl, { params })
    return response.data
  }

  async getById(id: string): Promise<EquipmentDto> {
    const response = await api.get<EquipmentDto>(`${this.baseUrl}/${id}`)
    return response.data
  }

  async create(dto: CreateEquipmentDto): Promise<{ id: string; message: string }> {
    const response = await api.post<{ id: string; message: string }>(this.baseUrl, dto)
    return response.data
  }

  async update(id: string, dto: UpdateEquipmentDto): Promise<{ id: string; message: string }> {
    const response = await api.put<{ id: string; message: string }>(`${this.baseUrl}/${id}`, dto)
    return response.data
  }

  async delete(id: string): Promise<void> {
    await api.delete(`${this.baseUrl}/${id}`)
  }

  async assignStaff(equipmentId: string, staffId: string, dto?: AssignEquipmentToStaffDto): Promise<void> {
    await api.post(`${this.baseUrl}/${equipmentId}/staff/${staffId}`, dto)
  }

  async unassignStaff(equipmentId: string, staffId: string): Promise<void> {
    await api.delete(`${this.baseUrl}/${equipmentId}/staff/${staffId}`)
  }
}

export const equipmentService = new EquipmentService()

