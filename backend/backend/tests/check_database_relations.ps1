# Скрипт для проверки связей в базе данных
# Проверяет Foreign Keys, индексы, целостность данных

Write-Host "=== Проверка связей в базе данных ===" -ForegroundColor Cyan

$dbQueries = @(
    @{
        Name = "Проверка Foreign Keys"
        Query = @"
SELECT 
    tc.table_name, 
    kcu.column_name, 
    ccu.table_name AS foreign_table_name,
    ccu.column_name AS foreign_column_name,
    tc.constraint_name
FROM information_schema.table_constraints AS tc 
JOIN information_schema.key_column_usage AS kcu
  ON tc.constraint_name = kcu.constraint_name
JOIN information_schema.constraint_column_usage AS ccu
  ON ccu.constraint_name = tc.constraint_name
WHERE tc.constraint_type = 'FOREIGN KEY'
ORDER BY tc.table_name, kcu.column_name;
"@
    },
    @{
        Name = "Проверка отсутствующих Foreign Keys"
        Query = @"
SELECT 
    t1.table_name,
    t1.column_name,
    'Missing FK' as issue
FROM information_schema.columns t1
LEFT JOIN information_schema.key_column_usage t2 
    ON t1.table_name = t2.table_name 
    AND t1.column_name = t2.column_name
    AND t2.constraint_name IN (
        SELECT constraint_name 
        FROM information_schema.table_constraints 
        WHERE constraint_type = 'FOREIGN KEY'
    )
WHERE t1.column_name LIKE '%Id' 
    AND t1.table_schema = 'public'
    AND t1.table_name NOT LIKE 'AspNet%'
    AND t2.constraint_name IS NULL
    AND t1.column_name NOT IN ('Id', 'CreatedById', 'UpdatedById', 'DeletedById')
ORDER BY t1.table_name, t1.column_name;
"@
    },
    @{
        Name = "Проверка индексов"
        Query = @"
SELECT 
    tablename,
    indexname,
    indexdef
FROM pg_indexes
WHERE schemaname = 'public'
    AND tablename NOT LIKE 'AspNet%'
ORDER BY tablename, indexname;
"@
    },
    @{
        Name = "Проверка нарушений Foreign Key"
        Query = @"
-- Проверка CallRecords без оператора
SELECT 'CallRecords без оператора' as issue, COUNT(*) as count
FROM "CallRecords" cr
LEFT JOIN "Staff" s ON cr."OperatorId" = s."Id"
WHERE s."Id" IS NULL AND NOT cr."IsDeleted";

-- Проверка CommitteeAppointments без CallRecord
SELECT 'CommitteeAppointments без CallRecord' as issue, COUNT(*) as count
FROM "CommitteeAppointments" ca
LEFT JOIN "CallRecords" cr ON ca."CallRecordId" = cr."Id"
WHERE cr."Id" IS NULL AND NOT ca."IsDeleted";

-- Проверка WaitingListEntries без CallRecord или Patient
SELECT 'WaitingListEntries без CallRecord/Patient' as issue, COUNT(*) as count
FROM "WaitingListEntries" wle
LEFT JOIN "CallRecords" cr ON wle."CallRecordId" = cr."Id"
LEFT JOIN "Patients" p ON wle."PatientId" = p."Id"
WHERE (cr."Id" IS NULL AND p."Id" IS NULL) AND wle."IsActive" = true;

-- Проверка Documents без связи
SELECT 'Documents без связи' as issue, COUNT(*) as count
FROM "Documents" d
WHERE d."PatientId" IS NULL 
    AND d."StaffId" IS NULL 
    AND d."CommitteeAppointmentId" IS NULL
    AND NOT d."IsDeleted";
"@
    },
    @{
        Name = "Статистика по таблицам"
        Query = @"
SELECT 
    'Patients' as table_name, COUNT(*) as total_count, 
    COUNT(*) FILTER (WHERE NOT "IsDeleted") as active_count,
    COUNT(*) FILTER (WHERE "IsDeleted") as deleted_count
FROM "Patients"
UNION ALL
SELECT 'Staff', COUNT(*), COUNT(*) FILTER (WHERE NOT "IsDeleted"), COUNT(*) FILTER (WHERE "IsDeleted")
FROM "Staff"
UNION ALL
SELECT 'CallRecords', COUNT(*), COUNT(*) FILTER (WHERE NOT "IsDeleted"), COUNT(*) FILTER (WHERE "IsDeleted")
FROM "CallRecords"
UNION ALL
SELECT 'CommitteeAppointments', COUNT(*), COUNT(*) FILTER (WHERE NOT "IsDeleted"), COUNT(*) FILTER (WHERE "IsDeleted")
FROM "CommitteeAppointments"
UNION ALL
SELECT 'WaitingListEntries', COUNT(*), COUNT(*) FILTER (WHERE "IsActive"), COUNT(*) FILTER (WHERE NOT "IsActive")
FROM "WaitingListEntries"
UNION ALL
SELECT 'Blacklists', COUNT(*), COUNT(*) FILTER (WHERE "IsActive"), COUNT(*) FILTER (WHERE NOT "IsActive")
FROM "Blacklists"
ORDER BY table_name;
"@
    }
)

$results = @()

foreach ($queryInfo in $dbQueries) {
    Write-Host "`n--- $($queryInfo.Name) ---" -ForegroundColor Yellow
    try {
        $output = docker-compose exec -T db psql -U postgres -d rehabcenter -c $queryInfo.Query 2>&1
        $results += @{
            Name = $queryInfo.Name
            Status = "OK"
            Output = $output
        }
        Write-Host $output -ForegroundColor White
    } catch {
        $results += @{
            Name = $queryInfo.Name
            Status = "ERROR"
            Error = $_.Exception.Message
        }
        Write-Host "Ошибка: $($_.Exception.Message)" -ForegroundColor Red
    }
}

# Сохранение результатов
$results | ConvertTo-Json -Depth 5 | Out-File "database_check_results.json" -Encoding UTF8
Write-Host "`nРезультаты сохранены в database_check_results.json" -ForegroundColor Green





