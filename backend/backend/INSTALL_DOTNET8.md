# ИНСТРУКЦИЯ ПО УСТАНОВКЕ .NET 8.0

## Для Windows

### Вариант 1: Установка через официальный установщик

1. Скачайте .NET 8.0 SDK с официального сайта:
   ```
   https://dotnet.microsoft.com/download/dotnet/8.0
   ```

2. Выберите:
   - **Операционная система:** Windows
   - **Тип установки:** SDK (включает runtime)
   - **Архитектура:** x64

3. Запустите установщик и следуйте инструкциям

4. Проверьте установку:
   ```powershell
   dotnet --version
   # Должно показать: 8.0.x
   
   dotnet --list-sdks
   # Должен быть в списке: 8.0.x
   
   dotnet --list-runtimes
   # Должен быть в списке: Microsoft.AspNetCore.App 8.0.x
   ```

### Вариант 2: Установка через PowerShell (автоматически)

```powershell
# Скачать и установить .NET 8.0 SDK
Invoke-WebRequest -Uri "https://dotnet.microsoft.com/download/dotnet/scripts/v1/dotnet-install.ps1" -OutFile "$env:TEMP\dotnet-install.ps1"
& "$env:TEMP\dotnet-install.ps1" -Channel 8.0 -InstallDir "$env:ProgramFiles\dotnet"
```

### Вариант 3: Использование Chocolatey (если установлен)

```powershell
choco install dotnet-8.0-sdk -y
```

## Для Linux (Ubuntu/Debian)

```bash
# Добавить Microsoft repository
wget https://packages.microsoft.com/config/ubuntu/20.04/packages-microsoft-prod.deb -O packages-microsoft-prod.deb
sudo dpkg -i packages-microsoft-prod.deb

# Обновить пакеты
sudo apt-get update

# Установить .NET 8.0 SDK
sudo apt-get install -y dotnet-sdk-8.0

# Проверить установку
dotnet --version
```

## Проверка после установки

```powershell
# Проверить версию
dotnet --version

# Проверить установленные SDK
dotnet --list-sdks

# Проверить установленные runtime
dotnet --list-runtimes

# Проверить, что проект может быть собран
cd "backend\backend"
dotnet restore
dotnet build
```

## Устранение проблем

### Проблема: "You must install or update .NET to run this application"

**Решение:**
1. Убедитесь, что установлен .NET 8.0 SDK (не только runtime)
2. Перезапустите терминал/IDE после установки
3. Проверьте переменную окружения PATH:
   ```powershell
   $env:PATH
   # Должен содержать: C:\Program Files\dotnet
   ```

### Проблема: Несколько версий .NET

**Решение:**
Используйте `global.json` для принудительного использования .NET 8.0:
```json
{
  "sdk": {
    "version": "8.0.0"
  }
}
```

## Дополнительная информация

- **Официальная документация:** https://docs.microsoft.com/dotnet/core/install/
- **Скачать .NET 8.0:** https://dotnet.microsoft.com/download/dotnet/8.0
- **Требования системы:** https://docs.microsoft.com/dotnet/core/install/windows#system-requirements

