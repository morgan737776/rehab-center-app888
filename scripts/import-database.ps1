# Скрипт для импорта базы данных с правильной обработкой кодировки UTF-8
# Использование: .\scripts\import-database.ps1 [-BackupFile "путь"] [-BackupPath "путь"]

param(
    [Parameter(Mandatory=$false)]
    [string]$BackupPath = ".\backups",
    
    [Parameter(Mandatory=$false)]
    [string]$BackupFile = ""
)

$ErrorActionPreference = "Stop"

Write-Host "=========================================" -ForegroundColor Cyan
Write-Host "  Импорт базы данных RehabCenter" -ForegroundColor Cyan
Write-Host "=========================================" -ForegroundColor Cyan
Write-Host ""

# Проверка Docker
Write-Host "[1/7] Проверка Docker..." -ForegroundColor Yellow
if (-not (Get-Command docker -ErrorAction SilentlyContinue)) {
    Write-Host "❌ Docker не установлен!" -ForegroundColor Red
    exit 1
}
Write-Host "✅ Docker доступен" -ForegroundColor Green

# Проверка контейнера БД
Write-Host "[2/7] Проверка контейнера БД..." -ForegroundColor Yellow
$dbContainer = docker ps --filter "name=rehabcenter-db" --format "{{.Names}}" | Select-Object -First 1
if (-not $dbContainer) {
    Write-Host "❌ Контейнер БД не запущен!" -ForegroundColor Red
    Write-Host "  Запустите: docker-compose up -d db" -ForegroundColor White
    Write-Host "  Подождите 30 секунд и попробуйте снова" -ForegroundColor White
    exit 1
}
Write-Host "✅ Контейнер БД найден: $dbContainer" -ForegroundColor Green

# Ожидание готовности БД
Write-Host "[3/7] Ожидание готовности БД..." -ForegroundColor Yellow
$maxAttempts = 30
$attempt = 0
$dbReady = $false

while ($attempt -lt $maxAttempts -and -not $dbReady) {
    $result = docker exec rehabcenter-db pg_isready -U postgres 2>&1
    if ($LASTEXITCODE -eq 0) {
        $dbReady = $true
        Write-Host "✅ БД готова" -ForegroundColor Green
    } else {
        $attempt++
        Start-Sleep -Seconds 2
        Write-Host "." -NoNewline -ForegroundColor Gray
    }
}

if (-not $dbReady) {
    Write-Host "`n❌ БД не готова после ожидания" -ForegroundColor Red
    exit 1
}

# Поиск файла бэкапа
Write-Host "[4/7] Поиск файла бэкапа..." -ForegroundColor Yellow

# Проверка на tar.gz архив
if ([string]::IsNullOrEmpty($BackupFile)) {
    # Ищем .tar.gz файлы
    $tarFiles = Get-ChildItem -Path $BackupPath -Filter "rehabcenter_backup_*.tar.gz" -ErrorAction SilentlyContinue | Sort-Object LastWriteTime -Descending
    if ($tarFiles.Count -gt 0) {
        $BackupFile = $tarFiles[0].FullName
        Write-Host "✅ Найден архив: $(Split-Path $BackupFile -Leaf)" -ForegroundColor Green
    } else {
        # Ищем .sql файлы
        $sqlFiles = Get-ChildItem -Path $BackupPath -Filter "rehabcenter_backup_*.sql" -ErrorAction SilentlyContinue | Sort-Object LastWriteTime -Descending
        if ($sqlFiles.Count -eq 0) {
            Write-Host "❌ Файлы бэкапа не найдены в: $BackupPath" -ForegroundColor Red
            Write-Host "  Создайте бэкап с помощью: .\scripts\export-database.ps1" -ForegroundColor Yellow
            exit 1
        }
        $BackupFile = $sqlFiles[0].FullName
        Write-Host "✅ Найден SQL файл: $(Split-Path $BackupFile -Leaf)" -ForegroundColor Green
    }
} else {
    if (-not (Test-Path $BackupFile)) {
        Write-Host "❌ Файл бэкапа не найден: $BackupFile" -ForegroundColor Red
        exit 1
    }
    Write-Host "✅ Используется файл: $(Split-Path $BackupFile -Leaf)" -ForegroundColor Green
}

# Обработка tar.gz архива
$sqlFile = $BackupFile
if ($BackupFile.EndsWith(".tar.gz")) {
    Write-Host "[5/7] Распаковка архива..." -ForegroundColor Yellow
    $tempDir = Join-Path $env:TEMP "restore_$(Get-Date -Format 'yyyyMMdd_HHmmss')"
    New-Item -ItemType Directory -Path $tempDir -Force | Out-Null
    
    try {
        # Копируем архив в контейнер
        docker cp $BackupFile rehabcenter-db:/tmp/backup.tar.gz
        
        # Распаковываем в контейнере
        docker exec rehabcenter-db sh -c "cd /tmp && tar -xzf backup.tar.gz && find . -name 'database.sql' -o -name '*.sql' | head -1" | Out-Null
        
        # Извлекаем SQL файл
        $sqlFileName = docker exec rehabcenter-db sh -c "cd /tmp && tar -tzf backup.tar.gz | grep -E 'database\.sql$|\.sql$' | head -1"
        if ($sqlFileName) {
            docker exec rehabcenter-db sh -c "cd /tmp && tar -xzf backup.tar.gz '$sqlFileName' && cat '$sqlFileName'" | Out-File -FilePath (Join-Path $tempDir "database.sql") -Encoding UTF8
            $sqlFile = Join-Path $tempDir "database.sql"
            Write-Host "✅ Архив распакован" -ForegroundColor Green
        } else {
            throw "SQL файл не найден в архиве"
        }
    } catch {
        Write-Host "❌ Ошибка при распаковке: $_" -ForegroundColor Red
        Remove-Item -Path $tempDir -Recurse -Force -ErrorAction SilentlyContinue
        exit 1
    }
}

# Подтверждение
Write-Host "[6/7] Подтверждение импорта..." -ForegroundColor Yellow
Write-Host "`n⚠️ ВНИМАНИЕ: Это удалит все существующие данные!" -ForegroundColor Red
$confirm = Read-Host "Продолжить? (Y/N)"
if ($confirm -ne "Y" -and $confirm -ne "y") {
    Write-Host "Отменено" -ForegroundColor Yellow
    if (Test-Path $tempDir) {
        Remove-Item -Path $tempDir -Recurse -Force -ErrorAction SilentlyContinue
    }
    exit 0
}

# Остановка API для освобождения соединений
Write-Host "[7/7] Импорт базы данных..." -ForegroundColor Yellow
Write-Host "  Остановка API..." -ForegroundColor Gray
docker-compose stop api 2>&1 | Out-Null
Start-Sleep -Seconds 2

try {
    # Завершение всех активных соединений
    Write-Host "  Завершение активных соединений..." -ForegroundColor Gray
    docker exec -i rehabcenter-db psql -U postgres -c @"
SELECT pg_terminate_backend(pg_stat_activity.pid) 
FROM pg_stat_activity 
WHERE pg_stat_activity.datname = 'rehabcenter' 
  AND pid <> pg_backend_pid();
"@ 2>&1 | Out-Null
    
    # Удаление и пересоздание БД с правильной кодировкой
    Write-Host "  Пересоздание БД с кодировкой UTF-8..." -ForegroundColor Gray
    docker exec -i rehabcenter-db psql -U postgres -c "DROP DATABASE IF EXISTS rehabcenter;" 2>&1 | Out-Null
    docker exec -i rehabcenter-db psql -U postgres -c "CREATE DATABASE rehabcenter WITH ENCODING 'UTF8' TEMPLATE template0;" 2>&1 | Out-Null
    
    if ($LASTEXITCODE -ne 0) {
        throw "Не удалось создать БД"
    }
    
    # Импорт данных с правильной кодировкой
    Write-Host "  Импорт данных..." -ForegroundColor Gray
    $env:PGCLIENTENCODING = 'UTF8'
    
    # Используем Get-Content с явной кодировкой UTF-8
    $content = Get-Content $sqlFile -Encoding UTF8 -Raw
    $content | docker exec -i -e PGCLIENTENCODING=UTF8 rehabcenter-db psql -U postgres -d rehabcenter 2>&1 | Out-Null
    
    if ($LASTEXITCODE -eq 0) {
        Write-Host "✅ БД rehabcenter импортирована" -ForegroundColor Green
        
        # Проверка кодировки
        $encoding = docker exec -i rehabcenter-db psql -U postgres -d rehabcenter -t -c "SHOW server_encoding;"
        Write-Host "  Кодировка БД: $($encoding.Trim())" -ForegroundColor Gray
        
        # Проверка данных
        $patientCount = docker exec -i rehabcenter-db psql -U postgres -d rehabcenter -t -c "SELECT COUNT(*) FROM \"Patients\" WHERE NOT \"IsDeleted\";"
        Write-Host "  Пациентов восстановлено: $($patientCount.Trim())" -ForegroundColor Gray
    } else {
        throw "Ошибка при импорте (код: $LASTEXITCODE)"
    }
    
} catch {
    Write-Host "❌ Ошибка: $_" -ForegroundColor Red
    Write-Host "  Попробуйте восстановить вручную или проверьте логи" -ForegroundColor Yellow
    exit 1
} finally {
    # Очистка временных файлов
    if (Test-Path $tempDir) {
        Remove-Item -Path $tempDir -Recurse -Force -ErrorAction SilentlyContinue
    }
    
    # Запуск API
    Write-Host "  Запуск API..." -ForegroundColor Gray
    docker-compose start api 2>&1 | Out-Null
}

Write-Host ""
Write-Host "=========================================" -ForegroundColor Green
Write-Host "  ✅ Импорт завершен!" -ForegroundColor Green
Write-Host "=========================================" -ForegroundColor Green
Write-Host ""
Write-Host "Рекомендации:" -ForegroundColor Yellow
Write-Host "  1. Очистите кэш Redis: docker-compose exec redis redis-cli FLUSHALL" -ForegroundColor White
Write-Host "  2. Перезапустите API: docker-compose restart api" -ForegroundColor White
Write-Host "  3. Проверьте данные через веб-интерфейс" -ForegroundColor White
