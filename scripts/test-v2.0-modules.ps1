# Скрипт для тестирования модулей v2.0
# Дата: 2025-01-27

param(
    [string]$ApiUrl = "http://localhost:5000",
    [string]$Token = ""
)

$ErrorActionPreference = "Stop"

Write-Host "========================================" -ForegroundColor Cyan
Write-Host "ТЕСТИРОВАНИЕ МОДУЛЕЙ v2.0" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host ""

function Write-Test {
    param(
        [string]$Name,
        [string]$Url,
        [string]$Method = "GET",
        [hashtable]$Headers = @{}
    )
    
    Write-Host "Тест: $Name" -ForegroundColor Yellow
    Write-Host "  URL: $Url" -ForegroundColor Gray
    
    try {
        $response = Invoke-WebRequest -Uri $Url -Method $Method -Headers $Headers -TimeoutSec 10 -ErrorAction Stop
        if ($response.StatusCode -eq 200 -or $response.StatusCode -eq 201) {
            Write-Host "  ✓ Успешно (Status: $($response.StatusCode))" -ForegroundColor Green
            return $true
        } else {
            Write-Host "  ⚠ Неожиданный статус: $($response.StatusCode)" -ForegroundColor Yellow
            return $false
        }
    } catch {
        $statusCode = $_.Exception.Response.StatusCode.value__
        if ($statusCode -eq 401) {
            Write-Host "  ⚠ Требуется аутентификация (401)" -ForegroundColor Yellow
        } elseif ($statusCode -eq 404) {
            Write-Host "  ⚠ Endpoint не найден (404)" -ForegroundColor Yellow
        } else {
            Write-Host "  ✗ Ошибка: $_" -ForegroundColor Red
        }
        return $false
    }
}

# Проверка доступности API
Write-Host "Проверка доступности API..." -ForegroundColor Cyan
try {
    $healthCheck = Invoke-WebRequest -Uri "$ApiUrl/health" -Method GET -TimeoutSec 5 -ErrorAction SilentlyContinue
    if ($healthCheck.StatusCode -eq 200) {
        Write-Host "✓ API доступен" -ForegroundColor Green
    }
} catch {
    Write-Host "✗ API недоступен: $_" -ForegroundColor Red
    Write-Host "Убедитесь, что API запущен: docker-compose up -d api" -ForegroundColor Yellow
    exit 1
}

Write-Host ""

# Настройка заголовков для аутентификации
$headers = @{}
if (-not [string]::IsNullOrWhiteSpace($Token)) {
    $headers["Authorization"] = "Bearer $Token"
    Write-Host "Используется токен аутентификации" -ForegroundColor Green
} else {
    Write-Host "⚠ Токен не предоставлен. Некоторые тесты могут требовать аутентификации." -ForegroundColor Yellow
    Write-Host "  Используйте: .\test-v2.0-modules.ps1 -Token 'YOUR_TOKEN'" -ForegroundColor Gray
}
Write-Host ""

# Тестирование модулей

Write-Host "МОДУЛЬ 3: MDM (Дедупликация)" -ForegroundColor Cyan
Write-Host "----------------------------------------" -ForegroundColor Cyan

Write-Test -Name "Поиск дубликатов" `
    -Url "$ApiUrl/api/mdm/duplicates/search?lastName=Тестов&firstName=Тест" `
    -Headers $headers

Write-Test -Name "Получение тикетов конфликтов" `
    -Url "$ApiUrl/api/mdm/conflict-tickets/00000000-0000-0000-0000-000000000000" `
    -Headers $headers

Write-Host ""

Write-Host "МОДУЛЬ 5: Гранулярное управление согласиями" -ForegroundColor Cyan
Write-Host "----------------------------------------" -ForegroundColor Cyan

Write-Test -Name "Проверка согласия" `
    -Url "$ApiUrl/api/patient-consents/check?patientId=00000000-0000-0000-0000-000000000000&consentType=DataProcessing&scope=read" `
    -Headers $headers

Write-Test -Name "Получение согласий пациента" `
    -Url "$ApiUrl/api/patient-consents/patient/00000000-0000-0000-0000-000000000000" `
    -Headers $headers

Write-Host ""

Write-Host "Проверка Hangfire Dashboard" -ForegroundColor Cyan
Write-Host "----------------------------------------" -ForegroundColor Cyan

try {
    $hangfireCheck = Invoke-WebRequest -Uri "$ApiUrl/hangfire" -Method GET -TimeoutSec 5 -ErrorAction SilentlyContinue
    if ($hangfireCheck.StatusCode -eq 200) {
        Write-Host "✓ Hangfire Dashboard доступен" -ForegroundColor Green
    }
} catch {
    Write-Host "⚠ Hangfire Dashboard недоступен или требует аутентификации" -ForegroundColor Yellow
}

Write-Host ""

Write-Host "Проверка БД (требуется доступ к контейнеру)" -ForegroundColor Cyan
Write-Host "----------------------------------------" -ForegroundColor Cyan

try {
    $checkQuery = @"
SELECT 
    (SELECT COUNT(*) FROM information_schema.tables WHERE table_name = 'DataConflictTickets') as has_data_conflict_tickets,
    (SELECT COUNT(*) FROM information_schema.tables WHERE table_name = 'PatientConsents') as has_patient_consents,
    (SELECT COUNT(*) FROM information_schema.tables WHERE table_name = 'IntegrationLogs') as has_integration_logs,
    (SELECT COUNT(*) FROM information_schema.columns WHERE table_name = 'Patients' AND column_name = 'MergeHistory') as has_merge_history
"@
    
    $result = docker exec rehabcenter-db psql -U postgres -d rehabcenter -t -c $checkQuery 2>&1
    if ($LASTEXITCODE -eq 0) {
        Write-Host "✓ Проверка БД выполнена:" -ForegroundColor Green
        Write-Host $result
    } else {
        Write-Host "⚠ Не удалось проверить БД" -ForegroundColor Yellow
    }
} catch {
    Write-Host "⚠ Не удалось проверить БД: $_" -ForegroundColor Yellow
}

Write-Host ""
Write-Host "========================================" -ForegroundColor Cyan
Write-Host "ТЕСТИРОВАНИЕ ЗАВЕРШЕНО" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host ""
Write-Host "Для полного тестирования:" -ForegroundColor Yellow
Write-Host "1. Получите токен аутентификации" -ForegroundColor White
Write-Host "2. Запустите: .\test-v2.0-modules.ps1 -Token 'YOUR_TOKEN'" -ForegroundColor White
Write-Host "3. Проверьте работу через Swagger UI: $ApiUrl/swagger" -ForegroundColor White
Write-Host ""





