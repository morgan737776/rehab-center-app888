import { api } from './api'

// Члены семьи
export interface PatientFamilyMemberDto {
  id: string
  patientId: string
  fullName: string
  relation: string
  dateOfBirth?: string
  phone?: string
  email?: string
  address?: string
  priority: number
  healthStatus?: string
  notes?: string
  createdAt: string
}

export interface CreatePatientFamilyMemberDto {
  patientId: string
  fullName: string
  relation: string
  dateOfBirth?: string
  phone?: string
  email?: string
  address?: string
  priority?: number
  healthStatus?: string
  notes?: string
}

// Госпитализации
export interface PatientHospitalizationDto {
  id: string
  patientId: string
  admissionDate: string
  dischargeDate?: string
  medicalInstitution: string
  department?: string
  reason: string
  admissionDiagnosis?: string
  dischargeDiagnosis?: string
  treatment?: string
  outcome?: string
  notes?: string
  createdAt: string
}

export interface CreatePatientHospitalizationDto {
  patientId: string
  admissionDate: string
  dischargeDate?: string
  medicalInstitution: string
  department?: string
  reason: string
  admissionDiagnosis?: string
  dischargeDiagnosis?: string
  treatment?: string
  outcome?: string
  notes?: string
}

// Операции
export interface PatientSurgeryDto {
  id: string
  patientId: string
  surgeryDate: string
  surgeryType: string
  medicalInstitution: string
  surgeon?: string
  indication: string
  outcome?: string
  complications?: string
  notes?: string
  createdAt: string
}

export interface CreatePatientSurgeryDto {
  patientId: string
  surgeryDate: string
  surgeryType: string
  medicalInstitution: string
  surgeon?: string
  indication: string
  outcome?: string
  complications?: string
  notes?: string
}

// ТСР
export interface PatientTSRDto {
  id: string
  patientId: string
  name: string
  type: string
  receivedDate?: string
  expiryDate?: string
  serialNumber?: string
  manufacturer?: string
  status: string
  needsReplacement: boolean
  lastServiceDate?: string
  notes?: string
  createdAt: string
}

export interface CreatePatientTSRDto {
  patientId: string
  name: string
  type: string
  receivedDate?: string
  expiryDate?: string
  serialNumber?: string
  manufacturer?: string
  status?: string
  needsReplacement?: boolean
  lastServiceDate?: string
  notes?: string
}

// События
export interface PatientEventDto {
  id: string
  patientId: string
  eventType: number
  eventDate: string
  description: string
  location?: string
  consequences?: string
  actionsTaken?: string
  reportedByStaffId?: string
  notes?: string
  createdAt: string
}

export interface CreatePatientEventDto {
  patientId: string
  eventType: number
  eventDate: string
  description: string
  location?: string
  consequences?: string
  actionsTaken?: string
  notes?: string
}

// Сервисы
export const patientFamilyMembersService = {
  async getAll(patientId: string): Promise<PatientFamilyMemberDto[]> {
    const response = await api.get<PatientFamilyMemberDto[]>(`/patients/${patientId}/family-members`)
    return response.data
  },

  async getById(patientId: string, id: string): Promise<PatientFamilyMemberDto> {
    const response = await api.get<PatientFamilyMemberDto>(`/patients/${patientId}/family-members/${id}`)
    return response.data
  },

  async create(patientId: string, data: CreatePatientFamilyMemberDto): Promise<PatientFamilyMemberDto> {
    const response = await api.post<PatientFamilyMemberDto>(`/patients/${patientId}/family-members`, data)
    return response.data
  },

  async update(patientId: string, id: string, data: Partial<CreatePatientFamilyMemberDto>): Promise<PatientFamilyMemberDto> {
    const response = await api.put<PatientFamilyMemberDto>(`/patients/${patientId}/family-members/${id}`, data)
    return response.data
  },

  async delete(patientId: string, id: string): Promise<void> {
    await api.delete(`/patients/${patientId}/family-members/${id}`)
  },
}

export const patientHospitalizationsService = {
  async getAll(patientId: string): Promise<PatientHospitalizationDto[]> {
    const response = await api.get<PatientHospitalizationDto[]>(`/patients/${patientId}/hospitalizations`)
    return response.data
  },

  async getById(patientId: string, id: string): Promise<PatientHospitalizationDto> {
    const response = await api.get<PatientHospitalizationDto>(`/patients/${patientId}/hospitalizations/${id}`)
    return response.data
  },

  async create(patientId: string, data: CreatePatientHospitalizationDto): Promise<PatientHospitalizationDto> {
    const response = await api.post<PatientHospitalizationDto>(`/patients/${patientId}/hospitalizations`, data)
    return response.data
  },

  async update(patientId: string, id: string, data: Partial<CreatePatientHospitalizationDto>): Promise<PatientHospitalizationDto> {
    const response = await api.put<PatientHospitalizationDto>(`/patients/${patientId}/hospitalizations/${id}`, data)
    return response.data
  },

  async delete(patientId: string, id: string): Promise<void> {
    await api.delete(`/patients/${patientId}/hospitalizations/${id}`)
  },
}

export const patientSurgeriesService = {
  async getAll(patientId: string): Promise<PatientSurgeryDto[]> {
    const response = await api.get<PatientSurgeryDto[]>(`/patients/${patientId}/surgeries`)
    return response.data
  },

  async getById(patientId: string, id: string): Promise<PatientSurgeryDto> {
    const response = await api.get<PatientSurgeryDto>(`/patients/${patientId}/surgeries/${id}`)
    return response.data
  },

  async create(patientId: string, data: CreatePatientSurgeryDto): Promise<PatientSurgeryDto> {
    const response = await api.post<PatientSurgeryDto>(`/patients/${patientId}/surgeries`, data)
    return response.data
  },

  async update(patientId: string, id: string, data: Partial<CreatePatientSurgeryDto>): Promise<PatientSurgeryDto> {
    const response = await api.put<PatientSurgeryDto>(`/patients/${patientId}/surgeries/${id}`, data)
    return response.data
  },

  async delete(patientId: string, id: string): Promise<void> {
    await api.delete(`/patients/${patientId}/surgeries/${id}`)
  },
}

export const patientTSRsService = {
  async getAll(patientId: string): Promise<PatientTSRDto[]> {
    const response = await api.get<PatientTSRDto[]>(`/patients/${patientId}/tsrs`)
    return response.data
  },

  async getById(patientId: string, id: string): Promise<PatientTSRDto> {
    const response = await api.get<PatientTSRDto>(`/patients/${patientId}/tsrs/${id}`)
    return response.data
  },

  async create(patientId: string, data: CreatePatientTSRDto): Promise<PatientTSRDto> {
    const response = await api.post<PatientTSRDto>(`/patients/${patientId}/tsrs`, data)
    return response.data
  },

  async update(patientId: string, id: string, data: Partial<CreatePatientTSRDto>): Promise<PatientTSRDto> {
    const response = await api.put<PatientTSRDto>(`/patients/${patientId}/tsrs/${id}`, data)
    return response.data
  },

  async delete(patientId: string, id: string): Promise<void> {
    await api.delete(`/patients/${patientId}/tsrs/${id}`)
  },
}

export const patientEventsService = {
  async getAll(patientId: string, eventType?: number, fromDate?: string, toDate?: string): Promise<PatientEventDto[]> {
    const params: any = {}
    if (eventType !== undefined) params.eventType = eventType
    if (fromDate) params.fromDate = fromDate
    if (toDate) params.toDate = toDate
    
    const response = await api.get<PatientEventDto[]>(`/patients/${patientId}/events`, { params })
    return response.data
  },

  async getById(patientId: string, id: string): Promise<PatientEventDto> {
    const response = await api.get<PatientEventDto>(`/patients/${patientId}/events/${id}`)
    return response.data
  },

  async create(patientId: string, data: CreatePatientEventDto): Promise<PatientEventDto> {
    const response = await api.post<PatientEventDto>(`/patients/${patientId}/events`, data)
    return response.data
  },

  async update(patientId: string, id: string, data: Partial<CreatePatientEventDto>): Promise<PatientEventDto> {
    const response = await api.put<PatientEventDto>(`/patients/${patientId}/events/${id}`, data)
    return response.data
  },

  async delete(patientId: string, id: string): Promise<void> {
    await api.delete(`/patients/${patientId}/events/${id}`)
  },
}



