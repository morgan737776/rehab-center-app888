import { api } from '../api'
import type {
  ClinicalDocument,
  CreateClinicalDocumentDto,
  UpdateClinicalDocumentDto,
  SignClinicalDocumentDto
} from '../../types/clinical.types'

const BASE_URL = '/clinical/clinicaldocuments'

export const clinicalDocumentsService = {
  /**
   * Создать новый клинический документ
   */
  async create(dto: CreateClinicalDocumentDto): Promise<ClinicalDocument> {
    const response = await api.post<ClinicalDocument>(BASE_URL, dto)
    return response.data
  },

  /**
   * Получить клинический документ по ID
   */
  async getById(id: string): Promise<ClinicalDocument> {
    const response = await api.get<ClinicalDocument>(`${BASE_URL}/${id}`)
    return response.data
  },

  /**
   * Получить текущую версию документа
   */
  async getCurrentVersion(id: string): Promise<ClinicalDocument> {
    const response = await api.get<ClinicalDocument>(`${BASE_URL}/${id}/current`)
    return response.data
  },

  /**
   * Получить все версии документа
   */
  async getVersions(id: string): Promise<ClinicalDocument[]> {
    const response = await api.get<ClinicalDocument[]>(`${BASE_URL}/${id}/versions`)
    return response.data
  },

  /**
   * Получить все документы для случая обслуживания
   */
  async getByEncounterId(encounterId: string): Promise<ClinicalDocument[]> {
    const response = await api.get<ClinicalDocument[]>(`${BASE_URL}/encounter/${encounterId}`)
    return response.data
  },

  /**
   * Получить все документы с фильтрами (для группировки по пациентам)
   */
  async getAll(filters?: {
    patientId?: string;
    staffId?: string;
    documentType?: number;
    dateFrom?: string;
    dateTo?: string;
    isSigned?: boolean;
    searchText?: string;
  }): Promise<ClinicalDocument[]> {
    const params: Record<string, string> = {}
    if (filters?.patientId) params.patientId = filters.patientId
    if (filters?.staffId) params.staffId = filters.staffId
    if (filters?.documentType !== undefined) params.documentType = filters.documentType.toString()
    if (filters?.dateFrom) params.dateFrom = filters.dateFrom
    if (filters?.dateTo) params.dateTo = filters.dateTo
    if (filters?.isSigned !== undefined) params.isSigned = filters.isSigned.toString()
    if (filters?.searchText) params.searchText = filters.searchText
    const response = await api.get<ClinicalDocument[]>(`${BASE_URL}/all`, { params })
    return response.data
  },

  /**
   * Обновить клинический документ (создает новую версию)
   */
  async update(id: string, dto: UpdateClinicalDocumentDto): Promise<ClinicalDocument> {
    const response = await api.put<ClinicalDocument>(`${BASE_URL}/${id}`, dto)
    return response.data
  },

  /**
   * Подписать клинический документ
   */
  async sign(id: string, dto?: SignClinicalDocumentDto): Promise<ClinicalDocument> {
    const signDto = dto || { documentId: id, signedByStaffId: '' }
    if (!signDto.documentId) signDto.documentId = id
    const response = await api.post<ClinicalDocument>(`${BASE_URL}/${id}/sign`, signDto)
    return response.data
  },

  /**
   * Поиск документов по тексту (full-text search)
   */
  async search(searchText: string, patientId?: string): Promise<ClinicalDocument[]> {
    const params: Record<string, string> = { searchText }
    if (patientId) params.patientId = patientId
    const response = await api.get<ClinicalDocument[]>(`${BASE_URL}/search`, { params })
    return response.data
  },

  /**
   * Получить предпросмотр документа для печати (HTML)
   */
  async getPreview(id: string): Promise<string> {
    const response = await api.get<string>(`${BASE_URL}/${id}/preview`, {
      responseType: 'text',
    })
    return response.data
  },

  /**
   * Экспорт документа в PDF
   */
  async exportToPdf(id: string): Promise<Blob> {
    const response = await api.get(`${BASE_URL}/${id}/export/pdf`, {
      responseType: 'blob',
    })
    return response.data
  },

  /**
   * Экспорт документа в DOCX
   */
  async exportToDocx(id: string): Promise<Blob> {
    const response = await api.get(`${BASE_URL}/${id}/export/docx`, {
      responseType: 'blob',
    })
    return response.data
  },

  /**
   * Получить последние значения из предыдущего осмотра пациента
   */
  async getLastValues(patientId: string, excludeDocumentId?: string): Promise<import('../../types/clinical.types').LastDocumentValuesDto | null> {
    const params = excludeDocumentId ? { excludeDocumentId } : {}
    try {
      const response = await api.get<import('../../types/clinical.types').LastDocumentValuesDto>(
        `${BASE_URL}/patient/${patientId}/last-values`,
        { params }
      )
      return response.data
    } catch (error: any) {
      if (error?.response?.status === 404) {
        return null
      }
      throw error
    }
  },
}

