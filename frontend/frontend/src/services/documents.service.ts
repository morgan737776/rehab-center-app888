import { api } from './api'

export interface DocumentDto {
  id: string
  fileName: string
  originalFileName: string
  mimeType: string
  fileSizeBytes: number
  fileSizeKB: number
  version: number
  category: string
  tags?: string
  description?: string
  patientId?: string
  patientName?: string
  createdAt: string
}

export interface DocumentVersionDto {
  id: string
  version: number
  originalFileName: string
  fileSizeBytes: number
  createdAt: string
  isCurrent: boolean
}

export interface UploadDocumentDto {
  patientId?: string
  staffId?: string
  procedureLogId?: string
  previousVersionId?: string
  category?: string
  tags?: string
  description?: string
}

export const documentsService = {
  async getAll(
    patientId?: string,
    staffId?: string,
    category?: string,
    tags?: string
  ): Promise<DocumentDto[]> {
    const response = await api.get<DocumentDto[]>('/documents', {
      params: { patientId, staffId, category, tags },
    })
    return response.data
  },

  async getById(id: string): Promise<DocumentDto> {
    const response = await api.get<DocumentDto>(`/documents/${id}`)
    return response.data
  },

  async upload(file: File, dto: UploadDocumentDto): Promise<DocumentDto> {
    const formData = new FormData()
    formData.append('file', file)
    Object.entries(dto).forEach(([key, value]) => {
      if (value !== undefined && value !== null) {
        formData.append(key, value.toString())
      }
    })

    const response = await api.post<DocumentDto>('/documents/upload', formData, {
      headers: {
        'Content-Type': 'multipart/form-data',
      },
    })
    return response.data
  },

  async download(id: string): Promise<Blob> {
    const response = await api.get(`/documents/${id}/download`, {
      responseType: 'blob',
    })
    return response.data
  },

  async getVersions(id: string): Promise<DocumentVersionDto[]> {
    const response = await api.get<DocumentVersionDto[]>(`/documents/${id}/versions`)
    return response.data
  },

  async delete(id: string): Promise<void> {
    await api.delete(`/documents/${id}`)
  },
}


