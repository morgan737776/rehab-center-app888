# Скрипт для создания резервной копии базы данных с правильной кодировкой UTF-8
# Использование: .\scripts\export-database.ps1 [-BackupPath "путь"] [-IncludeN8n]

param(
    [Parameter(Mandatory=$false)]
    [string]$BackupPath = ".\backups",
    
    [Parameter(Mandatory=$false)]
    [switch]$IncludeN8n = $false
)

$ErrorActionPreference = "Stop"

Write-Host "=========================================" -ForegroundColor Cyan
Write-Host "  Создание резервной копии БД RehabCenter" -ForegroundColor Cyan
Write-Host "=========================================" -ForegroundColor Cyan
Write-Host ""

# Проверка Docker
Write-Host "[1/6] Проверка Docker..." -ForegroundColor Yellow
if (-not (Get-Command docker -ErrorAction SilentlyContinue)) {
    Write-Host "❌ Docker не установлен!" -ForegroundColor Red
    exit 1
}
Write-Host "✅ Docker доступен" -ForegroundColor Green

# Проверка контейнера БД
Write-Host "[2/6] Проверка контейнера БД..." -ForegroundColor Yellow
$dbContainer = docker ps --filter "name=rehabcenter-db" --format "{{.Names}}" | Select-Object -First 1
if (-not $dbContainer) {
    Write-Host "❌ Контейнер БД не запущен!" -ForegroundColor Red
    Write-Host "  Запустите: docker-compose up -d db" -ForegroundColor White
    exit 1
}
Write-Host "✅ Контейнер БД найден: $dbContainer" -ForegroundColor Green

# Ожидание готовности БД
Write-Host "[3/6] Ожидание готовности БД..." -ForegroundColor Yellow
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

# Создание директории для бэкапов
Write-Host "[4/6] Создание директории для бэкапов..." -ForegroundColor Yellow
if (-not (Test-Path $BackupPath)) {
    New-Item -ItemType Directory -Path $BackupPath -Force | Out-Null
    Write-Host "✅ Директория создана: $BackupPath" -ForegroundColor Green
} else {
    Write-Host "✅ Директория существует: $BackupPath" -ForegroundColor Green
}

# Генерация имени файла
$timestamp = Get-Date -Format 'yyyyMMdd_HHmmss'
$backupFile = Join-Path $BackupPath "rehabcenter_backup_$timestamp.sql"
$backupTarFile = Join-Path $BackupPath "rehabcenter_backup_$timestamp.tar.gz"

# Создание бэкапа основной БД
Write-Host "[5/6] Создание резервной копии основной БД..." -ForegroundColor Yellow
Write-Host "  Файл: $(Split-Path $backupFile -Leaf)" -ForegroundColor Gray

try {
    # Устанавливаем кодировку UTF-8 для клиента
    $env:PGCLIENTENCODING = 'UTF8'
    
    # Создаем бэкап с явным указанием кодировки
    docker exec -e PGCLIENTENCODING=UTF8 rehabcenter-db pg_dump `
        -U postgres `
        -d rehabcenter `
        --encoding=UTF8 `
        --no-owner `
        --no-privileges `
        --clean `
        --if-exists | Out-File -FilePath $backupFile -Encoding UTF8
    
    if ($LASTEXITCODE -eq 0) {
        $fileSize = (Get-Item $backupFile).Length / 1MB
        Write-Host "✅ Бэкап создан: $([math]::Round($fileSize, 2)) MB" -ForegroundColor Green
    } else {
        throw "Ошибка при создании бэкапа (код: $LASTEXITCODE)"
    }
} catch {
    Write-Host "❌ Ошибка при создании бэкапа: $_" -ForegroundColor Red
    exit 1
}

# Создание бэкапа n8n (если требуется)
if ($IncludeN8n) {
    Write-Host "[6/6] Создание резервной копии БД n8n..." -ForegroundColor Yellow
    $n8nBackupFile = Join-Path $BackupPath "n8n_backup_$timestamp.sql"
    
    try {
        docker exec -e PGCLIENTENCODING=UTF8 rehabcenter-db pg_dump `
            -U postgres `
            -d n8n `
            --encoding=UTF8 `
            --no-owner `
            --no-privileges `
            --clean `
            --if-exists | Out-File -FilePath $n8nBackupFile -Encoding UTF8
        
        if ($LASTEXITCODE -eq 0) {
            Write-Host "✅ Бэкап n8n создан" -ForegroundColor Green
        }
    } catch {
        Write-Host "⚠️ Не удалось создать бэкап n8n: $_" -ForegroundColor Yellow
    }
} else {
    Write-Host "[6/6] Пропуск бэкапа n8n (используйте -IncludeN8n для включения)" -ForegroundColor Gray
}

# Создание папки с бэкапом и архива tar.gz
Write-Host "`nСоздание папки с бэкапом..." -ForegroundColor Yellow
$backupFolder = Join-Path $BackupPath "backup_$timestamp"
New-Item -ItemType Directory -Path $backupFolder -Force | Out-Null

try {
    # Копируем SQL файлы в папку
    Copy-Item $backupFile -Destination (Join-Path $backupFolder "database.sql") -Force
    
    if ($IncludeN8n -and (Test-Path $n8nBackupFile)) {
        Copy-Item $n8nBackupFile -Destination (Join-Path $backupFolder "n8n_database.sql") -Force
    }
    
    # Копируем файлы uploads из Docker контейнера
    Write-Host "  Копирование файлов uploads..." -ForegroundColor Gray
    $uploadsDest = Join-Path $backupFolder "uploads"
    $apiContainer = docker ps --filter "name=rehabcenter-api" --format "{{.Names}}" | Select-Object -First 1
    if ($apiContainer) {
        try {
            # Копируем uploads из контейнера
            $tempUploads = Join-Path $env:TEMP "uploads_temp_$timestamp"
            docker cp "${apiContainer}:/app/uploads" $tempUploads 2>&1 | Out-Null
            if (Test-Path $tempUploads) {
                Move-Item -Path $tempUploads -Destination $uploadsDest -Force
                $uploadsCount = (Get-ChildItem -Path $uploadsDest -Recurse -File -ErrorAction SilentlyContinue).Count
                if ($uploadsCount -gt 0) {
                    Write-Host "  ✅ Скопировано файлов uploads из контейнера: $uploadsCount" -ForegroundColor Green
                } else {
                    Remove-Item -Path $uploadsDest -Recurse -Force -ErrorAction SilentlyContinue
                }
            }
        } catch {
            Write-Host "  ⚠️ Не удалось скопировать uploads из контейнера: $_" -ForegroundColor Yellow
        }
    } else {
        # Пробуем скопировать из локальной папки, если контейнер не запущен
        $localUploads = if (Test-Path ".\uploads") { ".\uploads" } elseif (Test-Path "./uploads") { "./uploads" } else { $null }
        if ($localUploads -and (Test-Path $localUploads)) {
            Copy-Item -Path $localUploads -Destination $uploadsDest -Recurse -Force -ErrorAction SilentlyContinue
            $uploadsCount = (Get-ChildItem -Path $uploadsDest -Recurse -File -ErrorAction SilentlyContinue).Count
            if ($uploadsCount -gt 0) {
                Write-Host "  ✅ Скопировано файлов uploads из локальной папки: $uploadsCount" -ForegroundColor Green
            }
        }
    }
    
    Write-Host "✅ Папка с бэкапом создана: $(Split-Path $backupFolder -Leaf)" -ForegroundColor Green
    
    # Создаем tar.gz архив для удобства
    Write-Host "`nСоздание архива tar.gz..." -ForegroundColor Yellow
    if (Get-Command tar -ErrorAction SilentlyContinue) {
        Push-Location $BackupPath
        tar -czf $backupTarFile "backup_$timestamp" 2>&1 | Out-Null
        Pop-Location
        
        if (Test-Path $backupTarFile) {
            $archiveSize = (Get-Item $backupTarFile).Length / 1MB
            Write-Host "✅ Архив создан: $([math]::Round($archiveSize, 2)) MB" -ForegroundColor Green
        }
    } else {
        Write-Host "⚠️ tar не доступен, архив не создан" -ForegroundColor Yellow
    }
} catch {
    Write-Host "⚠️ Ошибка при создании папки/архива: $_" -ForegroundColor Yellow
}

Write-Host ""
Write-Host "=========================================" -ForegroundColor Green
Write-Host "  ✅ Резервная копия создана!" -ForegroundColor Green
Write-Host "=========================================" -ForegroundColor Green
Write-Host ""
Write-Host "Файлы:" -ForegroundColor Cyan
Write-Host "  SQL: $backupFile" -ForegroundColor White
if (Test-Path $backupTarFile) {
    Write-Host "  Архив: $backupTarFile" -ForegroundColor White
}
Write-Host ""
Write-Host "Для восстановления используйте:" -ForegroundColor Yellow
Write-Host "  .\scripts\import-database.ps1 -BackupFile `"$backupFile`"" -ForegroundColor White
