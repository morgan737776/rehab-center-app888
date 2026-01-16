# Скрипт для полного копирования всех данных из rechab 01 в rechab 03

param(
    [Parameter(Mandatory=$false)]
    [string]$SourcePath = "C:\rechab 02\rechab 01",
    
    [Parameter(Mandatory=$false)]
    [string]$TargetPath = "C:\rechab 02\rechab 03"
)

Write-Host "=========================================" -ForegroundColor Cyan
Write-Host "  Полное копирование данных" -ForegroundColor Cyan
Write-Host "=========================================" -ForegroundColor Cyan
Write-Host ""

# 1. Экспорт БД из rechab 01
Write-Host "[1/3] Экспорт базы данных из rechab 01..." -ForegroundColor Yellow
$backupPath = Join-Path $TargetPath "backups"
if (-not (Test-Path $backupPath)) {
    New-Item -ItemType Directory -Path $backupPath -Force | Out-Null
}

# Проверяем, запущен ли контейнер БД в rechab 01
Push-Location $SourcePath
$dbContainer = docker ps --filter "name=rehabcenter-db" --format "{{.Names}}" | Select-Object -First 1
Pop-Location

if ($dbContainer) {
    Write-Host "  Контейнер БД найден, создаем бэкап..." -ForegroundColor Cyan
    $timestamp = Get-Date -Format "yyyyMMdd_HHmmss"
    $backupFile = Join-Path $backupPath "rehabcenter_backup_$timestamp.sql"
    
    try {
        docker exec rehabcenter-db pg_dump -U postgres rehabcenter > $backupFile
        if ($LASTEXITCODE -eq 0) {
            $size = (Get-Item $backupFile).Length / 1MB
            Write-Host "  ✅ Бэкап создан: $([math]::Round($size, 2)) MB" -ForegroundColor Green
        }
    } catch {
        Write-Host "  ⚠️ Не удалось создать бэкап БД" -ForegroundColor Yellow
    }
} else {
    Write-Host "  ⚠️ Контейнер БД не запущен в rechab 01" -ForegroundColor Yellow
    Write-Host "  Запустите: cd `"$SourcePath`"; docker-compose up -d db" -ForegroundColor White
}

# 2. Копирование uploads
Write-Host "[2/3] Копирование загруженных файлов..." -ForegroundColor Yellow
$sourceUploads = Join-Path $SourcePath "uploads"
$targetUploads = Join-Path $TargetPath "uploads"

if (Test-Path $sourceUploads) {
    if (-not (Test-Path $targetUploads)) {
        New-Item -ItemType Directory -Path $targetUploads -Force | Out-Null
    }
    Copy-Item -Path "$sourceUploads\*" -Destination $targetUploads -Recurse -Force -ErrorAction SilentlyContinue
    Write-Host "  ✅ Файлы скопированы" -ForegroundColor Green
} else {
    Write-Host "  ⚠️ Папка uploads не найдена" -ForegroundColor Yellow
}

# 3. Копирование backups (если есть)
Write-Host "[3/3] Копирование существующих бэкапов..." -ForegroundColor Yellow
$sourceBackups = Join-Path $SourcePath "backups"
if (Test-Path $sourceBackups) {
    $backupFiles = Get-ChildItem -Path $sourceBackups -Filter "*.sql" -ErrorAction SilentlyContinue
    if ($backupFiles) {
        Copy-Item -Path "$sourceBackups\*.sql" -Destination $backupPath -Force -ErrorAction SilentlyContinue
        Write-Host "  ✅ Бэкапы скопированы" -ForegroundColor Green
    }
} else {
    Write-Host "  ⚠️ Папка backups не найдена" -ForegroundColor Yellow
}

Write-Host ""
Write-Host "=========================================" -ForegroundColor Green
Write-Host "  ✅ Копирование завершено!" -ForegroundColor Green
Write-Host "=========================================" -ForegroundColor Green
Write-Host ""
Write-Host "Следующие шаги:" -ForegroundColor Yellow
Write-Host "1. Установите приложение на новом ПК" -ForegroundColor White
Write-Host "2. Восстановите БД: .\scripts\import-database.ps1" -ForegroundColor White
Write-Host "3. Перезапустите сервисы: docker-compose restart" -ForegroundColor White


