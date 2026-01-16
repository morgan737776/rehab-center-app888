# ВОССТАНОВЛЕНИЕ БАЗЫ ДАННЫХ

**Дата создания резервной копии:** 11.01.2025

---

## 📦 РЕЗЕРВНЫЕ КОПИИ В ПАКЕТЕ

В этой папке находится резервная копия базы данных:

- **rehabcenter_backup_20260111_195617.sql** (1.98 MB)

---

## 🚀 ВОССТАНОВЛЕНИЕ БД

### Шаг 1: Запустите контейнер БД

```powershell
# Windows PowerShell
docker-compose up -d db

# Linux/macOS
docker-compose up -d db
```

Дождитесь полного запуска контейнера (30-60 секунд).

### Шаг 2: Восстановите базу данных

```powershell
# Windows PowerShell
Get-Content database-backup\rehabcenter_backup_*.sql | docker exec -i rehabcenter-db psql -U postgres -d rehabcenter

# Linux/macOS
cat database-backup/rehabcenter_backup_*.sql | docker exec -i rehabcenter-db psql -U postgres -d rehabcenter
```

Или альтернативный способ:

```powershell
# Windows PowerShell
docker exec -i rehabcenter-db psql -U postgres -d rehabcenter < database-backup\rehabcenter_backup_20260111_195617.sql

# Linux/macOS
docker exec -i rehabcenter-db psql -U postgres -d rehabcenter < database-backup/rehabcenter_backup_20260111_195617.sql
```

### Шаг 3: Проверка восстановления

```powershell
docker exec -it rehabcenter-db psql -U postgres -d rehabcenter -c "SELECT COUNT(*) FROM identity.asp_net_users;"
```

Должно вернуть количество пользователей.

---

## ⚠️ ВАЖНО

1. **Восстановление БД удалит все существующие данные** в базе данных `rehabcenter`
2. Убедитесь, что контейнер БД запущен перед восстановлением
3. Восстановление может занять несколько минут в зависимости от размера БД

---

## 🔄 АЛЬТЕРНАТИВА: Автоматическое создание БД

Если вы не хотите восстанавливать резервную копию, база данных будет создана автоматически при первом запуске приложения через EF Core миграции.

---

**Обновлено:** 12.01.2025


