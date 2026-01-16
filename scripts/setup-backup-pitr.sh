#!/bin/bash
# Скрипт для настройки автоматического бэкапа PostgreSQL с PITR (Point-in-Time Recovery)
# Использует pgBackRest для бэкапов и восстановления

set -e

echo "=========================================="
echo "Настройка автоматического бэкапа с PITR"
echo "=========================================="
echo ""

# Проверка наличия pgBackRest
if ! command -v pgbackrest &> /dev/null; then
    echo "❌ pgBackRest не установлен"
    echo "Установка pgBackRest..."
    
    # Для Ubuntu/Debian
    if command -v apt-get &> /dev/null; then
        sudo apt-get update
        sudo apt-get install -y pgbackrest
    # Для CentOS/RHEL
    elif command -v yum &> /dev/null; then
        sudo yum install -y pgbackrest
    else
        echo "Пожалуйста, установите pgBackRest вручную"
        exit 1
    fi
fi

echo "✅ pgBackRest установлен"

# Создание директорий для бэкапов
BACKUP_DIR="/var/lib/pgbackrest"
REPO_DIR="/var/lib/pgbackrest/repo"

sudo mkdir -p "$BACKUP_DIR"
sudo mkdir -p "$REPO_DIR"
sudo chown -R postgres:postgres "$BACKUP_DIR"
sudo chmod 700 "$BACKUP_DIR"

echo "✅ Директории для бэкапов созданы"

# Конфигурация pgBackRest
PGBACKREST_CONF="/etc/pgbackrest.conf"

sudo tee "$PGBACKREST_CONF" > /dev/null <<EOF
[global]
repo1-path=$REPO_DIR
repo1-retention-full=7
repo1-retention-diff=14
repo1-retention-archive=30
log-level-console=info
log-level-file=debug
log-path=/var/log/pgbackrest

[rehabcenter]
pg1-path=/var/lib/postgresql/data
pg1-port=5432
pg1-user=postgres
pg1-database=rehabcenter
EOF

echo "✅ Конфигурация pgBackRest создана"

# Инициализация репозитория
echo "Инициализация репозитория бэкапов..."
sudo -u postgres pgbackrest --stanza=rehabcenter --log-level-console=info stanza-create

# Создание первого полного бэкапа
echo "Создание первого полного бэкапа..."
sudo -u postgres pgbackrest --stanza=rehabcenter --type=full backup

echo "✅ Первый бэкап создан"

# Настройка cron для автоматических бэкапов
CRON_JOB="0 2 * * * postgres /usr/bin/pgbackrest --stanza=rehabcenter --type=full backup"
CRON_JOB_DIFF="0 */6 * * * postgres /usr/bin/pgbackrest --stanza=rehabcenter --type=diff backup"

if ! sudo crontab -u postgres -l 2>/dev/null | grep -q "pgbackrest"; then
    (sudo crontab -u postgres -l 2>/dev/null; echo "$CRON_JOB"; echo "$CRON_JOB_DIFF") | sudo crontab -u postgres -
    echo "✅ Cron задачи для автоматических бэкапов настроены"
else
    echo "⚠️  Cron задачи уже настроены"
fi

# Настройка архивирования WAL
echo "Настройка архивирования WAL для PITR..."

POSTGRESQL_CONF="/var/lib/postgresql/data/postgresql.conf"
if [ -f "$POSTGRESQL_CONF" ]; then
    sudo sed -i "s/#archive_mode = off/archive_mode = on/" "$POSTGRESQL_CONF"
    sudo sed -i "s/#archive_command = ''/archive_command = 'pgbackrest --stanza=rehabcenter archive-push %p'/" "$POSTGRESQL_CONF"
    sudo sed -i "s/#wal_level = replica/wal_level = replica/" "$POSTGRESQL_CONF"
    
    echo "✅ Настройки архивирования WAL обновлены"
    echo "⚠️  Необходимо перезапустить PostgreSQL для применения изменений"
else
    echo "⚠️  Файл postgresql.conf не найден. Настройте архивирование WAL вручную"
fi

echo ""
echo "=========================================="
echo "Настройка завершена!"
echo "=========================================="
echo ""
echo "Полезные команды:"
echo "  - Полный бэкап: sudo -u postgres pgbackrest --stanza=rehabcenter --type=full backup"
echo "  - Дифференциальный бэкап: sudo -u postgres pgbackrest --stanza=rehabcenter --type=diff backup"
echo "  - Инкрементальный бэкап: sudo -u postgres pgbackrest --stanza=rehabcenter --type=incr backup"
echo "  - Список бэкапов: sudo -u postgres pgbackrest --stanza=rehabcenter info"
echo "  - Восстановление на точку времени: sudo -u postgres pgbackrest --stanza=rehabcenter --type=time --target='2025-01-27 14:00:00' restore"
echo ""







