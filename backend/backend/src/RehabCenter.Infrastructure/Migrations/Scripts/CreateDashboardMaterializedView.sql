-- ============================================
-- ЭТАП 2: Materialized View для Dashboard
-- Оптимизация тяжелых запросов с множественными Join'ами
-- ============================================

-- Materialized View для статистики Dashboard
-- Обновляется периодически (через REFRESH MATERIALIZED VIEW)
-- Используется для быстрого получения статистики без сложных запросов

CREATE MATERIALIZED VIEW IF NOT EXISTS public."DashboardStats" AS
SELECT 
    -- Активные пациенты (с активными курсами или назначениями на сегодня)
    (
        SELECT COUNT(DISTINCT p."Id")
        FROM "Patients" p
        WHERE NOT p."IsDeleted"
            AND (
                EXISTS (
                    SELECT 1 FROM "RehabilitationCourses" rc
                    WHERE rc."PatientId" = p."Id"
                        AND NOT rc."IsDeleted"
                        AND rc."Status" = 1 -- Active
                )
                OR EXISTS (
                    SELECT 1 FROM "Appointments" a
                    WHERE a."PatientId" = p."Id"
                        AND NOT a."IsDeleted"
                        AND a."ScheduledDateTime" >= CURRENT_DATE
                        AND a."ScheduledDateTime" < CURRENT_DATE + INTERVAL '1 day'
                )
            )
    ) AS "ActivePatients",
    
    -- Назначения на сегодня
    (
        SELECT COUNT(*)
        FROM "Appointments" a
        WHERE NOT a."IsDeleted"
            AND a."ScheduledDateTime" >= CURRENT_DATE
            AND a."ScheduledDateTime" < CURRENT_DATE + INTERVAL '1 day'
            AND a."Status" != 3 -- Not Cancelled
    ) AS "TodayAppointments",
    
    -- Доступные койки
    (
        SELECT COUNT(*)
        FROM "Beds" b
        WHERE NOT b."IsDeleted"
            AND NOT EXISTS (
                SELECT 1 FROM "BedOccupancies" bo
                WHERE bo."BedId" = b."Id"
                    AND NOT bo."IsDeleted"
                    AND bo."DischargeDate" IS NULL
            )
    ) AS "AvailableBeds",
    
    -- Активные курсы реабилитации
    (
        SELECT COUNT(*)
        FROM "RehabilitationCourses" rc
        WHERE NOT rc."IsDeleted"
            AND rc."Status" = 1 -- Active
    ) AS "ActiveRehabCourses",
    
    -- Всего пациентов
    (
        SELECT COUNT(*)
        FROM "Patients" p
        WHERE NOT p."IsDeleted"
    ) AS "TotalPatients",
    
    -- Всего сотрудников
    (
        SELECT COUNT(*)
        FROM "Staff" s
        WHERE NOT s."IsDeleted"
            AND s."IsActive" = true
    ) AS "TotalStaff",
    
    -- Время обновления
    CURRENT_TIMESTAMP AS "LastUpdated"
WITH NO DATA;

-- Создаем уникальный индекс для быстрого доступа
CREATE UNIQUE INDEX IF NOT EXISTS "IX_DashboardStats_LastUpdated" 
ON public."DashboardStats" ("LastUpdated");

-- Комментарии
COMMENT ON MATERIALIZED VIEW public."DashboardStats" IS 
'Materialized View для статистики Dashboard. Обновляется периодически через REFRESH MATERIALIZED VIEW. Используется для быстрого получения статистики без сложных запросов с множественными Join''ами.';

-- Функция для обновления Materialized View
CREATE OR REPLACE FUNCTION public.refresh_dashboard_stats()
RETURNS void
LANGUAGE plpgsql
AS $$
BEGIN
    REFRESH MATERIALIZED VIEW CONCURRENTLY public."DashboardStats";
    RAISE NOTICE 'DashboardStats обновлен: %', CURRENT_TIMESTAMP;
END;
$$;

COMMENT ON FUNCTION public.refresh_dashboard_stats() IS 
'Обновляет Materialized View DashboardStats. Вызывается периодически (например, каждые 5 минут) через Hangfire или BackgroundService.';

-- Первоначальное заполнение
REFRESH MATERIALIZED VIEW public."DashboardStats";

-- ============================================
-- Materialized View для расписания (Schedule)
-- ============================================

CREATE MATERIALIZED VIEW IF NOT EXISTS public."ScheduleAppointmentsView" AS
SELECT 
    a."Id",
    a."PatientId",
    p."FirstName" || ' ' || p."LastName" || COALESCE(' ' || p."MiddleName", '') AS "PatientFullName",
    a."StaffId",
    s."FirstName" || ' ' || s."LastName" || COALESCE(' ' || s."MiddleName", '') AS "StaffFullName",
    a."ServiceId",
    sv."Name" AS "ServiceName",
    a."ScheduledDateTime",
    a."Duration",
    a."Status",
    a."Notes",
    a."CreatedAt",
    a."UpdatedAt",
    -- Ресурсы назначения (кабинеты)
    (
        SELECT STRING_AGG(r."Name", ', ')
        FROM "AppointmentResources" ar
        INNER JOIN "Resources" r ON ar."ResourceId" = r."Id"
        WHERE ar."AppointmentId" = a."Id"
            AND r."Type" = 1 -- Room
            AND NOT ar."IsDeleted"
            AND NOT r."IsDeleted"
    ) AS "RoomNames",
    -- Ресурсы назначения (оборудование)
    (
        SELECT STRING_AGG(r."Name", ', ')
        FROM "AppointmentResources" ar
        INNER JOIN "Resources" r ON ar."ResourceId" = r."Id"
        WHERE ar."AppointmentId" = a."Id"
            AND r."Type" = 2 -- Equipment
            AND NOT ar."IsDeleted"
            AND NOT r."IsDeleted"
    ) AS "EquipmentNames"
FROM "Appointments" a
INNER JOIN "Patients" p ON a."PatientId" = p."Id"
LEFT JOIN "Staff" s ON a."StaffId" = s."Id"
LEFT JOIN "Services" sv ON a."ServiceId" = sv."Id"
WHERE NOT a."IsDeleted"
    AND NOT p."IsDeleted"
WITH NO DATA;

-- Индексы для быстрого поиска
CREATE INDEX IF NOT EXISTS "IX_ScheduleAppointmentsView_ScheduledDateTime" 
ON public."ScheduleAppointmentsView" ("ScheduledDateTime");

CREATE INDEX IF NOT EXISTS "IX_ScheduleAppointmentsView_StaffId" 
ON public."ScheduleAppointmentsView" ("StaffId");

CREATE INDEX IF NOT EXISTS "IX_ScheduleAppointmentsView_PatientId" 
ON public."ScheduleAppointmentsView" ("PatientId");

CREATE INDEX IF NOT EXISTS "IX_ScheduleAppointmentsView_Status" 
ON public."ScheduleAppointmentsView" ("Status");

COMMENT ON MATERIALIZED VIEW public."ScheduleAppointmentsView" IS 
'Materialized View для расписания назначений. Содержит предварительно объединенные данные из Patients, Staff, Services и Resources. Обновляется периодически.';

-- Функция для обновления Materialized View расписания
CREATE OR REPLACE FUNCTION public.refresh_schedule_view()
RETURNS void
LANGUAGE plpgsql
AS $$
BEGIN
    REFRESH MATERIALIZED VIEW CONCURRENTLY public."ScheduleAppointmentsView";
    RAISE NOTICE 'ScheduleAppointmentsView обновлен: %', CURRENT_TIMESTAMP;
END;
$$;

COMMENT ON FUNCTION public.refresh_schedule_view() IS 
'Обновляет Materialized View ScheduleAppointmentsView. Вызывается периодически (например, каждую минуту) или при изменении расписания.';

-- Первоначальное заполнение
REFRESH MATERIALIZED VIEW public."ScheduleAppointmentsView";

-- ============================================
-- Триггеры для автоматического обновления Materialized Views
-- (опционально, можно обновлять через BackgroundService)
-- ============================================

-- Триггер для обновления DashboardStats при изменении данных
-- Можно настроить обновление через BackgroundService вместо триггеров
-- для большей гибкости и контроля

