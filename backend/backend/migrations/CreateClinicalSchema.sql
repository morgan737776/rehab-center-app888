-- Создание схемы clinical и таблиц для клинических данных
BEGIN;

-- Включение расширения для генерации случайных байтов
CREATE EXTENSION IF NOT EXISTS pgcrypto;

-- Создание схемы
CREATE SCHEMA IF NOT EXISTS clinical;

-- Таблица: Encounters (Случаи обслуживания)
CREATE TABLE IF NOT EXISTS clinical."Encounters" (
    "Id" uuid NOT NULL,
    "PatientId" uuid NOT NULL,
    "StaffId" uuid,
    "StartTime" timestamp with time zone NOT NULL,
    "EndTime" timestamp with time zone,
    "Type" integer NOT NULL,
    "Status" integer NOT NULL DEFAULT 0,
    "Class" integer NOT NULL DEFAULT 0,
    "AppointmentId" uuid,
    "BedOccupancyId" uuid,
    "ChiefComplaint" text,
    "CreatedAt" timestamp with time zone NOT NULL DEFAULT (NOW() AT TIME ZONE 'UTC'),
    "UpdatedAt" timestamp with time zone,
    "IsDeleted" boolean NOT NULL DEFAULT false,
    "DeletedAt" timestamp with time zone,
    "RowVersion" bytea NOT NULL DEFAULT gen_random_bytes(8),
    CONSTRAINT "PK_Encounters" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_Encounters_Patients_PatientId" FOREIGN KEY ("PatientId") REFERENCES "Patients" ("Id") ON DELETE RESTRICT,
    CONSTRAINT "FK_Encounters_Staff_StaffId" FOREIGN KEY ("StaffId") REFERENCES "Staff" ("Id") ON DELETE SET NULL,
    CONSTRAINT "FK_Encounters_Appointments_AppointmentId" FOREIGN KEY ("AppointmentId") REFERENCES "Appointments" ("Id") ON DELETE SET NULL,
    CONSTRAINT "FK_Encounters_BedOccupancies_BedOccupancyId" FOREIGN KEY ("BedOccupancyId") REFERENCES "BedOccupancies" ("Id") ON DELETE SET NULL
);

CREATE INDEX IF NOT EXISTS "IX_Encounters_PatientId" ON clinical."Encounters" ("PatientId");
CREATE INDEX IF NOT EXISTS "IX_Encounters_StaffId" ON clinical."Encounters" ("StaffId");
CREATE INDEX IF NOT EXISTS "IX_Encounters_StartTime" ON clinical."Encounters" ("StartTime");
CREATE INDEX IF NOT EXISTS "IX_Encounters_PatientId_StartTime" ON clinical."Encounters" ("PatientId", "StartTime");
CREATE INDEX IF NOT EXISTS "IX_Encounters_Status_StartTime" ON clinical."Encounters" ("Status", "StartTime");
CREATE INDEX IF NOT EXISTS "IX_Encounters_AppointmentId" ON clinical."Encounters" ("AppointmentId");
CREATE INDEX IF NOT EXISTS "IX_Encounters_BedOccupancyId" ON clinical."Encounters" ("BedOccupancyId");

-- Таблица: ClinicalOrders (Клинические назначения)
CREATE TABLE IF NOT EXISTS clinical."ClinicalOrders" (
    "Id" uuid NOT NULL,
    "EncounterId" uuid NOT NULL,
    "StaffId" uuid NOT NULL,
    "Type" integer NOT NULL,
    "DrugId" uuid,
    "MedicationDetails" jsonb,
    "ServiceId" uuid,
    "LabTestCode" text,
    "LabTestName" text,
    "Instructions" text NOT NULL DEFAULT '',
    "Status" integer NOT NULL DEFAULT 0,
    "Priority" integer NOT NULL DEFAULT 0,
    "StartDate" timestamp with time zone,
    "EndDate" timestamp with time zone,
    "CancellationReason" text,
    "CancelledByStaffId" uuid,
    "CancelledAt" timestamp with time zone,
    "CreatedAt" timestamp with time zone NOT NULL DEFAULT (NOW() AT TIME ZONE 'UTC'),
    "UpdatedAt" timestamp with time zone,
    "IsDeleted" boolean NOT NULL DEFAULT false,
    "DeletedAt" timestamp with time zone,
    "RowVersion" bytea NOT NULL DEFAULT gen_random_bytes(8),
    CONSTRAINT "PK_ClinicalOrders" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_ClinicalOrders_Encounters_EncounterId" FOREIGN KEY ("EncounterId") REFERENCES clinical."Encounters" ("Id") ON DELETE CASCADE,
    CONSTRAINT "FK_ClinicalOrders_Staff_StaffId" FOREIGN KEY ("StaffId") REFERENCES "Staff" ("Id") ON DELETE RESTRICT,
    CONSTRAINT "FK_ClinicalOrders_Drugs_DrugId" FOREIGN KEY ("DrugId") REFERENCES "Drugs" ("Id") ON DELETE SET NULL,
    CONSTRAINT "FK_ClinicalOrders_Services_ServiceId" FOREIGN KEY ("ServiceId") REFERENCES "Services" ("Id") ON DELETE SET NULL,
    CONSTRAINT "FK_ClinicalOrders_Staff_CancelledByStaffId" FOREIGN KEY ("CancelledByStaffId") REFERENCES "Staff" ("Id") ON DELETE SET NULL
);

CREATE INDEX IF NOT EXISTS "IX_ClinicalOrders_EncounterId" ON clinical."ClinicalOrders" ("EncounterId");
CREATE INDEX IF NOT EXISTS "IX_ClinicalOrders_StaffId" ON clinical."ClinicalOrders" ("StaffId");
CREATE INDEX IF NOT EXISTS "IX_ClinicalOrders_Status" ON clinical."ClinicalOrders" ("Status");
CREATE INDEX IF NOT EXISTS "IX_ClinicalOrders_Type" ON clinical."ClinicalOrders" ("Type");

-- Таблица: OrderExecutions (Выполнения назначений)
CREATE TABLE IF NOT EXISTS clinical."OrderExecutions" (
    "Id" uuid NOT NULL,
    "OrderId" uuid NOT NULL,
    "ScheduledTime" timestamp with time zone NOT NULL,
    "ExecutedTime" timestamp with time zone,
    "ExecutedByStaffId" uuid,
    "Status" integer NOT NULL DEFAULT 0,
    "Notes" text,
    "Result" jsonb,
    "IsSigned" boolean NOT NULL DEFAULT false,
    "SignedAt" timestamp with time zone,
    "CreatedAt" timestamp with time zone NOT NULL DEFAULT (NOW() AT TIME ZONE 'UTC'),
    "UpdatedAt" timestamp with time zone,
    "IsDeleted" boolean NOT NULL DEFAULT false,
    "DeletedAt" timestamp with time zone,
    "RowVersion" bytea NOT NULL DEFAULT gen_random_bytes(8),
    CONSTRAINT "PK_OrderExecutions" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_OrderExecutions_ClinicalOrders_OrderId" FOREIGN KEY ("OrderId") REFERENCES clinical."ClinicalOrders" ("Id") ON DELETE CASCADE,
    CONSTRAINT "FK_OrderExecutions_Staff_ExecutedByStaffId" FOREIGN KEY ("ExecutedByStaffId") REFERENCES "Staff" ("Id") ON DELETE SET NULL
);

CREATE INDEX IF NOT EXISTS "IX_OrderExecutions_OrderId" ON clinical."OrderExecutions" ("OrderId");
CREATE INDEX IF NOT EXISTS "IX_OrderExecutions_ScheduledTime" ON clinical."OrderExecutions" ("ScheduledTime");
CREATE INDEX IF NOT EXISTS "IX_OrderExecutions_Status_ScheduledTime" ON clinical."OrderExecutions" ("Status", "ScheduledTime");
CREATE INDEX IF NOT EXISTS "IX_OrderExecutions_ExecutedByStaffId" ON clinical."OrderExecutions" ("ExecutedByStaffId") WHERE "ExecutedByStaffId" IS NOT NULL;
CREATE INDEX IF NOT EXISTS "IX_OrderExecutions_Pending" ON clinical."OrderExecutions" ("Status", "ScheduledTime", "ExecutedByStaffId") WHERE "Status" IN (1, 2);

-- Таблица: ClinicalDocuments (Клинические документы)
CREATE TABLE IF NOT EXISTS clinical."ClinicalDocuments" (
    "Id" uuid NOT NULL,
    "EncounterId" uuid NOT NULL,
    "StaffId" uuid NOT NULL,
    "Title" text NOT NULL,
    "TemplateId" uuid,
    "DocumentType" integer NOT NULL,
    "PrimaryDiagnosisICD10" text,
    "PrimaryDiagnosisDescription" text,
    "BloodPressureSystolic" integer,
    "BloodPressureDiastolic" integer,
    "HeartRate" integer,
    "Temperature" numeric,
    "RespiratoryRate" integer,
    "SpO2" integer,
    "ExaminationDate" timestamp with time zone NOT NULL,
    "StructuredData" jsonb NOT NULL DEFAULT '{}',
    "TextContent" text,
    "IsSigned" boolean NOT NULL DEFAULT false,
    "SignedAt" timestamp with time zone,
    "SignedByStaffId" uuid,
    "DigitalSignature" text,
    "PreviousVersionId" uuid,
    "VersionNumber" integer NOT NULL DEFAULT 1,
    "IsCurrentVersion" boolean NOT NULL DEFAULT true,
    "CreatedByStaffId" uuid NOT NULL,
    "CreatedAt" timestamp with time zone NOT NULL DEFAULT (NOW() AT TIME ZONE 'UTC'),
    "ModifiedByStaffId" uuid,
    "ModifiedAt" timestamp with time zone,
    "UpdatedAt" timestamp with time zone,
    "IsDeleted" boolean NOT NULL DEFAULT false,
    "DeletedAt" timestamp with time zone,
    "RowVersion" bytea NOT NULL DEFAULT gen_random_bytes(8),
    CONSTRAINT "PK_ClinicalDocuments" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_ClinicalDocuments_Encounters_EncounterId" FOREIGN KEY ("EncounterId") REFERENCES clinical."Encounters" ("Id") ON DELETE CASCADE,
    CONSTRAINT "FK_ClinicalDocuments_Staff_StaffId" FOREIGN KEY ("StaffId") REFERENCES "Staff" ("Id") ON DELETE RESTRICT,
    CONSTRAINT "FK_ClinicalDocuments_DocumentTemplates_TemplateId" FOREIGN KEY ("TemplateId") REFERENCES "DocumentTemplates" ("Id") ON DELETE SET NULL,
    CONSTRAINT "FK_ClinicalDocuments_Staff_SignedByStaffId" FOREIGN KEY ("SignedByStaffId") REFERENCES "Staff" ("Id") ON DELETE SET NULL,
    CONSTRAINT "FK_ClinicalDocuments_ClinicalDocuments_PreviousVersionId" FOREIGN KEY ("PreviousVersionId") REFERENCES clinical."ClinicalDocuments" ("Id") ON DELETE RESTRICT
);

CREATE INDEX IF NOT EXISTS "IX_ClinicalDocuments_EncounterId" ON clinical."ClinicalDocuments" ("EncounterId");
CREATE INDEX IF NOT EXISTS "IX_ClinicalDocuments_StaffId" ON clinical."ClinicalDocuments" ("StaffId");
CREATE INDEX IF NOT EXISTS "IX_ClinicalDocuments_ExaminationDate" ON clinical."ClinicalDocuments" ("ExaminationDate");
CREATE INDEX IF NOT EXISTS "IX_ClinicalDocuments_PrimaryDiagnosisICD10" ON clinical."ClinicalDocuments" ("PrimaryDiagnosisICD10") WHERE "PrimaryDiagnosisICD10" IS NOT NULL;
CREATE INDEX IF NOT EXISTS "IX_ClinicalDocuments_ExaminationDate_Diagnosis" ON clinical."ClinicalDocuments" ("ExaminationDate", "PrimaryDiagnosisICD10");
CREATE INDEX IF NOT EXISTS "IX_ClinicalDocuments_VitalSigns" ON clinical."ClinicalDocuments" ("BloodPressureSystolic", "HeartRate", "Temperature") WHERE "BloodPressureSystolic" IS NOT NULL;
CREATE INDEX IF NOT EXISTS "IX_ClinicalDocuments_IsSigned" ON clinical."ClinicalDocuments" ("IsSigned");
CREATE INDEX IF NOT EXISTS "IX_ClinicalDocuments_CurrentVersion_Encounter" ON clinical."ClinicalDocuments" ("IsCurrentVersion", "EncounterId");
CREATE INDEX IF NOT EXISTS "IX_ClinicalDocuments_StructuredData_gin" ON clinical."ClinicalDocuments" USING gin ("StructuredData" jsonb_path_ops);

-- Таблица: EncounterDiagnoses (Диагнозы по случаю)
CREATE TABLE IF NOT EXISTS clinical."EncounterDiagnoses" (
    "Id" uuid NOT NULL,
    "EncounterId" uuid NOT NULL,
    "ICD10Code" text NOT NULL,
    "Description" text NOT NULL,
    "Type" integer NOT NULL,
    "IsPrimary" boolean NOT NULL DEFAULT false,
    "CreatedAt" timestamp with time zone NOT NULL DEFAULT (NOW() AT TIME ZONE 'UTC'),
    "UpdatedAt" timestamp with time zone,
    "IsDeleted" boolean NOT NULL DEFAULT false,
    "DeletedAt" timestamp with time zone,
    CONSTRAINT "PK_EncounterDiagnoses" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_EncounterDiagnoses_Encounters_EncounterId" FOREIGN KEY ("EncounterId") REFERENCES clinical."Encounters" ("Id") ON DELETE CASCADE
);

CREATE INDEX IF NOT EXISTS "IX_EncounterDiagnoses_EncounterId" ON clinical."EncounterDiagnoses" ("EncounterId");
CREATE INDEX IF NOT EXISTS "IX_EncounterDiagnoses_ICD10Code" ON clinical."EncounterDiagnoses" ("ICD10Code");

COMMIT;

