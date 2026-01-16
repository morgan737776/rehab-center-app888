import { api } from './api'

export interface MobileBrigadeDto {
  id: string
  name: string
  leaderId: string
  leaderName: string
  vehicleNumber?: string
  vehicleType?: string
  teamMembersJson?: string
  isActive: boolean
  upcomingAppointments: number
  todayAppointments: number
  currentLatitude?: number
  currentLongitude?: number
  gpsTrackingEnabled?: boolean
  trackingIntervalSeconds?: number
}

export interface MobileBrigadeDetailDto extends MobileBrigadeDto {
  appointments: AppointmentDto[]
}

export interface AppointmentDto {
  id: string
  patientId: string
  patientName: string
  serviceName: string
  scheduledDateTime: string
  durationMinutes: number
  status: string
  locationAddress?: string
  locationLatitude?: number
  locationLongitude?: number
}

export interface CreateMobileBrigadeDto {
  name: string
  leaderId: string
  vehicleNumber?: string
  vehicleType?: string
  teamMembersJson?: string
}

export interface UpdateMobileBrigadeDto {
  name?: string
  leaderId?: string
  vehicleNumber?: string
  vehicleType?: string
  teamMembersJson?: string
  isActive?: boolean
  gpsTrackingEnabled?: boolean
  trackingIntervalSeconds?: number
}

export interface OptimizedRouteDto {
  brigadeId: string
  brigadeName?: string
  date: string
  totalAppointments: number
  estimatedTotalTravelTimeMinutes: number
  totalDistanceKm: number
  route: Array<{
    order: number
    id: string
    type: 'Appointment' | 'Visit'
    patientName: string
    address?: string
    scheduledTime: string
    latitude: number
    longitude: number
    estimatedTravelTimeMinutes: number
    distanceKm: number
  }>
}

class MobileBrigadesServiceError extends Error {
  constructor(message: string, public statusCode?: number, public originalError?: any) {
    super(message)
    this.name = 'MobileBrigadesServiceError'
  }
}

export const mobileBrigadesService = {
  async getAll(isActive?: boolean): Promise<MobileBrigadeDto[]> {
    try {
      const response = await api.get<MobileBrigadeDto[]>('/mobilebrigades', {
        params: { isActive },
      })
      return response.data
    } catch (error: any) {
      throw new MobileBrigadesServiceError(
        'Ошибка при получении списка бригад',
        error.response?.status,
        error
      )
    }
  },

  async getById(id: string): Promise<MobileBrigadeDetailDto> {
    try {
      const response = await api.get<MobileBrigadeDetailDto>(`/mobilebrigades/${id}`)
      return response.data
    } catch (error: any) {
      if (error.response?.status === 404) {
        throw new MobileBrigadesServiceError('Бригада не найдена', 404, error)
      }
      throw new MobileBrigadesServiceError(
        'Ошибка при получении бригады',
        error.response?.status,
        error
      )
    }
  },

  async create(data: CreateMobileBrigadeDto): Promise<MobileBrigadeDto> {
    try {
      const response = await api.post<MobileBrigadeDto>('/mobilebrigades', data)
      return response.data
    } catch (error: any) {
      const message =
        error.response?.data?.message || 'Ошибка при создании бригады'
      throw new MobileBrigadesServiceError(message, error.response?.status, error)
    }
  },

  async update(id: string, data: UpdateMobileBrigadeDto): Promise<MobileBrigadeDto> {
    try {
      const response = await api.put<MobileBrigadeDto>(`/mobilebrigades/${id}`, data)
      return response.data
    } catch (error: any) {
      const message =
        error.response?.data?.message || 'Ошибка при обновлении бригады'
      throw new MobileBrigadesServiceError(message, error.response?.status, error)
    }
  },

  async optimizeRoute(id: string, date: Date): Promise<OptimizedRouteDto> {
    try {
      // Используем формат YYYY-MM-DD для даты
      const dateStr = date.toISOString().split('T')[0]
      const response = await api.get<OptimizedRouteDto>(
        `/mobilebrigades/${id}/optimize-route`,
        {
          params: { date: dateStr },
        }
      )
      return response.data
    } catch (error: any) {
      if (error.response?.status === 404) {
        throw new MobileBrigadesServiceError('Бригада не найдена', 404, error)
      }
      const message =
        error.response?.data?.message || 'Ошибка при оптимизации маршрута'
      throw new MobileBrigadesServiceError(message, error.response?.status, error)
    }
  },
}
