import { api } from './api'

export interface PatientSearchResult {
  externalEMKId: string
  lastName: string
  firstName: string
  middleName?: string
  dateOfBirth: string
  snils?: string
  address?: string
  phone?: string
  isSynced: boolean
  localPatientId?: string
}

export interface EMKPatientData {
  externalEMKId: string
  lastName: string
  firstName: string
  middleName?: string
  dateOfBirth: string
  gender: string
  snils?: string
  medicalPolicy?: string
  passportSeries?: string
  passportNumber?: string
  address?: string
  addressLatitude?: number
  addressLongitude?: number
  phone?: string
  email?: string
  medicalHistory?: string
  allergies?: string
  contraindications?: string
  chronicDiseases?: string
  currentMedications?: string
  bloodType?: string
  height?: number
  weight?: number
  diagnoses: Array<{
    code: string
    name: string
    date?: string
    description?: string
  }>
  medications: Array<{
    name: string
    dosage: string
    frequency: string
    startDate?: string
    endDate?: string
  }>
}

export const emkService = {
  /**
   * Поиск пациентов в ЭМК
   */
  async searchPatients(searchTerm: string): Promise<PatientSearchResult[]> {
    try {
      const response = await api.get<PatientSearchResult[]>('/emk/patients/search', {
        params: { searchTerm },
      })
      return response.data
    } catch (error: any) {
      console.error('Ошибка поиска пациентов в ЭМК:', error)
      throw error
    }
  },

  /**
   * Синхронизировать пациента из ЭМК
   */
  async syncPatientFromEMK(externalEMKId: string): Promise<{
    id: string
    lastName: string
    firstName: string
    middleName?: string
    address?: string
    addressLatitude?: number
    addressLongitude?: number
    isEMKSynced: boolean
    lastSyncedWithEMK?: string
  }> {
    try {
      const response = await api.post<{
        id: string
        lastName: string
        firstName: string
        middleName?: string
        address?: string
        addressLatitude?: number
        addressLongitude?: number
        isEMKSynced: boolean
        lastSyncedWithEMK?: string
      }>('/emk/patients/sync', { externalEMKId })
      return response.data
    } catch (error: any) {
      console.error('Ошибка синхронизации пациента из ЭМК:', error)
      throw error
    }
  },

  /**
   * Получить полные данные пациента из ЭМК
   */
  async getPatientData(externalEMKId: string): Promise<EMKPatientData> {
    try {
      const response = await api.get<EMKPatientData>(`/emk/patients/${externalEMKId}`)
      return response.data
    } catch (error: any) {
      console.error('Ошибка получения данных пациента из ЭМК:', error)
      throw error
    }
  },

  /**
   * Синхронизировать визит с ЭМК
   */
  async syncVisitToEMK(visitId: string): Promise<void> {
    try {
      await api.post(`/emk/visits/${visitId}/sync`)
    } catch (error: any) {
      console.error('Ошибка синхронизации визита с ЭМК:', error)
      throw error
    }
  },

  /**
   * Синхронизировать отчет о визите с ЭМК
   */
  async syncVisitReportToEMK(reportId: string): Promise<void> {
    try {
      await api.post(`/emk/visit-reports/${reportId}/sync`)
    } catch (error: any) {
      console.error('Ошибка синхронизации отчета с ЭМК:', error)
      throw error
    }
  },
}






