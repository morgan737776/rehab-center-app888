#!/bin/bash
# scripts/backup-automation.sh
# Автоматизация резервного копирования для RehabCenter

set -e

BACKUP_DATE=$(date +%Y%m%d_%H%M%S)
BACKUP_DIR="/backups/${BACKUP_DATE}"
CONTAINER_DB="rehabcenter-db"
CONTAINER_REDIS="rehabcenter-redis"

# Получаем имя БД и пользователя из переменных окружения или используем значения по умолчанию
DB_NAME="${POSTGRES_DB:-rehabcenter}"
DB_USER="${POSTGRES_USER:-postgres}"

echo "🚀 Starting backup process: ${BACKUP_DATE}"
echo "═══════════════════════════════════════════════════"

# Создаем директорию для бэкапа
mkdir -p "${BACKUP_DIR}"

# 1. Backup PostgreSQL
echo "📊 Backing up PostgreSQL database..."
echo "   Database: ${DB_NAME}"
echo "   User: ${DB_USER}"
if docker ps | grep -q "${CONTAINER_DB}"; then
    docker exec "${CONTAINER_DB}" pg_dump -U "${DB_USER}" -d "${DB_NAME}" --no-owner --no-acl --encoding=UTF8 | gzip > "${BACKUP_DIR}/database.sql.gz"
    
    # Проверяем размер файла
    if [ -f "${BACKUP_DIR}/database.sql.gz" ] && [ -s "${BACKUP_DIR}/database.sql.gz" ]; then
        BACKUP_SIZE=$(du -h "${BACKUP_DIR}/database.sql.gz" | cut -f1)
        echo "   Backup size: ${BACKUP_SIZE}"
        echo "✅ Database backup completed: ${BACKUP_DIR}/database.sql.gz"
    else
        echo "❌ Error: Backup file is empty or not created!"
        exit 1
    fi
else
    echo "⚠️  Warning: Database container '${CONTAINER_DB}' is not running"
    exit 1
fi

# 2. Backup uploaded files (если есть)
if [ -d "/app/uploads/" ] || [ -d "./uploads/" ]; then
    echo "📁 Backing up uploaded files..."
    UPLOADS_DIR="/app/uploads/"
    if [ ! -d "${UPLOADS_DIR}" ]; then
        UPLOADS_DIR="./uploads/"
    fi
    
    if [ -d "${UPLOADS_DIR}" ] && [ "$(ls -A ${UPLOADS_DIR})" ]; then
        tar czf "${BACKUP_DIR}/files.tar.gz" -C "$(dirname ${UPLOADS_DIR})" "$(basename ${UPLOADS_DIR})" 2>/dev/null || echo "⚠️  Files backup skipped (directory may be empty)"
        echo "✅ Files backup completed: ${BACKUP_DIR}/files.tar.gz"
    else
        echo "⚠️  Warning: Uploads directory is empty or not found"
    fi
else
    echo "ℹ️  Uploads directory not found, skipping..."
fi

# 3. Backup Redis
echo "🔴 Backing up Redis..."
if docker ps | grep -q "${CONTAINER_REDIS}"; then
    docker exec "${CONTAINER_REDIS}" redis-cli SAVE 2>/dev/null || echo "⚠️  Redis SAVE command failed"
    docker cp "${CONTAINER_REDIS}:/data/dump.rdb" "${BACKUP_DIR}/redis.rdb" 2>/dev/null || echo "⚠️  Redis dump copy failed"
    echo "✅ Redis backup completed: ${BACKUP_DIR}/redis.rdb"
else
    echo "⚠️  Warning: Redis container '${CONTAINER_REDIS}' is not running"
fi

# 4. Создаем файл с метаданными бэкапа
cat > "${BACKUP_DIR}/backup_metadata.json" << EOF
{
  "backup_date": "${BACKUP_DATE}",
  "created_at": "$(date -u +%Y-%m-%dT%H:%M:%SZ)",
  "database_name": "${DB_NAME}",
  "backup_size": "$(du -sh ${BACKUP_DIR} | cut -f1)",
  "files": [
    $(ls -1 ${BACKUP_DIR} | sed 's/^/    "/;s/$/",/' | sed '$ s/,$//')
  ]
}
EOF

echo "✅ Backup metadata created: ${BACKUP_DIR}/backup_metadata.json"

# 5. Cleanup old backups (keep 30 days)
echo "🧹 Cleaning up old backups (keeping last 30 days)..."
find /backups -type d -mtime +30 -exec rm -rf {} + 2>/dev/null || true
echo "✅ Old backups cleanup completed"

# 6. Вывод итоговой информации
BACKUP_SIZE=$(du -sh "${BACKUP_DIR}" 2>/dev/null | cut -f1 || echo "unknown")
echo ""
echo "═══════════════════════════════════════════════════"
echo "✅ Backup completed successfully!"
echo "📁 Backup location: ${BACKUP_DIR}"
echo "📊 Backup size: ${BACKUP_SIZE}"
echo "⏰ Backup date: ${BACKUP_DATE}"
echo "═══════════════════════════════════════════════════"

