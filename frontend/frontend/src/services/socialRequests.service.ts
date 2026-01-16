import { api } from './api';
import { SocialRequestDto, CreateSocialRequestDto, UpdateSocialRequestDto } from '../types/rehab';

export const socialRequestsService = {
  /**
   * Получить список социальных заявок
   */
  getAll: async (patientId?: string, status?: string): Promise<SocialRequestDto[]> => {
    const params = new URLSearchParams();
    if (patientId) params.append('patientId', patientId);
    if (status) params.append('status', status);
    
    const query = params.toString();
    const response = await api.get<SocialRequestDto[]>(`/social-requests${query ? `?${query}` : ''}`);
    return response.data;
  },

  /**
   * Получить заявку по ID
   */
  getById: async (id: string): Promise<SocialRequestDto> => {
    const response = await api.get<SocialRequestDto>(`/social-requests/${id}`);
    return response.data;
  },

  /**
   * Получить все заявки пациента
   */
  getByPatientId: async (patientId: string): Promise<SocialRequestDto[]> => {
    const response = await api.get<SocialRequestDto[]>(`/social-requests/by-patient/${patientId}`);
    return response.data;
  },

  /**
   * Создать социальную заявку
   */
  create: async (dto: CreateSocialRequestDto): Promise<SocialRequestDto> => {
    const response = await api.post<SocialRequestDto>('/social-requests', dto);
    return response.data;
  },

  /**
   * Обновить социальную заявку
   */
  update: async (id: string, dto: UpdateSocialRequestDto): Promise<SocialRequestDto> => {
    const response = await api.put<SocialRequestDto>(`/social-requests/${id}`, dto);
    return response.data;
  },

  /**
   * Отправить заявку
   */
  submit: async (id: string): Promise<SocialRequestDto> => {
    const response = await api.post<SocialRequestDto>(`/social-requests/${id}/submit`);
    return response.data;
  },

  /**
   * Одобрить заявку (только для админов)
   */
  approve: async (id: string): Promise<SocialRequestDto> => {
    const response = await api.post<SocialRequestDto>(`/social-requests/${id}/approve`);
    return response.data;
  },

  /**
   * Отклонить заявку (только для админов)
   */
  reject: async (id: string, reason?: string): Promise<SocialRequestDto> => {
    const response = await api.post<SocialRequestDto>(`/social-requests/${id}/reject`, reason ? { reason } : {});
    return response.data;
  },
};

