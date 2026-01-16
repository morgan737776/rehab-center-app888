import { api } from './api'

export interface MedicalHistoryEntryDto {
  id: string
  entryType: string
  title: string
  description?: string
  entryDate: string
  category?: string
  tags?: string[]
  createdBy?: string
  createdByStaffId?: string
  relatedDiagnosis?: {
    id: string
    icd10Code: string
    icd10Description?: string
  }
  relatedAppointment?: {
    id: string
    scheduledDateTime: string
  }
  relatedCourse?: {
    id: string
    startDate: string
  }
  relatedDocument?: {
    id: string
    fileName: string
    category: string
  }
  vitalSignsJson?: string
  createdAt: string
}

export interface MedicalHistoryListResponse {
  items: MedicalHistoryEntryDto[]
  total: number
  page: number
  pageSize: number
}

export interface CreateMedicalHistoryEntryDto {
  patientId: string
  entryType: string
  title: string
  description?: string
  entryDate?: string
  category?: string
  tags?: string[]
  createdByStaffId?: string
  relatedDiagnosisId?: string
  relatedAppointmentId?: string
  relatedCourseId?: string
  relatedDocumentId?: string
  vitalSignsJson?: any
}

export interface UpdateMedicalHistoryEntryDto {
  entryType?: string
  title?: string
  description?: string
  entryDate?: string
  category?: string
  tags?: string[]
  relatedDiagnosisId?: string
  relatedAppointmentId?: string
  relatedCourseId?: string
  relatedDocumentId?: string
  vitalSignsJson?: any
}

export const medicalHistoryService = {
  async getByPatient(
    patientId: string,
    filters?: {
      entryType?: string
      category?: string
      startDate?: string
      endDate?: string
      page?: number
      pageSize?: number
    }
  ): Promise<MedicalHistoryListResponse> {
    const response = await api.get<MedicalHistoryListResponse>(
      `/medicalhistory/patient/${patientId}`,
      {
        params: filters,
      }
    )
    return response.data
  },

  async getById(id: string): Promise<MedicalHistoryEntryDto> {
    const response = await api.get<MedicalHistoryEntryDto>(`/medicalhistory/${id}`)
    return response.data
  },

  async getTimeline(
    patientId: string,
    startDate?: string,
    endDate?: string
  ): Promise<Array<{ date: string; entries: MedicalHistoryEntryDto[] }>> {
    const response = await api.get<Array<{ date: string; entries: MedicalHistoryEntryDto[] }>>(
      `/medicalhistory/patient/${patientId}/timeline`,
      {
        params: { startDate, endDate },
      }
    )
    return response.data
  },

  async getSummary(patientId: string): Promise<{
    totalEntries: number
    byType: Array<{ type: string; count: number }>
    byCategory: Array<{ category: string; count: number }>
    lastEntry?: { entryDate: string; entryType: string; title: string }
  }> {
    const response = await api.get(`/medicalhistory/patient/${patientId}/summary`)
    return response.data
  },

  async create(dto: CreateMedicalHistoryEntryDto): Promise<MedicalHistoryEntryDto> {
    const response = await api.post<MedicalHistoryEntryDto>('/medicalhistory', dto)
    return response.data
  },

  async update(id: string, dto: UpdateMedicalHistoryEntryDto): Promise<MedicalHistoryEntryDto> {
    const response = await api.put<MedicalHistoryEntryDto>(`/medicalhistory/${id}`, dto)
    return response.data
  },

  async delete(id: string): Promise<void> {
    await api.delete(`/medicalhistory/${id}`)
  },
}


