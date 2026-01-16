-- Исправление кодировки для ролей и разрешений
-- Дата: 2025-11-17

-- Обновление описаний ролей
UPDATE "AspNetRoles" 
SET "Description" = 'Администратор системы' 
WHERE "NormalizedName" = 'ADMIN' AND ("Description" IS NULL OR "Description" != 'Администратор системы');

UPDATE "AspNetRoles" 
SET "Description" = 'Пациент' 
WHERE "NormalizedName" = 'PATIENT' AND ("Description" IS NULL OR "Description" != 'Пациент');

-- Обновление разрешений для администрирования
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

