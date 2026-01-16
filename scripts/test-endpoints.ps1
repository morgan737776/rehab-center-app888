# scripts/test-endpoints.ps1
# Быстрое тестирование новых эндпоинтов с исправленным кодом

param(
    [string]$ApiUrl = "http://localhost:5000",
    [string]$Email = "testuser1@rehabcenter.local",
    [string]$Password = "Test123!"
)

Write-Host "`n🧪 Быстрое тестирование эндпоинтов`n" -ForegroundColor Cyan
Write-Host "═══════════════════════════════════════════════════`n" -ForegroundColor Gray

# 1. Проверка доступности API (быстро, без зависаний)
Write-Host "1️⃣ Проверка API..." -ForegroundColor Yellow
try {
    $job = Start-Job -ScriptBlock {
        param($url)
        try {
            $response = Invoke-WebRequest -Uri "$url/health" -Method Get -TimeoutSec 3 -UseBasicParsing -ErrorAction Stop
            return @{ Success = $true; StatusCode = $response.StatusCode }
        } catch {
            return @{ Success = $false; Error = $_.Exception.Message }
        }
    } -ArgumentList $ApiUrl
    
    $result = $job | Wait-Job -Timeout 5 | Receive-Job
    $job | Remove-Job -Force
    
    if ($result.Success) {
        Write-Host "   ✅ API доступен (Status: $($result.StatusCode))`n" -ForegroundColor Green
    } else {
        Write-Host "   ❌ API недоступен: $($result.Error)`n" -ForegroundColor Red
        return
    }
} catch {
    Write-Host "   ⚠️  Ошибка проверки: $($_.Exception.Message)`n" -ForegroundColor Yellow
}

# 2. Получение токена
Write-Host "2️⃣ Получение JWT токена..." -ForegroundColor Yellow
$token = $null
try {
    $body = @{ email = $Email; password = $Password } | ConvertTo-Json
    $response = Invoke-WebRequest -Uri "$ApiUrl/api/auth/login" -Method Post -Body $body -ContentType "application/json" -TimeoutSec 5 -UseBasicParsing -ErrorAction Stop
    $responseData = $response.Content | ConvertFrom-Json
    $token = $responseData.token
    if (-not $token) { $token = $responseData.accessToken }
    if (-not $token) { $token = $responseData.access_token }
    
    if ($token) {
        Write-Host "   ✅ Токен получен`n" -ForegroundColor Green
    } else {
        Write-Host "   ❌ Токен не найден в ответе`n" -ForegroundColor Red
        return
    }
} catch {
    Write-Host "   ❌ Ошибка: $($_.Exception.Message)`n" -ForegroundColor Red
    return
}

# 3. Тестирование эндпоинтов
if ($token) {
    $headers = @{ Authorization = "Bearer $token" }
    $results = @{}
    
    # 3.1 Dashboard Critical
    Write-Host "3️⃣ GET /api/dashboard/critical" -ForegroundColor Cyan
    try {
        $response = Invoke-WebRequest -Uri "$ApiUrl/api/dashboard/critical" -Method Get -Headers $headers -TimeoutSec 10 -UseBasicParsing -ErrorAction Stop
        Write-Host "   ✅ Status: $($response.StatusCode)" -ForegroundColor Green
        $body = $response.Content | ConvertFrom-Json
        Write-Host "   📊 Active Patients: $($body.activePatients), Appointments: $($body.todayAppointments), Beds: $($body.availableBeds)" -ForegroundColor White
        $results['critical'] = 'OK'
    } catch {
        if ($_.Exception.Response.StatusCode -eq 404) {
            Write-Host "   ⚠️  Эндпоинт не найден (404) - возможно не пересобран API" -ForegroundColor Yellow
        } else {
            Write-Host "   ❌ Ошибка: $($_.Exception.Message)" -ForegroundColor Red
        }
        $results['critical'] = 'FAIL'
    }
    
    # 3.2 Dashboard Analytics
    Write-Host "`n4️⃣ GET /api/dashboard/analytics" -ForegroundColor Cyan
    try {
        $response = Invoke-WebRequest -Uri "$ApiUrl/api/dashboard/analytics" -Method Get -Headers $headers -TimeoutSec 15 -UseBasicParsing -ErrorAction Stop
        Write-Host "   ✅ Status: $($response.StatusCode)" -ForegroundColor Green
        $body = $response.Content | ConvertFrom-Json
        Write-Host "   📊 Analytics получены" -ForegroundColor White
        $results['analytics'] = 'OK'
    } catch {
        if ($_.Exception.Response.StatusCode -eq 404) {
            Write-Host "   ⚠️  Эндпоинт не найден (404)" -ForegroundColor Yellow
        } else {
            Write-Host "   ❌ Ошибка: $($_.Exception.Message)" -ForegroundColor Red
        }
        $results['analytics'] = 'FAIL'
    }
    
    # 3.3 Export Patients (исправленная версия)
    Write-Host "`n5️⃣ GET /api/export/patients" -ForegroundColor Cyan
    Write-Host "   (CSV поток экспорта)" -ForegroundColor Gray
    try {
        $response = Invoke-WebRequest -Uri "$ApiUrl/api/export/patients" -Method Get -Headers $headers -TimeoutSec 20 -UseBasicParsing -ErrorAction Stop
        Write-Host "   ✅ Status: $($response.StatusCode)" -ForegroundColor Green
        
        # Исправленный доступ к заголовкам
        $contentType = "unknown"
        if ($response.Headers.ContainsKey('Content-Type')) {
            $contentType = $response.Headers['Content-Type']
        } elseif ($response.Headers.GetValues('Content-Type')) {
            $contentType = ($response.Headers.GetValues('Content-Type'))[0]
        }
        
        Write-Host "   📊 Content-Type: $contentType" -ForegroundColor White
        
        if ($response.Content) {
            $sizeKB = [math]::Round($response.Content.Length / 1KB, 2)
            Write-Host "   📄 Размер: $sizeKB KB" -ForegroundColor White
            
            if ($response.Content.Length -gt 0) {
                $lines = $response.Content -split "`n|`r`n" | Where-Object { $_.Length -gt 0 }
                Write-Host "   📋 Строк: $($lines.Count)" -ForegroundColor White
                if ($lines.Count -gt 0) {
                    $headerPreview = $lines[0].Substring(0, [Math]::Min(60, $lines[0].Length))
                    Write-Host "   📋 Заголовок: $headerPreview..." -ForegroundColor Gray
                }
            }
        }
        
        $results['export'] = 'OK'
    } catch {
        if ($_.Exception.Response.StatusCode -eq 404) {
            Write-Host "   ⚠️  Эндпоинт не найден (404)" -ForegroundColor Yellow
        } else {
            Write-Host "   ❌ Ошибка: $($_.Exception.Message)" -ForegroundColor Red
        }
        $results['export'] = 'FAIL'
    }
    
    # 3.4 Heavy Operations
    Write-Host "`n6️⃣ POST /api/heavy/reports/generate" -ForegroundColor Cyan
    try {
        $body = @{ Type = "test" } | ConvertTo-Json
        $response = Invoke-WebRequest -Uri "$ApiUrl/api/heavy/reports/generate" -Method Post -Body $body -ContentType "application/json" -Headers $headers -TimeoutSec 10 -UseBasicParsing -ErrorAction Stop
        Write-Host "   ✅ Status: $($response.StatusCode)" -ForegroundColor Green
        $responseBody = $response.Content | ConvertFrom-Json
        Write-Host "   📊 JobId: $($responseBody.jobId)" -ForegroundColor White
        $results['heavy'] = 'OK'
    } catch {
        if ($_.Exception.Response.StatusCode -eq 404) {
            Write-Host "   ⚠️  Эндпоинт не найден (404)" -ForegroundColor Yellow
        } else {
            Write-Host "   ❌ Ошибка: $($_.Exception.Message)" -ForegroundColor Red
        }
        $results['heavy'] = 'FAIL'
    }
    
    # Итоги
    Write-Host "`n═══════════════════════════════════════════════════" -ForegroundColor Gray
    Write-Host "📊 ИТОГИ ТЕСТИРОВАНИЯ" -ForegroundColor Cyan
    Write-Host "═══════════════════════════════════════════════════`n" -ForegroundColor Gray
    
    foreach ($key in $results.Keys) {
        $status = if ($results[$key] -eq 'OK') { "✅" } else { "❌" }
        $color = if ($results[$key] -eq 'OK') { "Green" } else { "Red" }
        Write-Host "$status $key : $($results[$key])" -ForegroundColor $color
    }
    
    $successCount = ($results.Values | Where-Object { $_ -eq 'OK' }).Count
    $totalCount = $results.Count
    Write-Host "`n✅ Успешно: $successCount/$totalCount`n" -ForegroundColor $(if ($successCount -eq $totalCount) { "Green" } else { "Yellow" })
}

Write-Host "═══════════════════════════════════════════════════`n" -ForegroundColor Gray


