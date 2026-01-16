-- Материализованные представления для дашбордов
-- Обновляются автоматически каждые 5-10 минут для мгновенной загрузки статистики

-- Статистика по отделениям (занятость коек)
CREATE MATERIALIZED VIEW IF NOT EXISTS mv_ward_statistics AS
SELECT 
    w."Id" AS "WardId",
    w."Name" AS "WardName",
    COUNT(b."Id") FILTER (WHERE NOT b."IsDeleted") AS "TotalBeds",
    COUNT(b."Id") FILTER (WHERE NOT b."IsDeleted" AND b."Status" = 1) AS "OccupiedBeds",
    COUNT(b."Id") FILTER (WHERE NOT b."IsDeleted" AND b."Status" = 0) AS "AvailableBeds",
    ROUND(
        COUNT(b."Id") FILTER (WHERE NOT b."IsDeleted" AND b."Status" = 1)::NUMERIC / 
        NULLIF(COUNT(b."Id") FILTER (WHERE NOT b."IsDeleted"), 0) * 100, 
        2
    ) AS "OccupancyRate"
FROM "Wards" w
LEFT JOIN "Beds" b ON b."WardId" = w."Id"
WHERE NOT w."IsDeleted"
GROUP BY w."Id", w."Name";

-- Индекс для быстрого поиска
CREATE UNIQUE INDEX IF NOT EXISTS idx_mv_ward_statistics_ward_id 
ON mv_ward_statistics ("WardId");

-- Статистика по назначениям на сегодня
CREATE MATERIALIZED VIEW IF NOT EXISTS mv_appointments_today AS
SELECT 
    DATE(a."ScheduledDateTime") AS "Date",
    COUNT(*) AS "TotalAppointments",
    COUNT(*) FILTER (WHERE a."Status" = 1) AS "Scheduled",
    COUNT(*) FILTER (WHERE a."Status" = 2) AS "Completed",
    COUNT(*) FILTER (WHERE a."Status" = 3) AS "Cancelled",
    COUNT(*) FILTER (WHERE a."Status" = 4) AS "NoShow",
    COUNT(DISTINCT a."PatientId") AS "UniquePatients",
    COUNT(DISTINCT a."StaffId") AS "UniqueStaff"
FROM "Appointments" a
WHERE DATE(a."ScheduledDateTime") >= CURRENT_DATE - INTERVAL '7 days'
  AND NOT a."IsDeleted"
GROUP BY DATE(a."ScheduledDateTime");

-- Индекс для быстрого поиска по дате
CREATE UNIQUE INDEX IF NOT EXISTS idx_mv_appointments_today_date 
ON mv_appointments_today ("Date");

-- Статистика по пациентам
CREATE MATERIALIZED VIEW IF NOT EXISTS mv_patient_statistics AS
SELECT 
    1 AS "Id", -- Уникальный идентификатор для индекса
    COUNT(*) FILTER (WHERE NOT "IsDeleted") AS "TotalPatients",
    COUNT(*) FILTER (WHERE NOT "IsDeleted") AS "ActivePatients",
    COUNT(*) FILTER (WHERE NOT "IsDeleted" AND DATE("CreatedAt") = CURRENT_DATE) AS "NewPatientsToday",
    COUNT(*) FILTER (WHERE NOT "IsDeleted" AND DATE("CreatedAt") >= CURRENT_DATE - INTERVAL '30 days') AS "NewPatientsMonth"
FROM "Patients";

-- Уникальный индекс для CONCURRENTLY обновления
CREATE UNIQUE INDEX IF NOT EXISTS idx_mv_patient_statistics_id 
ON mv_patient_statistics ("Id");

-- Статистика по курсам реабилитации
CREATE MATERIALIZED VIEW IF NOT EXISTS mv_rehabilitation_courses AS
SELECT 
    1 AS "Id", -- Уникальный идентификатор для индекса
    COUNT(*) FILTER (WHERE NOT "IsDeleted") AS "TotalCourses",
    COUNT(*) FILTER (WHERE NOT "IsDeleted" AND "Status" = 1) AS "ActiveCourses",
    COUNT(*) FILTER (WHERE NOT "IsDeleted" AND "Status" = 2) AS "CompletedCourses",
    COUNT(*) FILTER (WHERE NOT "IsDeleted" AND "Status" = 3) AS "CancelledCourses",
    AVG(EXTRACT(EPOCH FROM ("EndDate" - "StartDate")) / 86400) FILTER (WHERE "EndDate" IS NOT NULL) AS "AvgDurationDays"
FROM "RehabilitationCourses";

-- Уникальный индекс для CONCURRENTLY обновления
CREATE UNIQUE INDEX IF NOT EXISTS idx_mv_rehabilitation_courses_id 
ON mv_rehabilitation_courses ("Id");

-- Функция для обновления всех материализованных представлений
CREATE OR REPLACE FUNCTION refresh_all_materialized_views()
RETURNS VOID AS $$
BEGIN
    REFRESH MATERIALIZED VIEW CONCURRENTLY mv_ward_statistics;
    REFRESH MATERIALIZED VIEW CONCURRENTLY mv_appointments_today;
    REFRESH MATERIALIZED VIEW CONCURRENTLY mv_patient_statistics;
    REFRESH MATERIALIZED VIEW CONCURRENTLY mv_rehabilitation_courses;
    
    RAISE NOTICE 'All materialized views refreshed at %', NOW();
END;
$$ LANGUAGE plpgsql;

-- Комментарии
COMMENT ON MATERIALIZED VIEW mv_ward_statistics IS 'Статистика по отделениям и занятости коек. Обновляется каждые 5-10 минут';
COMMENT ON MATERIALIZED VIEW mv_appointments_today IS 'Статистика по назначениям на сегодня и последние 7 дней';
COMMENT ON MATERIALIZED VIEW mv_patient_statistics IS 'Общая статистика по пациентам';
COMMENT ON MATERIALIZED VIEW mv_rehabilitation_courses IS 'Статистика по курсам реабилитации';
COMMENT ON FUNCTION refresh_all_materialized_views IS 'Обновляет все материализованные представления для дашбордов';

-- Примечание: Для автоматического обновления нужно настроить задачу (например, через Hangfire):
-- RecurringJob.AddOrUpdate("refresh-materialized-views", 
--     () => RefreshMaterializedViews(), 
--     "*/10 * * * *"); // Каждые 10 минут

