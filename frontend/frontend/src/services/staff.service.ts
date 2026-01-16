import { api } from './api'

export interface StaffRoomDto {
  id: string
  roomId: string
  roomName: string
  roomNumber?: string
  isPrimary: boolean
  assignedDate: string
}

export interface StaffEquipmentDto {
  id: string
  equipmentId: string
  equipmentName: string
  equipmentModel?: string
  isResponsible: boolean
  assignedDate: string
}

export interface StaffDto {
  id: string
  fullName: string
  firstName: string
  lastName: string
  middleName?: string
  position: string
  specialization?: string
  email?: string
  phone: string
  isActive: boolean
  excludeFromSchedule?: boolean
  hireDate: string
  terminationDate?: string
  userEmail?: string
  upcomingAbsences?: number
  appointmentsCount?: number
  rooms?: StaffRoomDto[]
  equipment?: StaffEquipmentDto[]
}

export interface StaffDetailDto extends StaffDto {
  dateOfBirth: string
  age: number
  gender: number
  address?: string
  qualifications?: string
  medicalLicense?: string
  licenseExpiryDate?: string
  certificatesJson?: string
  workScheduleJson?: string
  userId?: string
  absences: AbsenceDto[]
  upcomingAppointments: AppointmentDto[]
  totalAppointments: number
  completedProcedures: number
}

export interface AbsenceDto {
  id: string
  startDate: string
  endDate: string
  absenceType: string
  reason?: string
  isApproved: boolean
}

export interface AppointmentDto {
  id: string
  scheduledDateTime: string
  patientName: string
  serviceName: string
  status: string
}

export interface CreateStaffDto {
  firstName: string
  lastName: string
  middleName?: string
  dateOfBirth: string
  gender: number
  phone: string
  email?: string
  address?: string
  position: string
  specialization?: string
  qualifications?: string
  medicalLicense?: string
  licenseExpiryDate?: string
  certificatesJson?: string
  hireDate?: string
  workScheduleJson?: string
  excludeFromSchedule?: boolean
  roomIds?: string[]
  equipmentIds?: string[]
  primaryRoomId?: string
}

export const staffService = {
  async getAll(position?: string, isActive?: boolean, excludeAdmins?: boolean, excludeFromSchedule?: boolean): Promise<StaffDto[]> {
    try {
      const params: Record<string, any> = {}
      if (position) params.position = position
      if (isActive !== undefined) params.isActive = isActive
      if (excludeAdmins !== undefined) params.excludeAdmins = excludeAdmins
      if (excludeFromSchedule !== undefined) params.excludeFromSchedule = excludeFromSchedule
      // Увеличиваем размер страницы, чтобы получить всех сотрудников
      params.pageSize = 1000 // Большой размер страницы для получения всех сотрудников
      params.page = 1
      // Добавляем timestamp для предотвращения кэширования
      params._t = Date.now()
      
      const response = await api.get<unknown>('/staff', {
        params,
        headers: {
          'Cache-Control': 'no-cache, no-store, must-revalidate',
          'Pragma': 'no-cache',
          'Expires': '0'
        }
      })
      const data = (response as any).data
      if (Array.isArray(data)) return data as StaffDto[]
      if (data && Array.isArray((data as any).data)) return (data as any).data as StaffDto[]
      if (data && Array.isArray((data as any).items)) return (data as any).items as StaffDto[]
      return []
    } catch (error: any) {
      if (error?.response?.status === 404 || error?.response?.status === 500) {
        return []
      }
      throw error
    }
  },

  async getById(id: string): Promise<StaffDetailDto> {
    // Пробуем получить детальные данные
    try {
      const response = await api.get<StaffDetailDto>(`/staff/${id}/details`)
      return response.data
    } catch (error: any) {
      // Если endpoint /details не доступен, используем базовый
      if (error?.response?.status === 404) {
        const response = await api.get<StaffDetailDto>(`/staff/${id}`)
        return response.data
      }
      throw error
    }
  },

  async create(data: CreateStaffDto): Promise<StaffDto> {
    const response = await api.post<StaffDto>('/staff', data)
    return response.data
  },

  async update(id: string, data: Partial<CreateStaffDto>): Promise<StaffDto> {
    const response = await api.put<StaffDto>(`/staff/${id}`, data)
    return response.data
  },

  async delete(id: string): Promise<void> {
    await api.delete(`/staff/${id}`)
  },

  async getAbsences(id: string, startDate?: string, endDate?: string): Promise<AbsenceDto[]> {
    const response = await api.get<AbsenceDto[]>(`/staff/${id}/absences`, {
      params: { startDate, endDate },
    })
    return response.data
  },

  async addAbsence(id: string, data: Omit<AbsenceDto, 'id'>): Promise<AbsenceDto> {
    const response = await api.post<AbsenceDto>(`/staff/${id}/absences`, data)
    return response.data
  },

  async getSchedule(id: string, startDate: string, endDate: string): Promise<AppointmentDto[]> {
    const response = await api.get<AppointmentDto[]>(`/staff/schedule/${id}`, {
      params: { startDate, endDate },
    })
    return response.data
  },
}
