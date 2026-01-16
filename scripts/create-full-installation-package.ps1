# Скрипт для создания полной копии приложения для установки на другом ПК
# Автор: AI Assistant
# Дата: 12.01.2025

param(
    [string]$OutputDir = ".\INSTALLATION_PACKAGE",
    [switch]$IncludeBackups = $false,
    [switch]$IncludeUploads = $false,
    [switch]$IncludeNodeModules = $false,
    [switch]$IncludeBinObj = $false
)

$ErrorActionPreference = "Stop"

Write-Host "════════════════════════════════════════" -ForegroundColor Green
Write-Host "  СОЗДАНИЕ ПОЛНОЙ КОПИИ ПРИЛОЖЕНИЯ" -ForegroundColor Green
Write-Host "════════════════════════════════════════" -ForegroundColor Green
Write-Host ""

$scriptPath = Split-Path -Parent $MyInvocation.MyCommand.Path
$projectRoot = Split-Path -Parent $scriptPath

# Создаем выходную директорию
$packageRoot = Join-Path $projectRoot $OutputDir
if (Test-Path $packageRoot) {
    Write-Host "⚠️  Директория $OutputDir уже существует. Удаление..." -ForegroundColor Yellow
    Remove-Item -Path $packageRoot -Recurse -Force
}
New-Item -ItemType Directory -Path $packageRoot -Force | Out-Null

Write-Host "📦 Создание установочного пакета в: $packageRoot" -ForegroundColor Cyan
Write-Host ""

# Счетчики
$stats = @{
    FilesCopied = 0
    DirectoriesCopied = 0
    SizeBytes = 0
}

# Функция для копирования директории с фильтрацией
function Copy-DirectoryWithFilter {
    param(
        [string]$Source,
        [string]$Destination,
        [string[]]$ExcludePatterns = @()
    )
    
    if (-not (Test-Path $Source)) {
        Write-Host "  ⚠️  Источник не найден: $Source" -ForegroundColor Yellow
        return
    }
    
    $destParent = Split-Path -Parent $Destination
    if (-not (Test-Path $destParent)) {
        New-Item -ItemType Directory -Path $destParent -Force | Out-Null
    }
    
    $sourceName = Split-Path -Leaf $Source
    $destPath = Join-Path $Destination $sourceName
    
    Write-Host "  📁 Копирование: $sourceName" -ForegroundColor Gray
    
    # Используем robocopy для лучшей производительности
    $excludeArgs = $ExcludePatterns | ForEach-Object { "/XD $_" }
    $excludeArgsString = if ($excludeArgs) { $excludeArgs -join " " } else { "" }
    
    $robocopyArgs = @(
        "`"$Source`""
        "`"$destPath`""
        "/E"
        "/NFL"
        "/NDL"
        "/NJH"
        "/NJS"
        "/NC"
        "/NS"
        "/NP"
    )
    
    if ($excludeArgsString) {
        $robocopyArgs += $excludeArgsString.Split(" ")
    }
    
    $result = & robocopy @robocopyArgs 2>&1
    $exitCode = $LASTEXITCODE
    
    # Robocopy возвращает код > 7 при ошибке, 0-7 - успех (0 = ничего не копировать, 1-7 = успешно)
    if ($exitCode -ge 8) {
        Write-Host "    ❌ Ошибка копирования: $Source" -ForegroundColor Red
    } else {
        $stats.DirectoriesCopied++
        # Подсчитываем размер
        if (Test-Path $destPath) {
            $size = (Get-ChildItem -Path $destPath -Recurse -File -ErrorAction SilentlyContinue | 
                Measure-Object -Property Length -Sum).Sum
            $stats.SizeBytes += $size
            $stats.FilesCopied += (Get-ChildItem -Path $destPath -Recurse -File -ErrorAction SilentlyContinue).Count
        }
    }
}

# 1. Backend
Write-Host "1️⃣  Копирование Backend..." -ForegroundColor Yellow
$backendExclude = @("bin", "obj", "TestResults", "backups")
if ($IncludeBinObj) {
    $backendExclude = $backendExclude | Where-Object { $_ -ne "bin" -and $_ -ne "obj" }
}
Copy-DirectoryWithFilter -Source "$projectRoot\backend" -Destination $packageRoot -ExcludePatterns $backendExclude

# 2. Frontend
Write-Host "2️⃣  Копирование Frontend..." -ForegroundColor Yellow
$frontendExclude = @("node_modules", "dist", ".next", "build")
if ($IncludeNodeModules) {
    $frontendExclude = $frontendExclude | Where-Object { $_ -ne "node_modules" }
}
Copy-DirectoryWithFilter -Source "$projectRoot\frontend" -Destination $packageRoot -ExcludePatterns $frontendExclude

# 3. Docker конфигурация
Write-Host "3️⃣  Копирование Docker конфигурации..." -ForegroundColor Yellow
$dockerFiles = @("docker-compose.yml", "docker-compose.production.yml", "local.env")
foreach ($file in $dockerFiles) {
    $sourcePath = Join-Path $projectRoot $file
    if (Test-Path $sourcePath) {
        Copy-Item -Path $sourcePath -Destination $packageRoot -Force
        $stats.FilesCopied++
        Write-Host "  ✅ $file" -ForegroundColor Gray
    }
}

# 4. Скрипты
Write-Host "4️⃣  Копирование скриптов..." -ForegroundColor Yellow
Copy-DirectoryWithFilter -Source "$projectRoot\scripts" -Destination $packageRoot

# 5. Инициализация БД
Write-Host "5️⃣  Копирование скриптов инициализации БД..." -ForegroundColor Yellow
if (Test-Path "$projectRoot\init-scripts") {
    Copy-DirectoryWithFilter -Source "$projectRoot\init-scripts" -Destination $packageRoot
}

# 6. Мониторинг
Write-Host "6️⃣  Копирование конфигурации мониторинга..." -ForegroundColor Yellow
if (Test-Path "$projectRoot\monitoring") {
    Copy-DirectoryWithFilter -Source "$projectRoot\monitoring" -Destination $packageRoot
}

# 7. Автоматизация
Write-Host "7️⃣  Копирование конфигурации автоматизации..." -ForegroundColor Yellow
if (Test-Path "$projectRoot\automation") {
    Copy-DirectoryWithFilter -Source "$projectRoot\automation" -Destination $packageRoot
}

# 8. Резервные копии (опционально)
if ($IncludeBackups) {
    Write-Host "8️⃣  Копирование резервных копий..." -ForegroundColor Yellow
    if (Test-Path "$projectRoot\backups") {
        Copy-DirectoryWithFilter -Source "$projectRoot\backups" -Destination $packageRoot
    }
}

# 9. Uploads (опционально)
if ($IncludeUploads) {
    Write-Host "9️⃣  Копирование файлов uploads..." -ForegroundColor Yellow
    if (Test-Path "$projectRoot\uploads") {
        Copy-DirectoryWithFilter -Source "$projectRoot\uploads" -Destination $packageRoot
    }
}

# 10. Важные файлы документации
Write-Host "🔟 Копирование документации..." -ForegroundColor Yellow
$docFiles = @(
    "README_ФИНАЛЬНЫЙ.md",
    "V4.0_README.md",
    "DEPLOYMENT_GUIDE.md",
    "ARCHITECTURE.md",
    "BACKUP_INSTRUCTIONS.md",
    "DOCKER_START_INSTRUCTIONS.md",
    "ПЛАН_ПОКРЫТИЯ_ЮНИТ_ТЕСТАМИ.md",
    "TEST_RESULTS_COMPLETE.md",
    "STATUS_IMPLEMENTATION.md"
)

foreach ($doc in $docFiles) {
    $sourcePath = Join-Path $projectRoot $doc
    if (Test-Path $sourcePath) {
        Copy-Item -Path $sourcePath -Destination $packageRoot -Force
        $stats.FilesCopied++
        Write-Host "  ✅ $doc" -ForegroundColor Gray
    }
}

# 11. Создание основной инструкции по установке
Write-Host "📝 Создание INSTALLATION.md..." -ForegroundColor Yellow
$installationGuide = @"
# ИНСТРУКЦИЯ ПО УСТАНОВКЕ REHABCENTER

**Версия:** 4.0  
**Дата создания:** $(Get-Date -Format "yyyy-MM-dd")

---

## 📦 СОДЕРЖИМОЕ ПАКЕТА

Этот установочный пакет содержит полную копию приложения RehabCenter для установки на новом компьютере.

### Структура пакета:

\`\`\`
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

$(if ($IncludeBackups) { "├── backups/                    # Резервные копии БД`n" })
$(if ($IncludeUploads) { "└── uploads/                    # Загруженные файлы`n" })
\`\`\`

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
\`\`\`bash
# Обновление системы
sudo apt-get update
sudo apt-get install -y apt-transport-https ca-certificates curl gnupg lsb-release

# Добавление Docker репозитория
curl -fsSL https://download.docker.com/linux/ubuntu/gpg | sudo gpg --dearmor -o /usr/share/keyrings/docker-archive-keyring.gpg
echo "deb [arch=amd64 signed-by=/usr/share/keyrings/docker-archive-keyring.gpg] https://download.docker.com/linux/ubuntu \$(lsb_release -cs) stable" | sudo tee /etc/apt/sources.list.d/docker.list > /dev/null

# Установка Docker
sudo apt-get update
sudo apt-get install -y docker-ce docker-ce-cli containerd.io docker-compose-plugin

# Добавление пользователя в группу docker
sudo usermod -aG docker \$USER
newgrp docker
\`\`\`

#### macOS:
1. Скачайте Docker Desktop с https://www.docker.com/products/docker-desktop
2. Установите и запустите Docker Desktop

### Шаг 2: Подготовка пакета

1. **Распакуйте архив** в удобное место (например, `C:\rehabcenter` или `/opt/rehabcenter`)

2. **Откройте терминал** в директории с распакованным пакетом

3. **Настройте переменные окружения** (опционально):
   \`\`\`powershell
   # Windows PowerShell
   Copy-Item local.env .env
   # Отредактируйте .env при необходимости
   \`\`\`
   
   \`\`\`bash
   # Linux/macOS
   cp local.env .env
   # Отредактируйте .env при необходимо
   \`\`\`

### Шаг 3: Запуск приложения

#### Вариант 1: Автоматический запуск (рекомендуется)

**Windows PowerShell:**
\`\`\`powershell
.\scripts\start-application.ps1
\`\`\`

**Linux/macOS:**
\`\`\`bash
chmod +x scripts/start-application.sh
./scripts/start-application.sh
\`\`\`

#### Вариант 2: Ручной запуск

\`\`\`powershell
# Windows PowerShell или Linux/macOS
docker-compose up -d --build
\`\`\`

### Шаг 4: Ожидание запуска

При первом запуске Docker загрузит необходимые образы и создаст контейнеры. Это может занять **5-15 минут** в зависимости от скорости интернета.

Проверка статуса:
\`\`\`powershell
docker-compose ps
\`\`\`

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

\`\`\`env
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
\`\`\`

**⚠️ ВАЖНО:** В production измените пароли и секретные ключи!

### Восстановление базы данных

Если у вас есть резервная копия базы данных:

\`\`\`powershell
# Windows PowerShell
.\scripts\restore-database.ps1 -BackupPath "backups\rehabcenter_backup_*.sql"
\`\`\`

\`\`\`bash
# Linux/macOS
./scripts/restore-database.sh backups/rehabcenter_backup_*.sql
\`\`\`

### Проверка работы

1. **Проверка контейнеров:**
   \`\`\`powershell
   docker-compose ps
   \`\`\`
   
   Все контейнеры должны быть в состоянии "Up"

2. **Проверка логов:**
   \`\`\`powershell
   docker-compose logs api
   docker-compose logs db
   \`\`\`

3. **Проверка API:**
   \`\`\`powershell
   curl http://localhost:5000/health
   \`\`\`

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

### Проблема: Ошибки компиляции

**Решение:**
1. Убедитесь, что установлен .NET 8.0 SDK (для backend)
2. Убедитесь, что установлен Node.js 18+ (для frontend)
3. Попробуйте пересобрать: `docker-compose build --no-cache`
4. Проверьте логи: `docker-compose logs api`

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

**Обновлено:** $(Get-Date -Format "yyyy-MM-dd HH:mm:ss")  
**Версия пакета:** 4.0

"@

$installationGuide | Out-File -FilePath "$packageRoot\INSTALLATION.md" -Encoding UTF8

# 12. Создание README
Write-Host "📝 Создание README.md..." -ForegroundColor Yellow
$readme = @"
# REHABCENTER - УСТАНОВОЧНЫЙ ПАКЕТ

**Версия:** 4.0  
**Дата:** $(Get-Date -Format "yyyy-MM-dd")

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

**Размер пакета:** ~$([math]::Round($stats.SizeBytes / 1MB, 2)) MB  
**Файлов скопировано:** $($stats.FilesCopied)  
**Директорий скопировано:** $($stats.DirectoriesCopied)

"@

$readme | Out-File -FilePath "$packageRoot\README.md" -Encoding UTF8

# 13. Создание списка требований
Write-Host "📝 Создание REQUIREMENTS.md..." -ForegroundColor Yellow
$requirements = @"
# ТРЕБОВАНИЯ ДЛЯ УСТАНОВКИ REHABCENTER

**Версия:** 4.0  
**Дата:** $(Get-Date -Format "yyyy-MM-dd")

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

\`\`\`powershell
docker --version
docker-compose --version
\`\`\`

Ожидаемый результат:
- Docker version 20.10+ или выше
- Docker Compose version 2.0+ или выше

### 2. Проверка портов

\`\`\`powershell
# Windows
netstat -an | findstr "5432 5000 5173"

# Linux/macOS
netstat -an | grep -E "5432|5000|5173"
\`\`\`

Порты должны быть свободны (не должны использоваться другими приложениями)

### 3. Проверка дискового пространства

\`\`\`powershell
# Windows
Get-PSDrive C | Select-Object Used,Free

# Linux/macOS
df -h
\`\`\`

Убедитесь, что есть минимум 10 GB свободного места

---

## УСТАНОВКА ЗАВИСИМОСТЕЙ

### Windows:

1. Скачайте Docker Desktop: https://www.docker.com/products/docker-desktop
2. Установите Docker Desktop
3. Запустите Docker Desktop и дождитесь запуска

### Linux (Ubuntu/Debian):

\`\`\`bash
# Обновление системы
sudo apt-get update

# Установка Docker
curl -fsSL https://get.docker.com -o get-docker.sh
sudo sh get-docker.sh

# Установка Docker Compose
sudo apt-get install -y docker-compose-plugin

# Добавление пользователя в группу docker
sudo usermod -aG docker \$USER
newgrp docker
\`\`\`

### macOS:

1. Скачайте Docker Desktop: https://www.docker.com/products/docker-desktop
2. Установите Docker Desktop
3. Запустите Docker Desktop

---

## ПРОВЕРКА ГОТОВНОСТИ

Выполните следующие команды для проверки готовности системы:

\`\`\`powershell
# Проверка Docker
docker --version
docker-compose --version

# Проверка запуска контейнера
docker run hello-world

# Проверка портов (должны быть свободны)
netstat -an | findstr "5432 5000 5173"
\`\`\`

Если все команды выполнены успешно, система готова к установке RehabCenter.

---

**Обновлено:** $(Get-Date -Format "yyyy-MM-dd HH:mm:ss")

"@

$requirements | Out-File -FilePath "$packageRoot\REQUIREMENTS.md" -Encoding UTF8

# Итоговый отчет
Write-Host ""
Write-Host "════════════════════════════════════════" -ForegroundColor Green
Write-Host "  УСТАНОВОЧНЫЙ ПАКЕТ СОЗДАН" -ForegroundColor Green
Write-Host "════════════════════════════════════════" -ForegroundColor Green
Write-Host ""
Write-Host "📦 Расположение:" -ForegroundColor Cyan
Write-Host "   $packageRoot" -ForegroundColor White
Write-Host ""
Write-Host "📊 Статистика:" -ForegroundColor Yellow
Write-Host "   Файлов: $($stats.FilesCopied)" -ForegroundColor White
Write-Host "   Директорий: $($stats.DirectoriesCopied)" -ForegroundColor White
Write-Host "   Размер: $([math]::Round($stats.SizeBytes / 1MB, 2)) MB" -ForegroundColor White
Write-Host ""
Write-Host "✅ Созданные файлы:" -ForegroundColor Cyan
Write-Host "   - INSTALLATION.md (инструкция по установке)" -ForegroundColor White
Write-Host "   - README.md (описание пакета)" -ForegroundColor White
Write-Host "   - REQUIREMENTS.md (требования)" -ForegroundColor White
Write-Host ""
Write-Host "🚀 Следующие шаги:" -ForegroundColor Yellow
Write-Host "   1. Скопируйте папку $OutputDir на целевой ПК" -ForegroundColor White
Write-Host "   2. Следуйте инструкциям в INSTALLATION.md" -ForegroundColor White
Write-Host ""

