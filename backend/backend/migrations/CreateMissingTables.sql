-- Создание всех недостающих таблиц
BEGIN;

-- Включение расширения для генерации случайных байтов (если еще не включено)
CREATE EXTENSION IF NOT EXISTS pgcrypto;

-- Таблица: Contracts (Договоры)
CREATE TABLE IF NOT EXISTS "Contracts" (
    "Id" uuid NOT NULL,
    "Type" integer NOT NULL,
    "Number" integer,
    "ReferralSource" integer NOT NULL,
    "PatientId" uuid,
    "FullName" text NOT NULL,
    "ContractNumber" text NOT NULL,
    "ContractDate" timestamp with time zone NOT NULL,
    "CourseType" integer NOT NULL,
    "Gender" integer NOT NULL,
    "DateOfBirth" timestamp with time zone NOT NULL,
    "Age" integer,
    "Address" text,
    "PrimaryPhone" text,
    "SecondaryPhone" text,
    "District" text,
    "Okrug" text,
    "LegalCapacity" text,
    "DisabilityGroup" integer,
    "MainDiagnosis" text,
    "ConcomitantDiseases" text,
    "CRI" text,
    "DisabilityValidityPeriod" timestamp with time zone,
    "SNILS" text,
    "MobilityRestriction" text,
    "MobilityMethod" integer NOT NULL,
    "ClinicAddress" text,
    "ServiceActDate" timestamp with time zone,
    "ClosingMonth" text,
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
    "RowVersion" bytea NOT NULL DEFAULT gen_random_bytes(8),
    "CreatedAt" timestamp with time zone NOT NULL DEFAULT (NOW() AT TIME ZONE 'UTC'),
    "UpdatedAt" timestamp with time zone,
    "IsDeleted" boolean NOT NULL DEFAULT false,
    "DeletedAt" timestamp with time zone,
    CONSTRAINT "PK_Contracts" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_Contracts_Patients_PatientId" FOREIGN KEY ("PatientId") REFERENCES "Patients" ("Id") ON DELETE SET NULL
);

CREATE INDEX IF NOT EXISTS "IX_Contracts_PatientId" ON "Contracts" ("PatientId");
CREATE INDEX IF NOT EXISTS "IX_Contracts_Type" ON "Contracts" ("Type");
CREATE INDEX IF NOT EXISTS "IX_Contracts_ContractDate" ON "Contracts" ("ContractDate");
CREATE INDEX IF NOT EXISTS "IX_Contracts_IsDeleted" ON "Contracts" ("IsDeleted");

-- Таблица: Equipment (Оборудование)
CREATE TABLE IF NOT EXISTS "Equipment" (
    "Id" uuid NOT NULL,
    "Name" text NOT NULL,
    "Model" text,
    "SerialNumber" text,
    "Manufacturer" text,
    "Description" text,
    "PurchaseDate" timestamp with time zone,
    "LastMaintenanceDate" timestamp with time zone,
    "NextMaintenanceDate" timestamp with time zone,
    "WarrantyExpiryDate" timestamp with time zone,
    "Status" integer NOT NULL DEFAULT 1,
    "IsActive" boolean NOT NULL DEFAULT true,
    "Location" text,
    "RoomId" uuid,
    "ResourceId" uuid,
    "CreatedAt" timestamp with time zone NOT NULL DEFAULT (NOW() AT TIME ZONE 'UTC'),
    "UpdatedAt" timestamp with time zone,
    "IsDeleted" boolean NOT NULL DEFAULT false,
    "DeletedAt" timestamp with time zone,
    CONSTRAINT "PK_Equipment" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_Equipment_Rooms_RoomId" FOREIGN KEY ("RoomId") REFERENCES "Rooms" ("Id") ON DELETE SET NULL,
    CONSTRAINT "FK_Equipment_Resources_ResourceId" FOREIGN KEY ("ResourceId") REFERENCES "Resources" ("Id") ON DELETE SET NULL
);

CREATE INDEX IF NOT EXISTS "IX_Equipment_RoomId" ON "Equipment" ("RoomId");
CREATE INDEX IF NOT EXISTS "IX_Equipment_ResourceId" ON "Equipment" ("ResourceId");
CREATE INDEX IF NOT EXISTS "IX_Equipment_Status_IsActive" ON "Equipment" ("Status", "IsActive");
CREATE INDEX IF NOT EXISTS "IX_Equipment_IsDeleted" ON "Equipment" ("IsDeleted");

-- Таблица: FeatureFlags (Флаги функций)
CREATE TABLE IF NOT EXISTS "FeatureFlags" (
    "Id" uuid NOT NULL,
    "Name" text NOT NULL,
    "Description" text,
    "IsEnabled" boolean NOT NULL DEFAULT false,
    "Type" integer NOT NULL DEFAULT 0,
    "Configuration" text,
    "Priority" integer NOT NULL DEFAULT 0,
    "StartDate" timestamp with time zone,
    "EndDate" timestamp with time zone,
    "Percentage" integer,
    "CreatedAt" timestamp with time zone NOT NULL DEFAULT (NOW() AT TIME ZONE 'UTC'),
    "UpdatedAt" timestamp with time zone,
    "IsDeleted" boolean NOT NULL DEFAULT false,
    "DeletedAt" timestamp with time zone,
    CONSTRAINT "PK_FeatureFlags" PRIMARY KEY ("Id")
);

CREATE UNIQUE INDEX IF NOT EXISTS "IX_FeatureFlags_Name" ON "FeatureFlags" ("Name") WHERE "IsDeleted" = false;
CREATE INDEX IF NOT EXISTS "IX_FeatureFlags_IsEnabled" ON "FeatureFlags" ("IsEnabled");
CREATE INDEX IF NOT EXISTS "IX_FeatureFlags_Priority" ON "FeatureFlags" ("Priority");

-- Таблица: procedureconclusions (Заключения по процедурам) - нижний регистр
CREATE TABLE IF NOT EXISTS "procedureconclusions" (
    "id" uuid NOT NULL,
    "appointmentid" uuid NOT NULL,
    "staffid" uuid NOT NULL,
    "patientid" uuid NOT NULL,
    "conclusiontype" text NOT NULL,
    "conclusiontext" text NOT NULL,
    "patientcomplaints" text,
    "objectivedata" text,
    "recommendations" text,
    "additionaldatajson" text,
    "conclusiondatetime" timestamp with time zone NOT NULL,
    "createdat" timestamp with time zone NOT NULL DEFAULT (NOW() AT TIME ZONE 'UTC'),
    "updatedat" timestamp with time zone,
    "isdeleted" boolean NOT NULL DEFAULT false,
    "deletedat" timestamp with time zone,
    CONSTRAINT "PK_procedureconclusions" PRIMARY KEY ("id"),
    CONSTRAINT "FK_procedureconclusions_Appointments_appointmentid" FOREIGN KEY ("appointmentid") REFERENCES "Appointments" ("Id") ON DELETE CASCADE,
    CONSTRAINT "FK_procedureconclusions_Staff_staffid" FOREIGN KEY ("staffid") REFERENCES "Staff" ("Id") ON DELETE RESTRICT,
    CONSTRAINT "FK_procedureconclusions_Patients_patientid" FOREIGN KEY ("patientid") REFERENCES "Patients" ("Id") ON DELETE CASCADE
);

CREATE INDEX IF NOT EXISTS "IX_procedureconclusions_appointmentid" ON "procedureconclusions" ("appointmentid");
CREATE INDEX IF NOT EXISTS "IX_procedureconclusions_staffid" ON "procedureconclusions" ("staffid");
CREATE INDEX IF NOT EXISTS "IX_procedureconclusions_patientid" ON "procedureconclusions" ("patientid");
CREATE INDEX IF NOT EXISTS "IX_procedureconclusions_conclusiondatetime" ON "procedureconclusions" ("conclusiondatetime");

-- Таблица: staffrooms (Связь сотрудников с кабинетами) - нижний регистр
CREATE TABLE IF NOT EXISTS "staffrooms" (
    "Id" uuid NOT NULL,
    "StaffId" uuid NOT NULL,
    "RoomId" uuid NOT NULL,
    "IsPrimary" boolean NOT NULL DEFAULT false,
    "AssignedDate" timestamp with time zone NOT NULL DEFAULT (NOW() AT TIME ZONE 'UTC'),
    "UnassignedDate" timestamp with time zone,
    "Notes" text,
    "CreatedAt" timestamp with time zone NOT NULL DEFAULT (NOW() AT TIME ZONE 'UTC'),
    "UpdatedAt" timestamp with time zone,
    "IsDeleted" boolean NOT NULL DEFAULT false,
    "DeletedAt" timestamp with time zone,
    CONSTRAINT "PK_staffrooms" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_staffrooms_Staff_StaffId" FOREIGN KEY ("StaffId") REFERENCES "Staff" ("Id") ON DELETE CASCADE,
    CONSTRAINT "FK_staffrooms_Rooms_RoomId" FOREIGN KEY ("RoomId") REFERENCES "Rooms" ("Id") ON DELETE CASCADE
);

CREATE UNIQUE INDEX IF NOT EXISTS "IX_staffrooms_StaffId_RoomId_IsDeleted" ON "staffrooms" ("StaffId", "RoomId", "IsDeleted") WHERE "IsDeleted" = false;
CREATE INDEX IF NOT EXISTS "IX_staffrooms_StaffId_IsPrimary" ON "staffrooms" ("StaffId", "IsPrimary");
CREATE INDEX IF NOT EXISTS "IX_staffrooms_RoomId" ON "staffrooms" ("RoomId");

-- Таблица: roomequipment (Связь кабинетов с оборудованием) - нижний регистр
CREATE TABLE IF NOT EXISTS "roomequipment" (
    "Id" uuid NOT NULL,
    "RoomId" uuid NOT NULL,
    "EquipmentId" uuid NOT NULL,
    "IsPermanent" boolean NOT NULL DEFAULT false,
    "InstalledDate" timestamp with time zone NOT NULL DEFAULT (NOW() AT TIME ZONE 'UTC'),
    "RemovedDate" timestamp with time zone,
    "Notes" text,
    "CreatedAt" timestamp with time zone NOT NULL DEFAULT (NOW() AT TIME ZONE 'UTC'),
    "UpdatedAt" timestamp with time zone,
    "IsDeleted" boolean NOT NULL DEFAULT false,
    "DeletedAt" timestamp with time zone,
    CONSTRAINT "PK_roomequipment" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_roomequipment_Rooms_RoomId" FOREIGN KEY ("RoomId") REFERENCES "Rooms" ("Id") ON DELETE CASCADE,
    CONSTRAINT "FK_roomequipment_Equipment_EquipmentId" FOREIGN KEY ("EquipmentId") REFERENCES "Equipment" ("Id") ON DELETE CASCADE
);

CREATE UNIQUE INDEX IF NOT EXISTS "IX_roomequipment_RoomId_EquipmentId_IsDeleted" ON "roomequipment" ("RoomId", "EquipmentId", "IsDeleted") WHERE "IsDeleted" = false;
CREATE INDEX IF NOT EXISTS "IX_roomequipment_RoomId_IsPermanent" ON "roomequipment" ("RoomId", "IsPermanent");
CREATE INDEX IF NOT EXISTS "IX_roomequipment_EquipmentId" ON "roomequipment" ("EquipmentId");

-- Таблица: staffequipment (Связь сотрудников с оборудованием) - нижний регистр
CREATE TABLE IF NOT EXISTS "staffequipment" (
    "Id" uuid NOT NULL,
    "StaffId" uuid NOT NULL,
    "EquipmentId" uuid NOT NULL,
    "IsResponsible" boolean NOT NULL DEFAULT false,
    "AssignedDate" timestamp with time zone NOT NULL DEFAULT (NOW() AT TIME ZONE 'UTC'),
    "UnassignedDate" timestamp with time zone,
    "Notes" text,
    "CreatedAt" timestamp with time zone NOT NULL DEFAULT (NOW() AT TIME ZONE 'UTC'),
    "UpdatedAt" timestamp with time zone,
    "IsDeleted" boolean NOT NULL DEFAULT false,
    "DeletedAt" timestamp with time zone,
    CONSTRAINT "PK_staffequipment" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_staffequipment_Staff_StaffId" FOREIGN KEY ("StaffId") REFERENCES "Staff" ("Id") ON DELETE CASCADE,
    CONSTRAINT "FK_staffequipment_Equipment_EquipmentId" FOREIGN KEY ("EquipmentId") REFERENCES "Equipment" ("Id") ON DELETE CASCADE
);

CREATE UNIQUE INDEX IF NOT EXISTS "IX_staffequipment_StaffId_EquipmentId_IsDeleted" ON "staffequipment" ("StaffId", "EquipmentId", "IsDeleted") WHERE "IsDeleted" = false;
CREATE INDEX IF NOT EXISTS "IX_staffequipment_StaffId_IsResponsible" ON "staffequipment" ("StaffId", "IsResponsible");
CREATE INDEX IF NOT EXISTS "IX_staffequipment_EquipmentId" ON "staffequipment" ("EquipmentId");

COMMIT;







