import { api } from './api'

export interface ProcedureLogDto {
  id: string
  appointmentId: string
  patientId: string
  patientName: string
  serviceName: string
  completedDateTime: string
  actualDurationMinutes: number
  scheduledDurationMinutes: number
  observations?: string
  patientResponse?: string
  recommendations?: string
  nextActions?: string
  completedByStaffId: string
  completedByStaffName: string
  sessionMetricsJson?: string
}

export interface CreateProcedureLogDto {
  appointmentId: string
  completedDateTime?: string
  actualDurationMinutes: number
  actualStartTime?: string
  observations?: string
  patientResponse?: string
  sessionMetricsJson?: string
  recommendations?: string
  nextActions?: string
}

export const procedureLogsService = {
  async getAll(
    startDate?: Date,
    endDate?: Date,
    patientId?: string,
    staffId?: string
  ): Promise<ProcedureLogDto[]> {
    const response = await api.get<ProcedureLogDto[]>('/procedurelogs', {
      params: {
        startDate: startDate?.toISOString(),
        endDate: endDate?.toISOString(),
        patientId,
        staffId,
      },
    })
    return response.data
  },

  async getById(id: string): Promise<ProcedureLogDto> {
    const response = await api.get<ProcedureLogDto>(`/procedurelogs/${id}`)
    return response.data
  },

  async create(data: CreateProcedureLogDto): Promise<ProcedureLogDto> {
    const response = await api.post<ProcedureLogDto>('/procedurelogs', data)
    return response.data
  },

  async update(id: string, data: Partial<CreateProcedureLogDto>): Promise<ProcedureLogDto> {
    const response = await api.put<ProcedureLogDto>(`/procedurelogs/${id}`, data)
    return response.data
  },
}


