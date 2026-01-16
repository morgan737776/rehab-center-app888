# Инструкция по восстановлению данных из резервной копии

## Автоматическое восстановление

Используйте PowerShell скрипт для автоматического восстановления:

```powershell
.\scripts\restore-database.ps1 -BackupPath "backups/backup_20251113_142646"
```

### Параметры скрипта:

- `-BackupPath` (обязательный) - путь к папке с резервной копией
- `-DatabaseName` (опционально) - имя базы данных (по умолчанию: `rehabcenter`)
- `-ContainerName` (опционально) - имя контейнера БД (по умолчанию: `rehabcenter-db`)
- `-ApiContainerName` (опционально) - имя контейнера API (по умолчанию: `rehabcenter-api`)

### Пример:

```powershell
.\scripts\restore-database.ps1 -BackupPath "backups/backup_20251113_142646"
```

## Ручное восстановление

Если автоматический скрипт не работает, выполните шаги вручную:

### 1. Остановка API

```powershell
docker-compose stop api
```

### 2. Завершение активных соединений

```powershell
docker exec rehabcenter-db psql -U postgres -d postgres -c "SELECT pg_terminate_backend(pid) FROM pg_stat_activity WHERE datname = 'rehabcenter' AND pid <> pg_backend_pid();"
```

### 3. Удаление и создание БД

```powershell
docker exec rehabcenter-db psql -U postgres -d postgres -c "DROP DATABASE IF EXISTS rehabcenter;"
docker exec rehabcenter-db psql -U postgres -d postgres -c "CREATE DATABASE rehabcenter WITH ENCODING 'UTF8' TEMPLATE template0;"
```

### 4. Восстановление данных

```powershell
Get-Content "backups/backup_20251113_142646/database.sql" -Encoding UTF8 | docker exec -i rehabcenter-db psql -U postgres -d rehabcenter
```

### 5. Добавление колонки CorrelationId

```powershell
docker exec rehabcenter-db psql -U postgres -d rehabcenter -c 'ALTER TABLE IF EXISTS "AuditLogs" ADD COLUMN IF NOT EXISTS "CorrelationId" VARCHAR(255) NULL;'
docker exec rehabcenter-db psql -U postgres -d rehabcenter -c 'CREATE INDEX IF NOT EXISTS "IX_AuditLogs_CorrelationId" ON "AuditLogs" ("CorrelationId") WHERE "CorrelationId" IS NOT NULL;'
```

### 6. Восстановление файлов uploads

```powershell
docker cp "backups/backup_20251113_142646/uploads" rehabcenter-api:/app/uploads_restore
docker exec rehabcenter-api sh -c "mkdir -p /app/uploads && cp -r /app/uploads_restore/* /app/uploads/ 2>/dev/null || true; rm -rf /app/uploads_restore"
```

### 7. Запуск API

```powershell
docker-compose start api
```

### 8. Проверка восстановления

```powershell
docker exec rehabcenter-db psql -U postgres -d rehabcenter -c 'SELECT COUNT(*) as patients FROM "Patients"; SELECT COUNT(*) as staff FROM "Staff"; SELECT COUNT(*) as appointments FROM "Appointments";'
```

## Устранение проблем

### Проблема: "database is being accessed by other users"

**Решение:** Остановите API и завершите все соединения к БД:
```powershell
docker-compose stop api
docker exec rehabcenter-db psql -U postgres -d postgres -c "SELECT pg_terminate_backend(pid) FROM pg_stat_activity WHERE datname = 'rehabcenter' AND pid <> pg_backend_pid();"
```

### Проблема: "ERROR: relation already exists"

**Решение:** Это нормально при частичном восстановлении. Полностью пересоздайте БД (см. шаги 2-3 выше).

### Проблема: Ошибки кодировки в SQL файле

**Решение:** Используйте `-Encoding UTF8` при чтении файла:
```powershell
Get-Content "backups/backup_20251113_142646/database.sql" -Encoding UTF8 | docker exec -i rehabcenter-db psql -U postgres -d rehabcenter
```

### Проблема: Файлы uploads не восстановлены

**Решение:** Скопируйте файлы вручную:
```powershell
# Проверьте структуру папки backups
ls "backups/backup_20251113_142646/uploads"

# Скопируйте файлы
docker cp "backups/backup_20251113_142646/uploads" rehabcenter-api:/app/uploads_restore
docker exec rehabcenter-api sh -c "mkdir -p /app/uploads/documents /app/uploads/messages && cp -r /app/uploads_restore/documents/* /app/uploads/documents/ 2>/dev/null || true; cp -r /app/uploads_restore/messages/* /app/uploads/messages/ 2>/dev/null || true; rm -rf /app/uploads_restore"
```

