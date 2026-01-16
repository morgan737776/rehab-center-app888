# Скрипт для проверки производительности БД
# Проверяет время выполнения запросов, использование индексов

Write-Host "=== Проверка производительности БД ===" -ForegroundColor Cyan

$performanceQueries = @(
    @{
        Name = "Получение пациентов с пагинацией"
        Query = 'EXPLAIN ANALYZE SELECT * FROM "Patients" WHERE NOT "IsDeleted" ORDER BY "CreatedAt" DESC LIMIT 20 OFFSET 0;'
    },
    @{
        Name = "Поиск пациента по ФИО"
        Query = 'EXPLAIN ANALYZE SELECT * FROM "Patients" WHERE "LastName" ILIKE ''%Иванов%'' AND NOT "IsDeleted" LIMIT 10;'
    },
    @{
        Name = "Получение записей звонков с оператором"
        Query = 'EXPLAIN ANALYZE SELECT cr.*, s."FirstName", s."LastName" FROM "CallRecords" cr LEFT JOIN "Staff" s ON cr."OperatorId" = s."Id" WHERE NOT cr."IsDeleted" ORDER BY cr."CallDateTime" DESC LIMIT 20;'
    },
    @{
        Name = "Получение расписания комиссий"
        Query = 'EXPLAIN ANALYZE SELECT ca.*, cr."CallNumber", cr."LastName", cr."FirstName" FROM "CommitteeAppointments" ca LEFT JOIN "CallRecords" cr ON ca."CallRecordId" = cr."Id" WHERE ca."ScheduledDateTime" >= NOW() AND NOT ca."IsDeleted" ORDER BY ca."ScheduledDateTime";'
    },
    @{
        Name = "Статистика по записям звонков"
        Query = 'EXPLAIN ANALYZE SELECT "Status", COUNT(*) as count FROM "CallRecords" WHERE NOT "IsDeleted" GROUP BY "Status";'
    },
    @{
        Name = "Получение доступных кроватей"
        Query = 'EXPLAIN ANALYZE SELECT * FROM "Beds" WHERE "IsAvailable" = true AND NOT "IsDeleted" ORDER BY "RoomNumber", "BedNumber";'
    }
)

$results = @()

foreach ($queryInfo in $performanceQueries) {
    Write-Host "`n--- $($queryInfo.Name) ---" -ForegroundColor Yellow
    
    try {
        $output = docker-compose exec -T db psql -U postgres -d rehabcenter -c $queryInfo.Query 2>&1
        
        # Извлекаем время выполнения из EXPLAIN ANALYZE
        $executionTime = [regex]::Match($output, 'Execution Time: ([\d.]+) ms')
        $planningTime = [regex]::Match($output, 'Planning Time: ([\d.]+) ms')
        
        $result = @{
            Query = $queryInfo.Name
            Status = "OK"
            ExecutionTime = if ($executionTime.Success) { [double]$executionTime.Groups[1].Value } else { $null }
            PlanningTime = if ($planningTime.Success) { [double]$planningTime.Groups[1].Value } else { $null }
            FullOutput = $output
        }
        
        if ($result.ExecutionTime) {
            $statusColor = if ($result.ExecutionTime -lt 100) { "Green" } elseif ($result.ExecutionTime -lt 500) { "Yellow" } else { "Red" }
            Write-Host "  Время выполнения: $($result.ExecutionTime)ms" -ForegroundColor $statusColor
            if ($result.PlanningTime) {
                Write-Host "  Время планирования: $($result.PlanningTime)ms" -ForegroundColor Gray
            }
        } else {
            Write-Host "  Не удалось извлечь время выполнения" -ForegroundColor Yellow
        }
        
        $results += $result
    } catch {
        $results += @{
            Query = $queryInfo.Name
            Status = "ERROR"
            Error = $_.Exception.Message
        }
        Write-Host "  Ошибка: $($_.Exception.Message)" -ForegroundColor Red
    }
}

# Статистика по индексам
Write-Host "`n--- Статистика использования индексов ---" -ForegroundColor Yellow
$indexStatsQuery = @"
SELECT 
    schemaname,
    tablename,
    indexname,
    idx_scan as index_scans,
    idx_tup_read as tuples_read,
    idx_tup_fetch as tuples_fetched
FROM pg_stat_user_indexes
WHERE schemaname = 'public'
    AND tablename NOT LIKE 'AspNet%'
ORDER BY idx_scan DESC;
"@

try {
    $indexStats = docker-compose exec -T db psql -U postgres -d rehabcenter -c $indexStatsQuery 2>&1
    Write-Host $indexStats -ForegroundColor White
} catch {
    Write-Host "Ошибка получения статистики индексов: $($_.Exception.Message)" -ForegroundColor Red
}

# Размеры таблиц
Write-Host "`n--- Размеры таблиц ---" -ForegroundColor Yellow
$tableSizesQuery = @"
SELECT 
    schemaname,
    tablename,
    pg_size_pretty(pg_total_relation_size(schemaname||'.'||tablename)) AS size,
    pg_total_relation_size(schemaname||'.'||tablename) AS size_bytes
FROM pg_tables
WHERE schemaname = 'public'
    AND tablename NOT LIKE 'AspNet%'
ORDER BY pg_total_relation_size(schemaname||'.'||tablename) DESC;
"@

try {
    $tableSizes = docker-compose exec -T db psql -U postgres -d rehabcenter -c $tableSizesQuery 2>&1
    Write-Host $tableSizes -ForegroundColor White
} catch {
    Write-Host "Ошибка получения размеров таблиц: $($_.Exception.Message)" -ForegroundColor Red
}

# Сохранение результатов
$results | ConvertTo-Json -Depth 5 | Out-File "db_performance_results.json" -Encoding UTF8
Write-Host "`nРезультаты сохранены в db_performance_results.json" -ForegroundColor Green

# Сводка по производительности
$avgExecutionTime = ($results | Where-Object { $_.ExecutionTime } | Measure-Object -Property ExecutionTime -Average).Average
Write-Host "`nСредняя скорость выполнения запросов: $([math]::Round($avgExecutionTime, 2))ms" -ForegroundColor Cyan





