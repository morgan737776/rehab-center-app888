import { api } from './api';
import { IcfSuggestionDto } from '../types/rehab';

export const clinicalSuggestionsService = {
  /**
   * Получить подсказки МКФ кодов для диагноза (ICD-10)
   */
  getByDiagnosis: async (icd10CodeId: string): Promise<IcfSuggestionDto[]> => {
    const response = await api.get<any[]>(`/clinical/suggestions/icf-by-diagnosis/${icd10CodeId}`);
    // Преобразуем PascalCase в camelCase
    return response.data.map((item: any) => ({
      icfCodeId: item.ICFCodeId || item.icfCodeId,
      code: item.Code || item.code,
      description: item.Description || item.description,
      category: item.Category || item.category,
      strength: item.Strength !== undefined ? item.Strength : item.strength,
      clinicalContext: item.ClinicalContext || item.clinicalContext,
      usageCount: item.UsageCount !== undefined ? item.UsageCount : item.usageCount,
    }));
  },

  /**
   * Получить подсказки МКФ кодов для случая обслуживания
   */
  getByEncounter: async (encounterId: string): Promise<IcfSuggestionDto[]> => {
    const response = await api.get<any[]>(`/clinical/suggestions/icf-by-encounter/${encounterId}`);
    // Преобразуем PascalCase в camelCase
    return response.data.map((item: any) => ({
      icfCodeId: item.ICFCodeId || item.icfCodeId,
      code: item.Code || item.code,
      description: item.Description || item.description,
      category: item.Category || item.category,
      strength: item.Strength !== undefined ? item.Strength : item.strength,
      clinicalContext: item.ClinicalContext || item.clinicalContext,
      usageCount: item.UsageCount !== undefined ? item.UsageCount : item.usageCount,
    }));
  },

  /**
   * Получить подсказки МКФ кодов для пациента (на основе всех диагнозов)
   */
  getByPatient: async (patientId: string): Promise<IcfSuggestionDto[]> => {
    const response = await api.get<any[]>(`/clinical/suggestions/icf-by-patient/${patientId}`);
    // Преобразуем PascalCase в camelCase
    return response.data.map((item: any) => ({
      icfCodeId: item.ICFCodeId || item.icfCodeId,
      code: item.Code || item.code,
      description: item.Description || item.description,
      category: item.Category || item.category,
      strength: item.Strength !== undefined ? item.Strength : item.strength,
      clinicalContext: item.ClinicalContext || item.clinicalContext,
      usageCount: item.UsageCount !== undefined ? item.UsageCount : item.usageCount,
    }));
  },
};

