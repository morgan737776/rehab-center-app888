import { api } from './api'

// Enums
export enum QualityIndicatorCategory {
  Clinical = 'Клинический',
  Process = 'Процессный',
  Outcome = 'Результативный',
  Satisfaction = 'Удовлетворенность',
}

export enum IncidentType {
  Complaint = 'Жалоба',
  NonCompliance = 'Несоответствие',
  Safety = 'Инцидент безопасности',
  TreatmentError = 'Ошибка в лечении',
  ProtocolViolation = 'Нарушение протокола',
}

export enum IncidentSeverity {
  Low = 'Low',
  Medium = 'Medium',
  High = 'High',
  Critical = 'Critical',
}

export enum IncidentStatus {
  New = 'New',
  InProgress = 'InProgress',
  UnderReview = 'UnderReview',
  Resolved = 'Resolved',
  Closed = 'Closed',
  Rejected = 'Rejected',
}

// DTOs
export interface QualityIndicator {
  id: string
  code: string
  name: string
  description: string
  category: string
  measurementUnit: string
  dataSource: string
  targetValue?: number
  minimumAcceptable?: number
  maximumAcceptable?: number
  higherIsBetter: boolean
  isActive: boolean
  isAutoCalculated: boolean
  evaluationPeriodDays: number
  regulatoryReference?: string
  responsibleStaff?: {
    id: string
    name: string
  }
  latestValue?: {
    value: number
    measurementDate: string
    status: string
    assessment?: string
  }
}

export interface QualityMetricValue {
  id: string
  qualityIndicatorId: string
  measurementDate: string
  periodStart: string
  periodEnd: string
  value: number
  status: string
  assessment?: string
}

export interface QualityTrend {
  indicatorId: string
  indicatorName: string
  points: TrendPoint[]
  averageValue?: number
  targetValue?: number
}

export interface TrendPoint {
  date: string
  value: number
}

export interface QualityIncident {
  id: string
  incidentNumber: string
  type: string
  title: string
  description: string
  severity: string
  status: string
  patientId?: string
  patient?: {
    id: string
    name: string
  }
  appointmentId?: string
  courseId?: string
  incidentDate: string
  registeredByStaffId: string
  registeredBy?: {
    id: string
    name: string
  }
  resolvedAt?: string
  resolution?: string
  rootCause?: string
  correctiveAction?: string
  preventiveAction?: string
  category?: string
  comments?: Array<{
    id: string
    commentText: string
    isInternal: boolean
    authorStaff: {
      id: string
      name: string
    }
    createdAt: string
  }>
  history?: Array<{
    id: string
    action: string
    oldValue?: string
    newValue?: string
    changedByStaff: {
      id: string
      name: string
    }
    changedAt: string
  }>
}

export interface IncidentComment {
  id: string
  comment: string
  authorStaffId: string
  authorName?: string
  isInternal: boolean
  createdAt: string
}

export interface IncidentHistory {
  id: string
  action: string
  oldValue?: string
  newValue?: string
  description?: string
  changedByStaffId: string
  changedBy?: string
  changedAt: string
}

export interface QualityDashboard {
  periodStart: string
  periodEnd: string
  totalIndicators: number
  indicatorsOnTarget: number
  indicatorsBelowTarget: number
  topIndicators: QualityIndicatorSummary[]
  recentIncidents: IncidentSummary[]
  activePlans: ImprovementPlanSummary[]
  satisfaction?: SatisfactionSummary
}

export interface QualityIndicatorSummary {
  id: string
  name: string
  code: string
  category: string
  currentValue?: number
  targetValue?: number
  status: string
  lastCalculated?: string
  trendPercentage?: number
}

export interface IncidentSummary {
  id: string
  incidentNumber: string
  title: string
  type: string
  severity: string
  status: string
  incidentDate: string
}

export interface ImprovementPlanSummary {
  id: string
  name: string
  status: string
  progress?: number
  startDate: string
  plannedEndDate?: string
}

export interface SatisfactionSummary {
  averageScore?: number
  totalResponses: number
  ratingsDistribution: Record<string, number>
}

export interface IncidentAnalytics {
  totalIncidents: number
  criticalIncidents: number
  resolvedIncidents: number
  openIncidents: number
  averageResolutionTimeHours: number
  byCategory: IncidentByCategory[]
  bySeverity: IncidentBySeverity[]
}

export interface IncidentByCategory {
  category: string
  count: number
  criticalCount: number
}

export interface IncidentBySeverity {
  severity: string
  count: number
}

export interface CreateIndicatorDto {
  code: string
  name: string
  description: string
  category: string
  measurementUnit: string
  dataSource: string
  targetValue?: number
  minimumAcceptable?: number
  maximumAcceptable?: number
  higherIsBetter: boolean
  isActive?: boolean
  isAutoCalculated?: boolean
  evaluationPeriodDays?: number
  regulatoryReference?: string
  qualityStandardId?: string
  responsibleStaffId?: string
  calculationSchedule?: string
}

export interface UpdateIndicatorDto {
  name?: string
  description?: string
  category?: string
  targetValue?: number
  minimumAcceptable?: number
  maximumAcceptable?: number
  isActive?: boolean
  responsibleStaffId?: string
}

export interface CreateIncidentDto {
  type: string
  title: string
  description: string
  severity: string
  patientId?: string
  appointmentId?: string
  courseId?: string
  staffId?: string
  incidentDate?: string
  detectedAt?: string
  category?: string
}

export interface UpdateIncidentStatusDto {
  status: string
  resolution?: string
  rootCause?: string
  correctiveAction?: string
  preventiveAction?: string
  comment?: string
}

export interface CalculateIndicatorDto {
  periodStart?: string
  periodEnd?: string
}

export const qualityControlService = {
  // Dashboard
  async getDashboard(startDate?: string, endDate?: string): Promise<QualityDashboard> {
    const params: any = {}
    if (startDate) params.startDate = startDate
    if (endDate) params.endDate = endDate
    const response = await api.get<QualityDashboard>('/quality-control/dashboard', { params })
    return response.data
  },

  // Indicators
  async getIndicators(category?: string, isActive?: boolean): Promise<QualityIndicator[]> {
    const params: any = {}
    if (category) params.category = category
    if (isActive !== undefined) params.isActive = isActive
    const response = await api.get<QualityIndicator[]>('/quality-control/indicators', { params })
    return response.data
  },

  async getIndicator(id: string): Promise<QualityIndicator> {
    const response = await api.get<QualityIndicator>(`/quality-control/indicators/${id}`)
    return response.data
  },

  async createIndicator(dto: CreateIndicatorDto): Promise<QualityIndicator> {
    const response = await api.post<QualityIndicator>('/quality-control/indicators', dto)
    return response.data
  },

  async updateIndicator(id: string, dto: UpdateIndicatorDto): Promise<QualityIndicator> {
    const response = await api.put<QualityIndicator>(`/quality-control/indicators/${id}`, dto)
    return response.data
  },

  async deleteIndicator(id: string): Promise<void> {
    await api.delete(`/quality-control/indicators/${id}`)
  },

  async calculateIndicator(id: string, dto: CalculateIndicatorDto): Promise<QualityMetricValue> {
    const response = await api.post<QualityMetricValue>(`/quality-control/indicators/${id}/calculate`, dto)
    return response.data
  },

  async getIndicatorTrend(id: string, months: number = 6): Promise<QualityTrend> {
    const response = await api.get<QualityTrend>(`/quality-control/indicators/${id}/trend`, {
      params: { months },
    })
    return response.data
  },

  async getIndicatorValues(id: string, startDate?: string, endDate?: string): Promise<QualityMetricValue[]> {
    const params: any = {}
    if (startDate) params.startDate = startDate
    if (endDate) params.endDate = endDate
    const response = await api.get<QualityMetricValue[]>(`/quality-control/indicators/${id}/values`, { params })
    return response.data
  },

  // Incidents
  async getIncidents(params?: {
    type?: string
    severity?: string
    status?: string
    page?: number
    pageSize?: number
  }): Promise<{ data: QualityIncident[]; total: number; page: number; pageSize: number }> {
    const response = await api.get<{ data: QualityIncident[]; total: number; page: number; pageSize: number }>(
      '/quality-control/incidents',
      { params }
    )
    return response.data
  },

  async getIncident(id: string): Promise<QualityIncident> {
    const response = await api.get<QualityIncident>(`/quality-control/incidents/${id}`)
    return response.data
  },

  async createIncident(dto: CreateIncidentDto): Promise<QualityIncident> {
    const response = await api.post<QualityIncident>('/quality-control/incidents', dto)
    return response.data
  },

  async updateIncidentStatus(id: string, dto: UpdateIncidentStatusDto): Promise<QualityIncident> {
    const response = await api.patch<QualityIncident>(`/quality-control/incidents/${id}/status`, dto)
    return response.data
  },

  async addIncidentComment(id: string, comment: string, isInternal: boolean = true): Promise<IncidentComment> {
    const response = await api.post<IncidentComment>(`/quality-control/incidents/${id}/comments`, {
      comment,
      isInternal,
    })
    return response.data
  },

  // Analytics
  async getIncidentAnalytics(startDate?: string, endDate?: string): Promise<IncidentAnalytics> {
    const params: any = {}
    if (startDate) params.startDate = startDate
    if (endDate) params.endDate = endDate
    const response = await api.get<IncidentAnalytics>('/quality-control/incidents/analytics', { params })
    return response.data
  },

  async getIndicatorsSummary(category?: string): Promise<QualityIndicatorSummary[]> {
    const params: any = {}
    if (category) params.category = category
    const response = await api.get<QualityIndicatorSummary[]>('/quality-control/indicators/summary', { params })
    return response.data
  },
}

