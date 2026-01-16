// ⭐ РАСЧЕТ НАГРУЗКИ (Workload Balancing v4.1)

export enum RehabSessionType {
  Physiotherapy = 1, // ЛФК
  Massage = 2, // Массаж
  OccupationalTherapy = 3, // Эрготерапия
  SpeechTherapy = 4, // Логопедия
  Other = 5, // Другое
}

export interface ProposedRehabSession {
  serviceId?: string
  serviceName?: string
  type: RehabSessionType
  startTime: string
  endTime: string
  durationHours: number
}

export interface RehabLoadRuleDto {
  id: string
  name: string
  description?: string
  maxShrmScore?: number
  minShrmScore?: number
  icd10Code?: string
  maxHoursPerDay: number
  maxConsecutiveHours: number
  minBreakMinutes: number
  maxPhysiotherapyHours?: number
  maxMassageHours?: number
  maxOccupationalTherapyHours?: number
  isActive: boolean
  priority: number
}

export interface LoadValidationResult {
  isValid: boolean
  warnings: string[]
  errors: string[]
  appliedRule?: RehabLoadRuleDto
}

