import { api } from './api'

export interface VisitReportDto {
  id: string
  visitId: string
  reportText: string
  reportDate: string
  staffSignatureDate?: string
  patientSignatureDate?: string
  recommendations?: string
  syncedToEMK: boolean
  syncedToEMKDate?: string
  emkSyncError?: string
  hasStaffSignature: boolean
  hasPatientSignature: boolean
  mediaFilesCount: number
  mediaFiles?: MediaFileDto[]
}

export interface MediaFileDto {
  id: string
  type: string
  fileName: string
  filePath: string
  thumbnailPath?: string
  fileSizeBytes: number
  mimeType?: string
  capturedAt?: string
  latitude?: number
  longitude?: number
  description?: string
  containsPersonalData: boolean
  patientConsentGiven: boolean
}

export interface CreateVisitReportDto {
  reportText: string
  recommendations?: string
  procedureResults?: object
  dataProtectionCompliant?: boolean
  consentDate?: string
}

export interface UpdateVisitReportDto {
  reportText?: string
  recommendations?: string
  procedureResults?: object
}

export const visitReportsService = {
  async getByVisit(visitId: string): Promise<VisitReportDto> {
    const response = await api.get<VisitReportDto>(`/visit-reports/visit/${visitId}`)
    return response.data
  },

  async create(visitId: string, data: CreateVisitReportDto): Promise<VisitReportDto> {
    const response = await api.post<VisitReportDto>(`/visit-reports/visit/${visitId}`, data)
    return response.data
  },

  async update(id: string, data: UpdateVisitReportDto): Promise<void> {
    await api.put(`/visit-reports/${id}`, data)
  },

  async addStaffSignature(id: string, signature: string): Promise<void> {
    await api.post(`/visit-reports/${id}/signature/staff`, { signature })
  },

  async addPatientSignature(id: string, signature: string): Promise<void> {
    await api.post(`/visit-reports/${id}/signature/patient`, { signature })
  },

  async syncToEMK(id: string): Promise<void> {
    await api.post(`/visit-reports/${id}/sync-emk`)
  },

  async uploadMedia(visitId: string, file: File, description?: string): Promise<MediaFileDto> {
    const formData = new FormData()
    formData.append('file', file)
    if (description) formData.append('description', description)

    const response = await api.post<MediaFileDto>(`/visit-reports/visit/${visitId}/media`, formData, {
      headers: {
        'Content-Type': 'multipart/form-data',
      },
    })
    return response.data
  },
}






