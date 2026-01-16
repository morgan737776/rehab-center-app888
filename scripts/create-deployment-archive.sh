#!/bin/bash
# Скрипт для создания полного архива для установки на другом ПК (Linux/Mac)
# Включает: код, конфигурацию, резервные копии БД, файлы uploads

set -e

OUTPUT_PATH="${1:-./deployment-archive}"
INCLUDE_BACKUPS="${2:-true}"
INCLUDE_UPLOADS="${3:-true}"
EXPORT_DATABASE="${4:-true}"

echo "========================================"
echo "Создание архива для установки"
echo "========================================"
echo ""

# Создаём временную директорию для архива
TIMESTAMP=$(date +"%Y%m%d_%H%M%S")
ARCHIVE_NAME="rehabcenter-deployment-$TIMESTAMP"
TEMP_DIR="/tmp/$ARCHIVE_NAME"
FINAL_ARCHIVE="$OUTPUT_PATH/$ARCHIVE_NAME.tar.gz"

mkdir -p "$TEMP_DIR"
mkdir -p "$OUTPUT_PATH"

ARCHIVE_ROOT="$TEMP_DIR/rehabcenter"
mkdir -p "$ARCHIVE_ROOT"

# 1. Экспорт базы данных
if [ "$EXPORT_DATABASE" = "true" ]; then
    echo "[2/8] Экспорт базы данных..."
    
    DB_BACKUP_DIR="$ARCHIVE_ROOT/database-backup"
    mkdir -p "$DB_BACKUP_DIR"
    
    # Проверяем, запущен ли контейнер БД
    if docker ps --filter "name=rehabcenter-db" --format "{{.Names}}" | grep -q "rehabcenter-db"; then
        echo "  Экспорт основной БД (rehabcenter)..."
        DB_BACKUP_FILE="$DB_BACKUP_DIR/rehabcenter_backup_$TIMESTAMP.sql"
        
        docker exec -e PGCLIENTENCODING=UTF8 rehabcenter-db pg_dump \
            -U postgres \
            -d rehabcenter \
            --encoding=UTF8 \
            --no-owner \
            --no-privileges \
            --clean \
            --if-exists > "$DB_BACKUP_FILE" 2>/dev/null
        
        if [ $? -eq 0 ]; then
            FILE_SIZE=$(du -h "$DB_BACKUP_FILE" | cut -f1)
            echo "  ✅ Бэкап БД создан: $FILE_SIZE"
        else
            echo "  ⚠️ Не удалось создать бэкап БД (контейнер может быть не запущен)"
        fi
        
        # Экспорт БД n8n (если существует)
        echo "  Экспорт БД n8n (если существует)..."
        N8N_BACKUP_FILE="$DB_BACKUP_DIR/n8n_backup_$TIMESTAMP.sql"
        
        if docker exec rehabcenter-db psql -U postgres -lqt | cut -d \| -f 1 | grep -qw n8n; then
            docker exec -e PGCLIENTENCODING=UTF8 rehabcenter-db pg_dump \
                -U postgres \
                -d n8n \
                --encoding=UTF8 \
                --no-owner \
                --no-privileges \
                --clean \
                --if-exists > "$N8N_BACKUP_FILE" 2>/dev/null
            
            if [ $? -eq 0 ]; then
                echo "  ✅ Бэкап n8n создан"
            fi
        else
            echo "  ⚠️ БД n8n не найдена, пропускаем"
        fi
    else
        echo "  ⚠️ Контейнер БД не запущен, пропускаем экспорт"
    fi
fi

# 2. Копирование кода frontend (исключая node_modules)
echo "[3/8] Копирование frontend..."
FRONTEND_SOURCE="./frontend"
FRONTEND_DEST="$ARCHIVE_ROOT/frontend"

if [ -d "$FRONTEND_SOURCE" ]; then
    rsync -av --exclude='node_modules' --exclude='bin' --exclude='obj' --exclude='.next' --exclude='dist' --exclude='build' "$FRONTEND_SOURCE" "$ARCHIVE_ROOT/"
    echo "  ✅ Frontend скопирован"
else
    echo "  ⚠️ Папка frontend не найдена"
fi

# 3. Копирование кода backend (исключая bin, obj)
echo "[4/8] Копирование backend..."
BACKEND_SOURCE="./backend"
BACKEND_DEST="$ARCHIVE_ROOT/backend"

if [ -d "$BACKEND_SOURCE" ]; then
    rsync -av --exclude='bin' --exclude='obj' --exclude='.vs' --exclude='.idea' "$BACKEND_SOURCE" "$ARCHIVE_ROOT/"
    echo "  ✅ Backend скопирован"
else
    echo "  ⚠️ Папка backend не найдена"
fi

# 4. Копирование Docker конфигурации
echo "[5/8] Копирование Docker конфигурации..."
DOCKER_FILES=(
    "docker-compose.yml"
    "docker-compose.production.yml"
    "docker-compose.production.example.yml"
    "docker-compose.monitoring.yml"
    "docker-compose.network.yml"
)

for file in "${DOCKER_FILES[@]}"; do
    if [ -f "$file" ]; then
        cp "$file" "$ARCHIVE_ROOT/"
    fi
done

# Копирование Dockerfile'ов
find . -name "Dockerfile*" -type f ! -path "*/node_modules/*" ! -path "*/.vs/*" ! -path "*/bin/*" ! -path "*/obj/*" | while read -r df; do
    RELATIVE_PATH="${df#./}"
    DEST_PATH="$ARCHIVE_ROOT/$RELATIVE_PATH"
    DEST_DIR=$(dirname "$DEST_PATH")
    mkdir -p "$DEST_DIR"
    cp "$df" "$DEST_PATH"
done

echo "  ✅ Docker конфигурация скопирована"

# 5. Копирование скриптов
echo "[6/8] Копирование скриптов..."
SCRIPTS_SOURCE="./scripts"
SCRIPTS_DEST="$ARCHIVE_ROOT/scripts"

if [ -d "$SCRIPTS_SOURCE" ]; then
    cp -r "$SCRIPTS_SOURCE" "$ARCHIVE_ROOT/"
    echo "  ✅ Скрипты скопированы"
else
    echo "  ⚠️ Папка scripts не найдена"
fi

# 6. Копирование конфигурационных файлов
echo "[7/8] Копирование конфигурационных файлов..."
CONFIG_FILES=(
    "README.md"
    "INSTALLATION_GUIDE.md"
    "QUICK_START.md"
    "BACKUP_RESTORE_VERIFICATION.md"
    "ИНСТРУКЦИЯ_УСТАНОВКИ.md"
    "ИНСТРУКЦИЯ_ПО_ДАННЫМ.md"
)

for file in "${CONFIG_FILES[@]}"; do
    if [ -f "$file" ]; then
        cp "$file" "$ARCHIVE_ROOT/"
    fi
done

# Копирование init-scripts
if [ -d "./init-scripts" ]; then
    cp -r "./init-scripts" "$ARCHIVE_ROOT/"
fi

# Копирование monitoring конфигурации
if [ -d "./monitoring" ]; then
    cp -r "./monitoring" "$ARCHIVE_ROOT/"
fi

# Копирование automation
if [ -d "./automation" ]; then
    cp -r "./automation" "$ARCHIVE_ROOT/"
fi

echo "  ✅ Конфигурационные файлы скопированы"

# 7. Копирование резервных копий (опционально)
if [ "$INCLUDE_BACKUPS" = "true" ]; then
    echo "[8/8] Копирование резервных копий..."
    BACKUPS_SOURCE="./backups"
    BACKUPS_DEST="$ARCHIVE_ROOT/backups"
    
    if [ -d "$BACKUPS_SOURCE" ] && [ "$(ls -A $BACKUPS_SOURCE)" ]; then
        cp -r "$BACKUPS_SOURCE" "$ARCHIVE_ROOT/"
        BACKUP_COUNT=$(find "$BACKUPS_SOURCE" -type f | wc -l)
        echo "  ✅ Резервные копии скопированы ($BACKUP_COUNT файлов)"
    else
        echo "  ⚠️ Папка backups пуста или не найдена"
    fi
fi

# 8. Копирование файлов uploads (опционально)
if [ "$INCLUDE_UPLOADS" = "true" ]; then
    echo "[9/8] Копирование файлов uploads..."
    UPLOADS_SOURCE="./uploads"
    UPLOADS_DEST="$ARCHIVE_ROOT/uploads"
    
    if [ -d "$UPLOADS_SOURCE" ] && [ "$(ls -A $UPLOADS_SOURCE)" ]; then
        cp -r "$UPLOADS_SOURCE" "$ARCHIVE_ROOT/"
        UPLOAD_COUNT=$(find "$UPLOADS_SOURCE" -type f | wc -l)
        echo "  ✅ Файлы uploads скопированы ($UPLOAD_COUNT файлов)"
    else
        echo "  ⚠️ Папка uploads пуста или не найдена"
    fi
fi

# Создание инструкции по установке
echo "[10/10] Создание инструкции по установке..."
cat > "$ARCHIVE_ROOT/INSTALLATION.md" << EOF
# Инструкция по установке RehabCenter

## 📦 Содержимое архива

- **frontend/** - Frontend приложение (React + TypeScript)
- **backend/** - Backend приложение (ASP.NET Core)
- **database-backup/** - Резервные копии баз данных
- **backups/** - Дополнительные резервные копии (если есть)
- **uploads/** - Загруженные файлы (если включены)
- **scripts/** - Скрипты для установки и управления
- **docker-compose.yml** - Конфигурация Docker Compose
- **monitoring/** - Конфигурация мониторинга (Prometheus, Grafana)
- **automation/** - Конфигурация n8n
- **init-scripts/** - Скрипты инициализации БД

## 🚀 Быстрая установка

### Требования

- Docker и Docker Compose
- Минимум 4 GB RAM
- 10 GB свободного места на диске

### Шаги установки

1. **Распакуйте архив** в удобное место

2. **Откройте терминал** в папке с распакованным архивом

3. **Восстановите базу данных** (если есть бэкап):

   \`\`\`bash
   ./scripts/restore-database.sh database-backup/rehabcenter_backup_*.sql
   \`\`\`

4. **Запустите приложение**:

   \`\`\`bash
   docker-compose up -d
   \`\`\`

5. **Дождитесь запуска** всех сервисов (может занять 2-5 минут при первом запуске)

6. **Откройте в браузере**:
   - Frontend: http://localhost:5173
   - API: http://localhost:5000

Подробная инструкция: см. INSTALLATION_FROM_ARCHIVE.md

---
Дата создания архива: $TIMESTAMP
EOF

# Создание ZIP архива
echo "[11/11] Создание архива..."

cd "$TEMP_DIR"
tar -czf "$FINAL_ARCHIVE" rehabcenter/

ARCHIVE_SIZE=$(du -h "$FINAL_ARCHIVE" | cut -f1)

echo ""
echo "========================================"
echo "✅ Архив успешно создан!"
echo "========================================"
echo "Путь: $FINAL_ARCHIVE"
echo "Размер: $ARCHIVE_SIZE"
echo ""
echo "Следующие шаги:"
echo "1. Скопируйте архив на другой ПК"
echo "2. Распакуйте архив"
echo "3. Следуйте инструкциям в INSTALLATION.md"
echo ""

# Очистка временной директории
rm -rf "$TEMP_DIR"

