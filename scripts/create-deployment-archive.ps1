# Скрипт для создания полного архива для установки на другом ПК
# Включает: код, конфигурацию, резервные копии БД, файлы uploads

param(
    [string]$OutputPath = ".\deployment-archive",
    [switch]$IncludeBackups = $true,
    [switch]$IncludeUploads = $true,
    [switch]$ExportDatabase = $true
)

$ErrorActionPreference = "Stop"

Write-Host "========================================" -ForegroundColor Cyan
Write-Host "Создание архива для установки" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host ""

# Создаём временную директорию для архива
$timestamp = Get-Date -Format "yyyyMMdd_HHmmss"
$archiveName = "rehabcenter-deployment-$timestamp"
$tempDir = Join-Path $env:TEMP $archiveName
$finalArchive = Join-Path $OutputPath "$archiveName.zip"

if (Test-Path $tempDir) {
    Remove-Item $tempDir -Recurse -Force
}
New-Item -ItemType Directory -Path $tempDir -Force | Out-Null

Write-Host "[1/8] Создание структуры архива..." -ForegroundColor Yellow
$archiveRoot = Join-Path $tempDir "rehabcenter"
New-Item -ItemType Directory -Path $archiveRoot -Force | Out-Null

# 1. Экспорт базы данных
if ($ExportDatabase) {
    Write-Host "[2/8] Экспорт базы данных..." -ForegroundColor Yellow
    
    $dbBackupDir = Join-Path $archiveRoot "database-backup"
    New-Item -ItemType Directory -Path $dbBackupDir -Force | Out-Null
    
    try {
        # Проверяем, запущен ли контейнер БД
        $dbContainer = docker ps --filter "name=rehabcenter-db" --format "{{.Names}}"
        
        if ($dbContainer -eq "rehabcenter-db") {
            Write-Host "  Экспорт основной БД (rehabcenter)..." -ForegroundColor Gray
            $dbBackupFile = Join-Path $dbBackupDir "rehabcenter_backup_$timestamp.sql"
            
            docker exec -e PGCLIENTENCODING=UTF8 rehabcenter-db pg_dump `
                -U postgres `
                -d rehabcenter `
                --encoding=UTF8 `
                --no-owner `
                --no-privileges `
                --clean `
                --if-exists | Out-File -FilePath $dbBackupFile -Encoding UTF8
            
            if ($LASTEXITCODE -eq 0) {
                $fileSize = (Get-Item $dbBackupFile).Length / 1MB
                Write-Host "  ✅ Бэкап БД создан: $([math]::Round($fileSize, 2)) MB" -ForegroundColor Green
            } else {
                Write-Host "  ⚠️ Не удалось создать бэкап БД (контейнер может быть не запущен)" -ForegroundColor Yellow
            }
            
            # Экспорт БД n8n (если существует)
            Write-Host "  Экспорт БД n8n (если существует)..." -ForegroundColor Gray
            $n8nBackupFile = Join-Path $dbBackupDir "n8n_backup_$timestamp.sql"
            
            docker exec -e PGCLIENTENCODING=UTF8 rehabcenter-db psql `
                -U postgres `
                -lqt | Select-String -Pattern "^\s*n8n\s" | Out-Null
            
            if ($?) {
                docker exec -e PGCLIENTENCODING=UTF8 rehabcenter-db pg_dump `
                    -U postgres `
                    -d n8n `
                    --encoding=UTF8 `
                    --no-owner `
                    --no-privileges `
                    --clean `
                    --if-exists | Out-File -FilePath $n8nBackupFile -Encoding UTF8
                
                if ($LASTEXITCODE -eq 0) {
                    Write-Host "  ✅ Бэкап n8n создан" -ForegroundColor Green
                }
            } else {
                Write-Host "  ⚠️ БД n8n не найдена, пропускаем" -ForegroundColor Gray
            }
        } else {
            Write-Host "  ⚠️ Контейнер БД не запущен, пропускаем экспорт" -ForegroundColor Yellow
        }
    } catch {
        Write-Host "  ⚠️ Ошибка при экспорте БД: $_" -ForegroundColor Yellow
    }
}

# 2. Копирование кода frontend (исключая node_modules)
Write-Host "[3/8] Копирование frontend..." -ForegroundColor Yellow
$frontendSource = ".\frontend"
$frontendDest = Join-Path $archiveRoot "frontend"

if (Test-Path $frontendSource) {
    robocopy $frontendSource $frontendDest /E /XD node_modules bin obj .next dist build /NFL /NDL /NJH /NJS /NP
    Write-Host "  ✅ Frontend скопирован" -ForegroundColor Green
} else {
    Write-Host "  ⚠️ Папка frontend не найдена" -ForegroundColor Yellow
}

# 3. Копирование кода backend (исключая bin, obj)
Write-Host "[4/8] Копирование backend..." -ForegroundColor Yellow
$backendSource = ".\backend"
$backendDest = Join-Path $archiveRoot "backend"

if (Test-Path $backendSource) {
    robocopy $backendSource $backendDest /E /XD bin obj .vs .idea /NFL /NDL /NJH /NJS /NP
    Write-Host "  ✅ Backend скопирован" -ForegroundColor Green
} else {
    Write-Host "  ⚠️ Папка backend не найдена" -ForegroundColor Yellow
}

# 4. Копирование Docker конфигурации
Write-Host "[5/8] Копирование Docker конфигурации..." -ForegroundColor Yellow
$dockerFiles = @(
    "docker-compose.yml",
    "docker-compose.production.yml",
    "docker-compose.production.example.yml",
    "docker-compose.monitoring.yml",
    "docker-compose.network.yml"
)

foreach ($file in $dockerFiles) {
    if (Test-Path $file) {
        Copy-Item $file -Destination $archiveRoot -Force
    }
}

# Копирование Dockerfile'ов
$dockerfiles = Get-ChildItem -Path . -Filter "Dockerfile*" -Recurse -File | Where-Object {
    $_.FullName -notmatch "node_modules" -and 
    $_.FullName -notmatch "\.vs" -and
    $_.FullName -notmatch "bin" -and
    $_.FullName -notmatch "obj"
}

foreach ($df in $dockerfiles) {
    $relativePath = $df.FullName.Replace((Get-Location).Path + "\", "")
    $destPath = Join-Path $archiveRoot $relativePath
    $destDir = Split-Path $destPath -Parent
    if (-not (Test-Path $destDir)) {
        New-Item -ItemType Directory -Path $destDir -Force | Out-Null
    }
    Copy-Item $df.FullName -Destination $destPath -Force
}

Write-Host "  ✅ Docker конфигурация скопирована" -ForegroundColor Green

# 5. Копирование скриптов
Write-Host "[6/8] Копирование скриптов..." -ForegroundColor Yellow
$scriptsSource = ".\scripts"
$scriptsDest = Join-Path $archiveRoot "scripts"

if (Test-Path $scriptsSource) {
    robocopy $scriptsSource $scriptsDest /E /NFL /NDL /NJH /NJS /NP
    Write-Host "  ✅ Скрипты скопированы" -ForegroundColor Green
} else {
    Write-Host "  ⚠️ Папка scripts не найдена" -ForegroundColor Yellow
}

# 6. Копирование конфигурационных файлов
Write-Host "[7/8] Копирование конфигурационных файлов..." -ForegroundColor Yellow
$configFiles = @(
    "README.md",
    "INSTALLATION_GUIDE.md",
    "QUICK_START.md",
    "BACKUP_RESTORE_VERIFICATION.md",
    "ИНСТРУКЦИЯ_УСТАНОВКИ.md",
    "ИНСТРУКЦИЯ_ПО_ДАННЫМ.md"
)

foreach ($file in $configFiles) {
    if (Test-Path $file) {
        Copy-Item $file -Destination $archiveRoot -Force
    }
}

# Копирование init-scripts
$initScriptsSource = ".\init-scripts"
$initScriptsDest = Join-Path $archiveRoot "init-scripts"

if (Test-Path $initScriptsSource) {
    robocopy $initScriptsSource $initScriptsDest /E /NFL /NDL /NJH /NJS /NP
}

# Копирование monitoring конфигурации
$monitoringSource = ".\monitoring"
$monitoringDest = Join-Path $archiveRoot "monitoring"

if (Test-Path $monitoringSource) {
    robocopy $monitoringSource $monitoringDest /E /NFL /NDL /NJH /NJS /NP
}

# Копирование automation
$automationSource = ".\automation"
$automationDest = Join-Path $archiveRoot "automation"

if (Test-Path $automationSource) {
    robocopy $automationSource $automationDest /E /NFL /NDL /NJH /NJS /NP
}

Write-Host "  ✅ Конфигурационные файлы скопированы" -ForegroundColor Green

# 7. Копирование резервных копий (опционально)
if ($IncludeBackups) {
    Write-Host "[8/8] Копирование резервных копий..." -ForegroundColor Yellow
    $backupsSource = ".\backups"
    $backupsDest = Join-Path $archiveRoot "backups"
    
    if (Test-Path $backupsSource) {
        $backupFiles = Get-ChildItem -Path $backupsSource -Recurse -File | Measure-Object
        if ($backupFiles.Count -gt 0) {
            robocopy $backupsSource $backupsDest /E /NFL /NDL /NJH /NJS /NP
            Write-Host "  ✅ Резервные копии скопированы ($($backupFiles.Count) файлов)" -ForegroundColor Green
        } else {
            Write-Host "  ⚠️ Папка backups пуста" -ForegroundColor Gray
        }
    } else {
        Write-Host "  ⚠️ Папка backups не найдена" -ForegroundColor Gray
    }
}

# 8. Копирование файлов uploads (опционально)
if ($IncludeUploads) {
    Write-Host "[9/8] Копирование файлов uploads..." -ForegroundColor Yellow
    $uploadsSource = ".\uploads"
    $uploadsDest = Join-Path $archiveRoot "uploads"
    
    if (Test-Path $uploadsSource) {
        $uploadFiles = Get-ChildItem -Path $uploadsSource -Recurse -File | Measure-Object
        if ($uploadFiles.Count -gt 0) {
            robocopy $uploadsSource $uploadsDest /E /NFL /NDL /NJH /NJS /NP
            Write-Host "  ✅ Файлы uploads скопированы ($($uploadFiles.Count) файлов)" -ForegroundColor Green
        } else {
            Write-Host "  ⚠️ Папка uploads пуста" -ForegroundColor Gray
        }
    } else {
        Write-Host "  ⚠️ Папка uploads не найдена" -ForegroundColor Gray
    }
}

# Создание инструкции по установке
Write-Host "[10/10] Создание инструкции по установке..." -ForegroundColor Yellow
$installInstructions = @"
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

- Docker Desktop (Windows/Mac) или Docker + Docker Compose (Linux)
- Минимум 4 GB RAM
- 10 GB свободного места на диске

### Шаги установки

1. **Распакуйте архив** в удобное место (например, `C:\rehabcenter`)

2. **Откройте терминал** в папке с распакованным архивом

3. **Восстановите базу данных** (если есть бэкап):

   ```powershell
   # Windows PowerShell
   .\scripts\restore-database.ps1 -BackupPath "database-backup\rehabcenter_backup_*.sql"
   
   # Или вручную:
   Get-Content database-backup\rehabcenter_backup_*.sql | docker exec -i rehabcenter-db psql -U postgres -d rehabcenter
   ```

4. **Запустите приложение**:

   ```powershell
   docker-compose up -d
   ```

5. **Дождитесь запуска** всех сервисов (может занять 2-5 минут при первом запуске)

6. **Откройте в браузере**:
   - Frontend: http://localhost:5173
   - API: http://localhost:5000
   - Grafana: http://localhost:3000 (admin/admin)
   - RabbitMQ Management: http://localhost:15672 (admin/admin)
   - n8n: http://localhost:5678 (admin/admin)

## 📋 Подробная установка

### 1. Восстановление базы данных

Если в архиве есть резервные копии БД в папке `database-backup/`:

```powershell
# Остановите контейнеры (если запущены)
docker-compose down

# Восстановите основную БД
Get-Content database-backup\rehabcenter_backup_*.sql | docker exec -i rehabcenter-db psql -U postgres -d rehabcenter

# Восстановите БД n8n (если есть)
Get-Content database-backup\n8n_backup_*.sql | docker exec -i rehabcenter-db psql -U postgres -d n8n
```

### 2. Восстановление файлов uploads

Если в архиве есть папка `uploads/`:

```powershell
# Скопируйте файлы в контейнер (после запуска)
docker cp uploads/. rehabcenter-api:/app/uploads/
```

Или используйте volume mapping в docker-compose.yml (уже настроено).

### 3. Настройка окружения

Для production окружения создайте файл `.env` или используйте `docker-compose.production.yml`.

Важные переменные:
- `JWT__Secret` - секретный ключ для JWT (измените на свой!)
- `POSTGRES_PASSWORD` - пароль БД (измените на свой!)
- `RABBITMQ_DEFAULT_PASS` - пароль RabbitMQ (измените на свой!)

### 4. Проверка установки

```powershell
# Проверьте статус контейнеров
docker-compose ps

# Проверьте логи API
docker logs rehabcenter-api

# Проверьте логи Frontend
docker logs rehabcenter-frontend

# Проверьте здоровье БД
docker exec rehabcenter-db pg_isready -U postgres
```

## 🔧 Устранение проблем

### Проблема: Контейнеры не запускаются

1. Проверьте, что Docker запущен
2. Проверьте логи: `docker-compose logs`
3. Проверьте порты: убедитесь, что порты 5000, 5173, 5432 свободны

### Проблема: БД не восстанавливается

1. Убедитесь, что контейнер БД запущен: `docker ps`
2. Проверьте кодировку SQL файла (должна быть UTF-8)
3. Проверьте логи: `docker logs rehabcenter-db`

### Проблема: Frontend не подключается к API

1. Проверьте, что API запущен: `docker logs rehabcenter-api`
2. Проверьте переменные окружения в `docker-compose.yml`
3. Проверьте сеть Docker: `docker network ls`

## 📞 Поддержка

При возникновении проблем:
1. Проверьте логи всех сервисов
2. Убедитесь, что все требования выполнены
3. Проверьте документацию в папке проекта

## 📝 Примечания

- При первом запуске приложение создаст необходимые таблицы и данные
- Резервные копии БД в папке `database-backup/` содержат все данные на момент создания архива
- Файлы uploads (если включены) содержат все загруженные документы и медиафайлы
- Все пароли по умолчанию указаны в `docker-compose.yml` - измените их для production!

---
Дата создания архива: $timestamp
"@

$installInstructions | Out-File -FilePath (Join-Path $archiveRoot "INSTALLATION.md") -Encoding UTF8

# Создание ZIP архива
Write-Host "[11/11] Создание ZIP архива..." -ForegroundColor Yellow

if (-not (Test-Path $OutputPath)) {
    New-Item -ItemType Directory -Path $OutputPath -Force | Out-Null
}

# Используем Compress-Archive
Compress-Archive -Path "$tempDir\*" -DestinationPath $finalArchive -Force

$archiveSize = (Get-Item $finalArchive).Length / 1MB

Write-Host ""
Write-Host "========================================" -ForegroundColor Green
Write-Host "✅ Архив успешно создан!" -ForegroundColor Green
Write-Host "========================================" -ForegroundColor Green
Write-Host "Путь: $finalArchive" -ForegroundColor Cyan
Write-Host "Размер: $([math]::Round($archiveSize, 2)) MB" -ForegroundColor Cyan
Write-Host ""
Write-Host "Следующие шаги:" -ForegroundColor Yellow
Write-Host "1. Скопируйте архив на другой ПК" -ForegroundColor White
Write-Host "2. Распакуйте архив" -ForegroundColor White
Write-Host "3. Следуйте инструкциям в INSTALLATION.md" -ForegroundColor White
Write-Host ""

# Очистка временной директории
Remove-Item $tempDir -Recurse -Force

