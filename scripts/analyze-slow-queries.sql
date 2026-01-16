-- analyze-slow-queries.sql
-- Анализ медленных запросов и оптимизация базы данных

-- ============================================
-- 1. Включение расширения pg_stat_statements (если еще не включено)
-- ============================================
CREATE EXTENSION IF NOT EXISTS pg_stat_statements;

-- ============================================
-- 2. Топ-10 самых медленных запросов
-- ============================================
SELECT 
    query,
    calls as "Вызовов",
    total_exec_time::numeric(10,2) as "Общее время (ms)",
    mean_exec_time::numeric(10,2) as "Среднее время (ms)",
    min_exec_time::numeric(10,2) as "Мин время (ms)",
    max_exec_time::numeric(10,2) as "Макс время (ms)",
    stddev_exec_time::numeric(10,2) as "Стд отклонение (ms)"
FROM pg_stat_statements
WHERE mean_exec_time > 100 -- Запросы со средним временем > 100ms
  AND query NOT LIKE '%pg_stat_statements%' -- Исключаем служебные запросы
ORDER BY mean_exec_time DESC
LIMIT 10;

-- ============================================
-- 3. Запросы, выполняющиеся чаще всего
-- ============================================
SELECT 
    LEFT(query, 100) as "Запрос (первые 100 символов)",
    calls as "Количество вызовов",
    mean_exec_time::numeric(10,2) as "Среднее время (ms)",
    total_exec_time::numeric(10,2) as "Общее время (ms)"
FROM pg_stat_statements
WHERE query NOT LIKE '%pg_stat_statements%'
ORDER BY calls DESC
LIMIT 10;

-- ============================================
-- 4. Поиск неиспользуемых индексов
-- ============================================
SELECT 
    schemaname,
    tablename,
    indexname,
    idx_scan as "Использований",
    pg_size_pretty(pg_relation_size(indexrelid)) as "Размер"
FROM pg_stat_user_indexes
WHERE idx_scan = 0
  AND schemaname = 'public'
ORDER BY pg_relation_size(indexrelid) DESC
LIMIT 20;

-- ============================================
-- 5. Поиск таблиц без индексов или с недостаточными индексами
-- ============================================
SELECT 
    t.tablename,
    COUNT(i.indexname) as "Количество индексов",
    pg_size_pretty(pg_total_relation_size(quote_ident(t.schemaname)||'.'||quote_ident(t.tablename))) as "Размер таблицы"
FROM pg_tables t
LEFT JOIN pg_indexes i ON t.tablename = i.tablename AND t.schemaname = i.schemaname
WHERE t.schemaname = 'public'
  AND t.tablename NOT LIKE 'pg_%'
GROUP BY t.tablename, t.schemaname
HAVING COUNT(i.indexname) = 0 OR COUNT(i.indexname) = 1
ORDER BY pg_total_relation_size(quote_ident(t.schemaname)||'.'||quote_ident(t.tablename)) DESC
LIMIT 10;

-- ============================================
-- 6. Активные соединения и их запросы
-- ============================================
SELECT 
    pid,
    usename as "Пользователь",
    application_name as "Приложение",
    state,
    LEFT(query, 100) as "Запрос",
    query_start as "Начало запроса",
    now() - query_start as "Длительность"
FROM pg_stat_activity
WHERE state != 'idle'
  AND query NOT LIKE '%pg_stat_activity%'
ORDER BY query_start
LIMIT 20;

-- ============================================
-- 7. Размер таблиц и индексов
-- ============================================
SELECT 
    schemaname,
    tablename,
    pg_size_pretty(pg_total_relation_size(schemaname||'.'||tablename)) as "Полный размер",
    pg_size_pretty(pg_relation_size(schemaname||'.'||tablename)) as "Размер таблицы",
    pg_size_pretty(pg_total_relation_size(schemaname||'.'||tablename) - pg_relation_size(schemaname||'.'||tablename)) as "Размер индексов"
FROM pg_tables
WHERE schemaname = 'public'
ORDER BY pg_total_relation_size(schemaname||'.'||tablename) DESC
LIMIT 20;

-- ============================================
-- 8. Блокировки в базе данных
-- ============================================
SELECT 
    blocked_locks.pid AS blocked_pid,
    blocked_activity.usename AS blocked_user,
    blocking_locks.pid AS blocking_pid,
    blocking_activity.usename AS blocking_user,
    blocked_activity.query AS blocked_statement,
    blocking_activity.query AS blocking_statement
FROM pg_catalog.pg_locks blocked_locks
JOIN pg_catalog.pg_stat_activity blocked_activity ON blocked_activity.pid = blocked_locks.pid
JOIN pg_catalog.pg_locks blocking_locks 
    ON blocking_locks.locktype = blocked_locks.locktype
    AND blocking_locks.database IS NOT DISTINCT FROM blocked_locks.database
    AND blocking_locks.relation IS NOT DISTINCT FROM blocked_locks.relation
    AND blocking_locks.page IS NOT DISTINCT FROM blocked_locks.page
    AND blocking_locks.tuple IS NOT DISTINCT FROM blocked_locks.tuple
    AND blocking_locks.virtualxid IS NOT DISTINCT FROM blocked_locks.virtualxid
    AND blocking_locks.transactionid IS NOT DISTINCT FROM blocked_locks.transactionid
    AND blocking_locks.classid IS NOT DISTINCT FROM blocked_locks.classid
    AND blocking_locks.objid IS NOT DISTINCT FROM blocked_locks.objid
    AND blocking_locks.objsubid IS NOT DISTINCT FROM blocked_locks.objsubid
    AND blocking_locks.pid != blocked_locks.pid
JOIN pg_catalog.pg_stat_activity blocking_activity ON blocking_activity.pid = blocking_locks.pid
WHERE NOT blocked_locks.granted;

-- ============================================
-- 9. Статистика по таблицам (Seq Scan vs Index Scan)
-- ============================================
SELECT 
    schemaname,
    relname as "Таблица",
    seq_scan as "Последовательное сканирование",
    seq_tup_read as "Прочитано строк (Seq)",
    idx_scan as "Сканирование по индексу",
    idx_tup_fetch as "Получено строк (Idx)",
    CASE 
        WHEN seq_scan + idx_scan > 0 
        THEN ROUND(100.0 * seq_scan / (seq_scan + idx_scan), 2)
        ELSE 0
    END as "Процент Seq Scan"
FROM pg_stat_user_tables
WHERE schemaname = 'public'
ORDER BY seq_scan DESC
LIMIT 20;

-- ============================================
-- 10. Рекомендации по созданию индексов
-- ============================================
-- Проверка частых запросов без индексов
-- (Этот запрос нужно выполнять вручную на основе результатов предыдущих запросов)

-- Примеры полезных индексов для часто используемых полей:
-- CREATE INDEX IF NOT EXISTS idx_users_email ON "AspNetUsers"(email);
-- CREATE INDEX IF NOT EXISTS idx_users_isactive ON "AspNetUsers"("IsActive");
-- CREATE INDEX IF NOT EXISTS idx_patients_createdat ON "Patients"("CreatedAt");
-- CREATE INDEX IF NOT EXISTS idx_appointments_patientid ON "Appointments"("PatientId");
-- CREATE INDEX IF NOT EXISTS idx_appointments_scheduledat ON "Appointments"("ScheduledAt");

