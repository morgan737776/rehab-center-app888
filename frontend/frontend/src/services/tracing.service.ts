import { api } from './api'

export interface TraceLog {
  id: string
  timestamp: string
  action: string
  entityType: string
  entityId?: string
  userId: string
  userName?: string
  ipAddress?: string
  changesJson?: string
  type: 'AuditLog'
}

export interface TraceResult {
  correlationId: string
  requestedAt: string
  requestedBy?: string
  totalRecords: number
  timeRange?: {
    start: string
    end: string
    duration: number
  }
  logs: TraceLog[]
  summary: {
    totalActions: number
    uniqueUsers: number
    uniqueEntities: string[]
    actions: Array<{ action: string; count: number }>
  }
}

export interface TraceSearchResult {
  totalCount: number
  page: number
  pageSize: number
  totalPages: number
  traces: Array<{
    correlationId: string
    firstAction?: string
    lastAction?: string
    totalActions: number
    actions: string[]
  }>
}

export const tracingService = {
  /**
   * Получить полную трассировку по Correlation ID
   */
  async getTrace(correlationId: string): Promise<TraceResult> {
    const response = await api.get<TraceResult>(`/tracing/${correlationId}`)
    return response.data
  },

  /**
   * Поиск трассировок по критериям
   */
  async searchTraces(params: {
    userId?: string
    action?: string
    entityType?: string
    entityId?: string
    startDate?: string
    endDate?: string
    page?: number
    pageSize?: number
  }): Promise<TraceSearchResult> {
    const response = await api.get<TraceSearchResult>('/tracing/search', { params })
    return response.data
  },

  /**
   * Получить статистику по трассировкам
   */
  async getStats(params?: {
    startDate?: string
    endDate?: string
  }): Promise<any> {
    const response = await api.get('/tracing/stats', { params })
    return response.data
  }
}

