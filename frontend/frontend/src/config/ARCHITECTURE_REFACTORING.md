# Архитектурный рефакторинг системы RehabCenter

## Обзор

Проведен масштабный рефакторинг для решения проблем:
- **Разрозненность модулей**: Действия в одном модуле не обновляли данные в других
- **Задержки в обновлении**: UI ждал серверных запросов вместо оптимистичных обновлений
- **Хрупкая логика**: Цепочка "Шаблон -> Encounter -> Документ" была подвержена ошибкам

## Новые компоненты архитектуры

### 1. Централизованная система Query Keys (`config/queryKeys.ts`)

**Проблема**: Hardcoded строки типа `'clinical-documents-all'` разбросаны по коду, что приводит к опечаткам и неконсистентности.

**Решение**: Типобезопасная фабрика query keys с иерархической структурой.

```typescript
import { queryKeys } from '@/config/queryKeys'

// Вместо:
queryKey: ['clinical-documents-patient', patientId]

// Используем:
queryKey: queryKeys.clinical.documents.byPatient(patientId)
```

### 2. Medical Event Bus (`services/MedicalEventBus.ts`)

**Проблема**: Модули не знали о действиях друг друга, требовалась ручная инвалидация кэша.

**Решение**: Pub/Sub система для мгновенной синхронизации между модулями.

```typescript
import { medicalEventBus } from '@/services/MedicalEventBus'

// Отправка события при создании документа
medicalEventBus.emit('DOCUMENT_CREATED', {
  documentId: document.id,
  patientId: document.patientId,
  encounterId: document.encounterId,
})

// Подписка на события в компоненте
useEffect(() => {
  const unsubscribe = medicalEventBus.on('DOCUMENT_CREATED', (data) => {
    if (data.patientId === patientId) {
      // Обновляем список документов
      queryClient.invalidateQueries({
        queryKey: queryKeys.clinical.documents.byPatient(patientId),
      })
    }
  })
  return unsubscribe
}, [patientId])
```

### 3. Единая навигация (`hooks/useMedicalNavigation.ts`)

**Проблема**: Разрозненная навигация без prefetch и оптимистичных данных.

**Решение**: Централизованный хук с поддержкой prefetch и оптимистичной навигации.

```typescript
import { useMedicalNavigation } from '@/hooks/useMedicalNavigation'

const { openDocument, openPatient, backToWorkplace } = useMedicalNavigation()

// Мгновенный переход с оптимистичными данными
openDocument(documentId, {
  patientId,
  optimisticData: document, // Документ отображается сразу, пока идет загрузка
})
```

### 4. Стратегии инвалидации (`utils/InvalidationStrategies.ts`)

**Проблема**: Разрозненные `invalidateQueries` по всему коду, легко что-то забыть.

**Решение**: Централизованные функции, которые знают, какие запросы нужно инвалидировать.

```typescript
import { invalidateAfterDocumentCreation } from '@/utils/InvalidationStrategies'

// Вместо 20+ строк invalidateQueries:
invalidateAfterDocumentCreation(queryClient, {
  documentId: document.id,
  patientId: document.patientId,
  encounterId: document.encounterId,
  staffId: user.staffId,
  isAdmin: user.isAdmin,
})
```

## Миграция существующего кода

### Шаг 1: Замена query keys

**Было:**
```typescript
queryKey: ['clinical-documents-all', filters]
```

**Стало:**
```typescript
queryKey: queryKeys.clinical.documents.list(filters)
```

### Шаг 2: Использование Event Bus

**Было:**
```typescript
onSuccess: () => {
  queryClient.invalidateQueries({ queryKey: ['clinical-documents-all'] })
  queryClient.invalidateQueries({ queryKey: ['my-draft-documents'] })
  // ... еще 10 строк
}
```

**Стало:**
```typescript
onSuccess: (document) => {
  invalidateAfterDocumentCreation(queryClient, {
    documentId: document.id,
    patientId: document.patientId,
    // ...
  })
  medicalEventBus.emit('DOCUMENT_CREATED', { ... })
}
```

### Шаг 3: Использование единой навигации

**Было:**
```typescript
navigate(`/clinical?documentId=${document.id}&tab=1`)
```

**Стало:**
```typescript
openDocument(document.id, {
  patientId,
  optimisticData: document,
})
```

## Результаты

✅ **Мгновенная реактивность**: Документы появляются в EMK сразу после создания  
✅ **Типобезопасность**: Невозможно опечататься в query keys  
✅ **Консистентность**: Все модули синхронизированы через Event Bus  
✅ **Упрощение кода**: Меньше boilerplate, больше бизнес-логики  

## Следующие шаги

1. Постепенно мигрировать остальные компоненты на новую архитектуру
2. Добавить поддержку SignalR для real-time обновлений между вкладками браузера
3. Расширить Event Bus для других типов событий (назначения, диагнозы и т.д.)

