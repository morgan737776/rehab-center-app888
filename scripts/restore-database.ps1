# Скрипт для восстановления базы данных из резервной копии

param(
    [Parameter(Mandatory=$true)]
    [string]$BackupPath,
    
    [string]$DatabaseName = "rehabcenter",
    [string]$ContainerName = "rehabcenter-db",
    [string]$DbUser = "postgres",
    [string]$DbPassword = "postgres"
)

$ErrorActionPreference = "Stop"

Write-Host "========================================" -ForegroundColor Cyan
Write-Host "Восстановление базы данных" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host ""

# Проверка существования файла
if (-not (Test-Path $BackupPath)) {
    Write-Host "❌ Файл резервной копии не найден: $BackupPath" -ForegroundColor Red
    exit 1
}

# Проверка запуска контейнера
$container = docker ps --filter "name=$ContainerName" --format "{{.Names}}"
if ($container -ne $ContainerName) {
    Write-Host "❌ Контейнер БД не запущен: $ContainerName" -ForegroundColor Red
    Write-Host "Запустите контейнеры: docker-compose up -d" -ForegroundColor Yellow
    exit 1
}

Write-Host "Файл резервной копии: $BackupPath" -ForegroundColor Gray
Write-Host "База данных: $DatabaseName" -ForegroundColor Gray
Write-Host "Контейнер: $ContainerName" -ForegroundColor Gray
Write-Host ""

# Проверка размера файла
$fileSize = (Get-Item $BackupPath).Length / 1MB
Write-Host "Размер файла: $([math]::Round($fileSize, 2)) MB" -ForegroundColor Gray
Write-Host ""

# Подтверждение
$confirm = Read-Host "Продолжить восстановление? (y/N)"
if ($confirm -ne "y" -and $confirm -ne "Y") {
    Write-Host "Восстановление отменено" -ForegroundColor Yellow
    exit 0
}

Write-Host ""
Write-Host "[1/4] Завершение активных соединений..." -ForegroundColor Yellow

# Завершаем активные соединения
$terminateScript = @"
SELECT pg_terminate_backend(pid)
FROM pg_stat_activity
WHERE datname = '$DatabaseName'
  AND pid <> pg_backend_pid();
"@

docker exec -e PGPASSWORD=$DbPassword $ContainerName psql `
    -U $DbUser `
    -d postgres `
    -c $terminateScript | Out-Null

Write-Host "  ✅ Соединения завершены" -ForegroundColor Green

Write-Host "[2/4] Удаление существующей БД..." -ForegroundColor Yellow

# Удаляем существующую БД
docker exec -e PGPASSWORD=$DbPassword $ContainerName psql `
    -U $DbUser `
    -d postgres `
    -c "DROP DATABASE IF EXISTS `"$DatabaseName`";" | Out-Null

Write-Host "  ✅ БД удалена" -ForegroundColor Green

Write-Host "[3/4] Создание новой БД..." -ForegroundColor Yellow

# Создаём новую БД с правильной кодировкой
$createDbScript = "CREATE DATABASE `"$DatabaseName`" WITH ENCODING 'UTF8' LC_COLLATE='C.UTF-8' LC_CTYPE='C.UTF-8' TEMPLATE template0;"

docker exec -e PGPASSWORD=$DbPassword $ContainerName psql `
    -U $DbUser `
    -d postgres `
    -c $createDbScript | Out-Null

if ($LASTEXITCODE -ne 0) {
    # Пробуем с локалью C
    $createDbScript = "CREATE DATABASE `"$DatabaseName`" WITH ENCODING 'UTF8' LC_COLLATE='C' LC_CTYPE='C' TEMPLATE template0;"
    docker exec -e PGPASSWORD=$DbPassword $ContainerName psql `
        -U $DbUser `
        -d postgres `
        -c $createDbScript | Out-Null
}

Write-Host "  ✅ БД создана" -ForegroundColor Green

Write-Host "[4/4] Восстановление данных из SQL файла..." -ForegroundColor Yellow

# Восстанавливаем данные
$env:PGPASSWORD = $DbPassword
$env:PGCLIENTENCODING = "UTF8"

Get-Content $BackupPath -Encoding UTF8 | docker exec -i -e PGPASSWORD=$DbPassword -e PGCLIENTENCODING=UTF8 $ContainerName psql -U $DbUser -d $DatabaseName

if ($LASTEXITCODE -eq 0) {
    Write-Host "  ✅ Данные восстановлены" -ForegroundColor Green
} else {
    Write-Host "  ⚠️ Восстановление завершено с предупреждениями" -ForegroundColor Yellow
}

Write-Host ""
Write-Host "========================================" -ForegroundColor Green
Write-Host "✅ Восстановление завершено!" -ForegroundColor Green
Write-Host "========================================" -ForegroundColor Green
Write-Host ""
Write-Host "Следующие шаги:" -ForegroundColor Yellow
Write-Host "1. Перезапустите API: docker-compose restart api" -ForegroundColor White
Write-Host "2. Проверьте логи: docker logs rehabcenter-api" -ForegroundColor White
Write-Host ""
