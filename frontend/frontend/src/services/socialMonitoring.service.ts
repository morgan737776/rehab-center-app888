import { api } from './api'

// Enums
export enum CallRecordStatus {
  New = 0,
  ScreeningAssigned = 1,
  ScreeningPassed = 2,
  ScreeningRejected = 3,
  MedicalCommissionAssigned = 4,
  MedicalCommissionPassed = 5,
  MedicalCommissionRejected = 6,
  Blacklisted = 7,
  Cancelled = 8
}

export enum CommitteeType {
  Screening = 0,
  MedicalCommission = 1
}

export enum CommitteeFloor {
  Commission1 = 1,  // 1 комиссия
  Commission2 = 2,  // 2 комиссия
  Commission3 = 3   // 3 комиссия
}

export enum CommitteeAppointmentStatus {
  Scheduled = 0,
  InProgress = 1,
  Completed = 2,
  Cancelled = 3,
  NoShow = 4
}

export enum WaitingListPriority {
  Low = 0,
  Normal = 1,
  High = 2,
  Urgent = 3
}

// DTOs
export interface CallRecord {
  id: string
  callNumber: string
  firstName: string
  lastName: string
  middleName?: string
  phone?: string
  email?: string
  address?: string
  addressLatitude?: number
  addressLongitude?: number
  disabilityInfo?: string
  diseaseInfo?: string
  icd10Code?: string
  status: CallRecordStatus
  operatorId: string
  operator?: {
    id: string
    firstName: string
    lastName: string
  }
  notes?: string
  patientId?: string
  patient?: {
    id: string
    firstName: string
    lastName: string
    middleName?: string
    fullName: string
  }
  audioFilePath?: string
  transcription?: string
  callDateTime: string
  createdAt: string
  updatedAt?: string
}

export interface CreateCallRecordDto {
  firstName: string
  lastName: string
  middleName?: string
  dateOfBirth?: string
  gender?: number
  phone?: string
  email?: string
  address?: string
  addressLatitude?: number
  addressLongitude?: number
  disabilityInfo?: string
  diseaseInfo?: string
  icd10Code?: string
  notes?: string
  callDateTime?: string
  patientId?: string
}

export interface UpdateCallRecordDto {
  firstName: string
  lastName: string
  middleName?: string
  phone?: string
  email?: string
  address?: string
  addressLatitude?: number
  addressLongitude?: number
  disabilityInfo?: string
  diseaseInfo?: string
  icd10Code?: string
  status: CallRecordStatus
  notes?: string
  patientId?: string
}

export interface CommitteeAppointment {
  id: string
  committeeType: CommitteeType
  floor: CommitteeFloor
  scheduledDateTime: string
  actualStartDateTime?: string
  actualEndDateTime?: string
  status?: CommitteeAppointmentStatus
  callRecordId?: string
  patientId?: string
  isPassed?: boolean | null
  resultNotes?: string | null
  resultDate?: string
  committeeMembers?: CommitteeMember[]
  callRecord?: {
    id: string
    callNumber: string
    firstName: string
    lastName: string
    middleName?: string
    phone?: string
    email?: string
    address?: string
    notes?: string
    callDateTime: string
  }
  patient?: {
    id: string
    fullName: string
  } | null
  waitingListEntryId?: string
}

export interface CommitteeMember {
  id: string
  committeeAppointmentId: string
  staffId: string
  staff?: {
    id: string
    fullName: string
  }
  role: string
  isPresent: boolean
  notes?: string
}

export interface TimeSlot {
  startTime: string
  endTime: string
  isAvailable: boolean
  existingAppointment?: CommitteeAppointment
}

export interface WaitingListEntry {
  id: string
  committeeType: CommitteeType
  floor: CommitteeFloor
  priority: WaitingListPriority
  callRecordId: string
  isActive: boolean
  assignedDate?: string
  notes?: string
}

export interface Blacklist {
  id: string
  firstName: string
  lastName: string
  middleName?: string
  phone?: string
  committeeAppointmentId?: string
  notes?: string
  isActive: boolean
}

export interface CallRecordsResponse {
  data: CallRecord[]
  totalCount: number
  page: number
  pageSize: number
  totalPages: number
}

export interface BookCommitteeDto {
  callRecordId: string
  floor: CommitteeFloor
  scheduledDateTime: string
}

export interface CompleteCommitteeDto {
  isPassed: boolean
  resultNotes?: string
}

export interface UpdateCommitteeAppointmentDto {
  callRecordId?: string
  patientId?: string
  committeeType?: CommitteeType
  floor?: CommitteeFloor
  scheduledDateTime?: string
  status?: CommitteeAppointmentStatus
  isPassed?: boolean
  resultNotes?: string
  resultDate?: string
}

export interface AddCommitteeMemberDto {
  staffId: string
  role: string
}

export interface AddToBlacklistDto {
  reason: string
  notes?: string
}

export const socialMonitoringService = {
  async getCallRecords(params: {
    page?: number
    pageSize?: number
    search?: string
    status?: CallRecordStatus
    operatorId?: string
    startDate?: Date
    endDate?: Date
  }): Promise<CallRecordsResponse> {
    const queryParams: any = {}
    if (params.page !== undefined) queryParams.page = params.page
    if (params.pageSize !== undefined) queryParams.pageSize = params.pageSize
    if (params.search) queryParams.search = params.search
    if (params.status !== undefined) queryParams.status = params.status
    if (params.operatorId) queryParams.operatorId = params.operatorId
    if (params.startDate) queryParams.startDate = params.startDate.toISOString()
    if (params.endDate) queryParams.endDate = params.endDate.toISOString()

    try {
      const response = await api.get<CallRecordsResponse>('/social-monitoring/calls', { params: queryParams })
      return response.data
    } catch (error: any) {
      if (error.response?.status === 404 || error.response?.status === 500) {
        console.warn('API social-monitoring/calls недоступен:', error.response?.status)
        return {
          data: [],
          totalCount: 0,
          page: queryParams.page ?? 1,
          pageSize: queryParams.pageSize ?? 20,
          totalPages: 0,
        }
      }
      throw error
    }
  },

  async getCallRecordById(id: string): Promise<CallRecord> {
    const response = await api.get<CallRecord>(`/social-monitoring/calls/${id}`)
    return response.data
  },

  async getCallRecordsByPatientId(patientId: string): Promise<CallRecord[]> {
    const response = await api.get<CallRecord[]>(`/social-monitoring/calls/patient/${patientId}`)
    return response.data
  },

  async createCallRecord(dto: CreateCallRecordDto): Promise<CallRecord> {
    console.log('Отправка данных на сервер:', JSON.stringify(dto, null, 2))
    try {
      const response = await api.post<CallRecord>('/social-monitoring/calls', dto)
      console.log('Ответ от сервера при создании звонка:', response.data)
      console.log('Статус ответа:', response.status)
      return response.data
    } catch (error: any) {
      console.error('Ошибка при создании записи звонка:', error)
      console.error('Response data:', error.response?.data)
      console.error('Статус:', error.response?.status)
      console.error('Полный ответ:', error.response)
      throw error
    }
  },

  async updateCallRecord(id: string, dto: UpdateCallRecordDto): Promise<CallRecord> {
    const response = await api.put<CallRecord>(`/social-monitoring/calls/${id}`, dto)
    return response.data
  },

  async deleteCallRecord(id: string): Promise<void> {
    await api.delete(`/social-monitoring/calls/${id}`)
  },

  async exportCallRecords(params: {
    format?: 'excel' | 'pdf'
    startDate?: Date
    endDate?: Date
    status?: CallRecordStatus
  }): Promise<Blob> {
    const queryParams: any = {}
    if (params.format) queryParams.format = params.format
    if (params.startDate) queryParams.startDate = params.startDate.toISOString()
    if (params.endDate) queryParams.endDate = params.endDate.toISOString()
    if (params.status !== undefined) queryParams.status = params.status

    const response = await api.get('/social-monitoring/calls/export', {
      params: queryParams,
      responseType: 'blob',
    })
    return response.data
  },

  async getBlacklist(): Promise<Blacklist[]> {
    try {
      const response = await api.get<Blacklist[]>('/social-monitoring/blacklist')
      return response.data
    } catch (error: any) {
      if (error.response?.status === 404 || error.response?.status === 500) {
        console.warn('API social-monitoring/blacklist недоступен:', error.response?.status)
        return []
      }
      throw error
    }
  },

  async addToBlacklistFromCall(callRecordId: string, dto: AddToBlacklistDto): Promise<void> {
    await api.post(`/social-monitoring/blacklist/from-call/${callRecordId}`, dto)
  },

  async removeFromBlacklist(id: string): Promise<void> {
    await api.delete(`/social-monitoring/blacklist/${id}`)
  },

  async getWaitingList(params?: {
    committeeType?: CommitteeType
    floor?: CommitteeFloor
    onlyActive?: boolean
  }): Promise<WaitingListEntry[]> {
    const queryParams: any = {}
    if (params?.committeeType !== undefined) queryParams.committeeType = params.committeeType
    if (params?.floor !== undefined) queryParams.floor = params.floor
    if (params?.onlyActive !== undefined) queryParams.onlyActive = params.onlyActive

    try {
      const response = await api.get<WaitingListEntry[]>('/social-monitoring/waiting-list', { params: queryParams })
      return response.data
    } catch (error: any) {
      if (error.response?.status === 404 || error.response?.status === 500) {
        console.warn('API social-monitoring/waiting-list недоступен:', error.response?.status)
        return []
      }
      throw error
    }
  },

  async removeFromWaitingList(id: string): Promise<void> {
    await api.delete(`/social-monitoring/waiting-list/${id}`)
  },

  // ===== Committees (ОК/ВК) =====
  async createPatientFromCall(callRecordId: string) {
    const res = await api.post(`/social-monitoring/calls/${callRecordId}/create-patient`)
    return res.data
  },

  async getSchedule(params: {
    committeeType?: CommitteeType
    floor?: CommitteeFloor
    startDate?: Date
    endDate?: Date
  }): Promise<CommitteeAppointment[]> {
    const queryParams: any = {}
    if (params.committeeType !== undefined) queryParams.committeeType = params.committeeType
    if (params.floor !== undefined) queryParams.floor = params.floor
    if (params.startDate) queryParams.startDate = params.startDate.toISOString()
    if (params.endDate) queryParams.endDate = params.endDate.toISOString()

    try {
      const res = await api.get<CommitteeAppointment[]>('/committees/schedule', { params: queryParams })
      return res.data
    } catch (error: any) {
      if (error.response?.status === 404 || error.response?.status === 500) {
        console.warn('API committees/schedule недоступен:', error.response?.status)
        return []
      }
      throw error
    }
  },

  async getAvailableSlots(committeeType: CommitteeType, floor: CommitteeFloor, date: Date): Promise<TimeSlot[]> {
    const params = {
      committeeType,
      floor,
      date: date.toISOString(),
    }
    try {
      const res = await api.get<TimeSlot[]>('/committees/slots', { params })
      return res.data
    } catch (error: any) {
      if (error.response?.status === 404 || error.response?.status === 500) {
        console.warn('API committees/slots недоступен:', error.response?.status)
        return []
      }
      throw error
    }
  },

  async bookScreening(dto: BookCommitteeDto): Promise<CommitteeAppointment> {
    const res = await api.post<CommitteeAppointment>('/committees/screening', dto)
    return res.data
  },

  async bookMedicalCommission(dto: BookCommitteeDto): Promise<CommitteeAppointment> {
    const res = await api.post<CommitteeAppointment>('/committees/medical-commission', dto)
    return res.data
  },

  async updateAppointment(id: string, dto: UpdateCommitteeAppointmentDto): Promise<CommitteeAppointment> {
    const res = await api.put<CommitteeAppointment>(`/committees/${id}`, dto)
    return res.data
  },
}
