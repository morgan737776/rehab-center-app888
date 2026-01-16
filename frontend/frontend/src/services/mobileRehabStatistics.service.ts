import { api } from './api'

export interface VisitsStatisticsDto {
  totalVisits: number
  completedVisits: number
  cancelledVisits: number
  completionRate: number
  totalDistanceKm: number
  totalDurationMinutes: number
  averageDurationMinutes: number
  visitsByDay: Array<{
    date: string
    count: number
    completed: number
    totalDistance: number
  }>
  statisticsByBrigade: Array<{
    brigadeId: string
    brigadeName: string
    totalVisits: number
    completedVisits: number
    totalDistance: number
    averageDuration: number
  }>
}

export interface BrigadeEfficiencyDto {
  brigadeId: string
  brigadeName: string
  totalVisits: number
  totalDistance: number
  totalDuration: number
  averageVisitsPerDay: number
  efficiencyScore: number
}

export interface ServicesStatisticsDto {
  serviceId: string
  serviceName: string
  count: number
  totalDuration: number
  averageDuration: number
}

export interface CostsStatisticsDto {
  totalDistanceKm: number
  fuelCost: number
  personnelCost: number
  totalCost: number
  costPerVisit: number
}

class MobileRehabStatisticsServiceError extends Error {
  constructor(message: string, public statusCode?: number, public originalError?: any) {
    super(message)
    this.name = 'MobileRehabStatisticsServiceError'
  }
}

export const mobileRehabStatisticsService = {
  async getVisitsStatistics(params?: {
    dateFrom?: string
    dateTo?: string
    brigadeId?: string
  }): Promise<VisitsStatisticsDto | null> {
    try {
      const processedParams: Record<string, string> = {}
      if (params?.dateFrom) {
        processedParams.dateFrom = params.dateFrom.includes('T')
          ? params.dateFrom.split('T')[0]
          : params.dateFrom
      }
      if (params?.dateTo) {
        processedParams.dateTo = params.dateTo.includes('T')
          ? params.dateTo.split('T')[0]
          : params.dateTo
      }
      if (params?.brigadeId) {
        processedParams.brigadeId = params.brigadeId
      }

      const response = await api.get<VisitsStatisticsDto>(
        '/mobile-rehab-statistics/visits',
        { params: processedParams }
      )
      return response.data
    } catch (error: any) {
      // Для 404 или 500 возвращаем null (таблицы могут не существовать)
      if (error.response?.status === 404 || error.response?.status === 500) {
        console.warn('API mobile-rehab-statistics/visits не доступен:', error.response?.status)
        return null
      }
      throw new MobileRehabStatisticsServiceError(
        'Ошибка при получении статистики выездов',
        error.response?.status,
        error
      )
    }
  },

  async getBrigadesEfficiency(params?: {
    dateFrom?: string
    dateTo?: string
  }): Promise<BrigadeEfficiencyDto[]> {
    try {
      const processedParams: Record<string, string> = {}
      if (params?.dateFrom) {
        processedParams.dateFrom = params.dateFrom.includes('T')
          ? params.dateFrom.split('T')[0]
          : params.dateFrom
      }
      if (params?.dateTo) {
        processedParams.dateTo = params.dateTo.includes('T')
          ? params.dateTo.split('T')[0]
          : params.dateTo
      }

      const response = await api.get<BrigadeEfficiencyDto[]>(
        '/mobile-rehab-statistics/brigades/efficiency',
        { params: processedParams }
      )
      return response.data
    } catch (error: any) {
      // Для 404 или 500 возвращаем пустой массив
      if (error.response?.status === 404 || error.response?.status === 500) {
        console.warn('API mobile-rehab-statistics/efficiency не доступен:', error.response?.status)
        return []
      }
      throw new MobileRehabStatisticsServiceError(
        'Ошибка при получении статистики эффективности',
        error.response?.status,
        error
      )
    }
  },

  async getServicesStatistics(params?: {
    dateFrom?: string
    dateTo?: string
  }): Promise<ServicesStatisticsDto[]> {
    try {
      const processedParams: Record<string, string> = {}
      if (params?.dateFrom) {
        processedParams.dateFrom = params.dateFrom.includes('T')
          ? params.dateFrom.split('T')[0]
          : params.dateFrom
      }
      if (params?.dateTo) {
        processedParams.dateTo = params.dateTo.includes('T')
          ? params.dateTo.split('T')[0]
          : params.dateTo
      }

      const response = await api.get<ServicesStatisticsDto[]>(
        '/mobile-rehab-statistics/services',
        { params: processedParams }
      )
      return response.data
    } catch (error: any) {
      if (error.response?.status === 404 || error.response?.status === 500) {
        console.warn('API mobile-rehab-statistics/services не доступен:', error.response?.status)
        return []
      }
      throw new MobileRehabStatisticsServiceError(
        'Ошибка при получении статистики услуг',
        error.response?.status,
        error
      )
    }
  },

  async getCostsStatistics(params?: {
    dateFrom?: string
    dateTo?: string
  }): Promise<CostsStatisticsDto | null> {
    try {
      const processedParams: Record<string, string> = {}
      if (params?.dateFrom) {
        processedParams.dateFrom = params.dateFrom.includes('T')
          ? params.dateFrom.split('T')[0]
          : params.dateFrom
      }
      if (params?.dateTo) {
        processedParams.dateTo = params.dateTo.includes('T')
          ? params.dateTo.split('T')[0]
          : params.dateTo
      }

      const response = await api.get<CostsStatisticsDto>(
        '/mobile-rehab-statistics/costs',
        { params: processedParams }
      )
      return response.data
    } catch (error: any) {
      if (error.response?.status === 404 || error.response?.status === 500) {
        console.warn('API mobile-rehab-statistics/costs не доступен:', error.response?.status)
        return null
      }
      throw new MobileRehabStatisticsServiceError(
        'Ошибка при получении статистики затрат',
        error.response?.status,
        error
      )
    }
  },
}






