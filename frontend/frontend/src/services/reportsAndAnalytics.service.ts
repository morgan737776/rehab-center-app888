import { api } from './api'

// Объединенный сервис для отчетов и аналитики
// Использует единый API endpoint /api/reports-analytics

export interface OverviewDto {
  patients: {
    total: number
    active: number
  }
  appointments: {
    total: number
    completed: number
    completionRate: number
    medicalServicesCount?: number
    socialServicesCount?: number
    uniquePatientsMedicalServices?: number
    uniquePatientsSocialServices?: number
  }
  financial: {
    totalRevenue: number
  }
  beds: {
    total: number
    occupied: number
    available: number
    occupancyRate: number
  }
  period: {
    start: string
    end: string
  }
}

export interface StaffWorkloadDto {
  staffId: string
  staffName: string
  position: string
  totalAppointments: number
  completedAppointments: number
  totalHours: number
  noShowCount: number
}

export interface ProgramEffectivenessDto {
  programId?: string
  programName: string
  totalCourses: number
  completedCourses: number
  activeCourses: number
  patientsWithMetrics: number
  averageImprovement: number
}

export interface BedStatisticsDto {
  totalAdmissions: number
  currentOccupancy: number
  averageLengthOfStay: number
  bedTurnover: number
  byWard: Array<{
    wardName: string
    totalAdmissions: number
    averageLengthOfStay: number
  }>
}

export interface PatientProgressDto {
  patientId: string
  patientName: string
  totalMetrics: number
  baselineMetrics: any[]
  endlineMetrics: any[]
  progressMetrics: Array<{
    measurementDate: string
    metricType: string
    vasScore?: number
    sixMinuteWalkDistance?: number
    barthelIndex?: number
    fimScore?: number
    isBaseline: boolean
    isEndline: boolean
  }>
}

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
}

export interface ComparisonAnalyticsDto {
  currentPeriod: {
    patients: number
    appointments: number
    courses: number
    revenue: number
  }
  previousPeriod: {
    patients: number
    appointments: number
    courses: number
    revenue: number
  }
  changes: {
    patients: { value: number; percentage: number }
    appointments: { value: number; percentage: number }
    courses: { value: number; percentage: number }
    revenue: { value: number; percentage: number }
  }
}

export const reportsAndAnalyticsService = {
  // Обзор
  async getOverview(startDate?: Date, endDate?: Date): Promise<OverviewDto> {
    const response = await api.get<OverviewDto>('/reports-analytics/overview', {
      params: {
        startDate: startDate?.toISOString(),
        endDate: endDate?.toISOString(),
      },
    })
    return response.data
  },

  // Стационар
  async getBedStatistics(startDate?: Date, endDate?: Date): Promise<BedStatisticsDto> {
    const response = await api.get<BedStatisticsDto>('/reports-analytics/inpatient/statistics', {
      params: {
        startDate: startDate?.toISOString(),
        endDate: endDate?.toISOString(),
      },
    })
    return response.data
  },

  async getDetailedBedStatistics(startDate?: Date, endDate?: Date) {
    try {
      const response = await api.get('/reports-analytics/inpatient/detailed', {
        params: {
          startDate: startDate?.toISOString(),
          endDate: endDate?.toISOString(),
        },
      })
      return response.data
    } catch (error: any) {
      if (error.response?.status === 404) {
        return {
          dailyOccupancy: [],
          bedsByWard: [],
          lengthOfStayDistribution: []
        }
      }
      throw error
    }
  },

  // Пациенты
  async getPatientsStatistics(startDate?: Date, endDate?: Date) {
    try {
      const response = await api.get('/reports-analytics/patients/statistics', {
        params: {
          startDate: startDate?.toISOString(),
          endDate: endDate?.toISOString(),
        },
      })
      return response.data
    } catch (error: any) {
      if (error.response?.status === 404) {
        return {
          totalPatients: 0,
          activeCourses: 0,
          completedCourses: 0,
          totalCourses: 0
        }
      }
      throw error
    }
  },

  async getPatientProgress(
    patientId?: string,
    startDate?: Date,
    endDate?: Date
  ): Promise<PatientProgressDto[]> {
    const response = await api.get<PatientProgressDto[]>('/reports-analytics/patients/progress', {
      params: {
        patientId,
        startDate: startDate?.toISOString(),
        endDate: endDate?.toISOString(),
      },
    })
    return response.data
  },

  async getRiskPatients() {
    const response = await api.get('/reports-analytics/patients/risk')
    return response.data
  },

  // Персонал
  async getStaffWorkload(startDate?: Date, endDate?: Date): Promise<StaffWorkloadDto[]> {
    const response = await api.get<StaffWorkloadDto[]>('/reports-analytics/staff/workload', {
      params: {
        startDate: startDate?.toISOString(),
        endDate: endDate?.toISOString(),
      },
    })
    return response.data
  },

  async getDetailedStaffStatistics(startDate?: Date, endDate?: Date) {
    try {
      const response = await api.get('/reports-analytics/staff/detailed', {
        params: {
          startDate: startDate?.toISOString(),
          endDate: endDate?.toISOString(),
        },
      })
      return response.data
    } catch (error: any) {
      if (error.response?.status === 404) {
        return {
          scheduleUtilization: {
            averageUtilization: 0,
            peakUtilization: 0
          },
          performanceMetrics: {
            averageProcedureDuration: 0,
            onTimePercentage: 0
          }
        }
      }
      throw error
    }
  },

  // Программы
  async getProgramEffectiveness(startDate?: Date, endDate?: Date): Promise<ProgramEffectivenessDto[]> {
    const response = await api.get<ProgramEffectivenessDto[]>('/reports-analytics/programs/effectiveness', {
      params: {
        startDate: startDate?.toISOString(),
        endDate: endDate?.toISOString(),
      },
    })
    return response.data
  },

  async getCoursePredictions(startDate?: Date, endDate?: Date) {
    const response = await api.get('/reports-analytics/programs/predictions', {
      params: {
        startDate: startDate?.toISOString(),
        endDate: endDate?.toISOString(),
      },
    })
    return response.data
  },

  // Финансы
  async getFinancialAnalytics(startDate?: Date, endDate?: Date): Promise<FinancialAnalyticsDto | null> {
    try {
      const response = await api.get<FinancialAnalyticsDto>('/reports-analytics/financial', {
        params: {
          startDate: startDate?.toISOString(),
          endDate: endDate?.toISOString(),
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

  // Мобильная реабилитация
  async getMobileRehabAnalytics(startDate?: Date, endDate?: Date): Promise<MobileRehabAnalyticsDto | null> {
    try {
      const response = await api.get<MobileRehabAnalyticsDto>('/reports-analytics/mobile-rehab', {
        params: {
          startDate: startDate?.toISOString(),
          endDate: endDate?.toISOString(),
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

  // Оборудование
  async getEquipmentAnalytics(): Promise<EquipmentAnalyticsDto | null> {
    try {
      const response = await api.get<EquipmentAnalyticsDto>('/reports-analytics/equipment')
      return response.data
    } catch (error: any) {
      if (error.response?.status === 404) {
        return null
      }
      throw error
    }
  },

  async getEquipmentStatistics(startDate?: Date, endDate?: Date) {
    try {
      const response = await api.get('/reports-analytics/equipment/statistics', {
        params: {
          startDate: startDate?.toISOString(),
          endDate: endDate?.toISOString(),
        },
      })
      return response.data
    } catch (error: any) {
      if (error.response?.status === 404) {
        return {
          equipmentUsage: [],
          usageOverTime: [],
          maintenanceSchedule: []
        }
      }
      throw error
    }
  },

  // Расписание
  async getScheduleStatistics(startDate?: Date, endDate?: Date) {
    const response = await api.get('/reports-analytics/schedule/statistics', {
      params: {
        startDate: startDate?.toISOString(),
        endDate: endDate?.toISOString(),
      },
    })
    return response.data
  },

  // Социальный мониторинг
  async getSocialMonitoringStatistics(startDate?: Date, endDate?: Date) {
    const response = await api.get('/reports-analytics/social-monitoring', {
      params: {
        startDate: startDate?.toISOString(),
        endDate: endDate?.toISOString(),
      },
    })
    return response.data
  },

  // Тренды
  async getTrends(startDate?: Date, endDate?: Date, metric?: string) {
    const response = await api.get('/reports-analytics/trends', {
      params: {
        startDate: startDate?.toISOString(),
        endDate: endDate?.toISOString(),
        metric,
      },
    })
    return response.data
  },

  // Сравнение
  async getComparisonAnalytics(
    currentStart: Date,
    currentEnd: Date,
    previousStart: Date,
    previousEnd: Date
  ): Promise<ComparisonAnalyticsDto | null> {
    try {
      const response = await api.get<ComparisonAnalyticsDto>('/reports-analytics/comparison', {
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

  // Расширенная аналитика загруженности специалистов
  async getDetailedStaffWorkloadAnalytics(startDate?: Date, endDate?: Date, staffId?: string) {
    try {
      const response = await api.get('/reports-analytics/staff/workload-detailed', {
        params: {
          startDate: startDate?.toISOString(),
          endDate: endDate?.toISOString(),
          staffId,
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

  async getStaffWorkloadComparison(startDate?: Date, endDate?: Date) {
    try {
      const response = await api.get('/reports-analytics/staff/workload-comparison', {
        params: {
          startDate: startDate?.toISOString(),
          endDate: endDate?.toISOString(),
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

  // Расширенная аналитика загруженности пациентов
  async getDetailedPatientWorkloadAnalytics(startDate?: Date, endDate?: Date, patientId?: string) {
    try {
      const response = await api.get('/reports-analytics/patients/workload-detailed', {
        params: {
          startDate: startDate?.toISOString(),
          endDate: endDate?.toISOString(),
          patientId,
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

  async getPatientActivityComparison(startDate?: Date, endDate?: Date) {
    try {
      const response = await api.get('/reports-analytics/patients/activity-comparison', {
        params: {
          startDate: startDate?.toISOString(),
          endDate: endDate?.toISOString(),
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

  // Экспорт
  async exportReport(reportType: string, startDate?: Date, endDate?: Date, format: 'excel' | 'pdf' = 'excel') {
    const response = await api.get(`/reports-analytics/export/${reportType}`, {
      params: {
        startDate: startDate?.toISOString(),
        endDate: endDate?.toISOString(),
        format,
      },
      responseType: 'blob',
    })
    return response.data
  },

  // Advanced Operational Metrics
  async getBedOccupancyTrend(days: number = 30) {
    const response = await api.get('/reports-analytics/operational/bed-occupancy-trend', {
      params: { days },
    })
    return response.data
  },

  async getWaitlistConversion(startDate?: Date, endDate?: Date) {
    const response = await api.get('/reports-analytics/operational/waitlist-conversion', {
      params: {
        startDate: startDate?.toISOString(),
        endDate: endDate?.toISOString(),
      },
    })
    return response.data
  },

  async getNoShowRate(startDate?: Date, endDate?: Date, period: 'week' | 'month' = 'week') {
    const response = await api.get('/reports-analytics/operational/no-show-rate', {
      params: {
        startDate: startDate?.toISOString(),
        endDate: endDate?.toISOString(),
        period,
      },
    })
    return response.data
  },

  // Advanced Clinical Metrics
  async getICFProgressTracker(startDate?: Date, endDate?: Date) {
    const response = await api.get('/reports-analytics/clinical/icf-progress-tracker', {
      params: {
        startDate: startDate?.toISOString(),
        endDate: endDate?.toISOString(),
      },
    })
    return response.data
  },

  async getGoalAchievementRate(startDate?: Date, endDate?: Date) {
    const response = await api.get('/reports-analytics/clinical/goal-achievement-rate', {
      params: {
        startDate: startDate?.toISOString(),
        endDate: endDate?.toISOString(),
      },
    })
    return response.data
  },

  async getLengthOfStayByDiagnosis(startDate?: Date, endDate?: Date) {
    const response = await api.get('/reports-analytics/clinical/length-of-stay-by-diagnosis', {
      params: {
        startDate: startDate?.toISOString(),
        endDate: endDate?.toISOString(),
      },
    })
    return response.data
  },

  // Advanced Staff Metrics
  async getBurnoutIndicator(startDate?: Date, endDate?: Date) {
    const response = await api.get('/reports-analytics/staff/burnout-indicator', {
      params: {
        startDate: startDate?.toISOString(),
        endDate: endDate?.toISOString(),
      },
    })
    return response.data
  },

  async getStaffProductivity(startDate?: Date, endDate?: Date) {
    const response = await api.get('/reports-analytics/staff/productivity', {
      params: {
        startDate: startDate?.toISOString(),
        endDate: endDate?.toISOString(),
      },
    })
    return response.data
  },

  // Advanced Features
  async comparePeriods(
    period1Start: Date,
    period1End: Date,
    period2Start: Date,
    period2End: Date,
    metricType: string = 'all'
  ) {
    const response = await api.get('/reports-analytics/compare-periods', {
      params: {
        period1Start: period1Start.toISOString(),
        period1End: period1End.toISOString(),
        period2Start: period2Start.toISOString(),
        period2End: period2End.toISOString(),
        metricType,
      },
    })
    return response.data
  },

  async getRealTimeMetrics() {
    const response = await api.get('/reports-analytics/realtime')
    return response.data
  },

  async exportToCsv(reportType: string, startDate?: Date, endDate?: Date) {
    const response = await api.get(`/reports-analytics/export/${reportType}/csv`, {
      params: {
        startDate: startDate?.toISOString(),
        endDate: endDate?.toISOString(),
      },
      responseType: 'blob',
    })
    return response.data
  },
}

