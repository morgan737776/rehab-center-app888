import { api } from './api';
import type {
  BreakGlassAccessRequest,
  BreakGlassAccessResult,
  BreakGlassAccessCheckResult,
} from '@/types/breakGlass.types';

const BASE_URL = '/api/auth/break-glass-access';

export const breakGlassService = {
  /**
   * Запросить экстренный доступ (Break-glass Access)
   */
  async requestAccess(request: BreakGlassAccessRequest): Promise<BreakGlassAccessResult> {
    const response = await api.post<BreakGlassAccessResult>(BASE_URL, request);
    return response.data;
  },

  /**
   * Проверить активный экстренный доступ для ресурса
   */
  async checkAccess(
    resourceId: string,
    resourceType: string
  ): Promise<BreakGlassAccessCheckResult> {
    const response = await api.get<BreakGlassAccessCheckResult>(`${BASE_URL}/check`, {
      params: { resourceId, resourceType },
    });
    return response.data;
  },
};

