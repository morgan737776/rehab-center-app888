import { api } from './api'

export interface InvoiceDto {
  id: string
  invoiceNumber: string
  patientId: string
  patientName: string
  courseId?: string
  courseName?: string
  status: string
  issueDate: string
  dueDate: string
  paidDate?: string
  subTotal: number
  taxAmount: number
  discountAmount: number
  totalAmount: number
  currency: string
  itemsCount: number
  paidAmount: number
  remainingAmount: number
  isOverdue: boolean
  createdBy?: string
}

export interface InvoiceDetailDto extends InvoiceDto {
  patient: {
    id: string
    name: string
    phone?: string
    email?: string
    address?: string
    snils?: string
    medicalPolicy?: string
  }
  course?: {
    id: string
    startDate: string
    endDate?: string
  }
  items: InvoiceItemDto[]
  payments: PaymentDto[]
  notes?: string
  paymentTerms?: string
  billingAddress?: string
}

export interface InvoiceItemDto {
  id: string
  serviceName?: string
  description: string
  quantity: number
  unitPrice: number
  discountPercentage: number
  lineTotal: number
  category?: string
}

export interface PaymentDto {
  id: string
  paymentNumber: string
  status: string
  paymentType: string
  amount: number
  paymentDate: string
  processedDate?: string
  transactionId?: string
  notes?: string
}

export interface CreateInvoiceDto {
  patientId: string
  courseId?: string
  dueDate?: string
  currency?: string
  taxPercentage?: number
  discountAmount?: number
  notes?: string
  paymentTerms?: string
  billingAddress?: string
  autoIssue?: boolean
  items: CreateInvoiceItemDto[]
}

export interface CreateInvoiceItemDto {
  serviceId?: string
  appointmentId?: string
  description?: string
  quantity: number
  unitPrice?: number
  discountPercentage?: number
  category?: string
}

export interface GenerateInvoiceFromAppointmentsDto {
  appointmentIds: string[]
  dueDate?: string
  currency?: string
  taxPercentage?: number
  discountAmount?: number
  discountPercentage?: number
  autoIssue?: boolean
  includeOnlyUnbilled?: boolean
  notes?: string
}

export interface CreatePaymentDto {
  invoiceId: string
  paymentType: string
  amount: number
  currency?: string
  transactionId?: string
  paymentMethodDetails?: string
  notes?: string
  autoProcess?: boolean
}

export const billingService = {
  async getInvoices(filters?: {
    patientId?: string
    courseId?: string
    status?: string
    startDate?: Date
    endDate?: Date
  }): Promise<InvoiceDto[]> {
    const response = await api.get<InvoiceDto[]>('/billing/invoices', {
      params: {
        patientId: filters?.patientId,
        courseId: filters?.courseId,
        status: filters?.status,
        startDate: filters?.startDate?.toISOString(),
        endDate: filters?.endDate?.toISOString(),
      },
    })
    return response.data
  },

  async getInvoice(id: string): Promise<InvoiceDetailDto> {
    const response = await api.get<InvoiceDetailDto>(`/billing/invoices/${id}`)
    return response.data
  },

  async createInvoice(dto: CreateInvoiceDto): Promise<InvoiceDetailDto> {
    const response = await api.post<InvoiceDetailDto>('/billing/invoices', dto)
    return response.data
  },

  async issueInvoice(id: string): Promise<void> {
    await api.post(`/billing/invoices/${id}/issue`)
  },

  async generateInvoiceFromAppointments(dto: GenerateInvoiceFromAppointmentsDto): Promise<InvoiceDetailDto> {
    const response = await api.post<InvoiceDetailDto>('/billing/invoices/generate-from-appointments', dto)
    return response.data
  },

  async createPayment(dto: CreatePaymentDto): Promise<PaymentDto> {
    const response = await api.post<PaymentDto>('/billing/payments', dto)
    return response.data
  },

  async getPayment(id: string): Promise<PaymentDto> {
    const response = await api.get<PaymentDto>(`/billing/payments/${id}`)
    return response.data
  },
}


