# Скрипт для восстановления данных из бэкапа при запуске Docker (PowerShell)

$ErrorActionPreference = "Stop"

$BACKUP_DIR = "./backups"
$DB_CONTAINER = "rehabcenter-db"
$DB_USER = if ($env:POSTGRES_USER) { $env:POSTGRES_USER } else { "postgres" }
$DB_PASSWORD = if ($env:POSTGRES_PASSWORD) { $env:POSTGRES_PASSWORD } else { "postgres" }
$DB_NAME = if ($env:POSTGRES_DB) { $env:POSTGRES_DB } else { "rehabcenter" }

Write-Host "🔍 Поиск последнего бэкапа..." -ForegroundColor Cyan

# Находим последний бэкап
$backups = Get-ChildItem -Path $BACKUP_DIR -Directory -Filter "backup_*" | Sort-Object Name -Descending
if (-not $backups) {
    Write-Host "⚠️  Бэкап не найден, пропускаем восстановление" -ForegroundColor Yellow
    exit 0
}

$LATEST_BACKUP = $backups[0]
Write-Host "📁 Найден бэкап: $($LATEST_BACKUP.Name)" -ForegroundColor Green

# Проверяем наличие database.sql
$DB_SQL = Join-Path $LATEST_BACKUP.FullName "database.sql"
if (-not (Test-Path $DB_SQL)) {
    Write-Host "⚠️  database.sql не найден в бэкапе, пропускаем восстановление" -ForegroundColor Yellow
    exit 0
}

Write-Host "🔄 Восстановление базы данных..." -ForegroundColor Cyan

# Ждем готовности PostgreSQL
Write-Host "⏳ Ожидание готовности PostgreSQL..." -ForegroundColor Gray
$maxRetries = 30
$retryCount = 0
do {
    try {
        $result = docker exec $DB_CONTAINER pg_isready -U $DB_USER 2>&1
        if ($LASTEXITCODE -eq 0) {
            break
        }
    } catch {
        # Игнорируем ошибки
    }
    Start-Sleep -Seconds 1
    $retryCount++
} while ($retryCount -lt $maxRetries)

if ($retryCount -ge $maxRetries) {
    Write-Host "❌ PostgreSQL не готов после $maxRetries попыток" -ForegroundColor Red
    exit 1
}

# Проверяем, существует ли БД
$env:PGPASSWORD = $DB_PASSWORD
$DB_EXISTS = docker exec -e PGPASSWORD=$DB_PASSWORD $DB_CONTAINER psql -U $DB_USER -d postgres -tAc "SELECT 1 FROM pg_database WHERE datname='$DB_NAME'" 2>&1

if ($DB_EXISTS -match "1") {
    Write-Host "🗑️  Удаление существующей БД..." -ForegroundColor Yellow
    # Завершаем активные соединения
    docker exec -e PGPASSWORD=$DB_PASSWORD $DB_CONTAINER psql -U $DB_USER -d postgres -c "SELECT pg_terminate_backend(pid) FROM pg_stat_activity WHERE datname='$DB_NAME' AND pid <> pg_backend_pid();" 2>&1 | Out-Null
    # Удаляем БД
    docker exec -e PGPASSWORD=$DB_PASSWORD $DB_CONTAINER psql -U $DB_USER -d postgres -c "DROP DATABASE IF EXISTS `"$DB_NAME`";" 2>&1 | Out-Null
}

Write-Host "📦 Создание новой БД с кодировкой UTF-8..." -ForegroundColor Cyan
# Создаем БД с правильной кодировкой
$createDbScript = "CREATE DATABASE `"$DB_NAME`" WITH ENCODING 'UTF8' LC_COLLATE='C.UTF-8' LC_CTYPE='C.UTF-8' TEMPLATE template0;"
docker exec -e PGPASSWORD=$DB_PASSWORD $DB_CONTAINER psql -U $DB_USER -d postgres -c $createDbScript 2>&1 | Out-Null

if ($LASTEXITCODE -ne 0) {
    # Пробуем с локалью C
    $createDbScript = "CREATE DATABASE `"$DB_NAME`" WITH ENCODING 'UTF8' LC_COLLATE='C' LC_CTYPE='C' TEMPLATE template0;"
    docker exec -e PGPASSWORD=$DB_PASSWORD $DB_CONTAINER psql -U $DB_USER -d postgres -c $createDbScript 2>&1 | Out-Null
}

Write-Host "📥 Восстановление данных из $DB_SQL..." -ForegroundColor Cyan
# Восстанавливаем данные с правильной кодировкой
$env:PGCLIENTENCODING = "UTF8"
Get-Content $DB_SQL -Encoding UTF8 | docker exec -i -e PGPASSWORD=$DB_PASSWORD -e PGCLIENTENCODING=UTF8 $DB_CONTAINER psql -U $DB_USER -d $DB_NAME

if ($LASTEXITCODE -eq 0) {
    Write-Host "✅ База данных восстановлена с правильной кодировкой UTF-8!" -ForegroundColor Green
} else {
    Write-Host "❌ Ошибка при восстановлении базы данных" -ForegroundColor Red
    exit 1
}

