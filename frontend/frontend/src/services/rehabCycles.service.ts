import { api } from './api';
import { RehabCycleDto, CreateRehabCycleDto, UpdateRehabCycleDto } from '../types/rehab';

export const rehabCyclesService = {
  /**
   * Получить все эпизоды реабилитации
   */
  getAll: async (patientId?: string, courseId?: string): Promise<RehabCycleDto[]> => {
    const params = new URLSearchParams();
    if (patientId) params.append('patientId', patientId);
    if (courseId) params.append('courseId', courseId);
    
    const query = params.toString();
    const response = await api.get<RehabCycleDto[]>(`/rehab/cycles${query ? `?${query}` : ''}`);
    return response.data;
  },

  /**
   * Получить эпизод по ID
   */
  getById: async (id: string): Promise<RehabCycleDto> => {
    const response = await api.get<RehabCycleDto>(`/rehab/cycles/${id}`);
    return response.data;
  },

  /**
   * Создать эпизод реабилитации
   */
  create: async (dto: CreateRehabCycleDto): Promise<RehabCycleDto> => {
    const response = await api.post<RehabCycleDto>('/rehab/cycles', dto);
    return response.data;
  },

  /**
   * Обновить эпизод реабилитации
   */
  update: async (id: string, dto: UpdateRehabCycleDto): Promise<RehabCycleDto> => {
    const response = await api.put<RehabCycleDto>(`/rehab/cycles/${id}`, dto);
    return response.data;
  },

  /**
   * Удалить эпизод реабилитации
   */
  delete: async (id: string): Promise<void> => {
    await api.delete(`/rehab/cycles/${id}`);
  },
};

