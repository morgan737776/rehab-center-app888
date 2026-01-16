-- Миграция: Добавление таблиц для системы разрешений и журнала активности
-- Дата: 2025-01-03

-- Создание таблицы Permissions (Разрешения)
CREATE TABLE IF NOT EXISTS "Permissions" (
    "Id" UUID NOT NULL PRIMARY KEY,
    "Name" TEXT NOT NULL UNIQUE,
    "DisplayName" TEXT NOT NULL,
    "Description" TEXT,
    "Category" TEXT NOT NULL,
    "CreatedAt" TIMESTAMP WITH TIME ZONE NOT NULL DEFAULT CURRENT_TIMESTAMP
);

-- Индекс для категорий разрешений
CREATE INDEX IF NOT EXISTS "IX_Permissions_Category" ON "Permissions" ("Category");

-- Создание таблицы RolePermissions (Связь ролей и разрешений)
CREATE TABLE IF NOT EXISTS "RolePermissions" (
    "RoleId" UUID NOT NULL,
    "PermissionId" UUID NOT NULL,
    "GrantedAt" TIMESTAMP WITH TIME ZONE NOT NULL DEFAULT CURRENT_TIMESTAMP,
    "GrantedBy" UUID,
    CONSTRAINT "PK_RolePermissions" PRIMARY KEY ("RoleId", "PermissionId"),
    CONSTRAINT "FK_RolePermissions_Roles_RoleId" FOREIGN KEY ("RoleId") REFERENCES "AspNetRoles" ("Id") ON DELETE CASCADE,
    CONSTRAINT "FK_RolePermissions_Permissions_PermissionId" FOREIGN KEY ("PermissionId") REFERENCES "Permissions" ("Id") ON DELETE CASCADE
);

-- Создание таблицы UserActivityLogs (Журнал активности пользователей)
CREATE TABLE IF NOT EXISTS "UserActivityLogs" (
    "Id" UUID NOT NULL PRIMARY KEY,
    "UserId" UUID NOT NULL,
    "Action" TEXT NOT NULL,
    "Description" TEXT,
    "IpAddress" TEXT,
    "UserAgent" TEXT,
    "CreatedAt" TIMESTAMP WITH TIME ZONE NOT NULL DEFAULT CURRENT_TIMESTAMP,
    "EntityType" TEXT,
    "EntityId" UUID,
    CONSTRAINT "FK_UserActivityLogs_AspNetUsers_UserId" FOREIGN KEY ("UserId") REFERENCES "AspNetUsers" ("Id") ON DELETE CASCADE
);

-- Индекс для оптимизации запросов журнала активности
CREATE INDEX IF NOT EXISTS "IX_UserActivityLogs_UserId_CreatedAt" ON "UserActivityLogs" ("UserId", "CreatedAt" DESC);
CREATE INDEX IF NOT EXISTS "IX_UserActivityLogs_Action" ON "UserActivityLogs" ("Action");
CREATE INDEX IF NOT EXISTS "IX_UserActivityLogs_CreatedAt" ON "UserActivityLogs" ("CreatedAt" DESC);

-- Заполнение базовых разрешений
INSERT INTO "Permissions" ("Id", "Name", "DisplayName", "Description", "Category", "CreatedAt")
VALUES
    -- Пациенты
    (gen_random_uuid(), 'patients.view', 'Просмотр пациентов', 'Просмотр списка и информации о пациентах', 'patients', CURRENT_TIMESTAMP),
    (gen_random_uuid(), 'patients.create', 'Создание пациентов', 'Создание новых записей пациентов', 'patients', CURRENT_TIMESTAMP),
    (gen_random_uuid(), 'patients.edit', 'Редактирование пациентов', 'Редактирование информации о пациентах', 'patients', CURRENT_TIMESTAMP),
    (gen_random_uuid(), 'patients.delete', 'Удаление пациентов', 'Удаление записей пациентов', 'patients', CURRENT_TIMESTAMP),
    (gen_random_uuid(), 'patients.diagnoses', 'Управление диагнозами', 'Добавление и редактирование диагнозов', 'patients', CURRENT_TIMESTAMP),
    (gen_random_uuid(), 'patients.courses', 'Управление курсами реабилитации', 'Создание и управление курсами реабилитации', 'patients', CURRENT_TIMESTAMP),
    
    -- Персонал
    (gen_random_uuid(), 'staff.view', 'Просмотр персонала', 'Просмотр списка сотрудников', 'staff', CURRENT_TIMESTAMP),
    (gen_random_uuid(), 'staff.create', 'Создание сотрудников', 'Добавление новых сотрудников', 'staff', CURRENT_TIMESTAMP),
    (gen_random_uuid(), 'staff.edit', 'Редактирование персонала', 'Редактирование информации о сотрудниках', 'staff', CURRENT_TIMESTAMP),
    (gen_random_uuid(), 'staff.delete', 'Удаление персонала', 'Удаление записей сотрудников', 'staff', CURRENT_TIMESTAMP),
    
    -- Назначения
    (gen_random_uuid(), 'appointments.view', 'Просмотр назначений', 'Просмотр списка назначений', 'appointments', CURRENT_TIMESTAMP),
    (gen_random_uuid(), 'appointments.create', 'Создание назначений', 'Создание новых назначений', 'appointments', CURRENT_TIMESTAMP),
    (gen_random_uuid(), 'appointments.edit', 'Редактирование назначений', 'Редактирование назначений', 'appointments', CURRENT_TIMESTAMP),
    (gen_random_uuid(), 'appointments.delete', 'Удаление назначений', 'Удаление назначений', 'appointments', CURRENT_TIMESTAMP),
    
    -- Стационар
    (gen_random_uuid(), 'beds.view', 'Просмотр коек', 'Просмотр информации о койках', 'beds', CURRENT_TIMESTAMP),
    (gen_random_uuid(), 'beds.admit', 'Размещение пациентов', 'Размещение пациентов в стационаре', 'beds', CURRENT_TIMESTAMP),
    (gen_random_uuid(), 'beds.discharge', 'Выписка пациентов', 'Выписка пациентов из стационара', 'beds', CURRENT_TIMESTAMP),
    (gen_random_uuid(), 'beds.manage', 'Управление коечным фондом', 'Полное управление коечным фондом', 'beds', CURRENT_TIMESTAMP),
    
    -- Отчеты
    (gen_random_uuid(), 'reports.view', 'Просмотр отчетов', 'Просмотр различных отчетов системы', 'reports', CURRENT_TIMESTAMP),
    (gen_random_uuid(), 'reports.export', 'Экспорт отчетов', 'Экспорт отчетов в различные форматы', 'reports', CURRENT_TIMESTAMP),
    
    -- Администрирование
    (gen_random_uuid(), 'admin.users', 'Управление пользователями', 'Полное управление пользователями системы', 'admin', CURRENT_TIMESTAMP),
    (gen_random_uuid(), 'admin.roles', 'Управление ролями', 'Управление ролями и разрешениями', 'admin', CURRENT_TIMESTAMP),
    (gen_random_uuid(), 'admin.settings', 'Настройки системы', 'Изменение системных настроек', 'admin', CURRENT_TIMESTAMP)
ON CONFLICT ("Name") DO NOTHING;

-- Назначение всех разрешений роли Admin
DO $$
DECLARE
    admin_role_id UUID;
    perm_record RECORD;
BEGIN
    -- Получаем ID роли Admin
    SELECT "Id" INTO admin_role_id FROM "AspNetRoles" WHERE "NormalizedName" = 'ADMIN' LIMIT 1;
    
    IF admin_role_id IS NOT NULL THEN
        -- Назначаем все разрешения роли Admin
        FOR perm_record IN SELECT "Id" FROM "Permissions"
        LOOP
            INSERT INTO "RolePermissions" ("RoleId", "PermissionId", "GrantedAt")
            VALUES (admin_role_id, perm_record."Id", CURRENT_TIMESTAMP)
            ON CONFLICT ("RoleId", "PermissionId") DO NOTHING;
        END LOOP;
    END IF;
END $$;





