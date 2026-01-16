-- Создание таблицы CallRecords
CREATE TABLE IF NOT EXISTS "CallRecords" (
    "Id" uuid NOT NULL,
    "CallNumber" text NOT NULL,
    "FirstName" text NOT NULL,
    "LastName" text NOT NULL,
    "MiddleName" text NULL,
    "DateOfBirth" timestamp with time zone NULL,
    "Gender" integer NULL,
    "Phone" text NULL,
    "Email" text NULL,
    "Address" text NULL,
    "AddressLatitude" double precision NULL,
    "AddressLongitude" double precision NULL,
    "DisabilityInfo" text NULL,
    "DiseaseInfo" text NULL,
    "ICD10Code" text NULL,
    "Status" integer NOT NULL DEFAULT 0,
    "OperatorId" uuid NOT NULL,
    "Notes" text NULL,
    "PatientId" uuid NULL,
    "AudioFilePath" text NULL,
    "Transcription" text NULL,
    "CallDateTime" timestamp with time zone NOT NULL DEFAULT (now() at time zone 'utc'),
    "CreatedAt" timestamp with time zone NOT NULL DEFAULT (now() at time zone 'utc'),
    "UpdatedAt" timestamp with time zone NULL,
    "IsDeleted" boolean NOT NULL DEFAULT false,
    "DeletedAt" timestamp with time zone NULL,
    CONSTRAINT "PK_CallRecords" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_CallRecords_Staff_OperatorId" FOREIGN KEY ("OperatorId") REFERENCES "Staff" ("Id") ON DELETE RESTRICT,
    CONSTRAINT "FK_CallRecords_Patients_PatientId" FOREIGN KEY ("PatientId") REFERENCES "Patients" ("Id") ON DELETE SET NULL
);

CREATE INDEX IF NOT EXISTS "IX_CallRecords_OperatorId" ON "CallRecords" ("OperatorId");
CREATE INDEX IF NOT EXISTS "IX_CallRecords_PatientId" ON "CallRecords" ("PatientId");
CREATE INDEX IF NOT EXISTS "IX_CallRecords_CallNumber" ON "CallRecords" ("CallNumber");

-- Создание таблицы CommitteeAppointments
CREATE TABLE IF NOT EXISTS "CommitteeAppointments" (
    "Id" uuid NOT NULL,
    "CommitteeType" integer NOT NULL,
    "Floor" integer NOT NULL,
    "ScheduledDateTime" timestamp with time zone NOT NULL,
    "ActualStartDateTime" timestamp with time zone NULL,
    "ActualEndDateTime" timestamp with time zone NULL,
    "Status" integer NOT NULL DEFAULT 0,
    "CallRecordId" uuid NOT NULL,
    "PatientId" uuid NULL,
    "IsPassed" boolean NULL,
    "ResultNotes" text NULL,
    "ResultDate" timestamp with time zone NULL,
    "WaitingListEntryId" uuid NULL,
    "CreatedAt" timestamp with time zone NOT NULL DEFAULT (now() at time zone 'utc'),
    "UpdatedAt" timestamp with time zone NULL,
    "IsDeleted" boolean NOT NULL DEFAULT false,
    "DeletedAt" timestamp with time zone NULL,
    CONSTRAINT "PK_CommitteeAppointments" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_CommitteeAppointments_CallRecords_CallRecordId" FOREIGN KEY ("CallRecordId") REFERENCES "CallRecords" ("Id") ON DELETE RESTRICT,
    CONSTRAINT "FK_CommitteeAppointments_Patients_PatientId" FOREIGN KEY ("PatientId") REFERENCES "Patients" ("Id") ON DELETE SET NULL
);

CREATE INDEX IF NOT EXISTS "IX_CommitteeAppointments_CallRecordId" ON "CommitteeAppointments" ("CallRecordId");
CREATE INDEX IF NOT EXISTS "IX_CommitteeAppointments_PatientId" ON "CommitteeAppointments" ("PatientId");
CREATE INDEX IF NOT EXISTS "IX_CommitteeAppointments_ScheduledDateTime" ON "CommitteeAppointments" ("ScheduledDateTime");

-- Создание таблицы CommitteeMembers
CREATE TABLE IF NOT EXISTS "CommitteeMembers" (
    "Id" uuid NOT NULL,
    "CommitteeAppointmentId" uuid NOT NULL,
    "StaffId" uuid NOT NULL,
    "Role" text NOT NULL,
    "IsPresent" boolean NOT NULL DEFAULT false,
    "Notes" text NULL,
    "CreatedAt" timestamp with time zone NOT NULL DEFAULT (now() at time zone 'utc'),
    "UpdatedAt" timestamp with time zone NULL,
    "IsDeleted" boolean NOT NULL DEFAULT false,
    "DeletedAt" timestamp with time zone NULL,
    CONSTRAINT "PK_CommitteeMembers" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_CommitteeMembers_CommitteeAppointments_CommitteeAppointmentId" FOREIGN KEY ("CommitteeAppointmentId") REFERENCES "CommitteeAppointments" ("Id") ON DELETE CASCADE,
    CONSTRAINT "FK_CommitteeMembers_Staff_StaffId" FOREIGN KEY ("StaffId") REFERENCES "Staff" ("Id") ON DELETE RESTRICT
);

CREATE INDEX IF NOT EXISTS "IX_CommitteeMembers_CommitteeAppointmentId" ON "CommitteeMembers" ("CommitteeAppointmentId");
CREATE INDEX IF NOT EXISTS "IX_CommitteeMembers_StaffId" ON "CommitteeMembers" ("StaffId");

-- Создание таблицы WaitingListEntries
CREATE TABLE IF NOT EXISTS "WaitingListEntries" (
    "Id" uuid NOT NULL,
    "CommitteeType" integer NOT NULL,
    "Floor" integer NOT NULL,
    "Priority" integer NOT NULL DEFAULT 1,
    "CallRecordId" uuid NOT NULL,
    "PatientId" uuid NULL,
    "AddedDate" timestamp with time zone NOT NULL DEFAULT (now() at time zone 'utc'),
    "PreferredDate" timestamp with time zone NULL,
    "PreferredTimeRange" text NULL,
    "CommitteeAppointmentId" uuid NULL,
    "IsActive" boolean NOT NULL DEFAULT true,
    "AssignedDate" timestamp with time zone NULL,
    "Notes" text NULL,
    "CreatedAt" timestamp with time zone NOT NULL DEFAULT (now() at time zone 'utc'),
    "UpdatedAt" timestamp with time zone NULL,
    "IsDeleted" boolean NOT NULL DEFAULT false,
    "DeletedAt" timestamp with time zone NULL,
    CONSTRAINT "PK_WaitingListEntries" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_WaitingListEntries_CallRecords_CallRecordId" FOREIGN KEY ("CallRecordId") REFERENCES "CallRecords" ("Id") ON DELETE RESTRICT,
    CONSTRAINT "FK_WaitingListEntries_Patients_PatientId" FOREIGN KEY ("PatientId") REFERENCES "Patients" ("Id") ON DELETE SET NULL,
    CONSTRAINT "FK_WaitingListEntries_CommitteeAppointments_CommitteeAppointmentId" FOREIGN KEY ("CommitteeAppointmentId") REFERENCES "CommitteeAppointments" ("Id") ON DELETE SET NULL
);

CREATE INDEX IF NOT EXISTS "IX_WaitingListEntries_CallRecordId" ON "WaitingListEntries" ("CallRecordId");
CREATE INDEX IF NOT EXISTS "IX_WaitingListEntries_PatientId" ON "WaitingListEntries" ("PatientId");
CREATE INDEX IF NOT EXISTS "IX_WaitingListEntries_CommitteeAppointmentId" ON "WaitingListEntries" ("CommitteeAppointmentId");

-- Создание таблицы Blacklists
CREATE TABLE IF NOT EXISTS "Blacklists" (
    "Id" uuid NOT NULL,
    "FirstName" text NOT NULL,
    "LastName" text NOT NULL,
    "MiddleName" text NULL,
    "Phone" text NULL,
    "SNILS" text NULL,
    "PassportNumber" text NULL,
    "Reason" text NOT NULL,
    "AddedDate" timestamp with time zone NOT NULL DEFAULT (now() at time zone 'utc'),
    "AddedByStaffId" uuid NOT NULL,
    "CallRecordId" uuid NULL,
    "CommitteeAppointmentId" uuid NULL,
    "Notes" text NULL,
    "IsActive" boolean NOT NULL DEFAULT true,
    "CreatedAt" timestamp with time zone NOT NULL DEFAULT (now() at time zone 'utc'),
    "UpdatedAt" timestamp with time zone NULL,
    "IsDeleted" boolean NOT NULL DEFAULT false,
    "DeletedAt" timestamp with time zone NULL,
    CONSTRAINT "PK_Blacklists" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_Blacklists_Staff_AddedByStaffId" FOREIGN KEY ("AddedByStaffId") REFERENCES "Staff" ("Id") ON DELETE RESTRICT,
    CONSTRAINT "FK_Blacklists_CallRecords_CallRecordId" FOREIGN KEY ("CallRecordId") REFERENCES "CallRecords" ("Id") ON DELETE SET NULL,
    CONSTRAINT "FK_Blacklists_CommitteeAppointments_CommitteeAppointmentId" FOREIGN KEY ("CommitteeAppointmentId") REFERENCES "CommitteeAppointments" ("Id") ON DELETE SET NULL
);

CREATE INDEX IF NOT EXISTS "IX_Blacklists_AddedByStaffId" ON "Blacklists" ("AddedByStaffId");
CREATE INDEX IF NOT EXISTS "IX_Blacklists_CallRecordId" ON "Blacklists" ("CallRecordId");
CREATE INDEX IF NOT EXISTS "IX_Blacklists_CommitteeAppointmentId" ON "Blacklists" ("CommitteeAppointmentId");

-- Добавляем внешний ключ для WaitingListEntryId в CommitteeAppointments (после создания WaitingListEntries)
DO $$
BEGIN
    IF NOT EXISTS (
        SELECT 1 FROM pg_constraint 
        WHERE conname = 'FK_CommitteeAppointments_WaitingListEntries_WaitingListEntryId'
    ) THEN
        ALTER TABLE "CommitteeAppointments"
        ADD CONSTRAINT "FK_CommitteeAppointments_WaitingListEntries_WaitingListEntryId"
        FOREIGN KEY ("WaitingListEntryId")
        REFERENCES "WaitingListEntries" ("Id")
        ON DELETE SET NULL;
    END IF;
END $$;