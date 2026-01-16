# Скрипт для тестирования seeder и проверки партиций
# Использование: .\test-seeder-and-partitions.ps1

param(
    [string]$ConnectionString = "Host=localhost;Port=5432;Database=rehabcenter;Username=postgres;Password=postgres"
)

Write-Host "=== Тестирование Seeder и проверка партиций ===" -ForegroundColor Cyan
Write-Host ""

# Парсинг connection string
$host = if ($ConnectionString -match "Host=([^;]+)") { $matches[1] } else { "localhost" }
$port = if ($ConnectionString -match "Port=([^;]+)") { $matches[1] } else { "5432" }
$database = if ($ConnectionString -match "Database=([^;]+)") { $matches[1] } else { "rehabcenter" }
$username = if ($ConnectionString -match "Username=([^;]+)") { $matches[1] } else { "postgres" }
$password = if ($ConnectionString -match "Password=([^;]+)") { $matches[1] } else { "postgres" }

$env:PGPASSWORD = $password
$env:PGCLIENTENCODING = "UTF8"

Write-Host "📊 Проверка существующих партиций..." -ForegroundColor Yellow
try {
    $partitionsQuery = @"
SELECT 
    schemaname,
    tablename,
    pg_size_pretty(pg_total_relation_size(schemaname||'.'||tablename)) AS size
FROM pg_tables 
WHERE schemaname = 'public' 
AND tablename LIKE 'audit_logs_y%m%'
ORDER BY tablename;
"@
    
    $partitions = & psql -h $host -p $port -U $username -d $database -t -A -F "|" -c $partitionsQuery 2>&1
    
    if ($partitions -and $partitions.Count -gt 0) {
        Write-Host "✅ Найдено партиций:" -ForegroundColor Green
        $partitions | ForEach-Object {
            if ($_ -match '^(.+)\|(.+)\|(.+)$') {
                Write-Host "   - $($matches[2]) (размер: $($matches[3]))" -ForegroundColor White
            }
        }
    } else {
        Write-Host "⚠️ Партиции не найдены. Убедитесь, что миграция применена." -ForegroundColor Yellow
    }
} catch {
    Write-Host "❌ Ошибка при проверке партиций: $_" -ForegroundColor Red
}

Write-Host ""
Write-Host "📊 Проверка тестовых данных аудита..." -ForegroundColor Yellow
try {
    $testDataQuery = @"
SELECT 
    COUNT(*) as total_count,
    COUNT(*) FILTER (WHERE "Action" = 'Test.SeedData') as test_seed_count,
    MIN("Timestamp") as oldest_record,
    MAX("Timestamp") as newest_record,
    COUNT(*) FILTER (WHERE "Timestamp" >= NOW() - INTERVAL '1 year') as last_year_count,
    COUNT(*) FILTER (WHERE "Timestamp" < NOW() - INTERVAL '1 year' AND "Timestamp" >= NOW() - INTERVAL '5 years') as archive_candidate_count
FROM "AuditLogs"
WHERE "Action" LIKE 'Test.%' OR "Action" LIKE '%.%';
"@
    
    $stats = & psql -h $host -p $port -U $username -d $database -t -A -F "|" -c $testDataQuery 2>&1
    
    if ($stats) {
        $fields = $stats -split '\|'
        if ($fields.Count -ge 6) {
            Write-Host "✅ Статистика тестовых данных:" -ForegroundColor Green
            Write-Host "   Всего записей: $($fields[0])" -ForegroundColor White
            Write-Host "   Тестовых записей (Test.SeedData): $($fields[1])" -ForegroundColor White
            Write-Host "   Самая старая запись: $($fields[2])" -ForegroundColor White
            Write-Host "   Самая новая запись: $($fields[3])" -ForegroundColor White
            Write-Host "   За последний год: $($fields[4])" -ForegroundColor White
            Write-Host "   Кандидаты на архивацию (1-5 лет): $($fields[5])" -ForegroundColor White
        }
    }
} catch {
    Write-Host "⚠️ Не удалось получить статистику: $_" -ForegroundColor Yellow
}

Write-Host ""
Write-Host "📊 Проверка распределения по партициям..." -ForegroundColor Yellow
try {
    $distributionQuery = @"
SELECT 
    'audit_logs_y' || TO_CHAR(DATE_TRUNC('month', "Timestamp"), 'YYYY') || 'm' || TO_CHAR(DATE_TRUNC('month', "Timestamp"), 'MM') as partition_name,
    COUNT(*) as record_count
FROM "AuditLogs"
WHERE "Timestamp" >= NOW() - INTERVAL '3 years'
GROUP BY DATE_TRUNC('month', "Timestamp")
ORDER BY DATE_TRUNC('month', "Timestamp") DESC
LIMIT 12;
"@
    
    $distribution = & psql -h $host -p $port -U $username -d $database -t -A -F "|" -c $distributionQuery 2>&1
    
    if ($distribution -and $distribution.Count -gt 0) {
        Write-Host "✅ Распределение записей по месяцам (последние 12 месяцев):" -ForegroundColor Green
        $distribution | ForEach-Object {
            if ($_ -match '^(.+)\|(.+)$') {
                Write-Host "   $($matches[1]): $($matches[2]) записей" -ForegroundColor White
            }
        }
    }
} catch {
    Write-Host "⚠️ Не удалось получить распределение: $_" -ForegroundColor Yellow
}

Remove-Item Env:\PGPASSWORD -ErrorAction SilentlyContinue
Remove-Item Env:\PGCLIENTENCODING -ErrorAction SilentlyContinue

Write-Host ""
Write-Host "=== Завершено ===" -ForegroundColor Green


