#!/bin/bash
# Скрипт для восстановления данных из бэкапа при запуске Docker

set -e

BACKUP_DIR="./backups"
DB_CONTAINER="rehabcenter-db"
DB_USER="${POSTGRES_USER:-postgres}"
DB_PASSWORD="${POSTGRES_PASSWORD:-postgres}"
DB_NAME="${POSTGRES_DB:-rehabcenter}"

echo "🔍 Поиск последнего бэкапа..."

# Находим последний бэкап
LATEST_BACKUP=$(find "$BACKUP_DIR" -type d -name "backup_*" | sort -r | head -n 1)

if [ -z "$LATEST_BACKUP" ]; then
    echo "⚠️  Бэкап не найден, пропускаем восстановление"
    exit 0
fi

echo "📁 Найден бэкап: $(basename $LATEST_BACKUP)"

# Проверяем наличие database.sql
DB_SQL="$LATEST_BACKUP/database.sql"
if [ ! -f "$DB_SQL" ]; then
    echo "⚠️  database.sql не найден в бэкапе, пропускаем восстановление"
    exit 0
fi

echo "🔄 Восстановление базы данных..."

# Ждем готовности PostgreSQL
echo "⏳ Ожидание готовности PostgreSQL..."
until docker exec $DB_CONTAINER pg_isready -U $DB_USER > /dev/null 2>&1; do
    sleep 1
done

# Проверяем, существует ли БД
DB_EXISTS=$(docker exec -e PGPASSWORD=$DB_PASSWORD $DB_CONTAINER psql -U $DB_USER -d postgres -tAc "SELECT 1 FROM pg_database WHERE datname='$DB_NAME'" 2>/dev/null || echo "0")

if [ "$DB_EXISTS" = "1" ]; then
    echo "🗑️  Удаление существующей БД..."
    # Завершаем активные соединения
    docker exec -e PGPASSWORD=$DB_PASSWORD $DB_CONTAINER psql -U $DB_USER -d postgres -c "SELECT pg_terminate_backend(pid) FROM pg_stat_activity WHERE datname='$DB_NAME' AND pid <> pg_backend_pid();" > /dev/null 2>&1 || true
    # Удаляем БД
    docker exec -e PGPASSWORD=$DB_PASSWORD $DB_CONTAINER psql -U $DB_USER -d postgres -c "DROP DATABASE IF EXISTS \"$DB_NAME\";" > /dev/null 2>&1
fi

echo "📦 Создание новой БД с кодировкой UTF-8..."
# Создаем БД с правильной кодировкой
docker exec -e PGPASSWORD=$DB_PASSWORD $DB_CONTAINER psql -U $DB_USER -d postgres -c "CREATE DATABASE \"$DB_NAME\" WITH ENCODING 'UTF8' LC_COLLATE='C.UTF-8' LC_CTYPE='C.UTF-8' TEMPLATE template0;" || \
docker exec -e PGPASSWORD=$DB_PASSWORD $DB_CONTAINER psql -U $DB_USER -d postgres -c "CREATE DATABASE \"$DB_NAME\" WITH ENCODING 'UTF8' LC_COLLATE='C' LC_CTYPE='C' TEMPLATE template0;"

echo "📥 Восстановление данных из $DB_SQL..."
# Восстанавливаем данные с правильной кодировкой
docker exec -i -e PGPASSWORD=$DB_PASSWORD -e PGCLIENTENCODING=UTF8 $DB_CONTAINER psql -U $DB_USER -d $DB_NAME < "$DB_SQL"

echo "✅ База данных восстановлена с правильной кодировкой UTF-8!"

