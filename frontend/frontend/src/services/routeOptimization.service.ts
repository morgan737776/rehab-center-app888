import { api } from './api'

export interface RouteOptimizationDto {
  id: string
  optimizationDate: string
  scheduledDate: string
  totalDistanceKm: number
  totalDurationMinutes: number
  estimatedCost: number
  status: string
  algorithmUsed?: string
  efficiencyScore?: number
  visitsCount: number
  optimizedVisitsCount: number
}

export interface RouteOptimizationDetailDto extends RouteOptimizationDto {
  visitIds: string[]
  optimizedRoute: OptimizedRoutePoint[]
}

export interface OptimizedRoutePoint {
  id: string
  address: string
  latitude: number
  longitude: number
  scheduledDateTime: string
}

export interface OptimizeRouteDto {
  scheduledDate: string
  visitIds: string[]
}

export const routeOptimizationService = {
  async optimizeRoute(brigadeId: string, data: OptimizeRouteDto): Promise<RouteOptimizationDto> {
    const response = await api.post<RouteOptimizationDto>(
      `/route-optimization/brigade/${brigadeId}/optimize`,
      data
    )
    return response.data
  },

  async optimizeRouteForDay(brigadeId: string, date: Date): Promise<RouteOptimizationDto> {
    const dateStr = date.toISOString().split('T')[0]
    const response = await api.post<RouteOptimizationDto>(
      `/route-optimization/brigade/${brigadeId}/optimize-day?date=${dateStr}`
    )
    return response.data
  },

  async getOptimizations(
    brigadeId: string,
    params?: { dateFrom?: string; dateTo?: string }
  ): Promise<RouteOptimizationDto[]> {
    const response = await api.get<RouteOptimizationDto[]>(
      `/route-optimization/brigade/${brigadeId}`,
      { params }
    )
    return response.data
  },

  async getOptimization(id: string): Promise<RouteOptimizationDetailDto> {
    const response = await api.get<RouteOptimizationDetailDto>(`/route-optimization/${id}`)
    return response.data
  },

  async applyOptimization(id: string): Promise<void> {
    await api.post(`/route-optimization/${id}/apply`)
  },
}






