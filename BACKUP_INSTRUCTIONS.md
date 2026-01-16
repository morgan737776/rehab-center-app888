# 📦 Инструкция по резервному копированию

## ✅ Что сохраняется при резервном копировании

**ВСЕ данные сохраняются**, включая:

### 🗄️ База данных PostgreSQL (полный дамп)
- ✅ Все модульные схемы (`identity`, `patient`, `clinical`, `rehab`, `scheduling`, `staff`, `mobile`, `social`, `system`, `public`)
- ✅ Все таблицы и данные с использованием новой структуры (snake_case, модульные схемы)
- ✅ **Данные "Мой кабинет":**
  - `identity.asp_net_users` - пользователи (включая KrivorotkoMS@social.mos.ru)
  - `staff.staff` - связь пользователей с врачами
  - `scheduling.appointment` - приемы
  - `clinical.encounters` - случаи обслуживания
  - `clinical.clinical_document` - клинические документы
  - `system.audit_logs` - логи аудита
- ✅ Индексы, constraints, триггеры
- ✅ Все остальные данные системы

**Важно:** Резервное копирование теперь учитывает новую модульную структуру БД с разделением по схемам и использованием snake_case для названий таблиц и колонок.

### 📁 Файлы
- ✅ Загруженные файлы из `uploads/`
- ✅ Redis кэш (если используется)

---

## 🚀 Как выполнить резервное копирование

### Вариант 1: Автоматический скрипт (PowerShell)

```powershell
# Из корневой директории проекта
.\scripts\backup-automation.ps1
```

**Результат:**
- Создаст папку `backups\YYYYMMDD_HHMMSS\`
- Сохранит `database.sql.zip` (сжатый дамп БД)
- Сохранит `files.zip` (загруженные файлы)
- Сохранит `redis.rdb` (кэш Redis)
- Создаст `backup_metadata.json` с информацией о бэкапе

### Вариант 2: Через API (Backend)

```bash
# POST запрос к API
POST http://localhost:5000/api/backup/create
Authorization: Bearer YOUR_TOKEN
```

### Вариант 3: Ручной дамп PostgreSQL

```powershell
# Создать дамп БД
docker exec rehabcenter-db pg_dump -U postgres -d rehabcenter --encoding=UTF8 > backup_$(Get-Date -Format "yyyyMMdd_HHmmss").sql
```

---

## 🔄 Как восстановить из резервной копии

### Вариант 1: Автоматический скрипт

```powershell
.\scripts\disaster-recovery.ps1
```

### Вариант 2: Ручное восстановление

```powershell
# Распаковать database.sql.zip (если сжат)
Expand-Archive -Path "backups\YYYYMMDD_HHMMSS\database.sql.zip" -DestinationPath "backups\YYYYMMDD_HHMMSS\"

# Восстановить БД
Get-Content "backups\YYYYMMDD_HHMMSS\database.sql" | docker exec -i rehabcenter-db psql -U postgres -d rehabcenter
```

---

## 📊 Проверка содержимого бэкапа

Чтобы убедиться, что тестовые данные "Мой кабинет" включены:

```sql
-- Проверить пользователя (новая структура: identity схема, snake_case)
SELECT id, email, first_name, last_name 
FROM identity.asp_net_users 
WHERE email = 'KrivorotkoMS@social.mos.ru';

-- Проверить Staff (новая структура: staff схема)
SELECT s.id, s.first_name, s.last_name, s.user_id
FROM staff.staff s
JOIN identity.asp_net_users u ON s.user_id = u.id
WHERE u.email = 'KrivorotkoMS@social.mos.ru';

-- Проверить приемы (новая структура: scheduling схема, snake_case)
SELECT COUNT(*) as appointments_count
FROM scheduling.appointment
WHERE staff_id = (SELECT id FROM staff.staff WHERE user_id = (SELECT id FROM identity.asp_net_users WHERE email = 'KrivorotkoMS@social.mos.ru'));

-- Проверить документы (новая структура: clinical схема, snake_case)
SELECT COUNT(*) as documents_count, 
       COUNT(*) FILTER (WHERE is_signed = false) as drafts_count
FROM clinical.clinical_document
WHERE staff_id = (SELECT id FROM staff.staff WHERE user_id = (SELECT id FROM identity.asp_net_users WHERE email = 'KrivorotkoMS@social.mos.ru'));
```

---

## ⚠️ Важные замечания

1. **Полный дамп:** `pg_dump` с явным указанием всех модульных схем (`-n identity -n patient -n clinical -n rehab -n scheduling -n staff -n mobile -n social -n system -n public`) сохраняет **ВСЮ базу данных** в новой структуре (snake_case, модульные схемы)
2. **Размер бэкапа:** Обычно 5-50 MB (в зависимости от объема данных)
3. **Автоочистка:** Старые бэкапы (старше 30 дней) автоматически удаляются
4. **Хранение:** Бэкапы сохраняются в папке `backups/` в корне проекта

---

## 🔐 Безопасность

- ✅ Бэкапы сжимаются для экономии места
- ✅ Метаданные содержат информацию о дате создания
- ✅ Можно настроить автоматическое резервное копирование через cron/Task Scheduler

---

**Да, все данные "Мой кабинет" сохраняются при резервном копировании!** ✅

