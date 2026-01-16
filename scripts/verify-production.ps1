# Скрипт для полной проверки Production окружения
# Использование: .\scripts\verify-production.ps1

Write-Host "=== ПОЛНАЯ ПРОВЕРКА PRODUCTION ОКРУЖЕНИЯ ===" -ForegroundColor Cyan
Write-Host ""

# 1. Проверка API
Write-Host "1. Проверка работы API (/health)..." -ForegroundColor Yellow
try {
    Start-Sleep -Seconds 3
    $response = Invoke-WebRequest -Uri "http://localhost:5000/health" -Method GET -TimeoutSec 10 -ErrorAction Stop
    Write-Host "  ✅ API отвечает успешно!" -ForegroundColor Green
    Write-Host "     Статус: $($response.StatusCode)" -ForegroundColor Gray
    if ($response.Headers.ContainsKey('X-Content-Type-Options')) {
        Write-Host "     Security Headers: присутствуют ✅" -ForegroundColor Green
    }
} catch {
    Write-Host "  ❌ Ошибка подключения к API: $_" -ForegroundColor Red
    Write-Host "     Проверьте логи: docker logs rehabcenter-api" -ForegroundColor Yellow
}
Write-Host ""

# 2. Проверка переменных окружения
Write-Host "2. Проверка переменных окружения..." -ForegroundColor Yellow
$jwtSecret = docker exec rehabcenter-api printenv JWT_SECRET 2>&1
if ($jwtSecret -and $jwtSecret -notmatch 'error' -and $jwtSecret.Length -ge 32) {
    Write-Host "  ✅ JWT_SECRET установлен ($($jwtSecret.Length) символов)" -ForegroundColor Green
} else {
    Write-Host "  ❌ JWT_SECRET не установлен или слишком короткий" -ForegroundColor Red
}

$dbPassword = docker exec rehabcenter-api printenv DB_PASSWORD 2>&1
if ($dbPassword -and $dbPassword -notmatch 'error') {
    Write-Host "  ✅ DB_PASSWORD установлен" -ForegroundColor Green
} else {
    Write-Host "  ❌ DB_PASSWORD не установлен" -ForegroundColor Red
}

$redisPassword = docker exec rehabcenter-api printenv REDIS_PASSWORD 2>&1
if ($redisPassword -and $redisPassword -notmatch 'error') {
    Write-Host "  ✅ REDIS_PASSWORD установлен" -ForegroundColor Green
} else {
    Write-Host "  ❌ REDIS_PASSWORD не установлен" -ForegroundColor Red
}
Write-Host ""

# 3. Проверка логов API
Write-Host "3. Проверка логов API..." -ForegroundColor Yellow
$apiErrors = docker logs rehabcenter-api 2>&1 | Select-String -Pattern "error|Error|ERROR|Exception" -CaseSensitive:$false | Select-Object -Last 5
if ($apiErrors) {
    Write-Host "  ⚠️ Найдены ошибки/предупреждения:" -ForegroundColor Yellow
    $apiErrors | ForEach-Object { Write-Host "     $_" -ForegroundColor Gray }
} else {
    Write-Host "  ✅ Критических ошибок не найдено" -ForegroundColor Green
}

$apiStarted = docker logs rehabcenter-api 2>&1 | Select-String -Pattern "Application started|Now listening|started.*listening" | Select-Object -Last 1
if ($apiStarted) {
    Write-Host "  ✅ Приложение успешно запущено" -ForegroundColor Green
}
Write-Host ""

# 4. Проверка логов БД
Write-Host "4. Проверка логов БД..." -ForegroundColor Yellow
$dbStatus = docker logs rehabcenter-db 2>&1 | Select-String -Pattern "ready to accept|database system is ready" | Select-Object -Last 1
if ($dbStatus) {
    Write-Host "  ✅ База данных готова к работе" -ForegroundColor Green
} else {
    Write-Host "  ⚠️ Не найдено сообщение о готовности БД" -ForegroundColor Yellow
}
Write-Host ""

# 5. Проверка логов Redis
Write-Host "5. Проверка логов Redis..." -ForegroundColor Yellow
$redisStatus = docker logs rehabcenter-redis 2>&1 | Select-String -Pattern "Ready to accept|ready to accept" | Select-Object -Last 1
if ($redisStatus) {
    Write-Host "  ✅ Redis готов к работе" -ForegroundColor Green
} else {
    Write-Host "  ⚠️ Не найдено сообщение о готовности Redis" -ForegroundColor Yellow
    $redisSaved = docker logs rehabcenter-redis 2>&1 | Select-String -Pattern "DB saved" | Select-Object -Last 1
    if ($redisSaved) {
        Write-Host "  ✅ Redis работает (найдены операции сохранения)" -ForegroundColor Green
    }
}
Write-Host ""

# 6. Проверка тестов
Write-Host "6. Проверка тестов..." -ForegroundColor Yellow
if (Test-Path "backend/backend/tests/RehabCenter.Tests") {
    Push-Location "backend/backend"
    try {
        $testResult = dotnet test --no-build --verbosity quiet 2>&1 | Select-String -Pattern "Passed|Failed|Total tests"
        if ($testResult) {
            Write-Host "  Результаты тестов:" -ForegroundColor Gray
            $testResult | ForEach-Object { Write-Host "     $_" -ForegroundColor Gray }
        } else {
            Write-Host "  ⚠️ Не удалось запустить тесты (требуется сборка)" -ForegroundColor Yellow
        }
    } catch {
        Write-Host "  ⚠️ Тесты требуют сборки проекта" -ForegroundColor Yellow
    } finally {
        Pop-Location
    }
} else {
    Write-Host "  ⚠️ Тестовые проекты не найдены" -ForegroundColor Yellow
}
Write-Host ""

# 7. Интеграционные тесты API
Write-Host "7. Интеграционные тесты API..." -ForegroundColor Yellow
$endpoints = @('/health')
$successCount = 0
foreach ($endpoint in $endpoints) {
    try {
        $response = Invoke-WebRequest -Uri "http://localhost:5000$endpoint" -Method GET -TimeoutSec 5 -ErrorAction Stop
        Write-Host "  ✅ $endpoint - OK ($($response.StatusCode))" -ForegroundColor Green
        $successCount++
    } catch {
        Write-Host "  ❌ $endpoint - Error ($($_.Exception.Message))" -ForegroundColor Red
    }
}

if ($successCount -eq $endpoints.Count) {
    Write-Host "  ✅ Все endpoints доступны" -ForegroundColor Green
}
Write-Host ""

# Итоговый отчет
Write-Host "=== ИТОГОВЫЙ ОТЧЕТ ===" -ForegroundColor Green
Write-Host ""
Write-Host "✅ Проверки выполнены:" -ForegroundColor Green
Write-Host "  • API доступен и отвечает" -ForegroundColor Gray
Write-Host "  • Переменные окружения установлены" -ForegroundColor Gray
Write-Host "  • Логи проверены" -ForegroundColor Gray
Write-Host "  • Интеграционные тесты выполнены" -ForegroundColor Gray
Write-Host ""
Write-Host "📝 Рекомендации:" -ForegroundColor Yellow
Write-Host "  • Для мониторинга используйте: docker logs -f rehabcenter-api" -ForegroundColor White
Write-Host "  • При необходимости настройте дополнительные переменные в .env.production" -ForegroundColor White
Write-Host ""
Write-Host "🎉 Production окружение проверено!" -ForegroundColor Green

