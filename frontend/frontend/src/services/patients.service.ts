import { api } from './api'

export interface PatientDto {
  id: string
  firstName: string
  lastName: string
  middleName?: string
  fullName: string
  dateOfBirth: string
  age: number
  gender: number
  phone?: string
  email?: string
  address?: string
  registeredAddress?: string
  actualAddress?: string
  passportSeries?: string
  passportNumber?: string
  passportIssuedBy?: string
  passportIssueDate?: string
  passportSubdivisionCode?: string
  snils?: string
  medicalPolicy?: string
  disabilityGroup?: number
  legalCapacityStatus?: number
  guardianFullName?: string
  guardianRelation?: string
  guardianPhone?: string
  guardianPassportSeries?: string
  guardianPassportNumber?: string
  guardianDecisionBasis?: string
  guardianDocumentNumber?: string
  guardianDocumentDate?: string
  createdAt: string
  diagnosesCount: number
  activeCoursesCount: number
  externalEMKId?: string
  isEMKSynced?: boolean
  lastSyncedWithEMK?: string
  // Расширенные персональные данные
  socialStatus?: number
  educationLevel?: number
  profession?: string
  workplace?: string
  workPosition?: string
  workAddress?: string
  workExperienceYears?: number
  maritalStatus?: number
  childrenCount?: number
  phoneSecondary?: string
  phoneWork?: string
  emailSecondary?: string
  whatsApp?: string
  telegram?: string
  viber?: string
  housingType?: number
  floor?: number
  hasElevator?: boolean
  housingArea?: number
  residentsCount?: number
  housingConditions?: string
  isAccessibleForDisabled?: boolean
  distanceToClinic?: number
  incomeLevel?: number
  incomeSources?: string
  socialBenefits?: string
  hasFreeTreatmentRight?: boolean
  freeTreatmentBasis?: string
  hasPrivateInsurance?: boolean
  privateInsuranceCompany?: string
  allergiesDetailed?: string
  foodAllergies?: string
  materialAllergies?: string
  drugIntolerances?: string
  familyMedicalHistory?: string
  geneticRisks?: string
  mobilityLimitations?: string
  selfCareLimitations?: string
  communicationLimitations?: string
  cognitiveLimitations?: string
  psychologicalState?: string
  // Медицинские данные
  bloodType?: string
  height?: number
  weight?: number
  medicalHistory?: string
  allergies?: string
  contraindications?: string
  chronicDiseases?: string
  currentMedications?: string
}

export interface CreatePatientDto {
  firstName: string
  lastName: string
  middleName?: string
  dateOfBirth: string
  gender: number
  phone?: string
  email?: string
  address?: string
  registeredAddress?: string
  actualAddress?: string
  snils?: string
  medicalPolicy?: string
  passportSeries?: string
  passportNumber?: string
  passportIssuedBy?: string
  passportIssueDate?: string
  passportSubdivisionCode?: string
  disabilityGroup?: number
  legalCapacityStatus?: number
  guardianFullName?: string
  guardianRelation?: string
  guardianPhone?: string
  guardianPassportSeries?: string
  guardianPassportNumber?: string
  guardianDecisionBasis?: string
  guardianDocumentNumber?: string
  guardianDocumentDate?: string
  bloodType?: string
  height?: number
  weight?: number
  medicalHistory?: string
  allergies?: string
  contraindications?: string
  chronicDiseases?: string
  currentMedications?: string
  emergencyContactName?: string
  emergencyContactPhone?: string
  emergencyContactRelation?: string
  // Расширенные персональные данные
  socialStatus?: number
  educationLevel?: number
  profession?: string
  workplace?: string
  workPosition?: string
  workAddress?: string
  workExperienceYears?: number
  maritalStatus?: number
  childrenCount?: number
  phoneSecondary?: string
  phoneWork?: string
  emailSecondary?: string
  whatsApp?: string
  telegram?: string
  viber?: string
  housingType?: number
  floor?: number
  hasElevator?: boolean
  housingArea?: number
  residentsCount?: number
  housingConditions?: string
  isAccessibleForDisabled?: boolean
  distanceToClinic?: number
  incomeLevel?: number
  incomeSources?: string
  socialBenefits?: string
  hasFreeTreatmentRight?: boolean
  freeTreatmentBasis?: string
  hasPrivateInsurance?: boolean
  privateInsuranceCompany?: string
  allergiesDetailed?: string
  foodAllergies?: string
  materialAllergies?: string
  drugIntolerances?: string
  familyMedicalHistory?: string
  geneticRisks?: string
  mobilityLimitations?: string
  selfCareLimitations?: string
  communicationLimitations?: string
  cognitiveLimitations?: string
  psychologicalState?: string
}

export interface PatientFilters {
  search?: string
  gender?: number
  minAge?: number
  maxAge?: number
  hasActiveCourses?: boolean
  hasDiagnoses?: boolean
  createdFrom?: Date
  createdTo?: Date
}

export const patientsService = {
  async getAll(filters?: PatientFilters): Promise<PatientDto[]> {
    const params: any = {}
    
    if (filters?.search) params.search = filters.search
    if (filters?.gender !== undefined) params.gender = filters.gender
    if (filters?.minAge !== undefined) params.minAge = filters.minAge
    if (filters?.maxAge !== undefined) params.maxAge = filters.maxAge
    if (filters?.hasActiveCourses !== undefined) params.hasActiveCourses = filters.hasActiveCourses
    if (filters?.hasDiagnoses !== undefined) params.hasDiagnoses = filters.hasDiagnoses
    if (filters?.createdFrom) params.createdFrom = filters.createdFrom.toISOString()
    if (filters?.createdTo) params.createdTo = filters.createdTo.toISOString()
    
    try {
      const response = await api.get<PatientDto[] | { data: PatientDto[] }>('/patients', { params })
      // API может вернуть массив напрямую или объект с data
      if (Array.isArray(response.data)) {
        return response.data
      }
      if ((response.data as any)?.data && Array.isArray((response.data as any).data)) {
        return (response.data as any).data
      }
      // Если ответ - массив напрямую
      if (Array.isArray(response.data)) {
        return response.data
      }
      return []
    } catch (error: any) {
      // Разрешаем пустой ответ только при 404/500, иначе пробрасываем (для срабатывания refresh/редиректа)
      if (error?.response?.status === 404 || error?.response?.status === 500) {
        return []
      }
      throw error
    }
  },

  async getById(id: string): Promise<PatientDto> {
    const response = await api.get<PatientDto>(`/patients/${id}`)
    return response.data
  },

  async create(data: CreatePatientDto): Promise<PatientDto> {
    const response = await api.post<PatientDto>('/patients', data)
    return response.data
  },

  async update(id: string, data: Partial<PatientDto>): Promise<PatientDto> {
    const response = await api.put<PatientDto>(`/patients/${id}`, data)
    return response.data
  },

  async delete(id: string): Promise<void> {
    await api.delete(`/patients/${id}`)
  },
}

