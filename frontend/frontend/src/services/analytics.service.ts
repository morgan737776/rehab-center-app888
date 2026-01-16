import { api } from './api'

export interface FinancialAnalyticsDto {
  totalRevenue: number
  totalExpenses: number
  netProfit: number
  revenueByService: Array<{
    serviceName: string
    revenue: number
    count: number
  }>
  revenueByMonth: Array<{
    month: string
    revenue: number
    expenses: number
    profit: number
  }>
  outstandingInvoices: number
  averageInvoiceAmount: number
  collectionRate: number
}

export interface ComparisonAnalyticsDto {
  currentPeriod: {
    patients: number
    appointments: number
    courses: number
    revenue: number
    bedOccupancy: number
  }
  previousPeriod: {
    patients: number
    appointments: number
    courses: number
    revenue: number
    bedOccupancy: number
  }
  changes: {
    patients: { value: number; percentage: number }
    appointments: { value: number; percentage: number }
    courses: { value: number; percentage: number }
    revenue: { value: number; percentage: number }
    bedOccupancy: { value: number; percentage: number }
  }
}

export interface EquipmentAnalyticsDto {
  totalEquipment: number
  activeEquipment: number
  utilizationRate: number
  maintenanceDue: number
  equipmentByCategory: Array<{
    category: string
    count: number
    utilizationRate: number
  }>
  equipmentByStatus: Array<{
    status: string
    count: number
  }>
  maintenanceSchedule: Array<{
    equipmentName: string
    nextMaintenanceDate: string
    daysUntilMaintenance: number
  }>
}

export interface MobileRehabAnalyticsDto {
  totalVisits: number
  completedVisits: number
  totalDistance: number
  totalCost: number
  averageDuration: number
  efficiencyByBrigade: Array<{
    brigadeName: string
    visitsCount: number
    completionRate: number
    averageDistance: number
    costPerVisit: number
  }>
  visitsByDay: Array<{
    date: string
    count: number
    distance: number
  }>
  costBreakdown: {
    fuel: number
    personnel: number
    equipment: number
    total: number
  }
}

export const analyticsService = {
  async getFinancialAnalytics(startDate: Date, endDate: Date): Promise<FinancialAnalyticsDto | null> {
    try {
      const response = await api.get('/analytics/financial', {
        params: {
          startDate: startDate.toISOString(),
          endDate: endDate.toISOString(),
        },
      })
      return response.data
    } catch (error: any) {
      if (error.response?.status === 404) {
        return null
      }
      throw error
    }
  },

  async getComparisonAnalytics(
    currentStart: Date,
    currentEnd: Date,
    previousStart: Date,
    previousEnd: Date
  ): Promise<ComparisonAnalyticsDto | null> {
    try {
      const response = await api.get('/analytics/comparison', {
        params: {
          currentStart: currentStart.toISOString(),
          currentEnd: currentEnd.toISOString(),
          previousStart: previousStart.toISOString(),
          previousEnd: previousEnd.toISOString(),
        },
      })
      return response.data
    } catch (error: any) {
      if (error.response?.status === 404) {
        return null
      }
      throw error
    }
  },

  async getEquipmentAnalytics(): Promise<EquipmentAnalyticsDto | null> {
    try {
      const response = await api.get('/analytics/equipment')
      return response.data
    } catch (error: any) {
      if (error.response?.status === 404) {
        return null
      }
      throw error
    }
  },

  async getMobileRehabAnalytics(startDate: Date, endDate: Date): Promise<MobileRehabAnalyticsDto | null> {
    try {
      const response = await api.get('/analytics/mobile-rehab', {
        params: {
          startDate: startDate.toISOString(),
          endDate: endDate.toISOString(),
        },
      })
      return response.data
    } catch (error: any) {
      if (error.response?.status === 404) {
        return null
      }
      throw error
    }
  },

  async exportAnalytics(type: string, format: 'excel' | 'pdf', startDate?: Date, endDate?: Date): Promise<Blob> {
    const response = await api.get(`/analytics/export/${type}`, {
      params: {
        format,
        startDate: startDate?.toISOString(),
        endDate: endDate?.toISOString(),
      },
      responseType: 'blob',
    })
    return response.data
  },
}






