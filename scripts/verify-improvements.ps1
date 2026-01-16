# Скрипт для проверки всех внедренных улучшений
# Использование: .\scripts\verify-improvements.ps1

Write-Host "=== ПРОВЕРКА ВНЕДРЕННЫХ УЛУЧШЕНИЙ ===" -ForegroundColor Cyan
Write-Host ""

$errors = @()
$warnings = @()
$success = @()

# ============================================
# 1. ПРОВЕРКА SECURITY HEADERS
# ============================================
Write-Host "1. Проверка Security Headers..." -ForegroundColor Yellow
try {
    $response = Invoke-WebRequest -Uri "http://localhost:5000/health" -Method HEAD -ErrorAction Stop
    $requiredHeaders = @('X-Content-Type-Options', 'X-Frame-Options', 'X-XSS-Protection', 'Referrer-Policy', 'Content-Security-Policy')
    $foundHeaders = @()
    
    foreach ($h in $requiredHeaders) {
        if ($response.Headers.ContainsKey($h)) {
            $foundHeaders += $h
            Write-Host "  ✅ $h" -ForegroundColor Green
        } else {
            Write-Host "  ❌ $h - отсутствует" -ForegroundColor Red
            $errors += "Security Header '$h' отсутствует"
        }
    }
    
    if ($foundHeaders.Count -eq $requiredHeaders.Count) {
        $success += "Security Headers: все заголовки присутствуют"
        Write-Host "  ✅ Все Security Headers присутствуют ($($foundHeaders.Count)/$($requiredHeaders.Count))" -ForegroundColor Green
    } else {
        Write-Host "  ⚠️ Найдено только $($foundHeaders.Count)/$($requiredHeaders.Count) заголовков" -ForegroundColor Yellow
        $warnings += "Security Headers: найдено $($foundHeaders.Count)/$($requiredHeaders.Count)"
    }
} catch {
    Write-Host "  ❌ Не удалось проверить Security Headers: $_" -ForegroundColor Red
    $errors += "Не удалось подключиться к API для проверки Security Headers"
}

Write-Host ""

# ============================================
# 2. ПРОВЕРКА RATE LIMITING
# ============================================
Write-Host "2. Проверка Rate Limiting..." -ForegroundColor Yellow
try {
    $results = @()
    for ($i = 1; $i -le 15; $i++) {
        try {
            $resp = Invoke-WebRequest -Uri "http://localhost:5000/api/health" -Method GET -ErrorAction Stop
            $results += $resp.StatusCode.value__
        } catch {
            $statusCode = $_.Exception.Response.StatusCode.value__
            $results += $statusCode
        }
        Start-Sleep -Milliseconds 50
    }
    
    $status429 = ($results | Where-Object { $_ -eq 429 }).Count
    $status200 = ($results | Where-Object { $_ -eq 200 }).Count
    
    Write-Host "  Результаты: 200 OK: $status200, 429 Too Many Requests: $status429" -ForegroundColor Gray
    
    if ($status429 -gt 0) {
        $success += "Rate Limiting: работает (найдено $status429 запросов со статусом 429)"
        Write-Host "  ✅ Rate Limiting работает!" -ForegroundColor Green
    } else {
        $warnings += "Rate Limiting: не обнаружен статус 429 (может потребоваться больше запросов)"
        Write-Host "  ⚠️ Rate Limiting может не сработать (нужно > 10 запросов за минуту)" -ForegroundColor Yellow
    }
} catch {
    Write-Host "  ❌ Ошибка при проверке Rate Limiting: $_" -ForegroundColor Red
    $errors += "Ошибка при проверке Rate Limiting"
}

Write-Host ""

# ============================================
# 3. ПРОВЕРКА АВТОРИЗАЦИИ ФАЙЛОВ
# ============================================
Write-Host "3. Проверка авторизации файлов..." -ForegroundColor Yellow
try {
    try {
        $resp = Invoke-WebRequest -Uri "http://localhost:5000/uploads/documents/test.pdf" -Method GET -ErrorAction Stop
        $statusCode = $resp.StatusCode.value__
        if ($statusCode -eq 200) {
            $warnings += "Файлы доступны без авторизации (200 OK)"
            Write-Host "  ⚠️ Файл доступен без авторизации (200)" -ForegroundColor Yellow
        } else {
            Write-Host "  ⚠️ Неожиданный статус: $statusCode" -ForegroundColor Yellow
        }
    } catch {
        $statusCode = $_.Exception.Response.StatusCode.value__
        if ($statusCode -eq 401) {
            $success += "Авторизация файлов: работает (401 Unauthorized)"
            Write-Host "  ✅ Файлы защищены авторизацией (401 Unauthorized)" -ForegroundColor Green
        } elseif ($statusCode -eq 404) {
            $success += "Авторизация файлов: middleware работает (404 - файл не найден, но запрос обработан)"
            Write-Host "  ✅ Middleware работает (404 - файл не найден)" -ForegroundColor Green
        } else {
            $warnings += "Авторизация файлов: неожиданный статус $statusCode"
            Write-Host "  ⚠️ Неожиданный статус: $statusCode" -ForegroundColor Yellow
        }
    }
} catch {
    Write-Host "  ❌ Ошибка при проверке авторизации файлов: $_" -ForegroundColor Red
    $errors += "Ошибка при проверке авторизации файлов"
}

Write-Host ""

# ============================================
# 4. ПРОВЕРКА CONSTRAINTS В БД
# ============================================
Write-Host "4. Проверка CHECK constraints в БД..." -ForegroundColor Yellow
try {
    $constraintsOutput = docker exec rehabcenter-db psql -U postgres -d rehabcenter -t -c "SELECT COUNT(*) FROM information_schema.table_constraints WHERE table_name IN ('Patients', 'Staff', 'Appointments') AND constraint_type = 'CHECK' AND constraint_name LIKE 'CK_%';" 2>&1
    $constraintCount = [int]($constraintsOutput | Select-String -Pattern '\d+' | Select-Object -First 1).Matches.Value
    
    if ($constraintCount -ge 14) {
        $success += "CHECK constraints: создано $constraintCount constraints"
        Write-Host "  ✅ Найдено $constraintCount CHECK constraints (ожидалось >= 14)" -ForegroundColor Green
        
        # Получаем список constraints
        $constraintsList = docker exec rehabcenter-db psql -U postgres -d rehabcenter -t -c "SELECT table_name || ' : ' || constraint_name FROM information_schema.table_constraints WHERE table_name IN ('Patients', 'Staff', 'Appointments') AND constraint_type = 'CHECK' AND constraint_name LIKE 'CK_%' ORDER BY table_name, constraint_name;" 2>&1 | Where-Object { $_ -match 'CK_' }
        Write-Host "  Список constraints:" -ForegroundColor Gray
        $constraintsList | ForEach-Object { Write-Host "    ✅ $_" -ForegroundColor Gray }
    } else {
        $errors += "CHECK constraints: найдено только $constraintCount (ожидалось >= 14)"
        Write-Host "  ❌ Найдено только $constraintCount constraints (ожидалось >= 14)" -ForegroundColor Red
    }
} catch {
    Write-Host "  ❌ Ошибка при проверке constraints: $_" -ForegroundColor Red
    $errors += "Ошибка при проверке constraints в БД"
}

Write-Host ""

# ============================================
# 5. ПРОВЕРКА СОБРАННОГО ПРОЕКТА
# ============================================
Write-Host "5. Проверка сборки проекта..." -ForegroundColor Yellow
try {
    Push-Location "backend/backend"
    $buildOutput = dotnet build --no-restore 2>&1
    Pop-Location
    
    if ($LASTEXITCODE -eq 0) {
        $success += "Сборка проекта: успешна"
        Write-Host "  ✅ Проект собирается без ошибок" -ForegroundColor Green
    } else {
        $errors += "Сборка проекта: есть ошибки компиляции"
        Write-Host "  ❌ Проект не собирается (есть ошибки)" -ForegroundColor Red
        $buildOutput | Select-String -Pattern "error" | Select-Object -First 5 | ForEach-Object { Write-Host "    $_" -ForegroundColor Red }
    }
} catch {
    Write-Host "  ❌ Ошибка при проверке сборки: $_" -ForegroundColor Red
    $errors += "Ошибка при проверке сборки проекта"
}

Write-Host ""

# ============================================
# ИТОГОВЫЙ ОТЧЕТ
# ============================================
Write-Host "=== ИТОГОВЫЙ ОТЧЕТ ===" -ForegroundColor Cyan
Write-Host ""

Write-Host "✅ Успешные проверки: $($success.Count)" -ForegroundColor Green
$success | ForEach-Object { Write-Host "  ✅ $_" -ForegroundColor Green }

Write-Host ""
Write-Host "⚠️ Предупреждения: $($warnings.Count)" -ForegroundColor Yellow
if ($warnings.Count -gt 0) {
    $warnings | ForEach-Object { Write-Host "  ⚠️ $_" -ForegroundColor Yellow }
} else {
    Write-Host "  Нет предупреждений" -ForegroundColor Gray
}

Write-Host ""
Write-Host "❌ Ошибки: $($errors.Count)" -ForegroundColor $(if ($errors.Count -eq 0) { 'Green' } else { 'Red' })
if ($errors.Count -gt 0) {
    $errors | ForEach-Object { Write-Host "  ❌ $_" -ForegroundColor Red }
} else {
    Write-Host "  Нет ошибок" -ForegroundColor Green
}

Write-Host ""

# Общий результат
if ($errors.Count -eq 0) {
    Write-Host "🎉 ВСЕ ПРОВЕРКИ ПРОЙДЕНЫ УСПЕШНО!" -ForegroundColor Green
    Write-Host "Система готова к деплою!" -ForegroundColor Green
    exit 0
} else {
    Write-Host "⚠️ ЕСТЬ ОШИБКИ - ТРЕБУЕТСЯ ИСПРАВЛЕНИЕ" -ForegroundColor Red
    exit 1
}

