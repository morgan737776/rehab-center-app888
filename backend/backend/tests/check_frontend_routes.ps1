# Скрипт для проверки маршрутов фронтенда
# Проверяет доступность страниц и корректность маршрутизации

$baseUrl = "http://localhost:5173"

# Маршруты для проверки
$routes = @(
    "/",
    "/dashboard",
    "/patients",
    "/staff",
    "/appointments",
    "/schedule",
    "/rehabilitation-courses",
    "/mobile-brigades",
    "/social-monitoring",
    "/reports",
    "/analytics",
    "/settings"
)

Write-Host "=== Проверка маршрутов фронтенда ===" -ForegroundColor Cyan

$results = @()

foreach ($route in $routes) {
    $url = "$baseUrl$route"
    Write-Host "Проверка: $url" -ForegroundColor Yellow
    
    $result = @{
        Route = $route
        URL = $url
        Status = "FAILED"
        StatusCode = 0
        ResponseTime = 0
        Error = ""
    }
    
    try {
        $stopwatch = [System.Diagnostics.Stopwatch]::StartNew()
        $response = Invoke-WebRequest -Uri $url -UseBasicParsing -ErrorAction Stop -TimeoutSec 10
        $stopwatch.Stop()
        
        $result.StatusCode = $response.StatusCode
        $result.ResponseTime = $stopwatch.ElapsedMilliseconds
        
        # Проверяем, что это HTML страница (не ошибка)
        if ($response.Content -match '<!doctype html|<!DOCTYPE HTML|root' -or $response.StatusCode -eq 200) {
            $result.Status = "OK"
            Write-Host "  ✓ $route - ${stopwatch.ElapsedMilliseconds}ms" -ForegroundColor Green
        } else {
            $result.Status = "UNEXPECTED_CONTENT"
            Write-Host "  ⚠ $route - Неожиданный контент" -ForegroundColor Yellow
        }
    } catch {
        $result.Error = $_.Exception.Message
        if ($_.Exception.Response) {
            $result.StatusCode = [int]$_.Exception.Response.StatusCode.value__
        }
        Write-Host "  ✗ $route - $($_.Exception.Message)" -ForegroundColor Red
    }
    
    $results += $result
    Start-Sleep -Milliseconds 200
}

# Сводка
Write-Host "`n=== Сводка результатов ===" -ForegroundColor Cyan
$successful = ($results | Where-Object { $_.Status -eq "OK" }).Count
$failed = ($results | Where-Object { $_.Status -eq "FAILED" }).Count
$total = $results.Count

Write-Host "Всего маршрутов: $total" -ForegroundColor White
Write-Host "Доступно: $successful" -ForegroundColor Green
Write-Host "Недоступно: $failed" -ForegroundColor $(if ($failed -eq 0) { "Green" } else { "Red" })

if ($successful -gt 0) {
    $avgResponseTime = ($results | Where-Object { $_.Status -eq "OK" -and $_.ResponseTime -gt 0 } | Measure-Object -Property ResponseTime -Average).Average
    Write-Host "Средняя скорость загрузки: $([math]::Round($avgResponseTime, 2))ms" -ForegroundColor Cyan
}

# Экспорт результатов
$results | ConvertTo-Json -Depth 5 | Out-File "frontend_routes_check.json" -Encoding UTF8
Write-Host "`nРезультаты сохранены в frontend_routes_check.json" -ForegroundColor Green





