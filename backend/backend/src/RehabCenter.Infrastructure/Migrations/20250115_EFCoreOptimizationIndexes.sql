-- ============================================
-- Миграция: EF Core оптимизация - Composite индексы
-- Дата: 2025-01-15
-- Описание: Добавление composite индексов для оптимизации частых запросов
-- ============================================

-- 1. Индексы для Appointments (критичные для расписания)
-- Composite индекс для фильтрации по дате и ресурсу (самый частый запрос)
CREATE INDEX IF NOT EXISTS "IX_Appointments_ScheduledDateTime_ResourceId_IsDeleted" 
ON "Appointments" ("ScheduledDateTime", "ResourceId", "IsDeleted") 
WHERE "IsDeleted" = false;

-- Composite индекс для фильтрации по дате и сотруднику
CREATE INDEX IF NOT EXISTS "IX_Appointments_ScheduledDateTime_StaffId_IsDeleted" 
ON "Appointments" ("ScheduledDateTime", "StaffId", "IsDeleted") 
WHERE "IsDeleted" = false;

-- Composite индекс для фильтрации по дате и пациенту
CREATE INDEX IF NOT EXISTS "IX_Appointments_ScheduledDateTime_PatientId_IsDeleted" 
ON "Appointments" ("ScheduledDateTime", "PatientId", "IsDeleted") 
WHERE "IsDeleted" = false;

-- Composite индекс для фильтрации по статусу и дате
CREATE INDEX IF NOT EXISTS "IX_Appointments_Status_ScheduledDateTime_IsDeleted" 
ON "Appointments" ("Status", "ScheduledDateTime", "IsDeleted") 
WHERE "IsDeleted" = false;

-- 2. Индексы для AppointmentResources (many-to-many)
-- Composite индекс для поиска по ресурсу и времени (критично для проверки доступности)
CREATE INDEX IF NOT EXISTS "IX_AppointmentResources_ResourceId_StartTime_EndTime_IsDeleted" 
ON "AppointmentResources" ("ResourceId", "StartTime", "EndTime", "IsDeleted") 
WHERE "IsDeleted" = false;

-- Composite индекс для поиска по назначению и ресурсу
CREATE INDEX IF NOT EXISTS "IX_AppointmentResources_AppointmentId_ResourceId_IsDeleted" 
ON "AppointmentResources" ("AppointmentId", "ResourceId", "IsDeleted") 
WHERE "IsDeleted" = false;

-- 3. Индексы для Resources (для фильтрации по типу и статусу)
-- Composite индекс для поиска доступных ресурсов по типу
CREATE INDEX IF NOT EXISTS "IX_Resources_Type_AvailabilityStatus_IsActive_IsDeleted" 
ON "Resources" ("Type", "AvailabilityStatus", "IsActive", "IsDeleted") 
WHERE "IsDeleted" = false AND "IsActive" = true;

-- 4. Индексы для Patients (для поиска)
-- Composite индекс для поиска по ФИО
CREATE INDEX IF NOT EXISTS "IX_Patients_LastName_FirstName_MiddleName_IsDeleted" 
ON "Patients" ("LastName", "FirstName", "MiddleName", "IsDeleted") 
WHERE "IsDeleted" = false;

-- 5. Индексы для Staff (для фильтрации активных сотрудников)
-- Composite индекс для поиска активных сотрудников
CREATE INDEX IF NOT EXISTS "IX_Staff_IsActive_IsDeleted" 
ON "Staff" ("IsActive", "IsDeleted") 
WHERE "IsDeleted" = false AND "IsActive" = true;

-- 6. Индексы для Messages (для быстрого поиска по разговорам)
CREATE INDEX IF NOT EXISTS "IX_Messages_ConversationId_CreatedAt_IsDeleted" 
ON "Messages" ("ConversationId", "CreatedAt", "IsDeleted") 
WHERE "IsDeleted" = false;

-- 7. Индексы для MobileVisits (для расписания мобильных бригад)
CREATE INDEX IF NOT EXISTS "IX_MobileVisits_ScheduledDateTime_Status_IsDeleted" 
ON "MobileVisits" ("ScheduledDateTime", "Status", "IsDeleted") 
WHERE "IsDeleted" = false;

-- 8. Индексы для AuditLog (для фильтрации по времени и типу)
CREATE INDEX IF NOT EXISTS "IX_AuditLogs_Timestamp_EntityType_EntityId" 
ON "AuditLogs" ("Timestamp", "EntityType", "EntityId");

-- 9. Индексы для Notifications (для быстрого получения непрочитанных)
CREATE INDEX IF NOT EXISTS "IX_Notifications_UserId_IsRead_CreatedAt" 
ON "Notifications" ("UserId", "IsRead", "CreatedAt") 
WHERE "IsRead" = false;

-- 10. Индексы для Documents (для фильтрации по дате и категории)
CREATE INDEX IF NOT EXISTS "IX_Documents_CreatedAt_Category_IsDeleted" 
ON "Documents" ("CreatedAt", "Category", "IsDeleted") 
WHERE "IsDeleted" = false;

-- ============================================
-- Комментарии к индексам:
-- ============================================
-- WHERE clauses используются для partial indexes в PostgreSQL
-- Это уменьшает размер индекса и ускоряет запросы
-- 
-- Ожидаемый эффект:
-- - Запросы к Appointments: -30-40% времени выполнения
-- - Проверка доступности ресурсов: -50% времени выполнения
-- - Поиск пациентов: -25% времени выполнения
-- - Общее снижение нагрузки на БД: -20-30%

