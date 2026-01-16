-- Миграция: Создание таблицы Contracts для учета договоров
-- Дата: 2025-01-15

-- Создание таблицы Contracts
CREATE TABLE IF NOT EXISTS "Contracts" (
    "Id" uuid NOT NULL,
    "Type" integer NOT NULL,
    "Number" integer NULL,
    "ReferralSource" integer NOT NULL,
    "PatientId" uuid NULL,
    "FullName" text NOT NULL,
    "ContractNumber" text NOT NULL,
    "ContractDate" timestamp with time zone NOT NULL,
    "CourseType" integer NOT NULL,
    "Gender" integer NOT NULL,
    "DateOfBirth" timestamp with time zone NOT NULL,
    "Age" integer NULL,
    "Address" text NULL,
    "PrimaryPhone" text NULL,
    "SecondaryPhone" text NULL,
    "District" text NULL,
    "Okrug" text NULL,
    "LegalCapacity" text NULL,
    "DisabilityGroup" integer NULL,
    "MainDiagnosis" text NULL,
    "ConcomitantDiseases" text NULL,
    "CRI" text NULL,
    "DisabilityValidityPeriod" timestamp with time zone NULL,
    "SNILS" text NULL,
    "MobilityRestriction" text NULL,
    "MobilityMethod" integer NOT NULL,
    "ClinicAddress" text NULL,
    "ServiceActDate" timestamp with time zone NULL,
    "ClosingMonth" text NULL,
    "Physiotherapy" integer NOT NULL DEFAULT 0,
    "LaserTherapy" integer NOT NULL DEFAULT 0,
    "Magnetotherapy" integer NOT NULL DEFAULT 0,
    "LightTherapy" integer NOT NULL DEFAULT 0,
    "Electrotherapy" integer NOT NULL DEFAULT 0,
    "Darsonvalization" integer NOT NULL DEFAULT 0,
    "Phonophoresis" integer NOT NULL DEFAULT 0,
    "Mechanotherapy" integer NOT NULL DEFAULT 0,
    "Kinesiotaping" integer NOT NULL DEFAULT 0,
    "BiofeedbackTherapy" integer NOT NULL DEFAULT 0,
    "TherapeuticExercise" integer NOT NULL DEFAULT 0,
    "TherapeuticMassage" integer NOT NULL DEFAULT 0,
    "ManualMassage" integer NOT NULL DEFAULT 0,
    "ApparatusLymphaticDrainageMassage" integer NOT NULL DEFAULT 0,
    "LogopedicAssistanceTotal" integer NOT NULL DEFAULT 0,
    "LogopedicExamination" integer NOT NULL DEFAULT 0,
    "LogopedicSession" integer NOT NULL DEFAULT 0,
    "LogopedicMassage" integer NOT NULL DEFAULT 0,
    "Observation" integer NOT NULL DEFAULT 0,
    "HealthStatusAssessment" integer NOT NULL DEFAULT 0,
    "DisabilityCapabilitiesDiagnosis" integer NOT NULL DEFAULT 0,
    "ECG" integer NOT NULL DEFAULT 0,
    "SelfCareSkillsRestoration" integer NOT NULL DEFAULT 0,
    "SocioEnvironmentalCounseling" integer NOT NULL DEFAULT 0,
    "PedagogicalEducation" integer NOT NULL DEFAULT 0,
    "PsychologicalCounseling" integer NOT NULL DEFAULT 0,
    "PsychologicalDiagnostics" integer NOT NULL DEFAULT 0,
    "PsychologicalCorrection" integer NOT NULL DEFAULT 0,
    "TotalCourses" integer NOT NULL DEFAULT 0,
    "TotalAmount" numeric(18,2) NOT NULL DEFAULT 0,
    "CreatedAt" timestamp with time zone NOT NULL DEFAULT (now() at time zone 'utc'),
    "UpdatedAt" timestamp with time zone NULL,
    "IsDeleted" boolean NOT NULL DEFAULT false,
    "DeletedAt" timestamp with time zone NULL,
    CONSTRAINT "PK_Contracts" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_Contracts_Patients_PatientId" FOREIGN KEY ("PatientId") REFERENCES "Patients" ("Id") ON DELETE SET NULL
);

-- Создание индексов для оптимизации поиска
CREATE INDEX IF NOT EXISTS "IX_Contracts_ContractNumber" ON "Contracts" ("ContractNumber");
CREATE INDEX IF NOT EXISTS "IX_Contracts_ContractDate" ON "Contracts" ("ContractDate");
CREATE INDEX IF NOT EXISTS "IX_Contracts_Type_ContractDate" ON "Contracts" ("Type", "ContractDate");
CREATE INDEX IF NOT EXISTS "IX_Contracts_FullName" ON "Contracts" ("FullName");
CREATE INDEX IF NOT EXISTS "IX_Contracts_PatientId" ON "Contracts" ("PatientId");
CREATE INDEX IF NOT EXISTS "IX_Contracts_IsDeleted" ON "Contracts" ("IsDeleted");

