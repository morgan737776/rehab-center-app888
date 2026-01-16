-- Детальный анализ медленных запросов
-- Выполнить после нагрузочного теста для выявления проблемных запросов

-- 1. Проверка использования индексов
SELECT 
    schemaname,
    tablename,
    indexname,
    idx_scan AS "Index Scans",
    idx_tup_read AS "Tuples Read",
    idx_tup_fetch AS "Tuples Fetched",
    CASE 
        WHEN idx_scan = 0 THEN 'UNUSED'
        WHEN idx_scan < 10 THEN 'RARELY USED'
        ELSE 'USED'
    END AS "Usage Status"
FROM pg_stat_user_indexes
WHERE schemaname = 'public'
ORDER BY idx_scan DESC
LIMIT 30;

-- 2. Анализ таблиц с высоким Seq Scan
SELECT 
    schemaname,
    relname AS "Table",
    seq_scan AS "Seq Scans",
    seq_tup_read AS "Sequential Tuples Read",
    idx_scan AS "Index Scans",
    idx_tup_fetch AS "Index Tuples Fetched",
    CASE 
        WHEN seq_scan = 0 THEN 0
        ELSE ROUND(100.0 * seq_scan / (seq_scan + idx_scan), 2)
    END AS "Seq Scan %",
    n_tup_ins + n_tup_upd + n_tup_del AS "Total Writes",
    n_live_tup AS "Live Tuples",
    n_dead_tup AS "Dead Tuples",
    CASE 
        WHEN n_live_tup = 0 THEN 0
        ELSE ROUND(100.0 * n_dead_tup / (n_live_tup + n_dead_tup), 2)
    END AS "Dead Tuple %"
FROM pg_stat_user_tables
WHERE schemaname = 'public'
ORDER BY seq_scan DESC
LIMIT 20;

-- 3. Медленные запросы (требует pg_stat_statements)
-- Если расширение не включено, этот запрос не сработает
-- Для включения: ALTER SYSTEM SET shared_preload_libraries = 'pg_stat_statements';
SELECT 
    query,
    calls,
    total_exec_time,
    mean_exec_time,
    max_exec_time,
    ROUND(100.0 * shared_blks_hit / NULLIF(shared_blks_hit + shared_blks_read, 0), 2) AS "Cache Hit %"
FROM pg_stat_statements
WHERE mean_exec_time > 100 -- Запросы с средним временем > 100ms
ORDER BY mean_exec_time DESC
LIMIT 20;

-- 4. Запросы к таблице Appointments
EXPLAIN (ANALYZE, BUFFERS, VERBOSE) 
SELECT COUNT(*) 
FROM "Appointments"
WHERE "IsDeleted" = false 
  AND "ScheduledDateTime" >= CURRENT_DATE 
  AND "ScheduledDateTime" < CURRENT_DATE + INTERVAL '1 day'
  AND "Status" != 3; -- Cancelled

-- 5. Запросы к таблице Patients
EXPLAIN (ANALYZE, BUFFERS, VERBOSE) 
SELECT COUNT(*) 
FROM "Patients"
WHERE "IsDeleted" = false;

-- 6. Запрос dashboard с проекцией (сегодняшние назначения)
EXPLAIN (ANALYZE, BUFFERS, VERBOSE)
SELECT 
    a."Id",
    (p."FirstName" || ' ' || p."LastName") AS "PatientName",
    (s."FirstName" || ' ' || s."LastName") AS "StaffName",
    sv."Name" AS "ServiceName",
    a."ScheduledDateTime",
    a."Status"::text
FROM "Appointments" a
INNER JOIN "Patients" p ON a."PatientId" = p."Id"
INNER JOIN "Staff" s ON a."StaffId" = s."Id"
INNER JOIN "Services" sv ON a."ServiceId" = sv."Id"
WHERE a."IsDeleted" = false
  AND a."ScheduledDateTime" >= CURRENT_DATE
  AND a."ScheduledDateTime" < CURRENT_DATE + INTERVAL '1 day'
  AND a."Status" != 3
ORDER BY a."ScheduledDateTime"
LIMIT 10;

-- 7. Проверка блокировок (активные запросы)
SELECT 
    pid,
    now() - pg_stat_activity.query_start AS "Duration",
    state,
    wait_event_type,
    wait_event,
    query
FROM pg_stat_activity
WHERE state != 'idle'
  AND query NOT LIKE '%pg_stat_activity%'
ORDER BY query_start;

-- 8. Статистика по размерам таблиц и индексов
SELECT 
    schemaname,
    tablename,
    pg_size_pretty(pg_total_relation_size(schemaname||'.'||tablename)) AS "Total Size",
    pg_size_pretty(pg_relation_size(schemaname||'.'||tablename)) AS "Table Size",
    pg_size_pretty(pg_indexes_size(schemaname||'.'||tablename)) AS "Index Size",
    (SELECT COUNT(*) FROM pg_indexes WHERE schemaname = t.schemaname AND tablename = t.tablename) AS "Index Count"
FROM pg_tables t
WHERE schemaname = 'public'
ORDER BY pg_total_relation_size(schemaname||'.'||tablename) DESC
LIMIT 15;

