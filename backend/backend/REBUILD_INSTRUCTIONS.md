# Инструкция по пересборке и перезапуску Backend

## Вариант 1: Через Visual Studio (рекомендуется)

1. Откройте файл `RehabCenter.sln` в Visual Studio
2. Нажмите `Ctrl+Shift+B` для сборки проекта (или Build → Rebuild Solution)
3. Нажмите `F5` для запуска (или Debug → Start Debugging)

## Вариант 2: Через командную строку (если установлен .NET SDK)

### Проверка установки .NET SDK

Откройте PowerShell и выполните:
```powershell
dotnet --version
```

Если команда не найдена, установите .NET SDK:
- Скачайте с https://dotnet.microsoft.com/download
- Установите .NET 8.0 SDK или выше

### Пересборка и перезапуск

1. Откройте PowerShell в директории `backend\backend`

2. Остановите существующие процессы (если запущены):
```powershell
# Найти процессы на портах 5000 и 5174
netstat -ano | findstr ":5000 :5174"

# Остановить процесс (замените PID на реальный номер)
Stop-Process -Id <PID> -Force
```

3. Пересоберите проект:
```powershell
cd src\RehabCenter.API
dotnet clean
dotnet restore
dotnet build -c Release
```

4. Запустите проект:
```powershell
dotnet run -c Release
```

Или используйте готовый скрипт:
```powershell
powershell -ExecutionPolicy Bypass -File .\rebuild_and_restart.ps1
```

## Вариант 3: Через Docker (если настроен)

```powershell
docker-compose down
docker-compose build
docker-compose up
```

## После перезапуска

После перезапуска backend должны работать:
- ✅ Удаление пользователей
- ✅ Деактивация пользователей
- ✅ Улучшенная обработка ошибок

Проверьте логи backend для подтверждения успешного запуска.

