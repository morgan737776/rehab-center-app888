// ⭐ CLINICAL TYPES v4.1
// Updated: 2025-01-27

// ⭐ ENCOUNTER ENUMS
export enum EncounterType {
  Visit = 1,
  Hospitalization = 2,
  HomeCall = 3,
  Emergency = 4,
  Consultation = 5,
}

export enum EncounterStatus {
  Scheduled = 1,
  InProgress = 2,
  Completed = 3,
  Signed = 4,
  Cancelled = 5,
}

export enum EncounterClass {
  Ambulatory = 1,
  Inpatient = 2,
  Outpatient = 3,
  Emergency = 4,
}

// ⭐ CLINICAL DOCUMENT TYPE
export enum ClinicalDocumentType {
  SOAPNote = 1,
  ProgressNote = 2,
  DischargeSummary = 3,
  ConsultationNote = 4,
  ProcedureNote = 5,
  LabResult = 6,
  ImagingResult = 7,
}

// ⭐ CLINICAL ORDER ENUMS
export enum OrderType {
  Medication = 1,
  Lab = 2,
  Procedure = 3,
  Imaging = 4,
  Diet = 5,
  Regime = 6,
  Consultation = 7,
}

export enum OrderPriority {
  Stat = 1,
  Urgent = 2,
  Routine = 3,
  PreOp = 4,
}

export enum OrderStatus {
  Ordered = 1,
  InProgress = 2,
  Completed = 3,
  Cancelled = 4,
  Refused = 5,
}

// ⭐ DIAGNOSIS ENUMS
export enum DiagnosisType {
  Main = 1,           // Основной диагноз
  Complication = 2,   // Осложнение
  Concomitant = 3,    // Сопутствующий диагноз
}

export enum DiagnosisStatus {
  Preliminary = 1,    // Предварительный
  Confirmed = 2,      // Подтвержденный
  RuledOut = 3,       // Исключен
}

// ⭐ EXECUTION STATUS ENUM
export enum ExecutionStatus {
  Scheduled = 1,      // Запланировано
  InProgress = 2,     // В процессе
  Completed = 3,      // Выполнено
  Skipped = 4,       // Пропущено
  Refused = 5,        // Отказано пациентом
}

// ⭐ ПАКЕТНЫЕ НАЗНАЧЕНИЯ (Order Sets v4.1)
export interface OrderSetDto {
  id: string
  name: string
  description?: string
  category?: string
  suggestedICD10Code?: string
  isGlobal: boolean
  createdByStaffId?: string
  createdByStaffName?: string
  usageCount: number
  lastUsedAt?: string
  items: OrderSetItemDto[]
  itemsCount: number
  createdAt: string
  updatedAt?: string
}

export interface OrderSetItemDto {
  id: string
  orderSetId: string
  orderType: OrderType
  drugId?: string
  drugName?: string
  serviceId?: string
  serviceName?: string
  labTestCode?: string
  labTestName?: string
  instructions?: string
  sortOrder: number
  isRequired: boolean
  priority: OrderPriority
  defaultStartDateOffset?: string
  defaultDurationDays?: number
  medicationDetails?: string
}

export interface CreateOrderSetDto {
  name: string
  description?: string
  category?: string
  suggestedICD10Code?: string
  isGlobal: boolean
  items: CreateOrderSetItemDto[]
}

export interface CreateOrderSetItemDto {
  orderType: OrderType
  drugId?: string
  serviceId?: string
  labTestCode?: string
  labTestName?: string
  instructions?: string
  sortOrder: number
  isRequired: boolean
  priority: OrderPriority
  defaultStartDateOffset?: string
  defaultDurationDays?: number
  medicationDetails?: string
}

export interface ApplyOrderSetDto {
  encounterId: string
  startDate?: string
  excludedItemIds?: string[]
}

export interface ApplyOrderSetResultDto {
  orders: ClinicalOrderDto[]
  count: number
  message: string
}
