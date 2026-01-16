-- Создание схемы clinical для клинических сущностей ЕМИАС
-- Этот скрипт создает схему и все необходимые таблицы с оптимизированными индексами

-- Создание схемы
CREATE SCHEMA IF NOT EXISTS clinical;

-- ============================================
-- Таблица Encounters (Случаи обслуживания)
-- ============================================
CREATE TABLE IF NOT EXISTS clinical."Encounters" (
    "Id" uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    "PatientId" uuid NOT NULL,
    "StaffId" uuid,
    "StartTime" timestamp with time zone NOT NULL,
    "EndTime" timestamp with time zone,
    "Type" integer NOT NULL,
    "Status" integer NOT NULL DEFAULT 1,
    "Class" integer NOT NULL DEFAULT 1,
    "AppointmentId" uuid,
    "BedOccupancyId" uuid,
    "ChiefComplaint" varchar(500),
    "CreatedAt" timestamp with time zone NOT NULL DEFAULT NOW(),
    "UpdatedAt" timestamp with time zone,
    "IsDeleted" boolean NOT NULL DEFAULT false,
    "DeletedAt" timestamp with time zone,
    "RowVersion" bytea NOT NULL,
    
    FOREIGN KEY ("PatientId") REFERENCES "Patients"("Id") ON DELETE RESTRICT,
    FOREIGN KEY ("StaffId") REFERENCES "Staff"("Id") ON DELETE SET NULL,
    FOREIGN KEY ("AppointmentId") REFERENCES "Appointments"("Id") ON DELETE SET NULL,
    FOREIGN KEY ("BedOccupancyId") REFERENCES "BedOccupancies"("Id") ON DELETE SET NULL
);

-- Индексы для Encounters
CREATE INDEX IF NOT EXISTS "IX_Encounters_PatientId" ON clinical."Encounters"("PatientId");
CREATE INDEX IF NOT EXISTS "IX_Encounters_StaffId" ON clinical."Encounters"("StaffId");
CREATE INDEX IF NOT EXISTS "IX_Encounters_StartTime" ON clinical."Encounters"("StartTime" DESC);
CREATE INDEX IF NOT EXISTS "IX_Encounters_PatientId_StartTime" ON clinical."Encounters"("PatientId", "StartTime" DESC);
CREATE INDEX IF NOT EXISTS "IX_Encounters_Status_StartTime" ON clinical."Encounters"("Status", "StartTime" DESC);
CREATE INDEX IF NOT EXISTS "IX_Encounters_AppointmentId" ON clinical."Encounters"("AppointmentId") WHERE "AppointmentId" IS NOT NULL;
CREATE INDEX IF NOT EXISTS "IX_Encounters_BedOccupancyId" ON clinical."Encounters"("BedOccupancyId") WHERE "BedOccupancyId" IS NOT NULL;

-- ============================================
-- Таблица ClinicalDocuments (Клинические документы)
-- ============================================
CREATE TABLE IF NOT EXISTS clinical."ClinicalDocuments" (
    "Id" uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    "EncounterId" uuid NOT NULL,
    "StaffId" uuid NOT NULL,
    "Title" varchar(200) NOT NULL,
    "TemplateId" uuid,
    "DocumentType" integer NOT NULL,
    
    -- Ключевые поля - вынесены из JSONB для индексации
    "PrimaryDiagnosisICD10" varchar(10),
    "PrimaryDiagnosisDescription" varchar(500),
    "BloodPressureSystolic" integer,
    "BloodPressureDiastolic" integer,
    "HeartRate" integer,
    "Temperature" decimal(4,2),
    "RespiratoryRate" integer,
    "SpO2" integer,
    "ExaminationDate" timestamp with time zone NOT NULL,
    
    -- JSONB для гибкости (специфические данные)
    "StructuredData" jsonb NOT NULL DEFAULT '{}',
    "TextContent" text,
    
    -- Статус подписания
    "IsSigned" boolean NOT NULL DEFAULT false,
    "SignedAt" timestamp with time zone,
    "SignedByStaffId" uuid,
    "DigitalSignature" varchar(512),
    
    -- Версионирование
    "PreviousVersionId" uuid,
    "VersionNumber" integer NOT NULL DEFAULT 1,
    "IsCurrentVersion" boolean NOT NULL DEFAULT true,
    
    -- Аудит
    "CreatedByStaffId" uuid NOT NULL,
    "CreatedAt" timestamp with time zone NOT NULL DEFAULT NOW(),
    "ModifiedByStaffId" uuid,
    "ModifiedAt" timestamp with time zone,
    "UpdatedAt" timestamp with time zone,
    "IsDeleted" boolean NOT NULL DEFAULT false,
    "DeletedAt" timestamp with time zone,
    "RowVersion" bytea NOT NULL,
    
    FOREIGN KEY ("EncounterId") REFERENCES clinical."Encounters"("Id") ON DELETE CASCADE,
    FOREIGN KEY ("StaffId") REFERENCES "Staff"("Id") ON DELETE RESTRICT,
    FOREIGN KEY ("TemplateId") REFERENCES "DocumentTemplates"("Id") ON DELETE SET NULL,
    FOREIGN KEY ("SignedByStaffId") REFERENCES "Staff"("Id") ON DELETE SET NULL,
    FOREIGN KEY ("CreatedByStaffId") REFERENCES "Staff"("Id") ON DELETE RESTRICT,
    FOREIGN KEY ("ModifiedByStaffId") REFERENCES "Staff"("Id") ON DELETE SET NULL,
    FOREIGN KEY ("PreviousVersionId") REFERENCES clinical."ClinicalDocuments"("Id") ON DELETE RESTRICT
);

-- Индексы для ClinicalDocuments (обычные колонки)
CREATE INDEX IF NOT EXISTS "IX_ClinicalDocuments_EncounterId" ON clinical."ClinicalDocuments"("EncounterId");
CREATE INDEX IF NOT EXISTS "IX_ClinicalDocuments_StaffId" ON clinical."ClinicalDocuments"("StaffId");
CREATE INDEX IF NOT EXISTS "IX_ClinicalDocuments_ExaminationDate" ON clinical."ClinicalDocuments"("ExaminationDate" DESC);
CREATE INDEX IF NOT EXISTS "IX_ClinicalDocuments_PrimaryDiagnosisICD10" ON clinical."ClinicalDocuments"("PrimaryDiagnosisICD10") WHERE "PrimaryDiagnosisICD10" IS NOT NULL;
CREATE INDEX IF NOT EXISTS "IX_ClinicalDocuments_ExaminationDate_Diagnosis" ON clinical."ClinicalDocuments"("ExaminationDate" DESC, "PrimaryDiagnosisICD10") WHERE "PrimaryDiagnosisICD10" IS NOT NULL;
CREATE INDEX IF NOT EXISTS "IX_ClinicalDocuments_VitalSigns" ON clinical."ClinicalDocuments"("BloodPressureSystolic", "HeartRate", "Temperature") WHERE "BloodPressureSystolic" IS NOT NULL;
CREATE INDEX IF NOT EXISTS "IX_ClinicalDocuments_IsSigned" ON clinical."ClinicalDocuments"("IsSigned");
CREATE INDEX IF NOT EXISTS "IX_ClinicalDocuments_CurrentVersion_Encounter" ON clinical."ClinicalDocuments"("IsCurrentVersion", "EncounterId") WHERE "IsCurrentVersion" = true;

-- JSONB индекс (GIN) для поиска по структурированным данным
CREATE INDEX IF NOT EXISTS "IX_ClinicalDocuments_StructuredData_gin" 
    ON clinical."ClinicalDocuments" 
    USING GIN ("StructuredData" jsonb_path_ops);

-- Полнотекстовый поиск (GIN) по текстовому содержимому
CREATE INDEX IF NOT EXISTS "IX_ClinicalDocuments_TextContent_FTS" 
    ON clinical."ClinicalDocuments" 
    USING GIN (to_tsvector('russian', "TextContent"))
    WHERE "TextContent" IS NOT NULL;

-- ============================================
-- Таблица ClinicalOrders (Клинические назначения)
-- ============================================
CREATE TABLE IF NOT EXISTS clinical."ClinicalOrders" (
    "Id" uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    "EncounterId" uuid NOT NULL,
    "StaffId" uuid NOT NULL,
    "Type" integer NOT NULL,
    "DrugId" uuid,
    "MedicationDetails" jsonb,
    "ServiceId" uuid,
    "LabTestCode" varchar(50),
    "LabTestName" varchar(200),
    "Instructions" varchar(1000) NOT NULL,
    "Status" integer NOT NULL DEFAULT 1,
    "Priority" integer NOT NULL DEFAULT 3,
    "StartDate" timestamp with time zone,
    "EndDate" timestamp with time zone,
    "CancellationReason" varchar(500),
    "CancelledByStaffId" uuid,
    "CancelledAt" timestamp with time zone,
    "CreatedAt" timestamp with time zone NOT NULL DEFAULT NOW(),
    "UpdatedAt" timestamp with time zone,
    "IsDeleted" boolean NOT NULL DEFAULT false,
    "DeletedAt" timestamp with time zone,
    "RowVersion" bytea NOT NULL,
    
    FOREIGN KEY ("EncounterId") REFERENCES clinical."Encounters"("Id") ON DELETE CASCADE,
    FOREIGN KEY ("StaffId") REFERENCES "Staff"("Id") ON DELETE RESTRICT,
    FOREIGN KEY ("DrugId") REFERENCES "Drugs"("Id") ON DELETE RESTRICT,
    FOREIGN KEY ("ServiceId") REFERENCES "Services"("Id") ON DELETE RESTRICT,
    FOREIGN KEY ("CancelledByStaffId") REFERENCES "Staff"("Id") ON DELETE SET NULL
);

-- Индексы для ClinicalOrders
CREATE INDEX IF NOT EXISTS "IX_ClinicalOrders_EncounterId" ON clinical."ClinicalOrders"("EncounterId");
CREATE INDEX IF NOT EXISTS "IX_ClinicalOrders_StaffId" ON clinical."ClinicalOrders"("StaffId");
CREATE INDEX IF NOT EXISTS "IX_ClinicalOrders_Status" ON clinical."ClinicalOrders"("Status");
CREATE INDEX IF NOT EXISTS "IX_ClinicalOrders_Status_StartDate" ON clinical."ClinicalOrders"("Status", "StartDate");
CREATE INDEX IF NOT EXISTS "IX_ClinicalOrders_DrugId" ON clinical."ClinicalOrders"("DrugId") WHERE "DrugId" IS NOT NULL;
CREATE INDEX IF NOT EXISTS "IX_ClinicalOrders_ServiceId" ON clinical."ClinicalOrders"("ServiceId") WHERE "ServiceId" IS NOT NULL;

-- ============================================
-- Таблица OrderExecutions (Лист назначений)
-- ============================================
CREATE TABLE IF NOT EXISTS clinical."OrderExecutions" (
    "Id" uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    "OrderId" uuid NOT NULL,
    "ScheduledTime" timestamp with time zone NOT NULL,
    "ExecutedTime" timestamp with time zone,
    "ExecutedByStaffId" uuid,
    "Status" integer NOT NULL DEFAULT 1,
    "Notes" varchar(1000),
    "Result" jsonb,
    "IsSigned" boolean NOT NULL DEFAULT false,
    "SignedAt" timestamp with time zone,
    "CreatedAt" timestamp with time zone NOT NULL DEFAULT NOW(),
    "UpdatedAt" timestamp with time zone,
    "IsDeleted" boolean NOT NULL DEFAULT false,
    "DeletedAt" timestamp with time zone,
    "RowVersion" bytea NOT NULL,
    
    FOREIGN KEY ("OrderId") REFERENCES clinical."ClinicalOrders"("Id") ON DELETE CASCADE,
    FOREIGN KEY ("ExecutedByStaffId") REFERENCES "Staff"("Id") ON DELETE SET NULL
);

-- Индексы для OrderExecutions
CREATE INDEX IF NOT EXISTS "IX_OrderExecutions_OrderId" ON clinical."OrderExecutions"("OrderId");
CREATE INDEX IF NOT EXISTS "IX_OrderExecutions_ScheduledTime" ON clinical."OrderExecutions"("ScheduledTime");
CREATE INDEX IF NOT EXISTS "IX_OrderExecutions_Status_ScheduledTime" ON clinical."OrderExecutions"("Status", "ScheduledTime");
CREATE INDEX IF NOT EXISTS "IX_OrderExecutions_ExecutedByStaffId" ON clinical."OrderExecutions"("ExecutedByStaffId") WHERE "ExecutedByStaffId" IS NOT NULL;
CREATE INDEX IF NOT EXISTS "IX_OrderExecutions_Pending" ON clinical."OrderExecutions"("Status", "ScheduledTime", "ExecutedByStaffId") WHERE "Status" IN (1, 2);

-- ============================================
-- Таблица EncounterDiagnoses (Диагнозы в рамках Encounter)
-- ============================================
CREATE TABLE IF NOT EXISTS clinical."EncounterDiagnoses" (
    "Id" uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    "EncounterId" uuid NOT NULL,
    "ICD10Code" varchar(10) NOT NULL,
    "Description" varchar(500) NOT NULL,
    "Type" integer NOT NULL,
    "Status" integer NOT NULL DEFAULT 1,
    "IsPrimary" boolean NOT NULL DEFAULT false,
    "DiagnosedDate" timestamp with time zone NOT NULL,
    "DiagnosedByStaffId" uuid,
    "CreatedAt" timestamp with time zone NOT NULL DEFAULT NOW(),
    "UpdatedAt" timestamp with time zone,
    "IsDeleted" boolean NOT NULL DEFAULT false,
    "DeletedAt" timestamp with time zone,
    "RowVersion" bytea NOT NULL,
    
    FOREIGN KEY ("EncounterId") REFERENCES clinical."Encounters"("Id") ON DELETE CASCADE,
    FOREIGN KEY ("DiagnosedByStaffId") REFERENCES "Staff"("Id") ON DELETE SET NULL
);

-- Индексы для EncounterDiagnoses
CREATE INDEX IF NOT EXISTS "IX_EncounterDiagnoses_EncounterId" ON clinical."EncounterDiagnoses"("EncounterId");
CREATE INDEX IF NOT EXISTS "IX_EncounterDiagnoses_ICD10Code" ON clinical."EncounterDiagnoses"("ICD10Code");
CREATE INDEX IF NOT EXISTS "IX_EncounterDiagnoses_EncounterId_IsPrimary" ON clinical."EncounterDiagnoses"("EncounterId", "IsPrimary") WHERE "IsPrimary" = true;
CREATE INDEX IF NOT EXISTS "IX_EncounterDiagnoses_Type_Status" ON clinical."EncounterDiagnoses"("Type", "Status");

-- Уникальный индекс: только один основной диагноз на Encounter
CREATE UNIQUE INDEX IF NOT EXISTS "IX_EncounterDiagnoses_UniquePrimary" 
    ON clinical."EncounterDiagnoses"("EncounterId", "IsPrimary") 
    WHERE "IsPrimary" = true;

-- Комментарии к таблицам
COMMENT ON SCHEMA clinical IS 'Схема для клинических сущностей ЕМИАС (Encounter Model)';
COMMENT ON TABLE clinical."Encounters" IS 'Случаи обслуживания - центральная сущность ЕМИАС';
COMMENT ON TABLE clinical."ClinicalDocuments" IS 'Клинические документы (протоколы осмотров, выписки)';
COMMENT ON TABLE clinical."ClinicalOrders" IS 'Клинические назначения (CPOE - Computerized Physician Order Entry)';
COMMENT ON TABLE clinical."OrderExecutions" IS 'Лист назначений для медсестер';
COMMENT ON TABLE clinical."EncounterDiagnoses" IS 'Диагнозы, установленные в рамках случая обслуживания';

-- Комментарии к полям
COMMENT ON COLUMN clinical."ClinicalDocuments"."StructuredData" IS 'JSONB - структурированные данные осмотра (SOAP)';
COMMENT ON COLUMN clinical."ClinicalDocuments"."TextContent" IS 'Текстовое представление документа для полнотекстового поиска';
COMMENT ON COLUMN clinical."ClinicalDocuments"."PrimaryDiagnosisICD10" IS 'Основной диагноз (вынесен из JSONB для индексации)';
COMMENT ON COLUMN clinical."ClinicalDocuments"."IsCurrentVersion" IS 'Только последняя версия документа активна';

