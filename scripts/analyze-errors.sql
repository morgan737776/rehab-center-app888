-- scripts/analyze-errors.sql
-- Найти паттерны ошибок и медленных запросов

-- ВАЖНО: Требуется расширение pg_stat_statements
-- Выполнить: CREATE EXTENSION IF NOT EXISTS pg_stat_statements;

-- 1. Найти паттерны ошибок в медленных запросах
SELECT 
    SUBSTRING(query, 1, 100) as query_pattern,
    COUNT(*) as error_count,
    ROUND(AVG(mean_exec_time), 2) as avg_time_ms,
    ROUND(MAX(max_exec_time), 2) as max_time_ms,
    SUM(calls) as total_calls
FROM pg_stat_statements
WHERE calls > 0 
  AND mean_exec_time > 10000 -- Запросы с средним временем > 10 секунд
GROUP BY SUBSTRING(query, 1, 100)
ORDER BY error_count DESC, avg_time_ms DESC
LIMIT 20;

-- 2. Топ медленных запросов
SELECT 
    query,
    calls,
    ROUND(mean_exec_time, 2) as avg_time_ms,
    ROUND(max_exec_time, 2) as max_time_ms,
    ROUND(total_exec_time, 2) as total_time_ms,
    ROUND(100.0 * shared_blks_hit / NULLIF(shared_blks_hit + shared_blks_read, 0), 2) as cache_hit_percent
FROM pg_stat_statements
WHERE calls > 0
ORDER BY mean_exec_time DESC
LIMIT 15;

-- 3. Запросы с низким cache hit rate
SELECT 
    SUBSTRING(query, 1, 100) as query_pattern,
    calls,
    ROUND(mean_exec_time, 2) as avg_time_ms,
    ROUND(100.0 * shared_blks_hit / NULLIF(shared_blks_hit + shared_blks_read, 0), 2) as cache_hit_percent,
    shared_blks_read as disk_reads,
    shared_blks_hit as cache_hits
FROM pg_stat_statements
WHERE calls > 10
  AND shared_blks_read > 0
  AND 100.0 * shared_blks_hit / NULLIF(shared_blks_hit + shared_blks_read, 0) < 80
ORDER BY cache_hit_percent ASC, avg_time_ms DESC
LIMIT 15;

-- 4. Запросы с большим количеством вызовов и медленные
SELECT 
    SUBSTRING(query, 1, 100) as query_pattern,
    calls,
    ROUND(mean_exec_time, 2) as avg_time_ms,
    ROUND(total_exec_time, 2) as total_time_ms,
    ROUND(100.0 * total_exec_time / (SELECT SUM(total_exec_time) FROM pg_stat_statements), 2) as percent_of_total_time
FROM pg_stat_statements
WHERE calls > 100
  AND mean_exec_time > 1000
ORDER BY total_exec_time DESC
LIMIT 15;

-- 5. Статистика по таблицам (высокий Seq Scan)
SELECT 
    schemaname,
    relname AS "Table",
    seq_scan AS "Seq Scans",
    seq_tup_read AS "Sequential Tuples Read",
    idx_scan AS "Index Scans",
    idx_tup_fetch AS "Index Tuples Fetched",
    CASE 
        WHEN seq_scan + idx_scan = 0 THEN 0
        ELSE ROUND(100.0 * seq_scan / (seq_scan + idx_scan), 2)
    END AS "Seq Scan %",
    n_live_tup AS "Live Tuples",
    n_dead_tup AS "Dead Tuples",
    CASE 
        WHEN n_live_tup + n_dead_tup = 0 THEN 0
        ELSE ROUND(100.0 * n_dead_tup / (n_live_tup + n_dead_tup), 2)
    END AS "Dead Tuple %"
FROM pg_stat_user_tables
WHERE schemaname = 'public'
ORDER BY seq_scan DESC
LIMIT 20;

