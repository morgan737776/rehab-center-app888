import { api } from './api'

export interface MobileVisitDto {
  id: string
  mobileBrigadeId: string
  mobileBrigadeName: string
  leaderName: string
  patientId: string
  patientName: string
  address: string
  latitude: number
  longitude: number
  scheduledDateTime: string
  actualStartTime?: string
  actualEndTime?: string
  status: string
  distanceKm?: number
  estimatedDurationMinutes?: number
  actualDurationMinutes?: number
  servicesCount: number
  hasReport: boolean
  notes?: string
}

export interface MobileVisitDetailDto extends MobileVisitDto {
  appointmentId?: string
  routeJson?: string
  visitServices: VisitServiceDto[]
  visitReport?: VisitReportDto
  cancellationReason?: string
}

export interface VisitServiceDto {
  id: string
  serviceId: string
  serviceName: string
  staffId?: string
  staffName?: string
  startedAt?: string
  completedAt?: string
  durationMinutes: number
  notes?: string
  results?: string
}

export interface VisitReportDto {
  id: string
  reportText: string
  reportDate: string
  staffSignatureDate?: string
  patientSignatureDate?: string
  recommendations?: string
  syncedToEMK: boolean
  syncedToEMKDate?: string
  mediaFilesCount: number
}

export interface CreateMobileVisitDto {
  mobileBrigadeId: string
  // Можно указать либо patientId, либо externalEMKId для синхронизации из ЭМК
  patientId?: string
  externalEMKId?: string
  appointmentId?: string
  address: string
  latitude: number
  longitude: number
  scheduledDateTime: string // ISO string
  notes?: string
}

export interface UpdateVisitStatusDto {
  status: string
  cancellationReason?: string
}

export interface GPSLocationDto {
  latitude: number
  longitude: number
  speedKmh?: number
  accuracyMeters?: number
  altitudeMeters?: number
  heading?: number
}

export interface RoutePointDto {
  latitude?: number
  longitude?: number
  lat?: number
  lon?: number
  timestamp?: string
}

class MobileVisitsServiceError extends Error {
  constructor(message: string, public statusCode?: number, public originalError?: any) {
    super(message)
    this.name = 'MobileVisitsServiceError'
  }
}

export const mobileVisitsService = {
  async getAll(params?: {
    brigadeId?: string
    patientId?: string
    dateFrom?: string
    dateTo?: string
  }): Promise<MobileVisitDto[]> {
    try {
      // Преобразуем даты в формат YYYY-MM-DD если они в формате ISO
      const processedParams = { ...params }
      if (processedParams.dateFrom && processedParams.dateFrom.includes('T')) {
        processedParams.dateFrom = processedParams.dateFrom.split('T')[0]
      }
      if (processedParams.dateTo && processedParams.dateTo.includes('T')) {
        processedParams.dateTo = processedParams.dateTo.split('T')[0]
      }

      const response = await api.get<MobileVisitDto[]>('/mobile-visits', {
        params: processedParams,
      })
      return response.data
    } catch (error: any) {
      // Для 404 или 500 возвращаем пустой массив (таблицы могут не существовать)
      if (error.response?.status === 404 || error.response?.status === 500) {
        console.warn('API mobile-visits не доступен:', error.response?.status)
        return []
      }
      throw new MobileVisitsServiceError(
        'Ошибка при получении списка визитов',
        error.response?.status,
        error
      )
    }
  },

  async getById(id: string): Promise<MobileVisitDetailDto> {
    try {
      const response = await api.get<MobileVisitDetailDto>(`/mobile-visits/${id}`)
      return response.data
    } catch (error: any) {
      if (error.response?.status === 404) {
        throw new MobileVisitsServiceError('Визит не найден', 404, error)
      }
      throw new MobileVisitsServiceError(
        'Ошибка при получении визита',
        error.response?.status,
        error
      )
    }
  },

  async create(data: CreateMobileVisitDto): Promise<MobileVisitDto> {
    try {
      // Убеждаемся, что scheduledDateTime в правильном формате
      const processedData = {
        ...data,
        scheduledDateTime: data.scheduledDateTime, // ISO string уже должен быть
      }
      const response = await api.post<MobileVisitDto>('/mobile-visits', processedData)
      return response.data
    } catch (error: any) {
      const message =
        error.response?.data?.message || 'Ошибка при создании визита'
      throw new MobileVisitsServiceError(message, error.response?.status, error)
    }
  },

  async updateStatus(id: string, data: UpdateVisitStatusDto): Promise<void> {
    try {
      await api.put(`/mobile-visits/${id}/status`, data)
    } catch (error: any) {
      const message =
        error.response?.data?.message || 'Ошибка при обновлении статуса визита'
      throw new MobileVisitsServiceError(message, error.response?.status, error)
    }
  },

  async updateGPSLocation(id: string, location: GPSLocationDto): Promise<void> {
    try {
      await api.post(`/mobile-visits/${id}/gps`, location)
    } catch (error: any) {
      const message =
        error.response?.data?.message || 'Ошибка при обновлении GPS координат'
      throw new MobileVisitsServiceError(message, error.response?.status, error)
    }
  },

  async getRoute(id: string): Promise<{ visitId: string; status: string; routePoints: RoutePointDto[] }> {
    try {
      const response = await api.get(`/mobile-visits/${id}/route`)
      return response.data
    } catch (error: any) {
      if (error.response?.status === 404) {
        throw new MobileVisitsServiceError('Визит не найден', 404, error)
      }
      throw new MobileVisitsServiceError(
        'Ошибка при получении маршрута',
        error.response?.status,
        error
      )
    }
  },
}
