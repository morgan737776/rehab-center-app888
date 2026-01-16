import { api } from './api';
import { RehabPlanDto, CreateRehabPlanDto, UpdateRehabPlanDto, RehabGoalDto, CreateRehabGoalDto, UpdateRehabGoalDto } from '../types/rehab';

export const rehabPlansService = {
  /**
   * Получить список планов реабилитации
   */
  getAll: async (patientId?: string, courseId?: string): Promise<RehabPlanDto[]> => {
    const params = new URLSearchParams();
    if (patientId) params.append('patientId', patientId);
    if (courseId) params.append('courseId', courseId);
    
    const query = params.toString();
    const response = await api.get<RehabPlanDto[]>(`/rehab-plans${query ? `?${query}` : ''}`);
    return response.data;
  },

  /**
   * Получить план по ID
   */
  getById: async (id: string): Promise<RehabPlanDto> => {
    const response = await api.get<RehabPlanDto>(`/rehab-plans/${id}`);
    return response.data;
  },

  /**
   * Получить план по ID курса реабилитации
   */
  getByCourseId: async (courseId: string): Promise<RehabPlanDto | null> => {
    try {
      const response = await api.get<RehabPlanDto>(`/rehab-plans/by-course/${courseId}`);
      return response.data;
    } catch (error: any) {
      if (error.response?.status === 404) {
        return null;
      }
      throw error;
    }
  },

  /**
   * Получить все планы пациента
   */
  getByPatientId: async (patientId: string): Promise<RehabPlanDto[]> => {
    const response = await api.get<RehabPlanDto[]>(`/rehab-plans/by-patient/${patientId}`);
    return response.data;
  },

  /**
   * Создать план реабилитации
   */
  create: async (dto: CreateRehabPlanDto): Promise<RehabPlanDto> => {
    const response = await api.post<RehabPlanDto>('/rehab-plans', dto);
    return response.data;
  },

  /**
   * Обновить план реабилитации
   */
  update: async (id: string, dto: UpdateRehabPlanDto): Promise<RehabPlanDto> => {
    const response = await api.put<RehabPlanDto>(`/rehab-plans/${id}`, dto);
    return response.data;
  },

  /**
   * Закрыть план с расчетом эффективности
   */
  close: async (id: string): Promise<RehabPlanDto> => {
    const response = await api.post<RehabPlanDto>(`/rehab-plans/${id}/close`);
    return response.data;
  },

  /**
   * Добавить цель в план
   */
  addGoal: async (planId: string, dto: CreateRehabGoalDto): Promise<RehabGoalDto> => {
    const response = await api.post<RehabGoalDto>(`/rehab-plans/${planId}/goals`, dto);
    return response.data;
  },

  /**
   * Обновить цель
   */
  updateGoal: async (planId: string, goalId: string, dto: UpdateRehabGoalDto): Promise<RehabGoalDto> => {
    const response = await api.put<RehabGoalDto>(`/rehab-plans/${planId}/goals/${goalId}`, dto);
    return response.data;
  },

  /**
   * Получить цель по ID
   */
  getGoal: async (planId: string, goalId: string): Promise<RehabGoalDto> => {
    const response = await api.get<RehabGoalDto>(`/rehab-plans/${planId}/goals/${goalId}`);
    return response.data;
  },

  /**
   * Удалить цель
   */
  deleteGoal: async (planId: string, goalId: string): Promise<void> => {
    await api.delete(`/rehab-plans/${planId}/goals/${goalId}`);
  },
};

