-- Миграция: Создание таблиц для системы контроля качества

-- Таблица инцидентов качества
CREATE TABLE IF NOT EXISTS "QualityIncidents" (
    "Id" uuid NOT NULL,
    "Title" text NOT NULL,
    "Description" text NOT NULL,
    "Severity" integer NOT NULL,
    "Status" integer NOT NULL,
    "Category" text NULL,
    "IncidentDate" timestamp with time zone NOT NULL,
    "ReportedById" uuid NOT NULL,
    "AssignedToId" uuid NULL,
    "PatientId" uuid NULL,
    "StaffId" uuid NULL,
    "Location" text NULL,
    "RootCause" text NULL,
    "CorrectiveAction" text NULL,
    "PreventiveAction" text NULL,
    "ResolutionDate" timestamp with time zone NULL,
    "CreatedAt" timestamp with time zone NOT NULL DEFAULT (now() AT TIME ZONE 'utc'),
    "UpdatedAt" timestamp with time zone NOT NULL DEFAULT (now() AT TIME ZONE 'utc'),
    "DeletedAt" timestamp with time zone NULL,
    "IsDeleted" boolean NOT NULL DEFAULT false,
    CONSTRAINT "PK_QualityIncidents" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_QualityIncidents_AspNetUsers_ReportedById" FOREIGN KEY ("ReportedById") REFERENCES "AspNetUsers" ("Id") ON DELETE RESTRICT,
    CONSTRAINT "FK_QualityIncidents_AspNetUsers_AssignedToId" FOREIGN KEY ("AssignedToId") REFERENCES "AspNetUsers" ("Id") ON DELETE SET NULL,
    CONSTRAINT "FK_QualityIncidents_Patients_PatientId" FOREIGN KEY ("PatientId") REFERENCES "Patients" ("Id") ON DELETE SET NULL,
    CONSTRAINT "FK_QualityIncidents_Staff_StaffId" FOREIGN KEY ("StaffId") REFERENCES "Staff" ("Id") ON DELETE SET NULL
);

-- Таблица индикаторов качества
CREATE TABLE IF NOT EXISTS "QualityIndicators" (
    "Id" uuid NOT NULL,
    "Name" text NOT NULL,
    "Description" text NULL,
    "Category" text NOT NULL,
    "TargetValue" numeric(18,2) NOT NULL,
    "CurrentValue" numeric(18,2) NOT NULL,
    "Unit" text NOT NULL,
    "MeasurementPeriod" text NOT NULL,
    "IsActive" boolean NOT NULL DEFAULT true,
    "CreatedAt" timestamp with time zone NOT NULL DEFAULT (now() AT TIME ZONE 'utc'),
    "UpdatedAt" timestamp with time zone NOT NULL DEFAULT (now() AT TIME ZONE 'utc'),
    "DeletedAt" timestamp with time zone NULL,
    "IsDeleted" boolean NOT NULL DEFAULT false,
    CONSTRAINT "PK_QualityIndicators" PRIMARY KEY ("Id")
);

-- Таблица аудитов качества
CREATE TABLE IF NOT EXISTS "QualityAudits" (
    "Id" uuid NOT NULL,
    "Title" text NOT NULL,
    "Description" text NULL,
    "AuditType" text NOT NULL,
    "AuditDate" timestamp with time zone NOT NULL,
    "AuditorId" uuid NOT NULL,
    "Department" text NULL,
    "Findings" text NULL,
    "Recommendations" text NULL,
    "Status" integer NOT NULL,
    "CreatedAt" timestamp with time zone NOT NULL DEFAULT (now() AT TIME ZONE 'utc'),
    "UpdatedAt" timestamp with time zone NOT NULL DEFAULT (now() AT TIME ZONE 'utc'),
    "DeletedAt" timestamp with time zone NULL,
    "IsDeleted" boolean NOT NULL DEFAULT false,
    CONSTRAINT "PK_QualityAudits" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_QualityAudits_AspNetUsers_AuditorId" FOREIGN KEY ("AuditorId") REFERENCES "AspNetUsers" ("Id") ON DELETE RESTRICT
);

-- Создаём индексы для быстрого доступа
CREATE INDEX IF NOT EXISTS "IX_QualityIncidents_ReportedById" ON "QualityIncidents" ("ReportedById") WHERE NOT "IsDeleted";
CREATE INDEX IF NOT EXISTS "IX_QualityIncidents_AssignedToId" ON "QualityIncidents" ("AssignedToId") WHERE NOT "IsDeleted";
CREATE INDEX IF NOT EXISTS "IX_QualityIncidents_PatientId" ON "QualityIncidents" ("PatientId") WHERE NOT "IsDeleted";
CREATE INDEX IF NOT EXISTS "IX_QualityIncidents_StaffId" ON "QualityIncidents" ("StaffId") WHERE NOT "IsDeleted";
CREATE INDEX IF NOT EXISTS "IX_QualityIncidents_IncidentDate" ON "QualityIncidents" ("IncidentDate") WHERE NOT "IsDeleted";
CREATE INDEX IF NOT EXISTS "IX_QualityIncidents_Status" ON "QualityIncidents" ("Status") WHERE NOT "IsDeleted";

CREATE INDEX IF NOT EXISTS "IX_QualityIndicators_Category" ON "QualityIndicators" ("Category") WHERE NOT "IsDeleted";
CREATE INDEX IF NOT EXISTS "IX_QualityIndicators_IsActive" ON "QualityIndicators" ("IsActive") WHERE NOT "IsDeleted";

CREATE INDEX IF NOT EXISTS "IX_QualityAudits_AuditorId" ON "QualityAudits" ("AuditorId") WHERE NOT "IsDeleted";
CREATE INDEX IF NOT EXISTS "IX_QualityAudits_AuditDate" ON "QualityAudits" ("AuditDate") WHERE NOT "IsDeleted";
CREATE INDEX IF NOT EXISTS "IX_QualityAudits_Status" ON "QualityAudits" ("Status") WHERE NOT "IsDeleted";

-- Вставляем запись о миграции
INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20251109_AddQualityControlTables', '8.0.0')
ON CONFLICT ("MigrationId") DO NOTHING;

