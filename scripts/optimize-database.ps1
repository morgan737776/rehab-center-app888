# optimize-database.ps1
# Скрипт для анализа и оптимизации базы данных

param(
    [string]$DbHost = "localhost",
    [int]$DbPort = 5432,
    [string]$DbName = "rehabcenter",
    [string]$DbUser = "postgres",
    [string]$DbPassword = "postgres"
)

Write-Host "`n🔍 Анализ производительности базы данных`n" -ForegroundColor Cyan

# Установка переменной окружения для пароля
$env:PGPASSWORD = $DbPassword

# Проверка подключения к базе данных
Write-Host "1. Проверка подключения к базе данных..." -ForegroundColor Yellow
try {
    $testQuery = 'SELECT version();' | psql -h $DbHost -p $DbPort -U $DbUser -d $DbName -t -A 2>&1
    if ($LASTEXITCODE -ne 0) {
        throw "Ошибка подключения к базе данных"
    }
    Write-Host "   ✓ Подключение успешно" -ForegroundColor Green
} catch {
    Write-Host "   ✗ Ошибка подключения: $_" -ForegroundColor Red
    Write-Host "   Убедитесь, что PostgreSQL запущен и доступен" -ForegroundColor Yellow
    exit 1
}

# Создание директории для отчетов
$reportDir = "load-test-results/db-analysis"
if (-not (Test-Path $reportDir)) {
    New-Item -ItemType Directory -Path $reportDir -Force | Out-Null
}

$timestamp = Get-Date -Format "yyyy-MM-dd_HH-mm-ss"

# Шаг 2: Анализ медленных запросов
Write-Host "`n2. Анализ медленных запросов..." -ForegroundColor Yellow
$slowQueriesFile = "$reportDir/slow-queries-$timestamp.txt"
Get-Content "scripts/analyze-slow-queries.sql" | psql -h $DbHost -p $DbPort -U $DbUser -d $DbName > $slowQueriesFile 2>&1
if ($LASTEXITCODE -eq 0) {
    Write-Host "   ✓ Отчет сохранен: $slowQueriesFile" -ForegroundColor Green
} else {
    Write-Host "   ⚠ Возможны ошибки при выполнении запросов" -ForegroundColor Yellow
}

# Шаг 3: Проверка индексов
Write-Host "`n3. Проверка индексов..." -ForegroundColor Yellow
$indexesFile = "$reportDir/indexes-analysis-$timestamp.txt"

$indexQuery = @"
-- Неиспользуемые индексы
SELECT 
    'Неиспользуемые индексы:' as "Тип анализа",
    schemaname,
    tablename,
    indexname,
    idx_scan as "Использований"
FROM pg_stat_user_indexes
WHERE idx_scan = 0
  AND schemaname = 'public'
ORDER BY pg_relation_size(indexrelid) DESC
LIMIT 20;
"@

$indexQuery | psql -h $DbHost -p $DbPort -U $DbUser -d $DbName > $indexesFile 2>&1
Write-Host "   ✓ Отчет сохранен: $indexesFile" -ForegroundColor Green

# Шаг 4: Проверка размера таблиц
Write-Host "`n4. Анализ размера таблиц..." -ForegroundColor Yellow
$tableSizesFile = "$reportDir/table-sizes-$timestamp.txt"

$sizeQuery = @"
SELECT 
    schemaname,
    tablename,
    pg_size_pretty(pg_total_relation_size(schemaname||'.'||tablename)) as "Полный размер",
    pg_size_pretty(pg_relation_size(schemaname||'.'||tablename)) as "Размер таблицы"
FROM pg_tables
WHERE schemaname = 'public'
ORDER BY pg_total_relation_size(schemaname||'.'||tablename) DESC
LIMIT 20;
"@

$sizeQuery | psql -h $DbHost -p $DbPort -U $DbUser -d $DbName > $tableSizesFile 2>&1
Write-Host "   ✓ Отчет сохранен: $tableSizesFile" -ForegroundColor Green

# Шаг 5: Рекомендации по оптимизации
Write-Host "`n5. Генерация рекомендаций..." -ForegroundColor Yellow
$recommendationsFile = "$reportDir/recommendations-$timestamp.txt"

$recommendations = @"
═══════════════════════════════════════════════════
РЕКОМЕНДАЦИИ ПО ОПТИМИЗАЦИИ БАЗЫ ДАННЫХ
═══════════════════════════════════════════════════

1. ПРОСМОТРЕТЬ МЕДЛЕННЫЕ ЗАПРОСЫ
   - Откройте файл: $slowQueriesFile
   - Найдите запросы со средним временем > 100ms
   - Добавьте индексы для часто используемых полей

2. ПРОВЕРИТЬ НЕИСПОЛЬЗУЕМЫЕ ИНДЕКСЫ
   - Откройте файл: $indexesFile
   - Рассмотрите возможность удаления неиспользуемых индексов
   - Это может ускорить операции INSERT/UPDATE

3. ОПТИМИЗИРОВАТЬ БОЛЬШИЕ ТАБЛИЦЫ
   - Откройте файл: $tableSizesFile
   - Для больших таблиц рассмотрите партиционирование
   - Добавьте индексы для часто запрашиваемых полей

4. РЕКОМЕНДУЕМЫЕ ИНДЕКСЫ:
   -- Для таблицы Users
   CREATE INDEX IF NOT EXISTS idx_users_email ON "AspNetUsers"(email);
   CREATE INDEX IF NOT EXISTS idx_users_isactive ON "AspNetUsers"("IsActive");
   
   -- Для таблицы Patients
   CREATE INDEX IF NOT EXISTS idx_patients_createdat ON "Patients"("CreatedAt");
   CREATE INDEX IF NOT EXISTS idx_patients_status ON "Patients"("Status");
   
   -- Для таблицы Appointments
   CREATE INDEX IF NOT EXISTS idx_appointments_patientid ON "Appointments"("PatientId");
   CREATE INDEX IF NOT EXISTS idx_appointments_scheduledat ON "Appointments"("ScheduledAt");
   CREATE INDEX IF NOT EXISTS idx_appointments_status ON "Appointments"("Status");
   
   -- Для таблицы Staff
   CREATE INDEX IF NOT EXISTS idx_staff_userid ON "Staff"("UserId");
   CREATE INDEX IF NOT EXISTS idx_staff_isactive ON "Staff"("IsActive");

5. РЕГУЛЯРНОЕ ОБСЛУЖИВАНИЕ:
   - Выполняйте VACUUM ANALYZE регулярно
   - Мониторьте размер базы данных
   - Проверяйте логи медленных запросов

═══════════════════════════════════════════════════
"@

$recommendations | Out-File -FilePath $recommendationsFile -Encoding UTF8
Write-Host "   ✓ Рекомендации сохранены: $recommendationsFile" -ForegroundColor Green

# Итоговый отчет
Write-Host "`n═══════════════════════════════════════════════════" -ForegroundColor Gray
Write-Host "✅ АНАЛИЗ ЗАВЕРШЕН" -ForegroundColor Green
Write-Host "`n📁 Созданные отчеты:" -ForegroundColor Cyan
Write-Host "   • Медленные запросы: $slowQueriesFile" -ForegroundColor White
Write-Host "   • Анализ индексов: $indexesFile" -ForegroundColor White
Write-Host "   • Размеры таблиц: $tableSizesFile" -ForegroundColor White
Write-Host "   • Рекомендации: $recommendationsFile" -ForegroundColor White
Write-Host "`n💡 Следующие шаги:" -ForegroundColor Yellow
Write-Host "   1. Просмотрите отчеты в директории $reportDir" -ForegroundColor White
Write-Host "   2. Примените рекомендуемые индексы" -ForegroundColor White
Write-Host "   3. Оптимизируйте медленные запросы" -ForegroundColor White
Write-Host "═══════════════════════════════════════════════════`n" -ForegroundColor Gray

