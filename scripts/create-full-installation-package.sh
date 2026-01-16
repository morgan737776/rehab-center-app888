#!/bin/bash
# Скрипт для создания полной копии приложения для установки на другом ПК
# Автор: AI Assistant
# Дата: 12.01.2025

set -e

# Параметры
OUTPUT_DIR="${1:-INSTALLATION_PACKAGE}"
INCLUDE_BACKUPS="${INCLUDE_BACKUPS:-false}"
INCLUDE_UPLOADS="${INCLUDE_UPLOADS:-false}"

# Цвета для вывода
GREEN='\033[0;32m'
YELLOW='\033[1;33m'
CYAN='\033[0;36m'
GRAY='\033[0;37m'
NC='\033[0m' # No Color

echo -e "${GREEN}════════════════════════════════════════${NC}"
echo -e "${GREEN}  СОЗДАНИЕ ПОЛНОЙ КОПИИ ПРИЛОЖЕНИЯ${NC}"
echo -e "${GREEN}════════════════════════════════════════${NC}"
echo ""

# Получаем путь к скрипту
SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
PROJECT_ROOT="$(cd "$SCRIPT_DIR/.." && pwd)"

# Создаем выходную директорию
PACKAGE_ROOT="$PROJECT_ROOT/$OUTPUT_DIR"
if [ -d "$PACKAGE_ROOT" ]; then
    echo -e "${YELLOW}⚠️  Директория $OUTPUT_DIR уже существует. Удаление...${NC}"
    rm -rf "$PACKAGE_ROOT"
fi
mkdir -p "$PACKAGE_ROOT"

echo -e "${CYAN}📦 Создание установочного пакета в: $PACKAGE_ROOT${NC}"
echo ""

# Счетчики
FILES_COPIED=0
DIRS_COPIED=0
SIZE_BYTES=0

# Функция для копирования директории с фильтрацией
copy_directory() {
    local source="$1"
    local dest="$2"
    shift 2
    local exclude_patterns=("$@")
    
    if [ ! -d "$source" ]; then
        echo -e "${YELLOW}  ⚠️  Источник не найден: $source${NC}"
        return
    fi
    
    local source_name=$(basename "$source")
    local dest_path="$dest/$source_name"
    
    echo -e "${GRAY}  📁 Копирование: $source_name${NC}"
    
    # Создаем команду rsync с исключениями
    local exclude_args=""
    for pattern in "${exclude_patterns[@]}"; do
        exclude_args="$exclude_args --exclude='$pattern'"
    done
    
    # Стандартные исключения
    exclude_args="$exclude_args --exclude='.git' --exclude='.vs' --exclude='.idea'"
    
    # Копируем с rsync
    if command -v rsync &> /dev/null; then
        eval "rsync -av --progress $exclude_args '$source/' '$dest_path/' > /dev/null 2>&1" || true
    else
        # Fallback: используем cp
        mkdir -p "$dest_path"
        eval "cp -r $source/* '$dest_path/' 2>/dev/null" || true
    fi
    
    if [ -d "$dest_path" ]; then
        DIRS_COPIED=$((DIRS_COPIED + 1))
        local size=$(du -sb "$dest_path" 2>/dev/null | cut -f1 || echo 0)
        SIZE_BYTES=$((SIZE_BYTES + size))
        FILES_COPIED=$((FILES_COPIED + $(find "$dest_path" -type f 2>/dev/null | wc -l)))
    fi
}

# 1. Backend
echo -e "${YELLOW}1️⃣  Копирование Backend...${NC}"
copy_directory "$PROJECT_ROOT/backend" "$PACKAGE_ROOT" "bin" "obj" "TestResults" "backups"

# 2. Frontend
echo -e "${YELLOW}2️⃣  Копирование Frontend...${NC}"
copy_directory "$PROJECT_ROOT/frontend" "$PACKAGE_ROOT" "node_modules" "dist" ".next" "build"

# 3. Docker конфигурация
echo -e "${YELLOW}3️⃣  Копирование Docker конфигурации...${NC}"
for file in "docker-compose.yml" "docker-compose.production.yml" "local.env"; do
    if [ -f "$PROJECT_ROOT/$file" ]; then
        cp "$PROJECT_ROOT/$file" "$PACKAGE_ROOT/"
        FILES_COPIED=$((FILES_COPIED + 1))
        echo -e "${GRAY}  ✅ $file${NC}"
    fi
done

# 4. Скрипты
echo -e "${YELLOW}4️⃣  Копирование скриптов...${NC}"
copy_directory "$PROJECT_ROOT/scripts" "$PACKAGE_ROOT"

# 5. Инициализация БД
echo -e "${YELLOW}5️⃣  Копирование скриптов инициализации БД...${NC}"
if [ -d "$PROJECT_ROOT/init-scripts" ]; then
    copy_directory "$PROJECT_ROOT/init-scripts" "$PACKAGE_ROOT"
fi

# 6. Мониторинг
echo -e "${YELLOW}6️⃣  Копирование конфигурации мониторинга...${NC}"
if [ -d "$PROJECT_ROOT/monitoring" ]; then
    copy_directory "$PROJECT_ROOT/monitoring" "$PACKAGE_ROOT"
fi

# 7. Автоматизация
echo -e "${YELLOW}7️⃣  Копирование конфигурации автоматизации...${NC}"
if [ -d "$PROJECT_ROOT/automation" ]; then
    copy_directory "$PROJECT_ROOT/automation" "$PACKAGE_ROOT"
fi

# 8. Резервные копии (опционально)
if [ "$INCLUDE_BACKUPS" = "true" ]; then
    echo -e "${YELLOW}8️⃣  Копирование резервных копий...${NC}"
    if [ -d "$PROJECT_ROOT/backups" ]; then
        copy_directory "$PROJECT_ROOT/backups" "$PACKAGE_ROOT"
    fi
fi

# 9. Uploads (опционально)
if [ "$INCLUDE_UPLOADS" = "true" ]; then
    echo -e "${YELLOW}9️⃣  Копирование файлов uploads...${NC}"
    if [ -d "$PROJECT_ROOT/uploads" ]; then
        copy_directory "$PROJECT_ROOT/uploads" "$PACKAGE_ROOT"
    fi
fi

# 10. Важные файлы документации
echo -e "${YELLOW}🔟 Копирование документации...${NC}"
doc_files=(
    "README_ФИНАЛЬНЫЙ.md"
    "V4.0_README.md"
    "DEPLOYMENT_GUIDE.md"
    "ARCHITECTURE.md"
    "BACKUP_INSTRUCTIONS.md"
    "DOCKER_START_INSTRUCTIONS.md"
    "ПЛАН_ПОКРЫТИЯ_ЮНИТ_ТЕСТАМИ.md"
    "TEST_RESULTS_COMPLETE.md"
    "STATUS_IMPLEMENTATION.md"
)

for doc in "${doc_files[@]}"; do
    if [ -f "$PROJECT_ROOT/$doc" ]; then
        cp "$PROJECT_ROOT/$doc" "$PACKAGE_ROOT/"
        FILES_COPIED=$((FILES_COPIED + 1))
        echo -e "${GRAY}  ✅ $doc${NC}"
    fi
done

# 11. Создание инструкции по установке
echo -e "${YELLOW}📝 Создание INSTALLATION.md...${NC}"
cat > "$PACKAGE_ROOT/INSTALLATION.md" << 'INSTALLATION_EOF'
# ИНСТРУКЦИЯ ПО УСТАНОВКЕ REHABCENTER

**Версия:** 4.0  
**Дата создания:** $(date +"%Y-%m-%d")

---

## 📦 СОДЕРЖИМОЕ ПАКЕТА

Этот установочный пакет содержит полную копию приложения RehabCenter для установки на новом компьютере.

### Структура пакета:

```
INSTALLATION_PACKAGE/
├── backend/                    # Backend приложение (ASP.NET Core)
│   └── backend/
│       └── src/
│           ├── RehabCenter.API/
│           ├── RehabCenter.Application/
│           ├── RehabCenter.Core/
│           └── RehabCenter.Infrastructure/
├── frontend/                   # Frontend приложение (React + TypeScript)
│   └── frontend/
│       └── src/
├── scripts/                    # Скрипты для установки и управления
├── init-scripts/              # Скрипты инициализации БД
├── monitoring/                # Конфигурация мониторинга (Prometheus, Grafana)
├── automation/                # Конфигурация автоматизации (n8n)
├── docker-compose.yml         # Конфигурация Docker Compose
├── docker-compose.production.yml  # Конфигурация для production
├── local.env                  # Пример переменных окружения
└── INSTALLATION.md            # Эта инструкция
```

---

## 🔧 ТРЕБОВАНИЯ

### Минимальные требования:

- **ОС:** Windows 10/11, Linux (Ubuntu 20.04+), macOS 10.15+
- **Docker Desktop:** 4.0+ (Windows/Mac) или Docker 20.10+ + Docker Compose 2.0+ (Linux)
- **RAM:** Минимум 4 GB (рекомендуется 8 GB)
- **Диск:** Минимум 10 GB свободного места
- **Процессор:** 2 ядра (рекомендуется 4+ ядра)

### Рекомендуемые требования:

- **RAM:** 8 GB или более
- **Диск:** 20 GB свободного места (SSD рекомендуется)
- **Процессор:** 4+ ядра
- **Сеть:** Стабильное подключение к интернету (для первоначальной загрузки образов)

---

## 🚀 БЫСТРАЯ УСТАНОВКА

### Шаг 1: Установка Docker

#### Windows:
1. Скачайте Docker Desktop с https://www.docker.com/products/docker-desktop
2. Установите и запустите Docker Desktop
3. Убедитесь, что Docker работает (иконка в системном трее)

#### Linux (Ubuntu/Debian):
```bash
# Обновление системы
sudo apt-get update
sudo apt-get install -y apt-transport-https ca-certificates curl gnupg lsb-release

# Добавление Docker репозитория
curl -fsSL https://download.docker.com/linux/ubuntu/gpg | sudo gpg --dearmor -o /usr/share/keyrings/docker-archive-keyring.gpg
echo "deb [arch=amd64 signed-by=/usr/share/keyrings/docker-archive-keyring.gpg] https://download.docker.com/linux/ubuntu $(lsb_release -cs) stable" | sudo tee /etc/apt/sources.list.d/docker.list > /dev/null

# Установка Docker
sudo apt-get update
sudo apt-get install -y docker-ce docker-ce-cli containerd.io docker-compose-plugin

# Добавление пользователя в группу docker
sudo usermod -aG docker $USER
newgrp docker
```

#### macOS:
1. Скачайте Docker Desktop с https://www.docker.com/products/docker-desktop
2. Установите и запустите Docker Desktop

### Шаг 2: Подготовка пакета

1. **Распакуйте архив** в удобное место (например, `C:\rehabcenter` или `/opt/rehabcenter`)

2. **Откройте терминал** в директории с распакованным пакетом

3. **Настройте переменные окружения** (опционально):
   ```bash
   cp local.env .env
   # Отредактируйте .env при необходимости
   ```

### Шаг 3: Запуск приложения

#### Вариант 1: Автоматический запуск (рекомендуется)

**Linux/macOS:**
```bash
chmod +x scripts/start-application.sh
./scripts/start-application.sh
```

#### Вариант 2: Ручной запуск

```bash
docker-compose up -d --build
```

### Шаг 4: Ожидание запуска

При первом запуске Docker загрузит необходимые образы и создаст контейнеры. Это может занять **5-15 минут** в зависимости от скорости интернета.

Проверка статуса:
```bash
docker-compose ps
```

### Шаг 5: Доступ к приложению

После успешного запуска откройте в браузере:

- **Frontend:** http://localhost:5173 (или http://localhost:3000)
- **Backend API:** http://localhost:5000
- **API Swagger:** http://localhost:5000/swagger
- **Grafana:** http://localhost:3001 (если включен мониторинг)
- **CAP Dashboard:** http://localhost:5000/cap (если включен)

---

## 📋 ДЕТАЛЬНАЯ ИНСТРУКЦИЯ

### Настройка переменных окружения

Файл `.env` (или `local.env`) содержит настройки приложения:

```env
# База данных
POSTGRES_DB=rehabcenter
POSTGRES_USER=postgres
POSTGRES_PASSWORD=postgres

# JWT
JWT_SECRET=SuperSecretKeyForRehabCenterApplication2025!_MustBeLongerThan32Chars

# RabbitMQ
RABBITMQ_DEFAULT_USER=admin
RABBITMQ_DEFAULT_PASS=admin

# Redis
REDIS_PASSWORD=
```

**⚠️ ВАЖНО:** В production измените пароли и секретные ключи!

### Восстановление базы данных

Если у вас есть резервная копия базы данных:

```bash
./scripts/restore-database.sh backups/rehabcenter_backup_*.sql
```

### Проверка работы

1. **Проверка контейнеров:**
   ```bash
   docker-compose ps
   ```
   
   Все контейнеры должны быть в состоянии "Up"

2. **Проверка логов:**
   ```bash
   docker-compose logs api
   docker-compose logs db
   ```

3. **Проверка API:**
   ```bash
   curl http://localhost:5000/health
   ```

---

## 🔍 УСТРАНЕНИЕ ПРОБЛЕМ

### Проблема: Контейнеры не запускаются

**Решение:**
1. Проверьте, запущен ли Docker
2. Проверьте логи: `docker-compose logs`
3. Проверьте доступные порты (5432, 5000, 5173)
4. Проверьте переменные окружения в `.env`

### Проблема: Ошибка подключения к БД

**Решение:**
1. Убедитесь, что контейнер БД запущен: `docker-compose ps db`
2. Проверьте логи БД: `docker-compose logs db`
3. Проверьте переменные окружения (POSTGRES_*)

### Проблема: Frontend не открывается

**Решение:**
1. Проверьте, запущен ли контейнер frontend: `docker-compose ps frontend`
2. Проверьте логи: `docker-compose logs frontend`
3. Проверьте порт (5173 или 3000)
4. Проверьте переменные окружения (VITE_API_URL)

---

## 📚 ДОПОЛНИТЕЛЬНАЯ ДОКУМЕНТАЦИЯ

- **DEPLOYMENT_GUIDE.md** - Детальное руководство по развертыванию
- **ARCHITECTURE.md** - Архитектура приложения
- **BACKUP_INSTRUCTIONS.md** - Инструкции по резервному копированию
- **DOCKER_START_INSTRUCTIONS.md** - Детальные инструкции по Docker
- **V4.0_README.md** - Основная документация версии 4.0

---

## 🆘 ПОДДЕРЖКА

При возникновении проблем:

1. Проверьте логи: `docker-compose logs`
2. Проверьте документацию в папке с пакетом
3. Убедитесь, что все требования выполнены
4. Проверьте, что порты не заняты другими приложениями

---

## ✅ ПРОВЕРКА УСТАНОВКИ

После установки выполните:

1. ✅ Все контейнеры запущены: `docker-compose ps`
2. ✅ API доступен: http://localhost:5000/health
3. ✅ Frontend доступен: http://localhost:5173
4. ✅ Swagger доступен: http://localhost:5000/swagger
5. ✅ БД доступна: `docker exec -it rehabcenter-db psql -U postgres -d rehabcenter -c "SELECT 1;"`

---

**Обновлено:** $(date +"%Y-%m-%d %H:%M:%S")  
**Версия пакета:** 4.0
INSTALLATION_EOF

# Подстановка даты
sed -i "s/\$(date +\"%Y-%m-%d\")/$(date +"%Y-%m-%d")/g" "$PACKAGE_ROOT/INSTALLATION.md"
sed -i "s/\$(date +\"%Y-%m-%d %H:%M:%S\")/$(date +"%Y-%m-%d %H:%M:%S")/g" "$PACKAGE_ROOT/INSTALLATION.md"

# 12. Создание README
echo -e "${YELLOW}📝 Создание README.md...${NC}"
cat > "$PACKAGE_ROOT/README.md" << EOF
# REHABCENTER - УСТАНОВОЧНЫЙ ПАКЕТ

**Версия:** 4.0  
**Дата:** $(date +"%Y-%m-%d")

Полная копия приложения RehabCenter для установки на новом компьютере.

## 🚀 Быстрый старт

1. Установите Docker Desktop
2. Распакуйте этот пакет
3. Запустите: \`docker-compose up -d\`
4. Откройте: http://localhost:5173

**Детальная инструкция:** См. [INSTALLATION.md](INSTALLATION.md)

## 📦 Содержимое

- Backend (ASP.NET Core 8.0)
- Frontend (React 18 + TypeScript)
- База данных (PostgreSQL 16)
- Docker конфигурация
- Скрипты установки
- Документация

## ⚙️ Требования

- Docker Desktop 4.0+ (Windows/Mac) или Docker 20.10+ (Linux)
- 4 GB RAM (рекомендуется 8 GB)
- 10 GB свободного места

## 📚 Документация

См. файл [INSTALLATION.md](INSTALLATION.md) для детальных инструкций.

---

**Размер пакета:** ~$((SIZE_BYTES / 1024 / 1024)) MB  
**Файлов скопировано:** $FILES_COPIED  
**Директорий скопировано:** $DIRS_COPIED
EOF

# 13. Создание списка требований
echo -e "${YELLOW}📝 Создание REQUIREMENTS.md...${NC}"
cat > "$PACKAGE_ROOT/REQUIREMENTS.md" << 'REQUIREMENTS_EOF'
# ТРЕБОВАНИЯ ДЛЯ УСТАНОВКИ REHABCENTER

**Версия:** 4.0  
**Дата:** $(date +"%Y-%m-%d")

---

## СИСТЕМНЫЕ ТРЕБОВАНИЯ

### Операционная система

- **Windows:** 10 (64-bit) или выше
- **Linux:** Ubuntu 20.04+ / Debian 11+ / CentOS 8+
- **macOS:** 10.15 (Catalina) или выше

### Программное обеспечение

#### Обязательное:

1. **Docker Desktop** (Windows/Mac) или **Docker Engine + Docker Compose** (Linux)
   - Минимальная версия: Docker 20.10+
   - Рекомендуемая версия: Docker 24.0+
   - Скачать: https://www.docker.com/products/docker-desktop

#### Опциональное (для разработки):

1. **.NET 8.0 SDK** (для разработки backend)
   - Скачать: https://dotnet.microsoft.com/download/dotnet/8.0

2. **Node.js 18+** (для разработки frontend)
   - Скачать: https://nodejs.org/

3. **Git** (для работы с версиями)
   - Скачать: https://git-scm.com/

### Аппаратные требования

#### Минимальные:

- **Процессор:** 2 ядра (x64)
- **RAM:** 4 GB
- **Диск:** 10 GB свободного места
- **Сеть:** Подключение к интернету (для первоначальной загрузки образов)

#### Рекомендуемые:

- **Процессор:** 4+ ядра (x64)
- **RAM:** 8 GB или более
- **Диск:** 20 GB свободного места (SSD рекомендуется)
- **Сеть:** Стабильное подключение к интернету

### Порты (должны быть свободны)

- **5432** - PostgreSQL
- **5000** - Backend API
- **5173** или **3000** - Frontend
- **15672** - RabbitMQ Management (опционально)
- **6379** - Redis (опционально)
- **3001** - Grafana (опционально)
- **9090** - Prometheus (опционально)

---

## ПРИЛОЖЕНИЯ В DOCKER

### Основные сервисы:

1. **PostgreSQL 16** - База данных
2. **Backend API** - ASP.NET Core 8.0
3. **Frontend** - React 18 + Vite

### Опциональные сервисы:

4. **Redis 7** - Кеширование
5. **RabbitMQ 3** - Очереди сообщений (CAP)
6. **Prometheus** - Сбор метрик
7. **Grafana** - Визуализация метрик
8. **n8n** - Автоматизация workflow

---

## ПРОВЕРКА УСТАНОВКИ

### 1. Проверка Docker

```bash
docker --version
docker-compose --version
```

Ожидаемый результат:
- Docker version 20.10+ или выше
- Docker Compose version 2.0+ или выше

### 2. Проверка портов

```bash
netstat -an | grep -E "5432|5000|5173"
```

Порты должны быть свободны (не должны использоваться другими приложениями)

### 3. Проверка дискового пространства

```bash
df -h
```

Убедитесь, что есть минимум 10 GB свободного места

---

## УСТАНОВКА ЗАВИСИМОСТЕЙ

### Linux (Ubuntu/Debian):

```bash
# Обновление системы
sudo apt-get update

# Установка Docker
curl -fsSL https://get.docker.com -o get-docker.sh
sudo sh get-docker.sh

# Установка Docker Compose
sudo apt-get install -y docker-compose-plugin

# Добавление пользователя в группу docker
sudo usermod -aG docker $USER
newgrp docker
```

### Windows/macOS:

1. Скачайте Docker Desktop: https://www.docker.com/products/docker-desktop
2. Установите Docker Desktop
3. Запустите Docker Desktop

---

## ПРОВЕРКА ГОТОВНОСТИ

Выполните следующие команды для проверки готовности системы:

```bash
# Проверка Docker
docker --version
docker-compose --version

# Проверка запуска контейнера
docker run hello-world

# Проверка портов (должны быть свободны)
netstat -an | grep -E "5432|5000|5173"
```

Если все команды выполнены успешно, система готова к установке RehabCenter.

---

**Обновлено:** $(date +"%Y-%m-%d %H:%M:%S")
REQUIREMENTS_EOF

# Подстановка даты
sed -i "s/\$(date +\"%Y-%m-%d\")/$(date +"%Y-%m-%d")/g" "$PACKAGE_ROOT/REQUIREMENTS.md"
sed -i "s/\$(date +\"%Y-%m-%d %H:%M:%S\")/$(date +"%Y-%m-%d %H:%M:%S")/g" "$PACKAGE_ROOT/REQUIREMENTS.md"

# Итоговый отчет
echo ""
echo -e "${GREEN}════════════════════════════════════════${NC}"
echo -e "${GREEN}  УСТАНОВОЧНЫЙ ПАКЕТ СОЗДАН${NC}"
echo -e "${GREEN}════════════════════════════════════════${NC}"
echo ""
echo -e "${CYAN}📦 Расположение:${NC}"
echo "   $PACKAGE_ROOT"
echo ""
echo -e "${YELLOW}📊 Статистика:${NC}"
echo -e "   Файлов: $FILES_COPIED"
echo -e "   Директорий: $DIRS_COPIED"
echo -e "   Размер: $((SIZE_BYTES / 1024 / 1024)) MB"
echo ""
echo -e "${CYAN}✅ Созданные файлы:${NC}"
echo -e "   - INSTALLATION.md (инструкция по установке)"
echo -e "   - README.md (описание пакета)"
echo -e "   - REQUIREMENTS.md (требования)"
echo ""
echo -e "${YELLOW}🚀 Следующие шаги:${NC}"
echo -e "   1. Скопируйте папку $OUTPUT_DIR на целевой ПК"
echo -e "   2. Следуйте инструкциям в INSTALLATION.md"
echo ""

