# Скрипт для проверки всех API endpoints
# Проверяет доступность и корректность ответов

$baseUrl = "http://localhost:5000/api"
$endpoints = @()

# Авторизация - получаем токен
Write-Host "=== Тестирование авторизации ===" -ForegroundColor Cyan
try {
    $loginBody = @{
        email = "admin@rehabcenter.local"
        password = "Admin123!"
    } | ConvertTo-Json

    $loginResponse = Invoke-RestMethod -Uri "$baseUrl/auth/login" -Method Post -Body $loginBody -ContentType "application/json" -ErrorAction Stop
    
    # Обрабатываем формат ответа (accessToken)
    if ($loginResponse.accessToken) {
        $token = $loginResponse.accessToken
    } elseif ($loginResponse.token) {
        $token = $loginResponse.token
    } else {
        throw "Не удалось получить токен из ответа. Формат ответа: $($loginResponse | ConvertTo-Json -Depth 3)"
    }
    
    if (-not $token) {
        throw "Токен пустой. Ответ: $($loginResponse | ConvertTo-Json)"
    }
    
    $global:authHeaders = @{
        "Authorization" = "Bearer $token"
        "Content-Type" = "application/json"
    }
    
    $headers = $global:authHeaders
    Write-Host "✓ Авторизация успешна" -ForegroundColor Green
} catch {
    Write-Host "✗ Ошибка авторизации: $_" -ForegroundColor Red
    exit 1
}

# Функция для тестирования endpoint
function Test-Endpoint {
    param(
        [string]$Method,
        [string]$Path,
        [string]$Description,
        [hashtable]$Body = $null,
        [string]$ExpectedStatus = "200"
    )
    
    $url = "$baseUrl$Path"
    $result = @{
        Method = $Method
        Path = $Path
        Description = $Description
        Status = "FAILED"
        StatusCode = 0
        ResponseTime = 0
        Error = ""
    }
    
    try {
        $params = @{
            Uri = $url
            Method = $Method
            Headers = $headers
            ErrorAction = "Stop"
        }
        
        if ($Body) {
            $params.Body = ($Body | ConvertTo-Json -Depth 10)
        }
        
        $stopwatch = [System.Diagnostics.Stopwatch]::StartNew()
        $response = Invoke-WebRequest @params -UseBasicParsing
        $stopwatch.Stop()
        
        $result.StatusCode = $response.StatusCode
        $result.ResponseTime = $stopwatch.ElapsedMilliseconds
        
        if ($response.StatusCode -eq [int]$ExpectedStatus) {
            $result.Status = "OK"
            Write-Host "✓ $Description ($Method $Path) - ${stopwatch.ElapsedMilliseconds}ms" -ForegroundColor Green
        } else {
            $result.Status = "UNEXPECTED_STATUS"
            Write-Host "⚠ $Description ($Method $Path) - Status: $($response.StatusCode), Expected: $ExpectedStatus" -ForegroundColor Yellow
        }
    } catch {
        $result.Error = $_.Exception.Message
        Write-Host "✗ $Description ($Method $Path) - Error: $($_.Exception.Message)" -ForegroundColor Red
    }
    
    return $result
}

Write-Host "`n=== Тестирование API Endpoints ===" -ForegroundColor Cyan

# Пациенты
$endpoints += Test-Endpoint -Method "GET" -Path "/patients" -Description "Получить список пациентов"
$endpoints += Test-Endpoint -Method "GET" -Path "/patients?page=1&pageSize=10" -Description "Получить пациентов с пагинацией"

# Персонал
$endpoints += Test-Endpoint -Method "GET" -Path "/staff" -Description "Получить список персонала"
$endpoints += Test-Endpoint -Method "GET" -Path "/staff/active" -Description "Получить активный персонал"

# Назначения
$endpoints += Test-Endpoint -Method "GET" -Path "/appointments" -Description "Получить назначения"

# Услуги
$endpoints += Test-Endpoint -Method "GET" -Path "/services" -Description "Получить список услуг"

# Ресурсы
$endpoints += Test-Endpoint -Method "GET" -Path "/resources" -Description "Получить список ресурсов"

# Кровати
$endpoints += Test-Endpoint -Method "GET" -Path "/beds" -Description "Получить список кроватей"
$endpoints += Test-Endpoint -Method "GET" -Path "/beds/available" -Description "Получить доступные кровати"

# Курсы реабилитации
$endpoints += Test-Endpoint -Method "GET" -Path "/rehabilitation-courses" -Description "Получить курсы реабилитации"

# Мобильные бригады
$endpoints += Test-Endpoint -Method "GET" -Path "/mobile-visits" -Description "Получить мобильные визиты"

# Социальный мониторинг
$endpoints += Test-Endpoint -Method "GET" -Path "/social-monitoring/calls" -Description "Получить записи звонков"
$endpoints += Test-Endpoint -Method "GET" -Path "/social-monitoring/calls?page=1&pageSize=10" -Description "Получить записи звонков с пагинацией"
$endpoints += Test-Endpoint -Method "GET" -Path "/social-monitoring/blacklist" -Description "Получить чёрный список"
$endpoints += Test-Endpoint -Method "GET" -Path "/social-monitoring/waiting-list" -Description "Получить лист ожидания"
$endpoints += Test-Endpoint -Method "GET" -Path "/committees/slots?committeeType=0&floor=1&date=2025-01-15T00:00:00Z" -Description "Получить доступные слоты комиссии"
$endpoints += Test-Endpoint -Method "GET" -Path "/committees/schedule" -Description "Получить расписание комиссий"

# Отчёты и дашборд
$endpoints += Test-Endpoint -Method "GET" -Path "/dashboard/stats" -Description "Получить данные дашборда"
$endpoints += Test-Endpoint -Method "GET" -Path "/reports/social-monitoring" -Description "Получить статистику соц. мониторинга"

# Аналитика
$endpoints += Test-Endpoint -Method "GET" -Path "/analytics/overview" -Description "Получить обзор аналитики"

Write-Host "`n=== Сводка результатов ===" -ForegroundColor Cyan
$successful = ($endpoints | Where-Object { $_.Status -eq "OK" }).Count
$failed = ($endpoints | Where-Object { $_.Status -eq "FAILED" }).Count
$total = $endpoints.Count

Write-Host "Всего endpoints: $total" -ForegroundColor White
Write-Host "Успешно: $successful" -ForegroundColor Green
Write-Host "Ошибок: $failed" -ForegroundColor $(if ($failed -eq 0) { "Green" } else { "Red" })

if ($failed -gt 0) {
    Write-Host "`n=== Детали ошибок ===" -ForegroundColor Yellow
    $endpoints | Where-Object { $_.Status -eq "FAILED" } | ForEach-Object {
        Write-Host "$($_.Method) $($_.Path): $($_.Error)" -ForegroundColor Red
    }
}

# Средняя скорость ответа
$avgResponseTime = ($endpoints | Where-Object { $_.ResponseTime -gt 0 } | Measure-Object -Property ResponseTime -Average).Average
Write-Host "`nСредняя скорость ответа: $([math]::Round($avgResponseTime, 2))ms" -ForegroundColor Cyan

# Экспорт результатов
$endpoints | ConvertTo-Json -Depth 5 | Out-File "api_test_results.json" -Encoding UTF8
Write-Host "`nРезультаты сохранены в api_test_results.json" -ForegroundColor Green

