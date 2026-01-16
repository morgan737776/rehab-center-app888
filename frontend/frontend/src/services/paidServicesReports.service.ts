import { api } from './api'

export enum ReportPeriod {
  Day = 1,
  Week = 2,
  Month = 3,
  Custom = 4,
}

export interface PaidServicesReportDto {
  startDate: string
  endDate: string
  period: ReportPeriod
  totalPaidServices: number
  totalRevenue: number
  uniquePatients: number
  uniqueServices: number
  patients?: PatientPaidServicesDto[]
  servicePopularity: ServicePopularityDto[]
  periodStatistics: PeriodStatisticsDto[]
  totalInvoices: number
  totalPaidAmount: number
  totalPendingAmount: number
  invoices: InvoiceSummaryDto[]
}

export interface PatientPaidServicesDto {
  patientId: string
  patientName: string
  servicesCount: number
  totalAmount: number
  services: ServiceDetailDto[]
}

export interface ServicePopularityDto {
  serviceId: string
  serviceName: string
  serviceCode: string
  orderCount: number
  patientCount: number
  totalRevenue: number
  averagePrice: number
  popularityScore: number
  demandTrend: number
}

export interface PeriodStatisticsDto {
  periodStart: string
  periodEnd: string
  periodLabel: string
  servicesCount: number
  revenue: number
  patientsCount: number
}

export interface ServiceDetailDto {
  serviceId: string
  serviceName: string
  appointmentId?: string
  serviceDate: string
  price: number
  invoiceId?: string
  invoiceNumber?: string
  paymentStatus?: string
}

export interface InvoiceSummaryDto {
  invoiceId: string
  invoiceNumber: string
  patientId: string
  patientName: string
  issueDate: string
  totalAmount: number
  paidAmount: number
  status: string
  paidServicesCount: number
}

export const paidServicesReportsService = {
  async getPaidServicesReport(
    startDate?: Date,
    endDate?: Date,
    period: ReportPeriod = ReportPeriod.Month,
    patientIds?: string[]
  ): Promise<PaidServicesReportDto> {
    const params: any = {
      period,
    }
    if (startDate) params.startDate = startDate.toISOString()
    if (endDate) params.endDate = endDate.toISOString()
    if (patientIds && patientIds.length > 0) {
      patientIds.forEach((id) => {
        params.patientIds = params.patientIds || []
        params.patientIds.push(id)
      })
    }
    const response = await api.get<PaidServicesReportDto>('/paid-services-reports', { params })
    return response.data
  },

  async getPatientPaidServicesReport(
    patientId: string,
    startDate?: Date,
    endDate?: Date
  ): Promise<PatientPaidServicesDto> {
    const params: any = {}
    if (startDate) params.startDate = startDate.toISOString()
    if (endDate) params.endDate = endDate.toISOString()
    const response = await api.get<PatientPaidServicesDto>(`/paid-services-reports/patient/${patientId}`, { params })
    return response.data
  },

  async getServicePopularity(startDate?: Date, endDate?: Date): Promise<ServicePopularityDto[]> {
    const params: any = {}
    if (startDate) params.startDate = startDate.toISOString()
    if (endDate) params.endDate = endDate.toISOString()
    const response = await api.get<ServicePopularityDto[]>('/paid-services-reports/popularity', { params })
    return response.data
  },
}

