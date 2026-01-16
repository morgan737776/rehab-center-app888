import { api } from './api'

export interface DocumentTemplate {
  id: string
  name: string
  category: string
  description?: string
  templateType: string
  fields?: Array<{ name: string; label?: string; type?: string }>
}

export interface GeneratedDocument {
  id: string
  documentNumber: string
  documentType: string
  templateName?: string
  patient?: { id: string; name: string }
  courseId?: string
  isSigned: boolean
  signedDate?: string
  signedByStaff?: { id: string; name: string }
  createdAt: string
  generatedContent?: string
  dataJson?: string
}

export interface GenerateDocumentDto {
  templateId: string
  patientId?: string
  courseId?: string
  data?: Record<string, any>
}

export interface UpdateDocumentDto {
  content?: string
  data?: Record<string, any>
}

export interface CreateVersionDto {
  content?: string
  data?: Record<string, any>
}

export const documentGenerationService = {
  async getTemplates(category?: string): Promise<DocumentTemplate[]> {
    const response = await api.get<DocumentTemplate[]>('/document-generation/templates', {
      params: category ? { category } : undefined,
    })
    return response.data
  },

  async generate(dto: GenerateDocumentDto): Promise<GeneratedDocument> {
    const response = await api.post<GeneratedDocument>('/document-generation/generate', dto)
    return response.data
  },

  async getGeneratedDocuments(patientId?: string, courseId?: string): Promise<GeneratedDocument[]> {
    const response = await api.get<GeneratedDocument[]>('/document-generation/generated', {
      params: { patientId, courseId },
    })
    return response.data
  },

  async getGeneratedDocument(id: string): Promise<GeneratedDocument> {
    const response = await api.get<GeneratedDocument>(`/document-generation/generated/${id}`)
    return response.data
  },

  async updateDocument(id: string, dto: UpdateDocumentDto): Promise<GeneratedDocument> {
    const response = await api.put<GeneratedDocument>(`/document-generation/generated/${id}`, dto)
    return response.data
  },

  async createVersion(id: string, dto?: CreateVersionDto): Promise<GeneratedDocument> {
    const response = await api.post<GeneratedDocument>(`/document-generation/generated/${id}/version`, dto)
    return response.data
  },

  async getVersions(id: string): Promise<Array<{ id: string; documentNumber: string; createdAt: string; isSigned: boolean }>> {
    const response = await api.get(`/document-generation/generated/${id}/versions`)
    return response.data
  },

  async signDocument(id: string, signingMethod: string = 'Digital'): Promise<void> {
    await api.post(`/document-generation/generated/${id}/sign`, { signingMethod })
  },

  async download(id: string, format: 'html' | 'pdf' = 'html'): Promise<Blob> {
    const response = await api.get(`/document-generation/generated/${id}/download`, {
      params: { format },
      responseType: 'blob',
    })
    return response.data
  },

  async getPreview(id: string): Promise<string> {
    const response = await api.get(`/document-generation/generated/${id}/preview`, {
      responseType: 'text',
    })
    return response.data
  },

  async exportToPdf(id: string): Promise<Blob> {
    const response = await api.get(`/document-generation/generated/${id}/export/pdf`, {
      responseType: 'blob',
    })
    return response.data
  },

  async exportToDocx(id: string): Promise<Blob> {
    const response = await api.get(`/document-generation/generated/${id}/export/docx`, {
      responseType: 'blob',
    })
    return response.data
  },
}





