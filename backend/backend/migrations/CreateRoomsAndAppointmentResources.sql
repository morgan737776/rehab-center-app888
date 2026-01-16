-- Создание таблиц Rooms и AppointmentResources
BEGIN;

-- Таблица: Rooms (Кабинеты/Помещения)
CREATE TABLE IF NOT EXISTS "Rooms" (
    "Id" uuid NOT NULL,
    "Name" text NOT NULL,
    "Number" text,
    "Description" text,
    "Floor" text,
    "Building" text,
    "Location" text,
    "Capacity" integer NOT NULL DEFAULT 1,
    "Area" numeric,
    "EquipmentIdsJson" text,
    "IsActive" boolean NOT NULL DEFAULT true,
    "AvailabilityStatus" integer NOT NULL DEFAULT 0,
    "WorkScheduleJson" text,
    "ResourceId" uuid,
    "PrimaryStaffId" uuid,
    "CreatedAt" timestamp with time zone NOT NULL DEFAULT (NOW() AT TIME ZONE 'UTC'),
    "UpdatedAt" timestamp with time zone,
    "IsDeleted" boolean NOT NULL DEFAULT false,
    "DeletedAt" timestamp with time zone,
    CONSTRAINT "PK_Rooms" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_Rooms_Resources_ResourceId" FOREIGN KEY ("ResourceId") REFERENCES "Resources" ("Id") ON DELETE SET NULL,
    CONSTRAINT "FK_Rooms_Staff_PrimaryStaffId" FOREIGN KEY ("PrimaryStaffId") REFERENCES "Staff" ("Id") ON DELETE SET NULL
);

CREATE INDEX IF NOT EXISTS "IX_Rooms_ResourceId" ON "Rooms" ("ResourceId");
CREATE INDEX IF NOT EXISTS "IX_Rooms_PrimaryStaffId" ON "Rooms" ("PrimaryStaffId");
CREATE INDEX IF NOT EXISTS "IX_Rooms_IsActive" ON "Rooms" ("IsActive");

-- Таблица: AppointmentResources (Связь many-to-many между Appointment и Resource)
CREATE TABLE IF NOT EXISTS "AppointmentResources" (
    "Id" uuid NOT NULL,
    "AppointmentId" uuid NOT NULL,
    "ResourceId" uuid NOT NULL,
    "Role" text NOT NULL DEFAULT 'Primary',
    "StartTime" timestamp with time zone,
    "EndTime" timestamp with time zone,
    "Notes" text,
    "CreatedAt" timestamp with time zone NOT NULL DEFAULT (NOW() AT TIME ZONE 'UTC'),
    "UpdatedAt" timestamp with time zone,
    "IsDeleted" boolean NOT NULL DEFAULT false,
    "DeletedAt" timestamp with time zone,
    CONSTRAINT "PK_AppointmentResources" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_AppointmentResources_Appointments_AppointmentId" FOREIGN KEY ("AppointmentId") REFERENCES "Appointments" ("Id") ON DELETE CASCADE,
    CONSTRAINT "FK_AppointmentResources_Resources_ResourceId" FOREIGN KEY ("ResourceId") REFERENCES "Resources" ("Id") ON DELETE RESTRICT
);

CREATE INDEX IF NOT EXISTS "IX_AppointmentResources_AppointmentId_ResourceId" ON "AppointmentResources" ("AppointmentId", "ResourceId");
CREATE INDEX IF NOT EXISTS "IX_AppointmentResources_AppointmentId" ON "AppointmentResources" ("AppointmentId");
CREATE INDEX IF NOT EXISTS "IX_AppointmentResources_ResourceId" ON "AppointmentResources" ("ResourceId");

COMMIT;







