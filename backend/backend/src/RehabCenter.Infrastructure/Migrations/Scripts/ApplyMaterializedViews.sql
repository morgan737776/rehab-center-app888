-- ============================================
-- ЭТАП 2: Применение Materialized Views
-- Выполнить этот скрипт в PostgreSQL для создания Materialized Views
-- ============================================

-- Проверяем, что скрипт выполняется от имени пользователя с правами на создание объектов
DO $$
BEGIN
    IF NOT EXISTS (SELECT 1 FROM pg_roles WHERE rolname = current_user AND rolcreaterole = true) THEN
        RAISE NOTICE 'Выполняется от имени пользователя: %', current_user;
    END IF;
END $$;

-- ============================================
-- 1. Materialized View для Dashboard
-- ============================================

-- Удаляем существующее представление, если есть
DROP MATERIALIZED VIEW IF EXISTS public."DashboardStats" CASCADE;

-- Создаем Materialized View для статистики Dashboard
CREATE MATERIALIZED VIEW public."DashboardStats" AS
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
                        AND rc."Status" = 1 -- Active (CourseStatus.Active)
                )
                OR EXISTS (
                    SELECT 1 FROM "Appointments" a
                    WHERE a."PatientId" = p."Id"
                        AND NOT a."IsDeleted"
                        AND a."ScheduledDateTime" >= CURRENT_DATE
                        AND a."ScheduledDateTime" < CURRENT_DATE + INTERVAL '1 day'
                        AND a."Status" != 3 -- Not Cancelled (AppointmentStatus.Cancelled)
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
    CURRENT_TIMESTAMP AS "LastUpdated";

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
SECURITY DEFINER
AS $$
BEGIN
    REFRESH MATERIALIZED VIEW CONCURRENTLY public."DashboardStats";
    RAISE NOTICE 'DashboardStats обновлен: %', CURRENT_TIMESTAMP;
EXCEPTION
    WHEN OTHERS THEN
        RAISE WARNING 'Ошибка при обновлении DashboardStats: %', SQLERRM;
        -- Пытаемся обновить без CONCURRENTLY (если нет уникального индекса)
        BEGIN
            REFRESH MATERIALIZED VIEW public."DashboardStats";
        EXCEPTION
            WHEN OTHERS THEN
                RAISE EXCEPTION 'Не удалось обновить DashboardStats: %', SQLERRM;
        END;
END;
$$;

COMMENT ON FUNCTION public.refresh_dashboard_stats() IS 
'Обновляет Materialized View DashboardStats. Вызывается периодически (например, каждые 5 минут) через Hangfire или BackgroundService.';

-- Первоначальное заполнение
REFRESH MATERIALIZED VIEW public."DashboardStats";

-- ============================================
-- 2. Materialized View для расписания (Schedule)
-- ============================================

-- Удаляем существующее представление, если есть
DROP MATERIALIZED VIEW IF EXISTS public."ScheduleAppointmentsView" CASCADE;

-- Создаем Materialized View для расписания
CREATE MATERIALIZED VIEW public."ScheduleAppointmentsView" AS
SELECT 
    a."Id",
    a."PatientId",
    COALESCE(p."LastName" || ' ', '') || 
    COALESCE(p."FirstName" || ' ', '') || 
    COALESCE(p."MiddleName", '') AS "PatientFullName",
    a."StaffId",
    CASE 
        WHEN s."Id" IS NOT NULL THEN
            COALESCE(s."LastName" || ' ', '') || 
            COALESCE(s."FirstName" || ' ', '') || 
            COALESCE(s."MiddleName", '')
        ELSE NULL
    END AS "StaffFullName",
    a."ServiceId",
    sv."Name" AS "ServiceName",
    a."ScheduledDateTime",
    a."DurationMinutes",
    a."Status",
    a."Notes",
    a."CreatedAt",
    a."UpdatedAt",
    -- Ресурсы назначения (кабинеты)
    (
        SELECT STRING_AGG(DISTINCT r."Name", ', ' ORDER BY r."Name")
        FROM "AppointmentResources" ar
        INNER JOIN "Resources" r ON ar."ResourceId" = r."Id"
        WHERE ar."AppointmentId" = a."Id"
            AND r."Type"::text = '1' -- Room
            AND NOT ar."IsDeleted"
            AND NOT r."IsDeleted"
    ) AS "RoomNames",
    -- Ресурсы назначения (оборудование)
    (
        SELECT STRING_AGG(DISTINCT r."Name", ', ' ORDER BY r."Name")
        FROM "AppointmentResources" ar
        INNER JOIN "Resources" r ON ar."ResourceId" = r."Id"
        WHERE ar."AppointmentId" = a."Id"
            AND r."Type"::text = '2' -- Equipment
            AND NOT ar."IsDeleted"
            AND NOT r."IsDeleted"
    ) AS "EquipmentNames"
FROM "Appointments" a
INNER JOIN "Patients" p ON a."PatientId" = p."Id"
LEFT JOIN "Staff" s ON a."StaffId" = s."Id"
LEFT JOIN "Services" sv ON a."ServiceId" = sv."Id"
WHERE NOT a."IsDeleted"
    AND NOT p."IsDeleted";

-- Индексы для быстрого поиска
CREATE INDEX IF NOT EXISTS "IX_ScheduleAppointmentsView_ScheduledDateTime" 
ON public."ScheduleAppointmentsView" ("ScheduledDateTime");

CREATE INDEX IF NOT EXISTS "IX_ScheduleAppointmentsView_StaffId" 
ON public."ScheduleAppointmentsView" ("StaffId");

CREATE INDEX IF NOT EXISTS "IX_ScheduleAppointmentsView_PatientId" 
ON public."ScheduleAppointmentsView" ("PatientId");

CREATE INDEX IF NOT EXISTS "IX_ScheduleAppointmentsView_Status" 
ON public."ScheduleAppointmentsView" ("Status");

CREATE INDEX IF NOT EXISTS "IX_ScheduleAppointmentsView_ServiceId" 
ON public."ScheduleAppointmentsView" ("ServiceId");

-- Композитный индекс для частых запросов
CREATE INDEX IF NOT EXISTS "IX_ScheduleAppointmentsView_DateTime_Status" 
ON public."ScheduleAppointmentsView" ("ScheduledDateTime", "Status");

COMMENT ON MATERIALIZED VIEW public."ScheduleAppointmentsView" IS 
'Materialized View для расписания назначений. Содержит предварительно объединенные данные из Patients, Staff, Services и Resources. Обновляется периодически.';

-- Функция для обновления Materialized View расписания
CREATE OR REPLACE FUNCTION public.refresh_schedule_view()
RETURNS void
LANGUAGE plpgsql
SECURITY DEFINER
AS $$
BEGIN
    REFRESH MATERIALIZED VIEW CONCURRENTLY public."ScheduleAppointmentsView";
    RAISE NOTICE 'ScheduleAppointmentsView обновлен: %', CURRENT_TIMESTAMP;
EXCEPTION
    WHEN OTHERS THEN
        RAISE WARNING 'Ошибка при обновлении ScheduleAppointmentsView: %', SQLERRM;
        -- Пытаемся обновить без CONCURRENTLY
        BEGIN
            REFRESH MATERIALIZED VIEW public."ScheduleAppointmentsView";
        EXCEPTION
            WHEN OTHERS THEN
                RAISE EXCEPTION 'Не удалось обновить ScheduleAppointmentsView: %', SQLERRM;
        END;
END;
$$;

COMMENT ON FUNCTION public.refresh_schedule_view() IS 
'Обновляет Materialized View ScheduleAppointmentsView. Вызывается периодически (например, каждую минуту) или при изменении расписания.';

-- Первоначальное заполнение
REFRESH MATERIALIZED VIEW public."ScheduleAppointmentsView";

-- ============================================
-- 3. Предоставление прав доступа
-- ============================================

-- Предоставляем права на чтение Materialized Views
GRANT SELECT ON public."DashboardStats" TO PUBLIC;
GRANT SELECT ON public."ScheduleAppointmentsView" TO PUBLIC;

-- Предоставляем права на выполнение функций обновления (только для приложения)
-- GRANT EXECUTE ON FUNCTION public.refresh_dashboard_stats() TO "your_app_user";
-- GRANT EXECUTE ON FUNCTION public.refresh_schedule_view() TO "your_app_user";

-- ============================================
-- 4. Проверка создания
-- ============================================

DO $$
BEGIN
    RAISE NOTICE 'Materialized Views успешно созданы!';
    RAISE NOTICE 'DashboardStats: % строк', (SELECT COUNT(*) FROM public."DashboardStats");
    RAISE NOTICE 'ScheduleAppointmentsView: % строк', (SELECT COUNT(*) FROM public."ScheduleAppointmentsView");
END $$;

