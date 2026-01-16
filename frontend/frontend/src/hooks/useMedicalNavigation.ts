/**
 * Хук для единой навигации между модулями системы
 * 
 * Обеспечивает:
 * - Типобезопасную навигацию
 * - Prefetch данных перед переходом
 * - Передачу оптимистичных данных через location.state
 * - Синхронизацию с Event Bus
 */

import { useNavigate, useLocation } from 'react-router-dom';
import { useQueryClient } from '@tanstack/react-query';
import { medicalEventBus } from '@/services/MedicalEventBus';
import { queryKeys } from '@/config/queryKeys';
import { ClinicalDocument } from '@/types/clinical.types';

interface NavigationState {
  optimisticDocument?: Partial<ClinicalDocument>;
  optimisticEncounter?: any;
  skipRefetch?: boolean;
}

export function useMedicalNavigation() {
  const navigate = useNavigate();
  const location = useLocation();
  const queryClient = useQueryClient();

  /**
   * Открыть документ для просмотра/редактирования
   */
  const openDocument = (
    documentId: string,
    options?: {
      mode?: 'edit' | 'view';
      patientId?: string;
      optimisticData?: Partial<ClinicalDocument>;
    }
  ) => {
    const { mode = 'edit', patientId, optimisticData } = options || {};

    // Prefetch данных документа
    queryClient.prefetchQuery({
      queryKey: queryKeys.clinical.documents.detail(documentId),
    });

    // Если есть оптимистичные данные, передаем их через state
    const state: NavigationState = optimisticData
      ? { optimisticDocument: optimisticData, skipRefetch: true }
      : undefined;

    const params = new URLSearchParams();
    params.set('documentId', documentId);
    if (mode === 'view') params.set('mode', 'view');
    if (patientId) params.set('patientId', patientId);

    navigate(`/clinical?${params.toString()}`, { state });
  };

  /**
   * Открыть карточку пациента (EMK)
   */
  const openPatient = (
    patientId: string,
    options?: {
      tab?: string;
      documentId?: string;
    }
  ) => {
    const { tab, documentId } = options || {};

    // Prefetch данных пациента
    queryClient.prefetchQuery({
      queryKey: queryKeys.patient.detail(patientId),
    });

    // Prefetch документов пациента
    queryClient.prefetchQuery({
      queryKey: queryKeys.patient.documents(patientId),
    });

    // Prefetch клинических документов
    queryClient.prefetchQuery({
      queryKey: queryKeys.clinical.documents.byPatient(patientId),
    });

    let path = `/patients/${patientId}`;
    if (tab) {
      path += `?tab=${tab}`;
      if (documentId) {
        path += `&documentId=${documentId}`;
      }
    } else if (documentId) {
      path += `?documentId=${documentId}`;
    }

    navigate(path);
  };

  /**
   * Вернуться в Мой кабинет
   */
  const backToWorkplace = (options?: { tab?: string }) => {
    const { tab } = options || {};
    const path = tab ? `/workplace?tab=${tab}` : '/workplace';
    navigate(path);
  };

  /**
   * Открыть раздел Клиника
   */
  const openClinical = (options?: {
    documentId?: string;
    encounterId?: string;
    patientId?: string;
    tab?: string;
  }) => {
    const { documentId, encounterId, patientId, tab = '1' } = options || {};

    const params = new URLSearchParams();
    params.set('tab', tab);
    if (documentId) params.set('documentId', documentId);
    if (encounterId) params.set('encounterId', encounterId);
    if (patientId) params.set('patientId', patientId);

    navigate(`/clinical?${params.toString()}`);
  };

  /**
   * Получить оптимистичные данные из location.state
   */
  const getOptimisticData = (): NavigationState | null => {
    return (location.state as NavigationState) || null;
  };

  /**
   * Создать документ и перейти к его редактированию
   * Использует оптимистичную навигацию для мгновенного отклика
   */
  const createAndOpenDocument = async (
    createFn: () => Promise<ClinicalDocument>,
    options?: {
      patientId?: string;
      onSuccess?: (document: ClinicalDocument) => void;
      onError?: (error: Error) => void;
    }
  ) => {
    const { patientId, onSuccess, onError } = options || {};

    try {
      // Сразу переходим к редактированию с оптимистичными данными
      // (если createFn поддерживает это)
      
      // Выполняем создание в фоне
      const document = await createFn();

      // Emit событие для синхронизации
      medicalEventBus.emit('DOCUMENT_CREATED', {
        documentId: document.id,
        patientId: document.patientId || patientId || '',
        encounterId: document.encounterId,
      });

      // Переходим к редактированию
      openDocument(document.id, {
        patientId: document.patientId || patientId,
        optimisticData: document,
      });

      onSuccess?.(document);
    } catch (error) {
      console.error('[useMedicalNavigation] Ошибка создания документа:', error);
      onError?.(error as Error);
      throw error;
    }
  };

  return {
    openDocument,
    openPatient,
    backToWorkplace,
    openClinical,
    getOptimisticData,
    createAndOpenDocument,
  };
}

