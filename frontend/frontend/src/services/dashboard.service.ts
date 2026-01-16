import { api } from './api'
import { logger } from '@/utils/logger'

export interface DashboardStats {
  totalPatients: number
  appointmentsToday: number
  appointmentsInRange: number
  totalStaff: number
  activeCourses: number
  completedCourses: number
  occupiedBeds: number
  totalBeds: number
  pendingAppointments: number
  todayAppointments: Array<{
    id: string
    patientName: string
    staffName: string
    serviceName: string
    scheduledDateTime: string
    status: string
  }>
  // Социальный мониторинг
  callRecordsToday: number
  waitingListEntries: number
  committeeAppointmentsToday: number
  // Мобильная реабилитация
  mobileVisitsToday: number
  activeMobileBrigades: number
  // Дополнительные данные для трендов
  courseStatusBreakdown?: Array<{ status: string; count: number }>
  appointmentStatusBreakdown?: Array<{ status: string; count: number }>
  dateRange?: { start: string; end: string }
  timestamp?: string
}

// Кэш для предыдущих значений (для расчета трендов)
let previousStats: DashboardStats | null = null
let previousTimestamp: number = 0

/**
 * Нормализует данные из API (поддерживает как PascalCase, так и camelCase)
 */
function normalizeApiData(data: any): DashboardStats {
  // Функция для безопасного получения значения
  const getValue = (pascalKey: string, camelKey: string, defaultValue: any = 0) => {
    const value = data[pascalKey] ?? data[camelKey]
    // Проверяем, что значение валидное число
    if (typeof value === 'number' && !isNaN(value) && isFinite(value)) {
      return Math.max(0, value) // Убеждаемся, что значение не отрицательное
    }
    return defaultValue
  }

  return {
    totalPatients: getValue('TotalPatients', 'totalPatients'),
    appointmentsToday: getValue('AppointmentsToday', 'appointmentsToday'),
    appointmentsInRange: getValue('AppointmentsInRange', 'appointmentsInRange'),
    totalStaff: getValue('TotalStaff', 'totalStaff'),
    activeCourses: getValue('ActiveCourses', 'activeCourses'),
    completedCourses: getValue('CompletedCourses', 'completedCourses'),
    occupiedBeds: getValue('OccupiedBeds', 'occupiedBeds'),
    totalBeds: getValue('TotalBeds', 'totalBeds'),
    pendingAppointments: getValue('PendingAppointments', 'pendingAppointments'),
    todayAppointments: Array.isArray(data.TodayAppointments ?? data.todayAppointments)
      ? (data.TodayAppointments ?? data.todayAppointments)
      : [],
    callRecordsToday: getValue('CallRecordsToday', 'callRecordsToday'),
    waitingListEntries: getValue('WaitingListEntries', 'waitingListEntries'),
    committeeAppointmentsToday: getValue('CommitteeAppointmentsToday', 'committeeAppointmentsToday'),
    mobileVisitsToday: getValue('MobileVisitsToday', 'mobileVisitsToday'),
    activeMobileBrigades: getValue('ActiveMobileBrigades', 'activeMobileBrigades'),
    courseStatusBreakdown: data.CourseStatusBreakdown ?? data.courseStatusBreakdown,
    appointmentStatusBreakdown: data.AppointmentStatusBreakdown ?? data.appointmentStatusBreakdown,
    dateRange: data.DateRange ?? data.dateRange,
    timestamp: data.Timestamp ?? data.timestamp,
  }
}

/**
 * Вычисляет процентное изменение между двумя значениями
 */
function calculateTrend(current: number, previous: number): number {
  if (previous === 0) {
    return current > 0 ? 100 : 0
  }
  return ((current - previous) / previous) * 100
}

export interface TrendData {
  value: number
  isPositive: boolean
}

export interface DashboardStatsWithTrends extends DashboardStats {
  trends: {
    patients: TrendData
    appointments: TrendData
    courses: TrendData
    beds: TrendData
    staff: TrendData
    mobile: TrendData
  }
}

export const dashboardService = {
  /**
   * Получает статистику dashboard с автоматическим расчетом трендов
   */
  async getStats(startDate: Date | null, endDate: Date | null): Promise<DashboardStatsWithTrends> {
    try {
      const params: Record<string, string> = {}
      if (startDate) {
        params.startDate = startDate.toISOString()
      }
      if (endDate) {
        params.endDate = endDate.toISOString()
      }

      const response = await api.get<any>('/dashboard/stats', { 
        params: {
          ...params,
          _t: Date.now(), // Добавляем timestamp для обхода кэша браузера
        },
        timeout: 10000, // 10 секунд таймаут
      })
      
      const data = response.data
      
      // Детальное логирование для диагностики
      logger.info('[Dashboard] Raw API response:', JSON.stringify(data, null, 2))
      logger.info('[Dashboard] Response status:', response.status)
      logger.info('[Dashboard] Response headers:', response.headers)
      
      // Нормализуем данные
      const stats = normalizeApiData(data)
      
      logger.info('[Dashboard] Normalized stats:', stats)
      logger.info('[Dashboard] Key values - totalPatients:', stats.totalPatients, 'activeCourses:', stats.activeCourses, 'totalStaff:', stats.totalStaff)
      
      // Вычисляем тренды на основе предыдущих значений
      const now = Date.now()
      const timeDiff = now - previousTimestamp
      const usePreviousStats = previousStats && timeDiff < 300000 // Используем предыдущие данные только если прошло меньше 5 минут
      
      const trends = {
        patients: usePreviousStats
          ? {
              value: Math.round(calculateTrend(stats.totalPatients, previousStats.totalPatients) * 10) / 10,
              isPositive: stats.totalPatients >= previousStats.totalPatients,
            }
          : { value: 0, isPositive: true },
        appointments: usePreviousStats
          ? {
              value: Math.round(calculateTrend(stats.appointmentsToday, previousStats.appointmentsToday) * 10) / 10,
              isPositive: stats.appointmentsToday >= previousStats.appointmentsToday,
            }
          : { value: 0, isPositive: true },
        courses: usePreviousStats
          ? {
              value: Math.round(calculateTrend(stats.activeCourses, previousStats.activeCourses) * 10) / 10,
              isPositive: stats.activeCourses >= previousStats.activeCourses,
            }
          : { value: 0, isPositive: true },
        beds: usePreviousStats
          ? {
              value: Math.round(calculateTrend(stats.occupiedBeds, previousStats.occupiedBeds) * 10) / 10,
              isPositive: stats.occupiedBeds >= previousStats.occupiedBeds,
            }
          : { value: 0, isPositive: true },
        staff: usePreviousStats
          ? {
              value: Math.round(calculateTrend(stats.totalStaff, previousStats.totalStaff) * 10) / 10,
              isPositive: stats.totalStaff >= previousStats.totalStaff,
            }
          : { value: 0, isPositive: true },
        mobile: usePreviousStats
          ? {
              value: Math.round(calculateTrend(stats.mobileVisitsToday, previousStats.mobileVisitsToday) * 10) / 10,
              isPositive: stats.mobileVisitsToday >= previousStats.mobileVisitsToday,
            }
          : { value: 0, isPositive: true },
      }
      
      // Сохраняем текущие значения для следующего запроса
      previousStats = { ...stats }
      previousTimestamp = now
      
      return {
        ...stats,
        trends,
      }
    } catch (error: any) {
      logger.error('[Dashboard] Error fetching stats:', error)
      
      // Возвращаем значения по умолчанию при ошибке
      const fallbackStats: DashboardStatsWithTrends = {
        totalPatients: 0,
        appointmentsToday: 0,
        appointmentsInRange: 0,
        totalStaff: 0,
        activeCourses: 0,
        completedCourses: 0,
        occupiedBeds: 0,
        totalBeds: 0,
        pendingAppointments: 0,
        todayAppointments: [],
        callRecordsToday: 0,
        waitingListEntries: 0,
        committeeAppointmentsToday: 0,
        mobileVisitsToday: 0,
        activeMobileBrigades: 0,
        trends: {
          patients: { value: 0, isPositive: true },
          appointments: { value: 0, isPositive: true },
          courses: { value: 0, isPositive: true },
          beds: { value: 0, isPositive: true },
          staff: { value: 0, isPositive: true },
          mobile: { value: 0, isPositive: true },
        },
      }
      
      // Если есть предыдущие данные, используем их
      if (previousStats) {
        return {
          ...previousStats,
          trends: fallbackStats.trends,
        }
      }
      
      throw error
    }
  },
  
  /**
   * Сбрасывает кэш предыдущих значений
   */
  resetCache() {
    previousStats = null
    previousTimestamp = 0
  },
}