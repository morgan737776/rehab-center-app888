# Установка @tanstack/react-virtual

## Проблема
Пакет `@tanstack/react-virtual` указан в `package.json`, но не установлен в `node_modules`, что вызывает ошибку при запуске приложения.

## Решение

### Вариант 1: Автоматическая установка (рекомендуется)

**Windows (CMD):**
```cmd
cd C:\FULL_INSTALLATION_PACKAGE\frontend\frontend
УСТАНОВКА_ПАКЕТА.bat
```

**Windows (PowerShell):**
```powershell
cd C:\FULL_INSTALLATION_PACKAGE\frontend\frontend
.\УСТАНОВКА_ПАКЕТА.ps1
```

### Вариант 2: Ручная установка

1. Убедитесь, что Node.js установлен:
   ```cmd
   node --version
   npm --version
   ```

2. Если Node.js не установлен, скачайте и установите с https://nodejs.org/

3. Установите пакет:
   ```cmd
   cd C:\FULL_INSTALLATION_PACKAGE\frontend\frontend
   npm install
   ```
   
   Или только нужный пакет:
   ```cmd
   npm install @tanstack/react-virtual
   ```

4. Перезапустите dev сервер:
   ```cmd
   npm run dev
   ```

## Временное решение

Я добавил временное решение в `VirtualizedTable.tsx`, которое позволяет приложению работать без установленного пакета, но с ограниченной функциональностью (без виртуализации). 

**Для полной функциональности необходимо установить пакет!**

## Проверка установки

После установки проверьте:
```cmd
dir node_modules\@tanstack\react-virtual
```

Если папка существует, пакет установлен успешно.

