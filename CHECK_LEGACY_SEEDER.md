# Проверка работы LegacyRehabDataSeeder

## Важно: Исправлены ошибки компиляции

Перед запуском были исправлены следующие проблемы:
1. ✅ Добавлен пакет Marten в RehabCenter.Application
2. ✅ Убрана зависимость RehabilitationEventHandlers от API слоя

## Шаги для проверки

### 1. Запуск API

В PowerShell из директории `backend\backend\src\RehabCenter.API`:

```powershell
dotnet run
```

Или через Visual Studio: F5

**Ожидаемые логи при запуске:**
```
Запуск загрузки устаревших данных курсов реабилитации в Event Sourcing...
Найдено X курсов реабилитации для проверки
Загрузка устаревших данных завершена. Мигрировано: X, Пропущено: Y
✅ Загрузка устаревших данных курсов реабилитации завершена!
```

### 2. Проверка таблицы event_store.mt_events

Подключитесь к PostgreSQL и выполните SQL-запросы:

#### Через psql:
```bash
psql -h localhost -U postgres -d rehabcenter -f check_event_store.sql
```

#### Через pgAdmin или другой SQL-клиент:
Выполните запросы из файла `check_event_store.sql`

#### Основные проверки:

**1. Количество событий:**
```sql
SELECT COUNT(*) as total_events FROM event_store.mt_events;
```
Ожидается: количество событий > 0 (если есть курсы в базе)

**2. Количество уникальных потоков (курсов):**
```sql
SELECT COUNT(DISTINCT stream_id) as unique_streams FROM event_store.mt_events;
```
Ожидается: количество потоков = количеству курсов (или близко к нему)

**3. Типы событий:**
```sql
SELECT event_type, COUNT(*) as count 
FROM event_store.mt_events 
GROUP BY event_type 
ORDER BY count DESC;
```
Ожидается: события типа `course_started` или `RehabCenter.Core.Events.Rehabilitation.CourseStarted`

**4. Последние события:**
```sql
SELECT 
    stream_id,
    event_type,
    timestamp,
    LEFT(body::text, 100) as event_data_preview
FROM event_store.mt_events 
ORDER BY timestamp DESC 
LIMIT 10;
```

**5. Сравнение количества курсов:**
```sql
SELECT 
    (SELECT COUNT(*) FROM rehab.rehabilitation_courses WHERE is_deleted = false) as total_courses,
    (SELECT COUNT(DISTINCT stream_id) FROM event_store.mt_events) as courses_with_events;
```
Ожидается: `courses_with_events` >= `total_courses` (если все курсы были мигрированы)

### 3. Проверка через API

После запуска API можно проверить историю конкретного курса:

```http
GET http://localhost:5000/api/rehabilitation/courses/{courseId}/history
```

Где `{courseId}` - ID одного из курсов из таблицы `rehab.rehabilitation_courses`

**Ожидаемый ответ:**
```json
{
  "courseId": "...",
  "patientId": "...",
  "events": [
    {
      "eventId": "...",
      "eventType": "course_started",
      "timestamp": "2025-01-12T...",
      "icon": "play_circle",
      "doctorName": "...",
      "description": "Начат курс реабилитации. Цель: ...",
      "reasonForChange": "Первоначальное преобразование в Event Sourcing"
    }
  ]
}
```

### Возможные проблемы

1. **Таблица event_store.mt_events не существует**
   - Проверьте, что Marten настроен правильно в Program.cs
   - Убедитесь, что схема `event_store` создана
   - Marten должен автоматически создать схему при первом запуске

2. **Seeder не запустился**
   - Проверьте логи приложения
   - Убедитесь, что LegacyRehabDataSeeder зарегистрирован в Program.cs (строка 485)
   - Проверьте, что IDocumentStore доступен через DI

3. **Нет событий в таблице**
   - Проверьте, что в таблице `rehab.rehabilitation_courses` есть записи
   - Проверьте логи на наличие ошибок
   - Убедитесь, что седер не пропускает курсы (проверка на существующие потоки)

4. **Ошибка компиляции**
   - Убедитесь, что пакет Marten добавлен в RehabCenter.Application
   - Выполните `dotnet restore` в корневой директории решения

### Отладка

Если седер не работает, проверьте логи приложения:

```csharp
// В LegacyRehabDataSeeder.cs должны быть логи:
_logger.LogInformation("Найдено {Count} курсов реабилитации для проверки", courses.Count);
_logger.LogInformation("Создан поток событий для курса {CourseId}", course.Id);
_logger.LogInformation("Загрузка устаревших данных завершена. Мигрировано: {MigratedCount}, Пропущено: {SkippedCount}", ...);
```

Проверьте логи приложения после запуска на наличие этих сообщений.
