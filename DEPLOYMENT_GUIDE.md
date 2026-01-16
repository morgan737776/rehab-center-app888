# 🚀 Руководство по развертыванию оптимизаций

## Предварительные требования

- PostgreSQL 12+
- .NET 8 SDK
- Docker (опционально, для контейнеризации)

## Шаг 1: Применение Materialized Views

### Вариант A: Через psql

```bash
# Подключитесь к PostgreSQL
psql -U postgres -d rehabcenter_db

# Выполните SQL скрипт
\i backend/backend/src/RehabCenter.Infrastructure/Migrations/Scripts/ApplyMaterializedViews.sql
```

### Вариант B: Через Docker

```bash
# Если БД в Docker контейнере
docker exec -i rehabcenter_postgres psql -U postgres -d rehabcenter_db < \
  backend/backend/src/RehabCenter.Infrastructure/Migrations/Scripts/ApplyMaterializedViews.sql
```

### Вариант C: Через EF Core Migrations (рекомендуется)

```bash
# Создайте миграцию для Materialized Views
dotnet ef migrations add AddMaterializedViews \
  --project backend/backend/src/RehabCenter.Infrastructure \
  --startup-project backend/backend/src/RehabCenter.API

# Примените миграцию
dotnet ef database update \
  --project backend/backend/src/RehabCenter.Infrastructure \
  --startup-project backend/backend/src/RehabCenter.API
```

### Проверка создания

```sql
-- Проверить существование Materialized Views
SELECT schemaname, matviewname, hasindexes
FROM pg_matviews 
WHERE schemaname = 'public' 
  AND matviewname IN ('DashboardStats', 'ScheduleAppointmentsView');

-- Проверить данные
SELECT * FROM public."DashboardStats";
SELECT COUNT(*) FROM public."ScheduleAppointmentsView";

-- Проверить функции обновления
SELECT proname, prosrc 
FROM pg_proc 
WHERE proname LIKE 'refresh_%';
```

## Шаг 2: Обновление конфигурации

### appsettings.json

Убедитесь, что настройки подключения к БД корректны:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Host=localhost;Database=rehabcenter_db;Username=postgres;Password=your_password"
  },
  "Audit": {
    "RetentionDays": 1825
  }
}
```

## Шаг 3: Запуск приложения

### Development

```bash
cd backend/backend/src/RehabCenter.API
dotnet run
```

### Production (Docker)

```bash
docker-compose up -d
```

## Шаг 4: Проверка работы

### 1. Проверка AuditLog (асинхронное сохранение)

```bash
# Проверьте логи приложения
# Должны быть сообщения:
# "AuditLogBackgroundService запущен"
# "AuditLog отправлен в очередь"
# "AuditLog сохранен в БД"
```

### 2. Проверка Materialized Views

```bash
# Выполните запрос к Dashboard
curl http://localhost:5000/api/dashboard/critical

# Проверьте логи:
# "MaterializedViewRefreshService запущен"
# "DashboardStats Materialized View обновлен"
```

### 3. Проверка Circuit Breaker

```bash
# Проверьте логи при вызовах EGISZ API
# При ошибках должны быть сообщения о Circuit Breaker
```

### 4. Проверка асинхронных операций

```bash
# Запустите экспорт CSV
curl -X POST http://localhost:5000/api/async-operations/export/csv \
  -H "Content-Type: application/json" \
  -d '{"reportType": "operational"}'

# Должен вернуться 202 Accepted с JobId
```

## Шаг 5: Мониторинг

### Логи

Проверьте логи на наличие:
- ✅ "AuditLogBackgroundService запущен"
- ✅ "MaterializedViewRefreshService запущен"
- ✅ Обновления Materialized Views

### Метрики производительности

Сравните время выполнения запросов:
- Dashboard до оптимизации: ~500-1000ms
- Dashboard после оптимизации: ~10-50ms (из Materialized View)

### База данных

```sql
-- Проверить размер Materialized Views
SELECT 
    schemaname,
    matviewname,
    pg_size_pretty(pg_total_relation_size(schemaname||'.'||matviewname)) AS size
FROM pg_matviews
WHERE schemaname = 'public';

-- Проверить последнее обновление
SELECT 
    matviewname,
    last_refresh_time
FROM pg_matviews
WHERE schemaname = 'public';
```

## Откат изменений (если необходимо)

### Удаление Materialized Views

```sql
DROP MATERIALIZED VIEW IF EXISTS public."DashboardStats" CASCADE;
DROP MATERIALIZED VIEW IF EXISTS public."ScheduleAppointmentsView" CASCADE;
DROP FUNCTION IF EXISTS public.refresh_dashboard_stats() CASCADE;
DROP FUNCTION IF EXISTS public.refresh_schedule_view() CASCADE;
```

### Откат кода

```bash
# Откатите коммиты с изменениями
git revert <commit-hash>

# Или восстановите из резервной копии
```

## Устранение проблем

### Проблема: Materialized View не обновляется

**Решение:**
```sql
-- Проверьте права доступа
GRANT EXECUTE ON FUNCTION public.refresh_dashboard_stats() TO your_app_user;
GRANT EXECUTE ON FUNCTION public.refresh_schedule_view() TO your_app_user;

-- Обновите вручную
REFRESH MATERIALIZED VIEW public."DashboardStats";
```

### Проблема: Ошибка "relation does not exist"

**Решение:**
- Убедитесь, что SQL скрипт выполнен полностью
- Проверьте схему БД: `SELECT current_schema();`
- Убедитесь, что Materialized Views созданы в схеме `public`

### Проблема: AuditLog не сохраняется

**Решение:**
- Проверьте, что `AuditLogBackgroundService` запущен
- Проверьте логи на наличие ошибок
- Убедитесь, что Channel создан в DI контейнере

### Проблема: Circuit Breaker не работает

**Решение:**
- Проверьте настройки Polly в `Program.cs`
- Убедитесь, что HttpClient зарегистрирован с правильным именем "EGISZ"
- Проверьте логи на наличие ошибок Circuit Breaker

## Производительность

### Ожидаемые улучшения

- **Dashboard запросы**: 10-100x быстрее (из Materialized View)
- **AuditLog сохранение**: Не блокирует API (асинхронно)
- **N+1 запросы**: Уменьшение на 50-80%
- **Асинхронные операции**: Не блокируют API (202 Accepted)

### Мониторинг

Настройте мониторинг для отслеживания:
- Время выполнения запросов Dashboard
- Размер Channel для AuditLog
- Частота обновления Materialized Views
- Статистика Circuit Breaker

## Поддержка

При возникновении проблем:
1. Проверьте логи приложения
2. Проверьте логи БД
3. Проверьте документацию в `ARCHITECTURE.md`
4. Обратитесь к команде разработки

