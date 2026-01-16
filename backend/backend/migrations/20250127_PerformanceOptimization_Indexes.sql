-- ЭТАП 2: Оптимизация производительности - Дополнительные индексы
-- Дата: 2025-01-27
-- Описание: Создание индексов для оптимизации часто используемых запросов

-- 1. Индексы для Appointments (оптимизация фильтрации по датам и статусам)
CREATE INDEX IF NOT EXISTS "IX_Appointments_ScheduledDateTime_Status_IsDeleted" 
ON public."Appointments" ("ScheduledDateTime", "Status", "IsDeleted") 
WHERE "IsDeleted" = false;

CREATE INDEX IF NOT EXISTS "IX_Appointments_Status_IsDeleted" 
ON public."Appointments" ("Status", "IsDeleted") 
WHERE "IsDeleted" = false;

-- 2. Индексы для AppointmentResources (оптимизация Join запросов)
CREATE INDEX IF NOT EXISTS "IX_AppointmentResources_AppointmentId_ResourceId_IsDeleted" 
ON public."AppointmentResources" ("AppointmentId", "ResourceId", "IsDeleted") 
WHERE "IsDeleted" = false;

CREATE INDEX IF NOT EXISTS "IX_AppointmentResources_ResourceId_StartTime_EndTime" 
ON public."AppointmentResources" ("ResourceId", "StartTime", "EndTime") 
WHERE "IsDeleted" = false AND "StartTime" IS NOT NULL AND "EndTime" IS NOT NULL;

-- 3. Индексы для Resources (оптимизация фильтрации по типу и статусу)
-- Примечание: AvailabilityStatus может отсутствовать в таблице, используем только Type и IsActive
CREATE INDEX IF NOT EXISTS "IX_Resources_Type_IsActive_IsDeleted" 
ON public."Resources" ("Type", "IsActive", "IsDeleted") 
WHERE "IsDeleted" = false AND "IsActive" = true;

-- 4. Индексы для Services (оптимизация поиска активных услуг)
CREATE INDEX IF NOT EXISTS "IX_Services_IsActive_IsDeleted" 
ON public."Services" ("IsActive", "IsDeleted") 
WHERE "IsDeleted" = false AND "IsActive" = true;

-- 5. Индексы для Rooms (оптимизация поиска доступных кабинетов)
CREATE INDEX IF NOT EXISTS "IX_Rooms_IsActive_IsDeleted" 
ON public."Rooms" ("IsActive", "IsDeleted") 
WHERE "IsDeleted" = false AND "IsActive" = true;

-- 6. Индексы для Patients (оптимизация поиска по ФИО)
CREATE INDEX IF NOT EXISTS "IX_Patients_LastName_FirstName_MiddleName" 
ON public."Patients" ("LastName", "FirstName", "MiddleName") 
WHERE "IsDeleted" = false;

-- 7. Индексы для Staff (оптимизация поиска по ФИО)
CREATE INDEX IF NOT EXISTS "IX_Staff_LastName_FirstName_MiddleName" 
ON public."Staff" ("LastName", "FirstName", "MiddleName") 
WHERE "IsDeleted" = false;

-- 8. Составной индекс для частых запросов Appointments с фильтрацией по Staff и дате
CREATE INDEX IF NOT EXISTS "IX_Appointments_StaffId_ScheduledDateTime_Status" 
ON public."Appointments" ("StaffId", "ScheduledDateTime", "Status") 
WHERE "IsDeleted" = false AND "StaffId" IS NOT NULL;

-- 9. Составной индекс для частых запросов Appointments с фильтрацией по Room и дате
CREATE INDEX IF NOT EXISTS "IX_Appointments_RoomId_ScheduledDateTime_Status" 
ON public."Appointments" ("RoomId", "ScheduledDateTime", "Status") 
WHERE "IsDeleted" = false AND "RoomId" IS NOT NULL;

-- 10. Индекс для оптимизации запросов по PatientId с фильтрацией по дате
CREATE INDEX IF NOT EXISTS "IX_Appointments_PatientId_ScheduledDateTime_IsDeleted" 
ON public."Appointments" ("PatientId", "ScheduledDateTime", "IsDeleted") 
WHERE "IsDeleted" = false;

-- Комментарии для документации
COMMENT ON INDEX "IX_Appointments_ScheduledDateTime_Status_IsDeleted" IS 'Оптимизация запросов по расписанию с фильтрацией по статусу';
COMMENT ON INDEX "IX_AppointmentResources_AppointmentId_ResourceId_IsDeleted" IS 'Оптимизация Join запросов для загрузки ресурсов назначений';
COMMENT ON INDEX "IX_Resources_Type_AvailabilityStatus_IsActive_IsDeleted" IS 'Оптимизация поиска доступных ресурсов по типу';

