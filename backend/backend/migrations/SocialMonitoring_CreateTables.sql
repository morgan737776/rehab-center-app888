-- Миграция для модуля "Социальный мониторинг"
-- Выполните этот скрипт в базе данных PostgreSQL

BEGIN TRANSACTION;

-- Таблица: CallRecords (Реестр звонков)
CREATE TABLE IF NOT EXISTS "CallRecords" (
    "Id" uuid NOT NULL,
    "CallNumber" text NOT NULL,
    "FirstName" text NOT NULL,
    "LastName" text NOT NULL,
    "MiddleName" text,
    "DateOfBirth" timestamp with time zone,
    "Gender" integer,
    "Phone" text,
    "Email" text,
    "Address" text,
    "AddressLatitude" double precision,
    "AddressLongitude" double precision,
    "DisabilityInfo" text,
    "DiseaseInfo" text,
    "ICD10Code" text,
    "Status" integer NOT NULL DEFAULT 0,
    "OperatorId" uuid NOT NULL,
    "PatientId" uuid,
    "Notes" text,
    "AudioFilePath" text,
    "Transcription" text,
    "CallDateTime" timestamp with time zone NOT NULL DEFAULT (NOW() AT TIME ZONE 'UTC'),
    "CreatedAt" timestamp with time zone NOT NULL DEFAULT (NOW() AT TIME ZONE 'UTC'),
    "UpdatedAt" timestamp with time zone,
    "DeletedAt" timestamp with time zone,
    "IsDeleted" boolean NOT NULL DEFAULT false,
    CONSTRAINT "PK_CallRecords" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_CallRecords_Staff_OperatorId" FOREIGN KEY ("OperatorId") REFERENCES "Staff" ("Id") ON DELETE RESTRICT,
    CONSTRAINT "FK_CallRecords_Patients_PatientId" FOREIGN KEY ("PatientId") REFERENCES "Patients" ("Id") ON DELETE SET NULL
);

CREATE UNIQUE INDEX IF NOT EXISTS "IX_CallRecords_CallNumber" ON "CallRecords" ("CallNumber");
CREATE INDEX IF NOT EXISTS "IX_CallRecords_LastName_FirstName_MiddleName" ON "CallRecords" ("LastName", "FirstName", "MiddleName");
CREATE INDEX IF NOT EXISTS "IX_CallRecords_Status" ON "CallRecords" ("Status");
CREATE INDEX IF NOT EXISTS "IX_CallRecords_CallDateTime" ON "CallRecords" ("CallDateTime");

-- Таблица: CommitteeAppointments (Записи на комиссии)
CREATE TABLE IF NOT EXISTS "CommitteeAppointments" (
    "Id" uuid NOT NULL,
    "CommitteeType" integer NOT NULL,
    "Floor" integer NOT NULL,
    "ScheduledDateTime" timestamp with time zone NOT NULL,
    "ActualStartDateTime" timestamp with time zone,
    "ActualEndDateTime" timestamp with time zone,
    "Status" integer NOT NULL DEFAULT 0,
    "CallRecordId" uuid NOT NULL,
    "PatientId" uuid,
    "IsPassed" boolean,
    "ResultNotes" text,
    "ResultDate" timestamp with time zone,
    "WaitingListEntryId" uuid,
    "CreatedAt" timestamp with time zone NOT NULL DEFAULT (NOW() AT TIME ZONE 'UTC'),
    "UpdatedAt" timestamp with time zone,
    "DeletedAt" timestamp with time zone,
    "IsDeleted" boolean NOT NULL DEFAULT false,
    CONSTRAINT "PK_CommitteeAppointments" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_CommitteeAppointments_CallRecords_CallRecordId" FOREIGN KEY ("CallRecordId") REFERENCES "CallRecords" ("Id") ON DELETE RESTRICT,
    CONSTRAINT "FK_CommitteeAppointments_Patients_PatientId" FOREIGN KEY ("PatientId") REFERENCES "Patients" ("Id") ON DELETE SET NULL
);

CREATE INDEX IF NOT EXISTS "IX_CommitteeAppointments_ScheduledDateTime_Floor_CommitteeType" 
    ON "CommitteeAppointments" ("ScheduledDateTime", "Floor", "CommitteeType");
CREATE INDEX IF NOT EXISTS "IX_CommitteeAppointments_CallRecordId" ON "CommitteeAppointments" ("CallRecordId");
CREATE INDEX IF NOT EXISTS "IX_CommitteeAppointments_Status" ON "CommitteeAppointments" ("Status");

-- Таблица: CommitteeMembers (Члены комиссии)
CREATE TABLE IF NOT EXISTS "CommitteeMembers" (
    "Id" uuid NOT NULL,
    "CommitteeAppointmentId" uuid NOT NULL,
    "StaffId" uuid NOT NULL,
    "Role" text NOT NULL,
    "IsPresent" boolean NOT NULL DEFAULT false,
    "Notes" text,
    "CreatedAt" timestamp with time zone NOT NULL DEFAULT (NOW() AT TIME ZONE 'UTC'),
    "UpdatedAt" timestamp with time zone,
    "DeletedAt" timestamp with time zone,
    "IsDeleted" boolean NOT NULL DEFAULT false,
    CONSTRAINT "PK_CommitteeMembers" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_CommitteeMembers_CommitteeAppointments_CommitteeAppointmentId" FOREIGN KEY ("CommitteeAppointmentId") REFERENCES "CommitteeAppointments" ("Id") ON DELETE CASCADE,
    CONSTRAINT "FK_CommitteeMembers_Staff_StaffId" FOREIGN KEY ("StaffId") REFERENCES "Staff" ("Id") ON DELETE RESTRICT
);

CREATE INDEX IF NOT EXISTS "IX_CommitteeMembers_CommitteeAppointmentId" ON "CommitteeMembers" ("CommitteeAppointmentId");
CREATE INDEX IF NOT EXISTS "IX_CommitteeMembers_StaffId" ON "CommitteeMembers" ("StaffId");

-- Таблица: WaitingListEntries (Лист ожидания)
CREATE TABLE IF NOT EXISTS "WaitingListEntries" (
    "Id" uuid NOT NULL,
    "CommitteeType" integer NOT NULL,
    "Floor" integer NOT NULL,
    "Priority" integer NOT NULL DEFAULT 1,
    "CallRecordId" uuid NOT NULL,
    "PatientId" uuid,
    "AddedDate" timestamp with time zone NOT NULL DEFAULT (NOW() AT TIME ZONE 'UTC'),
    "PreferredDate" timestamp with time zone,
    "PreferredTimeRange" text,
    "CommitteeAppointmentId" uuid,
    "IsActive" boolean NOT NULL DEFAULT true,
    "AssignedDate" timestamp with time zone,
    "Notes" text,
    "CreatedAt" timestamp with time zone NOT NULL DEFAULT (NOW() AT TIME ZONE 'UTC'),
    "UpdatedAt" timestamp with time zone,
    "DeletedAt" timestamp with time zone,
    "IsDeleted" boolean NOT NULL DEFAULT false,
    CONSTRAINT "PK_WaitingListEntries" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_WaitingListEntries_CallRecords_CallRecordId" FOREIGN KEY ("CallRecordId") REFERENCES "CallRecords" ("Id") ON DELETE RESTRICT,
    CONSTRAINT "FK_WaitingListEntries_Patients_PatientId" FOREIGN KEY ("PatientId") REFERENCES "Patients" ("Id") ON DELETE SET NULL,
    CONSTRAINT "FK_WaitingListEntries_CommitteeAppointments_CommitteeAppointmentId" FOREIGN KEY ("CommitteeAppointmentId") REFERENCES "CommitteeAppointments" ("Id") ON DELETE SET NULL
);

CREATE INDEX IF NOT EXISTS "IX_WaitingListEntries_CommitteeType_Floor_IsActive_Priority" 
    ON "WaitingListEntries" ("CommitteeType", "Floor", "IsActive", "Priority");
CREATE INDEX IF NOT EXISTS "IX_WaitingListEntries_CallRecordId" ON "WaitingListEntries" ("CallRecordId");
CREATE INDEX IF NOT EXISTS "IX_WaitingListEntries_IsActive" ON "WaitingListEntries" ("IsActive");

-- Добавляем внешний ключ WaitingListEntryId в CommitteeAppointments после создания WaitingListEntries
DO $$
BEGIN
    IF NOT EXISTS (
        SELECT 1 FROM information_schema.table_constraints 
        WHERE constraint_name = 'FK_CommitteeAppointments_WaitingListEntries_WaitingListEntryId'
        AND table_name = 'CommitteeAppointments'
    ) THEN
        ALTER TABLE "CommitteeAppointments" 
        ADD CONSTRAINT "FK_CommitteeAppointments_WaitingListEntries_WaitingListEntryId" 
        FOREIGN KEY ("WaitingListEntryId") REFERENCES "WaitingListEntries" ("Id") ON DELETE SET NULL;
    END IF;
END $$;

-- Таблица: Blacklists (Чёрный список)
CREATE TABLE IF NOT EXISTS "Blacklists" (
    "Id" uuid NOT NULL,
    "FirstName" text NOT NULL,
    "LastName" text NOT NULL,
    "MiddleName" text,
    "Phone" text,
    "SNILS" text,
    "PassportNumber" text,
    "Reason" text NOT NULL,
    "AddedDate" timestamp with time zone NOT NULL DEFAULT (NOW() AT TIME ZONE 'UTC'),
    "AddedByStaffId" uuid NOT NULL,
    "CallRecordId" uuid,
    "CommitteeAppointmentId" uuid,
    "Notes" text,
    "IsActive" boolean NOT NULL DEFAULT true,
    "CreatedAt" timestamp with time zone NOT NULL DEFAULT (NOW() AT TIME ZONE 'UTC'),
    "UpdatedAt" timestamp with time zone,
    "DeletedAt" timestamp with time zone,
    "IsDeleted" boolean NOT NULL DEFAULT false,
    CONSTRAINT "PK_Blacklists" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_Blacklists_Staff_AddedByStaffId" FOREIGN KEY ("AddedByStaffId") REFERENCES "Staff" ("Id") ON DELETE RESTRICT,
    CONSTRAINT "FK_Blacklists_CallRecords_CallRecordId" FOREIGN KEY ("CallRecordId") REFERENCES "CallRecords" ("Id") ON DELETE SET NULL,
    CONSTRAINT "FK_Blacklists_CommitteeAppointments_CommitteeAppointmentId" FOREIGN KEY ("CommitteeAppointmentId") REFERENCES "CommitteeAppointments" ("Id") ON DELETE SET NULL
);

CREATE INDEX IF NOT EXISTS "IX_Blacklists_LastName_FirstName_MiddleName" ON "Blacklists" ("LastName", "FirstName", "MiddleName");
CREATE INDEX IF NOT EXISTS "IX_Blacklists_IsActive" ON "Blacklists" ("IsActive");
CREATE INDEX IF NOT EXISTS "IX_Blacklists_AddedByStaffId" ON "Blacklists" ("AddedByStaffId");

-- Добавляем связь Document с CommitteeAppointment (если колонка ещё не существует)
DO $$
BEGIN
    IF NOT EXISTS (
        SELECT 1 FROM information_schema.columns 
        WHERE table_name = 'Documents' AND column_name = 'CommitteeAppointmentId'
    ) THEN
        ALTER TABLE "Documents" ADD COLUMN "CommitteeAppointmentId" uuid;
        ALTER TABLE "Documents" ADD CONSTRAINT "FK_Documents_CommitteeAppointments_CommitteeAppointmentId" 
            FOREIGN KEY ("CommitteeAppointmentId") REFERENCES "CommitteeAppointments" ("Id") ON DELETE SET NULL;
        CREATE INDEX IF NOT EXISTS "IX_Documents_CommitteeAppointmentId" ON "Documents" ("CommitteeAppointmentId");
    END IF;
END $$;

COMMIT;
