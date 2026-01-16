import { api } from './api'
import { ContractType } from '@/types/contracts'

export interface Contract {
  id: string
  type: ContractType
  number?: number
  referralSource: number
  patientId?: string
  patientName?: string
  fullName: string
  contractNumber: string
  contractDate: string
  courseType: number
  gender: number
  dateOfBirth: string
  age?: number
  address?: string
  primaryPhone?: string
  secondaryPhone?: string
  district?: string
  okrug?: string
  legalCapacity?: string
  disabilityGroup?: number
  mainDiagnosis?: string
  concomitantDiseases?: string
  cri?: string
  disabilityValidityPeriod?: string
  snils?: string
  mobilityRestriction?: string
  mobilityMethod: number
  clinicAddress?: string
  serviceActDate?: string
  closingMonth?: string
  // Процедуры
  physiotherapy: number
  laserTherapy: number
  magnetotherapy: number
  lightTherapy: number
  electrotherapy: number
  darsonvalization: number
  phonophoresis: number
  mechanotherapy: number
  kinesiotaping: number
  biofeedbackTherapy: number
  therapeuticExercise: number
  therapeuticMassage: number
  manualMassage: number
  apparatusLymphaticDrainageMassage: number
  logopedicAssistanceTotal: number
  logopedicExamination: number
  logopedicSession: number
  logopedicMassage: number
  observation: number
  healthStatusAssessment: number
  disabilityCapabilitiesDiagnosis: number
  ecg: number
  selfCareSkillsRestoration: number
  socioEnvironmentalCounseling: number
  pedagogicalEducation: number
  psychologicalCounseling: number
  psychologicalDiagnostics: number
  psychologicalCorrection: number
  // Итоги
  totalCourses: number
  createdAt: string
  updatedAt?: string
}

export interface CreateContractDto {
  type: ContractType
  number?: number
  referralSource: number
  patientId?: string
  fullName: string
  contractNumber: string
  contractDate: string
  courseType: number
  gender: number
  dateOfBirth: string
  age?: number
  address?: string
  primaryPhone?: string
  secondaryPhone?: string
  district?: string
  okrug?: string
  legalCapacity?: string
  disabilityGroup?: number
  mainDiagnosis?: string
  concomitantDiseases?: string
  cri?: string
  disabilityValidityPeriod?: string
  snils?: string
  mobilityRestriction?: string
  mobilityMethod: number
  clinicAddress?: string
  serviceActDate?: string
  closingMonth?: string
  // Процедуры
  physiotherapy?: number
  laserTherapy?: number
  magnetotherapy?: number
  lightTherapy?: number
  electrotherapy?: number
  darsonvalization?: number
  phonophoresis?: number
  mechanotherapy?: number
  kinesiotaping?: number
  biofeedbackTherapy?: number
  therapeuticExercise?: number
  therapeuticMassage?: number
  manualMassage?: number
  apparatusLymphaticDrainageMassage?: number
  logopedicAssistanceTotal?: number
  logopedicExamination?: number
  logopedicSession?: number
  logopedicMassage?: number
  observation?: number
  healthStatusAssessment?: number
  disabilityCapabilitiesDiagnosis?: number
  ecg?: number
  selfCareSkillsRestoration?: number
  socioEnvironmentalCounseling?: number
  pedagogicalEducation?: number
  psychologicalCounseling?: number
  psychologicalDiagnostics?: number
  psychologicalCorrection?: number
  totalCourses?: number
}

export interface ContractAnalytics {
  typeDistribution: Record<string, number>
  typeCourses: Record<string, number>
  monthlyTrend: Record<string, number>
  weeklyTrend?: Record<string, number>
  dailyTrend?: Record<string, number>
  quarterlyTrend?: Record<string, number>
  yearlyTrend?: Record<string, number>
  monthlyCourses?: Record<string, number>
  weeklyCourses?: Record<string, number>
  dailyCourses?: Record<string, number>
  quarterlyCourses?: Record<string, number>
  yearlyCourses?: Record<string, number>
  referralSourceDistribution: Record<string, number>
  disabilityGroupDistribution: Record<string, number>
  genderDistribution?: Record<string, number>
  ageGroupDistribution?: Record<string, number>
  summary: {
    totalContracts: number
    totalCourses: number
    primaryCourses: number
    repeatCourses: number
    averageCoursesPerContract?: number
    minCourses?: number
    maxCourses?: number
    medianCourses?: number
    averageAge?: number
    primaryCoursesPercentage?: number
    repeatCoursesPercentage?: number
    averageProceduresPerContract?: number
  }
  period?: string
  startDate?: string
  endDate?: string
}

export interface GetContractsParams {
  type?: ContractType
  search?: string
  startDate?: string
  endDate?: string
  page?: number
  pageSize?: number
}

class ContractsService {
   
  async getContracts(params: GetContractsParams = {}) {
    const queryParams = new URLSearchParams()
    if (params.type !== undefined) queryParams.append('type', params.type.toString())
    if (params.search) queryParams.append('search', params.search)
    if (params.startDate) queryParams.append('startDate', params.startDate)
    if (params.endDate) queryParams.append('endDate', params.endDate)
    if (params.page) queryParams.append('page', params.page.toString())
    if (params.pageSize) queryParams.append('pageSize', params.pageSize.toString())

    const response = await api.get<{
      data: Contract[]
      totalCount: number
      page: number
      pageSize: number
      totalPages: number
    }>(`/contracts?${queryParams.toString()}`)
    return response.data
  }

  async getContract(id: string) {
    const response = await api.get<Contract>(`/contracts/${id}`)
    return response.data
  }

  async createContract(dto: CreateContractDto) {
    const response = await api.post<Contract>(`/contracts`, dto)
    return response.data
  }

  async updateContract(id: string, dto: CreateContractDto) {
    const response = await api.put<Contract>(`/contracts/${id}`, { ...dto, id })
    return response.data
  }

  async deleteContract(id: string) {
    await api.delete(`/contracts/${id}`)
  }

  async getAnalytics(type?: ContractType, startDate?: string, endDate?: string) {
    const queryParams = new URLSearchParams()
    if (type !== undefined) queryParams.append('type', type.toString())
    if (startDate) queryParams.append('startDate', startDate)
    if (endDate) queryParams.append('endDate', endDate)

    const response = await api.get<ContractAnalytics>(`/contracts/analytics?${queryParams.toString()}`)
    return response.data
  }
}

export const contractsService = new ContractsService()

