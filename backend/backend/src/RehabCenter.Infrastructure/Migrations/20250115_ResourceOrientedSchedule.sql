-- Миграция для ресурс-ориентированного расписания
-- Создание таблицы Rooms
CREATE TABLE IF NOT EXISTS "Rooms" (
    "Id" uuid NOT NULL,
    "Name" text NOT NULL,
    "Number" text NULL,
    "Description" text NULL,
    "Floor" text NULL,
    "Building" text NULL,
    "Location" text NULL,
    "Capacity" integer NOT NULL DEFAULT 1,
    "Area" numeric NULL,
    "EquipmentIdsJson" text NULL,
    "IsActive" boolean NOT NULL DEFAULT true,
    "AvailabilityStatus" integer NOT NULL DEFAULT 1,
    "WorkScheduleJson" text NULL,
    "ResourceId" uuid NULL,
    "CreatedAt" timestamp with time zone NOT NULL,
    "UpdatedAt" timestamp with time zone NULL,
    "IsDeleted" boolean NOT NULL DEFAULT false,
    "DeletedAt" timestamp with time zone NULL,
    CONSTRAINT "PK_Rooms" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_Rooms_Resources_ResourceId" FOREIGN KEY ("ResourceId") REFERENCES "Resources" ("Id") ON DELETE SET NULL
);

-- Создание таблицы AppointmentResources (many-to-many)
CREATE TABLE IF NOT EXISTS "AppointmentResources" (
    "Id" uuid NOT NULL,
    "AppointmentId" uuid NOT NULL,
    "ResourceId" uuid NOT NULL,
    "Role" text NOT NULL DEFAULT 'Primary',
    "StartTime" timestamp with time zone NULL,
    "EndTime" timestamp with time zone NULL,
    "Notes" text NULL,
    "CreatedAt" timestamp with time zone NOT NULL,
    "UpdatedAt" timestamp with time zone NULL,
    "IsDeleted" boolean NOT NULL DEFAULT false,
    "DeletedAt" timestamp with time zone NULL,
    CONSTRAINT "PK_AppointmentResources" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_AppointmentResources_Appointments_AppointmentId" FOREIGN KEY ("AppointmentId") REFERENCES "Appointments" ("Id") ON DELETE CASCADE,
    CONSTRAINT "FK_AppointmentResources_Resources_ResourceId" FOREIGN KEY ("ResourceId") REFERENCES "Resources" ("Id") ON DELETE RESTRICT
);

-- Обновление таблицы Resources
ALTER TABLE "Resources" 
    ADD COLUMN IF NOT EXISTS "ResourceType" integer NOT NULL DEFAULT 3,
    ADD COLUMN IF NOT EXISTS "EntityId" uuid NULL,
    ADD COLUMN IF NOT EXISTS "AvailabilityStatus" integer NOT NULL DEFAULT 1,
    ADD COLUMN IF NOT EXISTS "Model" text NULL,
    ADD COLUMN IF NOT EXISTS "SerialNumber" text NULL,
    ADD COLUMN IF NOT EXISTS "Manufacturer" text NULL,
    ADD COLUMN IF NOT EXISTS "PurchaseDate" timestamp with time zone NULL,
    ADD COLUMN IF NOT EXISTS "LastMaintenanceDate" timestamp with time zone NULL,
    ADD COLUMN IF NOT EXISTS "NextMaintenanceDate" timestamp with time zone NULL,
    ADD COLUMN IF NOT EXISTS "Floor" text NULL,
    ADD COLUMN IF NOT EXISTS "Building" text NULL,
    ADD COLUMN IF NOT EXISTS "Area" numeric NULL,
    ADD COLUMN IF NOT EXISTS "WorkScheduleJson" text NULL,
    ADD COLUMN IF NOT EXISTS "RequiredQualificationsJson" text NULL,
    ADD COLUMN IF NOT EXISTS "CompatibleServiceIdsJson" text NULL;

-- Обновление существующих Resources: если Type = 'Equipment', то ResourceType = 3, если Type = 'Room', то ResourceType = 2
UPDATE "Resources" 
SET "ResourceType" = CASE 
    WHEN "Type" = 'Equipment' THEN 3
    WHEN "Type" = 'Room' THEN 2
    WHEN "Type" = 'Staff' THEN 1
    ELSE 3
END
WHERE "ResourceType" = 3 OR "ResourceType" IS NULL;

-- Обновление AvailabilityStatus на основе Status
UPDATE "Resources"
SET "AvailabilityStatus" = CASE
    WHEN "Status" = 'Available' THEN 1
    WHEN "Status" = 'InUse' THEN 2
    WHEN "Status" = 'Maintenance' THEN 3
    WHEN "Status" = 'Unavailable' THEN 4
    WHEN "Status" = 'Reserved' THEN 5
    ELSE 1
END
WHERE "AvailabilityStatus" = 1 OR "AvailabilityStatus" IS NULL;

-- Создание индексов для оптимизации
CREATE INDEX IF NOT EXISTS "IX_Rooms_ResourceId" ON "Rooms" ("ResourceId");
CREATE INDEX IF NOT EXISTS "IX_AppointmentResources_AppointmentId" ON "AppointmentResources" ("AppointmentId");
CREATE INDEX IF NOT EXISTS "IX_AppointmentResources_ResourceId" ON "AppointmentResources" ("ResourceId");
CREATE INDEX IF NOT EXISTS "IX_AppointmentResources_AppointmentId_ResourceId" ON "AppointmentResources" ("AppointmentId", "ResourceId");
CREATE INDEX IF NOT EXISTS "IX_AppointmentResources_ResourceId_StartTime_EndTime" ON "AppointmentResources" ("ResourceId", "StartTime", "EndTime");
CREATE INDEX IF NOT EXISTS "IX_Resources_ResourceType_AvailabilityStatus_IsActive" ON "Resources" ("ResourceType", "AvailabilityStatus", "IsActive");
CREATE INDEX IF NOT EXISTS "IX_Resources_EntityId" ON "Resources" ("EntityId");

-- Комментарии к таблицам
COMMENT ON TABLE "Rooms" IS 'Кабинеты/Помещения для процедур';
COMMENT ON TABLE "AppointmentResources" IS 'Связь many-to-many между назначениями и ресурсами';
COMMENT ON COLUMN "Resources"."ResourceType" IS 'Тип ресурса: 1=Staff, 2=Room, 3=Equipment';
COMMENT ON COLUMN "Resources"."AvailabilityStatus" IS 'Статус доступности: 1=Available, 2=Busy, 3=Maintenance, 4=Unavailable, 5=Reserved';

-- Создание таблицы Rooms
CREATE TABLE IF NOT EXISTS "Rooms" (
    "Id" uuid NOT NULL,
    "Name" text NOT NULL,
    "Number" text NULL,
    "Description" text NULL,
    "Floor" text NULL,
    "Building" text NULL,
    "Location" text NULL,
    "Capacity" integer NOT NULL DEFAULT 1,
    "Area" numeric NULL,
    "EquipmentIdsJson" text NULL,
    "IsActive" boolean NOT NULL DEFAULT true,
    "AvailabilityStatus" integer NOT NULL DEFAULT 1,
    "WorkScheduleJson" text NULL,
    "ResourceId" uuid NULL,
    "CreatedAt" timestamp with time zone NOT NULL,
    "UpdatedAt" timestamp with time zone NULL,
    "IsDeleted" boolean NOT NULL DEFAULT false,
    "DeletedAt" timestamp with time zone NULL,
    CONSTRAINT "PK_Rooms" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_Rooms_Resources_ResourceId" FOREIGN KEY ("ResourceId") REFERENCES "Resources" ("Id") ON DELETE SET NULL
);

-- Создание таблицы AppointmentResources (many-to-many)
CREATE TABLE IF NOT EXISTS "AppointmentResources" (
    "Id" uuid NOT NULL,
    "AppointmentId" uuid NOT NULL,
    "ResourceId" uuid NOT NULL,
    "Role" text NOT NULL DEFAULT 'Primary',
    "StartTime" timestamp with time zone NULL,
    "EndTime" timestamp with time zone NULL,
    "Notes" text NULL,
    "CreatedAt" timestamp with time zone NOT NULL,
    "UpdatedAt" timestamp with time zone NULL,
    "IsDeleted" boolean NOT NULL DEFAULT false,
    "DeletedAt" timestamp with time zone NULL,
    CONSTRAINT "PK_AppointmentResources" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_AppointmentResources_Appointments_AppointmentId" FOREIGN KEY ("AppointmentId") REFERENCES "Appointments" ("Id") ON DELETE CASCADE,
    CONSTRAINT "FK_AppointmentResources_Resources_ResourceId" FOREIGN KEY ("ResourceId") REFERENCES "Resources" ("Id") ON DELETE RESTRICT
);

-- Обновление таблицы Resources
ALTER TABLE "Resources" 
    ADD COLUMN IF NOT EXISTS "ResourceType" integer NOT NULL DEFAULT 3,
    ADD COLUMN IF NOT EXISTS "EntityId" uuid NULL,
    ADD COLUMN IF NOT EXISTS "AvailabilityStatus" integer NOT NULL DEFAULT 1,
    ADD COLUMN IF NOT EXISTS "Model" text NULL,
    ADD COLUMN IF NOT EXISTS "SerialNumber" text NULL,
    ADD COLUMN IF NOT EXISTS "Manufacturer" text NULL,
    ADD COLUMN IF NOT EXISTS "PurchaseDate" timestamp with time zone NULL,
    ADD COLUMN IF NOT EXISTS "LastMaintenanceDate" timestamp with time zone NULL,
    ADD COLUMN IF NOT EXISTS "NextMaintenanceDate" timestamp with time zone NULL,
    ADD COLUMN IF NOT EXISTS "Floor" text NULL,
    ADD COLUMN IF NOT EXISTS "Building" text NULL,
    ADD COLUMN IF NOT EXISTS "Area" numeric NULL,
    ADD COLUMN IF NOT EXISTS "WorkScheduleJson" text NULL,
    ADD COLUMN IF NOT EXISTS "RequiredQualificationsJson" text NULL,
    ADD COLUMN IF NOT EXISTS "CompatibleServiceIdsJson" text NULL;

-- Обновление существующих Resources: если Type = 'Equipment', то ResourceType = 3, если Type = 'Room', то ResourceType = 2
UPDATE "Resources" 
SET "ResourceType" = CASE 
    WHEN "Type" = 'Equipment' THEN 3
    WHEN "Type" = 'Room' THEN 2
    WHEN "Type" = 'Staff' THEN 1
    ELSE 3
END
WHERE "ResourceType" = 3 OR "ResourceType" IS NULL;

-- Обновление AvailabilityStatus на основе Status
UPDATE "Resources"
SET "AvailabilityStatus" = CASE
    WHEN "Status" = 'Available' THEN 1
    WHEN "Status" = 'InUse' THEN 2
    WHEN "Status" = 'Maintenance' THEN 3
    WHEN "Status" = 'Unavailable' THEN 4
    WHEN "Status" = 'Reserved' THEN 5
    ELSE 1
END
WHERE "AvailabilityStatus" = 1 OR "AvailabilityStatus" IS NULL;

-- Создание индексов для оптимизации
CREATE INDEX IF NOT EXISTS "IX_Rooms_ResourceId" ON "Rooms" ("ResourceId");
CREATE INDEX IF NOT EXISTS "IX_AppointmentResources_AppointmentId" ON "AppointmentResources" ("AppointmentId");
CREATE INDEX IF NOT EXISTS "IX_AppointmentResources_ResourceId" ON "AppointmentResources" ("ResourceId");
CREATE INDEX IF NOT EXISTS "IX_AppointmentResources_AppointmentId_ResourceId" ON "AppointmentResources" ("AppointmentId", "ResourceId");
CREATE INDEX IF NOT EXISTS "IX_AppointmentResources_ResourceId_StartTime_EndTime" ON "AppointmentResources" ("ResourceId", "StartTime", "EndTime");
CREATE INDEX IF NOT EXISTS "IX_Resources_ResourceType_AvailabilityStatus_IsActive" ON "Resources" ("ResourceType", "AvailabilityStatus", "IsActive");
CREATE INDEX IF NOT EXISTS "IX_Resources_EntityId" ON "Resources" ("EntityId");

-- Комментарии к таблицам
COMMENT ON TABLE "Rooms" IS 'Кабинеты/Помещения для процедур';
COMMENT ON TABLE "AppointmentResources" IS 'Связь many-to-many между назначениями и ресурсами';
COMMENT ON COLUMN "Resources"."ResourceType" IS 'Тип ресурса: 1=Staff, 2=Room, 3=Equipment';
COMMENT ON COLUMN "Resources"."AvailabilityStatus" IS 'Статус доступности: 1=Available, 2=Busy, 3=Maintenance, 4=Unavailable, 5=Reserved';

