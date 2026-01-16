import { api } from './api';
import type {
  DrugInteractionCheckResult,
  DrugInteractionCheckRequest,
} from '@/types/drugInteraction.types';

const BASE_URL = '/api/clinical/drug-interactions';

export const drugInteractionService = {
  /**
   * Проверить взаимодействия между лекарствами
   */
  async checkInteractions(request: DrugInteractionCheckRequest): Promise<DrugInteractionCheckResult[]> {
    const response = await api.post<DrugInteractionCheckResult[]>(
      `${BASE_URL}/check`,
      request
    );
    return response.data;
  },

  /**
   * Проверить взаимодействия при создании нового назначения
   */
  async checkInteractionsForNewOrder(
    drugId: string | null,
    encounterId: string,
    patientId?: string
  ): Promise<DrugInteractionCheckResult[]> {
    const response = await api.post<DrugInteractionCheckResult[]>(
      `${BASE_URL}/check-for-new-order`,
      {
        drugId,
        encounterId,
        patientId,
      }
    );
    return response.data;
  },

  /**
   * Получить все взаимодействия для лекарства
   */
  async getDrugInteractions(drugId: string): Promise<DrugInteractionCheckResult[]> {
    const response = await api.get<DrugInteractionCheckResult[]>(
      `${BASE_URL}/drug/${drugId}`
    );
    return response.data;
  },
};

