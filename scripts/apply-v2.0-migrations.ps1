# Скрипт для применения миграций v2.0 и пересборки системы
# Дата: 2025-01-27

param(
    [switch]$SkipBackup,
    [switch]$SkipBuild,
    [switch]$SkipRestart
)

$ErrorActionPreference = "Stop"

Write-Host "========================================" -ForegroundColor Cyan
Write-Host "ПРИМЕНЕНИЕ ИЗМЕНЕНИЙ v2.0" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host ""

# Цвета для вывода
function Write-Step {
    param([string]$Message)
    Write-Host "▶ $Message" -ForegroundColor Green
}

function Write-Error-Step {
    param([string]$Message)
    Write-Host "✗ $Message" -ForegroundColor Red
}

function Write-Info {
    param([string]$Message)
    Write-Host "  $Message" -ForegroundColor Yellow
}

# Проверка наличия Docker
Write-Step "Проверка окружения..."
if (-not (Get-Command docker -ErrorAction SilentlyContinue)) {
    Write-Error-Step "Docker не найден. Установите Docker Desktop."
    exit 1
}

if (-not (Get-Command docker-compose -ErrorAction SilentlyContinue)) {
    Write-Error-Step "Docker Compose не найден."
    exit 1
}

# Проверка, что контейнеры запущены
Write-Step "Проверка запущенных контейнеров..."
$dbContainer = docker ps --filter "name=rehabcenter-db" --format "{{.Names}}"
if (-not $dbContainer) {
    Write-Info "База данных не запущена. Запускаю..."
    docker-compose up -d db
    Start-Sleep -Seconds 10
}

# Получение параметров подключения
$envFile = Join-Path $PSScriptRoot "..\local.env"
if (Test-Path $envFile) {
    $envContent = Get-Content $envFile
    $postgresUser = ($envContent | Where-Object { $_ -match "^POSTGRES_USER=" }) -replace "POSTGRES_USER=", ""
    $postgresPassword = ($envContent | Where-Object { $_ -match "^POSTGRES_PASSWORD=" }) -replace "POSTGRES_PASSWORD=", ""
    $postgresDb = ($envContent | Where-Object { $_ -match "^POSTGRES_DB=" }) -replace "POSTGRES_DB=", ""
} else {
    $postgresUser = "postgres"
    $postgresPassword = "postgres"
    $postgresDb = "rehabcenter"
}

if ([string]::IsNullOrWhiteSpace($postgresUser)) { $postgresUser = "postgres" }
if ([string]::IsNullOrWhiteSpace($postgresPassword)) { $postgresPassword = "postgres" }
if ([string]::IsNullOrWhiteSpace($postgresDb)) { $postgresDb = "rehabcenter" }

Write-Info "Параметры подключения: User=$postgresUser, DB=$postgresDb"

# Шаг 1: Резервное копирование
if (-not $SkipBackup) {
    Write-Step "Создание резервной копии БД..."
    $backupFile = "backup_before_v2.0_$(Get-Date -Format 'yyyyMMdd_HHmmss').sql"
    $backupPath = Join-Path $PSScriptRoot "..\$backupFile"
    
    try {
        docker exec rehabcenter-db pg_dump -U $postgresUser -d $postgresDb > $backupPath
        Write-Info "Резервная копия создана: $backupFile"
    } catch {
        Write-Error-Step "Ошибка при создании резервной копии: $_"
        Write-Info "Продолжаю без резервной копии..."
    }
} else {
    Write-Info "Пропущено создание резервной копии (SkipBackup)"
}

# Шаг 2: Применение миграций
Write-Step "Применение миграций БД..."

$migrationsPath = Join-Path $PSScriptRoot "..\backend\backend\migrations"
$migrations = @(
    "20250127_AddMergeHistoryToPatient.sql",
    "20250127_CreateDataConflictTickets.sql",
    "20250127_CreatePatientConsents.sql",
    "20250127_CreateIntegrationLogs.sql"
)

foreach ($migration in $migrations) {
    $migrationFile = Join-Path $migrationsPath $migration
    if (Test-Path $migrationFile) {
        Write-Info "Применение: $migration"
        try {
            $migrationContent = Get-Content $migrationFile -Raw
            docker exec -i rehabcenter-db psql -U $postgresUser -d $postgresDb -c $migrationContent
            Write-Info "  ✓ Миграция применена"
        } catch {
            Write-Error-Step "  ✗ Ошибка при применении миграции: $_"
            # Продолжаем, так как миграции могут использовать IF NOT EXISTS
        }
    } else {
        Write-Info "  ⚠ Файл миграции не найден: $migration"
    }
}

# Проверка применения миграций
Write-Step "Проверка применения миграций..."
$checkQuery = @"
SELECT 
    CASE WHEN EXISTS (SELECT 1 FROM information_schema.tables WHERE table_name = 'DataConflictTickets') THEN '✓' ELSE '✗' END as DataConflictTickets,
    CASE WHEN EXISTS (SELECT 1 FROM information_schema.tables WHERE table_name = 'PatientConsents') THEN '✓' ELSE '✗' END as PatientConsents,
    CASE WHEN EXISTS (SELECT 1 FROM information_schema.tables WHERE table_name = 'IntegrationLogs') THEN '✓' ELSE '✗' END as IntegrationLogs,
    CASE WHEN EXISTS (SELECT 1 FROM information_schema.columns WHERE table_name = 'Patients' AND column_name = 'MergeHistory') THEN '✓' ELSE '✗' END as MergeHistory
"@

try {
    $result = docker exec rehabcenter-db psql -U $postgresUser -d $postgresDb -t -c $checkQuery
    Write-Info "Результаты проверки:"
    Write-Host $result
} catch {
    Write-Error-Step "Ошибка при проверке миграций: $_"
}

# Шаг 3: Пересборка проекта
if (-not $SkipBuild) {
    Write-Step "Пересборка проекта..."
    
    $backendPath = Join-Path $PSScriptRoot "..\backend\backend"
    if (Test-Path $backendPath) {
        Push-Location $backendPath
        try {
            Write-Info "Очистка проекта..."
            dotnet clean --no-incremental 2>&1 | Out-Null
            
            Write-Info "Восстановление зависимостей..."
            dotnet restore 2>&1 | Out-Null
            
            Write-Info "Сборка проекта..."
            $buildResult = dotnet build --no-incremental 2>&1
            if ($LASTEXITCODE -eq 0) {
                Write-Info "  ✓ Проект успешно собран"
            } else {
                Write-Error-Step "  ✗ Ошибки при сборке проекта:"
                Write-Host $buildResult
                exit 1
            }
        } finally {
            Pop-Location
        }
    } else {
        Write-Info "Путь к backend не найден, пропускаю сборку"
    }
} else {
    Write-Info "Пропущена пересборка проекта (SkipBuild)"
}

# Шаг 4: Перезапуск системы
if (-not $SkipRestart) {
    Write-Step "Перезапуск системы..."
    
    $composePath = Join-Path $PSScriptRoot ".."
    Push-Location $composePath
    try {
        Write-Info "Остановка контейнеров..."
        docker-compose stop api 2>&1 | Out-Null
        
        Write-Info "Пересборка и запуск API..."
        docker-compose build --no-cache api 2>&1 | Out-Null
        docker-compose up -d api 2>&1 | Out-Null
        
        Write-Info "Ожидание запуска API..."
        Start-Sleep -Seconds 15
        
        # Проверка статуса
        $apiStatus = docker ps --filter "name=rehabcenter-api" --format "{{.Status}}"
        if ($apiStatus) {
            Write-Info "  ✓ API запущен: $apiStatus"
        } else {
            Write-Error-Step "  ✗ API не запущен"
        }
    } finally {
        Pop-Location
    }
} else {
    Write-Info "Пропущен перезапуск системы (SkipRestart)"
}

# Шаг 5: Проверка работы модулей
Write-Step "Проверка работы модулей..."

Write-Info "Проверка доступности API..."
Start-Sleep -Seconds 5

$apiUrl = "http://localhost:5000"
try {
    $healthCheck = Invoke-WebRequest -Uri "$apiUrl/health" -Method GET -TimeoutSec 5 -ErrorAction SilentlyContinue
    if ($healthCheck.StatusCode -eq 200) {
        Write-Info "  ✓ API доступен"
    }
} catch {
    Write-Info "  ⚠ API недоступен (возможно, еще запускается)"
}

Write-Info "Проверка Hangfire Dashboard..."
try {
    $hangfireCheck = Invoke-WebRequest -Uri "$apiUrl/hangfire" -Method GET -TimeoutSec 5 -ErrorAction SilentlyContinue
    if ($hangfireCheck.StatusCode -eq 200) {
        Write-Info "  ✓ Hangfire Dashboard доступен"
    }
} catch {
    Write-Info "  ⚠ Hangfire Dashboard недоступен"
}

# Итоговая информация
Write-Host ""
Write-Host "========================================" -ForegroundColor Cyan
Write-Host "ИТОГИ ПРИМЕНЕНИЯ ИЗМЕНЕНИЙ" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host ""
Write-Host "Следующие шаги:" -ForegroundColor Yellow
Write-Host "1. Проверьте логи API: docker-compose logs -f api" -ForegroundColor White
Write-Host "2. Проверьте Hangfire: http://localhost:5000/hangfire" -ForegroundColor White
Write-Host "3. Протестируйте новые API endpoints:" -ForegroundColor White
Write-Host "   - GET /api/mdm/duplicates/search" -ForegroundColor Gray
Write-Host "   - GET /api/patient-consents/check" -ForegroundColor Gray
Write-Host "4. Проверьте работу модулей согласно инструкции" -ForegroundColor White
Write-Host ""
Write-Host "Документация:" -ForegroundColor Yellow
Write-Host "- ИНСТРУКЦИЯ_ПРИМЕНЕНИЯ_ИЗМЕНЕНИЙ_v2.0.md" -ForegroundColor White
Write-Host "- ЧЕКЛИСТ_РАЗВЕРТЫВАНИЯ_v2.0.md" -ForegroundColor White
Write-Host ""

