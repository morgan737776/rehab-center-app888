# Скрипт для исправления всех проблем и создания данных
$ErrorActionPreference = "Stop"

Write-Host "=== Исправление проблем БД и создание тестовых данных ===" -ForegroundColor Green

$apiUrl = "http://localhost:5000"

# Функция для выполнения HTTP запроса
function Invoke-ApiRequest {
    param(
        [string]$Method,
        [string]$Url,
        [hashtable]$Body = $null
    )
    
    try {
        $headers = @{
            "Content-Type" = "application/json"
        }
        
        if ($Body) {
            $jsonBody = $Body | ConvertTo-Json -Depth 10
            $response = Invoke-RestMethod -Uri $Url -Method $Method -Headers $headers -Body $jsonBody -ErrorAction Stop
        } else {
            $response = Invoke-RestMethod -Uri $Url -Method $Method -Headers $headers -ErrorAction Stop
        }
        
        return $response
    } catch {
        Write-Host "Ошибка API запроса: $($_.Exception.Message)" -ForegroundColor Red
        if ($_.Exception.Response) {
            $reader = New-Object System.IO.StreamReader($_.Exception.Response.GetResponseStream())
            $responseBody = $reader.ReadToEnd()
            Write-Host "Response body: $responseBody" -ForegroundColor Yellow
        }
        return $null
    }
}

Write-Host "`n1. Проверка доступности API..." -ForegroundColor Cyan
Start-Sleep -Seconds 2

# Ждем, пока API станет доступен
$maxAttempts = 30
$attempt = 0
$apiReady = $false

while ($attempt -lt $maxAttempts -and -not $apiReady) {
    try {
        $health = Invoke-RestMethod -Uri "$apiUrl/health" -Method GET -TimeoutSec 5 -ErrorAction Stop
        if ($health.status -eq "Healthy") {
            $apiReady = $true
            Write-Host "   ✓ API доступен" -ForegroundColor Green
        }
    } catch {
        $attempt++
        if ($attempt -lt $maxAttempts) {
            Write-Host "   Ожидание API... ($attempt/$maxAttempts)" -ForegroundColor Yellow
            Start-Sleep -Seconds 2
        }
    }
}

if (-not $apiReady) {
    Write-Host "   ✗ API недоступен после ожидания" -ForegroundColor Red
    exit 1
}

Write-Host "`n2. Создание основных тестовых данных..." -ForegroundColor Cyan
$seedResult = Invoke-ApiRequest -Method "POST" -Url "$apiUrl/api/testdata/seed?force=true"

if ($seedResult) {
    Write-Host "   ✓ Основные данные созданы" -ForegroundColor Green
    if ($seedResult.stats) {
        Write-Host "   Статистика:" -ForegroundColor Cyan
        Write-Host "   - Пациенты: $($seedResult.stats.patients)" -ForegroundColor White
        Write-Host "   - Сотрудники: $($seedResult.stats.staff)" -ForegroundColor White
        Write-Host "   - Курсы: $($seedResult.stats.courses)" -ForegroundColor White
        Write-Host "   - Назначения: $($seedResult.stats.appointments)" -ForegroundColor White
    }
} else {
    Write-Host "   ⚠ Не удалось создать основные данные, возможно они уже существуют" -ForegroundColor Yellow
}

Write-Host "`n3. Создание данных социального мониторинга..." -ForegroundColor Cyan
Start-Sleep -Seconds 1
$socialResult = Invoke-ApiRequest -Method "POST" -Url "$apiUrl/api/testdata/seed-social-monitoring?force=true"

if ($socialResult) {
    Write-Host "   ✓ Данные социального мониторинга созданы" -ForegroundColor Green
    if ($socialResult.stats) {
        Write-Host "   Статистика:" -ForegroundColor Cyan
        Write-Host "   - Звонки: $($socialResult.stats.callRecords)" -ForegroundColor White
        Write-Host "   - Комиссии: $($socialResult.stats.committeeAppointments)" -ForegroundColor White
        Write-Host "   - Лист ожидания: $($socialResult.stats.waitingListEntries)" -ForegroundColor White
    }
} else {
    Write-Host "   ⚠ Не удалось создать данные социального мониторинга" -ForegroundColor Yellow
}

Write-Host "`n4. Создание договоров..." -ForegroundColor Cyan
Start-Sleep -Seconds 1
$contractsResult = Invoke-ApiRequest -Method "POST" -Url "$apiUrl/api/testdata/seed-contracts?count=100&force=true"

if ($contractsResult) {
    Write-Host "   ✓ Договоры созданы: $($contractsResult.count)" -ForegroundColor Green
} else {
    Write-Host "   ⚠ Не удалось создать договоры" -ForegroundColor Yellow
}

Write-Host "`n5. Создание дополнительных назначений..." -ForegroundColor Cyan
Start-Sleep -Seconds 1
$appointmentsResult = Invoke-ApiRequest -Method "POST" -Url "$apiUrl/api/testdata/seed-appointments"

if ($appointmentsResult) {
    Write-Host "   ✓ Дополнительные назначения созданы" -ForegroundColor Green
} else {
    Write-Host "   ⚠ Не удалось создать дополнительные назначения" -ForegroundColor Yellow
}

Write-Host "`n=== Готово! ===" -ForegroundColor Green
Write-Host "Проверьте приложение - данные должны быть доступны." -ForegroundColor Cyan

