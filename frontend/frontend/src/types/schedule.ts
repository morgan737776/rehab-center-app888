/**
 * Типы для модуля расписания
 */

export type ScheduleView = 'day' | 'week' | 'month' | 'staff' | 'resources'

export type AppointmentStatusFilter = 'all' | 'scheduled' | 'inProgress' | 'completed' | 'cancelled'

export enum AppointmentStatus {
  Scheduled = 'Scheduled',
  InProgress = 'InProgress',
  Completed = 'Completed',
  Cancelled = 'Cancelled',
  NoShow = 'NoShow'
}

export interface ScheduleFilters {
  staffIds: string[]
  patientIds: string[]
  serviceIds: string[]
  resourceIds: string[]
  status: AppointmentStatusFilter
  searchQuery: string
  showCompleted: boolean
  showCancelled: boolean
}
