-- Миграция: Создание таблиц для управления разрешениями ролей

-- Таблица разрешений (Permissions)
CREATE TABLE IF NOT EXISTS "Permissions" (
    "Id" uuid NOT NULL,
    "Name" text NOT NULL,
    "Description" text NULL,
    "Category" text NULL,
    "CreatedAt" timestamp with time zone NOT NULL DEFAULT (now() AT TIME ZONE 'utc'),
    "UpdatedAt" timestamp with time zone NOT NULL DEFAULT (now() AT TIME ZONE 'utc'),
    "DeletedAt" timestamp with time zone NULL,
    "IsDeleted" boolean NOT NULL DEFAULT false,
    CONSTRAINT "PK_Permissions" PRIMARY KEY ("Id")
);

-- Таблица связей роль-разрешение (RolePermissions)
CREATE TABLE IF NOT EXISTS "RolePermissions" (
    "Id" uuid NOT NULL,
    "RoleId" uuid NOT NULL,
    "PermissionId" uuid NOT NULL,
    "CreatedAt" timestamp with time zone NOT NULL DEFAULT (now() AT TIME ZONE 'utc'),
    "UpdatedAt" timestamp with time zone NOT NULL DEFAULT (now() AT TIME ZONE 'utc'),
    "DeletedAt" timestamp with time zone NULL,
    "IsDeleted" boolean NOT NULL DEFAULT false,
    CONSTRAINT "PK_RolePermissions" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_RolePermissions_AspNetRoles_RoleId" FOREIGN KEY ("RoleId") REFERENCES "AspNetRoles" ("Id") ON DELETE CASCADE,
    CONSTRAINT "FK_RolePermissions_Permissions_PermissionId" FOREIGN KEY ("PermissionId") REFERENCES "Permissions" ("Id") ON DELETE CASCADE
);

-- Индексы для быстрого доступа
CREATE INDEX IF NOT EXISTS "IX_Permissions_Name" ON "Permissions" ("Name") WHERE NOT "IsDeleted";
CREATE INDEX IF NOT EXISTS "IX_Permissions_Category" ON "Permissions" ("Category") WHERE NOT "IsDeleted";
CREATE INDEX IF NOT EXISTS "IX_RolePermissions_RoleId" ON "RolePermissions" ("RoleId") WHERE NOT "IsDeleted";
CREATE INDEX IF NOT EXISTS "IX_RolePermissions_PermissionId" ON "RolePermissions" ("PermissionId") WHERE NOT "IsDeleted";
CREATE UNIQUE INDEX IF NOT EXISTS "IX_RolePermissions_RoleId_PermissionId" ON "RolePermissions" ("RoleId", "PermissionId") WHERE NOT "IsDeleted";

-- Вставляем базовые разрешения
INSERT INTO "Permissions" ("Id", "Name", "Description", "Category", "CreatedAt", "UpdatedAt", "IsDeleted")
VALUES
    (gen_random_uuid(), 'ViewPatients', 'Просмотр пациентов', 'Patients', now() AT TIME ZONE 'utc', now() AT TIME ZONE 'utc', false),
    (gen_random_uuid(), 'CreatePatient', 'Создание пациента', 'Patients', now() AT TIME ZONE 'utc', now() AT TIME ZONE 'utc', false),
    (gen_random_uuid(), 'EditPatient', 'Редактирование пациента', 'Patients', now() AT TIME ZONE 'utc', now() AT TIME ZONE 'utc', false),
    (gen_random_uuid(), 'DeletePatient', 'Удаление пациента', 'Patients', now() AT TIME ZONE 'utc', now() AT TIME ZONE 'utc', false),
    (gen_random_uuid(), 'ViewStaff', 'Просмотр персонала', 'Staff', now() AT TIME ZONE 'utc', now() AT TIME ZONE 'utc', false),
    (gen_random_uuid(), 'ManageStaff', 'Управление персоналом', 'Staff', now() AT TIME ZONE 'utc', now() AT TIME ZONE 'utc', false),
    (gen_random_uuid(), 'ViewAppointments', 'Просмотр назначений', 'Appointments', now() AT TIME ZONE 'utc', now() AT TIME ZONE 'utc', false),
    (gen_random_uuid(), 'ManageAppointments', 'Управление назначениями', 'Appointments', now() AT TIME ZONE 'utc', now() AT TIME ZONE 'utc', false),
    (gen_random_uuid(), 'ViewReports', 'Просмотр отчетов', 'Reports', now() AT TIME ZONE 'utc', now() AT TIME ZONE 'utc', false),
    (gen_random_uuid(), 'ManageSystem', 'Управление системой', 'System', now() AT TIME ZONE 'utc', now() AT TIME ZONE 'utc', false),
    (gen_random_uuid(), 'ManageRoles', 'Управление ролями', 'System', now() AT TIME ZONE 'utc', now() AT TIME ZONE 'utc', false),
    (gen_random_uuid(), 'ViewAuditLogs', 'Просмотр логов аудита', 'System', now() AT TIME ZONE 'utc', now() AT TIME ZONE 'utc', false)
ON CONFLICT DO NOTHING;

-- Вставляем запись о миграции
INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20251109_AddRolePermissionsTables', '8.0.0')
ON CONFLICT ("MigrationId") DO NOTHING;

