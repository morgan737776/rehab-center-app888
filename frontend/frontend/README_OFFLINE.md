# Offline-first (PWA) Реализация

## Обзор

Система поддерживает работу в офлайн-режиме через IndexedDB и очередь операций. Это позволяет врачам продолжать работу даже при отсутствии интернет-подключения.

## Архитектура

### 1. OfflineService (`src/services/offline.service.ts`)

Сервис для работы с IndexedDB:
- **Хранилище `queryCache`**: Кэширование данных запросов (Read-only Offline)
- **Хранилище `operationQueue`**: Очередь операций для синхронизации (Write-only Offline)
- **Хранилище `metadata`**: Метаданные системы

**Основные методы:**
- `init()`: Инициализация IndexedDB
- `isOnline()`: Проверка статуса подключения
- `onOnlineStatusChange(callback)`: Подписка на изменения статуса подключения
- `saveToCache(key, data, ttl)`: Сохранение данных в кэш
- `getFromCache(key)`: Получение данных из кэша
- `enqueueOperation(type, payload, priority)`: Добавление операции в очередь
- `getPendingOperations()`: Получение операций из очереди

### 2. OperationQueueService (`src/services/operationQueue.service.ts`)

Сервис для синхронизации операций из очереди:
- Автоматическая синхронизация при восстановлении подключения
- Обработка операций по приоритетам (high -> normal -> low)
- Retry механизм с максимальным количеством попыток

**Поддерживаемые операции:**
- `CREATE_CLINICAL_DOCUMENT`: Создание клинического документа
- `UPDATE_CLINICAL_DOCUMENT`: Обновление клинического документа
- `CREATE_CLINICAL_ORDER`: Создание клинического назначения
- `UPDATE_CLINICAL_ORDER`: Обновление клинического назначения

### 3. Query Persist Config (`src/config/queryPersistConfig.ts`)

Конфигурация персистентности кэша React Query:
- Автоматическое сохранение кэша в IndexedDB
- Восстановление кэша при инициализации приложения
- Сохранение кэша при выгрузке страницы

## Использование

### Read-only Offline (Кэширование для просмотра)

React Query автоматически кэширует данные запросов. При офлайн-режиме данные читаются из кэша.

**Пример:**
```typescript
const { data: documents } = useQuery({
  queryKey: ['clinical-documents', encounterId],
  queryFn: () => clinicalDocumentsService.getByEncounterId(encounterId),
  // React Query автоматически использует кэш при офлайн-режиме
})
```

### Write-only Offline (Очередь операций)

При создании/обновлении документов и назначений операции автоматически добавляются в очередь при офлайн-режиме.

**Пример:**
```typescript
const createMutation = useMutation({
  mutationFn: async (dto: CreateClinicalDocumentDto) => {
    // Проверяем, есть ли подключение к интернету
    if (!offlineService.isOnline() && offlineService.isAvailable()) {
      // Если офлайн, добавляем операцию в очередь
      const operationId = await offlineService.enqueueOperation(
        'CREATE_CLINICAL_DOCUMENT',
        { document: dto },
        'normal'
      )
      
      // Возвращаем локальный результат для оптимистичного обновления
      return {
        id: `offline-${operationId}`,
        ...dto,
        createdAt: new Date().toISOString(),
      } as ClinicalDocument
    }
    
    // Если онлайн, выполняем запрос напрямую
    return clinicalDocumentsService.create(dto)
  },
})
```

### Хук useOfflineMutation

Упрощенный хук для создания мутаций с поддержкой офлайн-режима:

```typescript
const createMutation = useOfflineMutation(
  (dto) => clinicalDocumentsService.create(dto),
  {
    operationType: 'CREATE_CLINICAL_DOCUMENT',
    priority: 'normal',
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['clinical-documents'] })
    },
  }
)
```

## Инициализация

Offline-сервисы инициализируются автоматически при старте приложения в `App.tsx`:

```typescript
useEffect(() => {
  const initOffline = async () => {
    try {
      await offlineService.init()
      setIsOfflineReady(true)

      // Начинаем синхронизацию операций из очереди
      operationQueueService.startSync()

      // Подписываемся на изменения статуса подключения
      const unsubscribe = offlineService.onOnlineStatusChange((isOnline) => {
        if (isOnline) {
          // При восстановлении подключения сразу синхронизируем операции
          operationQueueService.syncOperations()
        }
      })

      return () => {
        unsubscribe()
        operationQueueService.stopSync()
      }
    } catch (error) {
      console.error('Failed to initialize offline service:', error)
      setIsOfflineReady(true) // Продолжаем работу даже если offline сервис не инициализирован
    }
  }

  initOffline()
}, [])
```

## Приоритеты операций

- **high**: Критические операции (например, экстренные назначения)
- **normal**: Обычные операции (по умолчанию)
- **low**: Несущественные операции (можно отложить)

## Ограничения

1. **Read-only Offline**: Можно просматривать только кэшированные данные
2. **Write-only Offline**: Можно создавать/обновлять только новые записи
3. **Нет редактирования старых записей офлайн**: Редактирование существующих записей в офлайн-режиме не поддерживается (для предотвращения конфликтов)

## Мониторинг

Для мониторинга статуса очереди операций можно использовать:

```typescript
// Получить операции из очереди
const pendingOperations = await offlineService.getPendingOperations()

// Получить метаданные
const metadata = await offlineService.getMetadata('lastSyncTime')
```

## Зависимости

- `idb`: Библиотека для работы с IndexedDB
- `@tanstack/react-query`: Библиотека для управления состоянием запросов

## Установка

```bash
npm install idb
```

## Дальнейшее развитие

1. **Conflict Resolution**: Реализация механизма разрешения конфликтов при редактировании записей
2. **Background Sync**: Использование Background Sync API для синхронизации в фоновом режиме
3. **Optimistic Updates**: Улучшенная поддержка оптимистичных обновлений
4. **Offline Indicators**: Визуальные индикаторы статуса подключения в UI


