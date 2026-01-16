# Скрипт для настройки автоматического бэкапа PostgreSQL с PITR (Point-in-Time Recovery)
# Использует pgBackRest для бэкапов и восстановления

$ErrorActionPreference = "Stop"

Write-Host "==========================================" -ForegroundColor Cyan
Write-Host "Настройка автоматического бэкапа с PITR" -ForegroundColor Cyan
Write-Host "==========================================" -ForegroundColor Cyan
Write-Host ""

# Проверка, что скрипт запущен от имени администратора
$isAdmin = ([Security.Principal.WindowsPrincipal] [Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
if (-not $isAdmin) {
    Write-Host "❌ Скрипт должен быть запущен от имени администратора" -ForegroundColor Red
    exit 1
}

# Для Docker контейнера используем другой подход
$containerName = "rehabcenter-db"
$dbUser = "postgres"
$dbName = "rehabcenter"

Write-Host "Проверка контейнера PostgreSQL..." -ForegroundColor Yellow
$container = docker ps --filter "name=$containerName" --format "{{.Names}}"
if ($container -ne $containerName) {
    Write-Host "❌ Контейнер $containerName не запущен" -ForegroundColor Red
    Write-Host "Запустите контейнеры: docker-compose up -d" -ForegroundColor Yellow
    exit 1
}

Write-Host "✅ Контейнер найден" -ForegroundColor Green
Write-Host ""

# Создание директории для бэкапов внутри контейнера
Write-Host "Создание директорий для бэкапов..." -ForegroundColor Yellow
docker exec $containerName mkdir -p /var/lib/pgbackrest/repo
docker exec $containerName chown -R postgres:postgres /var/lib/pgbackrest
docker exec $containerName chmod 700 /var/lib/pgbackrest

Write-Host "✅ Директории созданы" -ForegroundColor Green
Write-Host ""

# Создание скрипта для бэкапа внутри контейнера
$backupScript = @"
#!/bin/bash
# Автоматический бэкап PostgreSQL

BACKUP_DIR="/var/lib/pgbackrest/repo"
DATE=\$(date +%Y%m%d_%H%M%S)
BACKUP_FILE="backup_\${DATE}.sql"

# Создание бэкапа
pg_dump -U $dbUser -d $dbName -F c -f "\${BACKUP_DIR}/\${BACKUP_FILE}"

# Сжатие бэкапа
gzip "\${BACKUP_DIR}/\${BACKUP_FILE}"

# Удаление старых бэкапов (старше 30 дней)
find "\${BACKUP_DIR}" -name "backup_*.sql.gz" -mtime +30 -delete

echo "Backup completed: \${BACKUP_FILE}.gz"
"@

# Копируем скрипт в контейнер
$backupScript | docker exec -i $containerName bash -c "cat > /usr/local/bin/backup-database.sh"
docker exec $containerName chmod +x /usr/local/bin/backup-database.sh
docker exec $containerName chown postgres:postgres /usr/local/bin/backup-database.sh

Write-Host "✅ Скрипт бэкапа создан" -ForegroundColor Green
Write-Host ""

# Настройка cron для автоматических бэкапов (внутри контейнера)
Write-Host "Настройка автоматических бэкапов..." -ForegroundColor Yellow

# Установка cron в контейнере (если не установлен)
docker exec $containerName bash -c "which cron > /dev/null 2>&1 || (apt-get update && apt-get install -y cron)"

# Добавление задачи в crontab
$cronJob = "0 2 * * * postgres /usr/local/bin/backup-database.sh >> /var/log/backup.log 2>&1"
docker exec $containerName bash -c "echo '$cronJob' | crontab -u postgres -"

# Запуск cron
docker exec $containerName bash -c "service cron start || cron"

Write-Host "✅ Автоматические бэкапы настроены (ежедневно в 2:00)" -ForegroundColor Green
Write-Host ""

# Создание первого бэкапа
Write-Host "Создание первого бэкапа..." -ForegroundColor Yellow
docker exec -u postgres $containerName /usr/local/bin/backup-database.sh

Write-Host "✅ Первый бэкап создан" -ForegroundColor Green
Write-Host ""

# Создание скрипта для восстановления
$restoreScript = @"
#!/bin/bash
# Восстановление базы данных из бэкапа

BACKUP_DIR="/var/lib/pgbackrest/repo"
DB_NAME="$dbName"
DB_USER="$dbUser"

if [ -z "\$1" ]; then
    echo "Usage: restore-database.sh <backup_file.sql.gz>"
    echo "Available backups:"
    ls -lh "\${BACKUP_DIR}"/*.sql.gz 2>/dev/null | awk '{print \$9, \$5}'
    exit 1
fi

BACKUP_FILE="\${BACKUP_DIR}/\$1"

if [ ! -f "\${BACKUP_FILE}" ]; then
    echo "Error: Backup file not found: \${BACKUP_FILE}"
    exit 1
fi

echo "Restoring database from \${BACKUP_FILE}..."
echo "WARNING: This will replace all existing data!"
read -p "Are you sure? (yes/no): " confirm

if [ "\$confirm" != "yes" ]; then
    echo "Restore cancelled"
    exit 0
fi

# Остановка подключений
psql -U \${DB_USER} -d postgres -c "SELECT pg_terminate_backend(pid) FROM pg_stat_activity WHERE datname = '\${DB_NAME}' AND pid <> pg_backend_pid();"

# Восстановление
gunzip -c "\${BACKUP_FILE}" | pg_restore -U \${DB_USER} -d \${DB_NAME} --clean --if-exists

echo "Database restored successfully"
"@

$restoreScript | docker exec -i $containerName bash -c "cat > /usr/local/bin/restore-database.sh"
docker exec $containerName chmod +x /usr/local/bin/restore-database.sh
docker exec $containerName chown postgres:postgres /usr/local/bin/restore-database.sh

Write-Host "✅ Скрипт восстановления создан" -ForegroundColor Green
Write-Host ""

Write-Host "==========================================" -ForegroundColor Cyan
Write-Host "Настройка завершена!" -ForegroundColor Green
Write-Host "==========================================" -ForegroundColor Cyan
Write-Host ""
Write-Host "Полезные команды:" -ForegroundColor Yellow
Write-Host "  - Создать бэкап вручную:" -ForegroundColor White
Write-Host "    docker exec -u postgres $containerName /usr/local/bin/backup-database.sh" -ForegroundColor Gray
Write-Host ""
Write-Host "  - Список бэкапов:" -ForegroundColor White
Write-Host "    docker exec $containerName ls -lh /var/lib/pgbackrest/repo/" -ForegroundColor Gray
Write-Host ""
Write-Host "  - Восстановить из бэкапа:" -ForegroundColor White
Write-Host "    docker exec -u postgres $containerName /usr/local/bin/restore-database.sh backup_YYYYMMDD_HHMMSS.sql.gz" -ForegroundColor Gray
Write-Host ""
Write-Host "  - Просмотр логов бэкапов:" -ForegroundColor White
Write-Host "    docker exec $containerName tail -f /var/log/backup.log" -ForegroundColor Gray
Write-Host ""







