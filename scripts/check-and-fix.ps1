# Скрипт для проверки и автоматического исправления проблем при установке
# Использование: .\scripts\check-and-fix.ps1

$ErrorActionPreference = "Continue"

Write-Host "=========================================" -ForegroundColor Cyan
Write-Host "  Проверка и исправление проблем" -ForegroundColor Cyan
Write-Host "=========================================" -ForegroundColor Cyan
Write-Host ""

$issuesFound = 0
$issuesFixed = 0

# 1. Проверка Docker
Write-Host "[1/6] Проверка Docker..." -ForegroundColor Yellow
if (-not (Get-Command docker -ErrorAction SilentlyContinue)) {
    Write-Host "❌ Docker не установлен!" -ForegroundColor Red
    $issuesFound++
    Write-Host "  Решение: Установите Docker Desktop" -ForegroundColor Yellow
} else {
    Write-Host "✅ Docker доступен" -ForegroundColor Green
}

# 2. Проверка docker-compose.yml
Write-Host "[2/6] Проверка docker-compose.yml..." -ForegroundColor Yellow
if (Test-Path "docker-compose.yml") {
    $content = Get-Content "docker-compose.yml" -Raw
    if ($content -match 'context:\s*\./backend/backend' -and $content -match 'context:\s*\./frontend/frontend') {
        Write-Host "✅ Пути в docker-compose.yml правильные" -ForegroundColor Green
    } else {
        Write-Host "⚠️ Возможны проблемы с путями в docker-compose.yml" -ForegroundColor Yellow
        $issuesFound++
    }
} else {
    Write-Host "❌ docker-compose.yml не найден!" -ForegroundColor Red
    $issuesFound++
}

# 3. Проверка контейнеров
Write-Host "[3/6] Проверка контейнеров..." -ForegroundColor Yellow
$dbContainer = docker ps -a --filter "name=rehabcenter-db" --format "{{.Names}}" | Select-Object -First 1
if ($dbContainer) {
    $dbStatus = docker ps --filter "name=rehabcenter-db" --format "{{.Status}}" | Select-Object -First 1
    if ($dbStatus) {
        Write-Host "✅ Контейнер БД запущен: $dbStatus" -ForegroundColor Green
        
        # Проверка кодировки БД
        try {
            $encoding = docker exec -i rehabcenter-db psql -U postgres -d rehabcenter -t -c "SHOW server_encoding;" 2>&1
            if ($encoding -match "UTF8") {
                Write-Host "✅ Кодировка БД: UTF8" -ForegroundColor Green
            } else {
                Write-Host "⚠️ Кодировка БД: $($encoding.Trim()) (должна быть UTF8)" -ForegroundColor Yellow
                $issuesFound++
                Write-Host "  Решение: Пересоздайте БД с кодировкой UTF8" -ForegroundColor Yellow
            }
        } catch {
            Write-Host "⚠️ Не удалось проверить кодировку БД" -ForegroundColor Yellow
        }
    } else {
        Write-Host "⚠️ Контейнер БД существует, но не запущен" -ForegroundColor Yellow
        Write-Host "  Решение: docker-compose up -d db" -ForegroundColor White
        $issuesFound++
    }
} else {
    Write-Host "⚠️ Контейнер БД не найден" -ForegroundColor Yellow
    Write-Host "  Решение: docker-compose up -d" -ForegroundColor White
    $issuesFound++
}

# 4. Проверка API
Write-Host "[4/6] Проверка API..." -ForegroundColor Yellow
$apiContainer = docker ps --filter "name=rehabcenter-api" --format "{{.Names}}" | Select-Object -First 1
if ($apiContainer) {
    Write-Host "✅ Контейнер API запущен" -ForegroundColor Green
    
    # Проверка доступности API
    try {
        $response = Invoke-WebRequest -Uri "http://localhost:5000/health" -TimeoutSec 5 -UseBasicParsing -ErrorAction SilentlyContinue
        if ($response.StatusCode -eq 200) {
            Write-Host "✅ API доступен" -ForegroundColor Green
        }
    } catch {
        Write-Host "⚠️ API не отвечает (возможно, еще запускается)" -ForegroundColor Yellow
    }
} else {
    Write-Host "⚠️ Контейнер API не запущен" -ForegroundColor Yellow
    $issuesFound++
}

# 5. Проверка Redis
Write-Host "[5/6] Проверка Redis..." -ForegroundColor Yellow
$redisContainer = docker ps --filter "name=rehabcenter-redis" --format "{{.Names}}" | Select-Object -First 1
if ($redisContainer) {
    Write-Host "✅ Контейнер Redis запущен" -ForegroundColor Green
} else {
    Write-Host "⚠️ Контейнер Redis не запущен" -ForegroundColor Yellow
    $issuesFound++
}

# 6. Проверка данных в БД
Write-Host "[6/6] Проверка данных в БД..." -ForegroundColor Yellow
if ($dbContainer -and $dbStatus) {
    try {
        $patientCount = docker exec -i rehabcenter-db psql -U postgres -d rehabcenter -t -c "SELECT COUNT(*) FROM \"Patients\" WHERE NOT \"IsDeleted\";" 2>&1
        $userCount = docker exec -i rehabcenter-db psql -U postgres -d rehabcenter -t -c "SELECT COUNT(*) FROM \"AspNetUsers\" WHERE \"IsActive\" = true;" 2>&1
        
        if ($patientCount -match "^\s*(\d+)\s*$") {
            $count = [int]$Matches[1]
            if ($count -gt 0) {
                Write-Host "✅ Пациентов в БД: $count" -ForegroundColor Green
            } else {
                Write-Host "⚠️ Пациентов в БД нет" -ForegroundColor Yellow
                Write-Host "  Решение: Используйте TestDataSeeder или восстановите из бэкапа" -ForegroundColor White
                $issuesFound++
            }
        }
        
        if ($userCount -match "^\s*(\d+)\s*$") {
            $count = [int]$Matches[1]
            if ($count -gt 0) {
                Write-Host "✅ Пользователей в БД: $count" -ForegroundColor Green
            } else {
                Write-Host "⚠️ Пользователей в БД нет" -ForegroundColor Yellow
                Write-Host "  Решение: Перезапустите API для создания пользователей по умолчанию" -ForegroundColor White
                $issuesFound++
            }
        }
    } catch {
        Write-Host "⚠️ Не удалось проверить данные в БД" -ForegroundColor Yellow
    }
}

# Итоги
Write-Host ""
Write-Host "=========================================" -ForegroundColor Cyan
if ($issuesFound -eq 0) {
    Write-Host "  ✅ Проблем не обнаружено!" -ForegroundColor Green
} else {
    Write-Host "  ⚠️ Найдено проблем: $issuesFound" -ForegroundColor Yellow
    Write-Host "  Исправлено: $issuesFixed" -ForegroundColor $(if ($issuesFixed -gt 0) { "Green" } else { "Gray" })
}
Write-Host "=========================================" -ForegroundColor Cyan
Write-Host ""
Write-Host "Рекомендации:" -ForegroundColor Yellow
Write-Host "  1. Убедитесь, что все контейнеры запущены: docker-compose ps" -ForegroundColor White
Write-Host "  2. Проверьте логи: docker-compose logs api" -ForegroundColor White
Write-Host "  3. При проблемах с кодировкой используйте: .\scripts\import-database.ps1" -ForegroundColor White

