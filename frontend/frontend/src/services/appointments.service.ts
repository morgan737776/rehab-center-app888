import { api } from './api'

export interface AppointmentResourceDto {
  resourceId: string
  resourceName: string
  resourceType: number
  role: string
  startTime?: string
  endTime?: string
}

export interface AppointmentStaffDto {
  staffId: string
  staffName: string
  role: string // Primary, Secondary, Assistant, Observer
  isPrimary: boolean
  notes?: string
}

export interface AppointmentDto {
  id: string
  patientId: string
  patientName: string
  staffId: string // Для обратной совместимости - основной сотрудник
  staffName: string // Для обратной совместимости - имя основного сотрудника
  staffMembers?: AppointmentStaffDto[] // Множественные сотрудники
  serviceId: string
  serviceName: string
  resourceId?: string
  resourceName?: string
  resources?: AppointmentResourceDto[] // Множественные ресурсы
  scheduledDateTime: string
  endTime: string
  durationMinutes: number
  status: string
  formType: number
  notes?: string
  // Повторяющиеся назначения (RRULE)
  recurrenceRule?: string // RRULE строка
  recurrenceEndDate?: string // Дата окончания повторений
  recurrenceCount?: number // Количество повторений
  parentAppointmentId?: string // ID родительского назначения
}

export interface AppointmentResourceRequestDto {
  resourceId: string
  role?: string // Primary, Secondary, Optional
  startTime?: string
  endTime?: string
  notes?: string
}

export interface AppointmentStaffRequestDto {
  staffId: string
  role?: string // Primary, Secondary, Assistant, Observer
  isPrimary?: boolean
  notes?: string
}

export interface CreateAppointmentDto {
  patientId: string
  courseId?: string
  serviceId: string
  staffId: string // Для обратной совместимости - основной сотрудник
  staffMembers?: AppointmentStaffRequestDto[] // Множественные сотрудники
  resourceId?: string
  roomId?: string // Кабинет для назначения
  equipmentIds?: string[] // Список ID оборудования
  formType: number
  scheduledDateTime: string
  durationMinutes: number
  notes?: string
  locationAddress?: string
  locationLatitude?: number
  locationLongitude?: number
  mobileBrigadeId?: string
}

export interface CreateAppointmentWithResourcesDto {
  patientId: string
  courseId?: string
  serviceId: string
  staffId: string // Для обратной совместимости - основной сотрудник
  staffMembers?: AppointmentStaffRequestDto[] // Множественные сотрудники
  primaryResourceId?: string
  resources: AppointmentResourceRequestDto[]
  formType: number
  scheduledDateTime: string
  durationMinutes: number
  notes?: string
  locationAddress?: string
  locationLatitude?: number
  locationLongitude?: number
  mobileBrigadeId?: string
  autoOptimizeResources?: boolean
  preferredResourceIds?: string[]
  // Повторяющиеся назначения (RRULE)
  recurrenceRule?: string // RRULE строка
  recurrenceEndDate?: string // Дата окончания повторений
  recurrenceCount?: number // Количество повторений
}

export interface ConflictCheckDto {
  staffConflicts: Array<{
    id: string
    scheduledDateTime: string
    patientName: string
    durationMinutes: number
  }>
  resourceConflicts: Array<{
    id: string
    scheduledDateTime: string
    patientName: string
    durationMinutes: number
  }>
}

export interface SuggestedSlot {
  dateTime: string
  staffId: string
  priority: 'high' | 'medium' | 'low'
  reason: string
}

export const appointmentsService = {
  async getAll(startDate?: Date, endDate?: Date): Promise<AppointmentDto[]> {
    // Получаем все данные с пагинацией
    const allAppointments: AppointmentDto[] = []
    let page = 1
    const pageSize = 1000 // Уменьшаем размер страницы для стабильности
    let hasMore = true

    while (hasMore) {
      const response = await api.get<unknown>('/appointments', {
        params: {
          startDate: startDate?.toISOString(),
          endDate: endDate?.toISOString(),
          page,
          pageSize,
        },
      })
      
      const responseData = (response as any).data
      let appointments: AppointmentDto[] = []
      
      // Обрабатываем разные форматы ответа
      if (Array.isArray(responseData)) {
        appointments = responseData as AppointmentDto[]
      } else if (responseData && Array.isArray(responseData.data)) {
        appointments = responseData.data as AppointmentDto[]
        // Проверяем, есть ли еще страницы
        const totalPages = responseData.totalPages || 1
        hasMore = page < totalPages
      } else if (responseData && Array.isArray(responseData.items)) {
        appointments = responseData.items as AppointmentDto[]
        const totalPages = responseData.totalPages || 1
        hasMore = page < totalPages
      } else {
        hasMore = false
      }

      allAppointments.push(...appointments)
      
      // Если получили меньше чем pageSize, значит это последняя страница
      if (appointments.length < pageSize) {
        hasMore = false
      } else {
        page++
      }
    }

    return allAppointments
  },

  async getById(id: string): Promise<AppointmentDto> {
    const response = await api.get<AppointmentDto>(`/appointments/${id}`)
    return response.data
  },

  async create(data: CreateAppointmentDto): Promise<AppointmentDto> {
    const response = await api.post<AppointmentDto>('/appointments', data)
    return response.data
  },

  async createWithResources(data: CreateAppointmentWithResourcesDto): Promise<AppointmentDto> {
    const response = await api.post<AppointmentDto>('/appointments/with-resources', data)
    return response.data
  },

  async update(id: string, data: Partial<CreateAppointmentDto>): Promise<AppointmentDto> {
    const response = await api.put<AppointmentDto>(`/appointments/${id}`, data)
    return response.data
  },

  async cancel(id: string, reason?: string): Promise<void> {
    await api.post(`/appointments/${id}/cancel`, { reason })
  },

  async delete(id: string): Promise<void> {
    await api.delete(`/appointments/${id}`)
  },

  async checkConflicts(
    staffId: string,
    scheduledDateTime: string,
    durationMinutes: number,
    resourceId?: string,
    excludeAppointmentId?: string
  ): Promise<ConflictCheckDto> {
    const response = await api.get<ConflictCheckDto>('/appointments/conflicts', {
      params: {
        staffId,
        scheduledDateTime,
        durationMinutes,
        resourceId,
        excludeAppointmentId,
      },
    })
    return response.data
  },

  async suggestSlots(
    options: {
      staffId?: string
      serviceId?: string
      preferredDate?: Date
      durationMinutes?: number
      daysAhead?: number
      maxSuggestions?: number
    }
  ): Promise<SuggestedSlot[]> {
    const response = await api.get<SuggestedSlot[]>('/appointments/suggest-slots', {
      params: {
        staffId: options.staffId,
        serviceId: options.serviceId,
        preferredDate: options.preferredDate?.toISOString(),
        durationMinutes: options.durationMinutes || 30,
        daysAhead: options.daysAhead || 7,
        maxSuggestions: options.maxSuggestions || 10,
      },
    })
    return response.data
  },

  async getHistory(id: string): Promise<any[]> {
    const response = await api.get<any[]>(`/appointments/${id}/history`)
    return response.data
  },
}
