-- Ensure core tables have all columns used by the application

-- Patients extras that might be missing (lat/lon for mobile modules)
ALTER TABLE IF EXISTS "Patients"
    ADD COLUMN IF NOT EXISTS "AddressLatitude" double precision NULL,
    ADD COLUMN IF NOT EXISTS "AddressLongitude" double precision NULL;

-- Staff fields
ALTER TABLE IF EXISTS "Staff"
    ADD COLUMN IF NOT EXISTS "FirstName" text NOT NULL DEFAULT '',
    ADD COLUMN IF NOT EXISTS "LastName" text NOT NULL DEFAULT '',
    ADD COLUMN IF NOT EXISTS "MiddleName" text NULL,
    ADD COLUMN IF NOT EXISTS "DateOfBirth" timestamp with time zone NOT NULL DEFAULT (now() at time zone 'utc'),
    ADD COLUMN IF NOT EXISTS "Gender" integer NOT NULL DEFAULT 0,
    ADD COLUMN IF NOT EXISTS "Phone" text NOT NULL DEFAULT '',
    ADD COLUMN IF NOT EXISTS "Email" text NULL,
    ADD COLUMN IF NOT EXISTS "Address" text NULL,
    ADD COLUMN IF NOT EXISTS "Position" text NOT NULL DEFAULT '',
    ADD COLUMN IF NOT EXISTS "Specialization" text NULL,
    ADD COLUMN IF NOT EXISTS "Qualifications" text NULL,
    ADD COLUMN IF NOT EXISTS "MedicalLicense" text NULL,
    ADD COLUMN IF NOT EXISTS "LicenseExpiryDate" timestamp with time zone NULL,
    ADD COLUMN IF NOT EXISTS "CertificatesJson" text NULL,
    ADD COLUMN IF NOT EXISTS "HireDate" timestamp with time zone NOT NULL DEFAULT (now() at time zone 'utc'),
    ADD COLUMN IF NOT EXISTS "TerminationDate" timestamp with time zone NULL,
    ADD COLUMN IF NOT EXISTS "IsActive" boolean NOT NULL DEFAULT true,
    ADD COLUMN IF NOT EXISTS "WorkScheduleJson" text NULL,
    ADD COLUMN IF NOT EXISTS "UserId" uuid NULL;

-- Wards fields
ALTER TABLE IF EXISTS "Wards"
    ADD COLUMN IF NOT EXISTS "Name" text NOT NULL DEFAULT '',
    ADD COLUMN IF NOT EXISTS "Description" text NULL,
    ADD COLUMN IF NOT EXISTS "Capacity" integer NOT NULL DEFAULT 1,
    ADD COLUMN IF NOT EXISTS "Floor" text NULL,
    ADD COLUMN IF NOT EXISTS "Building" text NULL,
    ADD COLUMN IF NOT EXISTS "IsActive" boolean NOT NULL DEFAULT true;

-- Beds fields
ALTER TABLE IF EXISTS "Beds"
    ADD COLUMN IF NOT EXISTS "WardId" uuid NULL,
    ADD COLUMN IF NOT EXISTS "BedNumber" text NOT NULL DEFAULT '',
    ADD COLUMN IF NOT EXISTS "Status" integer NOT NULL DEFAULT 0,
    ADD COLUMN IF NOT EXISTS "Notes" text NULL;

-- Resources fields
ALTER TABLE IF EXISTS "Resources"
    ADD COLUMN IF NOT EXISTS "Name" text NOT NULL DEFAULT '',
    ADD COLUMN IF NOT EXISTS "Type" text NOT NULL DEFAULT '',
    ADD COLUMN IF NOT EXISTS "Capacity" integer NOT NULL DEFAULT 1,
    ADD COLUMN IF NOT EXISTS "Status" text NOT NULL DEFAULT 'Available',
    ADD COLUMN IF NOT EXISTS "Location" text NULL,
    ADD COLUMN IF NOT EXISTS "Description" text NULL,
    ADD COLUMN IF NOT EXISTS "IsActive" boolean NOT NULL DEFAULT true;

-- Services fields
ALTER TABLE IF EXISTS "Services"
    ADD COLUMN IF NOT EXISTS "Name" text NOT NULL DEFAULT '',
    ADD COLUMN IF NOT EXISTS "Category" text NOT NULL DEFAULT '',
    ADD COLUMN IF NOT EXISTS "Description" text NULL,
    ADD COLUMN IF NOT EXISTS "DurationMinutes" integer NOT NULL DEFAULT 30,
    ADD COLUMN IF NOT EXISTS "RequiredQualification" text NULL,
    ADD COLUMN IF NOT EXISTS "Price" numeric NULL,
    ADD COLUMN IF NOT EXISTS "IsActive" boolean NOT NULL DEFAULT true;

-- Appointments fields commonly used
ALTER TABLE IF EXISTS "Appointments"
    ADD COLUMN IF NOT EXISTS "ScheduledDateTime" timestamp with time zone NOT NULL DEFAULT (now() at time zone 'utc'),
    ADD COLUMN IF NOT EXISTS "EndTime" timestamp with time zone NULL,
    ADD COLUMN IF NOT EXISTS "DurationMinutes" integer NOT NULL DEFAULT 30,
    ADD COLUMN IF NOT EXISTS "Status" integer NOT NULL DEFAULT 0,
    ADD COLUMN IF NOT EXISTS "FormType" integer NOT NULL DEFAULT 0,
    ADD COLUMN IF NOT EXISTS "PatientId" uuid NULL,
    ADD COLUMN IF NOT EXISTS "StaffId" uuid NULL,
    ADD COLUMN IF NOT EXISTS "ServiceId" uuid NULL,
    ADD COLUMN IF NOT EXISTS "ResourceId" uuid NULL,
    ADD COLUMN IF NOT EXISTS "Notes" text NULL;

-- Basic FKs (only if target tables exist)
DO $$
BEGIN
    IF EXISTS (SELECT 1 FROM information_schema.tables WHERE table_name='beds') AND
       EXISTS (SELECT 1 FROM information_schema.tables WHERE table_name='wards') THEN
        BEGIN
            ALTER TABLE "Beds" 
            ADD CONSTRAINT IF NOT EXISTS "FK_Beds_Wards_WardId" FOREIGN KEY ("WardId") REFERENCES "Wards" ("Id") ON DELETE CASCADE;
        EXCEPTION WHEN others THEN
            -- ignore
            NULL;
        END;
    END IF;
END $$;

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20251109_BackfillCoreTables', '8.0.0')
ON CONFLICT ("MigrationId") DO NOTHING;


