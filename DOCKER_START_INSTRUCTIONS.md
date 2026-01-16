# Инструкция по запуску приложения через Docker

## Текущая проблема

Docker Desktop не может запуститься. Это может быть связано с несколькими причинами.

## Решение проблем

### 1. Проверка WSL2 (обязательно для Docker Desktop на Windows)

Docker Desktop на Windows требует WSL2. Выполните следующие команды в PowerShell от имени администратора:

```powershell
# Проверка версии WSL
wsl --status

# Если WSL не установлен, установите его:
wsl --install

# Установите WSL2 как версию по умолчанию:
wsl --set-default-version 2

# Перезагрузите компьютер после установки WSL
```

### 2. Перезапуск Docker Desktop

1. Закройте Docker Desktop полностью (через системный трей)
2. Откройте Docker Desktop снова
3. Дождитесь полного запуска (может занять 1-2 минуты)

### 3. Проверка виртуализации

Убедитесь, что виртуализация включена в BIOS/UEFI:
- Intel: включите Intel VT-x
- AMD: включите AMD-V

### 4. Перезагрузка системы

После установки WSL2 или изменения настроек виртуализации перезагрузите компьютер.

## Запуск приложения

После того, как Docker Desktop успешно запустится:

### Вариант 1: Использование скрипта

```powershell
.\start-docker-app.ps1
```

### Вариант 2: Ручной запуск

```powershell
docker-compose up -d --build
```

## Проверка статуса

После запуска проверьте статус контейнеров:

```powershell
docker-compose ps
```

Просмотр логов:

```powershell
# Все сервисы
docker-compose logs -f

# Конкретный сервис
docker-compose logs -f api
docker-compose logs -f frontend
```

## Доступные сервисы

После успешного запуска приложение будет доступно по следующим адресам:

- **Frontend**: http://localhost:5174
- **Backend API**: http://localhost:5000
- **PostgreSQL**: localhost:5432
- **Redis**: localhost:6379
- **RabbitMQ Management**: http://localhost:15672 (user/password)
- **Prometheus**: http://localhost:9090
- **Grafana**: http://localhost:3000 (admin/admin)
- **n8n**: http://localhost:5678 (admin/password)

## Остановка приложения

```powershell
docker-compose down
```

## Полная остановка и очистка

```powershell
docker-compose down -v
```

## Дополнительная помощь

Если проблема не решается:

1. Проверьте логи Docker Desktop: `%LOCALAPPDATA%\Docker\log.txt`
2. Убедитесь, что Docker Desktop обновлен до последней версии
3. Попробуйте переустановить Docker Desktop
4. Проверьте, что антивирус не блокирует Docker








