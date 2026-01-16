# ============================================
# Скрипт для автоматического применения всех изменений рефакторинга
# ============================================

$ErrorActionPreference = "Stop"
Write-Host "============================================" -ForegroundColor Cyan
Write-Host "Применение изменений рефакторинга" -ForegroundColor Cyan
Write-Host "============================================" -ForegroundColor Cyan
Write-Host ""

# Получаем параметры подключения к БД
$dbHost = $env:DB_HOST ?? "localhost"
$dbPort = $env:DB_PORT ?? "5432"
$dbName = $env:DB_NAME ?? "rehabcenter_db"
$dbUser = $env:DB_USER ?? "postgres"
$dbPassword = $env:DB_PASSWORD ?? ""

if ([string]::IsNullOrEmpty($dbPassword)) {
    Write-Host "ОШИБКА: Переменная окружения DB_PASSWORD не установлена" -ForegroundColor Red
    Write-Host "Установите переменную: `$env:DB_PASSWORD = 'your_password'" -ForegroundColor Yellow
    exit 1
}

# Путь к SQL скрипту
$sqlScriptPath = "backend\backend\src\RehabCenter.Infrastructure\Migrations\Scripts\ApplyMaterializedViews.sql"

if (-not (Test-Path $sqlScriptPath)) {
    Write-Host "ОШИБКА: SQL скрипт не найден: $sqlScriptPath" -ForegroundColor Red
    exit 1
}

Write-Host "1. Применение Materialized Views в БД..." -ForegroundColor White

# Проверяем наличие psql
$psqlPath = Get-Command psql -ErrorAction SilentlyContinue
if (-not $psqlPath) {
    Write-Host "   ⚠ psql не найден в PATH" -ForegroundColor Yellow
    Write-Host "   Установите PostgreSQL или используйте Docker:" -ForegroundColor Yellow
    Write-Host "   docker exec -i rehabcenter_postgres psql -U $dbUser -d $dbName < $sqlScriptPath" -ForegroundColor Gray
    Write-Host ""
    Write-Host "   Или выполните SQL скрипт вручную через pgAdmin или другой клиент" -ForegroundColor Yellow
} else {
    try {
        $env:PGPASSWORD = $dbPassword
        $sqlContent = Get-Content $sqlScriptPath -Raw -Encoding UTF8
        
        # Выполняем SQL через psql
        $result = $sqlContent | & psql -h $dbHost -p $dbPort -U $dbUser -d $dbName -f - 2>&1
        
        if ($LASTEXITCODE -eq 0) {
            Write-Host "   ✓ Materialized Views успешно созданы" -ForegroundColor Green
        } else {
            Write-Host "   ⚠ Ошибка при выполнении SQL скрипта:" -ForegroundColor Yellow
            Write-Host $result -ForegroundColor Gray
        }
    } catch {
        Write-Host "   ⚠ Ошибка: $_" -ForegroundColor Yellow
    } finally {
        Remove-Item Env:\PGPASSWORD -ErrorAction SilentlyContinue
    }
}

Write-Host ""
Write-Host "2. Проверка регистрации сервисов..." -ForegroundColor White

# Проверяем наличие ключевых регистраций в Program.cs
$programCsPath = "backend\backend\src\RehabCenter.API\Program.cs"
if (Test-Path $programCsPath) {
    $programContent = Get-Content $programCsPath -Raw
    
    $checks = @{
        "MaterializedViewRefreshService" = "Materialized Views Refresh Service зарегистрирован"
        "AuditLogBackgroundService" = "AuditLog Background Service зарегистрирован"
        "IAuditRepository" = "IAuditRepository зарегистрирован"
        "AsyncOperationsController" = "AsyncOperationsController создан"
    }
    
    foreach ($check in $checks.GetEnumerator()) {
        if ($programContent -match $check.Key) {
            Write-Host "   ✓ $($check.Value)" -ForegroundColor Green
        } else {
            Write-Host "   ✗ $($check.Value) - НЕ НАЙДЕНО" -ForegroundColor Red
        }
    }
} else {
    Write-Host "   ⚠ Program.cs не найден" -ForegroundColor Yellow
}

Write-Host ""
Write-Host "3. Проверка созданных файлов..." -ForegroundColor White

$requiredFiles = @(
    "backend\backend\src\RehabCenter.Application\Services\Interfaces\IAuditRepository.cs",
    "backend\backend\src\RehabCenter.Infrastructure\Data\AuditRepository.cs",
    "backend\backend\src\RehabCenter.API\Services\AuditLogBackgroundService.cs",
    "backend\backend\src\RehabCenter.API\Services\MaterializedViewRefreshService.cs",
    "backend\backend\src\RehabCenter.API\Controllers\AsyncOperationsController.cs",
    "backend\backend\src\RehabCenter.API\Services\EMKSyncJob.cs",
    "backend\backend\src\RehabCenter.Application\DTOs\Dashboard\DashboardStatsDto.cs",
    "backend\backend\src\RehabCenter.Application\DTOs\Schedule\ScheduleAppointmentViewDto.cs"
)

$allFilesExist = $true
foreach ($file in $requiredFiles) {
    if (Test-Path $file) {
        Write-Host "   ✓ $file" -ForegroundColor Green
    } else {
        Write-Host "   ✗ $file - НЕ НАЙДЕН" -ForegroundColor Red
        $allFilesExist = $false
    }
}

Write-Host ""
Write-Host "4. Проверка SQL скриптов..." -ForegroundColor White

$sqlFiles = @(
    "backend\backend\src\RehabCenter.Infrastructure\Migrations\Scripts\ApplyMaterializedViews.sql"
)

foreach ($file in $sqlFiles) {
    if (Test-Path $file) {
        Write-Host "   ✓ $file" -ForegroundColor Green
    } else {
        Write-Host "   ✗ $file - НЕ НАЙДЕН" -ForegroundColor Red
        $allFilesExist = $false
    }
}

Write-Host ""
Write-Host "============================================" -ForegroundColor Cyan
Write-Host "Итоги:" -ForegroundColor Cyan

if ($allFilesExist) {
    Write-Host "  ✓ Все файлы на месте" -ForegroundColor Green
} else {
    Write-Host "  ✗ Некоторые файлы отсутствуют" -ForegroundColor Red
}

Write-Host ""
Write-Host "Следующие шаги:" -ForegroundColor Yellow
Write-Host "  1. Убедитесь, что Materialized Views применены в БД" -ForegroundColor Yellow
Write-Host "  2. Перезапустите приложение для активации новых сервисов" -ForegroundColor Yellow
Write-Host "  3. Проверьте логи на наличие ошибок" -ForegroundColor Yellow
Write-Host "  4. Протестируйте оптимизации" -ForegroundColor Yellow
Write-Host ""
Write-Host "Документация:" -ForegroundColor Cyan
Write-Host "  - DEPLOYMENT_GUIDE.md" -ForegroundColor Gray
Write-Host "  - ARCHITECTURE.md" -ForegroundColor Gray
Write-Host "  - REFACTORING_FINAL.md" -ForegroundColor Gray
Write-Host ""

