import { api } from './api'

export interface MedicationDto {
  id: string
  name: string
  dosage?: string
  frequency?: string
  route?: string
  startDate?: string
  endDate?: string
  isActive: boolean
  prescribedBy?: string
  indication?: string
  notes?: string
  interactions?: string
  beforeMeal: boolean
  afterMeal: boolean
  withFood: boolean
}

export interface CreateMedicationDto {
  patientId: string
  name: string
  dosage?: string
  frequency?: string
  route?: string
  startDate?: string
  endDate?: string
  prescribedBy?: string
  prescribedByStaffId?: string
  indication?: string
  notes?: string
  beforeMeal?: boolean
  afterMeal?: boolean
  withFood?: boolean
}

export interface UpdateMedicationDto {
  name?: string
  dosage?: string
  frequency?: string
  route?: string
  startDate?: string
  endDate?: string
  isActive?: boolean
  indication?: string
  notes?: string
  beforeMeal?: boolean
  afterMeal?: boolean
  withFood?: boolean
}

export const medicationsService = {
  async getByPatient(patientId: string, activeOnly?: boolean): Promise<MedicationDto[]> {
    const response = await api.get<MedicationDto[]>(`/medications/patient/${patientId}`, {
      params: { activeOnly },
    })
    return response.data
  },

  async getById(id: string): Promise<MedicationDto> {
    const response = await api.get<MedicationDto>(`/medications/${id}`)
    return response.data
  },

  async create(dto: CreateMedicationDto): Promise<MedicationDto> {
    const response = await api.post<MedicationDto>('/medications', dto)
    return response.data
  },

  async update(id: string, dto: UpdateMedicationDto): Promise<MedicationDto> {
    const response = await api.put<MedicationDto>(`/medications/${id}`, dto)
    return response.data
  },

  async delete(id: string): Promise<void> {
    await api.delete(`/medications/${id}`)
  },

  async deactivate(id: string, endDate?: string, notes?: string): Promise<MedicationDto> {
    const response = await api.post<MedicationDto>(`/medications/${id}/deactivate`, {
      endDate,
      notes,
    })
    return response.data
  },

  async checkInteractions(patientId: string): Promise<{ medications: any[]; interactions: any[] }> {
    const response = await api.get<{ medications: any[]; interactions: any[] }>(
      `/medications/patient/${patientId}/interactions`
    )
    return response.data
  },
}


