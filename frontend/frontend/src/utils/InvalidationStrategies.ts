/**
 * Стратегии умной инвалидации кэша
 * 
 * Вместо разрозненных invalidateQueries, используем централизованные стратегии,
 * которые знают, какие запросы нужно инвалидировать при определенных действиях.
 */

import { QueryClient } from '@tanstack/react-query';
import { queryKeys } from '@/config/queryKeys';
import { medicalEventBus } from '@/services/MedicalEventBus';

/**
 * Инвалидировать все данные, связанные с пациентом
 */
export function invalidatePatientData(
  queryClient: QueryClient,
  patientId: string
): void {
  console.log(`[InvalidationStrategies] Инвалидация данных пациента ${patientId}`);

  // Профиль пациента
  queryClient.invalidateQueries({
    queryKey: queryKeys.patient.detail(patientId),
  });

  // Документы пациента
  queryClient.invalidateQueries({
    queryKey: queryKeys.patient.documents(patientId),
  });

  // Клинические документы пациента
  queryClient.invalidateQueries({
    queryKey: queryKeys.clinical.documents.byPatient(patientId),
  });

  // Timeline
  queryClient.invalidateQueries({
    queryKey: queryKeys.patient.timeline(patientId),
  });

  // Диагнозы
  queryClient.invalidateQueries({
    queryKey: queryKeys.patient.diagnoses(patientId),
  });

  // Курсы реабилитации
  queryClient.invalidateQueries({
    queryKey: queryKeys.patient.courses(patientId),
  });

  // Назначения
  queryClient.invalidateQueries({
    queryKey: queryKeys.patient.appointments(patientId),
  });

  // Encounters
  queryClient.invalidateQueries({
    queryKey: queryKeys.patient.encounters(patientId),
  });

  // Предыдущие документы (для автозаполнения)
  queryClient.invalidateQueries({
    predicate: (query) =>
      query.queryKey[0] === 'patient-previous-documents' &&
      query.queryKey[1] === patientId,
  });
}

/**
 * Инвалидировать данные после создания документа
 */
export function invalidateAfterDocumentCreation(
  queryClient: QueryClient,
  data: {
    documentId: string;
    patientId: string;
    encounterId?: string;
    staffId?: string;
    isAdmin?: boolean;
  }
): void {
  console.log(
    `[InvalidationStrategies] Инвалидация после создания документа ${data.documentId}`
  );

  const { patientId, encounterId, staffId, isAdmin } = data;

  // Инвалидируем данные пациента
  invalidatePatientData(queryClient, patientId);

  // Клинические документы (все списки)
  queryClient.invalidateQueries({
    queryKey: queryKeys.clinical.documents.all,
  });

  // Документы по encounter
  if (encounterId) {
    queryClient.invalidateQueries({
      queryKey: queryKeys.clinical.documents.byEncounter(encounterId),
    });
  }

  // Черновики в Мой кабинет
  queryClient.invalidateQueries({
    queryKey: queryKeys.workplace.drafts(staffId, isAdmin),
  });

  // Недавние документы
  queryClient.invalidateQueries({
    queryKey: queryKeys.workplace.recentDocuments(staffId, isAdmin),
  });

  // Активность
  queryClient.invalidateQueries({
    predicate: (query) =>
      query.queryKey[0] === 'my-documents-activity' ||
      query.queryKey[0] === 'my-documents-analytics' ||
      query.queryKey[0] === 'my-documents-period',
  });

  // Шаблоны (для обновления статистики использования)
  queryClient.invalidateQueries({
    queryKey: queryKeys.workplace.templates.smart,
  });

  // Encounters
  queryClient.invalidateQueries({
    queryKey: queryKeys.clinical.encounters.all,
  });

  // Emit событие для синхронизации через Event Bus
  medicalEventBus.emit('DOCUMENT_CREATED', {
    documentId: data.documentId,
    patientId,
    encounterId,
  });
}

/**
 * Инвалидировать данные после подписания документа
 */
export function invalidateAfterDocumentSigning(
  queryClient: QueryClient,
  data: {
    documentId: string;
    patientId: string;
    encounterId?: string;
  }
): void {
  console.log(
    `[InvalidationStrategies] Инвалидация после подписания документа ${data.documentId}`
  );

  invalidatePatientData(queryClient, data.patientId);

  // Документ
  queryClient.invalidateQueries({
    queryKey: queryKeys.clinical.documents.detail(data.documentId),
  });

  // Списки документов
  queryClient.invalidateQueries({
    queryKey: queryKeys.clinical.documents.all,
  });

  // Emit событие
  medicalEventBus.emit('DOCUMENT_SIGNED', {
    documentId: data.documentId,
    patientId: data.patientId,
  });
}

/**
 * Инвалидировать данные после создания/обновления Encounter
 */
export function invalidateAfterEncounterChange(
  queryClient: QueryClient,
  data: {
    encounterId: string;
    patientId: string;
  }
): void {
  console.log(
    `[InvalidationStrategies] Инвалидация после изменения Encounter ${data.encounterId}`
  );

  // Encounter
  queryClient.invalidateQueries({
    queryKey: queryKeys.clinical.encounters.detail(data.encounterId),
  });

  // Списки encounters
  queryClient.invalidateQueries({
    queryKey: queryKeys.clinical.encounters.all,
  });

  // Encounters пациента
  queryClient.invalidateQueries({
    queryKey: queryKeys.clinical.encounters.byPatient(data.patientId),
  });

  // Документы encounter
  queryClient.invalidateQueries({
    queryKey: queryKeys.clinical.documents.byEncounter(data.encounterId),
  });

  // Данные пациента
  invalidatePatientData(queryClient, data.patientId);
}

/**
 * Инвалидировать данные после использования шаблона
 */
export function invalidateAfterTemplateUsage(
  queryClient: QueryClient,
  data: {
    templateId: string;
    documentId: string;
    patientId: string;
  }
): void {
  console.log(
    `[InvalidationStrategies] Инвалидация после использования шаблона ${data.templateId}`
  );

  invalidateAfterDocumentCreation(queryClient, {
    documentId: data.documentId,
    patientId: data.patientId,
  });

  // Emit событие использования шаблона
  medicalEventBus.emit('TEMPLATE_USED', {
    templateId: data.templateId,
    documentId: data.documentId,
    patientId: data.patientId,
  });
}

