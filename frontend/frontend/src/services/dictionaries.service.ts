import { api } from './api'

export interface DictionaryItem {
  id: string
  code?: string
  name: string
  description?: string
  type?: string
  isActive: boolean
  coursesCount?: number
}

export interface DictionaryListResponse {
  items: DictionaryItem[]
  total: number
  page: number
  pageSize: number
}

export interface CreateDictionaryDto {
  code?: string
  name: string
  description?: string
  type?: string
  isActive?: boolean
}

export const dictionariesService = {
  // ICD10
  async getICD10Codes(search?: string, page = 1, pageSize = 50): Promise<DictionaryListResponse> {
    const response = await api.get<DictionaryListResponse>('/dictionaries/icd10', {
      params: { search, page, pageSize },
    })
    return response.data
  },

  async createICD10Code(dto: CreateDictionaryDto): Promise<DictionaryItem> {
    const response = await api.post<DictionaryItem>('/dictionaries/icd10', dto)
    return response.data
  },

  async updateICD10Code(id: string, dto: Partial<CreateDictionaryDto>): Promise<DictionaryItem> {
    const response = await api.put<DictionaryItem>(`/dictionaries/icd10/${id}`, dto)
    return response.data
  },

  async deleteICD10Code(id: string): Promise<void> {
    await api.delete(`/dictionaries/icd10/${id}`)
  },

  // ICF
  async getICFCodes(search?: string, page = 1, pageSize = 50): Promise<DictionaryListResponse> {
    const response = await api.get<DictionaryListResponse>('/dictionaries/icf', {
      params: { search, page, pageSize },
    })
    return response.data
  },

  async createICFCode(dto: CreateDictionaryDto): Promise<DictionaryItem> {
    const response = await api.post<DictionaryItem>('/dictionaries/icf', dto)
    return response.data
  },

  async updateICFCode(id: string, dto: Partial<CreateDictionaryDto>): Promise<DictionaryItem> {
    const response = await api.put<DictionaryItem>(`/dictionaries/icf/${id}`, dto)
    return response.data
  },

  async deleteICFCode(id: string): Promise<void> {
    await api.delete(`/dictionaries/icf/${id}`)
  },

  // Programs
  async getPrograms(search?: string, page = 1, pageSize = 50): Promise<DictionaryListResponse> {
    const response = await api.get<DictionaryListResponse>('/dictionaries/programs', {
      params: { search, page, pageSize },
    })
    return response.data
  },

  async createProgram(dto: CreateDictionaryDto): Promise<DictionaryItem> {
    const response = await api.post<DictionaryItem>('/dictionaries/programs', dto)
    return response.data
  },

  async updateProgram(id: string, dto: Partial<CreateDictionaryDto>): Promise<DictionaryItem> {
    const response = await api.put<DictionaryItem>(`/dictionaries/programs/${id}`, dto)
    return response.data
  },

  async deleteProgram(id: string): Promise<void> {
    await api.delete(`/dictionaries/programs/${id}`)
  },

  // Bulk import
  async bulkImportICD10(items: Array<{ code: string; description?: string; name?: string }>): Promise<{ message: string; imported?: number; updated?: number; skipped?: number; total?: number }> {
    const response = await api.post<{ message: string; imported?: number; updated?: number; skipped?: number; total?: number }>('/dictionaries/icd10/bulk', { items })
    return response.data
  },

  // Import from CSV file
  async importICD10FromCSV(file: File): Promise<{ message: string; imported?: number; updated?: number; skipped?: number; total?: number; errors?: string[]; totalErrors?: number }> {
    const formData = new FormData()
    formData.append('file', file)
    const response = await api.post<{ message: string; imported?: number; updated?: number; skipped?: number; total?: number; errors?: string[]; totalErrors?: number }>('/dictionaries/icd10/import-csv', formData, {
      headers: {
        'Content-Type': 'multipart/form-data',
      },
    })
    return response.data
  },

  // Drugs
  async getDrugs(search?: string, page = 1, pageSize = 50): Promise<DictionaryListResponse> {
    const response = await api.get<DictionaryListResponse>('/dictionaries/drugs', {
      params: { search, page, pageSize },
    })
    return response.data
  },

  async getDrug(id: string): Promise<any> {
    const response = await api.get(`/dictionaries/drugs/${id}`)
    return response.data
  },

  async createDrug(dto: any): Promise<any> {
    const response = await api.post('/dictionaries/drugs', dto)
    return response.data
  },

  async updateDrug(id: string, dto: any): Promise<any> {
    const response = await api.put(`/dictionaries/drugs/${id}`, dto)
    return response.data
  },

  async deleteDrug(id: string): Promise<void> {
    await api.delete(`/dictionaries/drugs/${id}`)
  },

  async getDrugInteractions(drugId: string, page = 1, pageSize = 50): Promise<DictionaryListResponse> {
    const response = await api.get<DictionaryListResponse>(`/dictionaries/drugs/${drugId}/interactions`, {
      params: { page, pageSize },
    })
    return response.data
  },

  async createDrugInteraction(dto: any): Promise<any> {
    const response = await api.post('/dictionaries/drugs/interactions', dto)
    return response.data
  },

  async updateDrugInteraction(id: string, dto: any): Promise<any> {
    const response = await api.put(`/dictionaries/drugs/interactions/${id}`, dto)
    return response.data
  },

  async deleteDrugInteraction(id: string): Promise<void> {
    await api.delete(`/dictionaries/drugs/interactions/${id}`)
  },

  async importDrugsFromCSV(file: File): Promise<{ message: string; imported?: number; updated?: number; skipped?: number; total?: number; errors?: string[]; totalErrors?: number }> {
    const formData = new FormData()
    formData.append('file', file)
    const response = await api.post<{ message: string; imported?: number; updated?: number; skipped?: number; total?: number; errors?: string[]; totalErrors?: number }>('/dictionaries/drugs/import-csv', formData, {
      headers: {
        'Content-Type': 'multipart/form-data',
      },
    })
    return response.data
  },

  // Import ICF from CSV
  async importICFFromCSV(file: File): Promise<{ message: string; imported?: number; updated?: number; skipped?: number; total?: number; errors?: string[]; totalErrors?: number }> {
    const formData = new FormData()
    formData.append('file', file)
    const response = await api.post<{ message: string; imported?: number; updated?: number; skipped?: number; total?: number; errors?: string[]; totalErrors?: number }>('/dictionaries/icf/import-csv', formData, {
      headers: {
        'Content-Type': 'multipart/form-data',
      },
    })
    return response.data
  },

  // Import Programs from CSV
  async importProgramsFromCSV(file: File): Promise<{ message: string; imported?: number; updated?: number; skipped?: number; total?: number; errors?: string[]; totalErrors?: number }> {
    const formData = new FormData()
    formData.append('file', file)
    const response = await api.post<{ message: string; imported?: number; updated?: number; skipped?: number; total?: number; errors?: string[]; totalErrors?: number }>('/dictionaries/programs/import-csv', formData, {
      headers: {
        'Content-Type': 'multipart/form-data',
      },
    })
    return response.data
  },
}


