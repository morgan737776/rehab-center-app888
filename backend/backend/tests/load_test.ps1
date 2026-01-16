# Скрипт для нагрузочного тестирования API
# Использует PowerShell для создания нагрузки

param(
    [int]$ConcurrentUsers = 10,
    [int]$RequestsPerUser = 50,
    [int]$DurationSeconds = 60
)

$baseUrl = "http://localhost:5000/api"
$results = @()

# Получаем токен для авторизации
Write-Host "Получение токена авторизации..." -ForegroundColor Cyan
try {
    $loginBody = @{
        email = "admin@rehabcenter.local"
        password = "Admin123!"
    } | ConvertTo-Json

    $loginResponse = Invoke-RestMethod -Uri "$baseUrl/auth/login" -Method Post -Body $loginBody -ContentType "application/json"
    
    # Обрабатываем формат ответа (accessToken)
    if ($loginResponse.accessToken) {
        $token = $loginResponse.accessToken
    } elseif ($loginResponse.token) {
        $token = $loginResponse.token
    } else {
        throw "Не удалось получить токен. Формат ответа: $($loginResponse | ConvertTo-Json)"
    }
    
    if (-not $token) {
        throw "Токен пустой"
    }
    
    $global:authHeaders = @{
        "Authorization" = "Bearer $token"
        "Content-Type" = "application/json"
    }
    
    $headers = $global:authHeaders
    Write-Host "✓ Токен получен" -ForegroundColor Green
} catch {
    Write-Host "✗ Ошибка получения токена: $_" -ForegroundColor Red
    exit 1
}

# Endpoints для тестирования
$endpoints = @(
    @{ Method = "GET"; Path = "/patients?page=1&pageSize=20" },
    @{ Method = "GET"; Path = "/staff" },
    @{ Method = "GET"; Path = "/appointments" },
    @{ Method = "GET"; Path = "/social-monitoring/calls?page=1&pageSize=20" },
    @{ Method = "GET"; Path = "/committees/schedule" },
    @{ Method = "GET"; Path = "/dashboard/stats" },
    @{ Method = "GET"; Path = "/beds/available" }
)

# Функция для выполнения запроса
function Invoke-LoadRequest {
    param([hashtable]$Endpoint, [int]$RequestNumber)
    
    $result = @{
        Endpoint = "$($Endpoint.Method) $($Endpoint.Path)"
        RequestNumber = $RequestNumber
        Success = $false
        StatusCode = 0
        ResponseTime = 0
        Error = ""
        Timestamp = Get-Date
    }
    
    try {
        $stopwatch = [System.Diagnostics.Stopwatch]::StartNew()
        $response = Invoke-WebRequest -Uri "$baseUrl$($Endpoint.Path)" -Method $Endpoint.Method -Headers $headers -UseBasicParsing -ErrorAction Stop
        $stopwatch.Stop()
        
        $result.Success = $true
        $result.StatusCode = $response.StatusCode
        $result.ResponseTime = $stopwatch.ElapsedMilliseconds
    } catch {
        $result.Error = $_.Exception.Message
        if ($_.Exception.Response) {
            $result.StatusCode = [int]$_.Exception.Response.StatusCode.value__
        }
    }
    
    return $result
}

Write-Host "`n=== Нагрузочное тестирование ===" -ForegroundColor Cyan
Write-Host "Параметры:" -ForegroundColor Yellow
Write-Host "  Параллельных пользователей: $ConcurrentUsers" -ForegroundColor White
Write-Host "  Запросов на пользователя: $RequestsPerUser" -ForegroundColor White
Write-Host "  Длительность: $DurationSeconds сек" -ForegroundColor White
Write-Host "  Всего endpoints: $($endpoints.Count)" -ForegroundColor White

$totalRequests = $ConcurrentUsers * $RequestsPerUser * $endpoints.Count
Write-Host "`nВсего запросов: $totalRequests" -ForegroundColor Cyan

$startTime = Get-Date
$jobScript = {
    param($baseUrl, $tokenString, $endpoints, $requestsPerUser)
    
    # Восстанавливаем headers в job
    $jobHeaders = @{
        "Authorization" = "Bearer $tokenString"
        "Content-Type" = "application/json"
    }
    
    $results = @()
    for ($i = 1; $i -le $requestsPerUser; $i++) {
        foreach ($endpoint in $endpoints) {
            try {
                $stopwatch = [System.Diagnostics.Stopwatch]::StartNew()
                $response = Invoke-WebRequest -Uri "$baseUrl$($endpoint.Path)" -Method $endpoint.Method -Headers $jobHeaders -UseBasicParsing -ErrorAction Stop
                $stopwatch.Stop()
                
                $results += @{
                    Endpoint = "$($endpoint.Method) $($endpoint.Path)"
                    Success = $true
                    StatusCode = $response.StatusCode
                    ResponseTime = $stopwatch.ElapsedMilliseconds
                    Timestamp = Get-Date
                }
            } catch {
                $results += @{
                    Endpoint = "$($endpoint.Method) $($endpoint.Path)"
                    Success = $false
                    StatusCode = if ($_.Exception.Response) { [int]$_.Exception.Response.StatusCode.value__ } else { 0 }
                    ResponseTime = 0
                    Error = $_.Exception.Message
                    Timestamp = Get-Date
                }
            }
        }
        Start-Sleep -Milliseconds (Get-Random -Minimum 100 -Maximum 500)
    }
    return $results
}

# Запускаем параллельные задачи (передаем токен как строку, а не объект headers)
Write-Host "`nЗапуск нагрузочного тестирования..." -ForegroundColor Yellow
$jobs = @()
for ($i = 1; $i -le $ConcurrentUsers; $i++) {
    $job = Start-Job -ScriptBlock $jobScript -ArgumentList $baseUrl, $token, $endpoints, $RequestsPerUser
    $jobs += $job
    Write-Progress -Activity "Создание пользователей" -Status "Пользователь $i из $ConcurrentUsers" -PercentComplete (($i / $ConcurrentUsers) * 100)
}

Write-Host "Ожидание завершения запросов..." -ForegroundColor Yellow
$allResults = @()
while ($jobs | Where-Object { $_.State -eq "Running" }) {
    $completed = ($jobs | Where-Object { $_.State -eq "Completed" }).Count
    Write-Progress -Activity "Выполнение запросов" -Status "Завершено: $completed из $ConcurrentUsers" -PercentComplete (($completed / $ConcurrentUsers) * 100)
    Start-Sleep -Seconds 1
}

# Собираем результаты
foreach ($job in $jobs) {
    $jobResults = Receive-Job -Job $job
    $allResults += $jobResults
    Remove-Job -Job $job
}

$endTime = Get-Date
$duration = ($endTime - $startTime).TotalSeconds

# Анализ результатов
$total = $allResults.Count
$successful = ($allResults | Where-Object { $_.Success }).Count
$failed = $total - $successful
$avgResponseTime = ($allResults | Where-Object { $_.Success -and $_.ResponseTime -gt 0 } | Measure-Object -Property ResponseTime -Average).Average
$minResponseTime = ($allResults | Where-Object { $_.Success -and $_.ResponseTime -gt 0 } | Measure-Object -Property ResponseTime -Minimum).Minimum
$maxResponseTime = ($allResults | Where-Object { $_.Success -and $_.ResponseTime -gt 0 } | Measure-Object -Property ResponseTime -Maximum).Maximum
$requestsPerSecond = $total / $duration

Write-Host "`n=== Результаты нагрузочного тестирования ===" -ForegroundColor Cyan
Write-Host "Всего запросов: $total" -ForegroundColor White
Write-Host "Успешных: $successful ($([math]::Round(($successful / $total) * 100, 2))%)" -ForegroundColor Green
Write-Host "Ошибок: $failed ($([math]::Round(($failed / $total) * 100, 2))%)" -ForegroundColor $(if ($failed -eq 0) { "Green" } else { "Red" })
Write-Host "Длительность: $([math]::Round($duration, 2)) сек" -ForegroundColor White
Write-Host "Запросов в секунду: $([math]::Round($requestsPerSecond, 2))" -ForegroundColor Cyan
Write-Host "Средняя скорость ответа: $([math]::Round($avgResponseTime, 2))ms" -ForegroundColor Cyan
Write-Host "Минимальная скорость: $([math]::Round($minResponseTime, 2))ms" -ForegroundColor Green
Write-Host "Максимальная скорость: $([math]::Round($maxResponseTime, 2))ms" -ForegroundColor Yellow

# Статистика по endpoints
Write-Host "`n=== Статистика по endpoints ===" -ForegroundColor Cyan
$endpointStats = $allResults | Group-Object Endpoint | ForEach-Object {
    $endpointResults = $_.Group
    $successfulCount = ($endpointResults | Where-Object { $_.Success }).Count
    $avgTime = ($endpointResults | Where-Object { $_.Success -and $_.ResponseTime -gt 0 } | Measure-Object -Property ResponseTime -Average).Average
    
    [PSCustomObject]@{
        Endpoint = $_.Name
        Total = $endpointResults.Count
        Successful = $successfulCount
        Failed = $endpointResults.Count - $successfulCount
        AvgResponseTime = [math]::Round($avgTime, 2)
        SuccessRate = [math]::Round(($successfulCount / $endpointResults.Count) * 100, 2)
    }
}

$endpointStats | Format-Table -AutoSize

# Сохранение результатов
$report = @{
    TestParameters = @{
        ConcurrentUsers = $ConcurrentUsers
        RequestsPerUser = $RequestsPerUser
        DurationSeconds = $duration
    }
    Summary = @{
        Total = $total
        Successful = $successful
        Failed = $failed
        SuccessRate = [math]::Round(($successful / $total) * 100, 2)
        RequestsPerSecond = [math]::Round($requestsPerSecond, 2)
        AvgResponseTime = [math]::Round($avgResponseTime, 2)
        MinResponseTime = [math]::Round($minResponseTime, 2)
        MaxResponseTime = [math]::Round($maxResponseTime, 2)
    }
    EndpointStatistics = $endpointStats
    Timestamp = Get-Date
}

$report | ConvertTo-Json -Depth 10 | Out-File "load_test_results.json" -Encoding UTF8
Write-Host "`nРезультаты сохранены в load_test_results.json" -ForegroundColor Green

