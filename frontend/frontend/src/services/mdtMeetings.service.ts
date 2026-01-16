import { api } from './api';
import { MdtMeetingDto, MdtParticipantDto } from '../types/rehab';

export interface CreateMdtMeetingDto {
  rehabCycleId: string;
  meetingDate: string;
  participants: MdtParticipantDto[];
  conclusion?: string;
  recommendations?: string;
  discussedGoalIds?: string[];
}

export interface UpdateMdtMeetingDto {
  meetingDate?: string;
  participants?: MdtParticipantDto[];
  conclusion?: string;
  recommendations?: string;
  status?: MdtMeetingStatus;
  discussedGoalIds?: string[];
}

export enum MdtMeetingStatus {
  Draft = 1,
  InProgress = 2,
  Completed = 3,
  Signed = 4,
  Cancelled = 5,
}

export const mdtMeetingsService = {
  /**
   * Получить встречу МДБ по ID
   */
  getById: async (id: string): Promise<MdtMeetingDto> => {
    const response = await api.get<MdtMeetingDto>(`/rehab/mdt-meetings/${id}`);
    return response.data;
  },

  /**
   * Получить все встречи МДБ для эпизода реабилитации
   */
  getByCycle: async (cycleId: string): Promise<MdtMeetingDto[]> => {
    const response = await api.get<MdtMeetingDto[]>(`/rehab/mdt-meetings/cycle/${cycleId}`);
    return response.data;
  },

  /**
   * Создать встречу МДБ
   */
  create: async (dto: CreateMdtMeetingDto): Promise<MdtMeetingDto> => {
    const response = await api.post<MdtMeetingDto>('/rehab/mdt-meetings', dto);
    return response.data;
  },

  /**
   * Обновить встречу МДБ
   */
  update: async (id: string, dto: UpdateMdtMeetingDto): Promise<MdtMeetingDto> => {
    const response = await api.put<MdtMeetingDto>(`/rehab/mdt-meetings/${id}`, dto);
    return response.data;
  },

  /**
   * Подписать протокол МДБ
   */
  signProtocol: async (id: string): Promise<MdtMeetingDto> => {
    const response = await api.post<MdtMeetingDto>(`/rehab/mdt-meetings/${id}/sign`);
    return response.data;
  },

  /**
   * Сгенерировать протокол МДБ (PDF/HTML)
   */
  generateProtocol: async (id: string, format: 'pdf' | 'html' = 'pdf'): Promise<Blob> => {
    const response = await api.get(`/rehab/mdt-meetings/${id}/protocol?format=${format}`, {
      responseType: 'blob',
    });
    return response.data;
  },
};

