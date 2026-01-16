-- Миграция для создания полной системы управления кабинетами и оборудованием
-- Связь сотрудников с кабинетами и кабинетов с оборудованием

-- 1. Создание таблицы Equipment (Оборудование)
CREATE TABLE IF NOT EXISTS "Equipment" (
    "Id" uuid NOT NULL DEFAULT gen_random_uuid(),
    "Name" text NOT NULL,
    "Model" text NULL,
    "SerialNumber" text NULL,
    "Manufacturer" text NULL,
    "Description" text NULL,
    "PurchaseDate" timestamp with time zone NULL,
    "LastMaintenanceDate" timestamp with time zone NULL,
    "NextMaintenanceDate" timestamp with time zone NULL,
    "WarrantyExpiryDate" timestamp with time zone NULL,
    "Status" integer NOT NULL DEFAULT 1, -- 1=Available, 2=InUse, 3=Maintenance, 4=Unavailable
    "IsActive" boolean NOT NULL DEFAULT true,
    "Location" text NULL,
    "RoomId" uuid NULL, -- Текущее расположение (опционально)
    "ResourceId" uuid NULL, -- Связь с Resource для обратной совместимости
    "CreatedAt" timestamp with time zone NOT NULL DEFAULT CURRENT_TIMESTAMP,
    "UpdatedAt" timestamp with time zone NULL,
    "IsDeleted" boolean NOT NULL DEFAULT false,
    "DeletedAt" timestamp with time zone NULL,
    CONSTRAINT "PK_Equipment" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_Equipment_Rooms_RoomId" FOREIGN KEY ("RoomId") REFERENCES "Rooms" ("Id") ON DELETE SET NULL,
    CONSTRAINT "FK_Equipment_Resources_ResourceId" FOREIGN KEY ("ResourceId") REFERENCES "Resources" ("Id") ON DELETE SET NULL
);

-- 2. Создание таблицы staffrooms (Связь сотрудников с кабинетами - many-to-many)
CREATE TABLE IF NOT EXISTS "staffrooms" (
    "Id" uuid NOT NULL DEFAULT gen_random_uuid(),
    "StaffId" uuid NOT NULL,
    "RoomId" uuid NOT NULL,
    "IsPrimary" boolean NOT NULL DEFAULT false, -- Основной кабинет сотрудника
    "AssignedDate" timestamp with time zone NOT NULL DEFAULT CURRENT_TIMESTAMP,
    "UnassignedDate" timestamp with time zone NULL,
    "Notes" text NULL,
    "CreatedAt" timestamp with time zone NOT NULL DEFAULT CURRENT_TIMESTAMP,
    "UpdatedAt" timestamp with time zone NULL,
    "IsDeleted" boolean NOT NULL DEFAULT false,
    "DeletedAt" timestamp with time zone NULL,
    CONSTRAINT "PK_staffrooms" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_staffrooms_Staff_StaffId" FOREIGN KEY ("StaffId") REFERENCES "Staff" ("Id") ON DELETE CASCADE,
    CONSTRAINT "FK_staffrooms_Rooms_RoomId" FOREIGN KEY ("RoomId") REFERENCES "Rooms" ("Id") ON DELETE CASCADE,
    CONSTRAINT "UQ_staffrooms_StaffId_RoomId" UNIQUE ("StaffId", "RoomId", "IsDeleted")
);

-- 3. Создание таблицы roomequipment (Связь кабинетов с оборудованием - many-to-many)
CREATE TABLE IF NOT EXISTS "roomequipment" (
    "Id" uuid NOT NULL DEFAULT gen_random_uuid(),
    "RoomId" uuid NOT NULL,
    "EquipmentId" uuid NOT NULL,
    "InstalledDate" timestamp with time zone NOT NULL DEFAULT CURRENT_TIMESTAMP,
    "RemovedDate" timestamp with time zone NULL,
    "IsPermanent" boolean NOT NULL DEFAULT false, -- Постоянное оборудование в кабинете
    "Notes" text NULL,
    "CreatedAt" timestamp with time zone NOT NULL DEFAULT CURRENT_TIMESTAMP,
    "UpdatedAt" timestamp with time zone NULL,
    "IsDeleted" boolean NOT NULL DEFAULT false,
    "DeletedAt" timestamp with time zone NULL,
    CONSTRAINT "PK_roomequipment" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_roomequipment_Rooms_RoomId" FOREIGN KEY ("RoomId") REFERENCES "Rooms" ("Id") ON DELETE CASCADE,
    CONSTRAINT "FK_roomequipment_Equipment_EquipmentId" FOREIGN KEY ("EquipmentId") REFERENCES "Equipment" ("Id") ON DELETE CASCADE,
    CONSTRAINT "UQ_roomequipment_RoomId_EquipmentId" UNIQUE ("RoomId", "EquipmentId", "IsDeleted")
);

-- 4. Создание таблицы staffequipment (Связь сотрудников с оборудованием - для назначения оборудования сотрудникам)
CREATE TABLE IF NOT EXISTS "staffequipment" (
    "Id" uuid NOT NULL DEFAULT gen_random_uuid(),
    "StaffId" uuid NOT NULL,
    "EquipmentId" uuid NOT NULL,
    "AssignedDate" timestamp with time zone NOT NULL DEFAULT CURRENT_TIMESTAMP,
    "UnassignedDate" timestamp with time zone NULL,
    "IsResponsible" boolean NOT NULL DEFAULT false, -- Ответственный за оборудование
    "Notes" text NULL,
    "CreatedAt" timestamp with time zone NOT NULL DEFAULT CURRENT_TIMESTAMP,
    "UpdatedAt" timestamp with time zone NULL,
    "IsDeleted" boolean NOT NULL DEFAULT false,
    "DeletedAt" timestamp with time zone NULL,
    CONSTRAINT "PK_staffequipment" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_staffequipment_Staff_StaffId" FOREIGN KEY ("StaffId") REFERENCES "Staff" ("Id") ON DELETE CASCADE,
    CONSTRAINT "FK_staffequipment_Equipment_EquipmentId" FOREIGN KEY ("EquipmentId") REFERENCES "Equipment" ("Id") ON DELETE CASCADE,
    CONSTRAINT "UQ_staffequipment_StaffId_EquipmentId" UNIQUE ("StaffId", "EquipmentId", "IsDeleted")
);

-- 5. Обновление таблицы Rooms - добавление полей для связи с сотрудниками
ALTER TABLE "Rooms" 
    ADD COLUMN IF NOT EXISTS "PrimaryStaffId" uuid NULL,
    ADD CONSTRAINT "FK_Rooms_Staff_PrimaryStaffId" FOREIGN KEY ("PrimaryStaffId") REFERENCES "Staff" ("Id") ON DELETE SET NULL;

-- 6. Обновление таблицы Appointments - добавление связи с кабинетом
ALTER TABLE "Appointments"
    ADD COLUMN IF NOT EXISTS "RoomId" uuid NULL,
    ADD CONSTRAINT "FK_Appointments_Rooms_RoomId" FOREIGN KEY ("RoomId") REFERENCES "Rooms" ("Id") ON DELETE SET NULL;

-- 7. Создание индексов для оптимизации запросов
CREATE INDEX IF NOT EXISTS "IX_Equipment_RoomId" ON "Equipment" ("RoomId");
CREATE INDEX IF NOT EXISTS "IX_Equipment_ResourceId" ON "Equipment" ("ResourceId");
CREATE INDEX IF NOT EXISTS "IX_Equipment_Status" ON "Equipment" ("Status");
CREATE INDEX IF NOT EXISTS "IX_Equipment_IsActive" ON "Equipment" ("IsActive");

CREATE INDEX IF NOT EXISTS "IX_StaffRooms_StaffId" ON "StaffRooms" ("StaffId");
CREATE INDEX IF NOT EXISTS "IX_StaffRooms_RoomId" ON "StaffRooms" ("RoomId");
CREATE INDEX IF NOT EXISTS "IX_StaffRooms_IsPrimary" ON "StaffRooms" ("IsPrimary");

CREATE INDEX IF NOT EXISTS "IX_RoomEquipment_RoomId" ON "RoomEquipment" ("RoomId");
CREATE INDEX IF NOT EXISTS "IX_RoomEquipment_EquipmentId" ON "RoomEquipment" ("EquipmentId");
CREATE INDEX IF NOT EXISTS "IX_RoomEquipment_IsPermanent" ON "RoomEquipment" ("IsPermanent");

CREATE INDEX IF NOT EXISTS "IX_StaffEquipment_StaffId" ON "StaffEquipment" ("StaffId");
CREATE INDEX IF NOT EXISTS "IX_StaffEquipment_EquipmentId" ON "StaffEquipment" ("EquipmentId");
CREATE INDEX IF NOT EXISTS "IX_StaffEquipment_IsResponsible" ON "StaffEquipment" ("IsResponsible");

CREATE INDEX IF NOT EXISTS "IX_Rooms_PrimaryStaffId" ON "Rooms" ("PrimaryStaffId");
CREATE INDEX IF NOT EXISTS "IX_Appointments_RoomId" ON "Appointments" ("RoomId");

-- 8. Комментарии к таблицам
COMMENT ON TABLE "Equipment" IS 'Оборудование реабилитационного центра';
COMMENT ON TABLE "StaffRooms" IS 'Связь сотрудников с кабинетами (many-to-many)';
COMMENT ON TABLE "RoomEquipment" IS 'Связь кабинетов с оборудованием (many-to-many)';
COMMENT ON TABLE "StaffEquipment" IS 'Связь сотрудников с оборудованием (назначение оборудования)';

-- 9. Создание представлений для удобства запросов
CREATE OR REPLACE VIEW "vw_StaffRooms" AS
SELECT 
    sr."Id",
    sr."StaffId",
    s."FirstName" || ' ' || s."LastName" AS "StaffName",
    sr."RoomId",
    r."Name" AS "RoomName",
    r."Number" AS "RoomNumber",
    sr."IsPrimary",
    sr."AssignedDate",
    sr."UnassignedDate",
    sr."Notes"
FROM "StaffRooms" sr
INNER JOIN "Staff" s ON sr."StaffId" = s."Id"
INNER JOIN "Rooms" r ON sr."RoomId" = r."Id"
WHERE sr."IsDeleted" = false AND s."IsDeleted" = false AND r."IsDeleted" = false;

CREATE OR REPLACE VIEW "vw_RoomEquipment" AS
SELECT 
    re."Id",
    re."RoomId",
    r."Name" AS "RoomName",
    r."Number" AS "RoomNumber",
    re."EquipmentId",
    e."Name" AS "EquipmentName",
    e."Model",
    e."SerialNumber",
    re."IsPermanent",
    re."InstalledDate",
    re."RemovedDate",
    re."Notes"
FROM "RoomEquipment" re
INNER JOIN "Rooms" r ON re."RoomId" = r."Id"
INNER JOIN "Equipment" e ON re."EquipmentId" = e."Id"
WHERE re."IsDeleted" = false AND r."IsDeleted" = false AND e."IsDeleted" = false;

CREATE OR REPLACE VIEW "vw_StaffEquipment" AS
SELECT 
    se."Id",
    se."StaffId",
    s."FirstName" || ' ' || s."LastName" AS "StaffName",
    se."EquipmentId",
    e."Name" AS "EquipmentName",
    e."Model",
    e."SerialNumber",
    se."IsResponsible",
    se."AssignedDate",
    se."UnassignedDate",
    se."Notes"
FROM "StaffEquipment" se
INNER JOIN "Staff" s ON se."StaffId" = s."Id"
INNER JOIN "Equipment" e ON se."EquipmentId" = e."Id"
WHERE se."IsDeleted" = false AND s."IsDeleted" = false AND e."IsDeleted" = false;

