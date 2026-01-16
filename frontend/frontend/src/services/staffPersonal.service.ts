import { api } from './api';
import { AppointmentStatus } from '../types/schedule';

export interface StaffProfile {
  id: string;
  firstName: string;
  lastName: string;
  middleName?: string;
  fullName: string;
  dateOfBirth: string;
  gender: string;
  phone: string;
  email?: string;
  position: string;
  specialization?: string;
  hireDate: string;
  isActive: boolean;
  userId?: string;
  userName?: string;
}

export interface PersonalAppointment {
  id: string;
  patientId: string;
  patientName: string;
  patientPhone: string;
  serviceId: string;
  serviceName: string;
  serviceDuration: number;
  scheduledDateTime: string;
  durationMinutes: number;
  status: AppointmentStatus;
  statusName: string;
  formType: string;
  formTypeName: string;
  roomId?: string;
  roomName?: string;
  resourceId?: string;
  resourceName?: string;
  notes?: string;
  actualStartTime?: string;
  actualEndTime?: string;
  hasConclusion: boolean;
  conclusionCount: number;
  isOverdue: boolean;
  canComplete: boolean;
  canAddConclusion: boolean;
}

export interface ScheduleResponse {
  startDate: string;
  endDate: string;
  view: string;
  totalCount: number;
  appointments: PersonalAppointment[];
  statistics: {
    total: number;
    scheduled: number;
    inProgress: number;
    completed: number;
    cancelled: number;
    noShow: number;
    withConclusions: number;
    overdue: number;
  };
}

export interface ProcedureConclusion {
  id: string;
  conclusionType: string;
  conclusionText: string;
  patientComplaints?: string;
  objectiveData?: string;
  recommendations?: string;
  conclusionDateTime: string;
  staffName: string;
  staffPosition: string;
  createdAt: string;
}

export interface UpdateStatusRequest {
  status: AppointmentStatus;
  notes?: string;
  cancellationReason?: string;
}

export interface CreateConclusionRequest {
  conclusionType: string;
  conclusionText: string;
  patientComplaints?: string;
  objectiveData?: string;
  recommendations?: string;
  additionalDataJson?: string;
  autoComplete?: boolean;
}

export interface UpdateConclusionRequest {
  conclusionText?: string;
  patientComplaints?: string;
  objectiveData?: string;
  recommendations?: string;
  additionalDataJson?: string;
}

export interface StaffStatistics {
  period: {
    start: string;
    end: string;
  };
  appointments: {
    total: number;
    completed: number;
    cancelled: number;
    noShow: number;
    totalHours: number;
    completionRate: number;
  };
  conclusions: {
    total: number;
    byType: Array<{ type: string; count: number }>;
  };
}

const staffPersonalService = {
  // Получить профиль текущего сотрудника
  getProfile: async (): Promise<StaffProfile> => {
    const response = await api.get('/staff/personal/profile');
    return response.data;
  },

  // Получить расписание текущего сотрудника
  getMySchedule: async (
    startDate?: string,
    endDate?: string,
    view?: 'day' | 'week' | 'month'
  ): Promise<ScheduleResponse> => {
    const params: any = {};
    if (startDate) params.startDate = startDate;
    if (endDate) params.endDate = endDate;
    if (view) params.view = view;

    const response = await api.get('/staff/personal/schedule', { params });
    return response.data;
  },

  // Обновить статус назначения
  updateAppointmentStatus: async (
    appointmentId: string,
    request: UpdateStatusRequest
  ): Promise<any> => {
    const response = await api.put(
      `/staff/personal/appointments/${appointmentId}/status`,
      request
    );
    return response.data;
  },

  // Добавить заключение к процедуре
  addConclusion: async (
    appointmentId: string,
    request: CreateConclusionRequest
  ): Promise<any> => {
    const response = await api.post(
      `/staff/personal/appointments/${appointmentId}/conclusion`,
      request
    );
    return response.data;
  },

  // Получить заключения по процедуре
  getConclusions: async (appointmentId: string): Promise<ProcedureConclusion[]> => {
    const response = await api.get(
      `/staff/personal/appointments/${appointmentId}/conclusions`
    );
    return response.data;
  },

  // Обновить заключение
  updateConclusion: async (
    conclusionId: string,
    request: UpdateConclusionRequest
  ): Promise<any> => {
    const response = await api.put(
      `/staff/personal/conclusions/${conclusionId}`,
      request
    );
    return response.data;
  },

  // Удалить заключение
  deleteConclusion: async (conclusionId: string): Promise<any> => {
    const response = await api.delete(`/staff/personal/conclusions/${conclusionId}`);
    return response.data;
  },

  // Получить статистику работы за период
  getStatistics: async (
    startDate?: string,
    endDate?: string
  ): Promise<StaffStatistics> => {
    const params: any = {};
    if (startDate) params.startDate = startDate;
    if (endDate) params.endDate = endDate;

    const response = await api.get('/staff/personal/statistics', { params });
    return response.data;
  },

  // Получить график загрузки
  getWorkload: async (startDate?: string, endDate?: string): Promise<any> => {
    const params: any = {};
    if (startDate) params.startDate = startDate;
    if (endDate) params.endDate = endDate;

    const response = await api.get('/staff/personal/workload', { params });
    return response.data;
  },

  // Получить историю заключений с пагинацией
  getConclusionsHistory: async (
    startDate?: string,
    endDate?: string,
    searchTerm?: string,
    page: number = 1,
    pageSize: number = 20
  ): Promise<any> => {
    const params: any = { page, pageSize };
    if (startDate) params.startDate = startDate;
    if (endDate) params.endDate = endDate;
    if (searchTerm) params.searchTerm = searchTerm;

    const response = await api.get('/staff/personal/conclusions/history', { params });
    return response.data;
  },

  // Экспортировать расписание в CSV
  exportSchedule: async (startDate?: string, endDate?: string): Promise<Blob> => {
    const params: any = {};
    if (startDate) params.startDate = startDate;
    if (endDate) params.endDate = endDate;

    const response = await api.get('/staff/personal/schedule/export', {
      params,
      responseType: 'blob',
    });
    return response.data;
  },

  // Получить предстоящие процедуры (ближайшие 24 часа)
  getUpcoming: async (): Promise<any> => {
    const response = await api.get('/staff/personal/upcoming');
    return response.data;
  },

  // Прикрепить файл к заключению
  attachFileToConclusion: async (
    conclusionId: string,
    file: File,
    description?: string
  ): Promise<any> => {
    const formData = new FormData();
    formData.append('file', file);
    if (description) {
      formData.append('description', description);
    }

    const response = await api.post(
      `/staff/personal/conclusions/${conclusionId}/attachments`,
      formData,
      {
        headers: {
          'Content-Type': 'multipart/form-data',
        },
      }
    );
    return response.data;
  },

  // Получить прикрепленные файлы к заключению
  getConclusionAttachments: async (conclusionId: string): Promise<any[]> => {
    const response = await api.get(
      `/staff/personal/conclusions/${conclusionId}/attachments`
    );
    return response.data;
  },

  // Удалить прикрепленный файл
  deleteConclusionAttachment: async (
    conclusionId: string,
    documentId: string
  ): Promise<any> => {
    const response = await api.delete(
      `/staff/personal/conclusions/${conclusionId}/attachments/${documentId}`
    );
    return response.data;
  },

  // Скачать документ
  downloadDocument: async (documentId: string): Promise<Blob> => {
    const response = await api.get(`/documents/${documentId}/download`, {
      responseType: 'blob',
    });
    return response.data;
  },
};

export default staffPersonalService;


