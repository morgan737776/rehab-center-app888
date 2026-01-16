/**
 * Централизованная система Query Keys для React Query
 * 
 * Все query keys должны использовать эту фабрику для обеспечения:
 * - Типобезопасности
 * - Консистентности
 * - Легкой инвалидации связанных запросов
 */

export const queryKeys = {
  /**
   * Пациенты
   */
  patient: {
    all: ['patients'] as const,
    detail: (id: string) => [...queryKeys.patient.all, id] as const,
    documents: (id: string) => [...queryKeys.patient.detail(id), 'documents'] as const,
    timeline: (id: string) => [...queryKeys.patient.detail(id), 'timeline'] as const,
    diagnoses: (id: string) => [...queryKeys.patient.detail(id), 'diagnoses'] as const,
    courses: (id: string) => [...queryKeys.patient.detail(id), 'courses'] as const,
    appointments: (id: string) => [...queryKeys.patient.detail(id), 'appointments'] as const,
    medications: (id: string) => [...queryKeys.patient.detail(id), 'medications'] as const,
    encounters: (id: string) => [...queryKeys.patient.detail(id), 'encounters'] as const,
    search: (query: string) => ['patients-search', query] as const,
    previousDocuments: (patientId: string, templateId?: string) => 
      ['patient-previous-documents', patientId, templateId].filter(Boolean) as const,
  },

  /**
   * Клинические документы
   */
  clinical: {
    documents: {
      all: ['clinical', 'documents'] as const,
      list: (filters?: Record<string, any>) => 
        [...queryKeys.clinical.documents.all, { filters }] as const,
      detail: (id: string) => [...queryKeys.clinical.documents.all, id] as const,
      byEncounter: (encounterId: string) => 
        [...queryKeys.clinical.documents.all, 'encounter', encounterId] as const,
      byPatient: (patientId: string) => 
        ['clinical-documents-patient', patientId] as const,
    },
    encounters: {
      all: ['encounters'] as const,
      list: (filters?: Record<string, any>) => 
        [...queryKeys.clinical.encounters.all, { filters }] as const,
      detail: (id: string) => [...queryKeys.clinical.encounters.all, id] as const,
      byPatient: (patientId: string) => 
        ['patient-encounters', patientId] as const,
    },
  },

  /**
   * Мой кабинет (Workplace)
   */
  workplace: {
    stats: ['workplace', 'stats'] as const,
    drafts: (staffId?: string, isAdmin?: boolean) => 
      ['my-draft-documents', staffId, isAdmin].filter(Boolean) as const,
    recentDocuments: (staffId?: string, isAdmin?: boolean) => 
      ['my-documents-recent', staffId, isAdmin].filter(Boolean) as const,
    activity: (staffId?: string, isAdmin?: boolean, startDate?: string) => 
      ['my-documents-activity', staffId, isAdmin, startDate].filter(Boolean) as const,
    analytics: (staffId?: string, isAdmin?: boolean, startDate?: string, endDate?: string) => 
      ['my-documents-analytics', staffId, isAdmin, startDate, endDate].filter(Boolean) as const,
    period: (staffId?: string, isAdmin?: boolean) => 
      ['my-documents-period', staffId, isAdmin].filter(Boolean) as const,
    appointments: {
      today: (staffId?: string, isAdmin?: boolean) => 
        ['my-appointments-today', staffId, isAdmin].filter(Boolean) as const,
      recent: (staffId?: string, isAdmin?: boolean) => 
        ['my-appointments-recent', staffId, isAdmin].filter(Boolean) as const,
      activity: (staffId?: string, isAdmin?: boolean, startDate?: string) => 
        ['my-appointments-activity', staffId, isAdmin, startDate].filter(Boolean) as const,
    },
    templates: {
      smart: ['smart-templates'] as const,
      document: ['document-templates'] as const,
      detail: (id: string) => ['smartAssessmentTemplate', id] as const,
    },
    reminders: (userId?: string, isAdmin?: boolean) => 
      ['reminders', userId, isAdmin].filter(Boolean) as const,
  },

  /**
   * Шаблоны умных осмотров
   */
  templates: {
    smart: {
      all: ['smartAssessmentTemplates'] as const,
      detail: (id: string) => ['smartAssessmentTemplate', id] as const,
    },
  },

  /**
   * Документы (файловые)
   */
  documents: {
    all: (patientId: string, category?: string) => 
      ['documents', patientId, category].filter(Boolean) as const,
  },

  /**
   * Дашборд
   */
  dashboard: {
    stats: (startDate: Date, endDate: Date) => 
      ['dashboard-stats', startDate, endDate] as const,
    beds: {
      wards: ['beds-wards'] as const,
    },
    appointments: {
      today: (date: Date) => ['appointments-today', date.toISOString()] as const,
    },
    waitingList: ['waiting-list'] as const,
    callRecords: {
      today: (date: Date) => ['call-records-today', date.toISOString()] as const,
    },
    mobileVisits: {
      today: (date: Date) => ['mobile-visits-today', date.toISOString()] as const,
    },
    mobileBrigades: {
      active: ['mobile-brigades-active'] as const,
    },
  },

  /**
   * Аналитика и отчеты
   */
  analytics: {
    overview: (startDate: Date, endDate: Date) => 
      ['reports-analytics-overview', startDate, endDate] as const,
    programs: (startDate: Date, endDate: Date) => 
      ['reports-analytics-programs', startDate, endDate] as const,
    staff: (startDate: Date, endDate: Date) => 
      ['reports-analytics-staff', startDate, endDate] as const,
    beds: (startDate: Date, endDate: Date) => 
      ['reports-analytics-beds', startDate, endDate] as const,
    financial: (startDate: Date, endDate: Date) => 
      ['reports-analytics-financial', startDate, endDate] as const,
    mobileRehab: (startDate: Date, endDate: Date) => 
      ['reports-analytics-mobile-rehab', startDate, endDate] as const,
    equipment: ['reports-analytics-equipment'] as const,
    trends: (startDate: Date, endDate: Date) => 
      ['reports-analytics-trends', startDate, endDate] as const,
    risks: ['reports-analytics-risks'] as const,
    burnout: (startDate: Date, endDate: Date) => 
      ['burnout-indicator', startDate, endDate] as const,
    productivity: (startDate: Date, endDate: Date) => 
      ['staff-productivity', startDate, endDate] as const,
    bedOccupancy: (days: number) => ['bed-occupancy-trend', days] as const,
    waitlistConversion: (startDate: Date, endDate: Date) => 
      ['waitlist-conversion', startDate, endDate] as const,
    noShowRate: (startDate: Date, endDate: Date, period: number) => 
      ['no-show-rate', startDate, endDate, period] as const,
    icfProgress: (startDate: Date, endDate: Date) => 
      ['icf-progress-tracker', startDate, endDate] as const,
    goalAchievement: (startDate: Date, endDate: Date) => 
      ['goal-achievement-rate', startDate, endDate] as const,
    lengthOfStay: (startDate: Date, endDate: Date) => 
      ['length-of-stay-by-diagnosis', startDate, endDate] as const,
    realtime: ['realtime-metrics'] as const,
    periodComparison: (
      period1Start: Date,
      period1End: Date,
      period2Start: Date,
      period2End: Date,
      metricType: string
    ) => ['period-comparison', period1Start, period1End, period2Start, period2End, metricType] as const,
  },

  /**
   * Справочные данные
   */
  reference: {
    staff: (activeOnly?: boolean, excludeAdmins?: boolean) => 
      ['staff', activeOnly, excludeAdmins] as const,
    services: ['services'] as const,
    serviceCategories: ['service-categories'] as const,
    resources: ['resources'] as const,
    icd10: ['icd10'] as const,
    dictionaries: ['dictionaries'] as const,
  },

  /**
   * Администрирование
   */
  admin: {
    users: ['admin-users'] as const,
    roles: ['admin-roles'] as const,
  },

  /**
   * Feature Flags
   */
  featureFlags: {
    all: ['featureFlags'] as const,
  },
} as const;

