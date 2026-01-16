-- Миграция: Добавление поддержки множественных сотрудников для назначений
-- Для групповых занятий, врачебных комиссий и т.д.

-- Создание таблицы AppointmentStaff (many-to-many связь)
CREATE TABLE IF NOT EXISTS "AppointmentStaff" (
    "Id" uuid NOT NULL DEFAULT gen_random_uuid(),
    "AppointmentId" uuid NOT NULL,
    "StaffId" uuid NOT NULL,
    "Role" text NOT NULL DEFAULT 'Primary',
    "IsPrimary" boolean NOT NULL DEFAULT false,
    "Notes" text NULL,
    "CreatedAt" timestamp with time zone NOT NULL DEFAULT CURRENT_TIMESTAMP,
    "UpdatedAt" timestamp with time zone NULL,
    "IsDeleted" boolean NOT NULL DEFAULT false,
    "DeletedAt" timestamp with time zone NULL,
    CONSTRAINT "PK_AppointmentStaff" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_AppointmentStaff_Appointments_AppointmentId" FOREIGN KEY ("AppointmentId") REFERENCES "Appointments" ("Id") ON DELETE CASCADE,
    CONSTRAINT "FK_AppointmentStaff_Staff_StaffId" FOREIGN KEY ("StaffId") REFERENCES "Staff" ("Id") ON DELETE RESTRICT,
    CONSTRAINT "UQ_AppointmentStaff_AppointmentId_StaffId" UNIQUE ("AppointmentId", "StaffId")
);

-- Индексы для оптимизации запросов
CREATE INDEX IF NOT EXISTS "IX_AppointmentStaff_AppointmentId" ON "AppointmentStaff" ("AppointmentId");
CREATE INDEX IF NOT EXISTS "IX_AppointmentStaff_StaffId" ON "AppointmentStaff" ("StaffId");
CREATE INDEX IF NOT EXISTS "IX_AppointmentStaff_StaffId_IsPrimary" ON "AppointmentStaff" ("StaffId", "IsPrimary");
CREATE INDEX IF NOT EXISTS "IX_AppointmentStaff_Role" ON "AppointmentStaff" ("Role");

-- Комментарии к полям
COMMENT ON TABLE "AppointmentStaff" IS 'Связь many-to-many между назначениями и сотрудниками для поддержки групповых занятий, комиссий';
COMMENT ON COLUMN "AppointmentStaff"."Role" IS 'Роль сотрудника: Primary (основной), Secondary (второй), Assistant (помощник), Observer (наблюдатель)';
COMMENT ON COLUMN "AppointmentStaff"."IsPrimary" IS 'Является ли этот сотрудник основным (для обратной совместимости)';

-- Миграция существующих данных: создаем записи AppointmentStaff для всех существующих назначений
INSERT INTO "AppointmentStaff" ("Id", "AppointmentId", "StaffId", "Role", "IsPrimary", "CreatedAt")
SELECT 
    gen_random_uuid(),
    a."Id",
    a."StaffId",
    'Primary',
    true,
    a."CreatedAt"
FROM "Appointments" a
WHERE NOT EXISTS (
    SELECT 1 FROM "AppointmentStaff" as2 
    WHERE as2."AppointmentId" = a."Id" 
    AND as2."StaffId" = a."StaffId"
)
AND a."IsDeleted" = false;

