# Скрипт для анализа медленных запросов в PostgreSQL
# Выполняет EXPLAIN ANALYZE для критических запросов

Write-Host "`n🔍 АНАЛИЗ МЕДЛЕННЫХ ЗАПРОСОВ`n" -ForegroundColor Cyan
Write-Host "═══════════════════════════════════════════════════`n" -ForegroundColor Gray

$containerName = "rehabcenter-postgres"
$dbName = "RehabCenterDb"
$username = "postgres"
$password = "postgres"

Write-Host "📊 Проверка использования индексов...`n" -ForegroundColor Yellow

# Проверка использования индексов
$indexUsageQuery = @"
SELECT 
    schemaname,
    tablename,
    indexname,
    idx_scan AS "Index Scans",
    CASE 
        WHEN idx_scan = 0 THEN 'UNUSED'
        WHEN idx_scan < 10 THEN 'RARELY USED'
        ELSE 'USED'
    END AS "Usage Status"
FROM pg_stat_user_indexes
WHERE schemaname = 'public'
ORDER BY idx_scan DESC
LIMIT 20;
"@

docker exec -i $containerName psql -U $username -d $dbName -c $indexUsageQuery

Write-Host "`n📊 Анализ таблиц с высоким Seq Scan...`n" -ForegroundColor Yellow

# Анализ Seq Scan
$seqScanQuery = @"
SELECT 
    relname AS "Table",
    seq_scan AS "Seq Scans",
    idx_scan AS "Index Scans",
    CASE 
        WHEN seq_scan = 0 THEN 0
        ELSE ROUND(100.0 * seq_scan / (seq_scan + idx_scan), 2)
    END AS "Seq Scan %",
    n_live_tup AS "Live Tuples",
    n_dead_tup AS "Dead Tuples"
FROM pg_stat_user_tables
WHERE schemaname = 'public'
ORDER BY seq_scan DESC
LIMIT 15;
"@

docker exec -i $containerName psql -U $username -d $dbName -c $seqScanQuery

Write-Host "`n📊 EXPLAIN ANALYZE для критических запросов...`n" -ForegroundColor Yellow

# EXPLAIN ANALYZE для запроса Appointments (сегодняшние назначения)
Write-Host "1. Запрос сегодняшних назначений:" -ForegroundColor Cyan
$todayAppointmentsQuery = @"
EXPLAIN (ANALYZE, BUFFERS, VERBOSE) 
SELECT COUNT(*) 
FROM "Appointments"
WHERE "IsDeleted" = false 
  AND "ScheduledDateTime" >= CURRENT_DATE 
  AND "ScheduledDateTime" < CURRENT_DATE + INTERVAL '1 day'
  AND "Status" != 3;
"@

docker exec -i $containerName psql -U $username -d $dbName -c $todayAppointmentsQuery

Write-Host "`n2. Запрос Patients (всего пациентов):" -ForegroundColor Cyan
$patientsQuery = @"
EXPLAIN (ANALYZE, BUFFERS, VERBOSE) 
SELECT COUNT(*) 
FROM "Patients"
WHERE "IsDeleted" = false;
"@

docker exec -i $containerName psql -U $username -d $dbName -c $patientsQuery

Write-Host "`n3. Dashboard запрос с проекцией (сегодняшние назначения с деталями):" -ForegroundColor Cyan
$dashboardQuery = @"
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
"@

docker exec -i $containerName psql -U $username -d $dbName -c $dashboardQuery

Write-Host "`n4. Проверка активных запросов:" -ForegroundColor Cyan
$activeQueriesQuery = @"
SELECT 
    pid,
    now() - pg_stat_activity.query_start AS "Duration",
    state,
    wait_event_type,
    wait_event,
    LEFT(query, 100) AS "Query Preview"
FROM pg_stat_activity
WHERE state != 'idle'
  AND query NOT LIKE '%pg_stat_activity%'
ORDER BY query_start
LIMIT 10;
"@

docker exec -i $containerName psql -U $username -d $dbName -c $activeQueriesQuery

Write-Host "`n✅ Анализ завершен`n" -ForegroundColor Green
Write-Host "═══════════════════════════════════════════════════`n" -ForegroundColor Gray

