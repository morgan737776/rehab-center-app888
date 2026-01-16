import { api } from './api'

export enum ResourceType {
  Staff = 1,
  Room = 2,
  Equipment = 3,
}

export enum ResourceAvailabilityStatus {
  Available = 1,
  Busy = 2,
  Maintenance = 3,
  Unavailable = 4,
  Reserved = 5,
}

export interface ResourceScheduleDto {
  resourceId: string
  resourceName: string
  resourceType: ResourceType
  availabilityStatus: ResourceAvailabilityStatus
  location?: string
  appointments: ResourceAppointmentDto[]
  loadStatistics?: ResourceLoadStatisticsDto
}

export interface ResourceAppointmentDto {
  appointmentId: string
  patientId: string
  patientName: string
  serviceId: string
  serviceName: string
  staffId: string
  staffName: string
  scheduledDateTime: string
  endDateTime: string
  durationMinutes: number
  status: string
  notes?: string
  otherResources: ResourceInfoDto[]
}

export interface ResourceInfoDto {
  resourceId: string
  resourceName: string
  resourceType: ResourceType
  role: string
}

export interface ResourceLoadStatisticsDto {
  date: string
  totalSlots: number
  bookedSlots: number
  availableSlots: number
  occupancyPercentage: number
  totalBookedTime: string
  totalAvailableTime: string
}

export interface ResourceCalendarDto {
  date: string
  resources: ResourceScheduleDto[]
  statistics: ResourceCalendarStatisticsDto
}

export interface ResourceCalendarStatisticsDto {
  totalResources: number
  availableResources: number
  busyResources: number
  maintenanceResources: number
  totalAppointments: number
  averageOccupancy: number
}

export interface ResourceAvailabilityDto {
  resourceId: string
  resourceName: string
  resourceType: ResourceType
  currentStatus: ResourceAvailabilityStatus
  isAvailable: boolean
  unavailabilityReason?: string
  conflicts: ConflictAppointmentDto[]
  availableSlots: AvailableSlotDto[]
}

export interface ConflictAppointmentDto {
  appointmentId: string
  startTime: string
  endTime: string
  patientName: string
  serviceName: string
  status: string
}

export interface AvailableSlotDto {
  startTime: string
  endTime: string
  durationMinutes: number
  priority: string
  reason?: string
}

export interface CheckResourceAvailabilityRequestDto {
  resourceIds: string[]
  startTime: string
  endTime: string
  excludeAppointmentId?: string
}

export interface ResourceAvailabilityResponseDto {
  resources: ResourceAvailabilityDto[]
  allAvailable: boolean
  unavailableResourceNames: string[]
}

export interface ResourceAllocationRequestDto {
  serviceId: string
  preferredDateTime: string
  durationMinutes: number
  requiredResourceTypes: ResourceType[]
  preferredResourceIds?: string[]
  excludedResourceIds?: string[]
  searchRangeDays?: number
  maxSuggestions?: number
}

export interface AllocatedResourceDto {
  resourceId: string
  resourceName: string
  resourceType: ResourceType
  role: string
  startTime: string
  endTime: string
  priority: number
}

export interface ResourceAllocationResultDto {
  recommendedDateTime: string
  allocatedResources: AllocatedResourceDto[]
  qualityScore: number
  reasons: string[]
  alternatives: ResourceAllocationResultDto[]
}

export const resourcesScheduleService = {
  /**
   * Получить календарь ресурсов на указанную дату
   */
  async getResourceCalendar(
    date: Date,
    resourceTypes?: ResourceType[]
  ): Promise<ResourceCalendarDto> {
    try {
      const params: any = {
        date: date.toISOString(),
      }
      if (resourceTypes && resourceTypes.length > 0) {
        params.resourceTypes = resourceTypes.join(',')
      }
      
      const response = await api.get<ResourceCalendarDto>('/resources-schedule/calendar', { params })
      return response.data
    } catch (error: any) {
      if (error?.response?.status === 401) {
        throw new Error('Требуется авторизация. Пожалуйста, войдите в систему.')
      }
      if (error?.response?.status === 404) {
        // Endpoint не найден - возможно контроллер не зарегистрирован или API не перезапущен
        throw new Error('Endpoint не найден. Убедитесь, что API перезапущен и контроллер зарегистрирован.')
      }
      if (error?.response?.status === 500) {
        throw new Error(`Ошибка сервера: ${error?.response?.data?.message || 'Внутренняя ошибка сервера'}`)
      }
      throw error
    }
  },

  /**
   * Получить расписание конкретного ресурса
   */
  async getResourceSchedule(
    resourceId: string,
    startDate: Date,
    endDate: Date
  ): Promise<ResourceScheduleDto> {
    const response = await api.get<ResourceScheduleDto>(
      `/resources-schedule/resource/${resourceId}`,
      {
        params: {
          startDate: startDate.toISOString(),
          endDate: endDate.toISOString(),
        },
      }
    )
    return response.data
  },

  /**
   * Проверить доступность ресурсов
   */
  async checkResourceAvailability(
    request: CheckResourceAvailabilityRequestDto
  ): Promise<ResourceAvailabilityResponseDto> {
    const response = await api.post<ResourceAvailabilityResponseDto>(
      '/resources-schedule/check-availability',
      request
    )
    return response.data
  },

  /**
   * Оптимизировать назначение ресурсов
   */
  async optimizeResourceAllocation(
    request: ResourceAllocationRequestDto
  ): Promise<ResourceAllocationResultDto> {
    const response = await api.post<ResourceAllocationResultDto>(
      '/resources-schedule/optimize-allocation',
      request
    )
    return response.data
  },

  /**
   * Найти альтернативные ресурсы
   */
  async findAlternativeResources(
    serviceId: string,
    dateTime: Date,
    excludedResourceIds?: string[]
  ): Promise<ResourceInfoDto[]> {
    const response = await api.get<ResourceInfoDto[]>('/resources-schedule/alternatives', {
      params: {
        serviceId,
        dateTime: dateTime.toISOString(),
        excludedResourceIds: excludedResourceIds?.join(','),
      },
    })
    return response.data
  },

  /**
   * Получить статистику загрузки ресурса
   */
  async getResourceLoadStatistics(
    resourceId: string,
    date: Date
  ): Promise<ResourceLoadStatisticsDto> {
    const response = await api.get<ResourceLoadStatisticsDto>(
      `/resources-schedule/resource/${resourceId}/statistics`,
      {
        params: {
          date: date.toISOString(),
        },
      }
    )
    return response.data
  },
}
