/**
 * Типы для работы с экстренным доступом (Break-glass Access)
 */

export interface BreakGlassAccessRequest {
  resourceId: string;
  resourceType: 'Patient' | 'ClinicalDocument' | 'Encounter' | 'Order' | string;
  reason: string;
  durationMinutes?: number; // Длительность доступа в минутах (по умолчанию 30)
}

export interface BreakGlassAccessResult {
  accessId: string;
  accessToken: string;
  expiresAt: string;
  durationMinutes: number;
  reason: string;
  userId: string;
  userName: string;
  resourceId: string;
  resourceType: string;
}

export interface BreakGlassAccessCheckResult {
  isActive: boolean;
  expiresAt?: string;
  remainingTime?: number; // Оставшееся время в минутах
}

