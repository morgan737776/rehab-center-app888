# Исправление функционала записи на ОК и ВК

## Выполненные изменения

### 1. Исправлен сервис создания записей (`CommitteeSchedulingService.cs`)

**Проблемы:**
- Использовалась транзакция с `IsolationLevel.Serializable`, которая могла вызывать deadlock
- Недостаточное логирование ошибок
- Неполная инициализация полей `WaitingListEntry`

**Исправления:**
- Заменена транзакция на обычную (`ReadCommitted`)
- Добавлено детальное логирование на всех этапах создания записи
- Полная инициализация всех полей `BaseEntity` для `WaitingListEntry`
- Улучшена обработка ошибок с детальным логированием

### 2. Добавлены фильтры мягкого удаления (`RehabCenterDbContext.cs`)

Добавлены `HasQueryFilter` для всех сущностей социального мониторинга:
- `CallRecord`
- `CommitteeAppointment`
- `CommitteeMember`
- `WaitingListEntry`
- `Blacklist`

Это гарантирует, что удаленные записи не будут возвращаться в запросах.

### 3. Исправлен API контроллер (`CommitteeController.cs`)

**Исправления:**
- Исправлена ошибка в `BookMedicalCommission` - неправильный тип комиссии в SignalR уведомлении
- Добавлено логирование ошибок в `BookMedicalCommission`
- Добавлено детальное логирование в `BookScreening`

### 4. Создана миграция для проверки структуры БД

Создан файл `20251119_FixCommitteeAppointments.sql` который:
- Проверяет и создает недостающие индексы
- Проверяет и создает внешние ключи
- Проверяет наличие всех необходимых колонок
- Обновляет значения по умолчанию для существующих записей

## Структура БД

### Таблица `CommitteeAppointments`

```sql
CREATE TABLE "CommitteeAppointments" (
    "Id" uuid NOT NULL PRIMARY KEY,
    "CommitteeType" integer NOT NULL,  -- 0 = Screening (ОК), 1 = MedicalCommission (ВК)
    "Floor" integer NOT NULL,          -- 1, 2, 3 (комиссия)
    "ScheduledDateTime" timestamp with time zone NOT NULL,
    "ActualStartDateTime" timestamp with time zone NULL,
    "ActualEndDateTime" timestamp with time zone NULL,
    "Status" integer NOT NULL DEFAULT 0, -- 0 = Scheduled, 1 = InProgress, 2 = Completed, 3 = Cancelled, 4 = NoShow
    "CallRecordId" uuid NOT NULL,
    "PatientId" uuid NULL,
    "IsPassed" boolean NULL,           -- null = не проведено, true = прошёл, false = отклонён
    "ResultNotes" text NULL,
    "ResultDate" timestamp with time zone NULL,
    "WaitingListEntryId" uuid NULL,
    "CreatedAt" timestamp with time zone NOT NULL DEFAULT (now() at time zone 'utc'),
    "UpdatedAt" timestamp with time zone NULL,
    "IsDeleted" boolean NOT NULL DEFAULT false,
    "DeletedAt" timestamp with time zone NULL,
    CONSTRAINT "FK_CommitteeAppointments_CallRecords_CallRecordId" 
        FOREIGN KEY ("CallRecordId") REFERENCES "CallRecords" ("Id") ON DELETE RESTRICT,
    CONSTRAINT "FK_CommitteeAppointments_Patients_PatientId" 
        FOREIGN KEY ("PatientId") REFERENCES "Patients" ("Id") ON DELETE SET NULL,
    CONSTRAINT "FK_CommitteeAppointments_WaitingListEntries_WaitingListEntryId" 
        FOREIGN KEY ("WaitingListEntryId") REFERENCES "WaitingListEntries" ("Id") ON DELETE SET NULL
);
```

### Индексы

- `IX_CommitteeAppointments_CallRecordId` - для быстрого поиска по звонку
- `IX_CommitteeAppointments_PatientId` - для быстрого поиска по пациенту
- `IX_CommitteeAppointments_ScheduledDateTime` - для сортировки по дате
- `IX_CommitteeAppointments_ScheduledDateTime_Floor_CommitteeType` - для проверки доступности слотов
- `IX_CommitteeAppointments_Status` - для фильтрации по статусу

## API Endpoints

### POST `/api/committees/screening`
Запись на отборочную комиссию (ОК)

**Request:**
```json
{
  "callRecordId": "guid",
  "floor": 1,  // 1, 2, или 3
  "scheduledDateTime": "2025-11-20T10:00:00Z"
}
```

**Response:**
- `200 OK` - запись создана успешно
- `400 Bad Request` - слот занят (добавлено в лист ожидания)
- `404 Not Found` - запись звонка не найдена
- `500 Internal Server Error` - ошибка сервера

### POST `/api/committees/medical-commission`
Запись на врачебную комиссию (ВК)

**Требования:**
- Звонок должен иметь статус `ScreeningPassed` (прошел ОК)
- Должен быть создан пациент (ЭМК)

**Request:**
```json
{
  "callRecordId": "guid",
  "floor": 1,
  "scheduledDateTime": "2025-11-20T14:00:00Z"
}
```

### GET `/api/committees/schedule`
Получить расписание комиссий

**Query Parameters:**
- `committeeType` (optional) - 0 = ОК, 1 = ВК
- `floor` (optional) - 1, 2, или 3
- `startDate` (optional) - начальная дата
- `endDate` (optional) - конечная дата

### GET `/api/committees/slots`
Получить доступные слоты на указанную дату

**Query Parameters:**
- `committeeType` - 0 = ОК, 1 = ВК
- `floor` - 1, 2, или 3
- `date` - дата для проверки

### PUT `/api/committees/{id}`
Обновить запись на комиссию (требуется роль Registrar или выше)

### DELETE `/api/committees/{id}`
Отменить запись на комиссию (требуется роль Registrar или выше)

### POST `/api/committees/{id}/complete`
Отметить комиссию как завершённую (требуется роль Doctor или выше)

**Request:**
```json
{
  "isPassed": true,
  "resultNotes": "Комиссия пройдена успешно"
}
```

## Логирование

Все операции логируются с детальной информацией:
- Создание записи
- Обновление статуса звонка
- Добавление в лист ожидания
- Ошибки с полным стеком вызовов

Логи можно просмотреть командой:
```bash
docker logs rehabcenter-api --tail 200 | grep -i "committee\|screening\|medical"
```

## Тестирование

Для проверки работы функционала:

1. **Создать запись на ОК:**
   ```bash
   curl -X POST http://localhost:5000/api/committees/screening \
     -H "Content-Type: application/json" \
     -H "Authorization: Bearer <token>" \
     -d '{
       "callRecordId": "<guid>",
       "floor": 1,
       "scheduledDateTime": "2025-11-20T10:00:00Z"
     }'
   ```

2. **Проверить расписание:**
   ```bash
   curl http://localhost:5000/api/committees/schedule?committeeType=0&floor=1
   ```

3. **Проверить доступные слоты:**
   ```bash
   curl "http://localhost:5000/api/committees/slots?committeeType=0&floor=1&date=2025-11-20"
   ```

## Применение миграции

Для применения миграции БД:

```bash
# В контейнере БД
docker exec -it rehabcenter-db psql -U postgres -d rehabcenter -f /path/to/20251119_FixCommitteeAppointments.sql
```

Или через EF Core миграции (если настроены).

## Статусы CallRecord

- `New` (0) - новый звонок
- `ScreeningAssigned` (1) - назначено ОК
- `ScreeningPassed` (2) - пройдено ОК успешно
- `ScreeningRejected` (3) - отклонено ОК
- `MedicalCommissionAssigned` (4) - назначено ВК
- `MedicalCommissionPassed` (5) - прошёл ВК
- `MedicalCommissionRejected` (6) - отклонён ВК
- `Blacklisted` (7) - в чёрном списке
- `Cancelled` (8) - отменено

## Статусы CommitteeAppointment

- `Scheduled` (0) - запланировано
- `InProgress` (1) - в процессе
- `Completed` (2) - завершено
- `Cancelled` (3) - отменено
- `NoShow` (4) - не явился


