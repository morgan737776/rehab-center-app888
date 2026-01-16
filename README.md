# REHABCENTER MANAGER - УСТАНОВОЧНЫЙ ПАКЕТ

**Версия:** 4.1 (Smart Rehab Core + EMK Extended)  
**Дата:** 12 января 2026

Полнофункциональная информационная система управления реабилитационным центром.

---

## 📚 ДОКУМЕНТАЦИЯ

### 🌟 Начните здесь!
1. **[README_MODULES.md](./README_MODULES.md)** - Путеводитель по 15 модулям системы
2. **[DOCUMENTATION_INDEX.md](./DOCUMENTATION_INDEX.md)** - Полный индекс документации (19+ документов)
3. **[COMPLETE_SYSTEM_OVERVIEW.md](./COMPLETE_SYSTEM_OVERVIEW.md)** - Обзор системы с диаграммами

### Архитектура
- **[MODULES_ARCHITECTURE_GUIDE.md](./MODULES_ARCHITECTURE_GUIDE.md)** - Все 15 модулей детально
- **[MODULES_INTERCONNECTION_MAP.md](./MODULES_INTERCONNECTION_MAP.md)** - Карта связей модулей
- **[API_INTEGRATION_EXAMPLES.md](./API_INTEGRATION_EXAMPLES.md)** - Примеры API и кода

### Развертывание
- **[DOCKER_DEPLOYMENT_REPORT.md](./DOCKER_DEPLOYMENT_REPORT.md)** - Статус развертывания
- **[DEPLOYMENT_GUIDE.md](./DEPLOYMENT_GUIDE.md)** - Руководство по развертыванию

---

## 🚀 Быстрый старт

### Запуск через Docker
```bash
# 1. Запустить все сервисы
docker-compose up -d --build

# 2. Проверить статус
docker-compose ps

# 3. Открыть приложение
```

### Доступ к сервисам
- **Frontend:** http://localhost:5174
- **Backend API:** http://localhost:5000
- **Swagger API:** http://localhost:5000/swagger
- **Grafana:** http://localhost:3000 (admin/admin)

### Первый вход
```
Email: admin@rehabcenter.ru
Password: Admin123!
```

**Детальная инструкция:** См. [DOCKER_DEPLOYMENT_REPORT.md](./DOCKER_DEPLOYMENT_REPORT.md)

## 📦 Содержимое

- Backend (ASP.NET Core 8.0)
- Frontend (React 18 + TypeScript)
- База данных (PostgreSQL 16)
- **Резервная копия БД** (database-backup/rehabcenter_backup_*.sql)
- Docker конфигурация
- Скрипты установки
- Документация

## ⚙️ Требования

- Docker Desktop 4.0+ (Windows/Mac) или Docker 20.10+ (Linux)
- 4 GB RAM (рекомендуется 8 GB)
- 10 GB свободного места

## 📚 Дополнительная документация

- **BACKUP_INSTRUCTIONS.md** - Резервное копирование
- **database-backup/RESTORE_DATABASE.md** - Восстановление БД
- **WHY_SMALLER_SIZE.md** - Объяснение размера пакета
- **monitoring/README.md** - Настройка мониторинга

## 💾 Восстановление базы данных

После установки Docker контейнеров, для восстановления БД выполните:

```powershell
Get-Content database-backup\rehabcenter_backup_*.sql | docker exec -i rehabcenter-db psql -U postgres -d rehabcenter
```

Подробная инструкция: см. `database-backup/RESTORE_DATABASE.md`

---

**Размер пакета:** ~54 MB (включая резервную копию БД 1.98 MB)  
**Версия:** 4.0

