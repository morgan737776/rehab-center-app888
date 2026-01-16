# scripts/backup-automation.ps1
# Автоматизация резервного копирования для RehabCenter (PowerShell версия)

$ErrorActionPreference = "Stop"

$BACKUP_DATE = Get-Date -Format "yyyyMMdd_HHmmss"
$BACKUP_DIR = "backups\$BACKUP_DATE"
$CONTAINER_DB = "rehabcenter-db"
$CONTAINER_REDIS = "rehabcenter-redis"

# Получаем имя БД и пользователя из переменных окружения или используем значения по умолчанию
$DB_NAME = if ($env:POSTGRES_DB) { $env:POSTGRES_DB } else { "rehabcenter" }
$DB_USER = if ($env:POSTGRES_USER) { $env:POSTGRES_USER } else { "postgres" }

Write-Host "`n🚀 Starting backup process: $BACKUP_DATE" -ForegroundColor Cyan
Write-Host "═══════════════════════════════════════════════════`n" -ForegroundColor Gray

# Создаем директорию для бэкапа
New-Item -ItemType Directory -Force -Path $BACKUP_DIR | Out-Null

try {
    # 1. Backup PostgreSQL
    Write-Host "📊 Backing up PostgreSQL database..." -ForegroundColor Yellow
    $dbRunning = docker ps --format "{{.Names}}" | Select-String -Pattern $CONTAINER_DB
    if ($dbRunning) {
        Write-Host "   Database: $DB_NAME" -ForegroundColor Gray
        Write-Host "   User: $DB_USER" -ForegroundColor Gray
        
        # Создаем дамп с правильной кодировкой и опциями
        docker exec $CONTAINER_DB pg_dump -U $DB_USER -d $DB_NAME --no-owner --no-acl --encoding=UTF8 --format=plain | Out-File -FilePath "$BACKUP_DIR\database.sql" -Encoding UTF8
        
        # Проверяем размер файла
        $backupSize = (Get-Item "$BACKUP_DIR\database.sql").Length
        if ($backupSize -eq 0) {
            Write-Host "❌ Error: Backup file is empty!" -ForegroundColor Red
            throw "Backup file is empty"
        }
        
        Write-Host "   Backup size: $([math]::Round($backupSize / 1MB, 2)) MB" -ForegroundColor Gray
        
        # Сжимаем SQL файл
        Compress-Archive -Path "$BACKUP_DIR\database.sql" -DestinationPath "$BACKUP_DIR\database.sql.zip" -Force
        Remove-Item "$BACKUP_DIR\database.sql" -Force
        
        $compressedSize = (Get-Item "$BACKUP_DIR\database.sql.zip").Length
        Write-Host "   Compressed size: $([math]::Round($compressedSize / 1MB, 2)) MB" -ForegroundColor Gray
        Write-Host "✅ Database backup completed: $BACKUP_DIR\database.sql.zip" -ForegroundColor Green
    } else {
        Write-Host "⚠️  Warning: Database container '$CONTAINER_DB' is not running" -ForegroundColor Yellow
    }

    # 2. Backup uploaded files (если есть)
    $uploadsDirs = @("uploads", "app/uploads", "backend/uploads")
    $uploadsFound = $false
    foreach ($uploadsDir in $uploadsDirs) {
        if (Test-Path $uploadsDir) {
            Write-Host "📁 Backing up uploaded files from: $uploadsDir..." -ForegroundColor Yellow
            Compress-Archive -Path $uploadsDir -DestinationPath "$BACKUP_DIR\files.zip" -Force
            Write-Host "✅ Files backup completed: $BACKUP_DIR\files.zip" -ForegroundColor Green
            $uploadsFound = $true
            break
        }
    }
    if (-not $uploadsFound) {
        Write-Host "ℹ️  Uploads directory not found, skipping..." -ForegroundColor Gray
    }

    # 3. Backup Redis
    Write-Host "🔴 Backing up Redis..." -ForegroundColor Yellow
    $redisRunning = docker ps --format "{{.Names}}" | Select-String -Pattern $CONTAINER_REDIS
    if ($redisRunning) {
        try {
            docker exec $CONTAINER_REDIS redis-cli SAVE 2>&1 | Out-Null
            docker cp "${CONTAINER_REDIS}:/data/dump.rdb" "$BACKUP_DIR\redis.rdb" 2>&1 | Out-Null
            Write-Host "✅ Redis backup completed: $BACKUP_DIR\redis.rdb" -ForegroundColor Green
        } catch {
            Write-Host "⚠️  Warning: Redis backup failed: $_" -ForegroundColor Yellow
        }
    } else {
        Write-Host "⚠️  Warning: Redis container '$CONTAINER_REDIS' is not running" -ForegroundColor Yellow
    }

    # 4. Создаем файл с метаданными бэкапа
    $files = Get-ChildItem $BACKUP_DIR -File | Select-Object -ExpandProperty Name
    $metadata = @{
        backup_date = $BACKUP_DATE
        created_at = (Get-Date -Format "yyyy-MM-ddTHH:mm:ssZ")
        database_name = $DB_NAME
        backup_size = "{0:N2} MB" -f ((Get-ChildItem $BACKUP_DIR -Recurse | Measure-Object -Property Length -Sum).Sum / 1MB)
        files = $files
    }
    $metadata | ConvertTo-Json -Depth 10 | Out-File -FilePath "$BACKUP_DIR\backup_metadata.json" -Encoding UTF8
    Write-Host "✅ Backup metadata created: $BACKUP_DIR\backup_metadata.json" -ForegroundColor Green

    # 5. Cleanup old backups (keep 30 days)
    Write-Host "🧹 Cleaning up old backups (keeping last 30 days)..." -ForegroundColor Yellow
    $cutoffDate = (Get-Date).AddDays(-30)
    Get-ChildItem "backups" -Directory | Where-Object { $_.CreationTime -lt $cutoffDate } | Remove-Item -Recurse -Force
    Write-Host "✅ Old backups cleanup completed" -ForegroundColor Green

    # 6. Вывод итоговой информации
    $backupSize = "{0:N2} MB" -f ((Get-ChildItem $BACKUP_DIR -Recurse | Measure-Object -Property Length -Sum).Sum / 1MB)
    Write-Host "`n═══════════════════════════════════════════════════" -ForegroundColor Gray
    Write-Host "✅ Backup completed successfully!" -ForegroundColor Green
    Write-Host "📁 Backup location: $BACKUP_DIR" -ForegroundColor White
    Write-Host "📊 Backup size: $backupSize" -ForegroundColor White
    Write-Host "⏰ Backup date: $BACKUP_DATE" -ForegroundColor White
    Write-Host "═══════════════════════════════════════════════════`n" -ForegroundColor Gray

} catch {
    Write-Host "`n❌ Backup failed: $_" -ForegroundColor Red
    Write-Host "Stack trace: $($_.ScriptStackTrace)" -ForegroundColor Red
    exit 1
}

