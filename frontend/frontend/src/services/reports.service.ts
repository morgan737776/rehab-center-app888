import { api } from './api'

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

export const reportsService = {
  async getStaffWorkload(startDate?: Date, endDate?: Date): Promise<StaffWorkloadDto[]> {
    const response = await api.get<StaffWorkloadDto[]>('/reports/staff-workload', {
      params: {
        startDate: startDate?.toISOString(),
        endDate: endDate?.toISOString(),
      },
    })
    return response.data
  },

  async getProgramEffectiveness(startDate?: Date, endDate?: Date): Promise<ProgramEffectivenessDto[]> {
    const response = await api.get<ProgramEffectivenessDto[]>('/reports/program-effectiveness', {
      params: {
        startDate: startDate?.toISOString(),
        endDate: endDate?.toISOString(),
      },
    })
    return response.data
  },

  async getBedStatistics(startDate?: Date, endDate?: Date): Promise<BedStatisticsDto> {
    const response = await api.get<BedStatisticsDto>('/reports/bed-statistics', {
      params: {
        startDate: startDate?.toISOString(),
        endDate: endDate?.toISOString(),
      },
    })
    return response.data
  },

  async getPatientProgress(
    patientId?: string,
    startDate?: Date,
    endDate?: Date
  ): Promise<PatientProgressDto[]> {
    const response = await api.get<PatientProgressDto[]>('/reports/patient-progress', {
      params: {
        patientId,
        startDate: startDate?.toISOString(),
        endDate: endDate?.toISOString(),
      },
    })
    return response.data
  },

  async getCoursePredictions(startDate?: Date, endDate?: Date) {
    const response = await api.get('/reports/course-predictions', {
      params: {
        startDate: startDate?.toISOString(),
        endDate: endDate?.toISOString(),
      },
    })
    return response.data
  },

  async getRiskPatients() {
    const response = await api.get('/reports/risk-patients')
    return response.data
  },

  async getTrends(startDate?: Date, endDate?: Date, metric?: string) {
    const response = await api.get('/reports/trends', {
      params: {
        startDate: startDate?.toISOString(),
        endDate: endDate?.toISOString(),
        metric,
      },
    })
    return response.data
  },

  /**
   * Экспорт отчета
   */
  async exportReport(reportType: string, startDate?: Date, endDate?: Date, format: 'excel' | 'pdf' = 'excel') {
    const response = await api.get(`/reports/export/${reportType}`, {
      params: {
        startDate: startDate?.toISOString(),
        endDate: endDate?.toISOString(),
        format,
      },
      responseType: 'blob',
    })
    return response.data
  },

  /**
   * Получить детальную статистику стационара
   */
  async getDetailedBedStatistics(startDate?: Date, endDate?: Date) {
    try {
      const response = await api.get('/reports/inpatient/detailed', {
        params: {
          startDate: startDate?.toISOString(),
          endDate: endDate?.toISOString(),
        },
      })
      return response.data
    } catch (error: any) {
      if (error.response?.status === 404) {
        // Возвращаем пустой объект с базовой структурой, если эндпоинт не найден
        return {
          dailyOccupancy: [],
          bedsByWard: [],
          dischargeReasons: [],
          lengthOfStayDistribution: []
        }
      }
      throw error
    }
  },

  /**
   * Получить статистику мобильной реабилитации
   */
  async getMobileRehabStatistics(startDate?: Date, endDate?: Date) {
    const response = await api.get('/reports/mobile-rehab/statistics', {
      params: {
        startDate: startDate?.toISOString(),
        endDate: endDate?.toISOString(),
      },
    })
    return response.data
  },

  /**
   * Получить статистику по пациентам
   */
  async getPatientsStatistics(startDate?: Date, endDate?: Date) {
    try {
      const response = await api.get('/reports/patients/statistics', {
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

  /**
   * Получить детальную статистику по сотрудникам
   */
  async getDetailedStaffStatistics(startDate?: Date, endDate?: Date) {
    try {
      const response = await api.get('/reports/staff/detailed', {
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

  /**
   * Получить статистику по оборудованию
   */
  async getEquipmentStatistics(startDate?: Date, endDate?: Date) {
    try {
      const response = await api.get('/reports/equipment/statistics', {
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
}

