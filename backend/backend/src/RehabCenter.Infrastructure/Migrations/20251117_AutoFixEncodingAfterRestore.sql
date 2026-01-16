-- Автоматическое исправление кодировки после восстановления из бэкапа
-- Эта миграция применяется автоматически при инициализации БД
-- Дата: 2025-11-17

-- Исправление описаний ролей
UPDATE "AspNetRoles" 
SET "Description" = 'Администратор системы' 
WHERE "NormalizedName" = 'ADMIN' 
  AND ("Description" IS NULL OR "Description" != 'Администратор системы');

UPDATE "AspNetRoles" 
SET "Description" = 'Пациент' 
WHERE "NormalizedName" = 'PATIENT' 
  AND ("Description" IS NULL OR "Description" != 'Пациент');

-- Исправление разрешений администрирования
UPDATE "Permissions" 
SET "DisplayName" = 'Управление ролями', 
    "Description" = 'Управление ролями и разрешениями' 
WHERE "Name" = 'admin.roles' 
  AND ("DisplayName" IS NULL OR "DisplayName" != 'Управление ролями');

UPDATE "Permissions" 
SET "DisplayName" = 'Управление пользователями', 
    "Description" = 'Полное управление пользователями системы' 
WHERE "Name" = 'admin.users' 
  AND ("DisplayName" IS NULL OR "DisplayName" != 'Управление пользователями');

UPDATE "Permissions" 
SET "DisplayName" = 'Настройки системы', 
    "Description" = 'Изменение системных настроек' 
WHERE "Name" = 'admin.settings' 
  AND ("DisplayName" IS NULL OR "DisplayName" != 'Настройки системы');

-- Убеждаемся, что все DisplayName заполнены
UPDATE "Permissions" 
SET "DisplayName" = "Name" 
WHERE "DisplayName" IS NULL OR "DisplayName" = '';

