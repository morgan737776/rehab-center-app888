/**
 * Типы для работы с проверкой лекарственных взаимодействий (DDI)
 */

export interface DrugInteractionCheckResult {
  drug1Id: string;
  drug1Name: string;
  drug2Id: string;
  drug2Name: string;
  hasInteraction: boolean;
  severityLevel: DrugInteractionSeverity;
  description?: string;
  clinicalSignificance?: string;
  recommendations?: string;
  requiresMonitoring?: boolean;
  canBeTakenTogetherWithAdjustment?: boolean;
  source?: string;
}

export enum DrugInteractionSeverity {
  Unknown = 'Unknown',
  Minor = 'Minor',
  Moderate = 'Moderate',
  Major = 'Major',
  Critical = 'Critical',
}

export interface DrugInteractionCheckRequest {
  medicationIds: string[];
  patientId?: string;
  encounterId?: string;
}

export const SEVERITY_LABELS: Record<DrugInteractionSeverity, string> = {
  [DrugInteractionSeverity.Unknown]: 'Неизвестно',
  [DrugInteractionSeverity.Minor]: 'Незначительное',
  [DrugInteractionSeverity.Moderate]: 'Умеренное',
  [DrugInteractionSeverity.Major]: 'Серьезное',
  [DrugInteractionSeverity.Critical]: 'Критическое',
};

export const SEVERITY_COLORS: Record<DrugInteractionSeverity, 'default' | 'primary' | 'warning' | 'error'> = {
  [DrugInteractionSeverity.Unknown]: 'default',
  [DrugInteractionSeverity.Minor]: 'primary',
  [DrugInteractionSeverity.Moderate]: 'warning',
  [DrugInteractionSeverity.Major]: 'error',
  [DrugInteractionSeverity.Critical]: 'error',
};

