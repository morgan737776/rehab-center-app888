import { api } from './api'

export type RehabFormType = 'Outpatient' | 'Inpatient' | 'Mobile'
export type CourseStatus = 'Planned' | 'Active' | 'Completed' | 'Cancelled' | 'OnHold'

export interface RehabilitationCourseDto {
  id: string
  patientId: string
  patientName: string
  rehabProgramId?: string
  programName?: string
  formType: RehabFormType
  status: CourseStatus
  startDate: string
  plannedEndDate?: string
  endDate?: string
  diagnosis?: string
  treatmentPlan?: string
  goals?: string
  outcomeNotes?: string
  recommendations?: string
  assignedMobileBrigadeId?: string
  assignedMobileBrigadeName?: string
  mobileVisitsCount?: number
}

export interface MobilePatientDto {
  courseId: string
  patientId: string
  patientName: string
  patientAddress?: string
  patientAddressLatitude?: number
  patientAddressLongitude?: number
  patientPhone?: string
  courseStatus: string
  courseStartDate: string
  coursePlannedEndDate?: string
  courseEndDate?: string
  assignedBrigadeId?: string
  assignedBrigadeName?: string
  mobileVisitsCount: number
  completedVisitsCount: number
  nextVisitDate?: string
}

export interface CreateCourseDto {
  patientId: string
  rehabProgramId?: string
  formType: RehabFormType
  startDate: string
  plannedEndDate?: string
  diagnosis?: string
  treatmentPlan?: string
  goals?: string
  assignedMobileBrigadeId?: string // Для мобильных курсов
}

export interface UpdateCourseDto {
  rehabProgramId?: string
  formType: RehabFormType
  status: CourseStatus
  startDate: string
  plannedEndDate?: string
  endDate?: string
  diagnosis?: string
  treatmentPlan?: string
  goals?: string
  outcomeNotes?: string
  recommendations?: string
  assignedMobileBrigadeId?: string
}

export const rehabilitationCoursesService = {
  /**
   * Получить курсы пациента
   */
  async getByPatient(patientId: string): Promise<RehabilitationCourseDto[]> {
    try {
      const response = await api.get<RehabilitationCourseDto[]>(`/rehabilitationcourses/patient/${patientId}`)
      return response.data
    } catch (error: any) {
      console.error('Ошибка получения курсов пациента:', error)
      throw error
    }
  },

  /**
   * Получить курс по ID
   */
  async getById(courseId: string): Promise<RehabilitationCourseDto> {
    try {
      const response = await api.get<RehabilitationCourseDto>(`/rehabilitationcourses/${courseId}`)
      return response.data
    } catch (error: any) {
      console.error('Ошибка получения курса:', error)
      throw error
    }
  },

  /**
   * Создать курс
   */
  async create(dto: CreateCourseDto): Promise<RehabilitationCourseDto> {
    try {
      console.log('Отправка данных курса:', JSON.stringify(dto, null, 2))
      const response = await api.post<RehabilitationCourseDto>('/rehabilitationcourses', dto)
      return response.data
    } catch (error: any) {
      console.error('Ошибка создания курса:', error)
      console.error('Детали ошибки:', {
        status: error.response?.status,
        statusText: error.response?.statusText,
        data: error.response?.data,
        requestData: dto
      })
      throw error
    }
  },

  /**
   * Обновить курс
   */
  async update(courseId: string, dto: UpdateCourseDto): Promise<RehabilitationCourseDto> {
    try {
      const response = await api.put<RehabilitationCourseDto>(`/rehabilitationcourses/${courseId}`, dto)
      return response.data
    } catch (error: any) {
      console.error('Ошибка обновления курса:', error)
      throw error
    }
  },

  /**
   * Назначить бригаду на мобильный курс
   */
  async assignBrigade(courseId: string, brigadeId?: string): Promise<{
    id: string
    assignedMobileBrigadeId?: string
    assignedMobileBrigadeName?: string
  }> {
    try {
      const response = await api.post(`/rehabilitationcourses/${courseId}/assign-brigade`, {
        mobileBrigadeId: brigadeId || null,
      })
      return response.data
    } catch (error: any) {
      console.error('Ошибка назначения бригады:', error)
      throw error
    }
  },

  /**
   * Получить пациентов с мобильными курсами
   */
  async getMobilePatients(params?: {
    brigadeId?: string
    hasBrigade?: boolean
  }): Promise<MobilePatientDto[]> {
    try {
      const response = await api.get<MobilePatientDto[]>('/rehabilitationcourses/mobile-patients', { params })
      return response.data
    } catch (error: any) {
      if (error.response?.status === 404 || error.response?.status === 500) {
        console.warn('API rehabilitationcourses/mobile-patients недоступен:', error.response?.status)
        return []
      }
      console.error('Ошибка получения мобильных пациентов:', error)
      throw error
    }
  },

  /**
   * Удалить курс (мягкое удаление)
   */
  async delete(courseId: string): Promise<void> {
    try {
      await api.delete(`/rehabilitationcourses/${courseId}`)
    } catch (error: any) {
      console.error('Ошибка удаления курса:', error)
      throw error
    }
  },

  /**
   * Завершить курс
   */
  async complete(courseId: string, dto: {
    endDate?: string
    outcomeNotes?: string
    recommendations?: string
  }): Promise<RehabilitationCourseDto> {
    try {
      const response = await api.post<RehabilitationCourseDto>(`/rehabilitationcourses/${courseId}/complete`, dto)
      return response.data
    } catch (error: any) {
      console.error('Ошибка завершения курса:', error)
      throw error
    }
  },
}
